using System.Security.Cryptography;
using System.Text.Json;
using RevitBatch.Core;

internal static partial class UiDefaultTests
{
    private static IEnumerable<(string Name, Func<Task> Run)> OpenMenuCases()
    {
        foreach (var kind in new[] { "own", "excluded", "foreignFields" }) yield return Case("Menu-owner hints remain metadata only and redact foreign identity: " + kind, dir =>
        {
            var owner = kind == "own" ? new UiContainerIdentity(2001, 999, "nativeMenuOwner", "1", "AdWindows", false, false) : new(999, 0, "", "", "", true, null);
            if (kind == "foreignFields") owner = owner with { Handle = 999 };
            var o = new UiOpenMenuObservation("absent", null, null, null, null, null, null, null, null, new(11, 0, owner));
            if (kind == "foreignFields") Throws(() => UiOpenMenu.Validate(o, 2001, 100)); else UiOpenMenu.Validate(o, 2001, 100);
            Check(o.Image == null && o.Before == null);
        });
        foreach (var kind in new[] { "valid", "foreignPid", "thread", "owner", "noMenu", "class", "hidden", "noPopupFlag", "systemFlag", "far", "tooMany", "index", "longText", "submenu", "itemRect", "empty", "noAfter", "changedHandle", "changedCheck", "context", "dialogChanged", "badPng", "imageSize", "protected", "badStatus", "errorPixels", "absentMenu", "absentError", "popupProtected", "childLimit", "missingPrivacy" })
            yield return Case("Open menu requires owned stable native popup evidence: " + kind, dir =>
            {
                var (o, _) = MenuFixture(); var frame = o.Before!;
                if (kind == "foreignPid") frame = frame with { Pid = 999 };
                if (kind == "thread") frame = frame with { Thread = 999 };
                if (kind == "owner") frame = frame with { Owner = 999 };
                if (kind == "noMenu") frame = frame with { Menu = 0 };
                if (kind == "class") frame = frame with { ClassName = "Other" };
                if (kind == "hidden") frame = frame with { Visible = false };
                if (kind == "noPopupFlag") frame = frame with { GuiFlags = 4 };
                if (kind == "systemFlag") frame = frame with { GuiFlags = 0x1C };
                if (kind == "far") frame = frame with { Bounds = new(1000, 1000, 1032, 1022) };
                if (kind == "tooMany") frame = frame with { Items = Enumerable.Range(0, 33).Select(i => frame.Items[0] with { Index = i }).ToArray() };
                if (kind == "index") frame = frame with { Items = [frame.Items[0] with { Index = 5 }] };
                if (kind == "longText") frame = frame with { Items = [frame.Items[0] with { Text = new string('x', 513) }] };
                if (kind == "submenu") frame = frame with { Items = [frame.Items[0] with { SubMenu = -1 }] };
                if (kind == "itemRect") frame = frame with { Items = [frame.Items[0] with { Bounds = new(-1, 0, 32, 10) }] };
                if (kind == "empty") frame = frame with { Items = [] };
                if (kind == "popupProtected") frame = frame with { ContentAllowed = false };
                if (kind == "childLimit") frame = frame with { CheckedChildren = 65 };
                o = o with { Before = frame, After = frame };
                if (kind == "noAfter") o = o with { After = null };
                if (kind == "changedHandle") o = o with { After = frame with { Menu = 301 } };
                if (kind == "changedCheck") o = o with { After = frame with { Items = [frame.Items[0] with { State = 0 }, frame.Items[1]] } };
                if (kind == "context") o = o with { ContextAfter = o.ContextAfter! with { FileName = "Other.rvt" } };
                if (kind == "dialogChanged") o = o with { DialogAfter = o.DialogAfter! with { Dpi = 120 } };
                if (kind == "badPng") o = o with { Image = o.Image! with { Sha256 = new string('0', 64) } };
                if (kind == "imageSize") o = o with { Image = o.Image! with { Width = 31 } };
                if (kind == "protected") o = o with { DialogBefore = o.DialogBefore! with { ContentAllowed = false } };
                if (kind == "badStatus") o = o with { Status = "assumed" };
                if (kind == "errorPixels") o = o with { Status = "error", Error = "Unavailable." };
                if (kind == "absentMenu") o = o with { Status = "absent", Image = null };
                if (kind == "absentError") o = new("absent", null, null, null, null, null, null, null, "Wrong.");
                if (kind == "missingPrivacy")
                {
                    var json = JsonSerializer.Serialize(o, Contract.Json).Replace(",\"contentAllowed\":true", "");
                    var rejected = false; try { _ = JsonSerializer.Deserialize<UiOpenMenuObservation>(json, Contract.Json); } catch (JsonException) { rejected = true; }
                    Check(rejected); return;
                }
                if (kind == "valid")
                {
                    UiOpenMenu.Validate(o, 2001, 100);
                    var exported = ReportExporter.Redact(JsonSerializer.Serialize(new { menu = o, token = "secret-token", password = "secret-password" }, Contract.Json));
                    var copy = JsonDocument.Parse(exported).RootElement.GetProperty("menu").Deserialize<UiOpenMenuObservation>(Contract.Json)!;
                    UiOpenMenu.Validate(copy, 2001, 100); Check(copy.Image!.PngBase64 == o.Image!.PngBase64 && copy.Before!.Items[0].State == 8 && !exported.Contains("secret-"));
                }
                else Throws(() => UiOpenMenu.Validate(o, 2001, 100));
            });
        foreach (var kind in new[] { "valid", "wrongFile", "changedNative", "missingNative", "wrongWindow", "incomplete", "noSelection", "excluded", "otherFolder" })
            yield return Case("Popup diagnostic binds exact current selected file and controls: " + kind, dir =>
            {
                var (o, s) = MenuFixture();
                if (kind == "wrongFile") s = s with { FilePath = @"C:\Other.rvt" };
                if (kind == "changedNative") s = s with { Controls = s.Controls!.Select(c => c.ControlId == 2389 ? c with { Visible = true } : c).ToArray() };
                if (kind == "missingNative") s = s with { Controls = [] };
                if (kind == "wrongWindow") s = s with { WindowHandle = 999 };
                if (kind == "incomplete") s = s with { Complete = false };
                if (kind == "noSelection") s = s with { Accessibility = s.Accessibility! with { FileSelection = null } };
                if (kind == "excluded") s = s with { Accessibility = s.Accessibility! with { Nodes = s.Accessibility.Nodes.Select(n => n with { ContentExcluded = true }).ToArray() } };
                if (kind == "otherFolder") o = o with { ContextBefore = o.ContextBefore! with { Folder = o.ContextBefore.Folder with { CurrentText = "Other" } }, ContextAfter = o.ContextBefore! with { Folder = o.ContextBefore.Folder with { CurrentText = "Other" } } };
                var bound = false; try { bound = UiOpenMenu.Bound(o, s, @"C:\revittest\Run\File.rvt", 2001); } catch (InvalidDataException) { }
                Check(bound == (kind == "valid"));
            });
        foreach (var kind in new[] { "newRoute", "oldSelection", "oldChoice", "oldTerminal", "threeAttempts", "opening", "command", "intent" })
            yield return Case("Open menu route preserves collection facts without default acceptance: " + kind, dir =>
            {
                var m = SeedSelection(dir) with { Operation = kind == "oldSelection" ? UiSelection.Operation : kind == "oldChoice" ? UiChoice.Operation : UiOpenMenu.Operation };
                Contract.WriteJson(Path.Combine(m.LogsDirectory, "session-1.manifest.json"), m);
                Contract.WriteJson(Path.Combine(m.LogsDirectory, "run-plan.json"), new { m.RunId, m.BuildId, m.RunDirectory, m.Operation, source = m.SourcePath, m.Mode, m.Audit, m.OpenAllWorksets, savedFailures = m.SavedFailures });
                var launcherFile = Path.Combine(m.LogsDirectory, "launcher.events.jsonl"); var launcher = EventReader.Read(launcherFile).Events;
                var command = kind == "oldSelection" ? "--inspect-ui-selection" : kind is "oldChoice" or "command" ? "--inspect-workset-choice" : "--inspect-open-menu";
                File.WriteAllLines(launcherFile, launcher.Select(e => JsonSerializer.Serialize(e with { Data = JsonSerializer.SerializeToElement(new { command }, Contract.Json) }, Contract.Json)));
                var file = Path.Combine(m.LogsDirectory, "session-1.events.jsonl"); var events = EventReader.Read(file).Events; var source = events.First(e => e.Type == "uiDefaultSample"); events.RemoveAll(e => e.Type == "uiDefaultSample");
                if (m.Operation == UiOpenMenu.Operation && kind != "intent")
                {
                    var i = events.FindIndex(e => e.Type == "uiDefaultStarted"); var data = System.Text.Json.Nodes.JsonNode.Parse(events[i].Data.GetRawText())!; data["expectedUiValue"] = "menuInspection";
                    events[i] = events[i] with { Data = JsonSerializer.SerializeToElement(data, Contract.Json) };
                }
                var s = source.Data.Deserialize<UiDefaultSample>(Contract.Json)!;
                var partial = kind == "threeAttempts" ? new UiOpenMenuObservation("error", null, null, null, null, null, null, null, "Unsupported provider.") : new("absent", null, null, null, null, null, null, null, null);
                s = s with { Accessibility = new(s.WindowHandle, 2001, "complete", [], null, "dialogControls", null, null, partial) };
                var at = events.FindIndex(e => e.Type == "uiSelectionCancelled"); events.InsertRange(at, Enumerable.Range(0, kind == "threeAttempts" ? 3 : 2).Select(_ => source with { Data = JsonSerializer.SerializeToElement(s, Contract.Json) }));
                if (kind == "opening") events.Insert(at, source with { Type = "uiDefaultOpening", Data = JsonSerializer.SerializeToElement(new { pathName = m.SavedFailures!.Models[0].OutputPath }, Contract.Json) });
                Write(file, events);
                var resultPath = Path.Combine(m.LogsDirectory, "session-1.result.json"); var result = Contract.ReadJson<SessionResult>(resultPath);
                Contract.WriteJson(resultPath, result with { Outcome = kind is "oldSelection" or "oldChoice" or "oldTerminal" ? "uiSelectionInspected" : "uiOpenMenuInspected" });
                var r = UiSelection.Review(m.RunDirectory, kind == "oldChoice", kind is not ("oldSelection" or "oldChoice"));
                Check(!r.Passed && !r.DefaultValueVerified && !r.ProposedAllObserved && r.BoundMenuSamples == 0);
                if (kind is "oldSelection" or "oldChoice") Check(r.MenuProposal == null);
                else Check(r.MenuProposal is { VisibleAllObserved: false, InspectionPassed: false, DefaultValueVerified: false });
                if (kind == "newRoute") Check(r.CollectionCompleted && r.SourceHashUnchanged && r.SourceModelsValidated == 2 && !r.Issues.Any(i => i.Contains("видимого предложенного")));
                if (kind == "threeAttempts") Check(r.Issues.Any(i => i.Contains("предел двух попыток")));
                if (kind is "oldSelection" or "oldChoice") Check(r.Issues.Any(i => i.Contains("меню вне своего режима")));
                if (kind == "oldTerminal") Check(!r.CollectionCompleted);
                var text = File.ReadAllText(ReportExporter.Export(m.RunDirectory)); Check(!text.Contains(m.Token));
                if (kind == "newRoute") Check(text.Contains("ОСМОТР МЕНЮ ОТКРЫТИЯ") && text.Contains("ПРОВЕРКА ОТМЕТКИ ВСЕ В МЕНЮ") && text.Contains("\"visibleAllObserved\":false"));
            });
    }
    private static (UiOpenMenuObservation Menu, UiDefaultSample Sample) MenuFixture()
    {
        var (image, s) = VisualFixture();
        var frame = new UiMenuFrame(200, 2001, 11, 11, 100, 0x14, 300, "#32768", true, new(0, 10, 32, 32),
            [new(0, 701, 0, 8, 0, "Все", new(0, 10, 32, 21)), new(1, 702, 0, 0, 0, "Редактируемые", new(0, 21, 32, 32))], 0, true);
        var bytes = TestPng(32, 22); var png = new UiPngPayload(32, 22, bytes.Length, Convert.ToHexString(SHA256.HashData(bytes)), Convert.ToBase64String(bytes));
        var o = new UiOpenMenuObservation("complete", image.Before, image.After, image.ContextBefore, image.ContextAfter, frame, frame, png, null,
            new(11, 0x14, new(2001, 100, "nativeMenuOwner", "0", "#32770", false, false)));
        return (o, s with { Accessibility = s.Accessibility! with { DialogVisual = null, OpenMenu = o } });
    }
}
