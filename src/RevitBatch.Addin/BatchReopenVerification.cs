using System;
using System.IO;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI;
using RevitBatch.Core;

namespace RevitBatch.Addin;

internal sealed class BatchReopenVerification(UIApplication ui, SessionManifest manifest, EventWriter log,
    Action<string, Action> call, Action<BatchReopenModel> select)
{
    private bool unexpectedFailure;

    public void Run()
    {
        var target = manifest.BatchReopen!;
        target.Validate();
        if (ui.ActiveUIDocument != null || ui.Application.Documents.Size != 0 || ui.Application.Username != target.RevitUser)
            throw new InvalidOperationException("Нужен новый пустой сеанс с тем же пользователем Revit, который сохранил модели.");
        Required("batchReopenStarted", new { sourceRunId = target.RunId, documentsBefore = 0, automaticResponses = false,
            saveOrSynchronize = false, storedDefaultTested = false, explicitWorksets = true, openAllWorksets = target.OpenAllWorksets,
            reopenAudit = false, detachOption = "DoNotDetach", modelCount = target.Models.Length, sourceHashRecordedAt = "verificationPreparation" });
        foreach (var model in target.Models)
        {
            select(model); FileState("batchReopenFileBefore", model);
            if (ui.ActiveUIDocument != null || ui.Application.Documents.Size != 0) throw new InvalidOperationException("Перед проверкой остались открытые документы.");
            Document? document = null; BatchReopenSnapshot? snapshot = null;
            using var options = new OpenOptions { Audit = false, DetachFromCentralOption = DetachFromCentralOption.DoNotDetach };
            using var worksets = new WorksetConfiguration(target.OpenAllWorksets ? WorksetConfigurationOption.OpenAllWorksets : WorksetConfigurationOption.CloseAllWorksets);
            options.SetOpenWorksetsConfiguration(worksets);
            var prefix = $"BatchReopen.{model.SessionIndex}.{model.ModelIndex}.";
            try
            {
                call(prefix + "OpenDocumentFile", () => document = ui.Application.OpenDocumentFile(ModelPathUtils.ConvertUserVisiblePathToModelPath(model.OutputPath), options));
                var doc = document ?? throw new InvalidOperationException("Revit не вернул документ.");
                if (doc.IsLinked || ui.ActiveUIDocument != null || ui.Application.Documents.Cast<Document>().Any(d => !d.IsLinked && !d.Equals(doc)))
                    throw new InvalidOperationException("Документ не принадлежит новому фоновому открытию.");
                snapshot = new(model.SessionIndex, model.ModelIndex, doc.PathName,
                    doc.IsWorkshared && !doc.IsDetached ? ModelPathUtils.ConvertModelPathToUserVisiblePath(doc.GetWorksharingCentralModelPath()) : "",
                    doc.IsWorkshared, doc.IsDetached, doc.IsModified, doc.IsReadOnly,
                    ui.Application.Documents.Cast<Document>().Count(d => !d.IsLinked), ui.ActiveUIDocument?.Document.Equals(doc) == true,
                    new FilteredWorksetCollector(doc).OfKind(WorksetKind.UserWorkset).Select(w => new WorksetSnapshot(w.Id.IntegerValue, w.Name, w.IsOpen, w.Owner, w.IsEditable, null)).ToArray(), 0, "");
                Required("batchReopenDocumentObserved", snapshot);
                if (unexpectedFailure) throw new InvalidOperationException("При повторном открытии возникло предупреждение; обработка вручную.");
            }
            finally
            {
                try
                {
                    if (document != null && document.IsValidObject)
                    {
                        if (document.IsLinked || ui.ActiveUIDocument?.Document.Equals(document) == true)
                            throw new InvalidOperationException("Документ стал активным или связанным; он оставлен открытым.");
                        call(prefix + "CloseWithoutSaving", () => { if (!document.Close(false)) throw new InvalidOperationException("Revit отменил закрытие без сохранения."); });
                    }
                }
                finally { FileState("batchReopenFileAfter", model); }
            }
            if (snapshot == null) throw new InvalidOperationException("Нет снимка повторно открытой модели.");
            snapshot = snapshot with { LengthAfter = new FileInfo(model.OutputPath).Length, Sha256After = Contract.Hash(model.OutputPath) };
            Required("batchReopenSnapshot", snapshot);
            BatchReopenCheck.Check(target, model, snapshot);
        }
        if (ui.ActiveUIDocument != null || ui.Application.Documents.Size != 0) throw new InvalidOperationException("После проверки остались документы.");
        target.Validate();
        Required("batchReopenCompleted", new { documentsAfter = 0, modelsChecked = target.Models.Length });
    }

    public void Observe(FailuresProcessingEventArgs args)
    {
        var messages = args.GetFailuresAccessor().GetFailureMessages();
        foreach (var message in messages)
        {
            unexpectedFailure = true;
            Required("batchReopenUnexpectedFailure", new { failureDefinitionId = message.GetFailureDefinitionId().Guid,
                severity = message.GetSeverity().ToString(), description = message.GetDescriptionText(), action = "manual" });
        }
    }

    private void FileState(string type, BatchReopenModel model)
    {
        var length = new FileInfo(model.OutputPath).Length; var hash = Contract.Hash(model.OutputPath);
        Required(type, new { sourceSessionIndex = model.SessionIndex, modelIndex = model.ModelIndex, model.OutputPath, length, sha256 = hash });
        if (length != model.Length || hash != model.Sha256) throw new IOException("Исходный RVT изменился после выбора.");
    }
    private void Required(string type, object data)
    {
        if (!log.WriteConfirmed(type, "batchReopen", data)) throw new IOException("Не удалось записать подтверждающее событие: " + type);
    }
}
