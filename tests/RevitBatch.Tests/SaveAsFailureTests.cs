using RevitBatch.Core;

internal static class SaveAsFailureTests
{
    public static IEnumerable<(string Name, Action Run)> Cases()
    {
        yield return ("Detached fault manifest and naming stay isolated from local and ordinary commands", () => InDirectory(dir =>
        {
            Directory.CreateDirectory(Path.Combine(dir, "_logs"));
            var sources = new[] { "RSN://revit/A/x.rvt", "RSN://revit/B/X.rvt" };
            var m = new SessionManifest { RunDirectory = dir, SourcePath = sources[0], SequenceSources = sources, Mode = "detach", Operation = "probe-saveas-failure", SaveFailureModelIndex = 1 };
            m.Validate(m.Token, Contract.BuildId);
            foreach (var bad in new[] { m with { Mode = "local" }, m with { SaveFailureModelIndex = null }, m with { SaveFailureModelIndex = 2 }, m with { Audit = true }, m with { OpenAllWorksets = true }, m with { Operation = "probe" }, m with { Operation = "probe-save-failure" }, m with { SourcePath = sources[1] } })
                Reject(() => bad.Validate(bad.Token, Contract.BuildId));
            var queue = new ProbeQueue(sources, "user", "detach");
            Check(queue.Models[0].OutputFileName == "x_отсоединено.rvt" && queue.Models[1].OutputFileName == "X_отсоединено_02.rvt");
            Check(new ProbeQueue(sources, "user").Models[0].OutputFileName == "x_user.rvt");
            Reject(() => new ProbeQueue(sources, "user", "other"));
        }));
        yield return ("SaveAs collision surrounds one callback and removes only its owned directory", () => InDirectory(dir =>
        {
            var path = Path.Combine(dir, "x.rvt"); var keep = Path.Combine(dir, "keep.txt"); File.WriteAllText(keep, "keep");
            var phases = new List<string>(); var calls = 0; var error = new IOException("synthetic SaveAs refusal; no Revit called");
            var result = DirectorySaveAsFault.Run(dir, path, () =>
            {
                calls++; Check(Directory.Exists(path) && !File.Exists(path));
                Check(Directory.GetFiles(path).Select(Path.GetFileName).SequenceEqual(new[] { DirectorySaveAsFault.MarkerName }));
                throw error;
            }, e => phases.Add(e.Phase));
            Check(calls == 1 && ReferenceEquals(error, result.SaveAsException));
            Check(phases.SequenceEqual(new[] { "preparing", "armed", "completed" }));
            var evidence = result.Evidence;
            Check(evidence.Armed && evidence.SaveAsAttempted && !evidence.SaveAsReturned && evidence.CollisionRemoved && evidence.TargetAbsentAfter);
            Check(evidence.SetupError == null && evidence.CleanupError == null && evidence.UnexpectedEntries.Length == 0);
            Check(evidence.MarkerSha256?.Length == 64 && File.ReadAllText(keep) == "keep" && Directory.GetFileSystemEntries(dir).Length == 1);
        }));
        yield return ("SaveAs guards preserve existing files and directories and never call the API", () => InDirectory(dir =>
        {
            var root = Path.Combine(dir, "job"); Directory.CreateDirectory(root);
            var file = Path.Combine(root, "file.rvt"); File.WriteAllText(file, "existing RVT");
            var folder = Path.Combine(root, "folder.rvt"); Directory.CreateDirectory(folder); File.WriteAllText(Path.Combine(folder, "foreign.txt"), "foreign");
            foreach (var path in new[] { file, folder, Path.Combine(dir, "outside.rvt"), Path.Combine(root, "x.txt"), "relative.rvt" })
            {
                var called = false; var attempt = DirectorySaveAsFault.Run(root, path, () => called = true, _ => { });
                Check(!called && !attempt.Evidence.Armed && attempt.Evidence.SetupError != null);
            }
            Check(File.ReadAllText(file) == "existing RVT" && File.ReadAllText(Path.Combine(folder, "foreign.txt")) == "foreign");
            Check(Directory.GetFileSystemEntries(root).Length == 2);
        }));
        yield return ("SaveAs guard refuses a reparse job directory", () => InDirectory(dir =>
        {
            var root = Path.Combine(dir, "job"); var link = Path.Combine(dir, "link"); Directory.CreateDirectory(root);
            try { Directory.CreateSymbolicLink(link, root); } catch (Exception ex) when (OperatingSystem.IsWindows() && ex is UnauthorizedAccessException or IOException) { return; }
            var called = false; var result = DirectorySaveAsFault.Run(link, Path.Combine(link, "x.rvt"), () => called = true, _ => { });
            Check(!called && result.Evidence.SetupError != null && Directory.GetFileSystemEntries(root).Length == 0);
        }));
        yield return ("Occupied destination race preserves foreign directory and cleans staging without SaveAs", () => InDirectory(dir =>
        {
            var path = Path.Combine(dir, "x.rvt"); var called = false;
            var result = DirectorySaveAsFault.Run(dir, path, () => called = true, e =>
            {
                if (e.Phase == "preparing") { Directory.CreateDirectory(path); File.WriteAllText(Path.Combine(path, "foreign.txt"), "keep"); }
            });
            Check(!called && result.Evidence.SetupError != null && !result.Evidence.Armed);
            Check(File.ReadAllText(Path.Combine(path, "foreign.txt")) == "keep" && Directory.GetFileSystemEntries(dir).Length == 1);
            Check(result.Evidence.StagingDirectory != null && !Directory.Exists(result.Evidence.StagingDirectory));
        }));
        yield return ("SaveAs returning unexpectedly stays distinct from failure and cleans its folder", () => InDirectory(dir =>
        {
            var result = DirectorySaveAsFault.Run(dir, Path.Combine(dir, "x.rvt"), () => { }, _ => { });
            Check(result.SaveAsException == null && result.Evidence.SaveAsReturned && result.Evidence.CollisionRemoved && result.Evidence.TargetAbsentAfter);
        }));
        yield return ("Unexpected files or changed ownership marker prevent all recursive cleanup", () => InDirectory(dir =>
        {
            foreach (var changeMarker in new[] { false, true })
            {
                var path = Path.Combine(dir, changeMarker ? "marker.rvt" : "files.rvt"); var error = new IOException("synthetic refusal");
                var result = DirectorySaveAsFault.Run(dir, path, () =>
                {
                    File.WriteAllText(Path.Combine(path, changeMarker ? DirectorySaveAsFault.MarkerName : "foreign.txt"), "preserve");
                    throw error;
                }, _ => { });
                Check(ReferenceEquals(error, result.SaveAsException) && result.Evidence.CleanupError != null && !result.Evidence.CollisionRemoved);
                Check(Directory.Exists(path) && File.ReadAllText(Path.Combine(path, changeMarker ? DirectorySaveAsFault.MarkerName : "foreign.txt")) == "preserve");
            }
        }));
        yield return ("A replacement RVT and unexpected backup survive failed collision cleanup", () => InDirectory(dir =>
        {
            var path = Path.Combine(dir, "x.rvt");
            var result = DirectorySaveAsFault.Run(dir, path, () =>
            {
                File.Delete(Path.Combine(path, DirectorySaveAsFault.MarkerName)); Directory.Delete(path, false);
                File.WriteAllText(path, "unexpected RVT"); Directory.CreateDirectory(Path.Combine(dir, "x_backup"));
            }, _ => { });
            Check(result.Evidence.SaveAsReturned && result.Evidence.CleanupError != null && !result.Evidence.TargetAbsentAfter);
            Check(File.ReadAllText(path) == "unexpected RVT" && result.Evidence.UnexpectedEntries.Length == 2);
        }));
        yield return ("An armed checkpoint failure cleans its folder and never invokes SaveAs", () => InDirectory(dir =>
        {
            var called = false; var path = Path.Combine(dir, "x.rvt");
            var result = DirectorySaveAsFault.Run(dir, path, () => called = true, e => { if (e.Phase == "armed") throw new IOException("checkpoint failed"); });
            Check(!called && result.Evidence.SetupError != null && result.Evidence.CollisionRemoved && result.Evidence.TargetAbsentAfter);
        }));
        yield return ("SaveAs check requires native refusal, owned cleanup and identity-bound retained detached document", () => InDirectory(dir =>
        {
            var (evidence, queue, documents) = Fixture(dir);
            Check(SaveAsFailureCheck.Evaluate(evidence, queue.Results, documents).Passed && queue.IsComplete && !queue.Passed);
            foreach (var bad in new[] { evidence with { Armed = false }, evidence with { TargetWasAbsent = false }, evidence with { SaveAsAttempted = false }, evidence with { SaveAsReturned = true }, evidence with { Phase = "armed" }, evidence with { SaveAsException = null }, evidence with { SaveAsExceptionType = "System.IO.IOException" }, evidence with { SaveAsExceptionType = "Autodesk.Revit.Exceptions.OperationCanceledException" }, evidence with { SaveAsDialogObserved = true }, evidence with { CollisionRemoved = false }, evidence with { TargetAbsentAfter = false }, evidence with { UnexpectedEntries = ["x_backup"] }, evidence with { SetupError = "setup" }, evidence with { CleanupError = "cleanup" }, evidence with { OutputPath = documents[1].PathName } })
                Check(!SaveAsFailureCheck.Evaluate(bad, queue.Results, documents).Passed);
            Check(!SaveAsFailureCheck.Evaluate(null, queue.Results, documents).Passed);
            foreach (var first in new[] { documents[0] with { IsFaultDocument = false }, documents[0] with { IsDetached = false }, documents[0] with { IsWorkshared = false }, documents[0] with { IsReadOnly = true } })
                Check(!SaveAsFailureCheck.Evaluate(evidence, queue.Results, [first, documents[1]]).Passed);
            Check(!SaveAsFailureCheck.Evaluate(evidence, queue.Results, [documents[1]]).Passed);
            Check(!SaveAsFailureCheck.Evaluate(evidence, queue.Results, [.. documents, documents[0]]).Passed);
        }));
        yield return ("SaveAs check rejects incomplete queues and second documents tied to the source", () => InDirectory(dir =>
        {
            var (evidence, queue, documents) = Fixture(dir);
            Check(!SaveAsFailureCheck.Evaluate(evidence, queue.Results.Take(1).ToArray(), documents).Passed);
            Check(!SaveAsFailureCheck.Evaluate(evidence, queue.Results.Reverse().ToArray(), documents).Passed);
            foreach (var second in new[] { documents[1] with { CentralPath = "RSN://revit/Test/y.rvt" }, documents[1] with { IsDetached = true }, documents[1] with { IsWorkshared = false }, documents[1] with { IsModified = true }, documents[1] with { IsReadOnly = true }, documents[1] with { PathName = "" } })
                Check(!SaveAsFailureCheck.Evaluate(evidence, queue.Results, [documents[0], second]).Passed);
        }));
        yield return ("SaveAs TXT carries partial and expected outcomes without masking later failures", () => InDirectory(dir =>
        {
            var id = Guid.NewGuid().ToString("N"); var logs = Path.Combine(dir, "_logs"); var writer = new EventWriter(logs, id, "session-1", 1);
            Contract.WriteJson(Path.Combine(logs, "run-plan.json"), new { runId = id, operation = "probe-saveas-failure" });
            Contract.WriteJson(Path.Combine(logs, "saveas-failure-evidence.json"), new SaveAsFaultEvidence(Path.Combine(dir, "x.rvt")) { Phase = "armed", Armed = true });
            writer.Write("sequencePlanned", "queue"); writer.Write("apiStarting", "SaveAs");
            Check(File.ReadAllText(ReportExporter.Export(dir)).Contains("Последовательный Probe не завершён"));
            var check = new SaveAsFailureCheck(true, []); Contract.WriteJson(Path.Combine(logs, "saveas-failure-check.json"), check);
            writer.Write("saveAsFailureProbeChecked", "verification", check); writer.Write("sequenceFailed", "finished", new { outcome = "sequenceIncomplete" });
            var report = File.ReadAllText(ReportExporter.Export(dir));
            Check(report.Contains("Управляемый отказ SaveAs") && report.Contains("ExitCode 1 в этом опыте ожидаем") && report.Contains("=== saveas-failure-evidence.json ===") && report.Contains("=== saveas-failure-check.json ==="));
            Check(!report.Contains("Две модели последовательно сохранены"));
            writer.Write("sequenceFailed", "finished", new { exception = "failure after check" });
            Check(ReportExporter.Describe(EventReader.Read(writer.PrimaryPath).Events).StartsWith("Ошибка:"));
            writer.Write("launcherFailed", "monitor", new { error = "later launcher failure" });
            Check(ReportExporter.Describe(EventReader.Read(writer.PrimaryPath).Events).StartsWith("Ошибка:"));
        }));
    }

    private static (SaveAsFaultEvidence, ProbeQueue, ProbeOpenDocument[]) Fixture(string dir)
    {
        var queue = new ProbeQueue(["RSN://revit/Test/x.rvt", "RSN://revit/Test/y.rvt"], "user", "detach");
        var first = Path.Combine(dir, queue.Models[0].OutputFileName); var second = Path.Combine(dir, queue.Models[1].OutputFileName);
        // Synthetic evidence tests the decision only; this does not invoke Autodesk code.
        var evidence = new SaveAsFaultEvidence(first) { Phase = "completed", TargetWasAbsent = true, Armed = true, SaveAsAttempted = true, SaveAsException = "synthetic native refusal", SaveAsExceptionType = "Autodesk.Revit.Exceptions.FileAccessException", CollisionRemoved = true, TargetAbsentAfter = true };
        queue.Advance(_ => throw new IOException("synthetic native refusal")); queue.Advance(_ => second);
        return (evidence, queue, [new("same title", "", false, false, true, true, null, true), new("same title", second, false, false, false, true, second)]);
    }
    private static void InDirectory(Action<string> action)
    {
        var dir = Path.Combine(Path.GetTempPath(), "RevitBatchSaveAsTests-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try { action(dir); } finally { Directory.Delete(dir, true); }
    }
    private static void Check(bool condition) { if (!condition) throw new Exception("SaveAs probe assertion failed"); }
    private static void Reject(Action action)
    {
        try { action(); } catch (InvalidDataException) { return; }
        throw new Exception("Expected InvalidDataException");
    }
}
