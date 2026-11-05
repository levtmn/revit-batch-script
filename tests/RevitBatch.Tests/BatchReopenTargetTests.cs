using System.Text.Json.Nodes;
using System.Text.Json;
using RevitBatch.Core;

internal static class BatchReopenTargetTests
{
    public static IEnumerable<(string Name, Func<Task> Run)> Cases()
    {
        yield return Case("Detached Audit content fixture is one distinct test model", dir =>
        {
            var document = BatchListParser.Read(Path.Combine(AppContext.BaseDirectory, "fixtures", "Revit_Batch_detach-content-audit.txt"));
            Check(document.Accepted && document.Groups.Length == 1 && document.Groups[0].Models.Length == 1 &&
                document.Groups[0].Models[0].SourcePath == "RSN://revit/Test/Test_S1_R25.rvt");
            var output = BatchOutputPlanner.Create(document, dir, new DateTimeOffset(2026,11,4,12,0,0,TimeSpan.Zero), "detach", true, false, "Windows");
            Check(output.Valid && output.ModelCount == 1 && output.Mode == "detach" && output.Audit && !output.OpenAllWorksets);
            var plan = BatchLocal.Create(Guid.NewGuid().ToString("N"), output, true); plan.Validate();
            Check(plan.JobOperation == BatchLocal.OptionsOperation && plan.SessionCount == 1);
            var logs = Path.Combine(plan.RunDirectory, "_logs"); Directory.CreateDirectory(logs);
            Contract.WriteJson(Path.Combine(logs, "run-plan.json"), new { runId = plan.RunId, buildId = plan.BuildId, operation = plan.JobOperation, runDirectory = plan.RunDirectory });
            Contract.WriteJson(Path.Combine(logs, "parallel-plan.json"), plan);
            Contract.WriteJson(Path.Combine(logs, "session-1.manifest.json"), plan.Manifest(1));
            BatchOptionsTests.Seed(plan, release: true);
            var model = BatchLocal.Models(plan, 1, "Ewg").Single();
            File.WriteAllBytes(Path.Combine(plan.RunDirectory, model.OutputFileName), new byte[1234]);
            ParallelQueueProbeTests.Edit(plan.RunDirectory, 1, events =>
            {
                for (var i = 0; i < events.Count; i++)
                {
                    if (events[i].Type != "documentSnapshot") continue;
                    var node = JsonNode.Parse(events[i].Data.GetRawText())!;
                    var set = node["worksets"]!.AsArray()[0]!; set["id"] = 0; set["name"] = "Рабочий набор 1";
                    events[i] = events[i] with { Data = JsonSerializer.SerializeToElement(node, Contract.Json) };
                }
            });
            Check(ParallelProbeReview.Evaluate(plan.RunDirectory).Passed);
            var target = VerificationTarget.FromBatch(BatchReopenTarget.Load(plan.RunDirectory), 1, 1);
            Check(target.Audit && !target.OpenAllWorksets && target.Batch!.Models.Length == 1); target.Validate();
        });
        yield return Case("Batch content review rejects unknown events and altered inventories", dir =>
        {
            foreach (var all in new[] { true, false })
            foreach (var audit in new[] { true, false })
            {
            var (path, writer) = SeedContentReview(Path.Combine(dir, all + "-" + audit), all, audit);
            var result = BatchContentReview.Review(path);
            if (!result.Passed) throw new Exception(string.Join("; ", result.Issues));
            var report = ReportExporter.Export(path);
            Check(File.ReadAllText(report).Contains("СРАВНЕНИЕ СОДЕРЖИМОГО ПАКЕТА"));
            var manifest = Contract.ReadJson<SessionManifest>(Path.Combine(path, "_logs", "session-1.manifest.json"));
            var target = manifest.Verification!;
            var sourceReport = ReportExporter.Export(target.RunDirectory);
            var combined = CampaignReports.CreateBatchContentHandoff(sourceReport, report, path, target, manifest.RunId);
            Check(File.Exists(combined));
            Throws(() => CampaignReports.CreateBatchContentHandoff(sourceReport, report, path, target with { SourcePath = "RSN://revit/other.rvt" }, manifest.RunId));
            var inventory = Path.Combine(path, "_logs", "verification-output.json");
            var original = File.ReadAllText(inventory); File.AppendAllText(inventory, " ");
            Check(!BatchContentReview.Review(path).Passed); File.WriteAllText(inventory, original);
            writer.Write("unexpected", "test");
            Check(!BatchContentReview.Review(path).Passed);
            }
        });
        yield return Case("Batch content target binds one detached result and detects changes", dir =>
        {
            var plan = Seed(dir, "detach", false, true, plain: true, single: true);
            var batch = BatchReopenTarget.Load(plan.RunDirectory);
            var target = VerificationTarget.FromBatch(batch, 1, 1);
            target.Validate();
            Check(target.SourcePath == batch.Models[0].SourcePath && target.OutputPath == batch.Models[0].OutputPath && target.Batch != null);
            foreach (var wrong in new[] { target with { SourcePath = "RSN://revit/other.rvt" }, target with { Sha256 = new string('0', 64) },
                target with { OutputPath = batch.Models[1].OutputPath }, target with { RevitUser = "other" }, target with { Audit = true } })
                Throws(wrong.Validate);
            var local = Seed(Path.Combine(dir, "local"), "local", false, true, plain: true, single: true);
            Throws(() => VerificationTarget.FromBatch(BatchReopenTarget.Load(local.RunDirectory), 1, 1));
            var sourceReport = Path.Combine(dir, "source-report.txt"); var verificationReport = Path.Combine(dir, "verification-report.txt");
            var output = Path.Combine(dir, "verification"); Directory.CreateDirectory(output); var verifyId = Guid.NewGuid().ToString("N");
            string Report(object obj) => "Revit Batch — диагностический отчёт\n=== ИТОГ ===\nfixture\n=== run-plan.json ===\n" + JsonSerializer.Serialize(obj, Contract.Json) + "\n=== END ===\n";
            File.WriteAllText(sourceReport, Report(new { batch.RunId, batch.BuildId, batch.RunDirectory }));
            File.WriteAllText(verificationReport, Report(new { runId = verifyId, buildId = Contract.BuildId, runDirectory = output, operation = "verify-detach", verification = target }));
            var combined = CampaignReports.CreateBatchContentHandoff(sourceReport, verificationReport, output, target, verifyId);
            Check(File.Exists(combined));
            Throws(() => CampaignReports.CreateBatchContentHandoff(sourceReport, verificationReport, output, target with { SourcePath = "RSN://revit/other.rvt" }, verifyId));
            var bytes = File.ReadAllBytes(target.OutputPath); bytes[0] ^= 1; File.WriteAllBytes(target.OutputPath, bytes);
            Throws(target.Validate);
        });
        foreach (var mode in new[] { "local", "detach" })
        foreach (var audit in new[] { false, true })
        foreach (var all in new[] { false, true })
        foreach (var plain in new[] { false, true })
            yield return Case($"Batch reopen target binds every saved model: {mode}/{audit}/{all}/plain={plain}", dir =>
            {
                var p = Seed(dir, mode, audit, all, plain);
                var target = BatchReopenTarget.Load(p.RunDirectory);
                Check(target.Models.Length == 3 && target.Models.Select(m => m.SessionIndex).SequenceEqual([1, 1, 2]));
                Check(target.Mode == mode && target.Audit == audit && target.OpenAllWorksets == all && target.RevitUser == "Ewg");
                Check(target.Models.All(m => m.Length == 1234 && m.Sha256.Length == 64 && m.Worksets.Length == 2 && m.Worksets.All(w => w.WasOpen == all) && m.Worksets[0].Id == 0));
                target.Validate();
                foreach (var model in target.Models)
                {
                    var snapshot = new BatchReopenSnapshot(model.SessionIndex, model.ModelIndex, model.OutputPath,
                        mode == "detach" ? model.OutputPath : model.SourcePath, true, false, false, false, 1, false,
                        model.Worksets.Select(w => new WorksetSnapshot(w.Id, w.Name, all, "", false, null)).ToArray(), model.Length, model.Sha256);
                    BatchReopenCheck.Check(target, model, snapshot);
                    foreach (var invalid in new[] { snapshot with { SourceSessionIndex = 99 }, snapshot with { ModelIndex = 99 },
                        snapshot with { PathName = dir }, snapshot with { CentralPath = mode == "detach" ? dir : "RSN://revit/Other.rvt" },
                        snapshot with { IsDetached = true }, snapshot with { IsWorkshared = false }, snapshot with { IsModified = true },
                        snapshot with { IsReadOnly = true }, snapshot with { MainDocuments = 2 }, snapshot with { IsActiveDocument = true },
                        snapshot with { LengthAfter = model.Length + 1 }, snapshot with { Sha256After = new string('0', 64) },
                        snapshot with { Worksets = [] }, snapshot with { Worksets = snapshot.Worksets.Select(w => w with { IsOpen = !all }).ToArray() },
                        snapshot with { Worksets = snapshot.Worksets.Select(w => w with { Name = "wrong" }).ToArray() } })
                        Throws(() => BatchReopenCheck.Check(target, model, invalid));
                    if (mode == "detach") Throws(() => BatchReopenCheck.Check(target, model, snapshot with { Worksets = snapshot.Worksets.Select(w => w with { Owner = "other" }).ToArray() }));
                }
            });
        foreach (var kind in new[] { "accepted", "unknownGuid", "wrongModel", "wrongSeverity", "missingWarning", "missingDialog", "lateWarning" })
            yield return Case("Batch reopen validates manual coordination warning: " + kind, dir =>
            {
                var p = Seed(dir, "detach", false, true, plain: true, single: true);
                var model = BatchLocal.Models(p, 1, "Ewg")[1]; var output = Path.Combine(p.RunDirectory, model.OutputFileName);
                ParallelQueueProbeTests.Edit(p.RunDirectory, 1, events =>
                {
                    var open = events.FindIndex(e => e.Type == "apiStarting" && e.Stage == "OpenAndActivateDocument" && e.Data.GetProperty("modelIndex").GetInt32() == model.Index);
                    var anchor = events[open];
                    var failure = JsonSerializer.SerializeToElement(new { modelIndex = kind == "wrongModel" ? 1 : model.Index, sourcePath = model.SourcePath, outputPath = output,
                        failureDefinitionId = kind == "unknownGuid" ? "unknown" : "3d983f31-9ee3-4c3a-bed8-663b32cecec5", severity = kind == "wrongSeverity" ? "Error" : "Warning", action = "manual" }, Contract.Json);
                    var dialog = JsonSerializer.SerializeToElement(new { modelIndex = model.Index, sourcePath = model.SourcePath, outputPath = output, dialogId = "Dialog_Revit_DocWarnDialog", action = "manual" }, Contract.Json);
                    if (kind != "missingDialog") events.Insert(open + 1, anchor with { Type = "awaitingUser", Data = dialog });
                    if (kind != "missingWarning")
                    {
                        var at = kind == "lateWarning" ? events.FindIndex(e => e.Type == "sequenceModelFinished" && e.Data.GetProperty("modelIndex").GetInt32() == model.Index) : open + 1;
                        events.Insert(at, anchor with { Type = "failureObserved", Data = failure, TimestampUtc = events[at].TimestampUtc, ElapsedMs = events[at].ElapsedMs });
                    }
                });
                if (kind == "accepted") Check(BatchReopenTarget.Load(p.RunDirectory).Models.Length == 2);
                else Throws(() => BatchReopenTarget.Load(p.RunDirectory));
            });
        foreach (var legacy in new[] { "0.1.0+bf135660e53c.bf135660e53c386d496cddf13d2de5e6c921fc93", "0.1.0+1c88ed2dcb4f.1c88ed2dcb4fa977dc3ea1bb756da5d39fbdc52f", "0.1.0+aef7eefa2b70.aef7eefa2b70f536886e78d49f3455191a5a26c2", "0.1.0+74c8ffd125c5.74c8ffd125c5b03d36d08bfe1a3f1b62c6185b56", "0.1.0+5a17e594ae86.5a17e594ae864e3850fcdaed14eed66bddfadbd8", "0.1.0+cb63023c6116.cb63023c61168185439aafa64bd9dcb35d824e31", "0.1.0+db92076573bc.db92076573bc156de796c0fff4871d31c3783077", "0.1.0+4cd00b12b3f9.4cd00b12b3f964e1a7744d99a9ee06a9a1dc1b66", "0.1.0+fa4073e8ca19.fa4073e8ca19178771a63204019b2a5ad65629ab" })
        yield return Case("Batch reopen accepts specifically bound source " + legacy, dir =>
        {
            var p = Seed(dir, "detach", false, true, plain: true, single: true);
            foreach (var file in Directory.GetFiles(Path.Combine(p.RunDirectory, "_logs"), "*", SearchOption.AllDirectories))
            {
                var text = File.ReadAllText(file);
                File.WriteAllText(file, text.Replace(Contract.BuildId, legacy).Replace(Contract.BuildId.Replace("+", "\\u002B"), legacy.Replace("+", "\\u002B")));
            }
            var target = BatchReopenTarget.Load(p.RunDirectory);
            Check(target.BuildId == legacy && target.Models.Length == 2);
            target.Validate();
        });
        foreach (var kind in new[] { "changedBytes", "changedLength", "missingFile", "changedEvents", "changedModel", "changedWorksets", "missingIdentity", "duplicateId", "missingSnapshot", "unknownSourceDialog", "lateSourceDialog", "sourceFailure", "wrongBuild", "differentDirectory" })
            yield return Case("Batch reopen target rejects changed or incomplete evidence: " + kind, dir =>
            {
                var p = Seed(dir, "detach", false, true, kind is "unknownSourceDialog" or "lateSourceDialog" or "sourceFailure"); var target = BatchReopenTarget.Load(p.RunDirectory); var path = target.Models[0].OutputPath;
                if (kind == "changedBytes") { var bytes = File.ReadAllBytes(path); bytes[0] ^= 1; File.WriteAllBytes(path, bytes); }
                if (kind == "changedLength") File.AppendAllText(path, "x");
                if (kind == "missingFile") File.Delete(path);
                if (kind == "changedEvents") File.AppendAllText(Path.Combine(p.RunDirectory, "_logs", "session-1.events.jsonl"), "broken\n");
                if (kind == "changedModel") target = target with { Models = [target.Models[0] with { SourcePath = "RSN://revit/Other.rvt" }, .. target.Models.Skip(1)] };
                if (kind == "changedWorksets") target = target with { Models = [target.Models[0] with { Worksets = [] }, .. target.Models.Skip(1)] };
                if (kind == "wrongBuild") target = target with { BuildId = "other" };
                if (kind == "differentDirectory") target = target with { RunDirectory = dir };
                if (kind is "unknownSourceDialog" or "lateSourceDialog" or "sourceFailure")
                {
                    AddSourceDialog(p, kind);
                    Check(ParallelProbeReview.Evaluate(p.RunDirectory).Passed);
                }
                if (kind is "missingIdentity" or "duplicateId" or "missingSnapshot")
                    ParallelQueueProbeTests.Edit(p.RunDirectory, 1, events =>
                    {
                        var i = events.FindIndex(e => e.Type == "documentSnapshot" && e.Stage == "afterRelinquish");
                        if (kind == "missingSnapshot") { events.RemoveAt(i); return; }
                        var node = JsonNode.Parse(events[i].Data.GetRawText())!; var sets = node["worksets"]!.AsArray();
                        if (kind == "missingIdentity") sets[0]!.AsObject().Remove("name");
                        else sets.Add(sets[0]!.DeepClone());
                        events[i] = events[i] with { Data = System.Text.Json.JsonSerializer.SerializeToElement(node, Contract.Json) };
                    });
                Throws(target.Validate);
            });
        yield return Case("Batch source permits a scoped manual missing-link dialog", dir =>
        {
            var p = Seed(dir, "detach", false, true, true); AddSourceDialog(p, "knownSourceDialog");
            Check(BatchReopenTarget.Load(p.RunDirectory).Models.Length == 3);
        });
        foreach (var mode in new[] { "local", "detach" })
        foreach (var all in new[] { false, true })
        foreach (var single in new[] { false, true })
            yield return Case($"Batch reopen receipt proves every bound snapshot: {mode}/{all}/single={single}", dir =>
            {
                var manifest = SeedVerification(dir, mode, all, single);
                var result = BatchReopenCheck.Review(manifest.RunDirectory);
                Check(result.Passed && result.ModelsChecked == (single ? 2 : 3) && !result.StoredDefaultVerified);
                var reportPath = ReportExporter.Export(manifest.RunDirectory);
                var report = File.ReadAllText(reportPath);
                Check(report.Contains("ПОВТОРНОЕ ОТКРЫТИЕ ПАКЕТА") && report.Contains("=== session-1.manifest.json ===") &&
                    report.Contains("=== session-1.claim.json ===") && !report.Contains(manifest.Token));
                foreach (var section in new[] { "session-1.manifest.json", "session-1.claim.json" })
                {
                    var match = System.Text.RegularExpressions.Regex.Match(report, @"(?ms)^=== " + System.Text.RegularExpressions.Regex.Escape(section) + @" ===\r?\n(.*?)(?=^=== )");
                    Check(match.Success);
                    using var data = JsonDocument.Parse(match.Groups[1].Value.Trim());
                    Check(data.RootElement.GetProperty("runId").GetString() == manifest.RunId);
                    if (section.Contains("manifest")) Check(data.RootElement.GetProperty("token").GetString() == "[excluded]");
                }
                var source = ReportExporter.Export(manifest.BatchReopen!.RunDirectory);
                var combined = CampaignReports.CreateBatchHandoff(source, reportPath, manifest.RunDirectory, manifest.BatchReopen, manifest.RunId);
                Check(File.Exists(combined) && !File.ReadAllText(combined).Contains(manifest.Token));
                Throws(() => CampaignReports.CreateBatchHandoff(source, reportPath, manifest.RunDirectory, manifest.BatchReopen with { RunId = Guid.NewGuid().ToString("N") }, manifest.RunId));
            });
        yield return Case("Batch reopen receipt allows a scoped manual missing-link prompt", dir =>
        {
            var manifest = SeedVerification(dir, "detach", true); var path = Path.Combine(manifest.LogsDirectory, "session-1.events.jsonl");
            var events = EventReader.Read(path).Events; var index = events.FindIndex(e => e.Type == "apiStarting" && e.Stage.EndsWith("OpenDocumentFile"));
            var model = manifest.BatchReopen!.Models[0]; var anchor = events[index];
            events.Insert(index + 1, anchor with { Type = "awaitingUser", Data = JsonSerializer.SerializeToElement(new { dialogId = "TaskDialog_Unresolved_References", action = "manual", outputPath = model.OutputPath }, Contract.Json) });
            Write(path, events); Check(BatchReopenCheck.Review(manifest.RunDirectory).Passed);
        });
        foreach (var kind in new[] { "wrongPid", "wrongUser", "missingCallback", "extraCallback", "badHash", "modified", "wrongWorksets", "missingClose", "missingObserved", "lateObserved", "differentObserved", "reopenAudit", "saveTimeHashClaim", "extraSave", "wrongApiIndex", "wrongStage", "unknownEvent", "dialogOutsideOpen", "unknownDialog", "wrongSourceSession", "missingResult", "wrongCommand", "missingSelection", "missingMonitor", "wrongMonitorPid", "wrongTarget" })
            yield return Case("Batch reopen receipt rejects " + kind, dir =>
            {
                var manifest = SeedVerification(dir, "detach", true); var path = Path.Combine(manifest.LogsDirectory, "session-1.events.jsonl");
                var events = EventReader.Read(path).Events;
                var index = events.FindIndex(e => e.Type == "batchReopenSnapshot");
                if (kind == "wrongPid") events[index] = events[index] with { Pid = 99999 };
                if (kind == "wrongUser") { index = events.FindIndex(e => e.Type == "ready"); var n = JsonNode.Parse(events[index].Data.GetRawText())!; n["username"] = "Other"; events[index] = events[index] with { Data = JsonSerializer.SerializeToElement(n, Contract.Json) }; }
                if (kind == "missingCallback") events.RemoveAt(events.FindIndex(e => e.Type == "externalEventRaised"));
                if (kind == "extraCallback") events.Insert(index, events.First(e => e.Type == "externalEventRaised"));
                if (kind is "badHash" or "modified" or "wrongWorksets" or "wrongSourceSession")
                {
                    var n = JsonNode.Parse(events[index].Data.GetRawText())!;
                    if (kind == "badHash") n["sha256After"] = new string('0', 64);
                    if (kind == "modified") n["isModified"] = true;
                    if (kind == "wrongWorksets") n["worksets"]![0]!["isOpen"] = false;
                    if (kind == "wrongSourceSession") n["sourceSessionIndex"] = 99;
                    events[index] = events[index] with { Data = JsonSerializer.SerializeToElement(n, Contract.Json) };
                }
                if (kind == "missingClose") events.RemoveAt(events.FindIndex(e => e.Type == "apiReturned" && e.Stage.EndsWith("CloseWithoutSaving")));
                if (kind == "missingObserved") events.RemoveAt(events.FindIndex(e => e.Type == "batchReopenDocumentObserved"));
                if (kind == "lateObserved")
                {
                    var i = events.FindIndex(e => e.Type == "batchReopenDocumentObserved"); var e = events[i]; events.RemoveAt(i);
                    events.Insert(events.FindIndex(x => x.Type == "batchReopenFileAfter") + 1, e);
                }
                if (kind == "differentObserved")
                {
                    var i = events.FindIndex(e => e.Type == "batchReopenDocumentObserved"); var n = JsonNode.Parse(events[i].Data.GetRawText())!; n["isModified"] = true;
                    events[i] = events[i] with { Data = JsonSerializer.SerializeToElement(n, Contract.Json) };
                }
                if (kind is "reopenAudit" or "saveTimeHashClaim")
                {
                    var i = events.FindIndex(e => e.Type == "batchReopenStarted"); var n = JsonNode.Parse(events[i].Data.GetRawText())!;
                    if (kind == "reopenAudit") n["reopenAudit"] = true; else n["sourceHashRecordedAt"] = "save";
                    events[i] = events[i] with { Data = JsonSerializer.SerializeToElement(n, Contract.Json) };
                }
                if (kind == "extraSave") events.Insert(index, events[index] with { Type = "apiStarting", Stage = "Save" });
                if (kind == "wrongApiIndex")
                {
                    var i = events.FindIndex(e => e.Type == "apiStarting"); var n = JsonNode.Parse(events[i].Data.GetRawText())!; n["modelIndex"] = 99;
                    events[i] = events[i] with { Data = JsonSerializer.SerializeToElement(n, Contract.Json) };
                }
                if (kind == "wrongStage") events[index] = events[index] with { Stage = "foreign" };
                if (kind == "unknownEvent") events.Insert(index, events[index] with { Type = "mystery" });
                if (kind is "dialogOutsideOpen" or "unknownDialog")
                {
                    var open = events.FindIndex(e => e.Type == "apiStarting" && e.Stage.EndsWith("OpenDocumentFile"));
                    var e = events[open]; var model = manifest.BatchReopen!.Models[0];
                    var d = e with { Type = "awaitingUser", Data = JsonSerializer.SerializeToElement(new { dialogId = kind == "unknownDialog" ? "Unknown" : "TaskDialog_Unresolved_References", action = "manual", outputPath = model.OutputPath }, Contract.Json) };
                    events.Insert(kind == "unknownDialog" ? open + 1 : index, d);
                }
                if (kind == "missingResult") File.Delete(Path.Combine(manifest.LogsDirectory, "session-1.result.json"));
                if (kind == "wrongCommand")
                {
                    var f = Path.Combine(manifest.LogsDirectory, "launcher.events.jsonl");
                    var l = EventReader.Read(f).Events; l[0] = l[0] with { Data = JsonSerializer.SerializeToElement(new { command = "--probe" }, Contract.Json) }; Write(f, l);
                }
                if (kind == "missingSelection")
                {
                    var f = Path.Combine(manifest.LogsDirectory, "launcher.events.jsonl"); var l = EventReader.Read(f).Events;
                    l.RemoveAll(e => e.Type == "batchReopenSelected"); Write(f, l);
                }
                if (kind is "missingMonitor" or "wrongMonitorPid")
                {
                    var f = Path.Combine(manifest.LogsDirectory, "session-launcher.events.jsonl"); var monitor = EventReader.Read(f).Events;
                    if (kind == "missingMonitor") monitor.RemoveAll(e => e.Type == "sessionFinished");
                    else { var i = monitor.FindIndex(e => e.Type == "processStarted"); var n = JsonNode.Parse(monitor[i].Data.GetRawText())!; n["pid"] = 99999; monitor[i] = monitor[i] with { Data = JsonSerializer.SerializeToElement(n, Contract.Json) }; }
                    Write(f, monitor);
                }
                if (kind == "wrongTarget") manifest = manifest with { BatchReopen = manifest.BatchReopen! with { RevitUser = "Other" } };
                if (kind == "wrongTarget") Contract.WriteJson(Path.Combine(manifest.LogsDirectory, "session-1.manifest.json"), manifest);
                Write(path, events);
                Check(!BatchReopenCheck.Review(manifest.RunDirectory).Passed);
            });
    }

    private static (string Directory, EventWriter Writer) SeedContentReview(string dir, bool all, bool audit)
    {
        var original = Seed(Path.Combine(dir, "source"), "detach", audit, all, plain: true, single: true);
        var target = VerificationTarget.FromBatch(BatchReopenTarget.Load(original.RunDirectory), 1, 1);
        var output = Path.Combine(dir, "content"); var logs = Path.Combine(output, "_logs"); Directory.CreateDirectory(logs);
        var runId = Guid.NewGuid().ToString("N");
        var manifest = new SessionManifest { RunId = runId, RunDirectory = output, SourcePath = target.SourcePath,
            Mode = "detach", Audit = target.Audit, OpenAllWorksets = target.OpenAllWorksets, Operation = "verify-detach", Verification = target };
        Contract.WriteJson(Path.Combine(logs, "session-1.manifest.json"), manifest);
        Contract.WriteJson(Path.Combine(logs, "run-plan.json"), new { runId, buildId = Contract.BuildId, operation = "verify-detach", verification = target, runDirectory = output });
        var process = System.Diagnostics.Process.GetCurrentProcess(); var identity = new ProcessIdentity(process.Id, new DateTimeOffset(process.StartTime.ToUniversalTime()));
        Contract.WriteJson(Path.Combine(logs, "session-1.pid.json"), identity);
        Contract.WriteJson(Path.Combine(logs, "session-1.claim.json"), new SessionClaim(runId, 1, Contract.BuildId, identity.Pid, identity.StartedUtc));
        var launcher = new EventWriter(logs, runId, "launcher"); launcher.Write("launcherStarting", "startup", new { command = "--verify-batch-content" });
        var monitor = new EventWriter(logs, runId, "session-launcher"); var exe = Path.Combine(dir, "Revit.exe");
        monitor.Write("confirmed", "launch", new { runDirectory = output }); monitor.Write("processStarting", "Process.Start", new { exe }); monitor.Write("processStarted", "Process.Start", identity);
        var w = new EventWriter(logs, runId, "session-1", 1);
        w.Write("bootstrapValidated", "bootstrap", new { pid = identity.Pid, processStart = identity.StartedUtc, fileVersion = Contract.RevitVersion, exe });
        w.Write("applicationInitialized", "startup"); w.Write("externalEventRaised", "scheduler", new { result = "Accepted" });
        w.Write("ready", "ExternalEvent.Execute", new { pid = identity.Pid, username = target.RevitUser, buildId = Contract.BuildId, versionBuild = Contract.RevitVersion, journalPath = Path.Combine(dir, "journal.txt") });
        w.Write("verificationOptions", "verification", new { target.RunId, target.SourcePath, target.OutputPath, target.Audit, target.OpenAllWorksets, target.Sha256, temporarySourceDetached = true, saveOrSynchronize = false, storedUiDefaultTested = false, sourceComparison = "current server state" });
        var sets = target.Batch!.Models[0].Worksets.Select(x => new WorksetSnapshot(x.Id, x.Name, true, "", false, ContentFingerprint.Create(["id-" + x.Id]))).ToArray();
        var elements = sets.Select(x => new WorksetElements(x.Id, ["id-" + x.Id])).ToArray();
        var source = new ModelInventory(new ModelSnapshot("source", target.SourcePath, true, true, true, null, sets), elements);
        var controlledSets = all ? sets : sets.Select(x => x with { IsOpen = false, Content = null }).ToArray();
        var controlled = new ModelInventory(new ModelSnapshot("controlled", target.OutputPath, true, false, false, target.OutputPath, controlledSets), all ? elements : []);
        var reopened = all ? controlled : new ModelInventory(new ModelSnapshot("result-all-open", target.OutputPath, true, false, false, target.OutputPath, sets), elements);
        void Read(string role, ModelInventory inventory, string file, bool sourceRole)
        {
            w.Write("verificationOpening", role, new { path = sourceRole ? target.SourcePath : target.OutputPath, detach = sourceRole, all = sourceRole || role == "result-all-open" || all, audit = sourceRole && audit, background = true });
            w.Write("apiStarting", "Verify." + role + ".OpenDocumentFile"); w.Write("apiReturned", "Verify." + role + ".OpenDocumentFile");
            w.Write("verificationSnapshot", role, inventory.Snapshot);
            w.Write("apiStarting", "Verify." + role + ".CloseWithoutSaving"); w.Write("apiReturned", "Verify." + role + ".CloseWithoutSaving");
            var p = Path.Combine(logs, file); Contract.WriteJson(p, inventory);
            w.Write("verificationInventoryWritten", role, new { name = file, sha256 = Contract.Hash(p), length = new FileInfo(p).Length });
        }
        Read("source", source, "verification-source.json", true); Read("controlled", controlled, "verification-controlled.json", false);
        var saved = Path.Combine(logs, "verification-output.json");
        if (all) { Contract.WriteJson(saved, reopened); w.Write("verificationInventoryWritten", "controlled", new { name = "verification-output.json", sha256 = Contract.Hash(saved), length = new FileInfo(saved).Length }); }
        else Read("result-all-open", reopened, "verification-output.json", false);
        w.Write("verificationDocumentsClosed", "verification", new { documentsAfter = 0 });
        var comparison = VerificationComparison.Compare(source, controlled.Snapshot, reopened, all, target.OutputPath, true);
        Contract.WriteJson(Path.Combine(logs, "verification-summary.json"), new { target, comparison, finalSha256 = target.Sha256 });
        w.Write("verificationCompared", "verification", comparison);
        w.Write("verificationCompleted", "finished", new { outputPath = target.OutputPath, outcome = "contentVerified", comparison.Issues });
        var result = new SessionResult(runId, 1, "contentVerified", target.OutputPath, null, DateTimeOffset.UtcNow);
        Contract.WriteJson(Path.Combine(logs, "session-1.result.json"), result); monitor.Write("sessionFinished", "monitor", new { result });
        return (output, w);
    }

    private static SessionManifest SeedVerification(string dir, string mode, bool all, bool single = false)
    {
        var p = Seed(Path.Combine(dir, "source"), mode, false, all, plain: single, single: single); var target = BatchReopenTarget.Load(p.RunDirectory);
        var output = Path.Combine(dir, "verify"); Directory.CreateDirectory(Path.Combine(output, "_logs"));
        var m = new SessionManifest { RunDirectory = output, SourcePath = target.Models[0].SourcePath, Mode = mode, Audit = false,
            OpenAllWorksets = all, Operation = BatchReopenCheck.Operation, BatchReopen = target };
        Contract.WriteJson(Path.Combine(m.LogsDirectory, "session-1.manifest.json"), m);
        Contract.WriteJson(Path.Combine(m.LogsDirectory, "run-plan.json"), new { m.RunId, m.BuildId, m.RunDirectory, m.Operation, batchReopen = target });
        var id = new ProcessIdentity(Environment.ProcessId, DateTimeOffset.UtcNow.AddMinutes(-1));
        Contract.WriteJson(Path.Combine(m.LogsDirectory, "session-1.pid.json"), id);
        Contract.WriteJson(Path.Combine(m.LogsDirectory, "session-1.claim.json"), new SessionClaim(m.RunId, 1, m.BuildId, id.Pid, id.StartedUtc));
        var launcher = new EventWriter(m.LogsDirectory, m.RunId, "launcher"); launcher.Write("launcherStarting", "startup", new { command = "--verify-batch-reopen" });
        launcher.Write("batchReopenSelected", "verification", new { target.RunId, target.RunDirectory, models = target.Models.Select(x => new { x.SessionIndex, x.ModelIndex, x.OutputPath, x.Sha256 }) });
        var log = new EventWriter(m.LogsDirectory, m.RunId, "session-1", 1);
        var exe = Path.Combine(dir, "Revit.exe");
        log.Write("bootstrapValidated", "bootstrap", new { pid = id.Pid, processStart = id.StartedUtc, fileVersion = Contract.RevitVersion, exe });
        log.Write("applicationInitialized", "startup"); log.Write("externalEventRaised", "scheduler", new { result = "Accepted" });
        log.Write("ready", "execute", new { pid = id.Pid, versionBuild = Contract.RevitVersion, username = target.RevitUser, buildId = m.BuildId, journalPath = Path.Combine(dir, "journal.txt") });
        log.Write("batchReopenStarted", "batchReopen", new { sourceRunId = target.RunId, documentsBefore = 0, automaticResponses = false, saveOrSynchronize = false, storedDefaultTested = false, explicitWorksets = true, openAllWorksets = all, reopenAudit = false, detachOption = "DoNotDetach", modelCount = target.Models.Length, sourceHashRecordedAt = "verificationPreparation" });
        foreach (var model in target.Models)
        {
            var data = new { sourceSessionIndex = model.SessionIndex, modelIndex = model.ModelIndex, model.SourcePath, model.OutputPath, model.Length, model.Sha256 };
            log.Write("batchReopenFileBefore", "batchReopen", data);
            var prefix = $"BatchReopen.{model.SessionIndex}.{model.ModelIndex}.";
            foreach (var type in new[] { "apiStarting", "apiReturned" }) log.Write(type, prefix + "OpenDocumentFile", data);
            var snapshot = new BatchReopenSnapshot(model.SessionIndex, model.ModelIndex, model.OutputPath,
                mode == "detach" ? model.OutputPath : model.SourcePath, true, false, false, false, 1, false,
                model.Worksets.Select(w => new WorksetSnapshot(w.Id, w.Name, all, "", false, null)).ToArray(), 0, "");
            log.Write("batchReopenDocumentObserved", "batchReopen", snapshot);
            foreach (var type in new[] { "apiStarting", "apiReturned" }) log.Write(type, prefix + "CloseWithoutSaving", data);
            log.Write("batchReopenFileAfter", "batchReopen", data);
            log.Write("batchReopenSnapshot", "batchReopen", snapshot with { LengthAfter = model.Length, Sha256After = model.Sha256 });
        }
        log.Write("batchReopenCompleted", "batchReopen", new { documentsAfter = 0, modelsChecked = target.Models.Length });
        var events = EventReader.Read(log.PrimaryPath).Events; Write(log.PrimaryPath, events);
        var result = new SessionResult(m.RunId, 1, "batchReopenVerified", null, null, events[0].TimestampUtc.AddSeconds(1));
        Contract.WriteJson(Path.Combine(m.LogsDirectory, "session-1.result.json"), result);
        var monitor = new EventWriter(m.LogsDirectory, m.RunId, "session-launcher");
        monitor.Write("confirmed", "launch", new { runDirectory = m.RunDirectory });
        monitor.Write("processStarting", "Process.Start", new { exe });
        monitor.Write("processStarted", "launch", new { pid = id.Pid, startedUtc = id.StartedUtc });
        monitor.Write("sessionFinished", "monitor", new { result });
        var monitorEvents = EventReader.Read(monitor.PrimaryPath).Events;
        monitorEvents[0] = monitorEvents[0] with { TimestampUtc = result.FinishedUtc.AddSeconds(1) }; Write(monitor.PrimaryPath, monitorEvents);
        return m;
    }
    private static void AddSourceDialog(ParallelProbePlan plan, string kind)
    {
        var model = BatchLocal.Models(plan, 1, "Ewg")[0]; var output = Path.Combine(plan.RunDirectory, model.OutputFileName);
        ParallelQueueProbeTests.Edit(plan.RunDirectory, 1, events =>
        {
            var open = events.FindIndex(e => e.Type == "apiStarting" && e.Stage == "OpenAndActivateDocument" && e.Data.GetProperty("modelIndex").GetInt32() == model.Index);
            var anchor = events[open];
            var data = JsonSerializer.SerializeToElement(new { modelIndex = model.Index, sourcePath = model.SourcePath, outputPath = output,
                dialogId = kind == "unknownSourceDialog" ? "Unknown" : "TaskDialog_Unresolved_References", action = "manual" }, Contract.Json);
            var inserted = anchor with { Type = kind == "sourceFailure" ? "failureObserved" : "awaitingUser", Data = data };
            var index = kind == "lateSourceDialog" ? events.FindIndex(e => e.Type == "sequenceModelFinished") : open + 1;
            // A captured dialog occurs at the same monotonic time as its surrounding open call.
            if (kind == "lateSourceDialog") inserted = inserted with { TimestampUtc = events[index].TimestampUtc, ElapsedMs = events[index].ElapsedMs };
            events.Insert(index, inserted);
        });
    }
    private static void Write(string path, List<DiagnosticEvent> events) => File.WriteAllLines(path, events.Select((e, i) => JsonSerializer.Serialize(e with { Sequence = i + 1, TimestampUtc = events[0].TimestampUtc.AddMilliseconds(i), ElapsedMs = i }, Contract.Json)));

    private static ParallelProbePlan Seed(string dir, string mode, bool audit, bool all, bool plain = false, bool single = false)
    {
        var p = plain ? BatchOptionsTests.Setup(dir, mode, audit, all, single) : BatchFailuresTests.Setup(dir, mode, audit, all, single);
        if (plain) BatchOptionsTests.Seed(p, release: mode == "detach"); else BatchFailuresTests.Seed(p);
        foreach (var session in Enumerable.Range(1, p.SessionCount))
        {
            foreach (var model in BatchLocal.Models(p, session, "Ewg")) File.WriteAllBytes(Path.Combine(p.RunDirectory, model.OutputFileName), new byte[1234]);
            ParallelQueueProbeTests.Edit(p.RunDirectory, session, events =>
            {
                for (var i = 0; i < events.Count; i++)
                {
                    if (events[i].Type != "documentSnapshot") continue;
                    var node = JsonNode.Parse(events[i].Data.GetRawText())!;
                    var sets = node["worksets"]!.AsArray(); sets[0]!["id"] = 0; sets[0]!["name"] = "Рабочий набор 1";
                    var second = sets[0]!.DeepClone(); second["id"] = 183; second["name"] = "Общие уровни и сетки"; sets.Add(second);
                    events[i] = events[i] with { Data = System.Text.Json.JsonSerializer.SerializeToElement(node, Contract.Json) };
                }
            });
        }
        Check(ParallelProbeReview.Evaluate(p.RunDirectory).Passed);
        return p;
    }
    private static (string, Func<Task>) Case(string name, Action<string> action) => (name, () =>
    {
        var dir = Path.Combine(Path.GetTempPath(), "RB-reopen-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try { action(dir); } finally { Directory.Delete(dir, true); }
        return Task.CompletedTask;
    });
    private static void Check(bool ok) { if (!ok) throw new Exception("Batch reopen target failed"); }
    private static void Throws(Action action)
    {
        try { action(); } catch (Exception ex) when (ex is IOException or InvalidDataException or InvalidOperationException or System.Text.Json.JsonException or KeyNotFoundException or ArgumentException) { return; }
        throw new Exception("Expected rejected reopen target");
    }
}
