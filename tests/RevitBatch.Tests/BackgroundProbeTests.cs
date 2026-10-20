using System.Diagnostics;
using System.Text.Json;
using RevitBatch.Core;
using RevitBatch.Launcher;
using static ParallelQueueProbeTests;

internal static class BackgroundProbeTests
{
    public static IEnumerable<(string Name, Func<Task> Run)> Cases()
    {
        yield return Case("Monotonic background clock spaces callbacks and completes only after 600 seconds", _ =>
        {
            long ticks = 1000; var pause = new BackgroundPause(() => ticks);
            Check(!pause.Due); ticks += 29999; Check(!pause.Due); Throws(() => pause.Sample()); ticks++; Check(pause.Due && !pause.Sample());
            Check(!pause.Due); ticks += 569999; Check(pause.Due && !pause.Sample()); ticks += 30000; Check(pause.Sample() && pause.ElapsedMs >= 600000);
        });
        yield return Case("Background operation binds exact three queues and cannot downgrade to the old operation", dir =>
        {
            var p = Setup(dir, background: true); Check(p.Background && p.ThreeProcesses && p.Queued && p.SessionCount == 3 && p.JobOperation == BackgroundProbe.Operation);
            var m = Manifest(p, 3); m.Validate(m.Token, Contract.BuildId, FileOf(dir, "session-3.manifest.json"));
            Throws(() => (p with { ThreeProcesses = false }).Validate());
            Throws(() => (m with { Operation = ParallelQueueProbe.ThreeOperation }).Validate(m.Token, Contract.BuildId, FileOf(dir, "session-3.manifest.json")));
        });
        yield return Case("Synthetic ten-minute queues export heartbeat, resource and all-three journal evidence", dir =>
        {
            var p = Complete(dir); var r = ParallelProbeReview.Evaluate(dir);
            Check(r.Passed && r.Background && r.Resources.Length == 3 && r.Resources.All(x => x.MinimizedSamples == 1 && x.OsPeakWorkingSetBytes == 3000));
            var txt = File.ReadAllText(ReportExporter.Export(dir));
            Check(txt.Contains("Фоновый опыт подтверждён") && txt.Contains("backgroundHeartbeat") && txt.Contains("parallelResourcesObserved") && txt.Contains("SYNTHETIC QUEUE JOURNAL 3"));
            foreach (var m in Manifests(p)) Check(!txt.Contains(m.Token));
        });
        yield return Case("Old three-process results without an actual background pause never certify background success", dir =>
        {
            var p = Setup(dir, background: true); foreach (var i in Enumerable.Range(1, 3)) Seed(p, i);
            var log = Monitor(p); foreach (var phase in new[] { "thirdStarted", "completed" }) log.Write("parallelProcessesObserved", "monitor", new { phase, allAlive = true, sessionCount = 3, pids = new[] { 1001, 1002, 1003 } });
            var r = ParallelProbeReview.Evaluate(dir); Check(!r.Passed && r.Sessions.All(s => !s.Passed));
        });
        yield return Case("Background verification rejects early end, missing/rejected callbacks and wake failure", dir =>
        {
            foreach (var kind in new[] { "early", "missing", "request", "failure", "wallclock", "order" })
            {
                var trial = Path.Combine(dir, kind); Complete(trial);
                Edit(trial, 2, events =>
                {
                    var at = events.FindIndex(e => e.Type == "backgroundWaitCompleted");
                    if (kind == "early") events[at] = events[at] with { Data = Data(new { elapsedMs = 599999L }) };
                    if (kind == "wallclock") events[at] = events[at] with { TimestampUtc = events.First(e => e.Type == "backgroundWaitStarted").TimestampUtc.AddSeconds(10) };
                    if (kind == "missing") events[at] = events[at] with { Type = "notComplete" };
                    if (kind == "failure") events.Insert(at, events[at] with { Type = "backgroundWakeFailed" });
                    if (kind == "request") { at = events.FindIndex(e => e.Type == "backgroundExternalEventRaised"); events[at] = events[at] with { Data = Data(new { result = "Denied" }) }; }
                    if (kind == "order") { var e = events[at]; events.RemoveAt(at); events.Add(e); }
                });
                var r = ParallelProbeReview.Evaluate(trial); Check(!r.Passed && r.Sessions[0].Passed && !r.Sessions[1].Passed && r.Sessions[2].Passed);
            }
        });
        yield return Case("Heartbeat document/state/central/timing cannot substitute a peer or an earlier sample", dir =>
        {
            foreach (var kind in new[] { "modified", "central", "peer", "time", "last", "extra" })
            {
                var trial = Path.Combine(dir, kind); Complete(trial);
                Edit(trial, 3, events =>
                {
                    var at = kind == "last" ? events.FindLastIndex(e => e.Type == "backgroundHeartbeat") : events.FindIndex(e => e.Type == "backgroundHeartbeat");
                    var e = events[at]; var docs = e.Data.GetProperty("documents").Deserialize<ProbeOpenDocument[]>(Contract.Json)!;
                    var ms = e.Data.GetProperty("elapsedMs").GetInt64();
                    if (kind == "modified") docs[0] = docs[0] with { IsModified = true };
                    if (kind == "central") docs[0] = docs[0] with { CentralPath = "RSN://revit/Test/other.rvt" };
                    if (kind == "peer") docs[0] = docs[0] with { PathName = Path.Combine(trial, "peer.rvt") };
                    if (kind == "extra") docs = [docs[0], docs[0]];
                    if (kind == "time") ms = 100;
                    if (kind == "last") ms = 599999;
                    events[at] = e with { Data = Data(new { elapsedMs = ms, documents = docs }) };
                });
                Check(!ParallelProbeReview.Evaluate(trial).Passed);
            }
        });
        yield return Case("Missing/foreign/unreadable/invalid metrics or no minimized sample leave background incomplete", dir =>
        {
            foreach (var kind in new[] { "missing", "pid", "start", "error", "peak", "minimized", "duplicate", "late" })
            {
                var trial = Path.Combine(dir, kind); Complete(trial);
                EditMonitor(trial, events =>
                {
                    for (var at = 0; at < events.Count; at++)
                    {
                        var e = events[at]; if (e.Type != "parallelResourcesObserved") continue;
                        var rows = e.Data.GetProperty("samples").Deserialize<BackgroundResourceSample[]>(Contract.Json)!;
                        if (kind == "missing") { events[at] = e with { Type = "notResources" }; continue; }
                        rows[2] = kind switch
                        {
                            "pid" => rows[2] with { Pid = 1002 }, "start" => rows[2] with { StartedUtc = rows[2].StartedUtc.AddHours(1) },
                            "error" => rows[2] with { Error = "synthetic read denied" }, "peak" => rows[2] with { PeakWorkingSetBytes = 1 },
                            "minimized" => rows[2] with { Minimized = false }, _ => rows[2]
                        };
                        if (kind == "duplicate") rows = [.. rows, rows[2]];
                        events[at] = e with { Data = Data(new { samples = rows }), TimestampUtc = kind == "late" ? DateTimeOffset.UtcNow.AddDays(-1) : e.TimestampUtc };
                    }
                });
                var r = ParallelProbeReview.Evaluate(trial); Check(!r.Passed && r.Sessions.All(s => s.Passed));
            }
        });
        yield return AsyncCase("Background controller collects bound resource failures and preserves all created processes", async dir =>
        {
            foreach (var fault in new[] { false, true })
            {
                var trial = Path.Combine(dir, fault.ToString()); var p = Setup(trial, background: true); long ticks = 0; var children = new List<FakeProcess>();
                var r = await ParallelProbeRunner.Run(p, Manifests(p), "synthetic.exe", 180, Monitor(p), new StringWriter(), default,
                    (m, _) => { Seed(p, m.SessionIndex); AddPause(p, m.SessionIndex); var f = new FakeProcess(m.SessionIndex, fault && m.SessionIndex == 2); children.Add(f); return f; },
                    () => ticks, () => { ticks += 1000; Check(ticks <= 15000); return Task.CompletedTask; });
                var samples = ParallelProbeReview.Events(trial, p.RunId, "parallel-monitor").Where(e => e.Type == "parallelResourcesObserved").SelectMany(e => e.Data.GetProperty("samples").Deserialize<BackgroundResourceSample[]>(Contract.Json)!).ToArray();
                Check(!r.Passed && r.Sessions.All(s => s.Passed) && children.Count == 3 && children.All(c => c.Disposed && !c.HasExited));
                Check(samples.Any(s => s.SessionIndex == 2 && (fault ? s.Error != null : s.WorkingSetBytes == 1000)));
                // Immediate helpers cannot prove that their windows were minimized during a real ten-minute wait.
            }
        });
        yield return AsyncCase("Cancellation retains partial background/resource evidence and starts no further slots", async dir =>
        {
            var p = Setup(dir, background: true); long ticks = 0; using var stop = new CancellationTokenSource(); var count = 0;
            var r = await ParallelProbeRunner.Run(p, Manifests(p), "synthetic.exe", 180, Monitor(p), new StringWriter(), stop.Token,
                (m, _) => { Seed(p, m.SessionIndex); count++; return new FakeProcess(m.SessionIndex, false); }, () => ticks,
                () => { ticks += 1000; stop.Cancel(); return Task.CompletedTask; });
            Check(!r.Passed && count == 1 && !File.Exists(FileOf(dir, "session-2.pid.json")) && File.ReadAllText(ReportExporter.Export(dir)).Contains("parallelMonitoringStopped"));
        });
        yield return AsyncCase("Late first pause names only its active slot after peer queues have finished", async dir =>
        {
            var p = Setup(dir, background: true); long ticks = 0; var output = new StringWriter();
            string? all = null; SessionResult? result = null; var began = false; var completed = false;
            var file = FileOf(dir, "session-1.events.jsonl"); var resultFile = FileOf(dir, "session-1.result.json");
            var r = await ParallelProbeRunner.Run(p, Manifests(p), "synthetic.exe", 180, Monitor(p), output, default,
                (m, _) =>
                {
                    Seed(p, m.SessionIndex); AddPause(p, m.SessionIndex);
                    if (m.SessionIndex == 1)
                    {
                        all = File.ReadAllText(file); result = Contract.ReadJson<SessionResult>(resultFile); File.Delete(resultFile);
                        Write(file, EventReader.Read(file).Events.TakeWhile(e => e.Type != "backgroundWaitStarted"));
                    }
                    return new FakeProcess(m.SessionIndex, false);
                }, () => ticks, () =>
                {
                    ticks += 1000;
                    if (ticks == 7000)
                    {
                        var rows = all!.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => JsonSerializer.Deserialize<DiagnosticEvent>(l, Contract.Json)!).ToList();
                        Write(file, rows.Take(rows.FindIndex(e => e.Type == "backgroundWaitStarted") + 1)); began = true;
                    }
                    if (ticks == 8000) { File.WriteAllText(file, all); Contract.WriteJson(resultFile, result!); completed = true; }
                    Check(ticks <= 10000); return Task.CompletedTask;
                });
            var prompt = ParallelProbeReview.Events(dir, p.RunId, "parallel-monitor").Single(e => e.Type == "backgroundPausePrompt");
            Check(began && completed && r.Sessions.All(s => s.Passed) && prompt.Data.GetProperty("waitingSessions").Deserialize<int[]>(Contract.Json)!.SequenceEqual(new[] { 1 }));
            Check(output.ToString().Contains("Сейчас в паузе: 1.") && !output.ToString().Contains("Все три сеанса в фоновой паузе"));
        });
        yield return AsyncCase("A failed timer wake releases monitoring without killing Revit or blocking other queues", async dir =>
        {
            var p = Setup(dir, background: true); long ticks = 0; var children = new List<FakeProcess>();
            var r = await ParallelProbeRunner.Run(p, Manifests(p), "synthetic.exe", 180, Monitor(p), new StringWriter(), default,
                (m, _) =>
                {
                    Seed(p, m.SessionIndex); AddPause(p, m.SessionIndex);
                    if (m.SessionIndex == 2)
                    {
                        File.Delete(FileOf(dir, "session-2.result.json"));
                        Edit(dir, 2, rows => rows.Add(rows[^1] with { Type = "backgroundWakeFailed", Data = Data(new { result = "Denied" }) }));
                    }
                    var f = new FakeProcess(m.SessionIndex, false); children.Add(f); return f;
                }, () => ticks, () => { ticks += 1000; Check(ticks <= 15000); return Task.CompletedTask; });
            Check(!r.Passed && r.Sessions[0].Passed && !r.Sessions[1].Passed && r.Sessions[2].Passed && children.All(c => c.Disposed && !c.HasExited));
        });
        yield return Case("Native process resource reader captures actual memory without controlling a window", _ =>
        {
            using var process = new NativeProbeProcess(Process.GetCurrentProcess()); var r = process.Resource(1);
            Check(r.Pid == Environment.ProcessId && r.WorkingSetBytes > 0 && r.PrivateBytes > 0 && r.PeakWorkingSetBytes >= r.WorkingSetBytes && r.Error == null);
        });
    }

    private static ParallelProbePlan Complete(string dir)
    { var p = Setup(dir, background: true); foreach (var i in Enumerable.Range(1, 3)) { Seed(p, i); AddPause(p, i); } Observe(p); return p; }

    // Explicitly synthetic timestamps simulate a long wait; this is not a wall-clock/native test.
    private static void AddPause(ParallelProbePlan p, int index)
    {
        Contract.WriteJson(FileOf(p.RunDirectory, $"session-{index}.pid.json"), new ProcessIdentity(1000 + index, FakeProcess.Started));
        Contract.WriteJson(FileOf(p.RunDirectory, $"session-{index}.claim.json"), new SessionClaim(p.RunId, index, p.BuildId, 1000 + index, FakeProcess.Started));
        var file = FileOf(p.RunDirectory, $"session-{index}.events.jsonl"); var old = EventReader.Read(file).Events.ToList();
        var cpfile = FileOf(p.RunDirectory, $"session-{index}.sequence-progress.json"); var cp = Contract.ReadJson<ParallelQueueCheckpoint>(cpfile);
        var rows = cp.Results.Select((r, i) => r with { StartedUtc = r.StartedUtc.AddMilliseconds(i == 0 ? -700000 : -99990), FinishedUtc = r.FinishedUtc.AddMilliseconds(i == 0 ? -700000 : -99990) }).ToArray();
        var boundary = old.FindIndex(e => e.Type == "sequenceModelFinished"); var events = new List<DiagnosticEvent>();
        foreach (var e in old.Take(boundary + 1)) events.Add(Shift(e, -700000));
        var start = events[^1].TimestampUtc.AddMilliseconds(1); var template = events[^1];
        void E(string type, DateTimeOffset time, object data) => events.Add(template with { Type = type, Stage = "background", TimestampUtc = time, Data = Data(data) });
        E("backgroundWaitStarted", start, new { waitSeconds = 600, heartbeatSeconds = 30 });
        var first = cp.Models[0]; var doc = new ProbeOpenDocument("synthetic", Path.Combine(p.RunDirectory, first.OutputFileName), false, false, false, true, first.SourcePath, false);
        for (var i = 1; i <= 20; i++)
        {
            E("backgroundExternalEventRaised", start.AddSeconds(i * 30).AddMilliseconds(-1), new { result = "Accepted" });
            E("backgroundHeartbeat", start.AddSeconds(i * 30), new { elapsedMs = i * 30000L, documents = new[] { doc } });
        }
        E("backgroundWaitCompleted", start.AddSeconds(600).AddTicks(1), new { elapsedMs = 600000L });
        foreach (var e in old.Skip(boundary + 1)) events.Add(Shift(e, -99990));
        Write(file, events);
        Contract.WriteJson(cpfile, cp with { Results = rows });
        var resultFile = FileOf(p.RunDirectory, $"session-{index}.result.json"); var result = Contract.ReadJson<SessionResult>(resultFile);
        Contract.WriteJson(resultFile, result with { FinishedUtc = result.FinishedUtc.AddMilliseconds(-99990) });

        DiagnosticEvent Shift(DiagnosticEvent e, int ms)
        {
            if (e.Type == "sequenceModelFinished") e = e with { Data = Data(new { modelIndex = e.Data.GetProperty("modelIndex").GetInt32(), result = rows[e.Data.GetProperty("modelIndex").GetInt32() - 1] }) };
            if (e.Type == "sequenceCompleted") e = e with { Data = Data(new { outcome = "sequenceVerified", results = rows, missingSuccessfulModels = Array.Empty<int>() }) };
            return e with { TimestampUtc = e.TimestampUtc.AddMilliseconds(ms) };
        }
    }
    private static void Observe(ParallelProbePlan p)
    {
        var log = Monitor(p); log.Write("parallelProcessesObserved", "monitor", new { phase = "thirdStarted", allAlive = true, sessionCount = 3, pids = new[] { 1001, 1002, 1003 } });
        var starts = Enumerable.Range(1, 3).Select(i => ParallelProbeReview.Events(p.RunDirectory, p.RunId, "session-" + i).Single(e => e.Type == "backgroundWaitStarted").TimestampUtc).ToArray();
        for (var round = 0; round < 2; round++) log.Write("parallelResourcesObserved", "resources", new { samples = Enumerable.Range(1, 3).Select(i => Resource(p, i)).ToArray() });
        log.Write("parallelProcessesObserved", "monitor", new { phase = "completed", allAlive = true, sessionCount = 3, pids = new[] { 1001, 1002, 1003 } });
        EditMonitor(p.RunDirectory, rows => { var at = rows.FindIndex(e => e.Type == "parallelResourcesObserved"); rows[at] = rows[at] with { TimestampUtc = starts.Max().AddSeconds(30) }; });
    }
    private static BackgroundResourceSample Resource(ParallelProbePlan p, int i) => new(i, 1000 + i, Contract.ReadJson<ProcessIdentity>(FileOf(p.RunDirectory, $"session-{i}.pid.json")).StartedUtc, 1000, 2000, 3000, true, null);
    private sealed class FakeProcess(int index, bool fault) : IProbeProcess
    {
        public int Id => 1000 + index; public DateTimeOffset StartedUtc => Started; public bool HasExited => false; public bool Disposed { get; private set; }
        public static readonly DateTimeOffset Started = DateTimeOffset.UtcNow.AddMinutes(-15);
        public BackgroundResourceSample Resource(int i) => fault ? throw new IOException("synthetic metric read failure") : new(i, Id, Started, 1000, 2000, 3000, true, null);
        public void Dispose() => Disposed = true;
    }
    private static void EditMonitor(string dir, Action<List<DiagnosticEvent>> mutate)
    { var file = FileOf(dir, "parallel-monitor.events.jsonl"); var rows = EventReader.Read(file).Events.ToList(); mutate(rows); Write(file, rows); }
    private static void Write(string file, IEnumerable<DiagnosticEvent> rows) => File.WriteAllLines(file, rows.Select((e, i) => JsonSerializer.Serialize(e with { Sequence = i + 1 }, Contract.Json)));
    private static SessionManifest[] Manifests(ParallelProbePlan p) => Enumerable.Range(1, p.SessionCount).Select(i => Manifest(p, i)).ToArray();
    private static EventWriter Monitor(ParallelProbePlan p) => new(Path.Combine(p.RunDirectory, "_logs"), p.RunId, "parallel-monitor");
    private static string FileOf(string dir, string name) => Path.Combine(dir, "_logs", name);
    private static JsonElement Data(object value) => JsonSerializer.SerializeToElement(value, Contract.Json);
    private static void Check(bool condition) { if (!condition) throw new Exception("Background assertion failed"); }
    private static void Throws(Action action) { try { action(); } catch (Exception ex) when (ex is InvalidOperationException or InvalidDataException) { return; } throw new Exception("Expected background rejection"); }
    private static (string Name, Func<Task> Run) Case(string name, Action<string> run) => AsyncCase(name, dir => { run(dir); return Task.CompletedTask; });
    private static (string Name, Func<Task> Run) AsyncCase(string name, Func<string, Task> run) => (name, async () =>
    { var dir = Path.Combine(Path.GetTempPath(), "RevitBatch-background-test-" + Guid.NewGuid().ToString("N")); try { await run(dir); } finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); } });
}
