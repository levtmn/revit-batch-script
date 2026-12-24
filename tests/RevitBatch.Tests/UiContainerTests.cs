using System.Text.Json;
using System.Text.Json.Nodes;
using RevitBatch.Core;

internal static partial class UiDefaultTests
{
    private static IEnumerable<(string Name, Func<Task> Run)> ContainerCases()
    {
        foreach (var kind in new[] { "owned", "virtual", "foreignExcluded", "passwordExcluded", "foreignHandle", "passwordClass", "foreignOffscreen", "tooDeep", "tooMany", "badPhase", "duplicatePhase", "longClass", "longError", "negativePid", "foreignAncestor", "excludedAncestor" })
            yield return Case("Container metadata is bounded and excludes foreign/protected content: " + kind, dir =>
            {
                var list=new UiContainerIdentity(2001,120,"ControlType.DataGrid","1","SysListView32",false,false);
                var head=list;
                if(kind=="virtual")head=head with { Handle=0 };
                if(kind.StartsWith("foreign"))head=new(999,0,"","","",true,null);
                if(kind.StartsWith("password"))head=new(2001,0,"","","",true,null);
                if(kind=="foreignHandle")head=head with { Handle=123 };
                if(kind=="passwordClass")head=head with { ClassName="forbidden" };
                if(kind=="foreignOffscreen")head=head with { Offscreen=false };
                if(kind=="longClass")head=head with { ClassName=new string('x',513) };
                if(kind=="negativePid")head=head with { Pid=-1 };
                var c=new UiContainerObservation("beforeRowName","complete",list,head,[],true,null);
                if(kind=="foreignAncestor")c=c with { Ancestors=[new(999,100,"ControlType.Window","","secret",false,false)] };
                if(kind=="excludedAncestor")c=c with { Ancestors=[new(999,0,"","","",true,null)] };
                if(kind=="tooDeep")c=c with { Ancestors=Enumerable.Repeat(list,9).ToArray() };
                if(kind=="badPhase")c=c with { Phase="unknown" };
                if(kind=="longError")c=c with { Error=new string('e',513) };
                UiContainerObservation[] checks=kind=="tooMany" ? [c,c,c] : kind=="duplicatePhase" ? [c,c] : [c];
                var good=kind is "owned" or "virtual" or "foreignExcluded" or "passwordExcluded" or "excludedAncestor";
                if(good)UiContainerMetadata.Validate(checks,2001);else Throws(()=>UiContainerMetadata.Validate(checks,2001));
                if(good)
                {
                    var json=ReportExporter.Redact(JsonSerializer.Serialize(new { checks,password="real-secret",token="real-token" },Contract.Json));
                    Check(!json.Contains("real-secret")&&!json.Contains("real-token"));var parsed=JsonNode.Parse(json)!;
                    var round=parsed["checks"]!.Deserialize<UiContainerObservation[]>(Contract.Json)!;UiContainerMetadata.Validate(round,2001);Check(round[0].Container==head);
                    var node=JsonNode.Parse(JsonSerializer.Serialize(head,Contract.Json))!.AsObject();node.Remove("contentExcluded");var rejected=false;
                    try{_=node.Deserialize<UiContainerIdentity>(Contract.Json);}catch(JsonException){rejected=true;}Check(rejected);
                }
            });
        yield return Case("Diagnostic container ancestry never substitutes native selected-file proof",dir=>
        {
            const string expected=@"C:\revittest\Run\File.rvt";var context=new UiChoiceContext("File",new(90,13001,"ComboBox",4,["Desktop","PC","ssd (C:)","revittest","Run"],"Run",true));
            var list=new UiContainerIdentity(2001,120,"ControlType.DataGrid","1","SysListView32",false,false);
            var obs=new UiContainerObservation("beforeRowName","complete",list,list with { Handle=0 },[list],true,null);
            var selection=new UiFileSelection(120,2001,"error",null,null,null,null,context,null,[],false,"native mismatch",[obs]);
            UiContainerMetadata.Validate(selection.ContainerChecks,2001);Check(UiFileSelectionProof.Resolve(selection,context,expected,2001)=="");
            var checks = new[] { obs, obs with { Phase="afterRowRead" } };
            selection = selection with { Status="complete",Name="File",ItemType="ControlType.DataItem",Selected=true,Offscreen=false,After=context,CandidateNames=["File.rvt"],DirectoryScanComplete=true,Error=null,ContainerChecks=checks };
            Check(UiFileSelectionProof.Resolve(selection,context,expected,2001)=="", "Matching ancestry cannot substitute native HWND.");
            checks = checks.Select(c=>c with { Container=list }).ToArray();selection=selection with { ContainerChecks=checks };
            Check(UiFileSelectionProof.Resolve(selection,context,expected,2001)==expected);
            selection=selection with { ContainerChecks=checks.Select(c=>c with { Ancestors=[new(999,0,"","","",true,null)] }).ToArray() };
            Check(UiFileSelectionProof.Resolve(selection,context,expected,2001)=="", "Excluded ancestry cannot certify a complete container check.");
            selection=selection with { ContainerChecks=checks.Select(c=>c with { Error="provider error" }).ToArray() };
            Check(UiFileSelectionProof.Resolve(selection,context,expected,2001)=="", "Supplemental error cannot certify a native container check.");
        });
        foreach(var kind in new[]{"valid","changed","malformed","missing","otherFile","noCancel","phase","duplicate","opened","initial"})
            yield return Case("Hash equality is independent of cancel-phase acceptance: "+kind,dir=>
            {
                var m=SeedSelection(dir);var file=Path.Combine(m.LogsDirectory,"session-1.events.jsonl");var es=EventReader.Read(file).Events;
                var i=es.FindIndex(e=>e.Type=="uiDefaultFileAfter");
                if(kind is "changed" or "malformed" or "otherFile")
                {
                    var d=JsonNode.Parse(es[i].Data.GetRawText())!;
                    if(kind=="otherFile")d["outputPath"]=Path.Combine(dir,"other.rvt");else d["sha256"]=kind=="changed" ? new string('F',64) : "bad";
                    es[i]=es[i] with { Data=JsonSerializer.SerializeToElement(d,Contract.Json) };
                }
                if(kind=="missing")es.RemoveAt(i);
                if(kind=="duplicate")es.Insert(i,es[i]);
                if(kind=="phase"){var e=es[i];es.RemoveAt(i);es.Insert(es.FindIndex(e=>e.Type=="uiSelectionCancelled"),e);}
                if(kind is "noCancel" or "opened")es.RemoveAll(e=>e.Type=="uiSelectionCancelled" || e.Type=="uiSelectionCompleted");
                if(kind=="opened")
                {
                    es.Insert(es.FindIndex(e=>e.Type=="uiDefaultFileAfter"),es[0] with { Type="uiDefaultOpening",Data=JsonSerializer.SerializeToElement(new { pathName=Path.Combine(dir,"Documents","local.rvt") },Contract.Json) });
                    Contract.WriteJson(Path.Combine(m.LogsDirectory,"session-1.result.json"),new SessionResult(m.RunId,1,"failed",null,"opened",DateTimeOffset.UtcNow));
                }
                if(kind=="initial"){var j=es.FindIndex(e=>e.Type=="uiDefaultStarted");es[j]=es[j] with { Data=JsonSerializer.SerializeToElement(new { documentsBefore=1 },Contract.Json) };}
                Write(file,es);var r=UiSelection.Review(m.RunDirectory);
                Check(r.Passed==(kind=="valid"));Check(!r.DefaultValueVerified);
                Check(r.SourceHashCompared==(kind is "valid" or "changed" or "noCancel" or "phase" or "opened"));
                Check(r.SourceHashUnchanged==(kind is "valid" or "noCancel" or "phase" or "opened"));
                Check(r.AfterHashPhaseValid==(kind is "valid" or "changed" or "malformed" or "otherFile"));
                if(kind is "noCancel" or "opened")Check(r.Issues.Any(s=>s.Contains("uiSelectionCancelled"))&&!r.Issues.Any(s=>s.Contains("Sequence contains"))&&r.SourceModelsValidated==2&&!r.CollectionCompleted);
                if(kind=="opened"){var report=File.ReadAllText(ReportExporter.Export(m.RunDirectory));Check(report.Contains("sourceHashUnchanged\":true")&&report.Contains("sourceHashCompared\":true")&&report.Contains("afterHashPhaseValid\":false")&&report.Contains("Записанные размер и SHA-256 исходного RVT до/после совпадают.")&&!report.Contains("Sequence contains no matching element"));}
            });
    }
}
