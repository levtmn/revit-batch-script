using System.Text.Json;
using System.Text.Json.Nodes;
using RevitBatch.Core;

internal static class SavedFailuresTests
{
    public static IEnumerable<(string Name, Func<Task> Run)> Cases()
    {
        yield return Case("Saved reopen reads only pinned .27 evidence; execution remains current-build guarded", dir =>
        {
            var target = Source(dir); target.Validate(); Check(target.Models.Length == 2 && target.Evidence.Length == 12);
            Throws(() => ParallelProbePlan.Load(target.RunDirectory)); Check(!ParallelProbeReview.Evaluate(target.RunDirectory).Passed);
            var m = Manifest(dir, target); m.Validate(m.Token, Contract.BuildId);
            Throws(() => (m with { Operation = "probe" }).Validate(m.Token, Contract.BuildId));
            Throws(() => (m with { Audit = true }).Validate(m.Token, Contract.BuildId));
            Throws(() => (m with { OpenAllWorksets = false }).Validate(m.Token, Contract.BuildId));
            Throws(() => (m with { RunDirectory = target.RunDirectory }).Validate(m.Token, Contract.BuildId));
        });
        yield return Case("Saved target discovers matching history pointer and rejects mismatched RunId", dir =>
        {
            var t = Source(dir); var history = Path.Combine(dir, "history", "one", "_logs"); Directory.CreateDirectory(history);
            Contract.WriteJson(Path.Combine(history, "run-plan.json"), new { runId = t.RunId });
            Contract.WriteJson(Path.Combine(history, "run-location.json"), new RunLocation(t.RunId, t.RunDirectory));
            Check(SavedFailureTarget.FindLatest(Path.Combine(dir, "history"))?.RunId == t.RunId);
            Contract.WriteJson(Path.Combine(history, "run-location.json"), new RunLocation(Guid.NewGuid().ToString("N"), t.RunDirectory));
            Check(SavedFailureTarget.FindLatest(Path.Combine(dir, "history")) == null);
        });
        yield return Case("Saved target rejects changed RVT bytes even at identical length", dir =>
        {
            var t = Source(dir); var bytes = File.ReadAllBytes(t.Models[0].OutputPath); bytes[0] ^= 1; File.WriteAllBytes(t.Models[0].OutputPath, bytes); Throws(t.Validate);
        });
        yield return Case("Saved target rejects changed source primary evidence and frozen expectations", dir =>
        {
            var t = Source(dir); Throws(() => (t with { Models = [t.Models[0] with { DeletedDimensions = [] }, t.Models[1]] }).Validate());
            File.AppendAllText(Path.Combine(t.RunDirectory, "_logs", "session-1.events.jsonl"), "broken\n"); Throws(t.Validate);
        });
        yield return Case("Saved target rejects wrong source build and manifest binding", dir =>
        {
            var t = Source(dir); var p = Path.Combine(t.RunDirectory, "_logs", "session-1.manifest.json");
            var node = JsonNode.Parse(File.ReadAllText(p))!; node["sourcePath"] = "RSN://revit/Other.rvt"; File.WriteAllText(p, node.ToJsonString()); Throws(() => SavedFailureTarget.Load(t.RunDirectory));
            p = Path.Combine(t.RunDirectory, "_logs", "parallel-plan.json"); node = JsonNode.Parse(File.ReadAllText(p))!; node["buildId"] = Contract.BuildId; File.WriteAllText(p, node.ToJsonString()); Throws(() => SavedFailureTarget.Load(t.RunDirectory));
        });
        yield return Case("Pinned legacy source rejects unrelated batch reopen data", dir =>
        {
            var t = Source(dir); var path = Path.Combine(t.RunDirectory, "_logs", "session-1.manifest.json");
            var node = JsonNode.Parse(File.ReadAllText(path))!;
            node["batchReopen"] = JsonSerializer.SerializeToNode(new BatchReopenTarget(t.RunDirectory, t.RunId, t.BuildId, t.RevitUser, "detach", false, true, []), Contract.Json);
            File.WriteAllText(path, node.ToJsonString()); Throws(() => SavedFailureTarget.Load(t.RunDirectory));
        });
        yield return Case("Saved snapshot requires absent deleted dimension, typed retained links and released open worksets", dir =>
        {
            var t = Source(dir); var m = t.Models[0]; var s = Snapshot(m); SavedFailures.CheckSnapshot(m, s);
            foreach (var bad in new[] { s with { IsModified = true }, s with { IsDetached = true }, s with { IsReadOnly = true }, s with { IsWorkshared = false },
                s with { CentralPath = dir }, s with { OutputPath = dir }, s with { RemainingKnownWarnings = [CoordinationResolution.FailureId] },
                s with { Worksets = [] }, s with { Worksets = s.Worksets.Select(w => w with { IsOpen = false }).ToArray() },
                s with { Worksets = s.Worksets.Select(w => w with { Owner = "someone" }).ToArray() }, s with { Worksets = s.Worksets.Select(w => w with { IsEditable = true }).ToArray() },
                s with { Elements = s.Elements.Select(e => e with { Exists = true }).ToArray() }, s with { Elements = s.Elements.Select(e => e.Exists ? e with { Kind = "Other" } : e).ToArray() },
                s with { Elements = [] }, s with { Elements = s.Elements.Append(s.Elements[0]).ToArray() } }) Throws(() => SavedFailures.CheckSnapshot(m, bad));
        });
        yield return Case("Saved reopen review checks complete Open/read/Close(false)/hash proof and TXT", dir =>
        {
            var m = Seed(dir); var r = SavedFailures.Review(m.RunDirectory); Check(r.Passed && r.ModelsChecked == 2, string.Join(";", r.Issues));
            var text = File.ReadAllText(ReportExporter.Export(m.RunDirectory)); Check(!text.Contains(m.Token));
            var original = Contract.ReadJson<SessionManifest>(Path.Combine(m.SavedFailures!.RunDirectory, "_logs", "session-1.manifest.json"));
            Check(!m.SavedFailures.Evidence.Any(f => System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(f.RedactedBase64)).Contains(original.Token)));
            Check(text.Contains("ПОВТОРНОЕ ОТКРЫТИЕ РЕЗУЛЬТАТОВ") && text.Contains("session-1.claim.json") && text.Contains("redactedBase64"));
        });
        yield return Case("Saved review permits only manual missing-link dialog and untouched linked failures inside Open", dir =>
        {
            var m = Seed(dir); var file = Path.Combine(m.LogsDirectory, "session-1.events.jsonl"); var es = EventReader.Read(file).Events;
            var i = es.FindIndex(e => e.Type == "apiStarting" && e.Stage == "Saved.1.OpenDocumentFile");
            es.Insert(i + 1, es[i] with { Type = "awaitingUser", Data = JsonSerializer.SerializeToElement(new { modelIndex = 1, dialogId = "TaskDialog_Unresolved_References" }, Contract.Json) });
            es.Insert(i + 2, es[i] with { Type = "savedLinkedFailureSkipped", Data = JsonSerializer.SerializeToElement(new { modelIndex = 1, outputPath = m.SavedFailures!.Models[0].OutputPath, linked = true, action = "manual" }, Contract.Json) });
            WriteEvents(file, es);
            var result = Contract.ReadJson<SessionResult>(Path.Combine(m.LogsDirectory, "session-1.result.json"));
            Contract.WriteJson(Path.Combine(m.LogsDirectory, "session-1.result.json"), result with { FinishedUtc = es[0].TimestampUtc.AddSeconds(2) });
            var review = SavedFailures.Review(m.RunDirectory); Check(review.Passed, string.Join(";", review.Issues));
        });
        foreach (var kind in new[] { "missingClose", "extraSave", "wrongPid", "wrongStart", "wrongVersion", "wrongUser", "manualUnknown", "automatic", "failed", "hash", "reappeared", "missingLink", "lateSnapshot", "worksets", "result", "linkedGap", "rootTarget" })
            yield return Case("Saved review rejects " + kind, dir =>
            {
                var m = Seed(dir); var file = Path.Combine(m.LogsDirectory, "session-1.events.jsonl"); var es = EventReader.Read(file).Events;
                var i = es.FindIndex(e => e.Type == "savedReopenSnapshot");
                if (kind == "missingClose") es.RemoveAt(es.FindIndex(e => e.Type == "apiReturned" && e.Stage.EndsWith("CloseWithoutSaving")));
                else if (kind == "extraSave") es.Add(es.Last() with { Type = "apiStarting", Stage = "Save" });
                else if (kind == "wrongPid") es[i] = es[i] with { Pid = 9999 };
                else if (kind is "wrongStart" or "wrongVersion" or "wrongUser")
                {
                    i = es.FindIndex(e => e.Type == (kind == "wrongStart" ? "bootstrapValidated" : "ready")); var n = JsonNode.Parse(es[i].Data.GetRawText())!;
                    n[kind == "wrongStart" ? "processStart" : kind == "wrongVersion" ? "versionBuild" : "username"] = kind == "wrongStart" ? DateTimeOffset.UtcNow.AddDays(1).ToString("O") : "wrong"; es[i] = es[i] with { Data = JsonSerializer.SerializeToElement(n, Contract.Json) };
                }
                else if (kind is "manualUnknown" or "automatic" or "failed" or "linkedGap") es.Add(es.Last() with { Type = kind switch { "manualUnknown" => "awaitingUser", "automatic" => "dimensionActionResult", "linkedGap" => "savedLinkedFailureSkipped", _ => "probeFailed" }, Data = JsonSerializer.SerializeToElement(new { modelIndex = 1, dialogId = "unknown", linked = true, action = "manual" }, Contract.Json) });
                else if (kind == "hash") { i = es.FindIndex(e => e.Type == "savedFileAfter"); var n = JsonNode.Parse(es[i].Data.GetRawText())!; n["sha256"] = "wrong"; es[i] = es[i] with { Data = JsonSerializer.SerializeToElement(n, Contract.Json) }; }
                else if (kind is "reappeared" or "missingLink" or "worksets")
                {
                    var s = es[i].Data.Deserialize<SavedFailureSnapshot>(Contract.Json)!;
                    s = kind == "worksets" ? s with { Worksets = [] } : s with { Elements = s.Elements.Select(e => kind == "reappeared" ? e with { Exists = true } : e with { Exists = false }).ToArray() };
                    es[i] = es[i] with { Data = JsonSerializer.SerializeToElement(s, Contract.Json) };
                }
                else if (kind == "lateSnapshot") { var item = es[i]; es.RemoveAt(i); es.Add(item); }
                else if (kind == "result") Contract.WriteJson(Path.Combine(m.LogsDirectory, "session-1.result.json"), new SessionResult(m.RunId, 1, "savedVerified", null, null, DateTimeOffset.UtcNow));
                else if (kind == "rootTarget") { var n = Contract.ReadJson<JsonObject>(Path.Combine(m.LogsDirectory, "run-plan.json")); n["savedFailures"]!["models"] = new JsonArray(); File.WriteAllText(Path.Combine(m.LogsDirectory, "run-plan.json"), n.ToJsonString()); }
                WriteEvents(file, es); Check(!SavedFailures.Review(m.RunDirectory).Passed, kind);
            });
    }
    internal static SavedFailureTarget Source(string dir)
    {
        var p = BatchFailuresTests.Setup(Path.Combine(dir, "source"), single: true); BatchFailuresTests.Seed(p);
        foreach (var model in BatchLocal.Models(p, 1, "Ewg"))
        {
            var length = ParallelProbeReview.Events(p.RunDirectory, p.RunId, "session-1").Single(e => e.Type == "modelVerified" && e.Data.GetProperty("modelIndex").GetInt32() == model.Index).Data.GetProperty("length").GetInt64();
            File.WriteAllBytes(Path.Combine(p.RunDirectory, model.OutputFileName), new byte[length]);
        }
        foreach (var path in Directory.GetFiles(Path.Combine(p.RunDirectory, "_logs")))
            if (path.EndsWith(".json") || path.EndsWith(".jsonl")) File.WriteAllText(path, File.ReadAllText(path).Replace(JsonSerializer.Serialize(Contract.BuildId, Contract.Json), JsonSerializer.Serialize(SavedFailureTarget.SourceBuild, Contract.Json)));
        return SavedFailureTarget.Load(p.RunDirectory);
    }
    private static SessionManifest Manifest(string dir, SavedFailureTarget t)
    {
        var output = Path.Combine(dir, "verification"); Directory.CreateDirectory(Path.Combine(output, "_logs"));
        return new() { RunDirectory = output, SourcePath = t.Models[0].SourcePath, Mode = "detach", OpenAllWorksets = true, Operation = SavedFailures.Operation, SavedFailures = t };
    }
    private static SavedFailureSnapshot Snapshot(SavedFailureModel m) => new(m.Index, m.OutputPath, true, false, false, false, m.OutputPath,
        m.Worksets.Select(w => w with { Owner = "", IsEditable = false, IsOpen = true }).ToArray(),
        m.DeletedDimensions.Select(id => new SavedElementState(id, false, null, null)).Concat(m.RetainedDimensions.Select(id => new SavedElementState(id, true, "Dimension", "unique-" + id))).Concat(m.RetainedLinks.Select(id => new SavedElementState(id, true, "RevitLinkInstance", "unique-" + id))).ToArray(), []);
    private static SessionManifest Seed(string dir)
    {
        var m = Manifest(dir, Source(dir)); Contract.WriteJson(Path.Combine(m.LogsDirectory, "session-1.manifest.json"), m);
        Contract.WriteJson(Path.Combine(m.LogsDirectory, "run-plan.json"), new { m.RunId, m.BuildId, m.Operation, m.RunDirectory, source = m.SourcePath, m.Mode, m.Audit, m.OpenAllWorksets, savedFailures = m.SavedFailures });
        var identity = new ProcessIdentity(2001, DateTimeOffset.UtcNow.AddMinutes(-1)); Contract.WriteJson(Path.Combine(m.LogsDirectory, "session-1.pid.json"), identity);
        Contract.WriteJson(Path.Combine(m.LogsDirectory, "session-1.claim.json"), new SessionClaim(m.RunId, 1, m.BuildId, identity.Pid, identity.StartedUtc));
        var log = new EventWriter(m.LogsDirectory, m.RunId, "session-1", 1);
        log.Write("bootstrapValidated", "bootstrap", new { pid = identity.Pid, processStart = identity.StartedUtc, fileVersion = Contract.RevitVersion });
        log.Write("ready", "ready", new { pid = identity.Pid, buildId = m.BuildId, versionBuild = Contract.RevitVersion, username = "Ewg", journalPath = Path.Combine(dir, "own-journal.txt") });
        log.Write("savedVerificationStarted", "verification", new { documentsBefore = 0, sourceRunId = m.SavedFailures!.RunId, saveOrSynchronize = false, automaticResponses = false, allWorksets = true, audit = false, storedUiDefaultTested = false });
        foreach (var model in m.SavedFailures.Models)
        {
            var data = new { modelIndex = model.Index, model.OutputPath, model.SourcePath, model.Length, model.Sha256 };
            log.Write("savedFileBefore", "verification", data);
            foreach (var type in new[] { "apiStarting", "apiReturned" }) log.Write(type, $"Saved.{model.Index}.OpenDocumentFile", data);
            log.Write("savedReopenSnapshot", "verification", Snapshot(model));
            foreach (var type in new[] { "apiStarting", "apiReturned" }) log.Write(type, $"Saved.{model.Index}.CloseWithoutSaving", data);
            log.Write("savedFileAfter", "verification", data);
        }
        log.Write("savedVerificationCompleted", "finished", new { documentsAfter = 0, modelsChecked = m.SavedFailures.Models.Length });
        WriteEvents(log.PrimaryPath, EventReader.Read(log.PrimaryPath).Events.Select(e => e with { Pid = identity.Pid }).ToList());
        Contract.WriteJson(Path.Combine(m.LogsDirectory, "session-1.result.json"), new SessionResult(m.RunId, 1, "savedFailuresVerified", null, null, EventReader.Read(log.PrimaryPath).Events.Last().TimestampUtc.AddMilliseconds(1)));
        new EventWriter(m.LogsDirectory, m.RunId, "launcher").Write("launcherStarting", "startup", new { command = "--verify-saved-failures" });
        return m;
    }
    private static void WriteEvents(string path, List<DiagnosticEvent> es) => File.WriteAllLines(path, es.Select((e, i) => JsonSerializer.Serialize(e with { Sequence = i + 1, TimestampUtc = es[0].TimestampUtc.AddMilliseconds(i), ElapsedMs = i }, Contract.Json)));
    private static (string, Func<Task>) Case(string name, Action<string> run) => (name, () => { var dir = Path.Combine(Path.GetTempPath(), "RBsaved-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir); try { run(dir); } finally { Directory.Delete(dir, true); } return Task.CompletedTask; });
    private static void Check(bool value, string? message = null) { if (!value) throw new Exception(message ?? "Saved failure proof assertion"); }
    private static void Throws(Action action) { try { action(); } catch (Exception ex) when (ex is IOException or InvalidDataException or InvalidOperationException or ArgumentException) { return; } throw new Exception("Expected saved-target rejection"); }
}
