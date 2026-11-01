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
    private Timer? timer;
    private int sampling;
    private bool disposed, opening, started, sawDialog, cancelled;
    private int emptyPolls;
    private Document? opened;
    private int mains;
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
            expectedUiValue = "Все", automaticResponses = false, saveOrSynchronize = false, apiOpenOptionsUsed = false, storedDefaultValueRead = false });
        FileState("uiDefaultFileBefore");
        ui.Application.DocumentOpening += Opening; ui.Application.DocumentOpened += Opened;
        ui.Application.FailuresProcessing += Failures; ui.DialogBoxShowing += Dialog;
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
            var samples = UiDefaultDialogReader.Capture(); var shouldWake = false;
            lock (gate)
            {
                if (disposed || opening || opened != null || cancelled || error != null) return;
                if (samples.Length > 0) { sawDialog = true; emptyPolls = 0; }
                else if (sawDialog && ++emptyPolls >= 3)
                {
                    cancelled = true; Required("uiDefaultCancelled", new { reason = "Диалог закрыт без наблюдаемого открытия модели." }); shouldWake = true;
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
            }
            wake();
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
        Document doc;
        lock (gate)
        {
            if (error != null || cancelled || opened == null || mains != 1) throw new InvalidOperationException(error ?? "Нет одного завершённого UI-открытия; модель не закрывается автоматически.");
            doc = opened;
        }
        if (!doc.IsValidObject) throw new InvalidOperationException("Документ уже закрыт; верните частичный TXT.");
        var snapshot = new UiDefaultSnapshot(doc.PathName, doc.IsWorkshared && !doc.IsDetached ? ModelPathUtils.ConvertModelPathToUserVisiblePath(doc.GetWorksharingCentralModelPath()) : "",
            doc.IsWorkshared, doc.IsDetached, doc.IsModified, doc.IsReadOnly, ui.Application.Documents.Cast<Document>().Count(d => !d.IsLinked), ui.ActiveUIDocument?.Document.Equals(doc) == true,
            new FilteredWorksetCollector(doc).OfKind(WorksetKind.UserWorkset).OrderBy(w => w.Id.IntegerValue).Select(w => new WorksetSnapshot(w.Id.IntegerValue, w.Name, w.IsOpen, w.Owner, w.IsEditable, null)).ToArray());
        Required("uiDefaultSnapshot", snapshot); UiDefault.CheckSnapshot(Model, snapshot);
        FileState("uiDefaultFileAfter"); manifest.SavedFailures!.Validate();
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
        if (!started) return;
        ui.Application.DocumentOpening -= Opening; ui.Application.DocumentOpened -= Opened;
        ui.Application.FailuresProcessing -= Failures; ui.DialogBoxShowing -= Dialog;
        started = false;
    }
}
