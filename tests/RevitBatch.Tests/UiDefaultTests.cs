using System.Text.Json;
using System.Text.Json.Nodes;
using RevitBatch.Core;

internal static partial class UiDefaultTests
{
    public static IEnumerable<(string Name, Func<Task> Run)> Cases()
    {
        foreach (var test in CentralOpenReadinessCases()) yield return test;
        foreach (var test in MenuProposalCases()) yield return test;
        foreach (var test in OpenMenuCases()) yield return test;
        foreach (var test in VisualCases()) yield return test;
        foreach (var test in AliasCases()) yield return test;
        foreach (var test in ContainerCases()) yield return test;
        foreach (var test in SelectionRepairCases()) yield return test;
        yield return Case("UI metadata round-trips through redaction while actual secrets stay excluded", dir =>
        {
            foreach (var protectedContent in new[] { false, true })
            {
                var node = new UiAccessibleNode(0, -1, 2001, 101, "ControlType.ComboBox", "2389", "ComboBox", "", null, null, protectedContent, false);
                var json = JsonSerializer.Serialize(new { node, password = "real-secret", token = "real-token", authorization = "real-header" }, Contract.Json);
                var exported = ReportExporter.Redact(json); Check(!exported.Contains("real-secret") && !exported.Contains("real-token") && !exported.Contains("real-header"));
                var parsed = JsonNode.Parse(exported)!; Check(parsed["node"]!.Deserialize<UiAccessibleNode>(Contract.Json) == node);
                var legacy = JsonNode.Parse(JsonSerializer.Serialize(node, Contract.Json))!.AsObject(); legacy.Remove("contentExcluded"); legacy["password"] = "[excluded]";
                var rejected = false; try { _ = legacy.Deserialize<UiAccessibleNode>(Contract.Json); } catch (JsonException) { rejected = true; }
                Check(rejected, "Missing typed exclusion flag must never silently become false.");
            }
        });
        foreach (var mutation in new[] { "valid", "wrongDrive", "wrongAncestor", "wrongLeaf", "ambiguousDrive", "wrongFilename", "traversal", "hidden", "wrongIndex", "extraChild" })
            yield return Case("Choice basename binding requires exact drive and entire breadcrumb: " + mutation, dir =>
            {
                const string expected = @"C:\revittest\Run\File.rvt"; var text = "File.rvt";
                var folder = new UiComboState(90, 13001, "ComboBox", 4, ["Рабочий стол", "Этот компьютер", "ssd (C:)", "revittest", "Run"], "Run", true);
                folder = mutation switch
                {
                    "wrongDrive" => folder with { Items = ["Desktop", "PC", "ssd (D:)", "revittest", "Run"] },
                    "wrongAncestor" => folder with { Items = ["Desktop", "PC", "ssd (C:)", "other", "Run"] },
                    "wrongLeaf" => folder with { Items = ["Desktop", "PC", "ssd (C:)", "revittest", "Other"] },
                    "ambiguousDrive" => folder with { Items = ["ssd (C:)", "PC", "ssd (C:)", "revittest", "Run"] },
                    "hidden" => folder with { Visible = false }, "wrongIndex" => folder with { SelectedIndex = 3 },
                    "extraChild" => folder with { Items = [..folder.Items, "child"] }, _ => folder
                };
                if (mutation == "wrongFilename") text = "Other.rvt"; if (mutation == "traversal") text = @"..\File.rvt";
                Check((UiChoice.ResolveFile(text, folder, expected) == expected) == (mutation == "valid"));
            });
        foreach (var mutation in new[] { "valid", "hidden", "wrongId", "disabled", "differentText", "differentHandle", "missingControl", "editable", "differentCatalog", "relativeWithoutProof" })
            yield return Case("Workset choice proof stays scoped and stable: " + mutation, dir =>
            {
                var m = SeedSelection(dir) with { Operation = UiChoice.Operation }; Contract.WriteJson(Path.Combine(m.LogsDirectory, "session-1.manifest.json"), m);
                Contract.WriteJson(Path.Combine(m.LogsDirectory, "run-plan.json"), new { m.RunId, m.BuildId, m.RunDirectory, m.Operation, source = m.SourcePath, m.Mode, m.Audit, m.OpenAllWorksets, savedFailures = m.SavedFailures });
                var file = Path.Combine(m.LogsDirectory, "session-1.events.jsonl"); var es = EventReader.Read(file).Events; var last = es.FindLastIndex(e => e.Type == "uiDefaultSample");
                for (var i = 0; i < es.Count; i++) if (es[i].Type == "uiDefaultSample")
                {
                    var s = es[i].Data.Deserialize<UiDefaultSample>(Contract.Json)!;
                    var c = s.Combos[0] with { ControlId = 2389, Visible = true, CurrentText = "Все" };
                    if (i == last) c = mutation switch { "hidden" => c with { Visible = false }, "wrongId" => c with { ControlId = 777 }, "differentText" => c with { CurrentText = "Редактируемые" }, "differentHandle" => c with { Handle = 999 }, "editable" => c with { SelectedIndex = 1 }, "differentCatalog" => c with { Items = ["Все", "Редактируемые", "Other"] }, _ => c };
                    s = s with { Combos = [c], Controls = [new(c.Handle, s.WindowHandle, 2001, c.ControlId, "ComboBox", true, mutation != "disabled", "")] };
                    if (mutation == "missingControl") s = s with { Controls = [] };
                    if (mutation == "relativeWithoutProof") s = s with { FilePathSource = "revitFilename13006.edit1001+folder13001", FileNameText = "File.rvt" };
                    es[i] = es[i] with { Data = JsonSerializer.SerializeToElement(s, Contract.Json) };
                }
                var launcherFile = Path.Combine(m.LogsDirectory, "launcher.events.jsonl"); var launcher = EventReader.Read(launcherFile).Events;
                File.WriteAllLines(launcherFile, launcher.Select(e => JsonSerializer.Serialize(e with { Data = JsonSerializer.SerializeToElement(new { command = "--inspect-workset-choice" }, Contract.Json) }, Contract.Json)));
                Write(file, es); var r = UiSelection.Review(m.RunDirectory, true); Check(r.Passed == (mutation == "valid"), string.Join(";", r.Issues)); Check(!r.DefaultValueVerified && r.ProposedAllObserved == (mutation == "valid"));
                Check(!UiSelection.Review(m.RunDirectory).Passed, "Old route cannot inherit new choice permissions.");
                if (mutation == "valid")
                {
                    var report = File.ReadAllText(ReportExporter.Export(m.RunDirectory));
                    Check(report.Contains("Предложенный вариант «Все» подтверждён") && report.Contains("\"proposedAllObserved\":true") && report.Contains("\"defaultValueVerified\":false") && !report.Contains(m.Token));
                }
            });
        foreach (var local in new[] { false, true }) yield return Case("UI default binds native selection to actual central/local load: " + local, dir =>
        {
            var m = Seed(dir, local); var review = UiDefault.Review(m.RunDirectory); Check(review.Passed && review.MatchingSamples == 2, string.Join(";", review.Issues));
            m.Validate(m.Token, Contract.BuildId);
            var txt = File.ReadAllText(ReportExporter.Export(m.RunDirectory)); Check(txt.Contains("НАБЛЮДЕНИЕ UI РАБОЧИХ НАБОРОВ") && !txt.Contains(m.Token));
            Throws(() => (m with { Operation = "probe" }).Validate(m.Token, Contract.BuildId));
            Throws(() => (m with { OpenAllWorksets = false }).Validate(m.Token, Contract.BuildId));
            Throws(() => (m with { DimensionRules = m.SavedFailures!.Evidence.Length > 0 ? new("bad", "bad", "bad") : null }).Validate(m.Token, Contract.BuildId));
        });
        yield return Case("UI default reader cannot certify foreign, partial, ambiguous or changed selections", dir =>
        {
            var path = Path.Combine(dir, "result.rvt"); var s = Sample(path); UiDefault.SelectedAll(s, path, 2001);
            foreach (var bad in new[] { s with { Pid = 2002 }, s with { WindowHandle = 0 }, s with { Complete = false }, s with { ClassName = "other" }, s with { FilePath = dir },
                s with { Combos = [] }, s with { Combos = [s.Combos[0], s.Combos[0] with { Handle = 102 }] }, s with { Combos = [s.Combos[0] with { SelectedIndex = 1 }] },
                s with { Combos = [s.Combos[0] with { Items = ["Все файлы", "Редактируемые"] }] }, s with { Combos = [s.Combos[0] with { SelectedIndex = -1 }] } }) Throws(() => UiDefault.SelectedAll(bad, path, 2001));
        });
        foreach (var kind in new[] { "missingSample", "fastSamples", "wrongWindow", "changedSelection", "foreignPid", "rootTarget", "unreleased", "closedSet", "wrongCentral", "inactive", "modified", "secondDocument", "fileChanged", "apiBypass", "automatic", "unknownDialog", "lateSample", "lateLinked", "cancelled", "wrongResult", "callback", "wrongVersion", "wrongStart" })
            yield return Case("UI default independent review rejects " + kind, dir =>
            {
                var m = Seed(dir); var file = Path.Combine(m.LogsDirectory, "session-1.events.jsonl"); var es = EventReader.Read(file).Events;
                var i = es.FindLastIndex(e => e.Type == "uiDefaultSample");
                if (kind == "missingSample") es.RemoveAt(i);
                else if (kind is "wrongWindow" or "changedSelection")
                {
                    var s = es[i].Data.Deserialize<UiDefaultSample>(Contract.Json)!; s = kind == "wrongWindow" ? s with { WindowHandle = 999 } : s with { Combos = [s.Combos[0] with { SelectedIndex = 1 }] };
                    es[i] = es[i] with { Data = JsonSerializer.SerializeToElement(s, Contract.Json) };
                }
                else if (kind == "foreignPid") es[i] = es[i] with { Pid = 999 };
                else if (kind is "unreleased" or "closedSet" or "wrongCentral" or "inactive" or "modified" or "secondDocument")
                {
                    i = es.FindIndex(e => e.Type == "uiDefaultSnapshot"); var s = es[i].Data.Deserialize<UiDefaultSnapshot>(Contract.Json)!;
                    s = kind switch { "unreleased" => s with { Worksets = s.Worksets.Select(w => w with { Owner = "other" }).ToArray() }, "closedSet" => s with { Worksets = s.Worksets.Select(w => w with { IsOpen = false }).ToArray() },
                        "wrongCentral" => s with { CentralPath = dir }, "inactive" => s with { ActiveDocumentMatches = false }, "modified" => s with { IsModified = true }, _ => s with { MainDocuments = 2 } };
                    es[i] = es[i] with { Data = JsonSerializer.SerializeToElement(s, Contract.Json) };
                }
                else if (kind is "fileChanged" or "callback" or "wrongVersion" or "wrongStart")
                {
                    i = es.FindIndex(e => e.Type == (kind == "fileChanged" ? "uiDefaultFileAfter" : kind == "callback" ? "externalEventRaised" : kind == "wrongVersion" ? "ready" : "bootstrapValidated")); var n = JsonNode.Parse(es[i].Data.GetRawText())!;
                    n[kind == "fileChanged" ? "sha256" : kind == "callback" ? "result" : kind == "wrongVersion" ? "versionBuild" : "processStart"] = kind == "wrongStart" ? DateTimeOffset.UtcNow.AddDays(1).ToString("O") : "wrong";
                    es[i] = es[i] with { Data = JsonSerializer.SerializeToElement(n, Contract.Json) };
                }
                else if (kind is "apiBypass" or "automatic" or "unknownDialog" or "cancelled" or "lateLinked")
                    es.Add(es.Last() with { Type = kind switch { "apiBypass" => "apiStarting", "automatic" => "dialogActionRequested", "unknownDialog" => "uiDefaultDialog", "lateLinked" => "uiDefaultLinkedOpened", _ => "uiDefaultCancelled" }, Data = JsonSerializer.SerializeToElement(new { dialogId = "unknown", action = "manual" }, Contract.Json) });
                else if (kind == "lateSample") { var e = es[i]; es.RemoveAt(i); es.Add(e); }
                else if (kind == "wrongResult") Contract.WriteJson(Path.Combine(m.LogsDirectory, "session-1.result.json"), new SessionResult(m.RunId, 1, "savedFailuresVerified", null, null, DateTimeOffset.UtcNow.AddDays(1)));
                else if (kind == "rootTarget") { var n = Contract.ReadJson<JsonObject>(Path.Combine(m.LogsDirectory, "run-plan.json")); n["savedFailures"]!["revitUser"] = "wrong"; File.WriteAllText(Path.Combine(m.LogsDirectory, "run-plan.json"), n.ToJsonString()); }
                Write(file, es, kind == "fastSamples" ? 1 : 500); var r = UiDefault.Review(m.RunDirectory); Check(!r.Passed, kind);
            });
        yield return Case("UI default permits bounded manual missing-link confirmation without automatic response", dir =>
        {
            var m = Seed(dir); var file = Path.Combine(m.LogsDirectory, "session-1.events.jsonl"); var es = EventReader.Read(file).Events; var i = es.FindIndex(e => e.Type == "uiDefaultOpening");
            es.Insert(i + 1, es[i] with { Type = "uiDefaultDialog", Data = JsonSerializer.SerializeToElement(new { dialogId = "TaskDialog_Unresolved_References", action = "manual" }, Contract.Json) });
            Write(file, es); var r = UiDefault.Review(m.RunDirectory); Check(r.Passed, string.Join(";", r.Issues));
        });
        yield return Case("UI field29 unsupported controls and dirty local retain bound facts and after hashes without passing", dir =>
        {
            var m = Seed(dir, true); var file = Path.Combine(m.LogsDirectory, "session-1.events.jsonl"); var es = EventReader.Read(file).Events;
            for (var i = 0; i < es.Count; i++)
            {
                if (es[i].Type == "uiDefaultSample") es[i] = es[i] with { Data = JsonSerializer.SerializeToElement(new UiDefaultSample(197740, 2001, "#32770", "",
                    [new(132192, 13006, "ComboBox", -1, ["old-family.rfa"]), new(132244, 13002, "ComboBox", 0, ["Файлы проектов (*.rvt, *.rte)"]), new(197656, 13001, "ComboBox", 0, ["Документы"])], false), Contract.Json) };
                if (es[i].Type == "uiDefaultSnapshot") es[i] = es[i] with { Data = JsonSerializer.SerializeToElement(es[i].Data.Deserialize<UiDefaultSnapshot>(Contract.Json)! with { IsModified = true }, Contract.Json) };
            }
            es.RemoveAll(e => e.Type == "uiDefaultCompleted");
            es.Add(es.Last() with { Type = "probeFailed", Stage = "uiDefaultCompletion", Data = JsonSerializer.SerializeToElement(new { exception = "IsModified=true" }, Contract.Json) });
            Write(file, es); Contract.WriteJson(Path.Combine(m.LogsDirectory, "session-1.result.json"), new SessionResult(m.RunId, 1, "failed", null, "IsModified=true", DateTimeOffset.UtcNow.AddDays(1)));
            var r = UiDefault.Review(m.RunDirectory);
            Check(!r.Passed && r.SamplesObserved == 2 && r.MatchingSamples == 0 && r.DocumentOpened && r.AllWorksetsOpen && r.IsModified == true && r.SourceHashUnchanged);
            Check(r.Issues.Any(s => s.Contains("IsModified=true")) && r.Issues.Any(s => s.Contains("Нет двух согласованных")) && !r.Issues.Any(s => s == "Есть ошибка, чужое доказательство или автоматическое действие."));
            var txt = File.ReadAllText(ReportExporter.Export(m.RunDirectory)); Check(txt.Contains("sourceHashUnchanged") && txt.Contains("IsModified=true"));
        });
        foreach (var mutation in new[] { "missingAfter", "wrongSourceValidation", "missingInitialState", "foreignChange", "lateChange", "truncatedChange", "validationError", "wrongCommand", "afterBeforeOpen", "lateSourceValidation" })
            yield return Case("UI completion/change evidence rejects " + mutation, dir =>
            {
                var m = Seed(dir); var file = Path.Combine(m.LogsDirectory, "session-1.events.jsonl"); var es = EventReader.Read(file).Events;
                var snapshot = es.FindIndex(e => e.Type == "uiDefaultSnapshot");
                if (mutation == "missingAfter") es.RemoveAll(e => e.Type == "uiDefaultFileAfter");
                else if (mutation == "missingInitialState") es.RemoveAll(e => e.Type == "uiDefaultDocumentState");
                else if (mutation == "afterBeforeOpen") { var e = es.Single(e => e.Type == "uiDefaultFileAfter"); es.Remove(e); es.Insert(1, e); }
                else if (mutation == "lateSourceValidation") { var e = es.Single(e => e.Type == "uiDefaultSourceValidated"); es.Remove(e); es.Add(e); }
                else if (mutation is "foreignChange" or "lateChange" or "truncatedChange")
                {
                    var e = es[snapshot] with { Type = "uiDefaultDocumentChanged", Data = JsonSerializer.SerializeToElement(new { pathName = mutation == "foreignChange" ? dir : m.SavedFailures!.Models[0].OutputPath, linked = false, truncated = mutation == "truncatedChange" }, Contract.Json) };
                    es.Insert(mutation == "lateChange" ? es.Count : snapshot, e);
                }
                else
                {
                    var type = mutation == "wrongSourceValidation" ? "uiDefaultSourceValidated" : mutation == "validationError" ? "uiDefaultValidation" : "uiDefaultOpenPosted";
                    var i = es.FindIndex(e => e.Type == type); var n = JsonNode.Parse(es[i].Data.GetRawText())!;
                    if (mutation == "wrongSourceValidation") n["sourceRunId"] = "wrong";
                    else if (mutation == "validationError") n["issues"] = new JsonArray("rejected");
                    else n["commandId"] = "other";
                    es[i] = es[i] with { Data = JsonSerializer.SerializeToElement(n, Contract.Json) };
                }
                Write(file, es); Check(!UiDefault.Review(m.RunDirectory).Passed, mutation);
            });
        foreach (var mutation in new[] { "foreignNative", "foreignAccessible", "passwordName", "parentCycle", "tooMany", "wrongWindow", "nativeEditText" })
            yield return Case("UI accessibility inventory cannot import " + mutation, dir =>
            {
                var node = new UiAccessibleNode(0, -1, 2001, 101, "ControlType.ComboBox", "13006", "ComboBox", "Имя файла", null, null, false, false);
                var s = Sample(dir) with { Controls = [new(101, 100, 2001, 13006, "ComboBox", true, true, "")], Accessibility = new(100, 2001, "complete", [node], null) };
                UiDefault.CheckInventory(s);
                var a = s.Accessibility!;
                s = mutation switch
                {
                    "foreignNative" => s with { Controls = [s.Controls![0] with { Pid = 999 }] },
                    "nativeEditText" => s with { Controls = [s.Controls![0] with { ClassName = "Edit", Text = "excluded value" }] },
                    "foreignAccessible" => s with { Accessibility = a with { Nodes = [node with { Pid = 999 }] } },
                    "passwordName" => s with { Accessibility = a with { Nodes = [node with { ContentExcluded = true }] } },
                    "parentCycle" => s with { Accessibility = a with { Nodes = [node with { Parent = 0 }] } },
                    "tooMany" => s with { Accessibility = a with { Nodes = Enumerable.Repeat(node, 257).ToArray() } },
                    _ => s with { Accessibility = a with { WindowHandle = 999 } }
                };
                Throws(() => UiDefault.CheckInventory(s));
            });
        yield return Case("UI accessible All text is diagnostic only and cannot replace missing native selector proof", dir =>
        {
            var s = Sample(dir) with { Combos = [], Accessibility = new(100, 2001, "complete", [new(0, -1, 2001, 101, "ControlType.ComboBox", "unknown", "custom", "Рабочие наборы", "Все", null, false, false)], null) };
            UiDefault.CheckInventory(s); Throws(() => UiDefault.SelectedAll(s, dir, 2001));
        });
        yield return Case("UI default skips empty navigation paths without a generic path exception", dir =>
        {
            var m = Seed(dir); var file = Path.Combine(m.LogsDirectory, "session-1.events.jsonl"); var es = EventReader.Read(file).Events;
            var i = es.FindIndex(e => e.Type == "uiDefaultSample"); es.Insert(i, es[i] with { Data = JsonSerializer.SerializeToElement(Sample("") with { Complete = false }, Contract.Json) });
            Write(file, es); var r = UiDefault.Review(m.RunDirectory); Check(r.Passed && r.SamplesObserved == 3 && r.MatchingSamples == 2, string.Join(";", r.Issues));
        });
        foreach (var mutation in new[] { "valid", "opened", "collision", "automatic", "foreign", "defaultClaim", "localWrite", "documents", "hash", "noCancel", "oneSample", "lateSample", "historyPath", "wrongVersion", "wrongRoot", "api" })
            yield return Case("Cancel-only selection evidence: " + mutation, dir =>
            {
                var m = SeedSelection(dir); var file = Path.Combine(m.LogsDirectory, "session-1.events.jsonl"); var es = EventReader.Read(file).Events;
                if (mutation is "opened" or "collision" or "automatic" or "api") es.Insert(es.Count - 1, es[^1] with { Type = mutation switch { "opened" => "uiDefaultOpening", "collision" => "uiDefaultDialog", "automatic" => "dialogActionRequested", _ => "apiStarting" } });
                else if (mutation == "foreign") es[0] = es[0] with { Pid = 999 };
                else if (mutation == "noCancel") es.RemoveAll(e => e.Type == "uiSelectionCancelled");
                else if (mutation == "oneSample") es.RemoveAt(es.FindIndex(e => e.Type == "uiDefaultSample"));
                else if (mutation == "lateSample") { var i = es.FindIndex(e => e.Type == "uiDefaultSample"); var e = es[i]; es.RemoveAt(i); es.Add(e); }
                else if (mutation == "historyPath")
                {
                    for (var i = 0; i < es.Count; i++) if (es[i].Type == "uiDefaultSample") es[i] = es[i] with { Data = JsonSerializer.SerializeToElement(es[i].Data.Deserialize<UiDefaultSample>(Contract.Json)! with { FilePathSource = "history" }, Contract.Json) };
                }
                else if (mutation == "wrongRoot") { var p = Contract.ReadJson<JsonObject>(Path.Combine(m.LogsDirectory, "run-plan.json")); p["operation"] = UiDefault.Operation; File.WriteAllText(Path.Combine(m.LogsDirectory, "run-plan.json"), p.ToJsonString()); }
                else if (mutation != "valid")
                {
                    var i = es.FindIndex(e => e.Type == (mutation == "hash" ? "uiDefaultFileAfter" : mutation == "wrongVersion" ? "ready" : "uiSelectionCompleted")); var p = JsonNode.Parse(es[i].Data.GetRawText())!;
                    if (mutation == "hash") p["sha256"] = "wrong"; else if (mutation == "wrongVersion") p["versionBuild"] = "wrong";
                    else if (mutation == "documents") p["documentsAfter"] = 1; else p[mutation == "defaultClaim" ? "defaultValueVerified" : "localFileOperation"] = true;
                    es[i] = es[i] with { Data = JsonSerializer.SerializeToElement(p, Contract.Json) };
                }
                Write(file, es); var r = UiSelection.Review(m.RunDirectory); Check(r.Passed == (mutation == "valid"), string.Join(";", r.Issues)); Check(!r.DefaultValueVerified);
                if (mutation == "valid")
                {
                    m.Validate(m.Token, Contract.BuildId); Check(!UiDefault.Review(m.RunDirectory).Passed);
                    var text = File.ReadAllText(ReportExporter.Export(m.RunDirectory)); Check(text.Contains("ОСМОТР ВЫБОРА БЕЗ ОТКРЫТИЯ") && !text.Contains(m.Token));
                }
            });
    }
    private static SessionManifest SeedSelection(string dir)
    {
        var m = Seed(dir) with { Operation = UiSelection.Operation }; Contract.WriteJson(Path.Combine(m.LogsDirectory, "session-1.manifest.json"), m);
        Contract.WriteJson(Path.Combine(m.LogsDirectory, "run-plan.json"), new { m.RunId, m.BuildId, m.RunDirectory, m.Operation, source = m.SourcePath, m.Mode, m.Audit, m.OpenAllWorksets, savedFailures = m.SavedFailures });
        var file = Path.Combine(m.LogsDirectory, "session-1.events.jsonl"); var all = EventReader.Read(file).Events; var es = all.TakeWhile(e => e.Type != "uiDefaultOpening").ToList();
        for (var i = 0; i < es.Count; i++) if (es[i].Type == "uiDefaultSample") es[i] = es[i] with { Data = JsonSerializer.SerializeToElement(es[i].Data.Deserialize<UiDefaultSample>(Contract.Json)! with { FilePathSource = "revitFilename13006.edit1001" }, Contract.Json) };
        es.Add(es[^1] with { Type = "uiSelectionCancelled", Data = JsonSerializer.SerializeToElement(new { reason = "manual Cancel" }, Contract.Json) });
        es.Add(all.First(e => e.Type == "externalEventRaised")); es.Add(all.Single(e => e.Type == "uiDefaultFileAfter")); es.Add(all.Single(e => e.Type == "uiDefaultSourceValidated"));
        es.Add(es[^1] with { Type = "uiSelectionCompleted", Data = JsonSerializer.SerializeToElement(new { documentsAfter = 0, defaultValueVerified = false, localFileOperation = false }, Contract.Json) }); Write(file, es);
        Contract.WriteJson(Path.Combine(m.LogsDirectory, "session-1.result.json"), new SessionResult(m.RunId, 1, "uiSelectionInspected", null, null, DateTimeOffset.UtcNow.AddDays(1)));
        var launcherFile = Path.Combine(m.LogsDirectory, "launcher.events.jsonl"); var launcher = EventReader.Read(launcherFile).Events;
        File.WriteAllLines(launcherFile, launcher.Select(e => JsonSerializer.Serialize(e with { Data = JsonSerializer.SerializeToElement(new { command = "--inspect-ui-selection" }, Contract.Json) }, Contract.Json)));
        return m;
    }
    private static UiDefaultSample Sample(string path) => new(100, 2001, "#32770", path, [new(101, 702, "ComboBox", 0, ["Все", "Редактируемые", "Последние открытые", "Указать..."])], true);
    private static SessionManifest Seed(string dir, bool local = false)
    {
        var t = SavedFailuresTests.Source(dir); var model = t.Models[0]; var output = Path.Combine(dir, "ui"); Directory.CreateDirectory(Path.Combine(output, "_logs"));
        var m = new SessionManifest { RunDirectory = output, SourcePath = model.SourcePath, Mode = "detach", OpenAllWorksets = true, Operation = UiDefault.Operation, SavedFailures = t };
        Contract.WriteJson(Path.Combine(m.LogsDirectory, "session-1.manifest.json"), m);
        Contract.WriteJson(Path.Combine(m.LogsDirectory, "run-plan.json"), new { m.RunId, m.BuildId, m.RunDirectory, m.Operation, source = m.SourcePath, m.Mode, m.Audit, m.OpenAllWorksets, savedFailures = t });
        var id = new ProcessIdentity(2001, DateTimeOffset.UtcNow.AddMinutes(-1)); Contract.WriteJson(Path.Combine(m.LogsDirectory, "session-1.pid.json"), id);
        Contract.WriteJson(Path.Combine(m.LogsDirectory, "session-1.claim.json"), new SessionClaim(m.RunId, 1, m.BuildId, id.Pid, id.StartedUtc));
        var log = new EventWriter(m.LogsDirectory, m.RunId, "session-1", 1);
        log.Write("bootstrapValidated", "bootstrap", new { pid = id.Pid, processStart = id.StartedUtc, fileVersion = Contract.RevitVersion });
        log.Write("externalEventRaised", "scheduler", new { result = "Accepted" });
        log.Write("ready", "execute", new { pid = id.Pid, buildId = m.BuildId, versionBuild = Contract.RevitVersion, username = t.RevitUser, journalPath = Path.Combine(dir, "journal.txt") });
        log.Write("uiDefaultStarted", "ui", new { sourceRunId = t.RunId, outputPath = model.OutputPath, documentsBefore = 0, expectedUiValue = "Все", automaticResponses = false, saveOrSynchronize = false, apiOpenOptionsUsed = false, storedDefaultValueRead = false });
        var data = new { model.OutputPath, model.Length, model.Sha256 }; log.Write("uiDefaultFileBefore", "ui", data);
        log.Write("uiDefaultOpenRequested", "ui", new { command = "OpenProject", commandId = "ID_APPMENU_PROJECT_OPEN", model.OutputPath }); log.Write("uiDefaultOpenPosted", "ui", new { command = "OpenProject", commandId = "ID_APPMENU_PROJECT_OPEN" });
        log.Write("uiDefaultSample", "ui", Sample(model.OutputPath)); log.Write("uiDefaultSample", "ui", Sample(model.OutputPath));
        log.Write("uiDefaultOpening", "ui", new { pathName = model.OutputPath });
        var openedPath = local ? Path.Combine(dir, "native-created-local.rvt") : model.OutputPath;
        log.Write("uiDefaultOpened", "ui", new { pathName = openedPath, isLinked = false, status = "Succeeded" });
        log.Write("uiDefaultDocumentState", "ui", new { phase = "DocumentOpened", pathName = openedPath, linked = false, matchesOpened = true, isModified = false, isReadOnly = false });
        log.Write("externalEventRaised", "scheduler", new { result = "Accepted" });
        log.Write("uiDefaultSnapshot", "ui", new UiDefaultSnapshot(openedPath, model.OutputPath, true, false, false, false, 1, true, model.Worksets));
        log.Write("uiDefaultFileAfter", "ui", data);
        log.Write("uiDefaultSourceValidated", "ui", new { sourceRunId = t.RunId, modelsValidated = t.Models.Length });
        log.Write("uiDefaultValidation", "ui", new { issues = Array.Empty<string>(), documentLeftOpen = true });
        log.Write("uiDefaultCompleted", "ui", new { documentLeftOpen = true, storedDefaultValueRead = false });
        Write(log.PrimaryPath, EventReader.Read(log.PrimaryPath).Events.Select(e => e with { Pid = id.Pid }).ToList());
        Contract.WriteJson(Path.Combine(m.LogsDirectory, "session-1.result.json"), new SessionResult(m.RunId, 1, "uiDefaultObserved", null, null, DateTimeOffset.UtcNow.AddDays(1)));
        new EventWriter(m.LogsDirectory, m.RunId, "launcher").Write("launcherStarting", "startup", new { command = "--inspect-ui-default" });
        return m;
    }
    private static void Write(string path, List<DiagnosticEvent> es, int milliseconds = 500) => File.WriteAllLines(path, es.Select((e, i) => JsonSerializer.Serialize(e with { Sequence = i + 1, TimestampUtc = es[0].TimestampUtc.AddMilliseconds(i * milliseconds), ElapsedMs = i * milliseconds }, Contract.Json)));
    private static (string, Func<Task>) Case(string name, Action<string> run) => (name, () => { var dir = Path.Combine(Path.GetTempPath(), "RBui-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir); try { run(dir); } finally { Directory.Delete(dir, true); } return Task.CompletedTask; });
    private static void Check(bool ok, string? why = null) { if (!ok) throw new Exception("UI default: " + why); }
    private static void Throws(Action run) { try { run(); } catch (Exception ex) when (ex is IOException or InvalidDataException or InvalidOperationException or ArgumentException) { return; } throw new Exception("Expected UI proof rejection"); }
}
