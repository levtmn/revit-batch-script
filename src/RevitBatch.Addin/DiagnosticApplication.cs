using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.ExceptionServices;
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
    private bool executing;
    private bool apiInProgress;
    private bool readyRecorded;
    private bool parallelContext;
    private bool ownsSessionClaim;
    private readonly object schedulerGate = new();
    private BackgroundPause? backgroundPause;
    private System.Threading.Timer? backgroundTimer;
    private string? bootstrapLogs;
    private string? bootstrapRunId;
    private ProbeQueue? queue;
    private ProbeQueueModel? currentModel;
    private SaveFaultEvidence? saveFaultEvidence;
    private bool saveFaultDialogObserved;
    private SaveAsFaultEvidence? saveAsFaultEvidence;
    private bool saveAsFaultDialogObserved;
    private Document? retainedSaveAsDocument;
    private DialogRuleDispatcher? dialogDispatcher;
    private MessageInspectionProbe? messageInspection;
    private SavedFailureVerification? savedVerification;
    private BatchReopenVerification? batchReopenVerification;
    private UiDefaultProbe? uiDefaultProbe;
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
            bootstrapLogs = Path.GetDirectoryName(Path.GetFullPath(path))!;
            parallelContext = File.Exists(Path.Combine(bootstrapLogs, "parallel-plan.json"));
            if (parallelContext)
            {
                bootstrapRunId = Contract.ReadJson<System.Text.Json.JsonElement>(Path.Combine(bootstrapLogs, "run-plan.json")).GetProperty("runId").GetString();
                log = new EventWriter(bootstrapLogs, bootstrapRunId!, "bootstrap-rejected-" + Environment.ProcessId);
            }
            manifest = Contract.ReadJson<SessionManifest>(path);
            parallelContext |= ParallelProbePlan.IsParallelOperation(manifest.Operation);
            if (parallelContext && log == null)
            {
                bootstrapRunId = manifest.RunId;
                log = new EventWriter(bootstrapLogs, bootstrapRunId, "bootstrap-rejected-" + Environment.ProcessId, manifest.SessionIndex);
            }
            if (!parallelContext) log = new EventWriter(manifest.LogsDirectory, manifest.RunId, manifest.SessionName, manifest.SessionIndex);
            if (parallelContext && !ParallelProbePlan.IsParallelOperation(manifest.Operation)) throw new InvalidDataException("Операция не соответствует двухпроцессному заданию.");
            manifest.Validate(token, Contract.BuildId, path);
            using var process = Process.GetCurrentProcess();
            var exe = process.MainModule!.FileName;
            var fileVersion = FileVersionInfo.GetVersionInfo(exe).FileVersion;
            if (fileVersion != Contract.RevitVersion) throw new InvalidOperationException("Неверная сборка Revit: " + fileVersion);
            SessionClaim.Write(manifest, process.Id, new DateTimeOffset(process.StartTime.ToUniversalTime()));
            ownsSessionClaim = true;
            if (parallelContext) log = new EventWriter(manifest.LogsDirectory, manifest.RunId, manifest.SessionName, manifest.SessionIndex);
            log!.Write("bootstrapValidated", "bootstrap", new { exe, fileVersion, pid = process.Id, processStart = process.StartTime.ToUniversalTime(), assembly = Assembly.GetExecutingAssembly().Location });
            if (manifest.DimensionRules != null && !log.WriteConfirmed("dimensionRuleLoaded", "bootstrap", new { sha256=manifest.DimensionRules.Sha256, rule=DimensionResolution.Parse(manifest.DimensionRules) }))
                throw new IOException("Не удалось записать загрузку правила размеров; автоматическое действие отменено.");
            if (manifest.CoordinationRules != null && !log.WriteConfirmed("coordinationRuleLoaded", "bootstrap", new { sha256=manifest.CoordinationRules.Sha256, rule=CoordinationResolution.Parse(manifest.CoordinationRules) }))
                throw new IOException("Не удалось записать загрузку правила координаций; автоматическое действие отменено.");
            if (manifest.DialogRules != null)
            {
                dialogDispatcher = new DialogRuleDispatcher(manifest.DialogRules);
                var rules = manifest.DialogRules.Parse().Rules;
                log.Write("dialogRulesLoaded", "rules", new { manifest.DialogRules.Sha256, ruleCount = rules.Length, enabledRuleIds = rules.Where(r => r.Enabled).Select(r => r.Id).ToArray() });
            }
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
        lock (schedulerGate)
        {
            if (finished || !initialized || executing || backgroundPause != null || uiDefaultProbe != null && !uiDefaultProbe.Ready) return;
            e.SetRaiseWithoutDelay();
            if (!scheduled) Schedule();
        }
    }
    private void Schedule()
    {
        lock (schedulerGate)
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
    }

    // Only Raise is called on the timer thread. All document/API inspection runs in Execute.
    private void WakeBackground(object? state)
    {
        lock (schedulerGate)
        {
            if (finished || executing || scheduled || external == null || backgroundPause is { Due: false } ||
                (backgroundPause == null && queue?.IsComplete != false)) return;
            try
            {
                var request = external.Raise();
                log!.Write(backgroundPause == null ? "externalEventRaised" : "backgroundExternalEventRaised", "background", new { result = request.ToString(), elapsedMs = backgroundPause?.ElapsedMs });
                scheduled = request is ExternalEventRequest.Accepted or ExternalEventRequest.Pending;
                if (!scheduled) { backgroundTimer?.Dispose(); log.Write("backgroundWakeFailed", "background", new { result = request.ToString() }); }
            }
            catch (Exception ex) { backgroundTimer?.Dispose(); log?.Write("backgroundWakeFailed", "background", new { exception = ex.ToString() }); }
        }
    }

    private void BackgroundHeartbeat(UIApplication ui)
    {
        var pause = backgroundPause!;
        var complete = pause.Sample();
        var elapsed = pause.SampledElapsedMs;
        var documents = ui.Application.Documents.Cast<Document>().Where(d => !d.IsLinked).Select(d => new ProbeOpenDocument(d.Title, d.PathName,
            d.IsModified, d.IsReadOnly, d.IsDetached, d.IsWorkshared,
            d.IsWorkshared && !d.IsDetached ? ModelPathUtils.ConvertModelPathToUserVisiblePath(d.GetWorksharingCentralModelPath()) : null, false)).ToArray();
        log!.Write("backgroundHeartbeat", "background", new { elapsedMs = elapsed, documents });
        var expected = Path.Combine(manifest!.RunDirectory, queue!.Models[0].OutputFileName);
        if (documents.Length != 1 || !SamePath(documents[0].PathName, expected) || documents[0].IsModified || documents[0].IsReadOnly || documents[0].IsDetached || !documents[0].IsWorkshared ||
            documents[0].CentralPath == null || !string.Equals(RsnPath.Parse(documents[0].CentralPath!).Normalized, manifest.SequenceSources[0], StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Во время фоновой паузы изменилось состояние первой модели. См. TXT.");
        if (!complete) return;
        lock (schedulerGate) backgroundPause = null; // Timer also wakes model two if no further Idling arrives.
        log.Write("backgroundWaitCompleted", "background", new { elapsedMs = elapsed });
    }

    private void Execute(UIApplication ui)
    {
        lock (schedulerGate)
        {
            if (finished || executing || manifest == null || log == null) return;
            executing = true;
            scheduled = false;
        }
        var observersAttached = false;
        try
        {
            var app = ui.Application;
            if (!readyRecorded)
            {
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
                readyRecorded = true;
            }
            if (manifest.Operation is UiDefault.Operation or UiSelection.Operation or UiChoice.Operation or UiOpenMenu.Operation)
            {
                stage = "uiDefault";
                if (uiDefaultProbe == null)
                {
                    uiDefaultProbe = new UiDefaultProbe(ui, manifest, log, Schedule);
                    uiDefaultProbe.Start();
                    return;
                }
                if (!uiDefaultProbe.Ready) return;
                stage = "uiDefaultCompletion";
                uiDefaultProbe.Complete();
                outputPath = null;
                Finish(manifest.Operation == UiOpenMenu.Operation ? "uiOpenMenuInspected" : manifest.Operation is UiSelection.Operation or UiChoice.Operation ? "uiSelectionInspected" : "uiDefaultObserved", null);
                return;
            }
            if (backgroundPause != null) { stage = "backgroundHeartbeat"; BackgroundHeartbeat(ui); return; }
            observersAttached = true;
            ui.DialogBoxShowing += Dialog;
            app.FailuresProcessing += Failures;
            active = true;
            if (MessageInspection.IsOperation(manifest.Operation))
            {
                currentModel = new ProbeQueueModel(1, manifest.SourcePath, "");
                outputPath = null;
                messageInspection = new MessageInspectionProbe(ui, manifest, log);
                messageInspection.Run(ui, Call);
                Finish(manifest.Operation==CoordinationResolution.Operation ? "coordinationProbeCompleted" : manifest.Operation==DimensionResolution.Operation ? "dimensionProbeCompleted" : "messagesInspected", null);
                return;
            }
            if (manifest.Operation == SavedFailures.Operation)
            {
                savedVerification = new SavedFailureVerification(ui, manifest, log, Call, model =>
                {
                    currentModel = new ProbeQueueModel(model.Index, model.SourcePath, Path.GetFileName(model.OutputPath));
                    outputPath = model.OutputPath;
                });
                savedVerification.Run();
                outputPath = null;
                Finish("savedFailuresVerified", null);
                return;
            }
            if (manifest.Operation == BatchReopenCheck.Operation)
            {
                batchReopenVerification = new BatchReopenVerification(ui, manifest, log, Call, model =>
                {
                    currentModel = new ProbeQueueModel(model.ModelIndex, model.SourcePath, Path.GetFileName(model.OutputPath));
                    outputPath = model.OutputPath;
                });
                batchReopenVerification.Run();
                outputPath = null;
                Finish("batchReopenVerified", null);
                return;
            }
            if (manifest.Operation == "verify-detach")
            {
                outputPath = manifest.Verification!.OutputPath;
                var comparison = new DetachedVerification(ui, manifest, log, Call).Run();
                var outcome = comparison.Passed ? "contentVerified" : "verificationMismatch";
                log.Write(comparison.Passed ? "verificationCompleted" : "verificationFailed", "finished", new { outputPath, outcome, comparison.Issues });
                Finish(outcome, comparison.Passed ? null : string.Join("\n", comparison.Issues));
                return;
            }
            if (manifest.Operation is "probe-sequence" or "probe-save-failure" or "probe-saveas-failure" or ParallelQueueProbe.Operation or ParallelQueueProbe.ThreeOperation or BackgroundProbe.Operation or BatchLocal.Operation or BatchLocal.OptionsOperation or BatchLocal.RulesOperation or BatchFailures.Operation)
            {
                if (queue == null)
                {
                    var queueDocumentsBefore = app.Documents.Cast<Document>().Count(d => !d.IsLinked);
                    if ((parallelContext ? queueDocumentsBefore : app.Documents.Size) != 0) throw new InvalidOperationException("Последовательный Probe требует пустой новый сеанс Revit.");
                    if (parallelContext) log.Write("parallelQueueStarted", "queue", new { documentsBefore = queueDocumentsBefore, manifest.SequenceSources });
                    var user = string.IsNullOrWhiteSpace(app.Username) ? Environment.UserName : app.Username;
                    queue = BatchLocal.IsOperation(manifest.Operation)
                        ? new ProbeQueue(BatchLocal.Models(ParallelProbePlan.Load(manifest.RunDirectory), manifest.SessionIndex, user))
                        : new ProbeQueue(manifest.SequenceSources, user, manifest.Mode);
                    log.Write("sequencePlanned", "queue", new { models = queue.Models, revitUser = user, automaticDialogActions = manifest.DialogRules != null, manifest.SaveFailureModelIndex });
                    WriteQueueProgress();
                }
                var result = queue.Advance(model =>
                {
                    currentModel = model;
                    outputPath = null;
                    log.Write("sequenceModelStarting", "queue", new { modelIndex = model.Index, model.SourcePath, model.OutputFileName });
                    if (BatchLocal.IsOperation(manifest.Operation))
                    {
                        stage = "outputPlanning";
                        log.Write("batchOutputReserved", "output", BatchLocal.ReserveOutput(ParallelProbePlan.Load(manifest.RunDirectory), manifest.SessionIndex, model.Index, app.Username, model.OutputFileName));
                    }
                    try { return RunProbe(ui, model.SourcePath, model.OutputFileName); }
                    finally { if (manifest.Operation==BatchFailures.Operation) messageInspection=null; }
                });
                log.Write("sequenceModelFinished", "queue", new { modelIndex = result.Model.Index, result, failedStage = result.Error == null ? null : stage, attemptedOutputPath = outputPath, note = "Открытый документ автоматически не закрывается." });
                WriteQueueProgress();
                if (saveFaultEvidence is { CleanupError: not null } || saveFaultEvidence is { Armed: true, AttributesRestored: false })
                    throw new IOException("После тестового отказа не подтверждено восстановление файла. Очередь остановлена; см. TXT.");
                if (saveAsFaultEvidence is { SetupError: not null } || saveAsFaultEvidence is { CleanupError: not null } || saveAsFaultEvidence is { Armed: true, CollisionRemoved: false } || saveAsFaultEvidence?.UnexpectedEntries.Length > 0)
                    throw new IOException("Не удалось подготовить или завершить тест SaveAs: удаление собственной папки не подтверждено либо найден неожиданный результат. Очередь остановлена; см. TXT.");
                if (!queue.IsComplete)
                {
                    if (manifest.Operation == BackgroundProbe.Operation && result.Outcome == "savedVerified")
                    {
                        lock (schedulerGate)
                        {
                            backgroundPause = new BackgroundPause(() => Environment.TickCount64);
                            log.Write("backgroundWaitStarted", "background", new { waitSeconds = BackgroundProbe.WaitSeconds, heartbeatSeconds = BackgroundProbe.HeartbeatSeconds });
                            backgroundTimer = new System.Threading.Timer(WakeBackground, null, 1000, 1000);
                        }
                    }
                    return; // Timer wakes the background pause; otherwise Idling schedules the next model.
                }
                var documents = app.Documents.Cast<Document>().Where(d => !parallelContext || !d.IsLinked).Select(d => new ProbeOpenDocument(d.Title, d.PathName, d.IsModified, d.IsReadOnly,
                    d.IsDetached, d.IsWorkshared, d.IsWorkshared && !d.IsDetached ? ModelPathUtils.ConvertModelPathToUserVisiblePath(d.GetWorksharingCentralModelPath()) : null,
                    retainedSaveAsDocument is { IsValidObject: true } && d.Equals(retainedSaveAsDocument))).ToArray();
                var missing = queue.Results.Where(r => r.Outcome == "savedVerified" && !documents.Any(d => SamePath(d.PathName, r.OutputPath!))).Select(r => r.Model.Index).ToArray();
                log.Write("sequenceDocumentsChecked", "verification", new { documents, missingSuccessfulModels = missing });
                if (parallelContext) log.Write("parallelQueueDocumentsChecked", "verification", new { mainDocuments = documents.Length, linkedDocuments = app.Documents.Cast<Document>().Count(d => d.IsLinked) });
                var passed = queue.Passed && missing.Length == 0 && (!parallelContext || documents.Length == queue.Models.Count && documents.All(d => !d.IsModified && !d.IsReadOnly));
                if (manifest.Operation == "probe-save-failure")
                {
                    var check = SaveFailureCheck.Evaluate(saveFaultEvidence, queue.Results, documents);
                    Contract.WriteJson(Path.Combine(manifest.LogsDirectory, "save-failure-check.json"), check);
                    log.Write("saveFailureProbeChecked", "verification", check);
                    passed = false; // An expected failed Save never becomes a successful queue.
                }
                if (manifest.Operation == "probe-saveas-failure")
                {
                    var check = SaveAsFailureCheck.Evaluate(saveAsFaultEvidence, queue.Results, documents);
                    Contract.WriteJson(Path.Combine(manifest.LogsDirectory, "saveas-failure-check.json"), check);
                    log.Write("saveAsFailureProbeChecked", "verification", check);
                    passed = false;
                }
                log.Write(passed ? "sequenceCompleted" : "sequenceFailed", "finished", new { results = queue.Results, missingSuccessfulModels = missing, outcome = passed ? "sequenceVerified" : "sequenceIncomplete" });
                outputPath = null;
                Finish(passed ? "sequenceVerified" : "sequenceIncomplete", passed ? null : "Не все модели сохранены и оставлены открытыми. См. результаты каждой модели и sequence-progress.json.");
                return;
            }
            var documentsBefore = 0;
            if (parallelContext)
            {
                documentsBefore = app.Documents.Cast<Document>().Count(d => !d.IsLinked);
                if (documentsBefore != 0) throw new InvalidOperationException("Двухпроцессный Probe требует пустой новый сеанс.");
            }
            outputPath = RunProbe(ui, manifest.SourcePath);
            if (parallelContext)
            {
                var mainDocuments = app.Documents.Cast<Document>().Where(d => !d.IsLinked).ToArray();
                var ownDocumentPresent = mainDocuments.Any(d => SamePath(d.PathName, outputPath));
                log.Write("parallelDocumentsChecked", "verification", new { documentsBefore, documentsAfter = mainDocuments.Length, ownDocumentPresent,
                    linkedDocuments = app.Documents.Cast<Document>().Count(d => d.IsLinked) });
                if (mainDocuments.Length != 1 || !ownDocumentPresent) throw new InvalidOperationException("В сеансе не подтверждена только его основная модель.");
            }
            log.Write("probeCompleted", "finished", new { outputPath, outcome = "savedVerified" });
            Finish("savedVerified", null);
        }
        catch (Exception ex)
        {
            log.Write(MessageInspection.IsOperation(manifest.Operation) ? "messageInspectionFailed" : manifest.Operation == "verify-detach" ? "verificationFailed" : manifest.Operation is "probe-sequence" or "probe-save-failure" or "probe-saveas-failure" or ParallelQueueProbe.Operation or ParallelQueueProbe.ThreeOperation or BackgroundProbe.Operation or BatchLocal.Operation or BatchLocal.OptionsOperation or BatchLocal.RulesOperation or BatchFailures.Operation ? "sequenceFailed" : "probeFailed", stage, new { outputPath, exception = ex.ToString(), note = manifest.Operation == "verify-detach" ? "Закрываются только временные фоновые документы проверки, без сохранения." : "Открытый документ автоматически не закрывается." });
            Finish("failed", ex.ToString());
        }
        finally
        {
            lock (schedulerGate) executing = false;
            active = false;
            if (observersAttached)
            {
                ui.DialogBoxShowing -= Dialog;
                ui.Application.FailuresProcessing -= Failures;
            }
            if (finished) Unsubscribe();
        }
    }

    private void WriteQueueProgress()
    {
        var manifest = this.manifest!; var queue = this.queue!;
        if (manifest.Operation is ParallelQueueProbe.Operation or ParallelQueueProbe.ThreeOperation or BackgroundProbe.Operation or BatchLocal.Operation or BatchLocal.OptionsOperation or BatchLocal.RulesOperation or BatchFailures.Operation)
            Contract.WriteJson(Path.Combine(manifest.LogsDirectory, manifest.SessionName + ".sequence-progress.json"),
                new ParallelQueueCheckpoint(manifest.RunId, manifest.SessionIndex, queue.Models.ToArray(), queue.Results.ToArray(), queue.IsComplete, queue.Passed));
        else Contract.WriteJson(Path.Combine(manifest.LogsDirectory, "sequence-progress.json"),
            new ProbeQueueProgress(manifest.RunId, queue.Models.ToArray(), queue.Results.ToArray(), queue.IsComplete, queue.Passed));
    }

    private string RunProbe(UIApplication ui, string sourcePath, string? plannedOutputName = null)
    {
        stage = "modelPreparation";
        var manifest = this.manifest!;
        var log = this.log!;
        var app = ui.Application;
        var source = RsnPath.Parse(sourcePath);
        var user = string.IsNullOrWhiteSpace(app.Username) ? Environment.UserName : app.Username;
        outputPath = Path.Combine(manifest.RunDirectory, plannedOutputName ?? source.OutputName(manifest.Mode, user));
        if (outputPath.Length > 220) throw new IOException("Путь результата длиннее 220 символов: консервативный предел прототипа с запасом для _backup.");
        if (File.Exists(outputPath) || Directory.Exists(outputPath)) throw new IOException("Файл результата уже существует: " + outputPath);
        var serverPath = ModelPathUtils.ConvertUserVisiblePathToModelPath(source.Normalized);
        if (!serverPath.ServerPath) throw new InvalidOperationException("Путь не распознан Revit как серверный.");
        using var options = new OpenOptions { Audit = manifest.Audit, DetachFromCentralOption = manifest.Mode == "local" ? DetachFromCentralOption.DoNotDetach : DetachFromCentralOption.DetachAndPreserveWorksets };
        using var worksets = new WorksetConfiguration(manifest.OpenAllWorksets ? WorksetConfigurationOption.OpenAllWorksets : WorksetConfigurationOption.CloseAllWorksets);
        options.SetOpenWorksetsConfiguration(worksets);
        log.Write("options", "open", new { modelIndex = currentModel?.Index, sourcePath = source.Normalized, outputPath, manifest.Mode, manifest.Audit, manifest.OpenAllWorksets, revitUser = user, detachAndPrompt = false, overwrite = false, automaticDialogActions = manifest.DialogRules != null });
        ModelPath openPath;
        if (manifest.Mode == "local")
        {
            openPath = ModelPathUtils.ConvertUserVisiblePathToModelPath(outputPath);
            Call("CreateNewLocal", () => WorksharingUtils.CreateNewLocal(serverPath, openPath));
        }
        else openPath = serverPath;
        if (manifest.Operation==BatchFailures.Operation)
        {
            messageInspection=new MessageInspectionProbe(ui,manifest,log,currentModel!,outputPath);
            messageInspection.BeginBatch();
        }
        UIDocument? opened = null;
        Call("OpenAndActivateDocument", () => opened = ui.OpenAndActivateDocument(openPath, options, false));
        var doc = opened!.Document;
        if (manifest.Operation==BatchFailures.Operation) messageInspection!.RecordBatch(doc,"afterOpen");
        RecordDocument(doc, "afterOpen");
        if (!doc.IsWorkshared) throw new InvalidOperationException("Открытая модель не поддерживает совместную работу.");
        if (new FilteredWorksetCollector(doc).OfKind(WorksetKind.UserWorkset).Any(w => w.IsOpen != manifest.OpenAllWorksets)) throw new InvalidOperationException("Фактическое состояние пользовательских рабочих наборов не соответствует выбору.");
        if (manifest.Mode == "local")
        {
            var central = doc.GetWorksharingCentralModelPath();
            if (doc.IsDetached || !central.ServerPath || !SamePath(ModelPathUtils.ConvertModelPathToUserVisiblePath(central), source.Normalized)) throw new InvalidOperationException("Локальная копия не связана с исходной центральной моделью.");
            using var save = new SaveOptions();
            if ((manifest.Operation == "probe-save-failure" || manifest.Operation == BatchFailures.Operation) && currentModel is { } faultModel && faultModel.Index == manifest.SaveFailureModelIndex)
            {
                if (!SamePath(doc.PathName, outputPath) || doc.IsDetached || !central.ServerPath || doc.IsReadOnly || doc.IsModifiable)
                    throw new InvalidOperationException("Тестовый отказ разрешён только в новой открытой локальной копии без транзакции.");
                var attempt = ReadOnlySaveFault.Run(manifest.RunDirectory, outputPath, () => Call("Save", () => doc.Save(save)), evidence =>
                {
                    evidence = evidence with { SaveDialogObserved = saveFaultDialogObserved };
                    saveFaultEvidence = evidence;
                    log.Write(evidence.Phase == "armed" ? "saveFaultArmed" : "saveFaultFinished", "testFaultInjection", new { modelIndex = faultModel.Index, sourcePath = source.Normalized, evidence });
                    try { Contract.WriteJson(Path.Combine(manifest.LogsDirectory, "save-failure-evidence.json"), evidence); }
                    catch (Exception ex) { saveFaultEvidence = evidence with { SetupError = ex.ToString() }; throw; }
                });
                RecordDocument(doc, "afterInjectedSaveAttempt");
                if (attempt.Evidence.CleanupError != null || !attempt.Evidence.AttributesRestored)
                    throw new IOException("Исходные атрибуты файла после теста не восстановлены или не проверены; см. TXT.");
                if (attempt.SaveException != null) ExceptionDispatchInfo.Capture(attempt.SaveException).Throw();
                throw new InvalidOperationException("Ожидаемый отказ Save не получен. Тест не подтверждён; см. save-failure-evidence.json.");
            }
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
            if (manifest.Operation is BatchLocal.OptionsOperation or BatchLocal.RulesOperation or BatchFailures.Operation)
                log.Write("saveAsOptions", "SaveAs", new { modelIndex = currentModel?.Index, outputPath, sharing.SaveAsCentral,
                    openWorksetsDefault = sharing.OpenWorksetsDefault.ToString(), save.OverwriteExistingFile, detachFromCentral = options.DetachFromCentralOption.ToString() });
            if ((manifest.Operation == "probe-saveas-failure" || manifest.Operation == BatchFailures.Operation) && currentModel is { } faultModel && faultModel.Index == manifest.SaveFailureModelIndex)
            {
                if (!doc.IsWorkshared || !doc.IsDetached || doc.IsReadOnly || doc.IsModifiable)
                    throw new InvalidOperationException("Тестовый отказ SaveAs разрешён только в открытом отсоединённом документе с рабочими наборами без транзакции.");
                retainedSaveAsDocument = doc;
                stage = "testFaultInjection";
                var attempt = DirectorySaveAsFault.Run(manifest.RunDirectory, outputPath, () => Call("SaveAs", () => doc.SaveAs(outputPath, save)), evidence =>
                {
                    evidence = evidence with { SaveAsDialogObserved = saveAsFaultDialogObserved };
                    saveAsFaultEvidence = evidence;
                    log.Write(evidence.Phase == "preparing" ? "saveAsFaultPreparing" : evidence.Phase == "armed" ? "saveAsFaultArmed" : "saveAsFaultFinished", "testFaultInjection", new { modelIndex = faultModel.Index, sourcePath = source.Normalized, evidence });
                    try { Contract.WriteJson(Path.Combine(manifest.LogsDirectory, "saveas-failure-evidence.json"), evidence); }
                    catch (Exception ex) { saveAsFaultEvidence = evidence with { SetupError = ex.ToString() }; throw; }
                });
                RecordDocument(doc, "afterInjectedSaveAsAttempt");
                if (attempt.Evidence.CleanupError != null || !attempt.Evidence.CollisionRemoved || attempt.Evidence.UnexpectedEntries.Length != 0)
                    throw new IOException("Собственная тестовая папка SaveAs не удалена или найден неожиданный результат. Содержимое сохранено; см. TXT.");
                if (attempt.SaveAsException != null) ExceptionDispatchInfo.Capture(attempt.SaveAsException).Throw();
                throw new InvalidOperationException("Ожидаемый отказ SaveAs не получен. Тест не подтверждён; см. saveas-failure-evidence.json.");
            }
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
        if (manifest.Operation==BatchFailures.Operation) messageInspection!.RecordBatch(doc,"afterSave");
        log.Write("modelVerified", "verification", new { modelIndex = currentModel?.Index, sourcePath = source.Normalized, outputPath, length = target.Exists ? target.Length : 0, target.LastWriteTimeUtc, note = "Сохранность элементов закрытых рабочих наборов и настройки при повторном открытии требуют отдельной проверки." });
        return outputPath;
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
        log!.Write("apiStarting", api, new { modelIndex = currentModel?.Index, sourcePath = currentModel?.SourcePath, outputPath });
        apiInProgress = true;
        try { action(); }
        finally { apiInProgress = false; }
        log.Write("apiReturned", api, new { modelIndex = currentModel?.Index, sourcePath = currentModel?.SourcePath, elapsedMs = watch.ElapsedMilliseconds, outputPath });
    }
    private void RecordDocument(Document doc, string when)
    {
        var states = new FilteredWorksetCollector(doc).OfKind(WorksetKind.UserWorkset).Select(w => new { id = w.Id.IntegerValue, w.Name, w.IsOpen, w.Owner, w.IsEditable }).ToArray();
        var central = doc.IsWorkshared && !doc.IsDetached ? ModelPathUtils.ConvertModelPathToUserVisiblePath(doc.GetWorksharingCentralModelPath()) : null;
        log!.Write("documentSnapshot", when, new { modelIndex = currentModel?.Index, sourcePath = currentModel?.SourcePath, doc.Title, doc.PathName, doc.IsWorkshared, doc.IsDetached, doc.IsModified, doc.IsReadOnly, centralPath = central, worksets = states });
    }
    private static bool SamePath(string a, string b) => string.Equals(a.Replace('\\', '/').TrimEnd('/'), b.Replace('\\', '/').TrimEnd('/'), StringComparison.OrdinalIgnoreCase);

    private void Dialog(object? sender, DialogBoxShowingEventArgs e)
    {
        if (!active) return;
        if (manifest is { SaveFailureModelIndex: not null } && currentModel?.Index == manifest.SaveFailureModelIndex && stage == "Save") saveFaultDialogObserved = true;
        if (manifest is { SaveFailureModelIndex: not null } && currentModel?.Index == manifest.SaveFailureModelIndex && stage == "SaveAs") saveAsFaultDialogObserved = true;
        try
        {
            var message = e is TaskDialogShowingEventArgs task ? task.Message : e is MessageBoxShowingEventArgs box ? box.Message : null;
            var context = new DialogActionContext(manifest!.Operation, stage, ownsSessionClaim, active, executing, apiInProgress, finished, currentModel?.Index, currentModel?.SourcePath, outputPath);
            var released = !manifest.ParallelRules || ParallelRuleProbe.Wait(manifest, context, e.DialogId, e is TaskDialogShowingEventArgs, log!);
            if (released && dialogDispatcher?.TryApply(context, e.DialogId, e is TaskDialogShowingEventArgs, message, log!, code => e.OverrideResult(code)) == true) return;
            log!.Write("awaitingUser", stage, new { modelIndex = currentModel?.Index, sourcePath = currentModel?.SourcePath, e.DialogId, message, argsType = e.GetType().FullName, action = "manual", outputPath });
        }
        catch (Exception ex) { log!.Write("observerFailed", "dialog", new { exception = ex.ToString() }); }
    }
    private void Failures(object? sender, FailuresProcessingEventArgs e)
    {
        if (!active) return;
        try
        {
            if (manifest!.Operation == BatchReopenCheck.Operation)
            {
                if (batchReopenVerification == null) throw new InvalidOperationException("Нет области проверки пакетных файлов.");
                batchReopenVerification.Observe(e); return;
            }
            if (manifest!.Operation == SavedFailures.Operation)
            {
                if (savedVerification == null) throw new InvalidOperationException("Нет области проверки сохранённых файлов.");
                savedVerification.Observe(e); return;
            }
            var accessor = e.GetFailuresAccessor();
            if (MessageInspection.IsOperation(manifest!.Operation) || manifest.Operation==BatchFailures.Operation && stage=="OpenAndActivateDocument")
            {
                if (messageInspection==null) throw new InvalidOperationException("Нет области текущей модели для сообщения.");
                messageInspection.Observe(accessor, new FailureObservationContext(manifest.Operation, stage, ownsSessionClaim,
                    active, executing, apiInProgress, finished, false, currentModel?.Index??1,
                    manifest.Operation==BatchFailures.Operation?currentModel?.SourcePath:null,manifest.Operation==BatchFailures.Operation?outputPath:null), e);
                return;
            }
            foreach (var failure in accessor.GetFailureMessages())
            {
                var id = failure.GetFailureDefinitionId();
                log!.Write("failureObserved", stage, new
                {
                    modelIndex = currentModel?.Index, sourcePath = currentModel?.SourcePath, failureDefinitionId = id.Guid, severity = failure.GetSeverity().ToString(), text = failure.GetDescriptionText(),
                    failingElementIds = failure.GetFailingElementIds().Select(i => i.Value).ToArray(),
                    hasResolutions = failure.HasResolutions(), action = "manual", outputPath
                });
                try
                {
                    var definition = Application.GetFailureDefinitionRegistry().FindFailureDefinition(id);
                    var resolutions = definition.GetApplicableResolutionTypes().Select(r => new { type = r.ToString(), caption = definition.GetResolutionCaption(r), available = failure.HasResolutionOfType(r) }).ToArray();
                    log.Write("failureResolutions", stage, new { modelIndex = currentModel?.Index, sourcePath = currentModel?.SourcePath, failureDefinitionId = id.Guid, resolutions, defaultResolutionCaption = failure.HasResolutions() ? failure.GetDefaultResolutionCaption() : null });
                }
                catch (Exception ex) { log.Write("observerFailed", "resolutions", new { failureDefinitionId = id.Guid, exception = ex.ToString() }); }
            }
        }
        catch (Exception ex) { log!.Write(manifest!=null && MessageInspection.IsOperation(manifest.Operation) ? "messageInspectionObserverFailed" : "observerFailed", "failures", new { exception = ex.ToString() }); }
    }

    private void Finish(string outcome, string? error)
    {
        lock (schedulerGate) { finished = true; backgroundTimer?.Dispose(); backgroundTimer = null; backgroundPause = null; }
        if (parallelContext && !ownsSessionClaim)
        {
            try
            {
                using var process = Process.GetCurrentProcess();
                Contract.WriteJson(Path.Combine(bootstrapLogs!, "bootstrap-rejection-" + process.Id + ".json"),
                    new { runId = bootstrapRunId, sessionIndex = manifest?.SessionIndex, pid = process.Id, startedUtc = process.StartTime.ToUniversalTime(), error });
            }
            catch (Exception ex) { log?.Write("rejectionWriteFailed", "bootstrap", new { exception = ex.ToString() }); }
            return; // An unclaimed process cannot overwrite the owning process's result.
        }
        uiDefaultProbe?.Dispose();
        if (manifest == null) return;
        try { Contract.WriteJson(Path.Combine(manifest.LogsDirectory, manifest.SessionName + ".result.json"), new SessionResult(manifest.RunId, manifest.SessionIndex, outcome, outputPath, error, DateTimeOffset.UtcNow)); }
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
        lock (schedulerGate) { finished = true; backgroundTimer?.Dispose(); backgroundTimer = null; }
        uiDefaultProbe?.Dispose();
        Unsubscribe();
        lock (schedulerGate) external?.Dispose();
        return Result.Succeeded;
    }
    private sealed class ProbeHandler(DiagnosticApplication owner) : IExternalEventHandler
    {
        public void Execute(UIApplication app) => owner.Execute(app);
        public string GetName() => "Revit Batch diagnostic scheduler";
    }
}
