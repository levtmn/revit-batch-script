using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitBatch.Core;

namespace RevitBatch.Addin;

internal sealed class DetachedVerification(UIApplication ui, SessionManifest manifest, EventWriter log, Action<string, Action> call)
{
    public VerificationComparison Run()
    {
        var target = manifest.Verification!;
        target.Validate();
        if (ui.ActiveUIDocument != null || ui.Application.Documents.Cast<Document>().Any())
            throw new InvalidOperationException("Проверка разрешена только в новом сеансе без открытых документов.");
        if (!string.Equals(ui.Application.Username, target.RevitUser, StringComparison.Ordinal))
            throw new InvalidOperationException($"Имя пользователя Revit изменилось: при сохранении {target.RevitUser}, сейчас {ui.Application.Username}.");
        log.Write("verificationOptions", "verification", new
        {
            target.RunId, target.SourcePath, target.OutputPath, target.Audit, target.OpenAllWorksets,
            target.Sha256, temporarySourceDetached = true, saveOrSynchronize = false,
            storedUiDefaultTested = false, sourceComparison = "current server state"
        });

        var sourcePath = ModelPathUtils.ConvertUserVisiblePathToModelPath(target.SourcePath);
        if (!sourcePath.ServerPath) throw new InvalidOperationException("Источник проверки не является моделью Revit Server.");
        var resultPath = ModelPathUtils.ConvertUserVisiblePathToModelPath(target.OutputPath);
        var source = ReadTemporary("source", sourcePath, true, true, target.Audit);
        WriteInventory("verification-source.json", source);
        var controlled = ReadTemporary("controlled", resultPath, false, target.OpenAllWorksets, false);
        WriteInventory("verification-controlled.json", controlled);
        var result = target.OpenAllWorksets ? controlled : ReadTemporary("result-all-open", resultPath, false, true, false);
        WriteInventory("verification-output.json", result);
        var remainingDocuments = ui.Application.Documents.Cast<Document>().Count(d => !d.IsLinked);
        log.Write("verificationDocumentsClosed", "verification", new { documentsAfter = remainingDocuments });
        if (remainingDocuments != 0) throw new InvalidOperationException("После проверки остались открытые документы; сравнение не подтверждено.");
        var finalHash = Contract.Hash(target.OutputPath);
        var comparison = VerificationComparison.Compare(source, controlled.Snapshot, result, target.OpenAllWorksets, target.OutputPath, finalHash == target.Sha256);
        Contract.WriteJson(Path.Combine(manifest.LogsDirectory, "verification-summary.json"), new
        {
            target, comparison, finalSha256 = finalHash,
            limitation = "Проверены структура наборов, владельцы, явно заданная загрузка, количество и UniqueId элементов. Геометрия/параметры элементов и обычная настройка загрузки UI этим способом не проверяются. Источник сравнивается в текущем состоянии сервера."
        });
        log.Write("verificationCompared", "verification", comparison);
        return comparison;
    }

    private ModelInventory ReadTemporary(string role, ModelPath path, bool detach, bool all, bool audit)
    {
        Document? document = null;
        using var options = new OpenOptions { Audit = audit, DetachFromCentralOption = detach ? DetachFromCentralOption.DetachAndPreserveWorksets : DetachFromCentralOption.DoNotDetach };
        using var configuration = new WorksetConfiguration(all ? WorksetConfigurationOption.OpenAllWorksets : WorksetConfigurationOption.CloseAllWorksets);
        options.SetOpenWorksetsConfiguration(configuration);
        log.Write("verificationOpening", role, new { path = ModelPathUtils.ConvertModelPathToUserVisiblePath(path), detach, all, audit, background = true });
        try
        {
            call("Verify." + role + ".OpenDocumentFile", () => document = ui.Application.OpenDocumentFile(path, options));
            var doc = document!;
            if (!doc.IsWorkshared || doc.IsDetached != detach) throw new InvalidOperationException(role + ": не подтверждено ожидаемое состояние совместной работы/отсоединения.");
            if (!detach && (!VerificationTarget.SamePath(doc.PathName, manifest.Verification!.OutputPath) ||
                !VerificationTarget.SamePath(ModelPathUtils.ConvertModelPathToUserVisiblePath(doc.GetWorksharingCentralModelPath()), manifest.Verification.OutputPath)))
                throw new InvalidOperationException("Проверяемый документ не является независимой центральной моделью результата.");
            List<WorksetSnapshot> states = [];
            List<WorksetElements> inventories = [];
            foreach (var workset in new FilteredWorksetCollector(doc).OfKind(WorksetKind.UserWorkset).OrderBy(w => w.Id.IntegerValue))
            {
                ContentFingerprint? content = null;
                if (all)
                {
                    if (!workset.IsOpen) throw new InvalidOperationException(role + ": не все пользовательские наборы открылись для сравнения.");
                    using var filter = new ElementWorksetFilter(workset.Id);
                    using var collector = new FilteredElementCollector(doc);
                    var ids = collector.WherePasses(filter).Select(e => e.UniqueId).Order(StringComparer.Ordinal).ToArray();
                    content = ContentFingerprint.Create(ids);
                    inventories.Add(new(workset.Id.IntegerValue, ids));
                }
                states.Add(new(workset.Id.IntegerValue, workset.Name, workset.IsOpen, workset.Owner, workset.IsEditable, content));
            }
            var snapshot = new ModelSnapshot(role, doc.PathName, doc.IsWorkshared, doc.IsDetached, doc.IsModified,
                doc.IsDetached ? null : ModelPathUtils.ConvertModelPathToUserVisiblePath(doc.GetWorksharingCentralModelPath()), states.ToArray());
            log.Write("verificationSnapshot", role, snapshot);
            return new(snapshot, inventories.ToArray());
        }
        catch (Exception ex)
        {
            log.Write("verificationInspectionFailed", role, new { exception = ex.ToString() });
            throw;
        }
        finally
        {
            if (document != null && document.IsValidObject)
            {
                // These are this verifier's temporary background documents, never user UI documents.
                if (ui.ActiveUIDocument?.Document.Equals(document) == true)
                    throw new InvalidOperationException("Посторонняя надстройка активировала проверяемый документ; автоматическое закрытие отменено.");
                call("Verify." + role + ".CloseWithoutSaving", () =>
                {
                    if (!document.Close(false)) throw new InvalidOperationException(role + ": Revit или другая надстройка отменили закрытие временного документа.");
                });
            }
        }
    }

    private void WriteInventory(string name, ModelInventory inventory)
    {
        var path = Path.Combine(manifest.LogsDirectory, name);
        Contract.WriteJson(path, inventory);
        log.Write("verificationInventoryWritten", inventory.Snapshot.Role, new { name, sha256 = Contract.Hash(path), length = new FileInfo(path).Length });
    }
}
