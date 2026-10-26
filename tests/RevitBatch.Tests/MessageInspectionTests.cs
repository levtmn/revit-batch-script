using System.Diagnostics;
using System.Text.Json;
using RevitBatch.Core;

internal static class MessageInspectionTests
{
    public static IEnumerable<(string Name,Action Run)> Cases()
    {
        yield return ("Inspection manifest is detached/manual/no-save with fixed loading",()=>WithDirectory(dir=>
        {
            var m=Manifest(dir);m.Validate(m.Token,Contract.BuildId);
            foreach(var bad in new[] { m with { Mode="local" },m with { Audit=true },m with { OpenAllWorksets=false },
                m with { SequenceSources=[m.SourcePath] },m with { SequenceSources=null! },m with { SaveFailureModelIndex=1 },
                m with { ParallelRules=true },m with { RuleRemovalSource=new DialogRulesSnapshot("x","x","x") } })
                Throws(()=>bad.Validate(bad.Token,Contract.BuildId));
        }));
        yield return ("Failure inventory excludes foreign document and callback gaps",()=>
        {
            var good=new FailureObservationContext(MessageInspection.Operation,"OpenAndActivateDocument",true,true,true,true,false,true);
            Check(good.MayObserve);
            foreach(var c in new[] { good with { Operation="probe" },good with { Stage="Save" },good with { OwnsClaim=false },
                good with { Active=false },good with { Executing=false },good with { ApiInProgress=false },good with { Finished=true },good with { NewMainDocument=false } })Check(!c.MayObserve);
        });
        yield return ("Catalog-only inspection cannot claim observed warning candidates",()=>WithDirectory(dir=>
        {
            Sample(dir,false);var r=MessageInspection.Review(dir);
            Check(r.Passed && r.OpenSucceeded && r.FailureMessages==0 && r.ObservedCandidates.Length==0);
            var txt=File.ReadAllText(ReportExporter.Export(dir));Check(txt.Contains("ПРОВЕРКА ИССЛЕДОВАНИЯ СООБЩЕНИЙ") && txt.Contains("Автоматическое исправление не проверялось") && txt.Contains("session-1.claim.json"));
        }));
        yield return ("Observed failure binds exact candidate GUID and manual metadata",()=>WithDirectory(dir=>
        {
            Sample(dir,true);var r=MessageInspection.Review(dir);Check(r.Passed && r.FailureMessages==1 && r.ObservedCandidates.SequenceEqual(new[] {"DimensionReferencesInvalid"}));
        }));
        yield return ("Unclassified skipped callbacks preserve verified opening and captured failures",()=>WithDirectory(dir=>
        {
            Sample(dir,true);
            MutateEvents(dir,es=>
            {
                es.Insert(5,es[4] with {Type="inspectionObserverSkipped",Stage="inspection",Data=JsonSerializer.SerializeToElement(new {reason="Failure вне собственного текущего открытия; действие не выполнялось."},Contract.Json)});
                for(var i=0;i<es.Count;i++)es[i]=es[i] with {Sequence=i+1};
            });
            var r=MessageInspection.Review(dir);
            Check(!r.Passed && r.OpenSucceeded && r.FailureMessages==1 && r.ObservedCandidates.SequenceEqual(new[] {"DimensionReferencesInvalid"}));
            Check(r.Issues.Length==1 && r.Issues[0].Contains("Пропущено наблюдений FailuresProcessing: 1"));
        }));
        yield return ("Inspection refuses save/auto-response/observer-failure evidence",()=>
        {
            foreach(var kind in new[] { "dialogActionRequested","dialogActionResult","modelVerified","messageInspectionObserverFailed","inspectionObserverSkipped","messageInspectionFailed" })
                WithDirectory(dir=> { Sample(dir,true);MutateEvents(dir,es=>es[6]=es[6] with { Type=kind });Check(!MessageInspection.Review(dir).Passed); });
            WithDirectory(dir=> { Sample(dir,true);MutateEvents(dir,es=>es[4]=es[4] with { Stage="SaveAs" });Check(!MessageInspection.Review(dir).Passed); });
        });
        yield return ("Inspection refuses foreign/stale/missing or corrupt native bindings",()=>
        {
            foreach(var field in new[] {"pid","run","build","sequence","primary","fileVersion","truncated"}) WithDirectory(dir=>
            {
                Sample(dir,true);
                MutateEvents(dir,es=>
                {
                    es[6]=field switch {"pid"=>es[6] with {Pid=99999},"run"=>es[6] with {RunId=Guid.NewGuid().ToString("N")},
                        "build"=>es[6] with {BuildId="other"},"sequence"=>es[6] with {Sequence=999},"primary"=>es[6] with {LogWriteError="denied"},_=>es[6]};
                    if(field=="fileVersion")es[0]=es[0] with {Data=JsonSerializer.SerializeToElement(new {pid=Environment.ProcessId,processStart=Process.GetCurrentProcess().StartTime.ToUniversalTime(),fileVersion="25.0"},Contract.Json)};
                    if(field=="truncated")es.RemoveAt(es.Count-1);
                });Check(!MessageInspection.Review(dir).Passed);
            });
        });
        yield return ("Inspection refuses unknown scope, late failure and permission read errors",()=>
        {
            foreach(var change in new[] {"scope","source","action","resolution","late","incomplete"})WithDirectory(dir=>
            {
                Sample(dir,true);MutateEvents(dir,es=>
                {
                    var node=System.Text.Json.Nodes.JsonNode.Parse(es[5].Data.GetRawText())!;
                    if(change=="scope")node["documentScope"]="linkedDocument";
                    if(change=="source")node["sourcePath"]="RSN://revit/other.rvt";
                    if(change=="action")node["action"]="deleteWarning";
                    if(change=="resolution")node["resolutions"]![0]!["error"]="unavailable";
                    if(change=="incomplete")node["severity"]=null;
                    es[5]=es[5] with {Data=JsonSerializer.SerializeToElement(node,Contract.Json)};
                    if(change=="late") { (es[5],es[7])=(es[7],es[5]); for(var i=0;i<es.Count;i++)es[i]=es[i] with {Sequence=i+1}; }
                });Check(!MessageInspection.Review(dir).Passed);
            });
        });
        yield return ("Inspection refuses a mismatched plan, claim, retained model or result",()=>
        {
            foreach(var f in new[] {"plan","claim","opened","result"})WithDirectory(dir=>
            {
                Sample(dir,true);var logs=Path.Combine(dir,"_logs");
                if(f=="plan") {var n=Contract.ReadJson<System.Text.Json.Nodes.JsonObject>(Path.Combine(logs,"run-plan.json"));n["operation"]="probe";Contract.WriteJson(Path.Combine(logs,"run-plan.json"),n);}
                if(f=="claim") {var n=Contract.ReadJson<SessionClaim>(Path.Combine(logs,"session-1.claim.json"));Contract.WriteJson(Path.Combine(logs,"session-1.claim.json"),n with {Pid=99999});}
                if(f=="result") {var n=Contract.ReadJson<SessionResult>(Path.Combine(logs,"session-1.result.json"));Contract.WriteJson(Path.Combine(logs,"session-1.result.json"),n with {Outcome="savedVerified",OutputPath="unexpected.rvt"});}
                if(f=="opened")MutateEvents(dir,es=> {var n=System.Text.Json.Nodes.JsonNode.Parse(es[7].Data.GetRawText())!;n["isDetached"]=false;es[7]=es[7] with {Data=JsonSerializer.SerializeToElement(n,Contract.Json)};});
                Check(!MessageInspection.Review(dir).Passed);
            });
        });
    }
    private static SessionManifest Manifest(string directory)=>new() {RunDirectory=directory,SourcePath="RSN://revit/Test/Test_S2_R25.rvt",Operation=MessageInspection.Operation,Mode="detach",OpenAllWorksets=true};
    private static void Sample(string dir,bool failure)
    {
        var logs=Path.Combine(dir,"_logs");var m=Manifest(dir);var start=new DateTimeOffset(Process.GetCurrentProcess().StartTime.ToUniversalTime());
        Contract.WriteJson(Path.Combine(logs,"session-1.manifest.json"),m);SessionClaim.Write(m,Environment.ProcessId,start);
        Contract.WriteJson(Path.Combine(logs,"session-1.pid.json"),new ProcessIdentity(Environment.ProcessId,start));
        Contract.WriteJson(Path.Combine(logs,"run-plan.json"),new {m.RunId,m.BuildId,operation=m.Operation,source=m.SourcePath,mode="detach",audit=false,openAllWorksets=true});
        var log=new EventWriter(logs,m.RunId,"session-1",1);
        var ids=new[] {Guid.Parse("f1796ab2-1d01-4016-865e-238807ec45fe"),Guid.Parse("9a154cc7-d00f-4e24-9ba5-b327249839a8")};
        log.Write("bootstrapValidated","bootstrap",new {pid=Environment.ProcessId,processStart=start,fileVersion=Contract.RevitVersion});
        log.Write("ready","ExternalEvent.Execute",new {versionBuild=Contract.RevitVersion,pid=Environment.ProcessId,buildId=Contract.BuildId});
        log.Write("messageInspectionCatalog","inspection",new {definitions=MessageInspection.CandidateKeys.Select((k,i)=>new FailureDefinitionInfo(k,ids[i],"Error","test definition","DetachElements",[],null)).ToArray()});
        log.Write("messageInspectionOptions","inspection",new {sourcePath=m.SourcePath,detachFromCentral="DetachAndPreserveWorksets",audit=false,openAllWorksets=true,saveAllowed=false,automaticDialogActions=false});
        log.Write("apiStarting","OpenAndActivateDocument",new {modelIndex=1,sourcePath=m.SourcePath,outputPath=(string?)null});
        if(failure)log.Write("messageInspectionFailure","OpenAndActivateDocument",new {modelIndex=1,sourcePath=m.SourcePath,cycle=1,severity="Error",text="test failure",failingElementIds=new long[] {123},additionalElementIds=Array.Empty<long>(),documentScope="newMainDocument",failureDefinitionId=ids[0],action="manual",resolutions=new[] {new FailureResolutionInfo("DetachElements","test resolution",true,true,null)}});
        log.Write("apiReturned","OpenAndActivateDocument",new {modelIndex=1,sourcePath=m.SourcePath,outputPath=(string?)null});
        log.Write("messageInspectionOpened","inspection",new {sourcePath=m.SourcePath,isDetached=true,isWorkshared=true,mainDocuments=1,worksets=new[] {new {isOpen=true}}});
        log.Write("messageInspectionCompleted","finished",new {failureMessages=failure?1:0,saved=false});
        Contract.WriteJson(Path.Combine(logs,"session-1.result.json"),new SessionResult(m.RunId,1,"messagesInspected",null,null,DateTimeOffset.UtcNow));
        var launcher=new EventWriter(logs,m.RunId,"launcher");launcher.Write("launcherStarting","startup",new {command="--inspect-messages"});
    }
    private static void MutateEvents(string dir,Action<List<DiagnosticEvent>> mutate)
    {
        var p=Path.Combine(dir,"_logs","session-1.events.jsonl");var es=EventReader.Read(p).Events;mutate(es);
        File.WriteAllLines(p,es.Select(e=>JsonSerializer.Serialize(e,Contract.Json)));
    }
    private static void WithDirectory(Action<string> action)
    {
        var dir=Path.Combine(Path.GetTempPath(),"RevitBatch-inspection-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(Path.Combine(dir,"_logs"));
        try {action(dir);} finally {Directory.Delete(dir,true);}
    }
    private static void Check(bool value) {if(!value)throw new Exception("Inspection assertion failed.");}
    private static void Throws(Action action) {try {action();}catch(InvalidDataException){return;}throw new Exception("Expected invalid manifest.");}
}
