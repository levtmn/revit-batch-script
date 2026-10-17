using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Reflection;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Events;
using RevitBatch.Core;

namespace RevitBatch.Addin;

public sealed class DiagnosticApplication : IExternalApplication
{
    private UIControlledApplication? controlled;
    private SessionManifest? manifest;
    private EventWriter? log;
    private ExternalEvent? external;
    private bool finished;
    private bool active;
    private bool scheduled;
    private bool initialized;
    private string stage = "bootstrap";
    private string? outputPath;

    public Result OnStartup(UIControlledApplication application)
    {
        var path = Environment.GetEnvironmentVariable(Contract.ManifestVariable);
        var token = Environment.GetEnvironmentVariable(Contract.TokenVariable);
        if (string.IsNullOrEmpty(path) && string.IsNullOrEmpty(token)) return Result.Succeeded;
        Environment.SetEnvironmentVariable(Contract.ManifestVariable, null);
        Environment.SetEnvironmentVariable(Contract.TokenVariable, null);
        controlled = application;
        try
        {
            if (string.IsNullOrEmpty(path) || string.IsNullOrEmpty(token)) throw new InvalidDataException("Неполная среда задания.");
            manifest = Contract.ReadJson<SessionManifest>(path);
            log = new EventWriter(manifest.LogsDirectory, manifest.RunId, "session-1", 1);
            manifest.Validate(token, Contract.BuildId);
            using var process = Process.GetCurrentProcess();
            var exe = process.MainModule!.FileName;
            var fileVersion = FileVersionInfo.GetVersionInfo(exe).FileVersion;
            if (fileVersion != Contract.RevitVersion) throw new InvalidOperationException("Неверная сборка Revit: " + fileVersion);
            using (var claim = new FileStream(Path.Combine(manifest.LogsDirectory, "session-1.claim.json"), FileMode.CreateNew, FileAccess.Write, FileShare.Read))
            {
                System.Text.Json.JsonSerializer.Serialize(claim, new { manifest.RunId, pid = process.Id, startedUtc = process.StartTime.ToUniversalTime() }, Contract.Json);
                claim.Flush(true);
            }
            log.Write("bootstrapValidated", "bootstrap", new { exe, fileVersion, pid = process.Id, processStart = process.StartTime.ToUniversalTime(), assembly = Assembly.GetExecutingAssembly().Location });
            external = ExternalEvent.Create(new ProbeHandler(this));
            application.ControlledApplication.ApplicationInitialized += Initialized;
            application.Idling += Idling;
            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            log?.Write("failedToStart", "bootstrap", new { exception = ex.ToString() });
            Finish("failed", ex.ToString());
            return Result.Succeeded; // Revit itself stays available for investigation.
        }
    }

    private void Initialized(object? sender, ApplicationInitializedEventArgs e)
    {
        initialized = true;
        log!.Write("applicationInitialized", "startup");
        Schedule();
    }
    private void Idling(object? sender, IdlingEventArgs e)
    {
        if (finished || !initialized) return;
        e.SetRaiseWithoutDelay();
        if (!scheduled) Schedule();
    }
    private void Schedule()
    {
        if (external == null || finished || scheduled) return;
        var result = external.Raise();
        log!.Write("externalEventRaised", "scheduler", new { result = result.ToString() });
        scheduled = result is ExternalEventRequest.Accepted or ExternalEventRequest.Pending;
        if (!scheduled)
        {
            log.Write("failedToStart", "scheduler", new { result = result.ToString() });
            Finish("failed", "ExternalEvent.Raise: " + result);
        }
    }

    private void Execute(UIApplication ui)
    {
        if (finished || manifest == null || log == null) return;
        try
        {
            var app = ui.Application;
            log.Write("ready", "ExternalEvent.Execute", new
            {
                app.VersionNumber, app.SubVersionNumber, app.VersionBuild, app.Username,
                language = app.Language.ToString(), journalPath = app.RecordingJournalFilename,
                buildId = Contract.BuildId, pid = Environment.ProcessId,
                loadedAssemblies = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.FullName).ToArray(),
                collaborationModules = AppDomain.CurrentDomain.GetAssemblies().Where(a =>
                    new[] { "Collaborate", "CloudWorksharing", "A360", "ModelBrowser" }.Any(name => a.GetName().Name?.Contains(name, StringComparison.OrdinalIgnoreCase) == true))
                    .Select(AssemblyEvidence).ToArray()
            });
            ui.DialogBoxShowing += Dialog;
            app.FailuresProcessing += Failures;
            active = true;
            if (manifest.Operation == "verify-detach")
            {
                outputPath = manifest.Verification!.OutputPath;
                var comparison = new DetachedVerification(ui, manifest, log, Call).Run();
                var outcome = comparison.Passed ? "contentVerified" : "verificationMismatch";
                log.Write(comparison.Passed ? "verificationCompleted" : "verificationFailed", "finished", new { outputPath, outcome, comparison.Issues });
                Finish(outcome, comparison.Passed ? null : string.Join("\n", comparison.Issues));
                return;
            }
            var source = RsnPath.Parse(manifest.SourcePath);
            var user = string.IsNullOrWhiteSpace(app.Username) ? Environment.UserName : app.Username;
            outputPath = Path.Combine(manifest.RunDirectory, source.OutputName(manifest.Mode, user));
            if (outputPath.Length > 220) throw new IOException("Путь результата длиннее 220 символов: консервативный предел прототипа с запасом для _backup.");
            if (File.Exists(outputPath) || Directory.Exists(outputPath)) throw new IOException("Файл результата уже существует: " + outputPath);
            var serverPath = ModelPathUtils.ConvertUserVisiblePathToModelPath(source.Normalized);
            if (!serverPath.ServerPath) throw new InvalidOperationException("Путь не распознан Revit как серверный.");
            using var options = new OpenOptions { Audit = manifest.Audit, DetachFromCentralOption = manifest.Mode == "local" ? DetachFromCentralOption.DoNotDetach : DetachFromCentralOption.DetachAndPreserveWorksets };
            using var worksets = new WorksetConfiguration(manifest.OpenAllWorksets ? WorksetConfigurationOption.OpenAllWorksets : WorksetConfigurationOption.CloseAllWorksets);
            options.SetOpenWorksetsConfiguration(worksets);
            log.Write("options", "open", new { manifest.SourcePath, outputPath, manifest.Mode, manifest.Audit, manifest.OpenAllWorksets, revitUser = user, detachAndPrompt = false, overwrite = false, automaticDialogActions = false });
            ModelPath openPath;
            if (manifest.Mode == "local")
            {
                openPath = ModelPathUtils.ConvertUserVisiblePathToModelPath(outputPath);
                Call("CreateNewLocal", () => WorksharingUtils.CreateNewLocal(serverPath, openPath));
            }
            else openPath = serverPath;
            UIDocument? opened = null;
            Call("OpenAndActivateDocument", () => opened = ui.OpenAndActivateDocument(openPath, options, false));
            var doc = opened!.Document;
            RecordDocument(doc, "afterOpen");
            if (!doc.IsWorkshared) throw new InvalidOperationException("Открытая модель не поддерживает совместную работу.");
            if (new FilteredWorksetCollector(doc).OfKind(WorksetKind.UserWorkset).Any(w => w.IsOpen != manifest.OpenAllWorksets)) throw new InvalidOperationException("Фактическое состояние пользовательских рабочих наборов не соответствует выбору.");
            if (manifest.Mode == "local")
            {
                var central = doc.GetWorksharingCentralModelPath();
                if (doc.IsDetached || !central.ServerPath || !SamePath(ModelPathUtils.ConvertModelPathToUserVisiblePath(central), source.Normalized)) throw new InvalidOperationException("Локальная копия не связана с исходной центральной моделью.");
                using var save = new SaveOptions();
                Call("Save", () => doc.Save(save));
            }
            else
            {
                if (!doc.IsDetached) throw new InvalidOperationException("Модель не отсоединена.");
                using var save = new SaveAsOptions { OverwriteExistingFile = false };
                using var sharing = new WorksharingSaveAsOptions
                {
                    SaveAsCentral = true, ClearTransmitted = false,
                    OpenWorksetsDefault = manifest.OpenAllWorksets ? SimpleWorksetConfiguration.AllWorksets : SimpleWorksetConfiguration.AllEditable
                };
                save.SetWorksharingOptions(sharing);
                Call("SaveAs", () => doc.SaveAs(outputPath, save));
                var central = ModelPathUtils.ConvertModelPathToUserVisiblePath(doc.GetWorksharingCentralModelPath());
                if (doc.IsDetached || !SamePath(central, outputPath)) throw new InvalidOperationException("Независимый центральный путь результата не подтверждён.");
            }
            RecordDocument(doc, "afterSave");
            if (manifest.Mode == "detach" && new FilteredWorksetCollector(doc).OfKind(WorksetKind.UserWorkset).Any(w => !string.IsNullOrEmpty(w.Owner)))
            {
                var central = doc.GetWorksharingCentralModelPath();
                if (doc.IsDetached || central.ServerPath || !SamePath(ModelPathUtils.ConvertModelPathToUserVisiblePath(central), outputPath) || !SamePath(doc.PathName, outputPath))
                    throw new InvalidOperationException("Освобождение владения разрешено только в новой центральной модели результата.");
                if (doc.IsModified || doc.IsModifiable) throw new InvalidOperationException("Перед освобождением владения есть несохранённые изменения или открытая транзакция. Автоматическая синхронизация не выполняется.");
                using var relinquish = new RelinquishOptions(true);
                using var access = new TransactWithCentralOptions();
                Call("RelinquishOwnership", () => WorksharingUtils.RelinquishOwnership(doc, relinquish, access));
                RecordDocument(doc, "afterRelinquish");
            }
            if (manifest.Mode == "detach" && new FilteredWorksetCollector(doc).OfKind(WorksetKind.UserWorkset).Any(w => !string.IsNullOrEmpty(w.Owner)))
                throw new InvalidOperationException("После сохранения и освобождения владения остались владельцы пользовательских рабочих наборов. Результат требует ручной проверки.");
            var target = new System.IO.FileInfo(outputPath);
            if (!target.Exists) throw new IOException("После сохранения файл результата отсутствует.");
            log.Write("modelVerified", "verification", new { outputPath, length = target.Exists ? target.Length : 0, target.LastWriteTimeUtc, note = "Сохранность элементов закрытых рабочих наборов и настройки при повторном открытии требуют отдельной проверки." });
            log.Write("probeCompleted", "finished", new { outputPath, outcome = "savedVerified" });
            Finish("savedVerified", null);
        }
        catch (Exception ex)
        {
            log.Write(manifest.Operation == "verify-detach" ? "verificationFailed" : "probeFailed", stage, new { outputPath, exception = ex.ToString(), note = manifest.Operation == "verify-detach" ? "Закрываются только временные фоновые документы проверки, без сохранения." : "Открытый документ автоматически не закрывается." });
            Finish("failed", ex.ToString());
        }
        finally
        {
            active = false;
            ui.DialogBoxShowing -= Dialog;
            ui.Application.FailuresProcessing -= Failures;
            Unsubscribe();
        }
    }

    private static object AssemblyEvidence(Assembly assembly)
    {
        try
        {
            var path = assembly.Location;
            var version = FileVersionInfo.GetVersionInfo(path);
            return new { assembly = assembly.FullName, path, fileVersion = version.FileVersion, productVersion = version.ProductVersion, sha256 = Contract.Hash(path) };
        }
        catch (Exception ex) { return new { assembly = assembly.FullName, error = ex.ToString() }; }
    }

    private void Call(string api, Action action)
    {
        stage = api;
        var watch = Stopwatch.StartNew();
        log!.Write("apiStarting", api, new { outputPath });
        action();
        log.Write("apiReturned", api, new { elapsedMs = watch.ElapsedMilliseconds, outputPath });
    }
    private void RecordDocument(Document doc, string when)
    {
        var states = new FilteredWorksetCollector(doc).OfKind(WorksetKind.UserWorkset).Select(w => new { id = w.Id.IntegerValue, w.Name, w.IsOpen, w.Owner, w.IsEditable }).ToArray();
        var central = doc.IsWorkshared && !doc.IsDetached ? ModelPathUtils.ConvertModelPathToUserVisiblePath(doc.GetWorksharingCentralModelPath()) : null;
        log!.Write("documentSnapshot", when, new { doc.Title, doc.PathName, doc.IsWorkshared, doc.IsDetached, doc.IsModified, centralPath = central, worksets = states });
    }
    private static bool SamePath(string a, string b) => string.Equals(a.Replace('\\', '/').TrimEnd('/'), b.Replace('\\', '/').TrimEnd('/'), StringComparison.OrdinalIgnoreCase);

    private void Dialog(object? sender, DialogBoxShowingEventArgs e)
    {
        if (!active) return;
        try
        {
            var message = e is TaskDialogShowingEventArgs task ? task.Message : e is MessageBoxShowingEventArgs box ? box.Message : null;
            log!.Write("awaitingUser", stage, new { e.DialogId, message, argsType = e.GetType().FullName, action = "manual", outputPath });
        }
        catch (Exception ex) { log!.Write("observerFailed", "dialog", new { exception = ex.ToString() }); }
    }
    private void Failures(object? sender, FailuresProcessingEventArgs e)
    {
        if (!active) return;
        try
        {
            var accessor = e.GetFailuresAccessor();
            foreach (var failure in accessor.GetFailureMessages())
            {
                var id = failure.GetFailureDefinitionId();
                log!.Write("failureObserved", stage, new
                {
                    failureDefinitionId = id.Guid, severity = failure.GetSeverity().ToString(), text = failure.GetDescriptionText(),
                    failingElementIds = failure.GetFailingElementIds().Select(i => i.Value).ToArray(),
                    hasResolutions = failure.HasResolutions(), action = "manual", outputPath
                });
                try
                {
                    var definition = Application.GetFailureDefinitionRegistry().FindFailureDefinition(id);
                    var resolutions = definition.GetApplicableResolutionTypes().Select(r => new { type = r.ToString(), caption = definition.GetResolutionCaption(r), available = failure.HasResolutionOfType(r) }).ToArray();
                    log.Write("failureResolutions", stage, new { failureDefinitionId = id.Guid, resolutions, defaultResolutionCaption = failure.HasResolutions() ? failure.GetDefaultResolutionCaption() : null });
                }
                catch (Exception ex) { log.Write("observerFailed", "resolutions", new { failureDefinitionId = id.Guid, exception = ex.ToString() }); }
            }
        }
        catch (Exception ex) { log!.Write("observerFailed", "failures", new { exception = ex.ToString() }); }
    }

    private void Finish(string outcome, string? error)
    {
        finished = true;
        if (manifest == null) return;
        try { Contract.WriteJson(Path.Combine(manifest.LogsDirectory, "session-1.result.json"), new SessionResult(manifest.RunId, 1, outcome, outputPath, error, DateTimeOffset.UtcNow)); }
        catch (Exception ex) { log?.Write("resultWriteFailed", "finished", new { exception = ex.ToString(), outcome, outputPath }); }
        Unsubscribe();
    }
    private void Unsubscribe()
    {
        if (controlled == null) return;
        controlled.Idling -= Idling;
        controlled.ControlledApplication.ApplicationInitialized -= Initialized;
    }
    public Result OnShutdown(UIControlledApplication application)
    {
        if (!finished && manifest != null) log?.Write("shutdownBeforeResult", stage);
        Unsubscribe();
        external?.Dispose();
        return Result.Succeeded;
    }
    private sealed class ProbeHandler(DiagnosticApplication owner) : IExternalEventHandler
    {
        public void Execute(UIApplication app) => owner.Execute(app);
        public string GetName() => "Revit Batch single-model diagnostic";
    }
}
