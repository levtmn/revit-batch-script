using System.Diagnostics;
using System.Text;
using System.Text.Json;
using RevitBatch.Core;
using RevitBatch.Launcher;

internal static class ParallelRuleTests
{
    private const string Good = """{"schemaVersion":1,"rules":[{"id":"links","mechanism":"dialog","dialogId":"TaskDialog_Unresolved_References","action":"overrideResult","result":1002,"enabled":true,"description":"synthetic known rule"}]}""";
    public static IEnumerable<(string Name, Func<Task> Run)> Cases()
    {
        yield return Case("Parallel rule probe binds two known sources fixed options marker and every manifest", dir =>
        {
            var p = Setup(dir); p.Validate();
            foreach (var i in new[] { 1, 2 }) { var m = Manifest(p, i); m.Validate(m.Token, Contract.BuildId, FileOf(p, m.SessionName + ".manifest.json")); Throws(() => (m with { ParallelRules = false }).Validate(m.Token, Contract.BuildId, FileOf(p, m.SessionName + ".manifest.json"))); }
            Throws(() => (p with { BatchOptions = false }).Validate());
            Throws(() => (p with { Batch = p.Batch! with { Audit = true } }).Validate());
            Throws(() => ParallelRuleProbe.ValidateRules(Rules(dir, Good.Replace("1002", "1001"))));
            Throws(() => ParallelRuleProbe.ValidateDocument(BatchListParser.Parse(Encoding.UTF8.GetBytes(ParallelRuleProbe.Source(1)), "x")));
            var root = File.ReadAllText(FileOf(p, "run-plan.json")); File.WriteAllText(FileOf(p, "run-plan.json"), root.Replace("\"parallelRules\":true", "\"parallelRules\":false")); Throws(() => ParallelProbePlan.Load(p.RunDirectory));
            File.WriteAllText(FileOf(p, "run-plan.json"), root); File.Delete(FileOf(p, ParallelRuleProbe.MarkerFile)); Throws(() => ParallelProbePlan.Load(p.RunDirectory));
        });
        yield return Case("One arrival cannot release either diagnostic callback", dir =>
        {
            var p = Setup(dir); Begin(p, 1); var monitor = Monitor(p);
            Check(!ParallelRuleProbe.TryRelease(p, monitor) && !File.Exists(ParallelRuleProbe.FileOf(p)) && !File.Exists(monitor.PrimaryPath));
        });
        yield return Case("Both owned pending callbacks release once and complete two independent queues", dir =>
        {
            var p = Setup(dir); Begin(p, 1); Begin(p, 2); var monitor = Monitor(p);
            Check(ParallelRuleProbe.TryRelease(p, monitor)); Finish(p, 1); Finish(p, 2); Observe(p, monitor);
            var result = ParallelProbeReview.Evaluate(p.RunDirectory);
            Check(result.Passed && result.ParallelRules?.Passed == true, JsonSerializer.Serialize(result, Contract.Json));
            Throws(() => ParallelRuleProbe.TryRelease(p, monitor));
            var report = File.ReadAllText(ReportExporter.Export(p.RunDirectory));
            Check(report.Contains("Два сообщения о недоступных связях") && report.Contains(ParallelRuleProbe.ReleaseFile) && report.Contains("SYNTHETIC RULE JOURNAL 2") && !report.Contains(Manifest(p, 1).Token));
        });
        yield return Case("Live reads ignore an incomplete append but never invent the missing second callback", dir =>
        {
            var p = Setup(dir); Begin(p, 1); var second = Begin(p, 2, false); var monitor = Monitor(p);
            File.AppendAllText(FileOf(p, "session-2.events.jsonl"), "{\"schemaVersion\":1");
            Check(!ParallelRuleProbe.TryRelease(p, monitor) && !File.Exists(ParallelRuleProbe.FileOf(p)));
            var model = BatchLocal.Models(p, 2, "Ewg").Single();
            Add(p, 2, second, "ruleParallelDialogReady", "OpenAndActivateDocument", new { modelIndex = 1, sourcePath = model.SourcePath,
                outputPath = Path.Combine(p.RunDirectory, model.OutputFileName), dialogId = RuleRemovalProbe.DialogId,
                argsType = "Autodesk.Revit.UI.Events.TaskDialogShowingEventArgs", rulesSha256 = p.DialogRules!.Sha256 });
            Write(p, 2, second); Check(ParallelRuleProbe.TryRelease(p, monitor));
            File.AppendAllText(FileOf(p, "session-2.events.jsonl"), "{\"schemaVersion\":1");
            Throws(() => ParallelProbeReview.Events(p.RunDirectory, p.RunId, "session-2"));
            Check(!ParallelProbeReview.Evaluate(p.RunDirectory).Passed); // Final review remains strict.
        });
        yield return Case("Release rejects foreign callback scope identity type hash and returned opening", dir =>
        {
            foreach (var kind in new[] { "pid", "start", "modelIndex", "sourcePath", "outputPath", "dialogId", "argsType", "rulesSha256", "stage", "returned", "action" })
            {
                var p = Setup(Path.Combine(dir, kind)); Begin(p, 1); Begin(p, 2);
                if (kind == "start") { var c = Contract.ReadJson<SessionClaim>(FileOf(p, "session-2.claim.json")); Contract.WriteJson(FileOf(p, "session-2.claim.json"), c with { StartedUtc = c.StartedUtc.AddSeconds(2) }); }
                else Edit(p, 2, es =>
                {
                    var i = es.FindIndex(e => e.Type == "ruleParallelDialogReady");
                    if (kind == "pid") { es[i] = es[i] with { Pid = 9999 }; return; }
                    if (kind == "stage") { es[i] = es[i] with { Stage = "Save" }; return; }
                    if (kind is "returned" or "action") { Add(p, 2, es, kind == "returned" ? "apiReturned" : "dialogActionRequested", "OpenAndActivateDocument", new { }); return; }
                    var data = es[i].Data.Deserialize<Dictionary<string, JsonElement>>(Contract.Json)!;
                    data[kind] = Data(kind == "modelIndex" ? (object)2 : "foreign"); es[i] = es[i] with { Data = Data(data) };
                });
                Throws(() => ParallelRuleProbe.TryRelease(p, Monitor(p))); Check(!File.Exists(ParallelRuleProbe.FileOf(p)), kind);
            }
        });
        yield return Case("Incomplete rejected borrowed late or changed evidence cannot certify parallel rules", dir =>
        {
            foreach (var kind in new[] { "arrival", "released", "manual", "late", "releaseId", "releaseSha256", "accepted", "actionHash", "file", "monitor" })
            {
                var p = Setup(Path.Combine(dir, kind)); Begin(p, 1); Begin(p, 2); var monitor = Monitor(p);
                Check(ParallelRuleProbe.TryRelease(p, monitor)); Finish(p, 1); Finish(p, 2); Observe(p, monitor);
                Check(ParallelProbeReview.Evaluate(p.RunDirectory).Passed);
                if (kind == "file") File.AppendAllText(ParallelRuleProbe.FileOf(p), " ");
                else if (kind == "monitor") File.WriteAllText(monitor.PrimaryPath, "");
                else Edit(p, 2, es =>
                {
                    var type = kind switch { "arrival" => "ruleParallelDialogReady", "accepted" => "dialogActionResult", "actionHash" => "dialogActionRequested", _ => "ruleParallelReleased" };
                    var i = es.FindIndex(e => e.Type == type);
                    if (kind is "arrival" or "released") { es.RemoveAt(i); return; }
                    if (kind == "manual") { es[i] = es[i] with { Type = "awaitingUser" }; return; }
                    if (kind == "late") { es[i] = es[i] with { ElapsedMs = ParallelRuleProbe.WaitSeconds * 1000 + es[i].ElapsedMs }; return; }
                    var data = es[i].Data.Deserialize<Dictionary<string, JsonElement>>(Contract.Json)!;
                    data[kind switch { "accepted" => "accepted", "actionHash" => "rulesSha256", _ => kind }] = Data(kind == "accepted" ? (object)false : "borrowed"); es[i] = es[i] with { Data = Data(data) };
                });
                Check(!ParallelProbeReview.Evaluate(p.RunDirectory).Passed, kind);
            }
        });
        yield return Case("Actual own wait accepts only the parent durable release before synthetic dispatch", dir =>
        {
            var p = Setup(dir); var (log, context) = OwnPrefix(p); var ticks = 0L; var called = 0;
            Check(ParallelRuleProbe.Wait(Manifest(p, 1), context, RuleRemovalProbe.DialogId, true, log, () => ticks, () =>
            { ticks += 100; Begin(p, 2); Check(ParallelRuleProbe.TryRelease(p, Monitor(p))); }));
            Check(new DialogRuleDispatcher(p.DialogRules!).TryApply(context, RuleRemovalProbe.DialogId, true, "synthetic", log, code => { called++; return code == 1002; }));
            Check(called == 1 && Read(p, 1).Count(e => e.Type == "ruleParallelReleased") == 1);
        });
        yield return Case("Wait timeout is monotonic bounded and cannot perform an automatic response", dir =>
        {
            var p = Setup(dir); var (log, context) = OwnPrefix(p); var ticks = 0L;
            Check(!ParallelRuleProbe.Wait(Manifest(p, 1), context, RuleRemovalProbe.DialogId, true, log, () => ticks, () => ticks += 90000));
            Check(Read(p, 1).Any(e => e.Type == "ruleParallelWaitFailed") && !Read(p, 1).Any(e => e.Type == "dialogActionRequested"));
        });
        yield return Case("Unknown unflagged foreign save and post-queue contexts never enter diagnostic waiting", dir =>
        {
            var p = Setup(dir); var (log, context) = OwnPrefix(p); var before = File.ReadAllBytes(log.PrimaryPath);
            foreach (var c in new[] { context with { OwnsClaim = false }, context with { Active = false }, context with { Executing = false }, context with { ApiInProgress = false }, context with { Finished = true }, context with { Stage = "Save" }, context with { ModelIndex = 2 }, context with { SourcePath = ParallelRuleProbe.Source(2) }, context with { OutputPath = Path.Combine(dir, "foreign.rvt") } })
                Check(!ParallelRuleProbe.Wait(Manifest(p, 1), c, RuleRemovalProbe.DialogId, true, log, pause: () => throw new Exception("must not wait")));
            Check(!ParallelRuleProbe.Wait(Manifest(p, 1), context, "TaskDialog_Unknown", true, log));
            Check(!ParallelRuleProbe.Wait(Manifest(p, 1), context, RuleRemovalProbe.DialogId, false, log));
            Check(!ParallelRuleProbe.Wait(Manifest(p, 1) with { ParallelRules = false }, context, RuleRemovalProbe.DialogId, true, log));
            Check(before.SequenceEqual(File.ReadAllBytes(log.PrimaryPath)));
        });
        yield return Case("Changed release bytes or borrowed parent intent leave the callback manual", dir =>
        {
            foreach (var kind in new[] { "bytes", "parent", "pid" })
            {
                var p = Setup(Path.Combine(dir, kind)); var (log, context) = OwnPrefix(p); var ticks = 0L;
                Check(!ParallelRuleProbe.Wait(Manifest(p, 1), context, RuleRemovalProbe.DialogId, true, log, () => ticks, () =>
                {
                    ticks += 100; Begin(p, 2); var monitor = Monitor(p); Check(ParallelRuleProbe.TryRelease(p, monitor));
                    if (kind == "bytes") File.AppendAllText(ParallelRuleProbe.FileOf(p), " ");
                    else if (kind == "parent") File.WriteAllText(monitor.PrimaryPath, "");
                    else { var release = Contract.ReadJson<ParallelRuleRelease>(ParallelRuleProbe.FileOf(p)); Contract.WriteJson(ParallelRuleProbe.FileOf(p), release with { Participants = [release.Participants[0] with { Pid = 9999 }, release.Participants[1]] }); }
                }));
                Check(!Read(p, 1).Any(e => e.Type == "dialogActionRequested"));
            }
        });
        yield return Case("Failed primary arrival or release logging cannot issue diagnostic permission", dir =>
        {
            var p = Setup(dir); var (_, context) = OwnPrefix(p); var blocked = Path.Combine(dir, "blocked"); File.WriteAllText(blocked, "keep");
            Check(!ParallelRuleProbe.Wait(Manifest(p, 1), context, RuleRemovalProbe.DialogId, true,
                new EventWriter(blocked, p.RunId, "session-1", 1, Path.Combine(dir, "fallback")), pause: () => throw new Exception("unlogged wait")));
            var q = Setup(Path.Combine(dir, "release")); Begin(q, 1); Begin(q, 2);
            Throws(() => ParallelRuleProbe.TryRelease(q, new EventWriter(blocked, q.RunId, "parallel-monitor", fallbackRoot: Path.Combine(dir, "fallback2"))));
            Check(!File.Exists(ParallelRuleProbe.FileOf(q)) && File.ReadAllText(blocked) == "keep");
        });
        yield return ("Parallel rule preparation freezes fixed options rules and all manifests before launch", () => InDirectory(async dir =>
        {
            var rules = Rules(dir); var settings = Path.Combine(dir, "settings.json"); Contract.WriteJson(settings, new Settings { RulesFile = rules.SourcePath });
            var list = ListFile(dir); var output = new StringWriter(); var calls = 0;
            var code = await PrepareRunCommand.Run(list, new StringReader(dir + "\n1\n"), output, Path.Combine(dir, "logs"), settingsPath: settings, profileDirectory: Path.Combine(dir, "profile"),
                inspect: _ => new(true, "Revit.exe", Contract.RevitVersion), check: (d, _, _, _) => Task.FromResult(Checked(d)), selectExecutionOptions: true, useDialogRules: true, parallelRules: true,
                execute: ctx =>
                {
                    Check(ctx.ParallelRules && !ctx.Plan.Audit && !ctx.Plan.OpenAllWorksets && ctx.Plan.Mode == "local"); File.WriteAllText(rules.SourcePath, "changed after confirmation");
                    return BatchLocalCommand.Launch(ctx, output, (p, ms, _) =>
                    {
                        calls++; Check(p.ParallelRules && ms.All(m => m.ParallelRules) && ParallelProbePlan.Load(p.RunDirectory).DialogRules == rules);
                        Begin(p, 1); Begin(p, 2); var monitor = Monitor(p); Check(ParallelRuleProbe.TryRelease(p, monitor)); Finish(p, 1); Finish(p, 2); Observe(p, monitor);
                        return Task.FromResult(ParallelProbeReview.Evaluate(p.RunDirectory));
                    }, options: true);
                });
            Check(code == 0 && calls == 1 && !output.ToString().Contains("Выберите вариант открытия файлов:"), output.ToString());
        }));
        yield return ("Two real synthetic child processes hold callbacks until their owned parent releases both", () => InDirectory(async dir =>
        {
            var p = Setup(dir); var children = new List<Process>();
            try
            {
                using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(15));
                var result = await ParallelProbeRunner.Run(p, [Manifest(p, 1), Manifest(p, 2)], "synthetic.exe", 10, Monitor(p), new StringWriter(), stop.Token, (m, path) =>
                {
                    var command = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? Environment.ProcessPath!) { UseShellExecute = false };
                    command.ArgumentList.Add(typeof(ParallelRuleTests).Assembly.Location); command.ArgumentList.Add("--synthetic-parallel-child");
                    command.Environment[Contract.ManifestVariable] = path; command.Environment[Contract.TokenVariable] = m.Token;
                    var child = Process.Start(command)!; children.Add(child); return new NativeProbeProcess(Process.GetProcessById(child.Id));
                });
                Check(result.Passed && result.ParallelRules?.Passed == true && children.Count == 2 && children.All(c => !c.HasExited), JsonSerializer.Serialize(result, Contract.Json));
            }
            finally
            {
                File.WriteAllText(Path.Combine(p.RunDirectory, "synthetic-release"), "exit owned helpers");
                foreach (var child in children) { await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(10)); Check(child.ExitCode == 0); child.Dispose(); }
            }
        }));
    }
    public static async Task<int> SyntheticChild(SessionManifest manifest)
    {
        var p = ParallelProbePlan.Load(manifest.RunDirectory); var (log, context) = OwnPrefix(p, manifest.SessionIndex);
        var allowed = ParallelRuleProbe.Wait(manifest, context, RuleRemovalProbe.DialogId, true, log, pause: () =>
        { if (File.Exists(Path.Combine(p.RunDirectory, "synthetic-release"))) throw new OperationCanceledException("test cleanup"); Thread.Sleep(20); });
        if (allowed) new DialogRuleDispatcher(p.DialogRules!).TryApply(context, RuleRemovalProbe.DialogId, true, "synthetic typed dialog", log, _ => true);
        Finish(p, manifest.SessionIndex, actionsAlreadyWritten: true);
        var until = Stopwatch.StartNew(); while (!File.Exists(Path.Combine(p.RunDirectory, "synthetic-release")) && until.Elapsed < TimeSpan.FromSeconds(20)) await Task.Delay(20);
        return 0;
    }
    private static DialogRulesSnapshot Rules(string dir, string? text = null)
    { Directory.CreateDirectory(dir); var path = Path.Combine(dir, "rules.json"); File.WriteAllText(path, text ?? Good); return DialogRulesSnapshot.Read(path); }
    private static string ListFile(string dir)
    { var path = Path.Combine(dir, "list.txt"); File.WriteAllText(path, ParallelRuleProbe.Source(1) + "\n\n" + ParallelRuleProbe.Source(2)); return path; }
    private static ParallelProbePlan Setup(string dir)
    {
        var rules = Rules(dir); var output = BatchOutputPlanner.Create(BatchListParser.Read(ListFile(dir)), dir, DateTimeOffset.Now, "local", false, false, "Windows");
        var p = BatchLocal.Create(Guid.NewGuid().ToString("N"), output, true, rules, parallelRules: true); Directory.CreateDirectory(Path.Combine(p.RunDirectory, "_logs"));
        Contract.WriteJson(FileOf(p, "run-plan.json"), new { p.RunId, p.BuildId, operation = p.JobOperation, p.RunDirectory, parallelRules = true });
        Contract.WriteJson(FileOf(p, ParallelRuleProbe.MarkerFile), new { p.RunId, p.BuildId, parallelRules = true });
        Contract.WriteJson(FileOf(p, "parallel-plan.json"), p); File.WriteAllBytes(FileOf(p, "dialog-rules.snapshot.json"), rules.Bytes());
        foreach (var i in new[] { 1, 2 }) Contract.WriteJson(FileOf(p, $"session-{i}.manifest.json"), p.Manifest(i)); return p;
    }
    private static List<DiagnosticEvent> Begin(ParallelProbePlan p, int slot, bool arrived = true, int? actualPid = null, DateTimeOffset? started = null)
    {
        var pid = actualPid ?? 1000 + slot; var start = started ?? DateTimeOffset.UtcNow.AddMinutes(-1);
        if (actualPid == null) Contract.WriteJson(FileOf(p, $"session-{slot}.pid.json"), new ProcessIdentity(pid, start));
        Contract.WriteJson(FileOf(p, $"session-{slot}.claim.json"), new SessionClaim(p.RunId, slot, p.BuildId, pid, start));
        var journal = Path.Combine(p.RunDirectory, $"synthetic-rule-journal-{slot}.txt"); File.WriteAllText(journal, "SYNTHETIC RULE JOURNAL " + slot);
        var model = BatchLocal.Models(p, slot, "Ewg").Single(); var path = Path.Combine(p.RunDirectory, model.OutputFileName); List<DiagnosticEvent> es = [];
        void E(string type, string stage, object data) => Add(p, slot, es, type, stage, data, pid);
        E("bootstrapValidated", "bootstrap", new { pid, fileVersion = Contract.RevitVersion, synthetic = true });
        E("dialogRulesLoaded", "rules", new { p.DialogRules!.Sha256, ruleCount = 1, enabledRuleIds = new[] { "links" } });
        E("externalEventRaised", "scheduler", new { result = "Accepted" }); E("ready", "ExternalEvent.Execute", new { pid, buildId = p.BuildId, versionBuild = Contract.RevitVersion, username = "Ewg", journalPath = journal });
        E("parallelQueueStarted", "queue", new { documentsBefore = 0, sequenceSources = p.Sources(slot) }); E("sequencePlanned", "queue", new { models = new[] { model }, revitUser = "Ewg", automaticDialogActions = true });
        E("sequenceModelStarting", "queue", new { modelIndex = 1, sourcePath = model.SourcePath }); E("batchOutputReserved", "output", BatchLocal.ReserveOutput(p, slot, 1, "Ewg"));
        E("options", "open", new { modelIndex = 1, sourcePath = model.SourcePath, outputPath = path, revitUser = "Ewg", mode = "local", audit = false, openAllWorksets = false, automaticDialogActions = true, overwrite = false, detachAndPrompt = false });
        E("apiStarting", "CreateNewLocal", Api(model, path)); E("apiReturned", "CreateNewLocal", Api(model, path)); E("apiStarting", "OpenAndActivateDocument", Api(model, path));
        if (arrived) E("ruleParallelDialogReady", "OpenAndActivateDocument", new { modelIndex = 1, sourcePath = model.SourcePath, outputPath = path, dialogId = RuleRemovalProbe.DialogId, argsType = "Autodesk.Revit.UI.Events.TaskDialogShowingEventArgs", rulesSha256 = p.DialogRules.Sha256 });
        Write(p, slot, es); return es;
    }
    private static (EventWriter Log, DialogActionContext Context) OwnPrefix(ParallelProbePlan p, int slot = 1)
    {
        using var own = Process.GetCurrentProcess(); var start = new DateTimeOffset(own.StartTime.ToUniversalTime());
        Contract.WriteJson(FileOf(p, $"session-{slot}.pid.json"), new ProcessIdentity(own.Id, start));
        var es = Begin(p, slot, false, own.Id, start); File.Delete(FileOf(p, $"session-{slot}.events.jsonl")); var log = new EventWriter(Path.Combine(p.RunDirectory, "_logs"), p.RunId, "session-" + slot, slot);
        foreach (var e in es) log.Write(e.Type, e.Stage, e.Data);
        return (log, new("batch-rules", "OpenAndActivateDocument", true, true, true, true, false, 1, ParallelRuleProbe.Source(slot), Path.Combine(p.RunDirectory, BatchLocal.Models(p, slot, "Ewg").Single().OutputFileName)));
    }
    private static void Finish(ParallelProbePlan p, int slot, bool actionsAlreadyWritten = false)
    {
        var es = Read(p, slot); var model = BatchLocal.Models(p, slot, "Ewg").Single(); var path = Path.Combine(p.RunDirectory, model.OutputFileName);
        void E(string type, string stage, object data) => Add(p, slot, es, type, stage, data);
        if (!actionsAlreadyWritten)
        {
            var release = Contract.ReadJson<ParallelRuleRelease>(ParallelRuleProbe.FileOf(p));
            E("ruleParallelReleased", "OpenAndActivateDocument", new { release.ReleaseId, releaseSha256 = Contract.Hash(ParallelRuleProbe.FileOf(p)) });
            var actionId = Guid.NewGuid().ToString("N"); var rule = p.DialogRules!.Parse().Rules.Single();
            E("dialogActionRequested", "OpenAndActivateDocument", new { actionId, ruleId = rule.Id, rulesSha256 = p.DialogRules.Sha256, dialogId = rule.DialogId, resultCode = 1002, action = "overrideResult", argsType = "TaskDialogShowingEventArgs", modelIndex = 1, sourcePath = model.SourcePath, outputPath = path });
            E("dialogActionResult", "OpenAndActivateDocument", new { actionId, ruleId = rule.Id, rulesSha256 = p.DialogRules.Sha256, dialogId = rule.DialogId, resultCode = 1002, modelIndex = 1, sourcePath = model.SourcePath, outputPath = path, accepted = true, exception = (string?)null });
        }
        E("apiReturned", "OpenAndActivateDocument", Api(model, path)); E("apiStarting", "Save", Api(model, path)); E("apiReturned", "Save", Api(model, path));
        E("documentSnapshot", "afterSave", new { modelIndex = 1, pathName = path, centralPath = model.SourcePath, isWorkshared = true, isDetached = false, isModified = false, isReadOnly = false, worksets = new[] { new { isOpen = false, owner = "", isEditable = false } } });
        E("modelVerified", "verification", new { modelIndex = 1, outputPath = path, length = 1234 });
        var row = new ProbeModelResult(model, "savedVerified", path, null, es.Single(e => e.Type == "sequenceModelStarting").TimestampUtc, DateTimeOffset.UtcNow);
        E("sequenceModelFinished", "queue", new { modelIndex = 1, result = row });
        E("sequenceDocumentsChecked", "verification", new { documents = new[] { new ProbeOpenDocument(model.OutputFileName, path, false, false, false, true, model.SourcePath, false) }, missingSuccessfulModels = Array.Empty<int>() });
        E("parallelQueueDocumentsChecked", "verification", new { mainDocuments = 1, linkedDocuments = 0 }); E("sequenceCompleted", "finished", new { results = new[] { row }, missingSuccessfulModels = Array.Empty<int>(), outcome = "sequenceVerified" });
        Write(p, slot, es); Contract.WriteJson(FileOf(p, $"session-{slot}.sequence-progress.json"), new ParallelQueueCheckpoint(p.RunId, slot, [model], [row], true, true));
        Contract.WriteJson(FileOf(p, $"session-{slot}.result.json"), new SessionResult(p.RunId, slot, "sequenceVerified", null, null, DateTimeOffset.UtcNow));
    }
    private static object Api(ProbeQueueModel model, string path) => new { modelIndex = 1, sourcePath = model.SourcePath, outputPath = path, elapsedMs = 1 };
    private static void Add(ParallelProbePlan p, int slot, List<DiagnosticEvent> es, string type, string stage, object data, int? pid = null) =>
        es.Add(new(1, p.BuildId, p.RunId, slot, "session-" + slot, pid ?? es[0].Pid, es.Count + 1, DateTimeOffset.UtcNow, es.Count == 0 ? 0 : es[^1].ElapsedMs + 1, type, stage, Data(data)));
    private static void Observe(ParallelProbePlan p, EventWriter log)
    { foreach (var phase in new[] { "allStarted", "completed" }) log.Write("parallelProcessesObserved", "monitor", new { phase, allAlive = true, sessionCount = 2, pids = new[] { Read(p, 1)[0].Pid, Read(p, 2)[0].Pid } }); }
    private static EventWriter Monitor(ParallelProbePlan p) => new(Path.Combine(p.RunDirectory, "_logs"), p.RunId, "parallel-monitor");
    private static ListServerCheckResult Checked(BatchListDocument d) => new(d.Groups.SelectMany(g => g.Models.Select(m => new ListModelCheck(g.SessionIndex, m.LineNumber, m.SourcePath, "found", null))).ToArray());
    private static SessionManifest Manifest(ParallelProbePlan p, int slot) => Contract.ReadJson<SessionManifest>(FileOf(p, $"session-{slot}.manifest.json"));
    private static string FileOf(ParallelProbePlan p, string name) => Path.Combine(p.RunDirectory, "_logs", name);
    private static List<DiagnosticEvent> Read(ParallelProbePlan p, int slot) => EventReader.Read(FileOf(p, $"session-{slot}.events.jsonl")).Events.ToList();
    private static void Write(ParallelProbePlan p, int slot, List<DiagnosticEvent> es) => File.WriteAllLines(FileOf(p, $"session-{slot}.events.jsonl"), es.Select((e, i) => JsonSerializer.Serialize(e with { Sequence = i + 1 }, Contract.Json)));
    private static void Edit(ParallelProbePlan p, int slot, Action<List<DiagnosticEvent>> edit) { var es = Read(p, slot); edit(es); Write(p, slot, es); }
    private static JsonElement Data(object data) => JsonSerializer.SerializeToElement(data, Contract.Json);
    private static void Check(bool condition, string? message = null) { if (!condition) throw new Exception("Parallel rules: " + message); }
    private static void Throws(Action action) { try { action(); } catch (Exception e) when (e is IOException or InvalidDataException or InvalidOperationException) { return; } throw new Exception("Expected parallel rule rejection"); }
    private static (string, Func<Task>) Case(string name, Action<string> test) => (name, () => InDirectory(dir => { test(dir); return Task.CompletedTask; }));
    private static async Task InDirectory(Func<string, Task> test)
    { var dir = Path.Combine(Path.GetTempPath(), "RB-parallel-rule-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir); try { await test(dir); } finally { Directory.Delete(dir, true); } }
}
