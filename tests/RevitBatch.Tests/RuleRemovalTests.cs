using System.Text.Json;
using RevitBatch.Core;
using RevitBatch.Launcher;

internal static class RuleRemovalTests
{
    public static IEnumerable<(string Name, Func<Task> Run)> Cases()
    {
        yield return Case("Removal copy preserves exact original bytes and rejects unsupported baselines", dir =>
        {
            var source = Original(dir); var bytes = source.Bytes();
            var copy = RuleRemovalProbe.RemoveFromCopy(source, Path.Combine(dir, "removed.json"));
            Check(copy.Parse().Rules.Length == 0 && File.ReadAllBytes(source.SourcePath).SequenceEqual(bytes));
            Throws(() => RuleRemovalProbe.RemoveFromCopy(source, source.SourcePath));
            foreach (var bad in new[] { new DialogRuleFile(1, []), new DialogRuleFile(1, [source.Parse().Rules[0] with { Enabled = false }]), new DialogRuleFile(1, [source.Parse().Rules[0] with { Result = 1001 }]) })
            {
                var path = Path.Combine(dir, "bad.json"); Contract.WriteJson(path, bad);
                Throws(() => RuleRemovalProbe.RemoveFromCopy(DialogRulesSnapshot.Read(path), Path.Combine(dir, "bad-copy.json")));
                Check(!File.Exists(Path.Combine(dir, "bad-copy.json")));
            }
            Check(File.ReadAllBytes(source.SourcePath).SequenceEqual(bytes));
        });
        yield return Case("Removal plan binds original plus empty snapshots and rejects scope changes", dir =>
        {
            var p = Setup(dir); var m = Manifest(p, 1); m.Validate(m.Token, Contract.BuildId, FileOf(p, "session-1.manifest.json"));
            foreach (var q in new[] { p with { BatchOptions = false }, p with { DialogRules = p.RuleRemovalSource }, p with { Batch = p.Batch! with { Mode = "detach" } }, p with { RuleRemovalSource = p.DialogRules } }) Throws(q.Validate);
            Throws(() => p.ValidateBinding(m with { RuleRemovalSource = null }, FileOf(p, "session-1.manifest.json")));
            var root = Contract.ReadJson<JsonElement>(FileOf(p, "run-plan.json"));
            Contract.WriteJson(FileOf(p, "run-plan.json"), new { p.RunId, p.BuildId, operation = p.JobOperation, p.RunDirectory });
            Throws(() => ParallelProbePlan.Load(p.RunDirectory)); Contract.WriteJson(FileOf(p, "run-plan.json"), root);
            Contract.WriteJson(FileOf(p, "parallel-plan.json"), p with { RuleRemovalSource = null }); Throws(() => ParallelProbePlan.Load(p.RunDirectory));
            Contract.WriteJson(FileOf(p, "parallel-plan.json"), p); File.WriteAllText(FileOf(p, "rule-removal-source.json"), "{}"); Throws(() => ParallelProbePlan.Load(p.RunDirectory));
        });
        yield return Case("Independent removal review requires manual wait peer work prompt and both saves", dir =>
        {
            var p = Setup(dir); Seed(p); var r = ParallelProbeReview.Evaluate(p.RunDirectory);
            Check(r.Passed && r.RuleRemoval?.Passed == true && r.RuleRemoval.WaitingPid == 1001 && r.RuleRemoval.PeerPid == 1002);
            var report = File.ReadAllText(ReportExporter.Export(p.RunDirectory));
            Check(report.Contains("Опыт удаления правила подтверждён") && report.Contains("rule-removal-source.json") && report.Contains("SYNTHETIC QUEUE JOURNAL 2") && !report.Contains(Manifest(p, 1).Token));
        });
        yield return Case("Removal proof rejects early answer missing wait foreign action wrong scope and borrowed prompt", dir =>
        {
            foreach (var kind in new[] { "missing", "dialog", "type", "path", "source", "action", "stage", "early", "auto", "pid", "prompt", "sourcefile" })
            {
                var p = Setup(Path.Combine(dir, kind)); Seed(p);
                if (kind == "sourcefile") File.WriteAllText(FileOf(p, "rule-removal-source.json"), "{}");
                else if (kind is "pid" or "prompt")
                {
                    var records = ReadMonitor(p); var i = records.FindIndex(e => e.Type == "ruleRemovalPeerCompleted");
                    if (kind == "prompt") records.RemoveAt(i);
                    else records[i] = records[i] with { Data = Data(new { waitingPid = 9999, peerPid = 1002, waitingSequence = 1, peerSequence = 1 }) };
                    WriteMonitor(p, records);
                }
                else ParallelQueueProbeTests.Edit(p.RunDirectory, 1, es =>
                {
                    var i = es.FindIndex(e => e.Type == "awaitingUser"); var e = es[i];
                    if (kind == "missing") { es.RemoveAt(i); return; }
                    if (kind == "stage") { es[i] = e with { Stage = "Save" }; return; }
                    if (kind == "early") { es[i] = e with { TimestampUtc = DateTimeOffset.UtcNow.AddMinutes(5) }; return; }
                    if (kind == "auto") { es[i] = e with { Type = "dialogActionRequested" }; return; }
                    var data = e.Data.Deserialize<Dictionary<string, JsonElement>>(Contract.Json)!;
                    var key = kind switch { "dialog" => "dialogId", "type" => "argsType", "path" => "outputPath", "source" => "sourcePath", _ => "action" };
                    data[key] = Data("foreign"); es[i] = e with { Data = Data(data) };
                });
                Check(!ParallelProbeReview.Evaluate(p.RunDirectory).Passed, kind);
            }
        });
        yield return Case("Removal waiting detector clears at API return and ignores other dialogs", dir =>
        {
            var p = Setup(dir); Seed(p); var es = Events(p, 1); var at = es.FindIndex(e => e.Type == "awaitingUser");
            Check(RuleRemovalProbe.IsWaiting(es.Take(at + 1).ToArray()) && !RuleRemovalProbe.IsWaiting(es));
            es[at] = es[at] with { Data = Data(new { dialogId = "TaskDialog_Unknown", modelIndex = 1, sourcePath = RuleRemovalProbe.Source(1) }) };
            Check(!RuleRemovalProbe.IsWaiting(es.Take(at + 1).ToArray()));
        });
        yield return ("Removal preparation fixes options freezes source and commits all evidence before launch", () => InDirectory(async dir =>
        {
            var source = Original(dir); var settings = Path.Combine(dir, "settings.json"); Contract.WriteJson(settings, new Settings { RulesFile = source.SourcePath });
            var list = ListFile(dir); var output = new StringWriter(); var calls = 0;
            var code = await PrepareRunCommand.Run(list, new StringReader(dir + "\n1\n"), output, Path.Combine(dir, "logs"), settingsPath: settings,
                profileDirectory: Path.Combine(dir, "profile"), inspect: _ => new(true, "Revit.exe", Contract.RevitVersion), check: (doc, _, _, _) => Task.FromResult(Checked(doc)),
                selectExecutionOptions: true, useDialogRules: true, ruleRemoval: true, execute: ctx =>
                {
                    Check(ctx.RuleRemovalSource == source && ctx.DialogRules!.Parse().Rules.Length == 0 && ctx.Plan.Mode == "local" && !ctx.Plan.Audit && !ctx.Plan.OpenAllWorksets);
                    File.WriteAllText(source.SourcePath, "changed after confirmation");
                    return BatchLocalCommand.Launch(ctx, output, (p, ms, _) =>
                    {
                        calls++; Check(p.RuleRemovalSource == source && ms.All(m => m.RuleRemovalSource == source) && JsonSerializer.Serialize(ParallelProbePlan.Load(p.RunDirectory), Contract.Json) == JsonSerializer.Serialize(p, Contract.Json));
                        Seed(p); return Task.FromResult(ParallelProbeReview.Evaluate(p.RunDirectory));
                    }, options: true);
                });
            Check(code == 0 && calls == 1 && !output.ToString().Contains("Выберите вариант открытия файлов:") && output.ToString().Contains("включённых правил 0"));
        }));
        yield return ("Removal refusal creates no result directory and leaves original rules untouched", () => InDirectory(async dir =>
        {
            var source = Original(dir); var settings = Path.Combine(dir, "settings.json"); Contract.WriteJson(settings, new Settings { RulesFile = source.SourcePath });
            var code = await PrepareRunCommand.Run(ListFile(dir), new StringReader(dir + "\n2\n"), new StringWriter(), Path.Combine(dir, "logs"), settingsPath: settings,
                profileDirectory: Path.Combine(dir, "profile"), inspect: _ => new(true, "Revit.exe", Contract.RevitVersion), check: (doc, _, _, _) => Task.FromResult(Checked(doc)),
                selectExecutionOptions: true, useDialogRules: true, ruleRemoval: true, execute: _ => throw new Exception("must not execute"));
            Check(code == 1 && File.ReadAllBytes(source.SourcePath).SequenceEqual(source.Bytes()) && !Directory.GetDirectories(dir, "Revit_Batch_*").Any());
            Check(Directory.GetFiles(dir, "RevitBatch_Diagnostic_*.txt", SearchOption.AllDirectories).Length == 1);
        }));
        yield return ("Removal retry reloads the configured original and derives a new frozen empty copy", () => InDirectory(async dir =>
        {
            var source = Original(dir); var next = Path.Combine(dir, "next.json");
            Contract.WriteJson(next, new DialogRuleFile(1, [source.Parse().Rules[0] with { Description = "Другой исходный снимок" }]));
            var expected = DialogRulesSnapshot.Read(next); var settings = Path.Combine(dir, "settings.json"); Contract.WriteJson(settings, new Settings { RulesFile = "rules.json" }); var count = 0;
            var code = await PrepareRunCommand.Run(ListFile(dir), new StringReader("1\n" + dir + "\n2\n"), new StringWriter(), Path.Combine(dir, "logs"), settingsPath: settings,
                profileDirectory: Path.Combine(dir, "profile"), inspect: _ => new(true, "Revit.exe", Contract.RevitVersion),
                check: (doc, _, _, _) =>
                {
                    count++; if (count == 1) { Contract.WriteJson(settings, new Settings { RulesFile = "next.json" }); return Task.FromResult(new ListServerCheckResult(doc.Groups.SelectMany(g => g.Models.Select(m => new ListModelCheck(g.SessionIndex, m.LineNumber, m.SourcePath, "unverified", "synthetic retry"))).ToArray())); }
                    return Task.FromResult(Checked(doc));
                }, selectExecutionOptions: true, useDialogRules: true, ruleRemoval: true, execute: _ => throw new Exception("refused"));
            var state = Contract.ReadJson<JsonElement>(Directory.GetFiles(dir, "run-preparation.json", SearchOption.AllDirectories).Single());
            Check(code == 1 && count == 2 && state.GetProperty("ruleRemovalSource").Deserialize<DialogRulesSnapshot>(Contract.Json) == expected && state.GetProperty("ruleAttempts").GetArrayLength() == 6);
            Check(File.ReadAllBytes(source.SourcePath).SequenceEqual(source.Bytes()) && File.ReadAllBytes(next).SequenceEqual(expected.Bytes()));
        }));
        yield return ("Removal rejects a different queue before REST and cannot bypass malformed source rules", () => InDirectory(async dir =>
        {
            var source = Original(dir); var settings = Path.Combine(dir, "settings.json"); Contract.WriteJson(settings, new Settings { RulesFile = source.SourcePath });
            var bad = Path.Combine(dir, "wrong.txt"); File.WriteAllText(bad, RuleRemovalProbe.Source(2)); var count = 0;
            var code = await PrepareRunCommand.Run(bad, new StringReader(""), new StringWriter(), Path.Combine(dir, "logs1"), settingsPath: settings,
                inspect: _ => new(true, "Revit.exe", Contract.RevitVersion), check: (_, _, _, _) => { count++; throw new Exception("wrong queue"); }, selectExecutionOptions: true, useDialogRules: true, ruleRemoval: true, execute: _ => throw new Exception("wrong queue"));
            Check(code == 1 && count == 0);
            File.WriteAllText(source.SourcePath, "{");
            code = await PrepareRunCommand.Run(ListFile(dir), new StringReader(""), new StringWriter(), Path.Combine(dir, "logs2"), settingsPath: settings,
                inspect: _ => new(true, "Revit.exe", Contract.RevitVersion), check: (_, _, _, _) => throw new Exception("bad rules"), selectExecutionOptions: true, useDialogRules: true, ruleRemoval: true, execute: _ => throw new Exception("bad rules"));
            Check(code == 1 && File.ReadAllText(source.SourcePath) == "{");
        }));
        yield return ("Removal runner prompts only after verified sibling save while first opening is pending", () => InDirectory(async dir =>
        {
            var p = Setup(dir); long ticks = 0; using var stop = new CancellationTokenSource(); var output = new StringWriter(); var processes = new List<Fake>(); List<DiagnosticEvent>? pending = null;
            var r = await ParallelProbeRunner.Run(p, [Manifest(p, 1), Manifest(p, 2)], "synthetic.exe", 180,
                new EventWriter(Path.Combine(p.RunDirectory, "_logs"), p.RunId, "parallel-monitor"), output, stop.Token,
                (m, _) =>
                {
                    ParallelQueueProbeTests.Seed(p, m.SessionIndex);
                    if (m.SessionIndex == 1)
                    {
                        InsertWait(p); var es = Events(p, 1); pending = es.Take(es.FindIndex(e => e.Type == "awaitingUser") + 1).ToList(); WriteEvents(p, 1, es.Take(es.FindIndex(e => e.Type == "ready") + 1)); File.Delete(FileOf(p, "session-1.result.json"));
                    }
                    if (m.SessionIndex == 2) Check(ticks >= 10000, "peer started before observed wait");
                    var process = new Fake(1000 + m.SessionIndex); processes.Add(process); return process;
                }, () => ticks, () =>
                {
                    ticks += 1000; if (ticks == 10000) WriteEvents(p, 1, pending!); if (output.ToString().Contains("Теперь в окне")) stop.Cancel();
                    if (ticks > 20000) throw new Exception("missing bounded prompt"); return Task.CompletedTask;
                });
            var notice = ReadMonitor(p).Single(e => e.Type == "ruleRemovalPeerCompleted");
            Check(!r.Passed && output.ToString().Contains("Ожидает ответа пользователя, PID 1001") && notice.Data.GetProperty("peerPid").GetInt32() == 1002 && processes.All(x => x.Disposed && !x.HasExited));
        }));
        yield return ("Early manual completion never satisfies sibling waiting proof or emits its prompt", () => InDirectory(async dir =>
        {
            var p = Setup(dir); long ticks = 0; var output = new StringWriter();
            var r = await ParallelProbeRunner.Run(p, [Manifest(p, 1), Manifest(p, 2)], "synthetic.exe", 180,
                new EventWriter(Path.Combine(p.RunDirectory, "_logs"), p.RunId, "parallel-monitor"), output, default,
                (m, _) => { ParallelQueueProbeTests.Seed(p, m.SessionIndex); if (m.SessionIndex == 1) InsertWait(p); return new Fake(1000 + m.SessionIndex); },
                () => ticks, () => { ticks += 1000; return Task.CompletedTask; });
            Check(!r.Passed && r.Sessions.All(s => s.Passed) && !output.ToString().Contains("Теперь в окне") && !ReadMonitor(p).Any(e => e.Type == "ruleRemovalPeerCompleted"));
        }));
    }
    private static DialogRulesSnapshot Original(string dir)
    {
        Directory.CreateDirectory(dir); var path = Path.Combine(dir, "rules.json");
        Contract.WriteJson(path, new DialogRuleFile(1, [new("links", "dialog", RuleRemovalProbe.DialogId, "overrideResult", 1002, true, "Игнорировать связи")]));
        return DialogRulesSnapshot.Read(path);
    }
    private static string ListFile(string dir)
    { var path = Path.Combine(dir, "list.txt"); File.WriteAllText(path, RuleRemovalProbe.Source(1) + "\n\n" + RuleRemovalProbe.Source(2)); return path; }
    private static ParallelProbePlan Setup(string dir)
    {
        Directory.CreateDirectory(Path.Combine(dir, "_logs")); var source = Original(dir);
        var removed = RuleRemovalProbe.RemoveFromCopy(source, Path.Combine(dir, "removed.json")); var doc = BatchListParser.Read(ListFile(dir));
        var output = BatchOutputPlanner.Create(doc, dir, DateTimeOffset.Now, "local", false, false, "Windows", 250, 4);
        var p = BatchLocal.Create(Guid.NewGuid().ToString("N"), output, true, removed, source); p.Validate();
        Directory.CreateDirectory(Path.Combine(p.RunDirectory, "_logs"));
        Contract.WriteJson(FileOf(p, "run-plan.json"), new { p.RunId, p.BuildId, operation = p.JobOperation, p.RunDirectory, p.RuleRemovalSource });
        Contract.WriteJson(FileOf(p, "parallel-plan.json"), p); Contract.WriteJson(FileOf(p, "rule-removal-source.json"), source); File.WriteAllBytes(FileOf(p, "dialog-rules.snapshot.json"), removed.Bytes());
        foreach (var i in new[] { 1, 2 }) { var m = p.Manifest(i); Contract.WriteJson(FileOf(p, m.SessionName + ".manifest.json"), m); } return p;
    }
    private static void Seed(ParallelProbePlan p)
    {
        ParallelQueueProbeTests.Seed(p, 1); InsertWait(p); ParallelQueueProbeTests.Seed(p, 2);
        var log = new EventWriter(Path.Combine(p.RunDirectory, "_logs"), p.RunId, "parallel-monitor");
        log.Write("parallelProcessesObserved", "monitor", new { phase = "allStarted", allAlive = true, sessionCount = 2, pids = new[] { 1001, 1002 } });
        log.Write("ruleRemovalPeerCompleted", "rules", new { waitingPid = 1001, peerPid = 1002, waitingSequence = Events(p, 1).Single(e => e.Type == "awaitingUser").Sequence, peerSequence = Events(p, 2).Single(e => e.Type == "sequenceCompleted").Sequence });
        log.Write("parallelProcessesObserved", "monitor", new { phase = "completed", allAlive = true, sessionCount = 2, pids = new[] { 1001, 1002 } });
        var monitor = ReadMonitor(p); monitor[^1] = monitor[^1] with { TimestampUtc = DateTimeOffset.UtcNow.AddMinutes(2) }; WriteMonitor(p, monitor);
    }
    private static void InsertWait(ParallelProbePlan p)
    {
        var es = Events(p, 1); var at = es.FindIndex(e => e.Type == "apiStarting" && e.Stage == "OpenAndActivateDocument"); var e = es[at];
        es.Insert(at + 1, e with { Type = "awaitingUser", TimestampUtc = e.TimestampUtc.AddTicks(1), Data = Data(new { modelIndex = 1, sourcePath = RuleRemovalProbe.Source(1), outputPath = Path.Combine(p.RunDirectory, BatchLocal.Models(p, 1, "Ewg")[0].OutputFileName), dialogId = RuleRemovalProbe.DialogId, message = "missing links", action = "manual", argsType = "Autodesk.Revit.UI.Events.TaskDialogShowingEventArgs" }) });
        var cp = Contract.ReadJson<ParallelQueueCheckpoint>(FileOf(p, "session-1.sequence-progress.json")); var row = cp.Results[0] with { FinishedUtc = cp.Results[0].FinishedUtc.AddMinutes(1) };
        for (var i = at + 2; i < es.Count; i++)
        {
            var current = es[i] with { TimestampUtc = es[i].TimestampUtc.AddMinutes(1) };
            if (current.Type == "sequenceModelFinished") current = current with { Data = Data(new { modelIndex = 1, result = row }) };
            if (current.Type == "sequenceCompleted") current = current with { Data = Data(new { results = new[] { row }, missingSuccessfulModels = Array.Empty<int>(), outcome = "sequenceVerified" }) };
            es[i] = current;
        }
        WriteEvents(p, 1, es); Contract.WriteJson(FileOf(p, "session-1.sequence-progress.json"), cp with { Results = [row] });
        var result = Contract.ReadJson<SessionResult>(FileOf(p, "session-1.result.json")); Contract.WriteJson(FileOf(p, "session-1.result.json"), result with { FinishedUtc = result.FinishedUtc.AddMinutes(1) });
    }
    private sealed class Fake(int pid) : IProbeProcess
    { public int Id => pid; public DateTimeOffset StartedUtc => ParallelQueueProbeTests.SyntheticStarted; public bool HasExited => false; public bool Disposed { get; private set; } public void Dispose() => Disposed = true; }
    private static ListServerCheckResult Checked(BatchListDocument d) => new(d.Groups.SelectMany(g => g.Models.Select(m => new ListModelCheck(g.SessionIndex, m.LineNumber, m.SourcePath, "found", null))).ToArray());
    private static SessionManifest Manifest(ParallelProbePlan p, int i) => ParallelQueueProbeTests.Manifest(p, i);
    private static string FileOf(ParallelProbePlan p, string name) => Path.Combine(p.RunDirectory, "_logs", name);
    private static List<DiagnosticEvent> Events(ParallelProbePlan p, int i) => EventReader.Read(FileOf(p, $"session-{i}.events.jsonl")).Events.ToList();
    private static void WriteEvents(ParallelProbePlan p, int i, IEnumerable<DiagnosticEvent> es) => File.WriteAllLines(FileOf(p, $"session-{i}.events.jsonl"), es.Select((e, n) => JsonSerializer.Serialize(e with { Sequence = n + 1 }, Contract.Json)));
    private static List<DiagnosticEvent> ReadMonitor(ParallelProbePlan p) => EventReader.Read(FileOf(p, "parallel-monitor.events.jsonl")).Events.ToList();
    private static void WriteMonitor(ParallelProbePlan p, List<DiagnosticEvent> es) => File.WriteAllLines(FileOf(p, "parallel-monitor.events.jsonl"), es.Select((e, i) => JsonSerializer.Serialize(e with { Sequence = i + 1 }, Contract.Json)));
    private static JsonElement Data(object data) => JsonSerializer.SerializeToElement(data, Contract.Json);
    private static void Check(bool condition, string? kind = null) { if (!condition) throw new Exception("Removal assertion failed: " + kind); }
    private static void Throws(Action action) { try { action(); } catch (Exception e) when (e is IOException or InvalidDataException) { return; } throw new Exception("Expected removal rejection"); }
    private static (string Name, Func<Task> Run) Case(string name, Action<string> test) => (name, () => InDirectory(dir => { test(dir); return Task.CompletedTask; }));
    private static async Task InDirectory(Func<string, Task> test)
    { var dir = Path.Combine(Path.GetTempPath(), "RevitBatch-removal-test-" + Guid.NewGuid().ToString("N")); try { await test(dir); } finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); } }
}
