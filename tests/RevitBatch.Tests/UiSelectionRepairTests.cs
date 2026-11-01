using System.Text.Json;
using RevitBatch.Core;

internal static partial class UiDefaultTests
{
    private static IEnumerable<(string Name, Func<Task> Run)> SelectionRepairCases()
    {
        foreach (var kind in new[] { "valid", "fullName", "noSelection", "offscreen", "foreign", "wrongList", "wrongType", "changedContext", "staleContext", "wrongName", "wrongFilename", "ambiguous", "incompleteScan", "directory", "missing", "error", "wrongFolder" })
            yield return Case("Selected-file hidden-extension proof: " + kind, dir =>
            {
                const string expected = @"C:\revittest\Run\File.rvt";
                var c = new UiChoiceContext("File", new(90, 13001, "ComboBox", 4, ["Desktop", "PC", "ssd (C:)", "revittest", "Run"], "Run", true));
                var selected = new UiFileSelection(120, 2001, "complete", "File", "ControlType.DataItem", true, false, c, c, ["File.rvt"], true, null);
                if (kind == "fullName") selected = selected with { Name = "File.rvt" };
                if (kind == "noSelection") selected = selected with { Selected = false };
                if (kind == "offscreen") selected = selected with { Offscreen = true };
                if (kind == "foreign") selected = selected with { Pid = 999 };
                if (kind == "wrongList") selected = selected with { ListHandle = 0 };
                if (kind == "wrongType") selected = selected with { ItemType = "ControlType.Edit" };
                if (kind == "changedContext") selected = selected with { After = c with { FileName = "Other" } };
                if (kind == "staleContext") c = c with { FileName = "Other" };
                if (kind == "wrongName") selected = selected with { Name = "File.rte" };
                if (kind == "wrongFilename") { c = c with { FileName = "Other" }; selected = selected with { Before = c, After = c }; }
                if (kind == "ambiguous") selected = selected with { CandidateNames = ["File.rvt", "File.rte"] };
                if (kind == "incompleteScan") selected = selected with { DirectoryScanComplete = false };
                if (kind == "directory") selected = selected with { CandidateNames = ["[non-file]File"] };
                if (kind == "missing") selected = selected with { CandidateNames = [] };
                if (kind == "error") selected = selected with { Error = "provider failed" };
                if (kind == "wrongFolder") { c = c with { Folder = c.Folder with { CurrentText = "Other" } }; selected = selected with { Before = c, After = c }; }
                Check((UiFileSelectionProof.Resolve(selected, c, expected, 2001) == expected) == (kind is "valid" or "fullName"), kind);
            });
        foreach (var kind in new[] { "unique", "template", "folder", "shortcut", "otherExtension", "tooMany", "wrongName" })
            yield return Case("Selected-file disk candidates reject ambiguity: " + kind, dir =>
            {
                File.WriteAllText(Path.Combine(dir, "File.rvt"), "test");
                if (kind == "template") File.WriteAllText(Path.Combine(dir, "File.rte"), "template");
                if (kind == "shortcut") File.WriteAllText(Path.Combine(dir, "File.rvt.lnk"), "shortcut");
                if (kind == "otherExtension") File.WriteAllText(Path.Combine(dir, "File.txt"), "other");
                if (kind == "folder") Directory.CreateDirectory(Path.Combine(dir, "File"));
                if (kind == "tooMany") for (var i = 0; i < 513; i++) File.WriteAllText(Path.Combine(dir, "other" + i), "");
                var names = UiFileSelectionProof.Candidates(dir, kind == "wrongName" ? "Other" : kind == "shortcut" ? "File.rvt" : "File", out var complete);
                Check(complete == (kind != "tooMany"));
                if (kind == "unique") Check(names.SequenceEqual(["File.rvt"]));
                if (kind is "template" or "folder" or "shortcut" or "otherExtension") Check(names.Length == 2);
                if (kind == "wrongName") Check(names.Length == 0);
            });
        yield return Case("Selected-file disk enumeration honors cancellation", dir =>
        {
            File.WriteAllText(Path.Combine(dir, "File.rvt"), "test"); using var stop = new CancellationTokenSource(); stop.Cancel();
            var rejected = false; try { _ = UiFileSelectionProof.Candidates(dir, "File", out _, stop.Token); } catch (OperationCanceledException) { rejected = true; }
            Check(rejected);
        });
        foreach (var kind in new[] { "valid", "hidden", "foreignList", "wrongParent", "missingNode", "pending", "wrongWindow", "excluded" })
            yield return Case("Selected-file proof binds native and UIA list: " + kind, dir =>
            {
                const string expected = @"C:\revittest\Run\File.rvt";
                var c = new UiChoiceContext("File", new(90, 13001, "ComboBox", 4, ["Desktop", "PC", "ssd (C:)", "revittest", "Run"], "Run", true));
                var selected = new UiFileSelection(120, 2001, "complete", "File", "ControlType.DataItem", true, false, c, c, ["File.rvt"], true, null);
                UiAccessibleNode[] nodes = [new(0,-1,2001,100,"ControlType.Window","","#32770","",null,null,false,false), new(1,0,2001,110,"ControlType.Pane","","SHELLDLL_DefView","",null,null,false,false), new(2,1,2001,120,"ControlType.DataGrid","1","SysListView32","",null,null,false,false)];
                UiNativeControl[] controls = [new(110,100,2001,0,"SHELLDLL_DefView",true,true,""),new(120,110,2001,1,"SysListView32",true,true,"")];
                var a = new UiAccessibleSnapshot(100,2001,"complete",nodes,null,"dialogControls",selected);
                if (kind == "hidden") controls[1] = controls[1] with { Visible = false };
                if (kind == "foreignList") controls[1] = controls[1] with { Pid = 999 };
                if (kind == "wrongParent") controls[0] = controls[0] with { ClassName = "other" };
                if (kind == "missingNode") a = a with { Nodes = nodes.Take(2).ToArray() };
                if (kind == "pending") a = a with { Status = "pending" };
                if (kind == "wrongWindow") a = a with { WindowHandle = 999 };
                if (kind == "excluded") { nodes[2] = nodes[2] with { ContentExcluded = true }; }
                var sample = new UiDefaultSample(100,2001,"#32770",expected,[c.Folder],true,controls,a,"revitFilename13006.edit1001+selectedFile",c.FileName);
                Check((UiFileSelectionProof.FromSample(sample, expected, 2001) == expected) == (kind == "valid"));
                var roundTrip = JsonSerializer.Deserialize<UiDefaultSample>(ReportExporter.Redact(JsonSerializer.Serialize(sample,Contract.Json)),Contract.Json)!;
                Check(roundTrip.Accessibility!.FileSelection!.Before!.FileName == "File");
            });
        yield return Case("Field32-shaped hidden catalog and collision retain facts but never proposal acceptance", dir =>
        {
            var m = SeedSelection(dir) with { Operation = UiChoice.Operation }; Contract.WriteJson(Path.Combine(m.LogsDirectory,"session-1.manifest.json"),m);
            Contract.WriteJson(Path.Combine(m.LogsDirectory,"run-plan.json"),new { m.RunId,m.BuildId,m.RunDirectory,m.Operation,source=m.SourcePath,m.Mode,m.Audit,m.OpenAllWorksets,savedFailures=m.SavedFailures });
            var lf=Path.Combine(m.LogsDirectory,"launcher.events.jsonl"); var ls=EventReader.Read(lf).Events; Write(lf,ls.Select(e=>e with { Data=JsonSerializer.SerializeToElement(new { command="--inspect-workset-choice" },Contract.Json) }).ToList());
            var file=Path.Combine(m.LogsDirectory,"session-1.events.jsonl");var es=EventReader.Read(file).Events;
            for(var i=0;i<es.Count;i++) if(es[i].Type=="uiDefaultSample")
            {
                var sample=es[i].Data.Deserialize<UiDefaultSample>(Contract.Json)!;var c=new UiComboState(101,2389,"ComboBox",-1,["Все","Редактируемые","Последний просмотренный","Задать..."],"",false);
                es[i]=es[i] with { Data=JsonSerializer.SerializeToElement(sample with { Combos=[c],Controls=[new(101,100,2001,2389,"ComboBox",false,true,"")] },Contract.Json) };
            }
            es.Insert(es.FindIndex(e=>e.Type=="uiSelectionCancelled"),es[0] with { Type="uiDefaultDialog",Data=JsonSerializer.SerializeToElement(new { dialogId="TaskDialog_File_Name_In_Use",action="manual" },Contract.Json) });
            Write(file,es);var r=UiSelection.Review(m.RunDirectory,true);
            Check(!r.Passed && !r.ProposedAllObserved && r.ProposedAllSamples==0 && r.TargetSamples==2 && r.StableTargetObserved && r.SourceHashUnchanged && r.SourceModelsValidated==2 && r.DocumentsAfter==0 && r.CollectionCompleted);
            var report=File.ReadAllText(ReportExporter.Export(m.RunDirectory));Check(report.Contains("sourceHashUnchanged\":true") && report.Contains("proposedAllSamples\":0") && report.Contains("TaskDialog_File_Name_In_Use"));
        });
        foreach (var kind in new[] { "dialog", "unknown", "hash", "initial", "command", "result", "phase" })
            yield return Case("Selection partial review preserves bound facts without passing: " + kind, dir =>
            {
                var m = SeedSelection(dir); var file = Path.Combine(m.LogsDirectory,"session-1.events.jsonl"); var es = EventReader.Read(file).Events;
                if (kind is "dialog" or "unknown") es.Insert(es.FindIndex(e=>e.Type=="uiSelectionCancelled"),es[0] with { Type = kind=="dialog" ? "uiDefaultDialog" : "invented", Data=JsonSerializer.SerializeToElement(new { dialogId="TaskDialog_File_Name_In_Use",action="manual" },Contract.Json) });
                if (kind == "hash") { var i=es.FindIndex(e=>e.Type=="uiDefaultFileAfter"); es[i]=es[i] with { Data=JsonSerializer.SerializeToElement(new { outputPath=m.SavedFailures!.Models[0].OutputPath,length=1,sha256="bad" },Contract.Json) }; }
                if (kind == "initial") { var i=es.FindIndex(e=>e.Type=="uiDefaultStarted"); es[i]=es[i] with { Data=JsonSerializer.SerializeToElement(new { documentsBefore=1 },Contract.Json) }; }
                if (kind == "command") { var f=Path.Combine(m.LogsDirectory,"launcher.events.jsonl"); var l=EventReader.Read(f).Events; Write(f,l.Select(e=>e with { Data=JsonSerializer.SerializeToElement(new { command="--inspect-workset-choice" },Contract.Json) }).ToList()); }
                if (kind == "result") Contract.WriteJson(Path.Combine(m.LogsDirectory,"session-1.result.json"),new SessionResult(m.RunId,1,"wrong",null,null,DateTimeOffset.UtcNow.AddDays(1)));
                if (kind == "phase") { var i=es.FindIndex(e=>e.Type=="uiDefaultFileAfter"); var e=es[i]; es.RemoveAt(i);es.Insert(es.FindIndex(e=>e.Type=="uiSelectionCancelled"),e); }
                Write(file,es);var r=UiSelection.Review(m.RunDirectory);Check(!r.Passed && !r.DefaultValueVerified);
                if (kind is "dialog" or "unknown" or "result") Check(r.TargetSamples==2 && r.SourceHashUnchanged && r.SourceModelsValidated==2 && r.StableTargetObserved);
                if (kind=="dialog") Check(r.CollectionCompleted && r.DocumentsAfter==0 && r.Issues.Any(s=>s.Contains("TaskDialog_File_Name_In_Use")));
                if (kind=="hash") Check(!r.SourceHashUnchanged && !r.SourceHashCompared);
                if (kind=="phase") Check(r.SourceHashUnchanged && r.SourceHashCompared && !r.AfterHashPhaseValid);
                if (kind is "initial" or "command") Check(r.TargetSamples==0 && !r.SourceHashUnchanged);
                if (kind=="dialog") { var text=File.ReadAllText(ReportExporter.Export(m.RunDirectory));Check(text.Contains("sourceHashUnchanged\":true") && text.Contains("targetSamples\":2")); }
            });
    }
}
