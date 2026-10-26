using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using RevitBatch.Core;

internal static class DimensionResolutionTests
{
    private static FailureObservationContext Context=>new(DimensionResolution.Operation,"OpenAndActivateDocument",true,true,true,true,false,true);
    private static FailureResolutionInfo[] Choices=>[new("DetachElements","Удаление опорных объектов",false,false,null),new("DeleteElements","Удалить размер(ы)",true,true,null)];
    private static DialogRulesSnapshot Snapshot(string dir)=>WriteRule(dir,new(1,"dimension-test",DimensionResolution.FailureId,"DetachElements","DeleteElements",true,1));
    private static DialogRulesSnapshot WriteRule(string dir,DimensionRule rule)
    {var p=Path.Combine(dir,"rule.json");Contract.WriteJson(p,rule);return DialogRulesSnapshot.Capture(p);}
    public static IEnumerable<(string Name,Action Run)> Cases()
    {
        yield return ("Dimension rule rejects altered identity/actions/attempt limit and duplicate JSON fields",()=>WithDirectory(dir=>
        {
            var s=Snapshot(dir);var r=DimensionResolution.Parse(s);
            foreach(var bad in new[] {r with {FailureDefinitionId=Guid.NewGuid()},r with {PreferredResolution="DeleteElements"},r with {FallbackResolution="Default"},r with {MaxAttempts=2},r with {SchemaVersion=2},r with {Id=""}})
                Throws(()=>DimensionResolution.Parse(WriteRule(dir,bad)));
            File.WriteAllText(s.SourcePath,"{\"schemaVersion\":1,\"schemaVersion\":1}");Throws(()=>DimensionResolution.Parse(DialogRulesSnapshot.Capture(s.SourcePath)));
            Throws(()=>DimensionResolution.Parse(s with {Sha256="wrong"}));
        }));
        yield return ("Dimension choice prefers detach and permits deletion only after explicit unavailable detach",()=>WithDirectory(dir=>
        {
            var rule=DimensionResolution.Parse(Snapshot(dir));
            string? Select(FailureResolutionInfo[] rs)=>DimensionResolution.Select(rule,DimensionResolution.FailureId,"Error",rs);
            Check(Select(Choices)=="DeleteElements");
            Check(Select([Choices[0] with {Available=true,Permitted=true},Choices[1]])=="DetachElements");
            foreach(var rs in new[] {new[] {Choices[0] with {Available=true,Permitted=false},Choices[1]},new[] {Choices[0] with {Available=null},Choices[1]},
                new[] {Choices[0],Choices[1] with {Permitted=false}},new[] {Choices[0] with {Error="read error"},Choices[1]},new[] {Choices[1]},new[] {Choices[0],Choices[1],Choices[1]} })Check(Select(rs)==null);
            Check(DimensionResolution.Select(rule,Guid.NewGuid(),"Error",Choices)==null);
            Check(DimensionResolution.Select(rule,DimensionResolution.FailureId,"Warning",Choices)==null);
            Check(DimensionResolution.Select(rule with {Enabled=false},DimensionResolution.FailureId,"Error",Choices)==null);
        }));
        yield return ("Dimension engine excludes foreign, gap, save, old-operation and post-queue contexts",()=>WithDirectory(dir=>
        {
            var s=Snapshot(dir);var log=new EventWriter(Path.Combine(dir,"_logs"),Guid.NewGuid().ToString("N"),"session-1",1);var calls=0;
            foreach(var c in new[] {Context with {Operation=MessageInspection.Operation},Context with {Operation=BatchLocal.RulesOperation},Context with {Stage="Save"},Context with {OwnsClaim=false},
                Context with {Active=false},Context with {Executing=false},Context with {ApiInProgress=false},Context with {Finished=true},Context with {NewMainDocument=false}})
                Check(!new DimensionRuleDispatcher(s).TryApply(c,DimensionResolution.Source,DimensionResolution.FailureId,"Error",[1],Choices,true,[],"id",log,_=>calls++));
            Check(!new DimensionRuleDispatcher(s).TryApply(Context,"RSN://revit/Other.rvt",DimensionResolution.FailureId,"Error",[1],Choices,true,[],"id",log,_=>calls++));
            Check(!new DimensionRuleDispatcher(s).TryApply(Context,DimensionResolution.Source,DimensionResolution.FailureId,"Error",[1],Choices,false,[],"id",log,_=>calls++));
            Check(!new DimensionRuleDispatcher(s).TryApply(Context,DimensionResolution.Source,DimensionResolution.FailureId,"Error",[1],Choices,true,["DetachElements"],"id",log,_=>calls++));
            Check(calls==0 && !File.Exists(log.PrimaryPath));
        }));
        yield return ("Dimension intent is flushed before API, one attempt survives reordered IDs, and exceptions stay manual",()=>WithDirectory(dir=>
        {
            var log=new EventWriter(Path.Combine(dir,"_logs"),Guid.NewGuid().ToString("N"),"session-1",1);var engine=new DimensionRuleDispatcher(Snapshot(dir));var calls=0;
            Check(engine.TryApply(Context,DimensionResolution.Source,DimensionResolution.FailureId,"Error",[2,1],Choices,true,[],"id",log,resolution=>
            {Check(resolution=="DeleteElements" && EventReader.Read(log.PrimaryPath).Events.Last().Type=="dimensionActionRequested");calls++;}));
            Check(!engine.TryApply(Context,DimensionResolution.Source,DimensionResolution.FailureId,"Error",[1,2],Choices,true,[],"id",log,_=>calls++));Check(calls==1);
            Check(!engine.TryApply(Context,DimensionResolution.Source,DimensionResolution.FailureId,"Error",[3],Choices,true,[],"id2",log,_=>throw new InvalidOperationException("native rejected")));
            var last=EventReader.Read(log.PrimaryPath).Events.Last();Check(!last.Data.GetProperty("accepted").GetBoolean() && last.Data.GetProperty("exception").GetString()!.Contains("native rejected"));
        }));
        yield return ("Dimension engine leaves failed primary logging manual",()=>WithDirectory(dir=>
        {
            var blocked=Path.Combine(dir,"blocked");File.WriteAllText(blocked,"file");var log=new EventWriter(blocked,Guid.NewGuid().ToString("N"),"session-1",1,Path.Combine(dir,"fallback"));var calls=0;
            Check(!new DimensionRuleDispatcher(Snapshot(dir)).TryApply(Context,DimensionResolution.Source,DimensionResolution.FailureId,"Error",[1],Choices,true,[],"id",log,_=>calls++));Check(calls==0);
        }));
        yield return ("Dimension manifest excludes other sources, changed options, missing snapshots and old command leakage",()=>WithDirectory(dir=>
        {
            var m=Manifest(dir);m.Validate(m.Token,Contract.BuildId);
            foreach(var bad in new[] {m with {SourcePath="RSN://revit/Other.rvt"},m with {Mode="local"},m with {Audit=true},m with {OpenAllWorksets=false},m with {DimensionRules=null},m with {Operation=MessageInspection.Operation},
                m with {DialogRules=m.DimensionRules},m with {SequenceSources=[m.SourcePath]},m with {ParallelRules=true}})Throws(()=>bad.Validate(bad.Token,Contract.BuildId));
        }));
        yield return ("Dimension independent proof accepts bound fallback and removed element, exporting one diagnostic TXT",()=>WithDirectory(dir=>
        {
            Sample(dir);var r=MessageInspection.Review(dir);Check(r.Passed && r.OpenSucceeded && r.FailureMessages==1);
            var txt=File.ReadAllText(ReportExporter.Export(dir));Check(txt.Contains("Автоисправление размеров подтверждено") && txt.Contains("dimension-rule.snapshot.json") && txt.Contains("dimensionActionRequested") && !txt.Contains("Автоматическое исправление не проверялось"));
        }));
        yield return ("Dimension proof rejects wrong rule, unpermitted selection, missing pair, duplicate, stale or manual resolution",()=>
        {
            foreach(var mode in new[] {"hash","permission","selection","exception","missing","duplicate","scope","late","element","observation","manual","catalog","save","attempted","disabled","snapshot","rollback"})WithDirectory(dir=>
            {
                Sample(dir);Mutate(dir,es=>
                {
                    var request=es.FindIndex(e=>e.Type=="dimensionActionRequested");var failure=es.FindIndex(e=>e.Type=="messageInspectionFailure");
                    var result=es.FindIndex(e=>e.Type=="dimensionActionResult");var post=es.FindIndex(e=>e.Type=="dimensionPostcondition");
                    void Edit(int i,Action<JsonNode> action){var n=JsonNode.Parse(es[i].Data.GetRawText())!;action(n);es[i]=es[i] with {Data=JsonSerializer.SerializeToElement(n,Contract.Json)};}
                    if(mode=="hash")Edit(request,n=>n["rulesSha256"]="wrong");
                    if(mode=="rollback")Edit(failure,n=>n["transactionBeingCommitted"]=false);
                    if(mode=="attempted")Edit(failure,n=>n["attemptedResolutionTypes"]=new JsonArray("DeleteElements"));
                    if(mode=="disabled")Edit(es.FindIndex(e=>e.Type=="dimensionRuleLoaded"),n=>n["rule"]!["enabled"]=false);
                    if(mode=="snapshot")Contract.WriteJson(Path.Combine(dir,"_logs","dimension-rule.snapshot.json"),Snapshot(dir) with {Sha256="wrong"});
                    if(mode=="permission")Edit(failure,n=>n["resolutions"]![1]!["permitted"]=false);
                    if(mode=="selection")Edit(request,n=>n["resolution"]="DetachElements");
                    if(mode=="exception")Edit(result,n=>n["exception"]="native rejected");
                    if(mode=="missing")es.RemoveAt(result);
                    if(mode=="duplicate")es.Insert(result,es[request]);
                    if(mode=="scope")Edit(failure,n=>n["scope"]!["newMainDocument"]=false);
                    if(mode=="late"){var e=es[request];es.RemoveAt(request);es.Add(e);}
                    if(mode=="element")Edit(post,n=>n["actions"]![0]!["elements"]![0]!["exists"]=true);
                    if(mode=="observation")Edit(request,n=>n["observationId"]="other");
                    if(mode=="manual")es.Insert(result,es[failure]);
                    if(mode=="catalog")Edit(es.FindIndex(e=>e.Type=="messageInspectionCatalog"),n=>n["definitions"]![0]!["failureDefinitionId"]=Guid.NewGuid().ToString());
                    if(mode=="save")es[request]=es[request] with {Stage="Save"};
                    for(var i=0;i<es.Count;i++)es[i]=es[i] with {Sequence=i+1};
                });Check(!MessageInspection.Review(dir).Passed);
            });
        });
        yield return ("Dimension proof permits explicit linked skip only inside its own opening and rejects observer errors",()=>
        {
            foreach(var mode in new[] {"linked","unclassified","foreign","outside","readError"})WithDirectory(dir=>
            {
                Sample(dir);Mutate(dir,es=>
                {
                    var i=es.FindIndex(e=>e.Type=="apiStarting")+1;
                    es.Insert(i,es[i] with {Type=mode=="unclassified"?"inspectionObserverSkipped":mode=="readError"?"messageInspectionObserverFailed":"inspectionLinkedSkipped",Data=JsonSerializer.SerializeToElement(new {sourcePath=DimensionResolution.Source,isLinked=mode!="foreign",validDocument=true,ownedOpenContext=true},Contract.Json)});
                    if(mode=="outside"){var e=es[i];es.RemoveAt(i);es.Add(e);}
                    for(var j=0;j<es.Count;j++)es[j]=es[j] with {Sequence=j+1};
                });Check(MessageInspection.Review(dir).Passed==(mode=="linked"));
            });
        });
    }
    private static SessionManifest Manifest(string dir)=>new() {RunDirectory=dir,SourcePath=DimensionResolution.Source,Operation=DimensionResolution.Operation,Mode="detach",OpenAllWorksets=true,DimensionRules=Snapshot(dir)};
    internal static void Sample(string dir,DialogRulesSnapshot? coordination=null,int warningCycles=1)
    {
        var m=Manifest(dir);
        if (coordination!=null) m=m with {Operation=CoordinationResolution.Operation,CoordinationRules=coordination};
        var context=Context with {Operation=m.Operation};
        var logs=Path.Combine(dir,"_logs");var start=new DateTimeOffset(Process.GetCurrentProcess().StartTime.ToUniversalTime());
        Contract.WriteJson(Path.Combine(logs,"session-1.manifest.json"),m);SessionClaim.Write(m,Environment.ProcessId,start);
        Contract.WriteJson(Path.Combine(logs,"session-1.pid.json"),new ProcessIdentity(Environment.ProcessId,start));
        Contract.WriteJson(Path.Combine(logs,"run-plan.json"),new {m.RunId,m.BuildId,operation=m.Operation,source=m.SourcePath,mode=m.Mode,m.Audit,m.OpenAllWorksets,m.DimensionRules,m.CoordinationRules});
        Contract.WriteJson(Path.Combine(logs,"dimension-rule.snapshot.json"),m.DimensionRules!);
        if (coordination!=null) Contract.WriteJson(Path.Combine(logs,"coordination-rule.snapshot.json"),coordination);
        var log=new EventWriter(logs,m.RunId,"session-1",1);
        log.Write("bootstrapValidated","bootstrap",new {pid=Environment.ProcessId,processStart=start,fileVersion=Contract.RevitVersion});
        log.Write("dimensionRuleLoaded","bootstrap",new {sha256=m.DimensionRules!.Sha256,rule=DimensionResolution.Parse(m.DimensionRules)});
        if (coordination!=null) log.Write("coordinationRuleLoaded","bootstrap",new {sha256=coordination.Sha256,rule=CoordinationResolution.Parse(coordination)});
        log.Write("ready","ExternalEvent.Execute",new {versionBuild=Contract.RevitVersion,pid=Environment.ProcessId,buildId=Contract.BuildId});
        log.Write("messageInspectionCatalog","inspection",new {definitions=MessageInspection.CandidateKeys.Select((k,i)=>new FailureDefinitionInfo(k,i==0?DimensionResolution.FailureId:Guid.Parse("3d983f31-9ee3-4c3a-bed8-663b32cecec5"),i==0?"Error":"Warning","definition",i==0?"DetachElements":null,[],null)).ToArray()});
        log.Write("messageInspectionOptions","inspection",new {sourcePath=m.SourcePath,detachFromCentral="DetachAndPreserveWorksets",audit=false,openAllWorksets=true,saveAllowed=false,automaticDialogActions=false,automaticFailureActions=true,automaticCoordinationActions=coordination!=null});
        log.Write("apiStarting","OpenAndActivateDocument",new {modelIndex=1,sourcePath=m.SourcePath,outputPath=(string?)null});
        var observation=Guid.NewGuid().ToString("N");
        log.Write("messageInspectionFailure","OpenAndActivateDocument",new {observationId=observation,scope=context,modelIndex=1,sourcePath=m.SourcePath,cycle=1,severity="Error",text="dimension failure",failingElementIds=new long[] {2557354},additionalElementIds=Array.Empty<long>(),documentScope="newMainDocument",failureDefinitionId=DimensionResolution.FailureId,action="observedBeforeAction",transactionBeingCommitted=true,attemptedResolutionTypes=Array.Empty<string>(),resolutions=Choices});
        new DimensionRuleDispatcher(m.DimensionRules).TryApply(context,m.SourcePath,DimensionResolution.FailureId,"Error",[2557354],Choices,true,[],observation,log,_=>{});
        if (coordination!=null) CoordinationResolutionTests.WriteWarnings(m,log,context,warningCycles);
        log.Write("apiReturned","OpenAndActivateDocument",new {modelIndex=1,sourcePath=m.SourcePath,outputPath=(string?)null});
        log.Write("dimensionPostcondition","inspection",new {sourcePath=m.SourcePath,actions=new[] {new {resolution="DeleteElements",elements=new[] {new {id=2557354L,exists=false}}}}});
        if (coordination!=null) log.Write("coordinationPostcondition","inspection",new {sourcePath=m.SourcePath,acceptedActions=warningCycles,elements=new[] {new {id=2557099L,exists=true}},remainingWarnings=Array.Empty<object>()});
        log.Write("messageInspectionOpened","inspection",new {sourcePath=m.SourcePath,isDetached=true,isWorkshared=true,isReadOnly=false,mainDocuments=1,worksets=new[] {new {isOpen=true}}});
        log.Write("messageInspectionCompleted","finished",new {failureMessages=1+(coordination==null?0:warningCycles),saved=false});
        Contract.WriteJson(Path.Combine(logs,"session-1.result.json"),new SessionResult(m.RunId,1,coordination==null?"dimensionProbeCompleted":"coordinationProbeCompleted",null,null,DateTimeOffset.UtcNow));
        new EventWriter(logs,m.RunId,"launcher").Write("launcherStarting","startup",new {command=coordination==null?"--probe-dimension":"--probe-coordination"});
    }
    private static void Mutate(string dir,Action<List<DiagnosticEvent>> mutate)
    {var p=Path.Combine(dir,"_logs","session-1.events.jsonl");var es=EventReader.Read(p).Events;mutate(es);File.WriteAllLines(p,es.Select(e=>JsonSerializer.Serialize(e,Contract.Json)));}
    private static void WithDirectory(Action<string> action)
    {var dir=Path.Combine(Path.GetTempPath(),"RevitBatch-dimension-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(Path.Combine(dir,"_logs"));try{action(dir);}finally{Directory.Delete(dir,true);}}
    private static void Check(bool value){if(!value)throw new Exception("Dimension assertion failed.");}
    private static void Throws(Action action){try{action();}catch(InvalidDataException){return;}throw new Exception("Expected invalid data.");}
}
