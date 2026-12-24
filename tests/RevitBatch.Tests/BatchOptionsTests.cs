using System.Text;
using System.Text.Json;
using RevitBatch.Core;
using RevitBatch.Launcher;

internal static class BatchOptionsTests
{
    private const string Input = "RSN://a/A/x.rvt\nRSN://a/z.rvt\n\nRSN://a/B/x.rvt";
    private static readonly DateTimeOffset Started = new(2026,10,22,10,11,12,TimeSpan.FromHours(5));
    public static IEnumerable<(string Name, Func<Task> Run)> Cases()
    {
        yield return Case("Batch resource review binds each owned process and the final post-result sample", dir =>
        {
            foreach (var kind in new[] { "valid", "transient", "missing", "pid", "start", "peak", "duplicate", "early", "unknown", "stage", "schema" })
            {
                var trial = Path.Combine(dir, kind); var p = Setup(trial, "local", false, false); Seed(p);
                var file = FileOf(p, "parallel-monitor.events.jsonl");
                var events = EventReader.Read(file).Events;
                var now = DateTimeOffset.UtcNow;
                var rows = Enumerable.Range(1, p.SessionCount).Select(i =>
                {
                    var id = Contract.ReadJson<ProcessIdentity>(FileOf(p, $"session-{i}.pid.json"));
                    return new BackgroundResourceSample(i, id.Pid, id.StartedUtc, 1000, 2000, 3000, null, null);
                }).ToArray();
                if (kind == "missing") rows = [rows[0]];
                if (kind == "pid") rows[1] = rows[1] with { Pid = 9999 };
                if (kind == "start") rows[1] = rows[1] with { StartedUtc = rows[1].StartedUtc.AddMinutes(1) };
                if (kind == "peak") rows[1] = rows[1] with { PeakWorkingSetBytes = 1 };
                if (kind == "duplicate") rows = [.. rows, rows[0]];
                if (kind == "unknown") rows[1] = rows[1] with { SessionIndex = 99 };
                void Add(BackgroundResourceSample[] samples, DateTimeOffset timestamp)
                {
                    var e = events[^1];
                    events.Add(e with { Sequence = e.Sequence + 1, TimestampUtc = timestamp, ElapsedMs = e.ElapsedMs + 1,
                        Type = "batchResourcesObserved", Stage = "resources", Data = Data(new { samples }) });
                }
                if (kind == "transient") Add([rows[0] with { Error = "unavailable", WorkingSetBytes = null }, rows[1]], now);
                var timestamp = kind == "early" ? Contract.ReadJson<SessionResult>(FileOf(p, "session-2.result.json")).FinishedUtc.AddSeconds(-1) : now.AddSeconds(1);
                Add(rows, timestamp);
                if (kind == "stage") events[^1] = events[^1] with { Stage = "other" };
                if (kind == "schema") events[^1] = events[^1] with { SchemaVersion = 99 };
                File.WriteAllLines(file, events.Select(e => JsonSerializer.Serialize(e, Contract.Json)));
                var result = BatchResourceReview.Review(p.RunDirectory);
                if (kind is "valid" or "transient")
                {
                    Check(result.Status == "observed" && result.Sessions.Length == 2 && result.ElapsedSeconds >= 0 && result.Sessions.All(x => x.OsPeakWorkingSetBytes == 3000), kind + " " + string.Join(";", result.Issues));
                    Check((kind == "transient") == (result.Issues.Length > 0));
                    var report = File.ReadAllText(ReportExporter.Export(p.RunDirectory));
                    Check(report.Contains("РЕСУРСЫ ПАКЕТНОГО ЗАДАНИЯ") && report.Contains("osPeakWorkingSetBytes"));
                }
                else Check(result.Status == "incomplete", kind);
            }
        });
        foreach(var mode in new[]{"local","detach"}) foreach(var audit in new[]{false,true}) foreach(var all in new[]{false,true})
            yield return Case($"Selectable list options bind and independently review {mode}/Audit={audit}/all={all}",dir=>
            {
                var p=Setup(dir,mode,audit,all);p.Validate();Seed(p);
                foreach(var slot in new[]{1,2})
                {
                    var m=ParallelQueueProbeTests.Manifest(p,slot);m.Validate(m.Token,Contract.BuildId,FileOf(p,m.SessionName+".manifest.json"));
                    Check(m.Operation==BatchLocal.OptionsOperation&&m.Mode==mode&&m.Audit==audit&&m.OpenAllWorksets==all);
                    Throws(()=>(m with {Audit=!audit}).Validate(m.Token,Contract.BuildId,FileOf(p,m.SessionName+".manifest.json")));
                    Throws(()=>(m with {OpenAllWorksets=!all}).Validate(m.Token,Contract.BuildId,FileOf(p,m.SessionName+".manifest.json")));
                    Throws(()=>(m with {Operation=BatchLocal.Operation}).Validate(m.Token,Contract.BuildId,FileOf(p,m.SessionName+".manifest.json")));
                }
                Check(BatchLocal.Models(p,2,"Ewg")[0].OutputFileName==(mode=="detach"?"x_отсоединено_02.rvt":"x_Ewg_02.rvt"));
                Check(ParallelProbeReview.Evaluate(p.RunDirectory).Passed);
                var txt=File.ReadAllText(ReportExporter.Export(p.RunDirectory));Check(txt.Contains("Обработка списка подтверждена")&&txt.Contains("batch-options"));
            });
        yield return Case("Detached list ownership release is optional but required and verified when owners remain",dir=>
        {
            foreach(var release in new[]{false,true})
            {
                var p=Setup(Path.Combine(dir,release.ToString()),"detach",true,true);Seed(p,release);
                Check(ParallelProbeReview.Evaluate(p.RunDirectory).Passed);
            }
        });
        yield return Case("Independent list review rejects incorrect choices and detached central/save/ownership evidence",dir=>
        {
            foreach(var kind in new[]{"audit","worksets","mode","overwrite","prompt","central","finalCentral","saveCentral","default","preserve","saveOverwrite","releaseReturn","releaseSnapshot","releasePath","owner","editable","unneededRelease"})
            {
                var p=Setup(Path.Combine(dir,kind),"detach",true,true);Seed(p,true);
                ParallelQueueProbeTests.Edit(p.RunDirectory,1,events=>
                {
                    var type=kind is "audit" or "worksets" or "mode" or "overwrite" or "prompt"?"options":kind=="finalCentral"?"sequenceDocumentsChecked":kind is "saveCentral" or "default" or "preserve" or "saveOverwrite"?"saveAsOptions":kind is "releaseReturn" or "releasePath"?"apiReturned":"documentSnapshot";
                    var at=events.FindIndex(e=>e.Type==type&&(type=="apiReturned"?e.Stage=="RelinquishOwnership":type=="documentSnapshot"?e.Stage==(kind is "central" or "unneededRelease"?"afterSave":"afterRelinquish"):true));
                    var e=events[at];var d=e.Data.Deserialize<Dictionary<string,JsonElement>>(Contract.Json)!;
                    if(kind is "releaseReturn" or "releaseSnapshot") { events.RemoveAt(at);return; }
                    if(kind=="finalCentral")
                    {
                        var docs=d["documents"].Deserialize<ProbeOpenDocument[]>(Contract.Json)!;docs[0]=docs[0] with {CentralPath=p.Sources(1)[0]};d["documents"]=Data(docs);
                    }
                    else if(kind is "owner" or "editable" or "unneededRelease")d["worksets"]=Data(new[]{new{isOpen=true,owner=kind=="owner"?"Ewg":"",isEditable=kind=="editable"}});
                    else
                    {
                        var key=kind switch {"audit"=>"audit","worksets"=>"openAllWorksets","mode"=>"mode","overwrite"=>"overwrite","prompt"=>"detachAndPrompt","central"=>"centralPath","saveCentral"=>"saveAsCentral","default"=>"openWorksetsDefault","preserve"=>"detachFromCentral","saveOverwrite"=>"overwriteExistingFile",_=>"outputPath"};
                        d[key]=kind switch {"audit" or "worksets" or "saveCentral"=>Data(false),"overwrite" or "prompt" or "saveOverwrite"=>Data(true),"mode"=>Data("local"),"central"=>Data(p.Sources(1)[0]),"default"=>Data("AllEditable"),"preserve"=>Data("DetachAndDiscardWorksets"),_=>Data("foreign.rvt")};
                    }
                    events[at]=e with {Data=Data(d)};
                });
                var r=ParallelProbeReview.Evaluate(p.RunDirectory);Check(!r.Passed&&!r.Sessions[0].Passed&&r.Sessions[1].Passed,kind);
            }
        });
        yield return Case("Selectable metadata cannot expand old fixed operations or exist without a list",dir=>
        {
            var p=Setup(dir,"detach",true,true);
            Throws(()=>(p with {BatchOptions=false}).Validate());Throws(()=>(p with {Batch=null}).Validate());
            Throws(()=>(p with {Queued=false}).Validate());Throws(()=>(p with {Background=true}).Validate());
            var m=ParallelQueueProbeTests.Manifest(p,1);
            Throws(()=>(m with {Operation=ParallelQueueProbe.Operation}).Validate(m.Token,Contract.BuildId,FileOf(p,m.SessionName+".manifest.json")));
        });
        yield return ("Selectable launch retries invalid choices and commits selected options before any child",()=>InDirectory(async dir=>
        {
            var list=Path.Combine(dir,"list.txt");File.WriteAllText(list,Input);var settings=Path.Combine(dir,"settings.json");Contract.WriteJson(settings,new Settings());var output=new StringWriter();var calls=0;
            var code=await PrepareRunCommand.Run(list,new StringReader("\n3\n2\nx\n2\n\n2\n"+dir+"\n1\n"),output,Path.Combine(dir,"logs"),settingsPath:settings,profileDirectory:Path.Combine(dir,"profile"),startedLocal:Started,
                inspect:_=>new(true,"Revit.exe",Contract.RevitVersion),check:(doc,_,_,_)=>Task.FromResult(Checked(doc)),selectExecutionOptions:true,
                execute:ctx=>BatchLocalCommand.Launch(ctx,output,(p,manifests,_)=>
                {
                    calls++;Check(p.BatchOptions&&p.Batch is {Mode:"detach",Audit:true,OpenAllWorksets:true});
                    Check(manifests.All(m=>File.Exists(FileOf(p,m.SessionName+".manifest.json"))));Seed(p,true);return Task.FromResult(ParallelProbeReview.Evaluate(p.RunDirectory));
                },options:true));
            Check(code==0&&calls==1&&output.ToString().Contains("Введите 1 или 2.")&&output.ToString().Contains("Начать обработку?"));
            var directory=Directory.GetDirectories(dir,"Revit_Batch_*").Single();var prep=Contract.ReadJson<JsonElement>(Path.Combine(directory,"_logs","run-preparation.json"));
            Check(prep.GetProperty("outcome").GetString()=="launchConfirmed"&&prep.GetProperty("plan").GetProperty("mode").GetString()=="detach");
        }));
        yield return ("Selectable launch refusal or EOF creates no result directory and invokes no executor",()=>InDirectory(async dir=>
        {
            foreach(var ending in new[]{"2\n",""})
            {
                var root=Path.Combine(dir,ending.Length.ToString());Directory.CreateDirectory(root);var list=Path.Combine(root,"list.txt");File.WriteAllText(list,Input);var settings=Path.Combine(root,"settings.json");Contract.WriteJson(settings,new Settings());var called=false;
                var code=await PrepareRunCommand.Run(list,new StringReader("2\n2\n2\n"+root+"\n"+ending),new StringWriter(),Path.Combine(root,"logs"),settingsPath:settings,profileDirectory:Path.Combine(root,"profile"),
                    inspect:_=>new(true,"Revit.exe",Contract.RevitVersion),check:(doc,_,_,_)=>Task.FromResult(Checked(doc)),selectExecutionOptions:true,execute:_=>{called=true;return Task.FromResult(0);});
                Check(code==1&&!called&&!Directory.GetDirectories(root,"Revit_Batch_*").Any());
            }
        }));
    }
    internal static ParallelProbePlan Setup(string dir,string mode,bool audit,bool all,bool single=false)
    {
        Directory.CreateDirectory(dir);var doc=BatchListParser.Parse(Encoding.UTF8.GetBytes(single?Input.Split("\n\n")[0]:Input),Path.Combine(dir,"list.txt"));var output=BatchOutputPlanner.Create(doc,dir,Started,mode,audit,all,"Windows");Check(output.Valid);
        var p=BatchLocal.Create(Guid.NewGuid().ToString("N"),output,options:true);Directory.CreateDirectory(Path.Combine(p.RunDirectory,"_logs"));
        Contract.WriteJson(FileOf(p,"run-plan.json"),new{runId=p.RunId,buildId=p.BuildId,operation=p.JobOperation,runDirectory=p.RunDirectory});Contract.WriteJson(FileOf(p,"parallel-plan.json"),p);
        foreach(var i in Enumerable.Range(1,p.SessionCount))Contract.WriteJson(FileOf(p,$"session-{i}.manifest.json"),p.Manifest(i));return p;
    }
    internal static void Seed(ParallelProbePlan p,bool release=false)
    {
        foreach(var i in Enumerable.Range(1,p.SessionCount))ParallelQueueProbeTests.Seed(p,i,relinquish:release);
        var log=new EventWriter(Path.Combine(p.RunDirectory,"_logs"),p.RunId,"parallel-monitor");foreach(var phase in new[]{"allStarted","completed"})log.Write("parallelProcessesObserved","monitor",new{phase,allAlive=true,sessionCount=p.SessionCount,pids=Enumerable.Range(1,p.SessionCount).Select(i=>1000+i).ToArray()});
    }
    private static ListServerCheckResult Checked(BatchListDocument doc)=>new(doc.Groups.SelectMany(g=>g.Models.Select(m=>new ListModelCheck(g.SessionIndex,m.LineNumber,m.SourcePath,"found",null))).ToArray());
    private static string FileOf(ParallelProbePlan p,string name)=>Path.Combine(p.RunDirectory,"_logs",name);
    private static JsonElement Data(object value)=>JsonSerializer.SerializeToElement(value,Contract.Json);
    private static void Check(bool value,string? detail=null){if(!value)throw new Exception("Batch options assertion failed: "+detail);}
    private static void Throws(Action action){try{action();}catch(Exception e)when(e is IOException or InvalidDataException or ArgumentException){return;}throw new Exception("Expected options rejection");}
    private static (string,Func<Task>) Case(string name,Action<string> run)=>(name,()=>InDirectory(dir=>{run(dir);return Task.CompletedTask;}));
    private static async Task InDirectory(Func<string,Task> run){var dir=Path.Combine(Path.GetTempPath(),"RBopts-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);try{await run(dir);}finally{Directory.Delete(dir,true);}}
}
