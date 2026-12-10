using System;
using System.IO;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI;
using RevitBatch.Core;

namespace RevitBatch.Addin;

internal sealed class SavedFailureVerification(UIApplication ui, SessionManifest manifest, EventWriter log,
    Action<string, Action> call, Action<SavedFailureModel> select)
{
    private Document[] before = [];
    private SavedFailureModel? current;
    private bool opening;
    private bool unexpectedFailure;

    public void Run()
    {
        var target = manifest.SavedFailures!;
        target.Validate();
        if (ui.ActiveUIDocument != null || ui.Application.Documents.Cast<Document>().Any()) throw new InvalidOperationException("Проверке нужен новый пустой сеанс Revit.");
        if (ui.Application.Username != target.RevitUser) throw new InvalidOperationException("Проверка требует того же пользователя Revit, который сохранил файлы: " + target.RevitUser);
        Required("savedVerificationStarted", "verification", new { sourceRunId = target.RunId, documentsBefore = 0, saveOrSynchronize = false, automaticResponses = false, allWorksets = true, audit = false, storedUiDefaultTested = false });
        foreach (var model in target.Models)
        {
            current = model; select(model);
            before = ui.Application.Documents.Cast<Document>().ToArray();
            if (before.Length != 0) throw new InvalidOperationException("Перед следующей моделью остались документы; проверка остановлена.");
            FileState("savedFileBefore", model);
            Document? document = null;
            using var options = new OpenOptions { Audit = false, DetachFromCentralOption = DetachFromCentralOption.DoNotDetach };
            using var configuration = new WorksetConfiguration(WorksetConfigurationOption.OpenAllWorksets);
            options.SetOpenWorksetsConfiguration(configuration);
            try
            {
                opening = true;
                try { call($"Saved.{model.Index}.OpenDocumentFile", () => document = ui.Application.OpenDocumentFile(ModelPathUtils.ConvertUserVisiblePathToModelPath(model.OutputPath), options)); }
                finally { opening = false; }
                var doc = document ?? throw new InvalidOperationException("Revit не вернул документ.");
                if (before.Any(d => d.Equals(doc)) || doc.IsLinked || ui.ActiveUIDocument != null || ui.Application.Documents.Cast<Document>().Any(d => !d.IsLinked && !d.Equals(doc)))
                    throw new InvalidOperationException("Документ проверки не принадлежит новому фоновому открытию.");
                var ids = model.DeletedDimensions.Concat(model.RetainedDimensions).Concat(model.RetainedLinks).Distinct().Order().ToArray();
                var snapshot = new SavedFailureSnapshot(model.Index, doc.PathName, doc.IsWorkshared, doc.IsDetached, doc.IsModified, doc.IsReadOnly,
                    doc.IsWorkshared && !doc.IsDetached ? ModelPathUtils.ConvertModelPathToUserVisiblePath(doc.GetWorksharingCentralModelPath()) : "",
                    new FilteredWorksetCollector(doc).OfKind(WorksetKind.UserWorkset).OrderBy(w => w.Id.IntegerValue)
                        .Select(w => new WorksetSnapshot(w.Id.IntegerValue, w.Name, w.IsOpen, w.Owner, w.IsEditable, null)).ToArray(),
                    ids.Select(id => { var element = doc.GetElement(new ElementId(id)); return new SavedElementState(id, element != null,
                        element == null ? null : element is RevitLinkInstance ? "RevitLinkInstance" : element is Dimension ? "Dimension" : element.GetType().FullName, element?.UniqueId); }).ToArray(),
                    doc.GetWarnings().Select(w => w.GetFailureDefinitionId().Guid).Where(g => g == DimensionResolution.FailureId || g == CoordinationResolution.FailureId).Order().ToArray());
                Required("savedReopenSnapshot", "verification", snapshot);
                SavedFailures.CheckSnapshot(model, snapshot);
                if (unexpectedFailure) throw new InvalidOperationException("При повторном открытии возникло сообщение основной/неизвестной модели. Автоисправления отключены.");
            }
            finally
            {
                // Only the returned, new, still-background document is ours to close. No global document cleanup.
                if (document != null && document.IsValidObject)
                {
                    if (before.Any(d => d.Equals(document)) || document.IsLinked || ui.ActiveUIDocument?.Document.Equals(document) == true)
                        throw new InvalidOperationException("Документ стал активным или принадлежит другому открытию; он оставлен без закрытия.");
                    call($"Saved.{model.Index}.CloseWithoutSaving", () => { if (!document.Close(false)) throw new InvalidOperationException("Revit отменил закрытие без сохранения."); });
                }
                FileState("savedFileAfter", model);
            }
        }
        var remaining = ui.Application.Documents.Size;
        if (remaining != 0 || ui.ActiveUIDocument != null) throw new InvalidOperationException("После проверки остались документы; успешное завершение не подтверждено.");
        target.Validate();
        Required("savedVerificationCompleted", "finished", new { documentsAfter = remaining, modelsChecked = target.Models.Length });
    }
    public void Observe(FailuresProcessingEventArgs args)
    {
        try
        {
            var accessor = args.GetFailuresAccessor(); var doc = accessor.GetDocument();
            var linked = opening && current != null && doc != null && doc.IsLinked && !before.Any(d => d.Equals(doc));
            foreach (var failure in accessor.GetFailureMessages())
            {
                if (!linked) unexpectedFailure = true;
                Required(linked ? "savedLinkedFailureSkipped" : "savedUnexpectedFailure", "verification", new
                {
                    modelIndex = current?.Index, outputPath = current?.OutputPath, failureDefinitionId = failure.GetFailureDefinitionId().Guid,
                    severity = failure.GetSeverity().ToString(), description = failure.GetDescriptionText(),
                    failingElementIds = failure.GetFailingElementIds().Select(i => i.Value).ToArray(), linked, action = "manual"
                });
            }
        }
        catch (Exception ex)
        {
            unexpectedFailure = true;
            log.Write("observerFailed", "savedVerification", new { exception = ex.ToString() });
        }
    }
    private void FileState(string type, SavedFailureModel model)
    {
        var length = new FileInfo(model.OutputPath).Length; var sha256 = Contract.Hash(model.OutputPath);
        Required(type, "verification", new { modelIndex = model.Index, model.OutputPath, length, sha256 });
        if (length != model.Length || sha256 != model.Sha256) throw new IOException("Файл изменился: " + model.OutputPath);
    }
    private void Required(string type, string stage, object data)
    {
        if (!log.WriteConfirmed(type, stage, data)) throw new IOException("Отказ записи первичного доказательства: " + type);
    }
}
