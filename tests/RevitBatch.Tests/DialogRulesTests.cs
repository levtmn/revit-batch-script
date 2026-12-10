using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using RevitBatch.Core;
using RevitBatch.Launcher;

internal static class DialogRulesTests
{
    private const string Id = "TaskDialog_Unresolved_References";
    private static readonly string Good = JsonSerializer.Serialize(new DialogRuleFile(1,[new("links","dialog",Id,"overrideResult",1002,true,"Игнорировать недоступные связи")]),Contract.Json);
    private static readonly DialogActionContext Scope = new(BatchLocal.RulesOperation,"OpenAndActivateDocument",true,true,true,true,false,1,"RSN://a/x.rvt","x_User.rvt");
    public static IEnumerable<(string Name,Func<Task> Run)> Cases()
    {
        yield return Case("Rules retain exact UTF8 BOM bytes and freeze configuration after original changes",dir=>
        {
            var file=Path.Combine(dir,"rules.json");File.WriteAllBytes(file,[239,187,191,..Encoding.UTF8.GetBytes(Good)]);var snapshot=DialogRulesSnapshot.Read(file);var bytes=File.ReadAllBytes(file);
            File.WriteAllText(file,"changed");Check(snapshot.Bytes().SequenceEqual(bytes)&&snapshot.Parse().Rules[0].DialogId==Id);File.Delete(file);
            Throws(()=>(snapshot with {Sha256=new string('0',64)}).Parse());Throws(()=>(snapshot with {BytesBase64="bad base64"}).Parse());
        });
        yield return Case("Rules reject malformed, ambiguous, unsupported or misspelled entries without partial acceptance",dir=>
        {
            var bad=new List<string>{"{",Good.Replace("\"schemaVersion\":1","\"schemaVersion\":1,\"schemaVersion\":1"),Good.Replace("\"schemaVersion\":1","\"schemaVersion\":2"),Good.Replace("\"enabled\":true","\"enabled\":true,\"extra\":0")};
            foreach(var (key,value) in new (string,JsonNode?)[]{("mechanism",JsonValue.Create("failure")),("action",JsonValue.Create("deleteWarning")),("result",JsonValue.Create(0)),("result",JsonValue.Create(-1)),("dialogId",JsonValue.Create("Dialog_Revit_DocWarnDialog")),("dialogId",JsonValue.Create("TaskDialog_")),("description",JsonValue.Create("")),("enabled",JsonValue.Create("true"))})
            {var node=JsonNode.Parse(Good)!;node["rules"]![0]![key]=value;bad.Add(node.ToJsonString());}
            var missing=JsonNode.Parse(Good)!;missing["rules"]![0]!.AsObject().Remove("enabled");bad.Add(missing.ToJsonString());
            var duplicate=JsonNode.Parse(Good)!;duplicate["rules"]!.AsArray().Add(duplicate["rules"]![0]!.DeepClone());bad.Add(duplicate.ToJsonString());
            foreach(var text in bad){File.WriteAllText(Path.Combine(dir,"bad.json"),text);Throws(()=>DialogRulesSnapshot.Read(Path.Combine(dir,"bad.json")));}
        });
        yield return Case("Exact typed ID dispatch logs durable intent before API and unique result for repeated dialogs",dir=>
        {
            var snapshot=Snapshot(dir);var log=new EventWriter(dir,"run","session-1",1);var dispatcher=new DialogRuleDispatcher(snapshot);var calls=0;
            for(var i=0;i<2;i++)Check(dispatcher.TryApply(Scope,Id,true,"English message; matching does not use text",log,code=>
            {calls++;Check(code==1002);var records=Read(log);Check(records[^1].Type=="dialogActionRequested"&&records[^1].Data.GetProperty("rulesSha256").GetString()==snapshot.Sha256);return true;}));
            var events=Read(log);Check(calls==2&&events.Count==4&&events.Select(e=>e.Sequence).SequenceEqual(new long[]{1,2,3,4}));
            Check(events.Where(e=>e.Type=="dialogActionRequested").Select(e=>e.Data.GetProperty("actionId").GetString()).Distinct().Count()==2);
            Check(events.Where(e=>e.Type=="dialogActionResult").All(e=>e.Data.GetProperty("accepted").GetBoolean()));
        });
        yield return Case("No dialog action reaches unclaimed inactive finished legacy save or model-less contexts",dir=>
        {
            var dispatcher=new DialogRuleDispatcher(Snapshot(dir));var log=new EventWriter(dir,"run","session-1");
            foreach(var scope in new[]{Scope with {OwnsClaim=false},Scope with {Active=false},Scope with {Executing=false},Scope with {ApiInProgress=false},Scope with {Finished=true},Scope with {Operation=BatchLocal.OptionsOperation},Scope with {Operation=BatchLocal.Operation},Scope with {Stage="SaveAs"},Scope with {Stage="Save"},Scope with {ModelIndex=null},Scope with {ModelIndex=0},Scope with {SourcePath=null},Scope with {OutputPath=null}})
                Check(!dispatcher.TryApply(scope,Id,true,"message",log,_=>throw new Exception("must remain manual")));
            foreach(var id in new[]{"TaskDialog_Unknown",Id.ToLowerInvariant(),"prefix_"+Id,"Dialog_Revit_DocWarnDialog"})Check(!dispatcher.TryApply(Scope,id,true,"message",log,_=>throw new Exception("wrong ID")));
            Check(!dispatcher.TryApply(Scope,Id,false,"message",log,_=>throw new Exception("message box")));Check(!File.Exists(log.PrimaryPath));
        });
        yield return Case("Disabled or removed data rules leave matching dialogs manual without code changes",dir=>
        {
            foreach(var text in new[]{Good.Replace("\"enabled\":true","\"enabled\":false"),"{\"schemaVersion\":1,\"rules\":[]}"})
            {var dispatcher=new DialogRuleDispatcher(Snapshot(dir,text));Check(!dispatcher.TryApply(Scope,Id,true,"message",new EventWriter(dir,"run","manual"),_=>throw new Exception("disabled")));}
        });
        yield return Case("API rejection and exceptions are recorded once and return to manual handling",dir=>
        {
            var dispatcher=new DialogRuleDispatcher(Snapshot(dir));var log=new EventWriter(dir,"run","session-1");
            Check(!dispatcher.TryApply(Scope,Id,true,"message",log,_=>false));Check(!dispatcher.TryApply(Scope,Id,true,"message",log,_=>throw new InvalidOperationException("synthetic rejection")));
            var results=Read(log).Where(e=>e.Type=="dialogActionResult").ToArray();Check(results.Length==2&&results.All(e=>!e.Data.GetProperty("accepted").GetBoolean())&&results[1].Data.GetProperty("exception").GetString()!.Contains("synthetic rejection"));
        });
        yield return Case("Failed primary intent never invokes OverrideResult even when fallback logging succeeds",dir=>
        {
            var blocked=Path.Combine(dir,"blocked");File.WriteAllText(blocked,"keep");var log=new EventWriter(blocked,"run","session-1",1,Path.Combine(dir,"fallback"));
            Check(!new DialogRuleDispatcher(Snapshot(dir)).TryApply(Scope,Id,true,"message",log,_=>throw new Exception("unlogged action")));
            var fallback=EventReader.Read(log.FallbackPath).Events;Check(fallback.Count==1&&fallback[0].LogWriteError!=null&&File.ReadAllText(blocked)=="keep");
        });
        yield return Case("Rule plan binds snapshot bytes and every manifest while isolating old operations",dir=>
        {
            var p=Setup(dir);var m=ParallelQueueProbeTests.Manifest(p,1);m.Validate(m.Token,Contract.BuildId,FileOf(p,m.SessionName+".manifest.json"));
            Throws(()=>(p with {BatchOptions=false}).Validate());Throws(()=>(p with {Batch=null}).Validate());
            Throws(()=>(m with {DialogRules=null}).Validate(m.Token,Contract.BuildId,FileOf(p,m.SessionName+".manifest.json")));
            Throws(()=>(m with {Operation=BatchLocal.OptionsOperation}).Validate(m.Token,Contract.BuildId,FileOf(p,m.SessionName+".manifest.json")));
            var other=Snapshot(dir,Good.Replace("1002","1001"));Throws(()=>(m with {DialogRules=other}).Validate(m.Token,Contract.BuildId,FileOf(p,m.SessionName+".manifest.json")));
            File.WriteAllText(FileOf(p,"dialog-rules.snapshot.json"),"{}");Throws(()=>ParallelProbePlan.Load(p.RunDirectory));
        });
        yield return Case("Independent rule evidence review accepts bound actions and excludes raw tokens from TXT",dir=>
        {
            var p=Setup(dir);Seed(p);var r=ParallelProbeReview.Evaluate(p.RunDirectory);Check(r.Passed);
            var report=File.ReadAllText(ReportExporter.Export(p.RunDirectory));Check(report.Contains("dialog-rules.snapshot.json")&&report.Contains("dialogActionRequested")&&report.Contains("dialogActionResult")&&!report.Contains(ParallelQueueProbeTests.Manifest(p,1).Token));
        });
        yield return Case("Rule review rejects missing rejected foreign reordered duplicated or disabled action evidence",dir=>
        {
            foreach(var kind in new[]{"missing","rejected","path","source","hash","rule","code","type","stage","order","duplicate","loaded","flag","late"})
            {
                var p=Setup(Path.Combine(dir,kind));Seed(p);
                ParallelQueueProbeTests.Edit(p.RunDirectory,1,events=>
                {
                    var i=events.FindIndex(e=>e.Type==(kind=="loaded"?"dialogRulesLoaded":kind=="flag"?"options":kind is "type"?"dialogActionRequested":"dialogActionResult"));var e=events[i];
                    if(kind=="missing"){events.RemoveAt(i);return;}if(kind=="duplicate"){events.Add(e);return;}
                    if(kind is "order" or "late"){events.RemoveAt(i);events.Insert(kind=="order"?0:events.Count,e);return;}
                    if(kind=="stage"){events[i]=e with {Stage="SaveAs"};return;}
                    var d=e.Data.Deserialize<Dictionary<string,JsonElement>>(Contract.Json)!;var key=kind switch {"rejected"=>"accepted","path"=>"outputPath","source"=>"sourcePath","hash"=>"rulesSha256","rule"=>"ruleId","code"=>"resultCode","type"=>"argsType","loaded"=>"sha256",_=>"automaticDialogActions"};
                    d[key]=kind switch {"rejected" or "flag"=>Data(false),"code"=>Data(1001),_=>Data("foreign")};events[i]=e with {Data=Data(d)};
                });Check(!ParallelProbeReview.Evaluate(p.RunDirectory).Passed,kind);
            }
        });
        yield return Case("Sibling sessions cannot borrow another process's accepted rule result",dir=>
        {
            var p=Setup(dir,"RSN://a/x.rvt\n\nRSN://a/y.rvt");Seed(p);Check(ParallelProbeReview.Evaluate(p.RunDirectory).Passed);
            var peer=EventReader.Read(FileOf(p,"session-1.events.jsonl")).Events.Single(e=>e.Type=="dialogActionResult");
            ParallelQueueProbeTests.Edit(p.RunDirectory,2,events=>{var i=events.FindIndex(e=>e.Type=="dialogActionResult");events[i]=events[i] with {Data=peer.Data};});
            var r=ParallelProbeReview.Evaluate(p.RunDirectory);Check(!r.Passed&&r.Sessions[0].Passed&&!r.Sessions[1].Passed);
        });
        yield return ("REST retry rereads relative rules path and cancellation still creates no native job",()=>InDirectory(async dir=>
        {
            Snapshot(dir);File.WriteAllText(Path.Combine(dir,"empty.json"),"{\"schemaVersion\":1,\"rules\":[]}");var expected=DialogRulesSnapshot.Read(Path.Combine(dir,"empty.json"));
            var settings=Path.Combine(dir,"settings.json");Contract.WriteJson(settings,new Settings{RulesFile="rules.json"});var list=Path.Combine(dir,"list.txt");File.WriteAllText(list,"RSN://a/x.rvt");var count=0;
            var code=await PrepareRunCommand.Run(list,new StringReader("1\n1\n1\n1\n"+dir+"\n2\n"),new StringWriter(),Path.Combine(dir,"logs"),settingsPath:settings,profileDirectory:Path.Combine(dir,"profile"),inspect:_=>new(true,"Revit.exe",Contract.RevitVersion),selectExecutionOptions:true,useDialogRules:true,
                check:(doc,_,_,_)=>{count++;if(count==1){Contract.WriteJson(settings,new Settings{RulesFile="empty.json"});return Task.FromResult(new ListServerCheckResult([new(1,1,"RSN://a/x.rvt","unverified","synthetic unavailable")]));}return Task.FromResult(Checked(doc));},execute:_=>throw new Exception("cancelled"));
            var file=Directory.GetFiles(dir,"run-preparation.json",SearchOption.AllDirectories).Single();var state=Contract.ReadJson<JsonElement>(file);
            Check(code==1&&count==2&&state.GetProperty("outcome").GetString()=="cancelled"&&state.GetProperty("dialogRules").Deserialize<DialogRulesSnapshot>(Contract.Json)==expected&&state.GetProperty("ruleAttempts").GetArrayLength()==3&&!Directory.GetDirectories(dir,"Revit_Batch_*").Any());
        }));
        yield return ("Rules freeze before confirmation, survive source edits and commit before executor",()=>InDirectory(async dir=>
        {
            var snapshot=Snapshot(dir);var list=Path.Combine(dir,"list.txt");File.WriteAllText(list,"RSN://a/x.rvt\nRSN://a/y.rvt");var settings=Path.Combine(dir,"settings.json");Contract.WriteJson(settings,new Settings{RulesFile=snapshot.SourcePath});var output=new StringWriter();var calls=0;
            var code=await PrepareRunCommand.Run(list,new StringReader("1\n1\n1\n"+dir+"\n1\n"),output,Path.Combine(dir,"logs"),settingsPath:settings,profileDirectory:Path.Combine(dir,"profile"),inspect:_=>new(true,"Revit.exe",Contract.RevitVersion),check:(doc,_,_,_)=>Task.FromResult(Checked(doc)),selectExecutionOptions:true,useDialogRules:true,
                execute:ctx=>
                {
                    Check(ctx.DialogRules==snapshot);File.WriteAllText(snapshot.SourcePath,"changed after confirmation");
                    return BatchLocalCommand.Launch(ctx,output,(p,m,_)=>{calls++;Check(p.JobOperation==BatchLocal.RulesOperation&&File.ReadAllBytes(FileOf(p,"dialog-rules.snapshot.json")).SequenceEqual(snapshot.Bytes()));Seed(p);return Task.FromResult(ParallelProbeReview.Evaluate(p.RunDirectory));},options:true);
                });
            Check(code==0&&calls==1&&output.ToString().Contains("Правила сообщений:")&&!output.ToString().Contains("Все диалоги обрабатываются вручную."));
        }));
        yield return ("Bad rules stop before input REST or executor and retain one diagnostic TXT",()=>InDirectory(async dir=>
        {
            var rule=Path.Combine(dir,"rules.json");File.WriteAllText(rule,"{");var settings=Path.Combine(dir,"settings.json");Contract.WriteJson(settings,new Settings{RulesFile=rule});var output=new StringWriter();
            var code=await PrepareRunCommand.Run(null,new StringReader(""),output,Path.Combine(dir,"logs"),settingsPath:settings,inspect:_=>new(true,"Revit.exe",Contract.RevitVersion),check:(_,_,_,_)=>throw new Exception("REST must not run"),selectExecutionOptions:true,useDialogRules:true,execute:_=>throw new Exception("must not execute"));
            var state=Contract.ReadJson<JsonElement>(Directory.GetFiles(dir,"run-preparation.json",SearchOption.AllDirectories).Single());
            Check(state.GetProperty("dialogRules").Deserialize<DialogRulesSnapshot>(Contract.Json)!.Bytes().SequenceEqual(Encoding.UTF8.GetBytes("{")));
            Check(code==1&&!output.ToString().Contains("Выберите файл со списком файлов:")&&Directory.GetFiles(dir,"RevitBatch_Diagnostic_*.txt",SearchOption.AllDirectories).Length==1&&!Directory.GetDirectories(dir,"Revit_Batch_*").Any());
        }));
    }
    private static DialogRulesSnapshot Snapshot(string dir,string? json=null){Directory.CreateDirectory(dir);var file=Path.Combine(dir,"rules.json");File.WriteAllText(file,json??Good);return DialogRulesSnapshot.Read(file);}
    private static ParallelProbePlan Setup(string dir,string input="RSN://a/x.rvt\nRSN://a/y.rvt")
    {
        var rules=Snapshot(dir);var doc=BatchListParser.Parse(Encoding.UTF8.GetBytes(input),Path.Combine(dir,"list.txt"));var output=BatchOutputPlanner.Create(doc,dir,DateTimeOffset.Now,"local",false,false,"Windows");var p=BatchLocal.Create(Guid.NewGuid().ToString("N"),output,true,rules);
        Directory.CreateDirectory(Path.Combine(p.RunDirectory,"_logs"));Contract.WriteJson(FileOf(p,"run-plan.json"),new{runId=p.RunId,buildId=p.BuildId,operation=p.JobOperation,runDirectory=p.RunDirectory});Contract.WriteJson(FileOf(p,"parallel-plan.json"),p);File.WriteAllBytes(FileOf(p,"dialog-rules.snapshot.json"),rules.Bytes());foreach(var i in Enumerable.Range(1,p.SessionCount))Contract.WriteJson(FileOf(p,$"session-{i}.manifest.json"),p.Manifest(i));return p;
    }
    private static void Seed(ParallelProbePlan p){foreach(var i in Enumerable.Range(1,p.SessionCount))ParallelQueueProbeTests.Seed(p,i);var log=new EventWriter(Path.Combine(p.RunDirectory,"_logs"),p.RunId,"parallel-monitor");foreach(var phase in new[]{"allStarted","completed"})log.Write("parallelProcessesObserved","monitor",new{phase,allAlive=true,sessionCount=p.SessionCount,pids=Enumerable.Range(1,p.SessionCount).Select(i=>1000+i).ToArray()});}
    private static ListServerCheckResult Checked(BatchListDocument d)=>new(d.Groups.SelectMany(g=>g.Models.Select(m=>new ListModelCheck(g.SessionIndex,m.LineNumber,m.SourcePath,"found",null))).ToArray());
    private static List<DiagnosticEvent> Read(EventWriter log)=>EventReader.Read(log.PrimaryPath).Events;
    private static string FileOf(ParallelProbePlan p,string name)=>Path.Combine(p.RunDirectory,"_logs",name);
    private static JsonElement Data(object value)=>JsonSerializer.SerializeToElement(value,Contract.Json);
    private static void Check(bool value,string? reason=null){if(!value)throw new Exception("Rules assertion failed: "+reason);}
    private static void Throws(Action action){try{action();}catch(Exception e)when(e is IOException or InvalidDataException or ArgumentException){return;}throw new Exception("Expected rules rejection");}
    private static (string,Func<Task>) Case(string name,Action<string> run)=>(name,()=>InDirectory(dir=>{run(dir);return Task.CompletedTask;}));
    private static async Task InDirectory(Func<string,Task> run){var dir=Path.Combine(Path.GetTempPath(),"RBrules-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);try{await run(dir);}finally{Directory.Delete(dir,true);}}
}
