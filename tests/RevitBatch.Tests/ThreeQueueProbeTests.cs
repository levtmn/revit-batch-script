using System.Diagnostics;
using System.Text.Json;
using RevitBatch.Core;
using RevitBatch.Launcher;
using static ParallelQueueProbeTests;

internal static class ThreeQueueProbeTests
{
    public static IEnumerable<(string Name, Func<Task> Run)> Cases()
    {
        yield return Case("Three-queue plan binds exactly six fixtures and the third manifest", dir =>
        {
            var p = Setup(dir, true);
            Check(p.Queued && p.ThreeProcesses && p.SessionCount == 3 && p.JobOperation == ParallelQueueProbe.ThreeOperation);
            Check(p.Sources(3).SequenceEqual(new[] { "RSN://revit/Test/AR/AR1/Test_S1_AR1_R25.rvt", "RSN://revit/Test/AR/AR1/Test_S2_AR1_R25.rvt" }));
            Check(p.Sessions.SelectMany(s => s.SequenceSources!).Distinct().Count() == 6);
            foreach (var m in Manifests(p)) m.Validate(m.Token, Contract.BuildId, FileOf(dir, m.SessionName + ".manifest.json"));
            foreach (var bad in new[] { p with { ThreeProcesses = false }, p with { Queued = false }, p with { Sessions = p.Sessions.Take(2).ToArray() }, p with { Sessions = p.Sessions.Reverse().ToArray() } }) Throws(bad.Validate);
            var third = Manifest(p, 3);
            foreach (var bad in new[] { third with { Operation = ParallelQueueProbe.Operation }, third with { Operation = "probe-sequence" }, third with { SessionIndex = 2 }, third with { SequenceSources = p.Sources(2) }, third with { Audit = true }, third with { OpenAllWorksets = true }, third with { Mode = "detach" } })
                Throws(() => bad.Validate(bad.Token, Contract.BuildId, FileOf(dir, "session-3.manifest.json")));
            Throws(() => third.Validate(third.Token, Contract.BuildId, FileOf(dir, "session-2.manifest.json")));
        });
        yield return Case("Legacy one/two-model parallel commands cannot acquire a third slot", dir =>
        {
            foreach (var queued in new[] { false, true })
            {
                var trial = Path.Combine(dir, queued.ToString()); Directory.CreateDirectory(trial);
                var p = ParallelProbePlan.Create(Guid.NewGuid().ToString("N"), trial, queued);
                Check(p.SessionCount == 2 && !p.ThreeProcesses); Throws(() => p.Manifest(3));
                var third = p.Manifest(1) with { SessionIndex = 3 };
                Throws(() => third.Validate(third.Token, Contract.BuildId));
            }
        });
        yield return Case("Six-model review exports all three bound checkpoints and journals without tokens", dir =>
        {
            var p = Complete(dir); var r = ParallelProbeReview.Evaluate(dir);
            Check(r.Passed && r.SessionCount == 3 && r.Sessions.All(s => s.Passed && s.Models.Length == 2));
            var report = File.ReadAllText(ReportExporter.Export(dir));
            Check(report.Contains("Три параллельные очереди по две модели подтверждены"));
            foreach (var m in Manifests(p))
                Check(report.Contains(m.SessionName + ".sequence-progress.json") && report.Contains("SYNTHETIC QUEUE JOURNAL " + m.SessionIndex) && !report.Contains(m.Token));
        });
        yield return Case("Missing or foreign third identity/claim/result/checkpoint cannot inherit two passing queues", dir =>
        {
            foreach (var kind in new[] { "pid", "claim", "result", "checkpoint", "foreignClaim", "foreignResult", "foreignCheckpoint" })
            {
                var trial = Path.Combine(dir, kind); Complete(trial);
                if (kind is "pid" or "claim" or "result" or "checkpoint") File.Delete(FileOf(trial, "session-3." + (kind == "checkpoint" ? "sequence-progress" : kind) + ".json"));
                if (kind == "foreignClaim") { var f = FileOf(trial, "session-3.claim.json"); var c = Contract.ReadJson<SessionClaim>(f); Contract.WriteJson(f, c with { SessionIndex = 2 }); }
                if (kind == "foreignResult") { var f = FileOf(trial, "session-3.result.json"); var c = Contract.ReadJson<SessionResult>(f); Contract.WriteJson(f, c with { SessionIndex = 2 }); }
                if (kind == "foreignCheckpoint") File.Copy(FileOf(trial, "session-2.sequence-progress.json"), FileOf(trial, "session-3.sequence-progress.json"), true);
                var r = ParallelProbeReview.Evaluate(trial); Check(!r.Passed && r.Sessions.Take(2).All(s => s.Passed) && !r.Sessions[2].Passed);
            }
        });
        yield return Case("Third event stream rejects peer PID/index and duplicate journal binding", dir =>
        {
            foreach (var kind in new[] { "pid", "index", "journal" })
            {
                var trial = Path.Combine(dir, kind); var p = Complete(trial);
                Edit(trial, 3, rows =>
                {
                    if (kind != "journal") for (var i = 0; i < rows.Count; i++) rows[i] = kind == "pid" ? rows[i] with { Pid = 1002 } : rows[i] with { SessionIndex = 2 };
                    else { var i = rows.FindIndex(e => e.Type == "ready"); rows[i] = rows[i] with { Data = Data(new { pid = 1003, buildId = p.BuildId, journalPath = Path.Combine(trial, "journal-queue-2.txt"), username = "Ewg" }) }; }
                });
                Check(!ParallelProbeReview.Evaluate(trial).Passed);
            }
        });
        yield return Case("Pairwise lifetime observations never certify three processes", dir =>
        {
            foreach (var kind in new[] { "pair", "false", "count", "pids", "phase" })
            {
                var trial = Path.Combine(dir, kind); var p = Setup(trial, true); foreach (var i in Enumerable.Range(1, 3)) Seed(p, i);
                var log = Monitor(p);
                foreach (var phase in new[] { kind == "phase" ? "secondStarted" : "thirdStarted", "completed" })
                {
                    if (kind == "pair") log.Write("parallelProcessesObserved", "monitor", new { phase, bothAlive = true, pids = new[] { 1001, 1002 } });
                    else log.Write("parallelProcessesObserved", "monitor", new { phase, allAlive = kind != "false", sessionCount = kind == "count" ? 2 : 3, pids = kind == "pids" ? new[] { 1001, 1002, 1002 } : new[] { 1001, 1002, 1003 } });
                }
                var r = ParallelProbeReview.Evaluate(trial); Check(!r.Passed && r.Sessions.All(s => s.Passed));
            }
        });
        yield return Case("Three-process completion must be observed after the last third-session result", dir =>
        {
            var p = Complete(dir); var f = FileOf(dir, "session-3.result.json"); var r = Contract.ReadJson<SessionResult>(f);
            Contract.WriteJson(f, r with { FinishedUtc = DateTimeOffset.UtcNow.AddMinutes(1) });
            var check = ParallelProbeReview.Evaluate(dir); Check(!check.Passed && !check.CompletionLivenessObserved && check.Sessions.All(s => s.Passed));
        });
        yield return AsyncCase("Third start uses the preceding session's timeout and minimum gap", async dir =>
        {
            var p = Setup(dir, true); long ticks = 0; var starts = new List<long>(); var fs = new List<FakeProcess>(); var released = false;
            var review = await ParallelProbeRunner.Run(p, Manifests(p), "synthetic.exe", 5, Monitor(p), new StringWriter(), default,
                (m, _) =>
                {
                    starts.Add(ticks); if (m.SessionIndex != 2) Seed(p, m.SessionIndex);
                    var f = new FakeProcess(1000 + m.SessionIndex); fs.Add(f); return f;
                }, () => ticks, () =>
                {
                    ticks += 1000;
                    if (starts.Count == 3 && !released) { Seed(p, 2); released = true; }
                    Check(ticks <= 12000); return Task.CompletedTask;
                });
            Check(starts.SequenceEqual(new long[] { 0, 3000, 8000 }) && released && review.Passed && fs.All(f => f.Disposed && !f.HasExited));
        });
        yield return AsyncCase("Failed or rejected middle process does not suppress the third queue", async dir =>
        {
            foreach (var kind in new[] { "start", "rejection", "exited" })
            {
                var trial = Path.Combine(dir, kind); var p = Setup(trial, true); long ticks = 0; var slots = new List<int>(); var fs = new List<FakeProcess>();
                var r = await ParallelProbeRunner.Run(p, Manifests(p), "synthetic.exe", 180, Monitor(p), new StringWriter(), default,
                    (m, _) =>
                    {
                        slots.Add(m.SessionIndex);
                        if (m.SessionIndex == 2 && kind == "start") throw new IOException("synthetic middle start failure");
                        var f = new FakeProcess(1000 + m.SessionIndex, m.SessionIndex == 2 && kind == "exited"); fs.Add(f);
                        if (m.SessionIndex == 2 && kind == "rejection") Contract.WriteJson(FileOf(trial, "bootstrap-rejection-1002.json"), new { pid = 1002, runId = p.RunId, startedUtc = FakeProcess.Started });
                        else if (m.SessionIndex != 2) Seed(p, m.SessionIndex);
                        return f;
                    }, () => ticks, () => { ticks += 1000; Check(ticks <= 12000); return Task.CompletedTask; });
                Check(slots.SequenceEqual(new[] { 1, 2, 3 }) && !r.Passed && r.Sessions[0].Passed && !r.Sessions[1].Passed && r.Sessions[2].Passed && fs.All(f => f.Disposed));
            }
        });
        yield return AsyncCase("Cancellation after one or two starts leaves remaining three-process slots unstarted", async dir =>
        {
            foreach (var stopAfter in new[] { 1, 2 })
            {
                var trial = Path.Combine(dir, stopAfter.ToString()); var p = Setup(trial, true); long ticks = 0; using var stop = new CancellationTokenSource(); var fs = new List<FakeProcess>();
                var r = await ParallelProbeRunner.Run(p, Manifests(p), "synthetic.exe", 180, Monitor(p), new StringWriter(), stop.Token,
                    (m, _) => { Seed(p, m.SessionIndex); var f = new FakeProcess(1000 + m.SessionIndex); fs.Add(f); if (fs.Count == stopAfter) stop.Cancel(); return f; },
                    () => ticks, () => { ticks += 1000; return Task.CompletedTask; });
                Check(!r.Passed && fs.Count == stopAfter && fs.All(f => f.Disposed && !f.HasExited) && !File.Exists(FileOf(trial, "session-3.pid.json")));
            }
        });
        yield return AsyncCase("Three-process runner rejects truncated, duplicate-token or reordered manifests before start", async dir =>
        {
            var p = Setup(dir, true); var ms = Manifests(p); var starts = 0;
            foreach (var bad in new[] { ms.Take(2).ToArray(), new[] { ms[0], ms[1], ms[2] with { Token = ms[0].Token } }, ms.Reverse().ToArray() })
            {
                try { await ParallelProbeRunner.Run(p, bad, "synthetic.exe", 180, Monitor(p), new StringWriter(), default, (_, _) => { starts++; throw new Exception("Unexpected start"); }); }
                catch (InvalidDataException) { continue; }
                throw new Exception("Expected manifest rejection");
            }
            Check(starts == 0);
        });
        yield return AsyncCase("Three real synthetic children publish six records and stay alive through review", async dir =>
        {
            var p = Setup(dir, true); var originals = new List<Process>();
            try
            {
                var r = await ParallelProbeRunner.Run(p, Manifests(p), "synthetic.exe", 10, Monitor(p), new StringWriter(), default, (m, path) =>
                {
                    var psi = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? Environment.ProcessPath!) { UseShellExecute = false };
                    psi.ArgumentList.Add(typeof(ThreeQueueProbeTests).Assembly.Location); psi.ArgumentList.Add("--synthetic-parallel-child");
                    psi.Environment[Contract.ManifestVariable] = path; psi.Environment[Contract.TokenVariable] = m.Token;
                    var child = Process.Start(psi)!; originals.Add(child); return new NativeProbeProcess(Process.GetProcessById(child.Id));
                });
                Check(r.Passed && r.SessionCount == 3 && r.Sessions.Sum(s => s.Models.Length) == 6 && originals.Count == 3 && originals.All(c => !c.HasExited));
            }
            finally
            {
                File.WriteAllText(Path.Combine(dir, "synthetic-release"), "release");
                foreach (var child in originals) { await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(25)); Check(child.ExitCode == 0); child.Dispose(); }
            }
        });
    }

    private static ParallelProbePlan Complete(string dir)
    { var p = Setup(dir, true); foreach (var i in Enumerable.Range(1, 3)) Seed(p, i); var log = Monitor(p); foreach (var phase in new[] { "thirdStarted", "completed" }) log.Write("parallelProcessesObserved", "monitor", new { phase, allAlive = true, sessionCount = 3, pids = new[] { 1001, 1002, 1003 } }); return p; }
    private static SessionManifest[] Manifests(ParallelProbePlan p) => Enumerable.Range(1, p.SessionCount).Select(i => Manifest(p, i)).ToArray();
    private static EventWriter Monitor(ParallelProbePlan p) => new(Path.Combine(p.RunDirectory, "_logs"), p.RunId, "parallel-monitor");
    private sealed class FakeProcess(int pid, bool exited = false) : IProbeProcess
    { public static readonly DateTimeOffset Started = DateTimeOffset.UtcNow.AddMinutes(-1); public int Id => pid; public DateTimeOffset StartedUtc => Started; public bool HasExited => exited; public bool Disposed { get; private set; } public void Dispose() => Disposed = true; }
    private static string FileOf(string dir, string name) => Path.Combine(dir, "_logs", name);
    private static JsonElement Data(object value) => JsonSerializer.SerializeToElement(value, Contract.Json);
    private static void Check(bool value) { if (!value) throw new Exception("Three-queue assertion failed"); }
    private static void Throws(Action action) { try { action(); } catch (InvalidDataException) { return; } throw new Exception("Expected three-queue rejection"); }
    private static (string Name, Func<Task> Run) Case(string name, Action<string> run) => AsyncCase(name, dir => { run(dir); return Task.CompletedTask; });
    private static (string Name, Func<Task> Run) AsyncCase(string name, Func<string, Task> run) => (name, async () =>
    { var dir = Path.Combine(Path.GetTempPath(), "RevitBatch-three-test-" + Guid.NewGuid().ToString("N")); try { await run(dir); } finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); } });
}
