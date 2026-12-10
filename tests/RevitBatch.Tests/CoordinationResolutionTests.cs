using System.Text.Json;
using System.Text.Json.Nodes;
using RevitBatch.Core;

internal static class CoordinationResolutionTests
{
    private static FailureObservationContext Context=>new(CoordinationResolution.Operation,"OpenAndActivateDocument",true,true,true,true,false,true);
    private static DialogRulesSnapshot Snapshot(string dir,CoordinationRule? rule=null)
    {
        var p=Path.Combine(dir,"coord-rule.json");Contract.WriteJson(p,rule??new CoordinationRule(1,"coordination-test",CoordinationResolution.FailureId,"deleteWarning",true,2));
        return DialogRulesSnapshot.Capture(p);
    }
    private static bool Apply(CoordinationRuleDispatcher engine,EventWriter log,int cycle,Func<CoordinationDeleteCheck> action,long[]? ids=null)=>
        engine.TryApply(Context,DimensionResolution.Source,CoordinationResolution.FailureId,"Warning",ids??[2557099],false,[],true,[],cycle,Guid.NewGuid().ToString("N"),log,action);
    public static IEnumerable<(string Name,Action Run)> Cases()
    {
        yield return ("Coordination parser binds exact warning/action/limit and rejects duplicates, missing fields or damaged snapshot",()=>WithDirectory(dir=>
        {
            var s=Snapshot(dir);var r=CoordinationResolution.Parse(s);
            foreach(var bad in new[] {r with {SchemaVersion=2},r with {Id=""},r with {FailureDefinitionId=DimensionResolution.FailureId},r with {Action="deleteElements"},r with {MaxAttempts=1},r with {MaxAttempts=3}})
                Throws(()=>CoordinationResolution.Parse(Snapshot(dir,bad)));
            File.WriteAllText(s.SourcePath,"{\"schemaVersion\":1,\"schemaVersion\":1}");Throws(()=>CoordinationResolution.Parse(DialogRulesSnapshot.Capture(s.SourcePath)));
            Throws(()=>CoordinationResolution.Parse(s with {Sha256="wrong"}));
        }));
        yield return ("Coordination warning action excludes foreign, linked, gap, old routes, errors, unknown metadata and rollback",()=>WithDirectory(dir=>
        {
            var rule=CoordinationResolution.Parse(Snapshot(dir));
            bool Allowed(FailureObservationContext c)=>CoordinationResolution.MayApply(rule,c,DimensionResolution.Source,CoordinationResolution.FailureId,"Warning",[1],false,[],true,[],1);
            Check(Allowed(Context));
            foreach(var c in new[] {Context with {Operation=DimensionResolution.Operation},Context with {Operation=MessageInspection.Operation},Context with {Operation=BatchLocal.RulesOperation},Context with {Stage="Save"},
                Context with {OwnsClaim=false},Context with {Active=false},Context with {Executing=false},Context with {ApiInProgress=false},Context with {Finished=true},Context with {NewMainDocument=false}})Check(!Allowed(c));
            foreach(var mode in new[] {"source","guid","error","empty","hasResolution","metadata","rollback","nativeAttempt","cycle","disabled","negativeId","duplicateId"})
                Check(!CoordinationResolution.MayApply(mode=="disabled"?rule with {Enabled=false}:rule,Context,mode=="source"?"RSN://revit/Other.rvt":DimensionResolution.Source,
                    mode=="guid"?DimensionResolution.FailureId:CoordinationResolution.FailureId,mode=="error"?"Error":"Warning",mode=="empty"?[]:mode=="negativeId"?[-1]:mode=="duplicateId"?[1,1]:[1],mode=="hasResolution",
                    mode=="metadata"?[new FailureResolutionInfo("Default",null,null,null,"failed")]:[],mode!="rollback",mode=="nativeAttempt"?["Default"]:[],mode=="cycle"?0:1));
        }));
        yield return ("Coordination primary intent precedes deletion; two cycles preserve Continue and dimension ProceedWithCommit",()=>WithDirectory(dir=>
        {
            var log=Log(dir);var engine=new CoordinationRuleDispatcher(Snapshot(dir));var calls=0;
            foreach(var cycle in new[] {5,6}) Check(Apply(engine,log,cycle,()=>
            {
                Check(EventReader.Read(log.PrimaryPath).Events.Last().Type=="coordinationActionRequested");calls++;
                var state=cycle==5?"ProceedWithCommit":"Continue";return new(true,state,state);
            }));
            Check(!Apply(engine,log,7,()=>{calls++;return new(true,"Continue","Continue");}));Check(calls==2);
            Check(EventReader.Read(log.PrimaryPath).Events.Last().Type=="coordinationActionBlocked");
            var same=new CoordinationRuleDispatcher(Snapshot(dir));Check(Apply(same,log,8,()=>new(true,"Continue","Continue"),[2,1]));
            Check(!Apply(same,log,8,()=>throw new Exception("duplicate callback"),[1,2]));
        }));
        yield return ("Coordination and dimension handlers preserve recommit in either callback message order",()=>WithDirectory(dir=>
        {
            var path=Path.Combine(dir,"dimension-integration.json");Contract.WriteJson(path,new DimensionRule(1,"dimension-integration",DimensionResolution.FailureId,"DetachElements","DeleteElements",true,1));
            foreach(var warningFirst in new[] {true,false})
            {
                var state="Continue";var log=Log(dir,warningFirst?"warning-first":"dimension-first");
                var dimension=new DimensionRuleDispatcher(DialogRulesSnapshot.Capture(path));var coordination=new CoordinationRuleDispatcher(Snapshot(dir));
                void Dimension()=>Check(dimension.TryApply(Context,DimensionResolution.Source,DimensionResolution.FailureId,"Error",[2557354],
                    [new("DetachElements","detach",false,false,null),new("DeleteElements","delete",true,true,null)],true,[],Guid.NewGuid().ToString("N"),log,_=>state="ProceedWithCommit"));
                void Warning()=>Check(Apply(coordination,log,1,()=>new(true,state,state)));
                if(warningFirst){Warning();Dimension();}else{Dimension();Warning();}
                Check(state=="ProceedWithCommit");
                var result=EventReader.Read(log.PrimaryPath).Events.Single(e=>e.Type=="coordinationActionResult");
                Check(result.Data.GetProperty("processingResultBefore").GetString()==(warningFirst?"Continue":"ProceedWithCommit"));
            }
        }));
        yield return ("Coordination missing primary intent and disabled rule never call API; frozen bytes survive source edits",()=>WithDirectory(dir=>
        {
            var s=Snapshot(dir);var engine=new CoordinationRuleDispatcher(s);var calls=0;
            var blocked=Path.Combine(dir,"blocked");File.WriteAllText(blocked,"file");var log=new EventWriter(blocked,Guid.NewGuid().ToString("N"),"session-1",1,Path.Combine(dir,"fallback"));
            Check(!Apply(engine,log,1,()=>{calls++;return new(true,"Continue","Continue");}));Check(calls==0);
            var disabled=Snapshot(dir,CoordinationResolution.Parse(s) with {Enabled=false});
            Check(!Apply(new CoordinationRuleDispatcher(disabled),Log(dir),1,()=>{calls++;return new(true,"Continue","Continue");}));Check(calls==0);
            Check(Apply(new CoordinationRuleDispatcher(s),Log(dir),1,()=>new(true,"Continue","Continue")));
        }));
        yield return ("Coordination rejected deletion, exception and changed processing result cannot claim success",()=>WithDirectory(dir=>
        {
            foreach(var mode in new[] {"present","exception","resetCommit","rollback"})
            {
                var log=Log(dir,mode);var engine=new CoordinationRuleDispatcher(Snapshot(dir));
                Check(!Apply(engine,log,1,()=>mode switch {"present"=>new(false,"Continue","Continue"),"resetCommit"=>new(true,"ProceedWithCommit","Continue"),"rollback"=>new(true,"ProceedWithRollBack","ProceedWithRollBack"),_=>throw new InvalidOperationException("native rejected")}));
                Check(!EventReader.Read(log.PrimaryPath).Events.Last().Data.GetProperty("accepted").GetBoolean());
            }
        }));
        yield return ("Coordination manifest requires both bound rules and excludes old modes and scope stripping",()=>WithDirectory(dir=>
        {
            Sample(dir);var m=Contract.ReadJson<SessionManifest>(Path.Combine(dir,"_logs","session-1.manifest.json"));m.Validate(m.Token,Contract.BuildId);
            foreach(var bad in new[] {m with {CoordinationRules=null},m with {DimensionRules=null},m with {Operation=DimensionResolution.Operation},m with {Operation=MessageInspection.Operation},m with {Mode="local"},
                m with {Audit=true},m with {OpenAllWorksets=false},m with {SequenceSources=[m.SourcePath]},m with {DialogRules=m.DimensionRules},m with {SourcePath="RSN://revit/Other.rvt"}})Throws(()=>bad.Validate(bad.Token,Contract.BuildId));
        }));
        yield return ("Coordination one-cycle and regenerated two-cycle evidence proves both actions and retained link in one TXT",()=>
        {
            foreach(var cycles in new[] {1,2})WithDirectory(dir=>
            {
                Sample(dir,cycles);var r=MessageInspection.Review(dir);Check(r.Passed && r.FailureMessages==cycles+1);
                var txt=File.ReadAllText(ReportExporter.Export(dir));Check(txt.Contains("Размеры и предупреждение координаций обработаны") && txt.Contains("coordination-rule.snapshot.json") && txt.Contains("coordinationPostcondition"));
            });
        });
        yield return ("Coordination proof rejects forged action, damaged binding, late scope, repeated cycle, changed commit and link loss",()=>
        {
            foreach(var mode in new[] {"hash","id","severity","scope","source","metadata","hasResolution","rollback","nativeAttempt","cycle","attempt","action","observation","late","missing","present","exception","resetCommit","link","manual","catalog","snapshot","unknown","loaded","primary","reverseCycles","catalogSeverity"})WithDirectory(dir=>
            {
                Sample(dir,2);Mutate(dir,es=>
                {
                    var a=es.FindIndex(e=>e.Type=="coordinationActionRequested");var f=es.FindIndex(e=>e.Type=="messageInspectionFailure" && e.Data.GetProperty("failureDefinitionId").GetGuid()==CoordinationResolution.FailureId);
                    var r=es.FindIndex(e=>e.Type=="coordinationActionResult");var post=es.FindIndex(e=>e.Type=="coordinationPostcondition");
                    void Edit(int i,Action<JsonNode> edit){var n=JsonNode.Parse(es[i].Data.GetRawText())!;edit(n);es[i]=es[i] with {Data=JsonSerializer.SerializeToElement(n,Contract.Json)};}
                    if(mode=="hash")Edit(a,n=>n["rulesSha256"]="wrong");
                    if(mode=="id")Edit(a,n=>n["failureDefinitionId"]=Guid.NewGuid().ToString());
                    if(mode=="severity")Edit(f,n=>n["severity"]="Error");
                    if(mode=="scope")Edit(f,n=>n["scope"]!["newMainDocument"]=false);
                    if(mode=="source")Edit(a,n=>n["sourcePath"]="RSN://revit/Other.rvt");
                    if(mode=="metadata")Edit(f,n=>n["resolutions"]=new JsonArray(JsonSerializer.SerializeToNode(new FailureResolutionInfo("Default",null,null,null,"read error"),Contract.Json)));
                    if(mode=="hasResolution")Edit(f,n=>n["hasResolutions"]=true);
                    if(mode=="rollback")Edit(f,n=>n["transactionBeingCommitted"]=false);
                    if(mode=="nativeAttempt")Edit(f,n=>n["attemptedResolutionTypes"]=new JsonArray("Default"));
                    if(mode=="cycle")Edit(es.FindLastIndex(e=>e.Type=="messageInspectionFailure"),n=>n["cycle"]=1);
                    if(mode=="attempt")Edit(a,n=>n["attempt"]=3);
                    if(mode=="action")Edit(a,n=>n["action"]="deleteElements");
                    if(mode=="observation")Edit(a,n=>n["observationId"]=Guid.NewGuid().ToString("N"));
                    if(mode=="late"){var e=es[a];es.RemoveAt(a);es.Add(e);}
                    if(mode=="missing")es.RemoveAt(r);
                    if(mode=="present")Edit(r,n=>n["warningPresentAfterAction"]=true);
                    if(mode=="exception")Edit(r,n=>n["exception"]="native rejected");
                    if(mode=="resetCommit")Edit(r,n=>n["processingResultAfter"]="Continue");
                    if(mode=="link")Edit(post,n=>n["elements"]![0]!["exists"]=false);
                    if(mode=="manual")es.Insert(es.FindIndex(e=>e.Type=="apiReturned"),es[r] with {Type="awaitingUser",Data=JsonSerializer.SerializeToElement(new {modelIndex=1,sourcePath=DimensionResolution.Source,dialogId="Dialog_Revit_DocWarnDialog",argsType="Autodesk.Revit.UI.Events.DialogBoxShowingEventArgs",action="manual",outputPath=(string?)null},Contract.Json)});
                    if(mode=="reverseCycles")
                        for(var j=0;j<es.Count;j++)
                            if (es[j].Type is "coordinationActionRequested" or "coordinationActionResult" || es[j].Type=="messageInspectionFailure" && es[j].Data.GetProperty("failureDefinitionId").GetGuid()==CoordinationResolution.FailureId)
                                Edit(j,n=>n["cycle"]=3-n["cycle"]!.GetValue<int>());
                    if(mode=="catalogSeverity")Edit(es.FindIndex(e=>e.Type=="messageInspectionCatalog"),n=>n["definitions"]![1]!["severity"]="Error");
                    if(mode=="catalog")Edit(es.FindIndex(e=>e.Type=="messageInspectionCatalog"),n=>n["definitions"]![1]!["failureDefinitionId"]=Guid.NewGuid().ToString());
                    if(mode=="snapshot")Contract.WriteJson(Path.Combine(dir,"_logs","coordination-rule.snapshot.json"),Snapshot(dir) with {Sha256="wrong"});
                    if(mode=="unknown")Edit(f,n=>n["failureDefinitionId"]=Guid.NewGuid().ToString());
                    if(mode=="loaded")Edit(es.FindIndex(e=>e.Type=="coordinationRuleLoaded"),n=>n["rule"]!["enabled"]=false);
                    if(mode=="primary")es[r]=es[r] with {LogWriteError="failed"};
                    for(var i=0;i<es.Count;i++)es[i]=es[i] with {Sequence=i+1};
                });Check(!MessageInspection.Review(dir).Passed);
            });
        });
        yield return ("Coordination catalog without actual warning cannot pass; old dimension route rejects coordination evidence",()=>
        {
            WithDirectory(dir=>{Sample(dir,0);Check(!MessageInspection.Review(dir).Passed);});
            WithDirectory(dir=>
            {
                DimensionResolutionTests.Sample(dir);Mutate(dir,es=>es.Insert(es.Count-1,es[^2] with {Type="coordinationActionRequested"}));Check(!MessageInspection.Review(dir).Passed);
            });
        });
        yield return ("Old dimension operation rejects a stripped coordination mode even without action evidence",()=>WithDirectory(dir=>
        {
            DimensionResolutionTests.Sample(dir);Mutate(dir,es=>
            {
                var i=es.FindIndex(e=>e.Type=="messageInspectionOptions");var n=JsonNode.Parse(es[i].Data.GetRawText())!;n["automaticCoordinationActions"]=true;es[i]=es[i] with {Data=JsonSerializer.SerializeToElement(n,Contract.Json)};
            });Check(!MessageInspection.Review(dir).Passed);
        }));
        yield return ("Coordination proof binds both snapshots to plan and only allows the known typed missing-link manual dialog",()=>
        {
            foreach(var mode in new[] {"plan","missingLink","foreignLink","unknownDialog"})WithDirectory(dir=>
            {
                Sample(dir);
                if(mode=="plan") {var p=Path.Combine(dir,"_logs","run-plan.json");var n=Contract.ReadJson<JsonObject>(p);n.Remove("coordinationRules");Contract.WriteJson(p,n);}
                else Mutate(dir,es=>
                {
                    var i=es.FindIndex(e=>e.Type=="apiReturned");es.Insert(i,es[i-1] with {Type="awaitingUser",Data=JsonSerializer.SerializeToElement(new {modelIndex=1,sourcePath=mode=="foreignLink"?"RSN://revit/Other.rvt":DimensionResolution.Source,dialogId=mode=="unknownDialog"?"TaskDialog_Unknown":"TaskDialog_Unresolved_References",argsType="Autodesk.Revit.UI.Events.TaskDialogShowingEventArgs",action="manual",outputPath=(string?)null},Contract.Json)});
                    for(var j=0;j<es.Count;j++)es[j]=es[j] with {Sequence=j+1};
                });Check(MessageInspection.Review(dir).Passed==(mode=="missingLink"));
            });
        });
    }
    private static void Sample(string dir,int cycles=1)=>DimensionResolutionTests.Sample(dir,Snapshot(dir),cycles);
    internal static void WriteWarnings(SessionManifest m,EventWriter log,FailureObservationContext context,int count)
    {
        var engine=new CoordinationRuleDispatcher(m.CoordinationRules!);
        for(var cycle=1;cycle<=count;cycle++)
        {
            var observation=Guid.NewGuid().ToString("N");
            log.Write("messageInspectionFailure","OpenAndActivateDocument",new {observationId=observation,scope=context,modelIndex=1,sourcePath=m.SourcePath,cycle,severity="Warning",text="coordination warning",failingElementIds=new long[] {2557099},additionalElementIds=Array.Empty<long>(),documentScope="newMainDocument",failureDefinitionId=CoordinationResolution.FailureId,action="observedBeforeAction",transactionBeingCommitted=true,attemptedResolutionTypes=Array.Empty<string>(),hasResolutions=false,resolutions=Array.Empty<FailureResolutionInfo>()});
            Check(engine.TryApply(context,m.SourcePath,CoordinationResolution.FailureId,"Warning",[2557099],false,[],true,[],cycle,observation,log,()=>new(true,cycle==1?"ProceedWithCommit":"Continue",cycle==1?"ProceedWithCommit":"Continue")));
        }
    }
    private static EventWriter Log(string dir,string source="session-1")=>new(Path.Combine(dir,"_logs"),Guid.NewGuid().ToString("N"),source,1);
    private static void Mutate(string dir,Action<List<DiagnosticEvent>> action){var p=Path.Combine(dir,"_logs","session-1.events.jsonl");var es=EventReader.Read(p).Events;action(es);File.WriteAllLines(p,es.Select(e=>JsonSerializer.Serialize(e,Contract.Json)));}
    private static void WithDirectory(Action<string> action){var d=Path.Combine(Path.GetTempPath(),"RevitBatch-coordination-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(Path.Combine(d,"_logs"));try{action(d);}finally{Directory.Delete(d,true);}}
    private static void Check(bool value){if(!value)throw new Exception("Coordination assertion failed.");}
    private static void Throws(Action action){try{action();}catch(InvalidDataException){return;}throw new Exception("Expected invalid data.");}
}
