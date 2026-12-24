using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Events;
using RevitBatch.Core;

namespace RevitBatch.Addin;

internal sealed class UiDefaultProbe(UIApplication ui, SessionManifest manifest, EventWriter log, Action wake) : IDisposable
{
    private readonly object gate = new();
    private readonly UiDefaultDialogReader reader = new();
    private Timer? timer;
    private int sampling;
    private bool disposed, opening, started, sawDialog, cancelled;
    private int emptyPolls;
    private Document? opened;
    private int mains;
    private int changeRecords;
    private string? error;
    private readonly Dictionary<string, int> fingerprints = [];
    public bool Ready { get { lock (gate) return opened != null || cancelled || error != null; } }
    private SavedFailureModel Model => manifest.SavedFailures!.Models[0];

    public void Start()
    {
        manifest.SavedFailures!.Validate();
        if (ui.Application.Username != manifest.SavedFailures.RevitUser || ui.ActiveUIDocument != null || ui.Application.Documents.Size != 0)
            throw new InvalidOperationException("Нужен новый пустой сеанс с тем же пользователем Revit, который сохранял .27.");
        var command = RevitCommandId.LookupPostableCommandId(PostableCommand.OpenProject);
        if (!ui.CanPostCommand(command)) throw new InvalidOperationException("Стандартная команда «Открыть» сейчас недоступна.");
        Required("uiDefaultStarted", new { sourceRunId = manifest.SavedFailures.RunId, outputPath = Model.OutputPath, documentsBefore = 0,
            expectedUiValue = manifest.Operation == UiOpenMenu.Operation ? "menuInspection" : "Все", automaticResponses = false, saveOrSynchronize = false, apiOpenOptionsUsed = false, storedDefaultValueRead = false });
        FileState("uiDefaultFileBefore");
        ui.Application.DocumentOpening += Opening; ui.Application.DocumentOpened += Opened;
        ui.Application.FailuresProcessing += Failures; ui.DialogBoxShowing += Dialog;
        ui.Application.DocumentChanged += Changed; ui.ViewActivated += ViewActivated;
        started = true;
        Required("uiDefaultOpenRequested", new { command = "OpenProject", Model.OutputPath, commandId = command.Name });
        ui.PostCommand(command);
        Required("uiDefaultOpenPosted", new { command = "OpenProject", commandId = command.Name });
        timer = new Timer(Poll, null, 500, 500);
    }
    private void Poll(object? state)
    {
        if (Interlocked.Exchange(ref sampling, 1) != 0) return;
        try
        {
            lock (gate) if (disposed || opening || opened != null || cancelled || error != null) return;
            var samples = reader.Capture(manifest.Operation is UiChoice.Operation or UiOpenMenu.Operation ? Model.OutputPath : null, manifest.Operation == UiOpenMenu.Operation); var shouldWake = false;
            lock (gate)
            {
                if (disposed || opening || opened != null || cancelled || error != null) return;
                if (samples.Length > 0) { sawDialog = true; emptyPolls = 0; }
                else if (sawDialog && ++emptyPolls >= 3)
                {
                    cancelled = true; Required(manifest.Operation is UiSelection.Operation or UiChoice.Operation or UiOpenMenu.Operation ? "uiSelectionCancelled" : "uiDefaultCancelled", new { reason = "Диалог закрыт без наблюдаемого открытия модели." }); shouldWake = true;
                }
                foreach (var sample in samples)
                {
                    var key = JsonSerializer.Serialize(sample, Contract.Json);
                    var count = fingerprints.GetValueOrDefault(key);
                    if (count >= 2) continue;
                    if (!fingerprints.ContainsKey(key) && fingerprints.Count >= 64) throw new IOException("Превышен предел различных снимков диалога; верните частичный TXT.");
                    fingerprints[key] = count + 1;
                    Required("uiDefaultSample", sample);
                }
            }
            if (shouldWake) wake();
        }
        catch (Exception ex) { lock (gate) { error = ex.ToString(); log.Write("uiDefaultObserverFailed", "uiDefault", new { exception = error }); } wake(); }
        finally { Interlocked.Exchange(ref sampling, 0); }
    }
    private void Opening(object? sender, DocumentOpeningEventArgs e)
    {
        try
        {
            lock (gate)
            {
                opening = true; timer?.Dispose(); timer = null;
                Required("uiDefaultOpening", new { pathName = e.PathName });
            }
        }
        catch (Exception ex) { Fail(ex); }
    }
    private void Opened(object? sender, DocumentOpenedEventArgs e)
    {
        try
        {
            var doc = e.Document;
            if (doc.IsLinked) { Required("uiDefaultLinkedOpened", new { pathName = doc.PathName }); return; }
            lock (gate)
            {
                mains++; opened = doc;
                Required("uiDefaultOpened", new { pathName = doc.PathName, isLinked = false, status = e.Status.ToString() });
                DocumentState("DocumentOpened", doc);
            }
            wake();
        }
        catch (Exception ex) { Fail(ex); }
    }
    private void DocumentState(string phase, Document doc)
    {
        if (++changeRecords > 64) throw new IOException("Превышен предел записей изменений при открытии.");
        Required("uiDefaultDocumentState", new { phase, pathName = doc.PathName, linked = doc.IsLinked,
            matchesOpened = opened?.Equals(doc) == true, isModified = doc.IsModified, isReadOnly = doc.IsReadOnly });
    }
    private void ViewActivated(object? sender, ViewActivatedEventArgs e)
    {
        try { if (e.CurrentActiveView?.Document is Document doc) DocumentState("ViewActivated", doc); }
        catch (Exception ex) { Fail(ex); }
    }
    private void Changed(object? sender, DocumentChangedEventArgs e)
    {
        try
        {
            if (++changeRecords > 64) throw new IOException("Превышен предел записей изменений при открытии.");
            var doc = e.GetDocument(); var added = e.GetAddedElementIds(); var modified = e.GetModifiedElementIds(); var deleted = e.GetDeletedElementIds();
            var names = e.GetTransactionNames();
            Required("uiDefaultDocumentChanged", new { pathName = doc.PathName, linked = doc.IsLinked, matchesOpened = opened?.Equals(doc) == true,
                isModified = doc.IsModified, operation = e.Operation.ToString(), transactionNames = names.Take(32).Select(n => n.Length <= 512 ? n : n[..512]).ToArray(),
                transactionCount = names.Count, addedCount = added.Count, modifiedCount = modified.Count, deletedCount = deleted.Count,
                addedIds = added.Take(128).Select(i => i.Value).ToArray(), modifiedIds = modified.Take(128).Select(i => i.Value).ToArray(), deletedIds = deleted.Take(128).Select(i => i.Value).ToArray(),
                truncated = names.Count > 32 || names.Any(n => n.Length > 512) || added.Count > 128 || modified.Count > 128 || deleted.Count > 128 });
        }
        catch (Exception ex) { Fail(ex); }
    }
    private void Dialog(object? sender, DialogBoxShowingEventArgs e)
    {
        try { Required("uiDefaultDialog", new { dialogId = e.DialogId, argsType = e.GetType().Name, message = e is TaskDialogShowingEventArgs t ? t.Message : null, action = "manual" }); }
        catch (Exception ex) { Fail(ex); }
    }
    private void Failures(object? sender, FailuresProcessingEventArgs e)
    {
        try
        {
            var accessor = e.GetFailuresAccessor(); var linked = accessor.GetDocument()?.IsLinked == true;
            foreach (var f in accessor.GetFailureMessages())
                Required(linked ? "uiDefaultLinkedFailureSkipped" : "uiDefaultUnexpectedFailure", new { failureDefinitionId = f.GetFailureDefinitionId().Guid,
                    severity = f.GetSeverity().ToString(), description = f.GetDescriptionText(), linked, action = "manual" });
        }
        catch (Exception ex) { Fail(ex); }
    }
    public void Complete()
    {
        if (manifest.Operation is UiSelection.Operation or UiChoice.Operation or UiOpenMenu.Operation)
        {
            // No new local is created by this recipe. Existing files are never removed/renamed/overwritten.
            FileState("uiDefaultFileAfter"); manifest.SavedFailures!.Validate();
            Required("uiDefaultSourceValidated", new { sourceRunId = manifest.SavedFailures.RunId, modelsValidated = manifest.SavedFailures.Models.Length });
            if (error != null || !cancelled || opening || opened != null || mains != 0 || ui.ActiveUIDocument != null || ui.Application.Documents.Size != 0)
                throw new InvalidDataException("Требуется «Отмена» без открытия документа; верните частичный TXT.");
            Required("uiSelectionCompleted", new { documentsAfter = 0, defaultValueVerified = false, localFileOperation = false });
            return;
        }
        Document? doc; var issues = new List<string>();
        lock (gate)
        {
            if (error != null || cancelled || opened == null || mains != 1) issues.Add(error ?? "Нет одного завершённого UI-открытия; модель не закрывается автоматически.");
            doc = opened;
        }
        try
        {
            if (doc == null || !doc.IsValidObject) throw new InvalidOperationException("Нет доступного открытого документа для снимка.");
            var snapshot = new UiDefaultSnapshot(doc.PathName, doc.IsWorkshared && !doc.IsDetached ? ModelPathUtils.ConvertModelPathToUserVisiblePath(doc.GetWorksharingCentralModelPath()) : "",
                doc.IsWorkshared, doc.IsDetached, doc.IsModified, doc.IsReadOnly, ui.Application.Documents.Cast<Document>().Count(d => !d.IsLinked), ui.ActiveUIDocument?.Document.Equals(doc) == true,
                new FilteredWorksetCollector(doc).OfKind(WorksetKind.UserWorkset).OrderBy(w => w.Id.IntegerValue).Select(w => new WorksetSnapshot(w.Id.IntegerValue, w.Name, w.IsOpen, w.Owner, w.IsEditable, null)).ToArray());
            Required("uiDefaultSnapshot", snapshot); issues.AddRange(UiDefault.SnapshotIssues(Model, snapshot));
        }
        catch (Exception ex) { issues.Add("Снимок документа: " + ex.Message); }
        // File evidence survives a dirty/invalid document or observer failure. No Save/Close is attempted.
        try { FileState("uiDefaultFileAfter"); } catch (Exception ex) { issues.Add("Завершающий хеш: " + ex.Message); }
        try { manifest.SavedFailures!.Validate(); Required("uiDefaultSourceValidated", new { sourceRunId = manifest.SavedFailures.RunId, modelsValidated = manifest.SavedFailures.Models.Length }); }
        catch (Exception ex) { issues.Add("Повторная проверка источника: " + ex.Message); }
        Required("uiDefaultValidation", new { issues = issues.ToArray(), documentLeftOpen = doc?.IsValidObject == true });
        if (issues.Count != 0) throw new InvalidDataException(string.Join("; ", issues));
        Required("uiDefaultCompleted", new { documentLeftOpen = true, storedDefaultValueRead = false, note = "Наблюдаются UI и фактическая загрузка; прямого чтения сохранённого параметра и доказательства отсутствия любых ручных действий нет." });
    }
    private void FileState(string type)
    {
        var length = new FileInfo(Model.OutputPath).Length; var sha256 = Contract.Hash(Model.OutputPath);
        Required(type, new { Model.OutputPath, length, sha256 });
        if (length != Model.Length || sha256 != Model.Sha256) throw new IOException("Исходный RVT изменился.");
    }
    private void Fail(Exception ex) { lock (gate) { error = ex.ToString(); log.Write("uiDefaultObserverFailed", "uiDefault", new { exception = error }); } wake(); }
    private void Required(string type, object data) { if (!log.WriteConfirmed(type, "uiDefault", data)) throw new IOException("Первичный журнал недоступен: " + type); }
    public void Dispose()
    {
        lock (gate) { disposed = true; timer?.Dispose(); timer = null; }
        reader.Dispose();
        if (!started) return;
        ui.Application.DocumentOpening -= Opening; ui.Application.DocumentOpened -= Opened;
        ui.Application.FailuresProcessing -= Failures; ui.DialogBoxShowing -= Dialog;
        ui.Application.DocumentChanged -= Changed; ui.ViewActivated -= ViewActivated;
        started = false;
    }
}
