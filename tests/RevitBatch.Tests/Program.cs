using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using RevitBatch.Core;
using RevitBatch.Launcher;

if (args.FirstOrDefault() == "--synthetic-parallel-child") return await ParallelProbeTests.SyntheticChild();

if (args.FirstOrDefault() == "--reference-info")
{
    var files = args.Skip(1).Select(path => new { name = Path.GetFileName(path), version = FileVersionInfo.GetVersionInfo(path).FileVersion, sha256 = Contract.Hash(path) }).ToArray();
    if (files.Length != 2 || files.Any(f => f.version != Contract.RevitVersion)) throw new InvalidDataException("Expected both API files at " + Contract.RevitVersion);
    Console.WriteLine(JsonSerializer.Serialize(new { buildId = Contract.BuildId, files }, Contract.Json));
    return 0;
}

var failed = 0;
var count = 0;
await Test("Campaign handoff preserves exact source reports and rejects invalid inputs", CampaignReportTests.Run);
await Test("Batch verification folder prompt retries safely and preserves strict binding", BatchTargetPromptTests.Run);
foreach (var pathCase in PathInputTests.Cases()) await Test(pathCase.Name, pathCase.Run);
await Test("Report export proposes only a bound batch and accepts an explicit alternative", ReportExportCommandTests.Run);
if (args.FirstOrDefault() == "--ui-default-tests")
{
    foreach (var test in UiDefaultTests.Cases()) await TestAsync(test.Name,test.Run);
    Console.WriteLine($"{count - failed}/{count} test groups passed.");
    return failed==0?0:1;
}
if (args.FirstOrDefault() == "--saved-failure-tests")
{
    foreach (var test in SavedFailuresTests.Cases()) await TestAsync(test.Name,test.Run);
    Console.WriteLine($"{count - failed}/{count} test groups passed.");
    return failed==0?0:1;
}
if (args.FirstOrDefault() == "--batch-reopen-tests")
{
    foreach (var test in BatchReopenTargetTests.Cases()) await TestAsync(test.Name, test.Run);
    Console.WriteLine($"{count - failed}/{count} test groups passed.");
    return failed == 0 ? 0 : 1;
}
if (args.FirstOrDefault() == "--batch-local-tests")
{
    foreach (var test in BatchLocalTests.Cases()) await TestAsync(test.Name, test.Run);
    Console.WriteLine($"{count - failed}/{count} test groups passed.");
    return failed == 0 ? 0 : 1;
}
if (args.FirstOrDefault() == "--batch-options-tests")
{
    foreach (var test in BatchOptionsTests.Cases()) await TestAsync(test.Name, test.Run);
    Console.WriteLine($"{count - failed}/{count} test groups passed.");
    return failed == 0 ? 0 : 1;
}
if (args.FirstOrDefault() == "--batch-failure-tests")
{
    foreach (var test in BatchFailuresTests.Cases()) await TestAsync(test.Name,test.Run);
    Console.WriteLine($"{count - failed}/{count} test groups passed.");
    return failed==0?0:1;
}
if (args.FirstOrDefault() == "--message-inspection-tests")
{
    foreach (var test in MessageInspectionTests.Cases().Concat(DimensionResolutionTests.Cases()).Concat(CoordinationResolutionTests.Cases())) await Test(test.Name, test.Run);
    Console.WriteLine($"{count - failed}/{count} test groups passed.");
    return failed == 0 ? 0 : 1;
}
if (args.FirstOrDefault() == "--parallel-rule-tests")
{
    foreach (var test in ParallelRuleTests.Cases()) await TestAsync(test.Name, test.Run);
    Console.WriteLine($"{count - failed}/{count} test groups passed.");
    return failed == 0 ? 0 : 1;
}
foreach (var test in BackgroundProbeTests.Cases().Concat(ThreeQueueProbeTests.Cases()).Concat(ParallelQueueProbeTests.Cases()).Concat(ParallelProbeTests.Cases())) await TestAsync(test.Name, test.Run);
foreach (var test in UiDefaultTests.Cases().Concat(SavedFailuresTests.Cases()).Concat(BatchFailuresTests.Cases()).Concat(BatchReopenTargetTests.Cases()).Concat(ParallelRuleTests.Cases()).Concat(RuleRemovalTests.Cases()).Concat(DialogRulesTests.Cases()).Concat(BatchOptionsTests.Cases()).Concat(BatchLocalTests.Cases())) await TestAsync(test.Name, test.Run);
foreach (var test in PrepareRunTests.Cases()) await TestAsync(test.Name, test.Run);
foreach (var test in MessageInspectionTests.Cases().Concat(DimensionResolutionTests.Cases()).Concat(CoordinationResolutionTests.Cases())) await Test(test.Name, test.Run);
foreach (var test in OutputPlanTests.Cases()) await Test(test.Name, test.Run);
foreach (var test in ListServerCheckTests.Cases()) await TestAsync(test.Name, test.Run);
foreach (var test in BatchListParserTests.Cases()) await Test(test.Name, test.Run);
foreach (var test in SaveAsFailureTests.Cases()) await Test(test.Name, test.Run);
await Test("RSN normalization, Cyrillic, folder escaping and names", () =>
{
    var p = RsnPath.Parse(" \"rsn:\\\\revit\\Тест A\\модель.RVT\" ");
    Equal("RSN://revit/Тест A/модель.RVT", p.Normalized);
    Equal(Uri.EscapeDataString("Тест A"), p.RestFolder);
    Equal("модель_Иван_Петров.rvt", p.OutputName("local", "Иван:Петров"));
    Equal("модель_отсоединено.rvt", p.OutputName("detach", "any"));
    Equal("|", RsnPath.Parse("RSN://revit/x.rvt").RestFolder);
});
await Test("RSN rejects invalid sources", () =>
{
    foreach (var p in new[] { "http://revit/a.rvt", "RSN:///a.rvt", "RSN://revit/../a.rvt", "RSN://revit/a//b.rvt", "RSN://revit/a?.rvt", "RSN://revit/.rvt", "RSN://revit/a.txt" }) Throws<FormatException>(() => RsnPath.Parse(p));
});
await Test("Manifest refuses token, build, schema and mode mismatches", () => WithDirectory(dir =>
{
    Directory.CreateDirectory(Path.Combine(dir, "_logs"));
    var m = new SessionManifest { RunDirectory = dir, SourcePath = "RSN://revit/Test/x.rvt" };
    m.Validate(m.Token, Contract.BuildId);
    Throws<InvalidDataException>(() => m.Validate("bad", Contract.BuildId));
    Throws<InvalidDataException>(() => m.Validate(m.Token, "other"));
    Throws<InvalidDataException>(() => (m with { SchemaVersion = 999 }).Validate(m.Token, Contract.BuildId));
    Throws<InvalidDataException>(() => (m with { Mode = "overwrite" }).Validate(m.Token, Contract.BuildId));
}));
await Test("Sequence plan preserves two sources and disambiguates equal output names", () =>
{
    var queue = new ProbeQueue(["RSN://revit/AR/x.rvt", "RSN://revit/KR/X.rvt"], "Иван:Петров");
    Equal("RSN://revit/AR/x.rvt", queue.Models[0].SourcePath);
    Equal("RSN://revit/KR/X.rvt", queue.Models[1].SourcePath);
    Equal("x_Иван_Петров.rvt", queue.Models[0].OutputFileName);
    Equal("X_Иван_Петров_02.rvt", queue.Models[1].OutputFileName);
    Equal(1, queue.Models[0].Index); Equal(2, queue.Models[1].Index);
    Check(!queue.IsComplete && !queue.Passed && queue.Results.Count == 0);
    Throws<InvalidDataException>(() => new ProbeQueue(["RSN://revit/x.rvt", "rsn:\\\\REVIT\\X.RVT"], "user"));
    Throws<InvalidDataException>(() => new ProbeQueue(["RSN://revit/x.rvt"], "user"));
    Throws<InvalidDataException>(() => new ProbeQueue(["RSN://revit/x.rvt", ""], "user"));
    Throws<InvalidDataException>(() => new ProbeQueue(null!, "user"));
});
await Test("Sequence manifest rejects other modes, options and mixed operations", () => WithDirectory(dir =>
{
    Directory.CreateDirectory(Path.Combine(dir, "_logs"));
    var m = new SessionManifest { RunDirectory = dir, SourcePath = "RSN://revit/Test/x.rvt", Operation = "probe-sequence", SequenceSources = ["RSN://revit/Test/x.rvt", "RSN://revit/Test/y.rvt"] };
    m.Validate(m.Token, Contract.BuildId);
    foreach (var bad in new[] { m with { Mode = "detach" }, m with { Audit = true }, m with { OpenAllWorksets = true }, m with { SourcePath = m.SequenceSources[1] }, m with { Operation = "probe" }, m with { SequenceSources = null! } })
        Throws<InvalidDataException>(() => bad.Validate(bad.Token, Contract.BuildId));
}));
await Test("Queue executes only one model per advance and cannot replay a finished queue", () =>
{
    var queue = new ProbeQueue(["RSN://revit/Test/x.rvt", "RSN://revit/Test/y.rvt"], "user");
    var order = new List<int>();
    var first = queue.Advance(model => { order.Add(model.Index); return model.OutputFileName; });
    Equal(1, order.Count); Check(!queue.IsComplete && !queue.Passed);
    var second = queue.Advance(model =>
    {
        Equal("savedVerified", queue.Results.Single().Outcome);
        Check(first.FinishedUtc <= DateTimeOffset.UtcNow);
        order.Add(model.Index); return model.OutputFileName;
    });
    Check(order.SequenceEqual(new[] { 1, 2 })); Check(queue.Passed && queue.IsComplete);
    Check(second.StartedUtc >= first.FinishedUtc);
    Throws<InvalidOperationException>(() => queue.Advance(_ => throw new Exception("must never run")));
    Equal(2, queue.Results.Count);
});
await Test("Model exception is retained and the second model can still complete without session success", () =>
{
    var queue = new ProbeQueue(["RSN://revit/Test/x.rvt", "RSN://revit/Test/y.rvt"], "user");
    var failedModel = queue.Advance(_ => throw new IOException("synthetic save failure, no Revit called"));
    Equal("failed", failedModel.Outcome); Check(failedModel.Error!.Contains("synthetic save failure"));
    Equal(null, failedModel.OutputPath); Equal(1, queue.Results.Count); Check(!queue.IsComplete);
    var next = queue.Advance(model => { Equal(2, model.Index); return model.OutputFileName; });
    Equal("savedVerified", next.Outcome); Check(queue.IsComplete && !queue.Passed);
});
await Test("Interrupted sequence TXT retains the first result without promoting it to session completion", () => WithDirectory(dir =>
{
    var logs = Path.Combine(dir, "_logs"); var id = Guid.NewGuid().ToString("N");
    var queue = new ProbeQueue(["RSN://revit/Test/x.rvt", "RSN://revit/Test/y.rvt"], "user");
    Contract.WriteJson(Path.Combine(logs, "run-plan.json"), new { runId = id, operation = "probe-sequence" });
    var writer = new EventWriter(logs, id, "session-1", 1);
    writer.Write("sequencePlanned", "queue", new { models = queue.Models });
    var first = queue.Advance(m => Path.Combine(dir, m.OutputFileName));
    Contract.WriteJson(Path.Combine(logs, "sequence-progress.json"), new ProbeQueueProgress(id, queue.Models.ToArray(), queue.Results.ToArray(), queue.IsComplete, queue.Passed));
    var restored = Contract.ReadJson<ProbeQueueProgress>(Path.Combine(logs, "sequence-progress.json"));
    Equal(1, restored.Results.Length); Equal(2, restored.Models.Length); Check(!restored.AllSavesVerified);
    writer.Write("sequenceModelFinished", "queue", new { result = first });
    var report = File.ReadAllText(ReportExporter.Export(dir));
    Check(report.Contains("Последовательный Probe не завершён")); Check(report.Contains("=== sequence-progress.json ==="));
    Check(report.Contains("y_user.rvt")); Check(report.Contains("savedVerified")); Check(report.Contains("\"isComplete\": false"));
    writer.Write("sequenceFailed", "finished", new { reason = "synthetic interruption" });
    Check(ReportExporter.Describe(EventReader.Read(writer.PrimaryPath).Events).Contains("Ошибка:"));
    writer.Write("sequenceCompleted", "finished");
    Check(ReportExporter.Describe(EventReader.Read(writer.PrimaryPath).Events).Contains("Две модели последовательно сохранены"));
}));
await Test("Save-failure command is explicitly isolated from ordinary manifests", () => WithDirectory(dir =>
{
    Directory.CreateDirectory(Path.Combine(dir, "_logs"));
    var m = new SessionManifest { RunDirectory = dir, SourcePath = "RSN://revit/Test/x.rvt", SequenceSources = ["RSN://revit/Test/x.rvt", "RSN://revit/Test/y.rvt"], Operation = "probe-save-failure", SaveFailureModelIndex = 1 };
    m.Validate(m.Token, Contract.BuildId);
    foreach (var bad in new[] { m with { SaveFailureModelIndex = null }, m with { SaveFailureModelIndex = 2 }, m with { Operation = "probe-sequence" }, m with { Mode = "detach" }, m with { Audit = true }, m with { OpenAllWorksets = true } })
        Throws<InvalidDataException>(() => bad.Validate(bad.Token, Contract.BuildId));
}));
await Test("Read-only injection surrounds the supplied save and preserves its exception and file", () => WithDirectory(dir =>
{
    var path = Path.Combine(dir, "x.rvt"); File.WriteAllText(path, "synthetic fixture, not an RVT");
    var before = File.GetAttributes(path); var hash = Contract.Hash(path); var error = new IOException("synthetic native delegate failure");
    var phases = new List<string>();
    var attempt = ReadOnlySaveFault.Run(dir, path, () =>
    {
        Check((File.GetAttributes(path) & FileAttributes.ReadOnly) != 0);
        Check(phases.SequenceEqual(new[] { "armed" })); throw error;
    }, e => phases.Add(e.Phase));
    Check(ReferenceEquals(error, attempt.SaveException)); Check(phases.SequenceEqual(new[] { "armed", "completed" }));
    var evidence = attempt.Evidence;
    Check(evidence.Armed && evidence.SaveAttempted && !evidence.SaveReturned && evidence.AttributesRestored);
    Equal(typeof(IOException).FullName, evidence.SaveExceptionType); Equal(null, evidence.SetupError); Equal(null, evidence.CleanupError);
    Equal(before, File.GetAttributes(path)); Equal(hash, evidence.BeforeSha256); Equal(hash, evidence.AfterSha256);
}));
await Test("Fault guards reject outside, non-RVT, missing and already read-only files without calling Save", () => WithDirectory(dir =>
{
    var root = Path.Combine(dir, "job"); Directory.CreateDirectory(root);
    var outside = Path.Combine(dir, "outside.rvt"); var text = Path.Combine(root, "x.txt"); var locked = Path.Combine(root, "readonly.rvt");
    foreach (var p in new[] { outside, text, locked }) File.WriteAllText(p, "keep");
    var original = File.GetAttributes(locked); File.SetAttributes(locked, original | FileAttributes.ReadOnly);
    try
    {
        foreach (var p in new[] { outside, text, locked, Path.Combine(root, "missing.rvt") })
        {
            var called = false;
            var attempt = ReadOnlySaveFault.Run(root, p, () => called = true, _ => { });
            Check(!called && !attempt.Evidence.Armed && !attempt.Evidence.SaveAttempted); Check(attempt.Evidence.SetupError != null);
        }
        Equal("keep", File.ReadAllText(outside)); Check((File.GetAttributes(locked) & FileAttributes.ReadOnly) != 0);
    }
    finally { File.SetAttributes(locked, original); }
}));
await Test("Fault guard refuses a symlink file or job folder", () => WithDirectory(dir =>
{
    if (OperatingSystem.IsWindows()) return; // Creating symlinks on Windows requires separate host permissions.
    var real = Path.Combine(dir, "real"); Directory.CreateDirectory(real);
    var path = Path.Combine(real, "x.rvt"); File.WriteAllText(path, "keep");
    var fileLink = Path.Combine(real, "link.rvt"); File.CreateSymbolicLink(fileLink, path);
    var folderLink = Path.Combine(dir, "link"); Directory.CreateSymbolicLink(folderLink, real);
    foreach (var pair in new[] { (real, fileLink), (folderLink, Path.Combine(folderLink, "x.rvt")) })
    {
        var called = false; var result = ReadOnlySaveFault.Run(pair.Item1, pair.Item2, () => called = true, _ => { });
        Check(!called && result.Evidence.SetupError != null);
    }
    Check((File.GetAttributes(path) & FileAttributes.ReadOnly) == 0); Equal("keep", File.ReadAllText(path));
}));
await Test("Unexpected Save success is recorded and attributes restore even if the file changed", () => WithDirectory(dir =>
{
    var path = Path.Combine(dir, "x.rvt"); File.WriteAllText(path, "before"); var before = File.GetAttributes(path);
    var attempt = ReadOnlySaveFault.Run(dir, path, () =>
    {
        File.SetAttributes(path, before); File.WriteAllText(path, "simulated unexpected save");
    }, _ => { });
    Check(attempt.Evidence.SaveReturned && attempt.SaveException == null && attempt.Evidence.AttributesRestored);
    Check(attempt.Evidence.BeforeSha256 != attempt.Evidence.AfterSha256); Equal(before, File.GetAttributes(path));
}));
await Test("Checkpoint failure before Save still restores attributes and does not invent a native exception", () => WithDirectory(dir =>
{
    var path = Path.Combine(dir, "x.rvt"); File.WriteAllText(path, "keep"); var before = File.GetAttributes(path); var called = false;
    var attempt = ReadOnlySaveFault.Run(dir, path, () => called = true, e => { if (e.Phase == "armed") throw new IOException("checkpoint unavailable"); });
    Check(!called && !attempt.Evidence.SaveAttempted && attempt.SaveException == null);
    Check(attempt.Evidence.SetupError!.Contains("checkpoint unavailable")); Check(attempt.Evidence.AttributesRestored);
    Equal(before, File.GetAttributes(path)); Equal(attempt.Evidence.BeforeSha256, attempt.Evidence.AfterSha256);
}));
await Test("Cleanup failure is explicit and never replaces the captured save exception", () => WithDirectory(dir =>
{
    var path = Path.Combine(dir, "x.rvt"); File.WriteAllText(path, "keep"); var original = File.GetAttributes(path); var error = new IOException("save failed");
    var attempt = ReadOnlySaveFault.Run(dir, path, () => { File.SetAttributes(path, original); File.Delete(path); throw error; }, _ => { });
    Check(ReferenceEquals(error, attempt.SaveException)); Check(!attempt.Evidence.AttributesRestored && attempt.Evidence.CleanupError != null);
    Equal(null, attempt.Evidence.AfterSha256);
}));
await Test("Fault acceptance requires actual failure, restoration, unchanged bytes and both open documents", () => WithDirectory(dir =>
{
    var queue = new ProbeQueue(["RSN://revit/Test/x.rvt", "RSN://revit/Test/y.rvt"], "user");
    var firstPath = Path.Combine(dir, queue.Models[0].OutputFileName); var secondPath = Path.Combine(dir, queue.Models[1].OutputFileName); File.WriteAllText(firstPath, "keep");
    var attempt = ReadOnlySaveFault.Run(dir, firstPath, () => throw new IOException("synthetic Save failed"), _ => { });
    queue.Advance(_ => throw attempt.SaveException!); queue.Advance(_ => secondPath);
    ProbeOpenDocument[] documents = [new("x", firstPath, false, false), new("y", secondPath, false, false)];
    Check(SaveFailureCheck.Evaluate(attempt.Evidence, queue.Results, documents).Passed); Check(queue.IsComplete && !queue.Passed);
    foreach (var bad in new[] { attempt.Evidence with { SaveReturned = true }, attempt.Evidence with { SaveAttempted = false }, attempt.Evidence with { Armed = false }, attempt.Evidence with { BeforeSha256 = null }, attempt.Evidence with { AfterSha256 = "changed" }, attempt.Evidence with { AttributesRestored = false }, attempt.Evidence with { SetupError = "setup" }, attempt.Evidence with { CleanupError = "cleanup" }, attempt.Evidence with { SaveDialogObserved = true }, attempt.Evidence with { SaveExceptionType = "Autodesk.Revit.Exceptions.OperationCanceledException" } })
        Check(!SaveFailureCheck.Evaluate(bad, queue.Results, documents).Passed);
    Check(!SaveFailureCheck.Evaluate(null, queue.Results, documents).Passed);
    Check(!SaveFailureCheck.Evaluate(attempt.Evidence, queue.Results.Take(1).ToArray(), documents).Passed);
    Check(!SaveFailureCheck.Evaluate(attempt.Evidence, queue.Results, documents.Skip(1).ToArray()).Passed);
    Check(!SaveFailureCheck.Evaluate(attempt.Evidence, queue.Results, [documents[0] with { IsReadOnly = true }, documents[1]]).Passed);
    Check(!SaveFailureCheck.Evaluate(attempt.Evidence, queue.Results, [documents[0], documents[1] with { IsModified = true }]).Passed);
    Check(!SaveFailureCheck.Evaluate(attempt.Evidence, queue.Results, [documents[0], documents[1] with { IsReadOnly = true }]).Passed);
    Check(!SaveFailureCheck.Evaluate(attempt.Evidence with { OutputPath = secondPath }, queue.Results, documents).Passed);
}));
await Test("Fault TXT preserves partial queue semantics and cannot mask a later launcher failure", () => WithDirectory(dir =>
{
    var id = Guid.NewGuid().ToString("N"); var logs = Path.Combine(dir, "_logs"); var writer = new EventWriter(logs, id, "session-1", 1);
    Contract.WriteJson(Path.Combine(logs, "run-plan.json"), new { runId = id, operation = "probe-save-failure", saveFailureModelIndex = 1 });
    Contract.WriteJson(Path.Combine(logs, "save-failure-evidence.json"), new SaveFaultEvidence(Path.Combine(dir, "x.rvt")) { Phase = "armed", Armed = true });
    writer.Write("sequencePlanned", "queue");
    writer.Write("apiStarting", "Save");
    Check(File.ReadAllText(ReportExporter.Export(dir)).Contains("Последовательный Probe не завершён"));
    var check = new SaveFailureCheck(true, []); Contract.WriteJson(Path.Combine(logs, "save-failure-check.json"), check);
    writer.Write("saveFailureProbeChecked", "verification", check); writer.Write("sequenceFailed", "finished", new { outcome = "sequenceIncomplete" });
    var report = File.ReadAllText(ReportExporter.Export(dir));
    Check(report.Contains("ExitCode 1 в этом опыте ожидаем")); Check(report.Contains("=== save-failure-evidence.json ===")); Check(report.Contains("=== save-failure-check.json ==="));
    Check(!report.Contains("Две модели последовательно сохранены"));
    writer.Write("sequenceFailed", "finished", new { exception = "failure after the check" });
    Check(ReportExporter.Describe(EventReader.Read(writer.PrimaryPath).Events).Contains("Ошибка:"));
    writer.Write("launcherFailed", "monitor", new { error = "later failure" });
    Check(ReportExporter.Describe(EventReader.Read(writer.PrimaryPath).Events).Contains("Ошибка:"));
}));
await Test("Durable events survive missing result and ignore unfinished line", () => WithDirectory(dir =>
{
    var w = new EventWriter(dir, Guid.NewGuid().ToString("N"), "session-1", 1);
    w.Write("apiStarting", "SaveAs", new { path = "Тест.rvt" });
    File.AppendAllText(w.PrimaryPath, "{\"schemaVersion\":1");
    var result = EventReader.Read(w.PrimaryPath);
    Equal(1, result.Events.Count);
    Equal(1, result.Issues.Count);
    Check(ReportExporter.Describe(result.Events).Contains("результат не подтверждён"));
}));
await Test("Corrupt middle line is reported and later valid event recovered", () => WithDirectory(dir =>
{
    var w = new EventWriter(dir, Guid.NewGuid().ToString("N"), "s");
    w.Write("apiStarting", "Save");
    File.AppendAllText(w.PrimaryPath, "not json\n");
    w.Write("apiReturned", "Save");
    var result = EventReader.Read(w.PrimaryPath);
    Equal(2, result.Events.Count); Equal(1, result.Issues.Count);
    Check(ReportExporter.Describe(result.Events).Contains("итоговая проверка не подтверждена"));
}));
await Test("Log failure redirects to per-run fallback with original error", () => WithDirectory(dir =>
{
    var primary = Path.Combine(dir, "blocked"); File.WriteAllText(primary, "file blocks folder");
    var writer = new EventWriter(primary, Guid.NewGuid().ToString("N"), "s", 1, Path.Combine(dir, "fallback"));
    writer.Write("apiStarting", "Open");
    var events = EventReader.Read(writer.FallbackPath).Events;
    Equal(1, events.Count); Check(events[0].LogWriteError != null);
}));
await Test("Exporter works without result, excludes manifest token, embeds snapshot", () => WithDirectory(dir =>
{
    var runId = Guid.NewGuid().ToString("N"); var logs = Path.Combine(dir, "_logs"); Directory.CreateDirectory(logs);
    Contract.WriteJson(Path.Combine(logs, "run-plan.json"), new { runId });
    Contract.WriteJson(Path.Combine(logs, "settings.snapshot.json"), new { setting = "значение", nested = new { token = "SECRET" } });
    Contract.WriteJson(Path.Combine(logs, "session-1.manifest.json"), new { token = "MANIFEST_SECRET" });
    var writer = new EventWriter(logs, runId, "session-1", 1);
    writer.Write("apiStarting", "SaveAs", new { token = "EVENT_SECRET" });
    File.WriteAllText(Path.Combine(dir, "looks-successful.rvt"), "not proof");
    var text = File.ReadAllText(ReportExporter.Export(dir));
    Check(text.Contains("результат не подтверждён")); Check(text.Contains("значение"));
    Check(!text.Contains("SECRET")); Check(text.Contains("Файл отсутствует.")); Check(!text.Contains("Сохранение и основные постусловия подтверждены"));
}));
await Test("Exporter survives malformed run-plan and unsupported event schema", () => WithDirectory(dir =>
{
    File.WriteAllText(Path.Combine(dir, "run-plan.json"), "{\"runId\":123}");
    File.WriteAllText(Path.Combine(dir, "s.events.jsonl"), "{\"schemaVersion\":999}\n");
    var text = File.ReadAllText(ReportExporter.Export(dir));
    Check(text.Contains("Несовместимое"));
}));
await Test("Exporter embeds journal tail and reports missing journal", () => WithDirectory(dir =>
{
    var id = Guid.NewGuid().ToString("N");
    Contract.WriteJson(Path.Combine(dir, "run-plan.json"), new { runId = id });
    var journal = Path.Combine(dir, "journal.log"); File.WriteAllText(journal, "Journal evidence: код 1002");
    var writer = new EventWriter(dir, id, "session-1"); writer.Write("ready", "startup", new { journalPath = journal });
    Check(File.ReadAllText(ReportExporter.Export(dir)).Contains("Journal evidence: код 1002"));
    File.Delete(journal);
    Check(File.ReadAllText(ReportExporter.Export(dir)).Contains("Не удалось прочитать journal"));
}));
await Test("Atomic result has complete JSON and no temporary files", () => WithDirectory(dir =>
{
    var path = Path.Combine(dir, "result.json");
    Contract.WriteJson(path, new SessionResult("run", 1, "failed", null, "test", DateTimeOffset.UtcNow));
    Equal("failed", Contract.ReadJson<SessionResult>(path).Outcome);
    Equal(1, Directory.EnumerateFiles(dir).Count());
}));
await Test("Exporter handles a large UTF-16 Revit journal tail", () => WithDirectory(dir =>
{
    var id = Guid.NewGuid().ToString("N");
    Contract.WriteJson(Path.Combine(dir, "run-plan.json"), new { runId = id });
    var journal = Path.Combine(dir, "journal.log");
    File.WriteAllText(journal, new string('x', 1100000) + "\nДиагностика: кнопка 1002\n", Encoding.Unicode);
    new EventWriter(dir, id, "session-1").Write("ready", "startup", new { journalPath = journal });
    Check(File.ReadAllText(ReportExporter.Export(dir)).Contains("Диагностика: кнопка 1002"));
}));
await Test("Output folder rejection records input and retries without creating missing directories", () => WithDirectory(dir =>
{
    var valid = Path.Combine(dir, "Результат с пробелом"); Directory.CreateDirectory(valid);
    var missing = Path.Combine(dir, "missing");
    var writer = new EventWriter(dir, Guid.NewGuid().ToString("N"), "launcher");
    using var input = new StringReader($"\\\\server\\share\nrelative\n{missing}\n\"{valid}\"\n");
    using var console = new StringWriter();
    Equal(valid, OutputFolderPrompt.Read(input, console, writer, Path.Combine(dir, "profile")));
    var events = EventReader.Read(writer.PrimaryPath).Events;
    Equal(4, events.Count);
    Equal("networkPath", events[0].Data.GetProperty("reason").GetString());
    Equal("invalidPath", events[1].Data.GetProperty("reason").GetString());
    Equal(missing, events[2].Data.GetProperty("rawInput").GetString());
    Equal(missing, events[2].Data.GetProperty("normalizedPath").GetString());
    Equal("directoryMissing", events[2].Data.GetProperty("reason").GetString());
    Equal("outputFolderAccepted", events[3].Type);
    Check(!Directory.Exists(missing)); Equal(0, Directory.EnumerateFileSystemEntries(valid).Count());
    Check(console.ToString().Contains("Повторите ввод пути"));
}));
await Test("Output folder persists across launches and empty input accepts it", () => WithDirectory(dir =>
{
    var profile = Path.Combine(dir, "profile");
    var target = Path.Combine(dir, "Папка с пробелом"); Directory.CreateDirectory(target);
    var writer = new EventWriter(dir, Guid.NewGuid().ToString("N"), "launcher");
    using var first = new StringReader('"' + target + "\"\n"); using var console = new StringWriter();
    Equal(target, OutputFolderPrompt.Read(first, console, writer, profile));
    Equal(target, Contract.ReadJson<OutputFolderPreferences>(Path.Combine(profile, "preferences.json")).OutputDirectory);
    using var second = new StringReader("\n");
    Equal(target, OutputFolderPrompt.Read(second, console, writer, profile));
    Check(console.ToString().Contains("Последняя папка: " + target));
    var events = EventReader.Read(writer.PrimaryPath).Events;
    Check(events.Last(e => e.Type == "outputFolderAccepted").Data.GetProperty("usedPreviousPath").GetBoolean());
    Equal("preferences", events.Last(e => e.Type == "outputFolderDefault").Data.GetProperty("source").GetString());
}));
await Test("Output folder migrates the newest accepted path from old logs without accepting rejected input", () => WithDirectory(dir =>
{
    var profile = Path.Combine(dir, "profile"); var history = Path.Combine(profile, "logs");
    var first = new EventWriter(Path.Combine(history, "old", "_logs"), Guid.NewGuid().ToString("N"), "launcher");
    first.Write("outputFolderAccepted", "outputFolder", new { normalizedPath = Path.Combine(dir, "old") });
    var last = new EventWriter(Path.Combine(history, "new", "_logs"), Guid.NewGuid().ToString("N"), "launcher");
    last.Write("outputFolderAccepted", "outputFolder", new { normalizedPath = dir });
    last.Write("outputFolderRejected", "outputFolder", new { normalizedPath = Path.Combine(dir, "rejected") });
    last.Write("outputFolderAccepted", "outputFolder", new[] { "invalid event data" });
    last.Write("outputFolderAccepted", "outputFolder", new { normalizedPath = 123 });
    // A damaged preferences file is recoverable from accepted history too.
    File.WriteAllText(Path.Combine(profile, "preferences.json"), "{broken");
    var writer = new EventWriter(dir, Guid.NewGuid().ToString("N"), "launcher");
    using var input = new StringReader("\n"); using var console = new StringWriter();
    Equal(dir, OutputFolderPrompt.Read(input, console, writer, profile));
    var events = EventReader.Read(writer.PrimaryPath).Events;
    Check(events.Any(e => e.Type == "outputFolderPreferenceReadFailed"));
    Equal("history", events.Single(e => e.Type == "outputFolderDefault").Data.GetProperty("source").GetString());
}));
await Test("Remembered output is revalidated and invalid replacements do not overwrite it", () => WithDirectory(dir =>
{
    var profile = Path.Combine(dir, "profile"); var path = Path.Combine(profile, "preferences.json");
    var missing = Path.Combine(dir, "deleted"); Contract.WriteJson(path, new OutputFolderPreferences(missing));
    var writer = new EventWriter(dir, Guid.NewGuid().ToString("N"), "launcher");
    using var invalid = new StringReader("\nrelative\n"); using var console = new StringWriter();
    Throws<OperationCanceledException>(() => OutputFolderPrompt.Read(invalid, console, writer, profile));
    Equal(missing, Contract.ReadJson<OutputFolderPreferences>(path).OutputDirectory); Check(!Directory.Exists(missing));
    using var valid = new StringReader("\n" + dir + "\n");
    Equal(dir, OutputFolderPrompt.Read(valid, console, writer, profile));
    Equal(dir, Contract.ReadJson<OutputFolderPreferences>(path).OutputDirectory);
}));
await Test("Failure to save output preference does not abort a valid model output choice", () => WithDirectory(dir =>
{
    var profile = Path.Combine(dir, "profile"); Directory.CreateDirectory(Path.Combine(profile, "preferences.json"));
    var writer = new EventWriter(dir, Guid.NewGuid().ToString("N"), "launcher");
    using var input = new StringReader(dir + "\n"); using var console = new StringWriter();
    Equal(dir, OutputFolderPrompt.Read(input, console, writer, profile));
    Check(EventReader.Read(writer.PrimaryPath).Events.Any(e => e.Type == "outputFolderPreferenceWriteFailed"));
    Check(console.ToString().Contains("Папка принята, но запомнить её не удалось"));
}));
await Test("CP1251 journal remains readable and raw bytes survive TXT export exactly", () => WithDirectory(dir =>
{
    Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    var bytes = Encoding.GetEncoding(1251).GetBytes("CodeSet : 1251\r\nОшибка: отсутствует связь, рабочий набор № 1\r\n");
    var journal = Path.Combine(dir, "journal.txt"); File.WriteAllBytes(journal, bytes);
    var snapshot = JournalSnapshot.Read(journal);
    Check(snapshot.Text.Contains("Ошибка: отсутствует связь")); Check(snapshot.EncodingDescription.Contains("windows-1251"));
    Check(snapshot.Bytes.SequenceEqual(bytes)); Equal(Contract.Hash(journal), snapshot.Sha256);
    var id = Guid.NewGuid().ToString("N"); Contract.WriteJson(Path.Combine(dir, "run-plan.json"), new { runId = id });
    new EventWriter(dir, id, "session-1").Write("ready", "startup", new { journalPath = journal });
    var report = File.ReadAllText(ReportExporter.Export(dir));
    var base64 = report.Split("Исходный фрагмент до преобразования текста, включая неполную первую строку; может содержать больше 1000 строк.")[1].Split("=== END JOURNAL RAW BYTES ===")[0];
    Check(Convert.FromBase64String(base64).SequenceEqual(bytes)); Check(!report.Contains('\uFFFD'));
}));
await Test("Journal BOMs, invalid declared Unicode and multibyte tail boundary preserve evidence", () => WithDirectory(dir =>
{
    var journal = Path.Combine(dir, "journal.txt");
    foreach (var encoding in new Encoding[] { new UTF8Encoding(true), Encoding.BigEndianUnicode })
    {
        File.WriteAllText(journal, "Ошибка: рабочий набор\n", encoding);
        Check(JournalSnapshot.Read(journal).Text.Contains("Ошибка: рабочий набор"));
    }
    File.WriteAllBytes(journal, new byte[] { 0xEF, 0xBB, 0xBF, 0xFF });
    var invalid = JournalSnapshot.Read(journal);
    Check(invalid.EncodingDescription.Contains("ошибка декодирования")); Equal(4, invalid.Bytes.Length);
    File.WriteAllText(journal, new string('я', 1100000) + "\nПоследняя строка\n", new UTF8Encoding(false));
    var tail = JournalSnapshot.Read(journal);
    Check(tail.ByteOffset > 0); Equal(2 * 1024 * 1024, tail.Bytes.Length);
    Check(tail.EncodingDescription.StartsWith("utf-8")); Check(tail.Text.Contains("Последняя строка"));
}));
await Test("Environment-only and prelaunch failure reports do not imply a missing add-in", () => WithDirectory(dir =>
{
    var id = Guid.NewGuid().ToString("N"); Contract.WriteJson(Path.Combine(dir, "run-plan.json"), new { runId = id });
    var writer = new EventWriter(dir, id, "launcher"); writer.Write("diagnosisCompleted", "environment");
    var report = File.ReadAllText(ReportExporter.Export(dir));
    Check(report.Contains("Открытие модели не запрашивалось")); Check(!report.Contains("Нет подтверждения ready"));
    writer.Write("launcherFailed", "launcher", new { exception = "output path rejected" });
    report = File.ReadAllText(ReportExporter.Export(dir)); Check(report.Contains("Ошибка до запуска Revit"));
    var addinEvents = new EventWriter(dir, id, "session-1"); addinEvents.Write("failedToStart", "bootstrap", new { exception = "add-in startup" });
    Check(!ReportExporter.Describe(EventReader.Read(addinEvents.PrimaryPath).Events).Contains("до запуска Revit"));
}));
await Test("Exporter follows a matching relocation pointer and rejects a foreign or missing target", () => WithDirectory(dir =>
{
    var initial = Path.Combine(dir, "initial"); var target = Path.Combine(dir, "output");
    var originalLogs = Path.Combine(initial, "_logs"); var finalLogs = Path.Combine(target, "_logs");
    Directory.CreateDirectory(originalLogs); Directory.CreateDirectory(finalLogs);
    var id = Guid.NewGuid().ToString("N");
    Contract.WriteJson(Path.Combine(originalLogs, "run-plan.json"), new { runId = id });
    Contract.WriteJson(Path.Combine(finalLogs, "run-plan.json"), new { runId = id });
    Contract.WriteJson(Path.Combine(originalLogs, "run-location.json"), new RunLocation(id, target));
    new EventWriter(finalLogs, id, "session-1").Write("probeCompleted", "finished");
    var path = ReportExporter.Export(initial);
    Equal(target, Path.GetDirectoryName(path)); Check(File.ReadAllText(path).Contains("подтверждены add-in"));
    Contract.WriteJson(Path.Combine(finalLogs, "run-plan.json"), new { runId = "foreign" });
    var report = File.ReadAllText(ReportExporter.Export(initial));
    Check(report.Contains("RunId конечной папки не совпадает")); Check(!report.Contains("подтверждены add-in"));
    Directory.Delete(target, true);
    Check(File.ReadAllText(ReportExporter.Export(initial)).Contains("Этот отчёт может быть неполным"));
}));
await Test("Content fingerprint ignores enumeration order and detects equal-count identity changes", () =>
{
    Equal(ContentFingerprint.Create(["Иван", "a", "b"]), ContentFingerprint.Create(["b", "Иван", "a"]));
    Check(ContentFingerprint.Create(["a", "bc"]) != ContentFingerprint.Create(["ab", "c"]));
    Check(ContentFingerprint.Create(["a", "b"]) != ContentFingerprint.Create(["a", "c"]));
    Equal(0L, ContentFingerprint.Create([]).Count);
});
await Test("Verification accepts equal user-workset contents independently of row ordering", () => WithDirectory(dir =>
{
    var output = Path.Combine(dir, "x.rvt");
    var source = Inventory("source", "", true, (0, "Рабочий набор 1", ["a", "b"]), (183, "Общие уровни и сетки", ["c"]));
    var result = Inventory("result", output, false, (183, "Общие уровни и сетки", ["c"]), (0, "Рабочий набор 1", ["b", "a"]));
    var comparison = VerificationComparison.Compare(source, Controlled(result), result, false, output, true);
    Check(comparison.Passed); Equal(2, comparison.Worksets.Length); Equal(0, comparison.Issues.Length);
}));
await Test("Verification detects a substituted element with unchanged workset count", () => WithDirectory(dir =>
{
    var output = Path.Combine(dir, "x.rvt");
    var source = Inventory("source", "", true, (0, "Набор", ["a", "b"]));
    var result = Inventory("result", output, false, (0, "Набор", ["a", "replacement"]));
    var comparison = VerificationComparison.Compare(source, Controlled(result), result, false, output, true);
    Check(!comparison.Passed); Equal(2L, comparison.Worksets[0].SourceCount); Equal(2L, comparison.Worksets[0].ResultCount);
    Equal("b", comparison.Worksets[0].MissingUniqueIdSample.Single()); Equal("replacement", comparison.Worksets[0].AddedUniqueIdSample.Single());
}));
await Test("Verification detects removed and renamed worksets", () => WithDirectory(dir =>
{
    var output = Path.Combine(dir, "x.rvt");
    var source = Inventory("source", "", true, (0, "Набор", ["a"]), (183, "Сетки", ["b"]));
    foreach (var result in new[] { Inventory("result", output, false, (0, "Набор", ["a"])), Inventory("result", output, false, (0, "Другой", ["a"]), (183, "Сетки", ["b"])) })
        Check(!VerificationComparison.Compare(source, Controlled(result), result, false, output, true).Passed);
}));
await Test("Verification refuses ownership, wrong loading, changed file and empty fixtures", () => WithDirectory(dir =>
{
    var output = Path.Combine(dir, "x.rvt");
    var source = Inventory("source", "", true, (0, "Набор", ["a"]));
    var result = Inventory("result", output, false, (0, "Набор", ["a"]));
    var controlled = Controlled(result);
    Check(!VerificationComparison.Compare(source, controlled, result, false, output, false).Passed);
    Check(!VerificationComparison.Compare(source, result.Snapshot, result, false, output, true).Passed);
    Check(!VerificationComparison.Compare(source, controlled with { Worksets = [controlled.Worksets[0] with { Owner = "another user" }] }, result, false, output, true).Passed);
    Check(!VerificationComparison.Compare(source, controlled with { CentralPath = Path.Combine(dir, "wrong.rvt") }, result, false, output, true).Passed);
    var empty = Inventory("source", "", true, (0, "Набор", []));
    var emptyResult = Inventory("result", output, false, (0, "Набор", []));
    Check(!VerificationComparison.Compare(empty, Controlled(emptyResult), emptyResult, false, output, true).Passed);
}));
await Test("Saved Probe reference and manifest reject changed RVT or inconsistent provenance", () => WithDirectory(dir =>
{
    var target = SavedProbe(dir, "saved", DateTimeOffset.UtcNow);
    var verify = Path.Combine(dir, "verify"); Directory.CreateDirectory(Path.Combine(verify, "_logs"));
    var manifest = new SessionManifest { RunDirectory = verify, SourcePath = target.SourcePath, Mode = "detach", Operation = "verify-detach", Verification = target };
    manifest.Validate(manifest.Token, Contract.BuildId);
    Throws<InvalidDataException>(() => (manifest with { SourcePath = "RSN://revit/other.rvt" }).Validate(manifest.Token, Contract.BuildId));
    Throws<InvalidDataException>(() => (manifest with { Verification = null }).Validate(manifest.Token, Contract.BuildId));
    Throws<InvalidDataException>(() => (manifest with { Operation = "probe" }).Validate(manifest.Token, Contract.BuildId));
    File.AppendAllText(target.OutputPath, "changed");
    Throws<InvalidDataException>(() => target.Validate());
}));
await Test("Saved reference rejects foreign result and output outside its job folder", () => WithDirectory(dir =>
{
    var target = SavedProbe(dir, "saved", DateTimeOffset.UtcNow);
    var file = Path.Combine(target.RunDirectory, "_logs", "session-1.result.json");
    Contract.WriteJson(file, new SessionResult(Guid.NewGuid().ToString("N"), 1, "savedVerified", target.OutputPath, null, target.FinishedUtc));
    Throws<InvalidDataException>(() => VerificationTarget.Load(target.RunDirectory));
    var outside = Path.Combine(dir, "outside.rvt"); File.WriteAllText(outside, "dummy");
    Contract.WriteJson(file, new SessionResult(target.RunId, 1, "savedVerified", outside, null, target.FinishedUtc));
    Throws<InvalidDataException>(() => VerificationTarget.Load(target.RunDirectory));
    Contract.WriteJson(file, new SessionResult(target.RunId, 1, "failed", target.OutputPath, "failed", target.FinishedUtc));
    Throws<InvalidDataException>(() => VerificationTarget.Load(target.RunDirectory));
}));
await Test("Latest verification target follows only matching history pointers and skips corrupt jobs", () => WithDirectory(dir =>
{
    var older = SavedProbe(dir, "old", DateTimeOffset.UtcNow.AddMinutes(-1));
    var latest = SavedProbe(dir, "new", DateTimeOffset.UtcNow);
    var history = Path.Combine(dir, "history");
    foreach (var target in new[] { older, latest })
    {
        var logs = Path.Combine(history, target.RunId, "_logs");
        Contract.WriteJson(Path.Combine(logs, "run-plan.json"), new { runId = target.RunId });
        Contract.WriteJson(Path.Combine(logs, "run-location.json"), new RunLocation(target.RunId, target.RunDirectory));
    }
    var bad = Path.Combine(history, "corrupt", "_logs"); Directory.CreateDirectory(bad); File.WriteAllText(Path.Combine(bad, "run-plan.json"), "broken");
    Equal(latest.RunId, VerificationTarget.FindLatest(history)!.RunId);
    Contract.WriteJson(Path.Combine(history, latest.RunId, "_logs", "run-location.json"), new RunLocation(latest.RunId, older.RunDirectory));
    Equal(older.RunId, VerificationTarget.FindLatest(history)!.RunId);
}));
await Test("Verification history skips valid JSON jobs that are not eligible detached results", () => WithDirectory(dir =>
{
    foreach (var kind in new[] { "local", "diagnose", "cancelled", "verification-startup", "failed", "verification", "deleted-rvt", "missing-user" })
    foreach (var relocated in new[] { false, true })
    {
        var root = Path.Combine(dir, kind + (relocated ? "-relocated" : "-direct"));
        var history = Path.Combine(root, "history");
        var invalid = SavedProbe(relocated ? root : history, "invalid", DateTimeOffset.UtcNow);
        var logs = Path.Combine(invalid.RunDirectory, "_logs");
        if (kind is "local" or "diagnose" or "cancelled" or "verification-startup")
            Contract.WriteJson(Path.Combine(logs, "run-plan.json"), new { runId = invalid.RunId, mode = kind switch { "local" => "local", "diagnose" => "--diagnose", "cancelled" => "--probe", _ => "--verify-detach" } });
        else if (kind is "failed" or "verification")
            Contract.WriteJson(Path.Combine(logs, "session-1.result.json"), new SessionResult(invalid.RunId, 1, kind == "failed" ? "failed" : "contentVerified", invalid.OutputPath, kind == "failed" ? "save failed" : null, invalid.FinishedUtc));
        else if (kind == "deleted-rvt") File.Delete(invalid.OutputPath);
        else File.WriteAllText(Path.Combine(logs, "session-1.events.jsonl"), "");
        if (relocated)
        {
            var initial = Path.Combine(history, invalid.RunId, "_logs");
            Contract.WriteJson(Path.Combine(initial, "run-plan.json"), new { runId = invalid.RunId });
            Contract.WriteJson(Path.Combine(initial, "run-location.json"), new RunLocation(invalid.RunId, invalid.RunDirectory));
        }
        Throws<InvalidDataException>(() => VerificationTarget.Load(invalid.RunDirectory));
        Equal(null, VerificationTarget.FindLatest(history));
        var older = SavedProbe(history, "valid", invalid.FinishedUtc.AddMinutes(-1));
        Equal(older.RunId, VerificationTarget.FindLatest(history)!.RunId);
    }
}));
await Test("Verification report includes full inventories and distinguishes completion from save", () => WithDirectory(dir =>
{
    var runId = Guid.NewGuid().ToString("N"); var logs = Path.Combine(dir, "_logs"); Directory.CreateDirectory(logs);
    Contract.WriteJson(Path.Combine(logs, "run-plan.json"), new { runId, operation = "verify-detach" });
    Contract.WriteJson(Path.Combine(logs, "verification-source.json"), new { uniqueIds = new[] { "element-to-investigate" } });
    var writer = new EventWriter(logs, runId, "session-1");
    writer.Write("apiStarting", "Verify.source.OpenDocumentFile");
    Check(!File.ReadAllText(ReportExporter.Export(dir)).Contains("UniqueId элементов подтверждено"));
    writer.Write("verificationCompleted", "finished");
    var text = File.ReadAllText(ReportExporter.Export(dir));
    Check(text.Contains("UniqueId элементов подтверждено")); Check(text.Contains("element-to-investigate"));
    Check(text.Contains("Обычная настройка загрузки UI")); Check(!text.Contains("Сохранение и основные постусловия подтверждены"));
    writer.Write("verificationFailed", "finished", new { reason = "mismatch" });
    Check(ReportExporter.Describe(EventReader.Read(writer.PrimaryPath).Events).StartsWith("Ошибка:"));
}));
await Test("Verification TXT includes original save and ownership evidence without changing its outcome", () => WithDirectory(dir =>
{
    var target = SavedProbe(dir, "probe", DateTimeOffset.UtcNow);
    var originalLogs = Path.Combine(target.RunDirectory, "_logs");
    File.WriteAllText(Path.Combine(originalLogs, "session-1.events.jsonl"), "");
    var probe = new EventWriter(originalLogs, target.RunId, "session-1", 1);
    var journalPath = Path.Combine(dir, "original-journal.txt");
    File.WriteAllText(journalPath, "original Probe closing journal evidence");
    probe.Write("ready", "startup", new { username = target.RevitUser, journalPath });
    probe.Write("documentSnapshot", "afterSave", new { owner = "Talan", token = "PROBE_SECRET" });
    probe.Write("apiStarting", "RelinquishOwnership");
    probe.Write("apiReturned", "RelinquishOwnership");
    probe.Write("documentSnapshot", "afterRelinquish", new { owner = "" });
    probe.Write("probeFailed", "test", new { reason = "must not replace verification outcome" });
    Contract.WriteJson(Path.Combine(originalLogs, "build-info.json"), new { buildId = "older-probe-build", password = "BUILD_SECRET" });
    var verify = Path.Combine(dir, "verify");
    Contract.WriteJson(Path.Combine(verify, "_logs", "run-plan.json"), new { runId = Guid.NewGuid().ToString("N"), operation = "verify-detach", verification = target });
    using var plan = JsonDocument.Parse(File.ReadAllText(Path.Combine(verify, "_logs", "run-plan.json")));
    new EventWriter(Path.Combine(verify, "_logs"), plan.RootElement.GetProperty("runId").GetString()!, "session-1", 1).Write("verificationCompleted", "finished");
    var report = File.ReadAllText(ReportExporter.Export(verify));
    Check(report.Contains("=== ИСХОДНЫЙ PROBE ===")); Check(report.Contains("afterSave")); Check(report.Contains("RelinquishOwnership")); Check(report.Contains("afterRelinquish"));
    Check(report.Contains("older-probe-build")); Check(!report.Contains("PROBE_SECRET")); Check(!report.Contains("BUILD_SECRET"));
    Check(report.Contains("=== PROBE REVIT JOURNAL ===")); Check(report.Contains("=== PROBE JOURNAL RAW BYTES BASE64; SHA256="));
    Check(report.Contains("original Probe closing journal evidence"));
    var primary = report.Split("=== ИСХОДНЫЙ PROBE ===")[0];
    Check(primary.Contains("UniqueId элементов подтверждено")); Check(!primary.Contains("must not replace verification outcome"));
}));
await Test("Original Probe export rejects foreign provenance and tolerates missing reference data", () => WithDirectory(dir =>
{
    var target = SavedProbe(dir, "probe", DateTimeOffset.UtcNow);
    var verify = Path.Combine(dir, "verify"); var logs = Path.Combine(verify, "_logs");
    Contract.WriteJson(Path.Combine(logs, "run-plan.json"), new { runId = Guid.NewGuid().ToString("N"), operation = "verify-detach", verification = target });
    var originalPlan = Path.Combine(target.RunDirectory, "_logs", "run-plan.json");
    Contract.WriteJson(originalPlan, new { runId = Guid.NewGuid().ToString("N"), mode = "detach", source = "FOREIGN_DATA_MARKER" });
    var report = File.ReadAllText(ReportExporter.Export(verify));
    Check(report.Contains("Исходный Probe не включён:")); Check(!report.Contains("FOREIGN_DATA_MARKER"));
    File.Delete(originalPlan);
    Check(File.ReadAllText(ReportExporter.Export(verify)).Contains("Исходный Probe не включён:"));
}));
await Test("Original Probe evidence survives missing RVT/result and partial events without rewriting old reports", () => WithDirectory(dir =>
{
    var target = SavedProbe(dir, "probe", DateTimeOffset.UtcNow);
    var originalLogs = Path.Combine(target.RunDirectory, "_logs");
    File.Delete(target.OutputPath); File.Delete(Path.Combine(originalLogs, "session-1.result.json"));
    File.AppendAllText(Path.Combine(originalLogs, "session-1.events.jsonl"), "{\"unfinished\":");
    File.WriteAllText(Path.Combine(target.RunDirectory, "previous-report.txt"), "keep original report");
    var verify = Path.Combine(dir, "verify");
    Contract.WriteJson(Path.Combine(verify, "_logs", "run-plan.json"), new { runId = Guid.NewGuid().ToString("N"), operation = "verify-detach", verification = target });
    var report = File.ReadAllText(ReportExporter.Export(verify));
    Check(report.Contains("=== ИСХОДНЫЙ PROBE ===")); Check(report.Contains("ready")); Check(report.Contains("ПОЛНОТА ИСХОДНОГО PROBE"));
    Check(report.Contains("Файл отсутствует.")); Check(!report.Contains("Исходный Probe не включён:"));
    Equal("keep original report", File.ReadAllText(Path.Combine(target.RunDirectory, "previous-report.txt")));
    Equal(0, Directory.GetFiles(target.RunDirectory, "RevitBatch_Diagnostic_*.txt").Length);
}));
await Test("Original Probe TXT recovers fallback events and excludes foreign result/events", () => WithDirectory(dir =>
{
    var target = SavedProbe(dir, "probe", DateTimeOffset.UtcNow);
    var originalLogs = Path.Combine(target.RunDirectory, "_logs");
    File.Delete(Path.Combine(originalLogs, "session-1.events.jsonl"));
    Contract.WriteJson(Path.Combine(originalLogs, "session-1.result.json"), new SessionResult(Guid.NewGuid().ToString("N"), 1, "failed", "FOREIGN_RESULT", null, target.FinishedUtc));
    new EventWriter(originalLogs, Guid.NewGuid().ToString("N"), "foreign", 1).Write("probeFailed", "FOREIGN_EVENT");
    var fallback = Path.Combine(Path.GetTempPath(), "RevitBatch", target.RunId);
    try
    {
        new EventWriter(fallback, target.RunId, "session-1", 1).Write("apiReturned", "RelinquishOwnership", new { authorization = "FALLBACK_SECRET" });
        var verify = Path.Combine(dir, "verify");
        Contract.WriteJson(Path.Combine(verify, "_logs", "run-plan.json"), new { runId = Guid.NewGuid().ToString("N"), operation = "verify-detach", verification = target });
        var report = File.ReadAllText(ReportExporter.Export(verify));
        Check(report.Contains("RelinquishOwnership")); Check(report.Contains("Чужие события в исходном Probe исключены"));
        Check(report.Contains("RunId результата исходного Probe не совпадает"));
        Check(!report.Contains("FOREIGN_RESULT")); Check(!report.Contains("FOREIGN_EVENT")); Check(!report.Contains("FALLBACK_SECRET"));
    }
    finally { if (Directory.Exists(fallback)) Directory.Delete(fallback, true); }
}));
await TestAsync("REST BOM and model presence; non-success is unverified", async () =>
{
    await WithServer(200, "\uFEFF{\"Models\":[{\"Name\":\"x.rvt\"}]}", async (settings, events) => Equal("found", await RestProbe.CheckModel(settings, RsnPath.Parse("RSN://localhost/Test/X.RVT"), events)));
    await WithServer(200, "{\"Models\":[]}", async (settings, events) => Equal("missing", await RestProbe.CheckModel(settings, RsnPath.Parse("RSN://localhost/Test/X.RVT"), events)));
    foreach (var status in new[] { 401, 403, 404, 500 })
        await WithServer(status, "error", async (settings, events) => Equal("unverified", await RestProbe.CheckModel(settings, RsnPath.Parse("RSN://localhost/Test/X.RVT"), events)));
    await WithServer(200, "not json", async (settings, events) => Equal("unverified", await RestProbe.CheckModel(settings, RsnPath.Parse("RSN://localhost/Test/X.RVT"), events)));
    foreach (var malformed in new[] { "[]", "null", "{\"Models\":[{\"Name\":123}]}" })
        await WithServer(200, malformed, async (settings, events) => Equal("unverified", await RestProbe.CheckModel(settings, RsnPath.Parse("RSN://localhost/Test/X.RVT"), events)));
});
await TestAsync("Two-model precheck lists a shared folder once and evaluates both names", async () =>
{
    await WithServer(200, "{\"Models\":[{\"Name\":\"x.rvt\"}]}", async (settings, events) =>
    {
        var checks = await RestProbe.CheckModels(settings, [RsnPath.Parse("RSN://localhost/Test/X.RVT"), RsnPath.Parse("RSN://LOCALHOST/test/Y.rvt")], events);
        Equal("found", checks["RSN://localhost/Test/X.RVT"]); Equal("missing", checks["RSN://LOCALHOST/test/Y.rvt"]);
        Equal(1, EventReader.Read(events.PrimaryPath).Events.Count(e => e.Type == "restStarting"));
    });
});
await TestAsync("REST refuses unlisted host before sending request", async () =>
{
    var dir = Temp();
    try
    {
        var writer = new EventWriter(dir, Guid.NewGuid().ToString("N"), "rest");
        Equal(null, await RestProbe.Request(new Settings { ServerHosts = [] }, "not-listed", "serverProperties", writer));
        Check(EventReader.Read(writer.PrimaryPath).Events.Single().Type == "restFailed");
    }
    finally { Directory.Delete(dir, true); }
});
Console.WriteLine($"{count - failed}/{count} test groups passed.");
return failed == 0 ? 0 : 1;

async Task Test(string name, Action action) => await TestAsync(name, () => { action(); return Task.CompletedTask; });
async Task TestAsync(string name, Func<Task> action)
{
    count++;
    try { await action(); Console.WriteLine("PASS " + name); }
    catch (Exception ex) { failed++; Console.Error.WriteLine("FAIL " + name + "\n" + ex); }
}
static void Equal<T>(T expected, T actual) { if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new Exception($"Expected {expected}, got {actual}"); }
static void Check(bool condition) { if (!condition) throw new Exception("Assertion failed"); }
static void Throws<T>(Action action) where T : Exception { try { action(); } catch (T) { return; } throw new Exception("Expected " + typeof(T).Name); }
static string Temp() { var d = Path.Combine(Path.GetTempPath(), "revitbatch-tests", Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d); return d; }
static VerificationTarget SavedProbe(string root, string name, DateTimeOffset finished)
{
    var directory = Path.Combine(root, name); var logs = Path.Combine(directory, "_logs"); Directory.CreateDirectory(logs);
    var id = Guid.NewGuid().ToString("N"); var output = Path.Combine(directory, "x_отсоединено.rvt"); File.WriteAllText(output, "synthetic fixture, never a Revit integration test");
    Contract.WriteJson(Path.Combine(logs, "run-plan.json"), new { runId = id, source = "RSN://revit/Test/x.rvt", mode = "detach", audit = false, openAllWorksets = false });
    Contract.WriteJson(Path.Combine(logs, "session-1.result.json"), new SessionResult(id, 1, "savedVerified", output, null, finished));
    new EventWriter(logs, id, "session-1", 1).Write("ready", "startup", new { username = "Talan" });
    return VerificationTarget.Load(directory);
}
static ModelInventory Inventory(string role, string path, bool detached, params (int Id, string Name, string[] Ids)[] worksets) => new(
    new(role, path, true, detached, detached, detached ? null : path,
        worksets.Select(w => new WorksetSnapshot(w.Id, w.Name, true, detached ? "Talan" : "", detached, ContentFingerprint.Create(w.Ids))).ToArray()),
    worksets.Select(w => new WorksetElements(w.Id, w.Ids)).ToArray());
static ModelSnapshot Controlled(ModelInventory result) => result.Snapshot with { Role = "controlled", Worksets = result.Snapshot.Worksets.Select(w => w with { IsOpen = false, Content = null }).ToArray() };
static void WithDirectory(Action<string> action) { var d = Temp(); try { action(d); } finally { Directory.Delete(d, true); } }
static async Task WithServer(int status, string body, Func<Settings, EventWriter, Task> test)
{
    using var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
    var port = ((IPEndPoint)listener.LocalEndpoint).Port;
    var dir = Temp();
    var serving = Task.Run(async () =>
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var client = await listener.AcceptTcpClientAsync(timeout.Token);
        using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII, false, 1024, true);
        var request = await reader.ReadLineAsync(timeout.Token);
        Check(request != null && request.Contains("/Test/contents"));
        var headers = new List<string>();
        string? line;
        while (!string.IsNullOrEmpty(line = await reader.ReadLineAsync(timeout.Token))) headers.Add(line);
        Check(!headers.Any(h => h.StartsWith("Authorization:", StringComparison.OrdinalIgnoreCase)));
        Check(headers.Any(h => h.StartsWith("Operation-GUID:", StringComparison.OrdinalIgnoreCase)));
        var bytes = Encoding.UTF8.GetBytes(body);
        await stream.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 {status} Result\r\nContent-Length: {bytes.Length}\r\nConnection: close\r\n\r\n"));
        await stream.WriteAsync(bytes);
    });
    try
    {
        var settings = new Settings { ServerHosts = ["localhost"], RestEndpointTemplate = $"http://{{server}}:{port}/api", RestTimeoutSeconds = 2 };
        await test(settings, new EventWriter(dir, Guid.NewGuid().ToString("N"), "rest"));
        await serving;
    }
    finally { listener.Stop(); Directory.Delete(dir, true); }
}
