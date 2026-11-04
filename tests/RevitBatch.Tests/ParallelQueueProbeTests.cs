using System.Diagnostics;
using System.Text.Json;
using RevitBatch.Core;
using RevitBatch.Launcher;

internal static class ParallelQueueProbeTests
{
    internal static DateTimeOffset SyntheticStarted => FakeProcess.Started;
    public static IEnumerable<(string Name, Func<Task> Run)> Cases()
    {
        yield return Case("API overlap distinguishes different live sessions from touching or disjoint calls", dir =>
        {
            var t = DateTimeOffset.Parse("2026-11-04T10:00:00Z");
            ParallelApiInterval I(int session, int pid, int start, int end) => new(session, pid, 1, "Save", t.AddSeconds(start), t.AddSeconds(end));
            Check(ParallelApiOverlap.HasOverlap([I(1, 1, 0, 10), I(2, 2, 5, 15)]));
            Check(!ParallelApiOverlap.HasOverlap([I(1, 1, 0, 10), I(2, 2, 10, 15)]));
            Check(!ParallelApiOverlap.HasOverlap([I(1, 1, 0, 10), I(2, 2, 11, 15)]));
            Check(!ParallelApiOverlap.HasOverlap([I(1, 1, 0, 10), I(1, 2, 5, 15)]));
            Check(!ParallelApiOverlap.HasOverlap([I(1, 1, 0, 10), I(2, 1, 5, 15)]));
            Check(!ParallelApiOverlap.HasOverlap([I(1, 1, 0, 10), I(2, 2, 5, 5)]));
            var p = Setup(dir); Seed(p, 1); Seed(p, 2); Observe(p);
            var result = ParallelApiOverlap.Evaluate(dir);
            Check(result.Status is "observed" or "notObserved");
            Check(result.Intervals.Length > 0 && result.Intervals.Select(x => x.SessionIndex).Distinct().Count() == 2);
            Check(File.ReadAllText(ReportExporter.Export(dir)).Contains("ПЕРЕСЕЧЕНИЕ ИНТЕРВАЛОВ API"));
            File.Delete(FileOf(dir, "session-2.result.json"));
            Check(ParallelApiOverlap.Evaluate(dir).Status == "unverified");
        });
        yield return Case("Parallel queues bind four distinct test paths and reject mode/index/source/operation downgrade", dir =>
        {
            var p=Setup(dir);var m=Manifest(p,2);m.Validate(m.Token,Contract.BuildId,FileOf(dir,"session-2.manifest.json"));
            Check(p.Queued&&p.Sessions.SelectMany(s=>s.SequenceSources!).Distinct().Count()==4);
            Check(p.Sessions[0].SequenceSources!.SequenceEqual(new[]{"RSN://revit/Test/Test_S2_R25.rvt","RSN://revit/Test/Test_S1_R25.rvt"}));
            Check(p.Sessions[1].SequenceSources!.SequenceEqual(new[]{"RSN://revit/Test/AR/Test_S1_AR_R25.rvt","RSN://revit/Test/AR/Test_S2_AR_R25.rvt"}));
            foreach(var bad in new[]{m with {Operation=ParallelProbePlan.Operation,SequenceSources=[]},m with {Operation="probe-sequence"},
                m with {SequenceSources=m.SequenceSources.Reverse().ToArray()},m with {SourcePath=p.Sessions[0].SourcePath},
                m with {Audit=true},m with {OpenAllWorksets=true},m with {Mode="detach"},m with {SessionIndex=1}})
                Throws(()=>bad.Validate(bad.Token,Contract.BuildId,FileOf(dir,"session-2.manifest.json")));
            Throws(()=>m.Validate(m.Token,Contract.BuildId,FileOf(dir,"session-1.manifest.json")));
        });
        yield return Case("Queued plan cannot omit/reorder sources or claim the single-model operation", dir =>
        {
            var p=Setup(dir);Throws(()=>(p with {Queued=false}).Validate());
            var sessions=p.Sessions.ToArray();sessions[1]=sessions[1] with {SequenceSources=sessions[1].SequenceSources!.Reverse().ToArray()};Throws(()=>(p with {Sessions=sessions}).Validate());
            Contract.WriteJson(FileOf(dir,"run-plan.json"),new{runId=p.RunId,buildId=p.BuildId,operation=ParallelProbePlan.Operation,runDirectory=dir});
            Throws(()=>ParallelProbePlan.Load(dir));
        });
        yield return Case("Two synthetic queues certify four models and export both indexed checkpoints/journals", dir =>
        {
            var p=Setup(dir);Seed(p,1);Seed(p,2);Observe(p);var r=ParallelProbeReview.Evaluate(dir);
            Check(r.Passed&&r.Queued&&r.Sessions.All(s=>s.Models.Length==2&&s.Passed));
            Check(!File.Exists(FileOf(dir,"sequence-progress.json")));
            var report=File.ReadAllText(ReportExporter.Export(dir));
            Check(report.Contains("Две параллельные очереди по две модели подтверждены")&&report.Contains("session-1.sequence-progress.json")&&report.Contains("session-2.sequence-progress.json"));
            Check(report.Contains("SYNTHETIC QUEUE JOURNAL 1")&&report.Contains("SYNTHETIC QUEUE JOURNAL 2"));
            foreach(var i in new[]{1,2})Check(!report.Contains(Manifest(p,i).Token));
        });
        yield return Case("A foreign/missing/corrupt checkpoint fails its slot but retains both bound journals", dir =>
        {
            foreach(var kind in new[]{"session","run","missing","corrupt"})
            {
                var trial=Path.Combine(dir,kind);var p=Setup(trial);Seed(p,1);Seed(p,2);Observe(p);var file=FileOf(trial,"session-2.sequence-progress.json");var cp=Contract.ReadJson<ParallelQueueCheckpoint>(file);
                if(kind=="session")Contract.WriteJson(file,cp with {SessionIndex=1});
                if(kind=="run")Contract.WriteJson(file,cp with {RunId=Guid.NewGuid().ToString("N")});
                if(kind=="missing")File.Delete(file);if(kind=="corrupt")File.WriteAllText(file,"{torn");
                var r=ParallelProbeReview.Evaluate(trial);Check(!r.Passed&&r.Sessions[0].Passed&&!r.Sessions[1].Passed&&r.Sessions.All(s=>s.JournalPath!=null));
            }
        });
        yield return Case("Partial queue, swapped models and failed Save never become four-model success", dir =>
        {
            foreach(var kind in new[]{"partial","order","failed","wrongpath","model"})
            {
                var trial=Path.Combine(dir,kind);var p=Setup(trial);Seed(p,1);Seed(p,2);Observe(p);var file=FileOf(trial,"session-1.sequence-progress.json");var cp=Contract.ReadJson<ParallelQueueCheckpoint>(file);var rows=cp.Results.ToArray();
                if(kind=="partial")cp=cp with {IsComplete=false,Results=[rows[0]]};
                if(kind=="order")cp=cp with {Models=cp.Models.Reverse().ToArray(),Results=rows.Reverse().ToArray()};
                if(kind=="failed")rows[0]=rows[0] with {Outcome="failed",Error="synthetic Save failure",OutputPath=null};
                if(kind=="wrongpath")rows[1]=rows[1] with {OutputPath=Path.Combine(trial,"wrong.rvt")};
                if(kind=="model")rows[1]=rows[1] with {Model=rows[0].Model};
                if(kind is "failed" or "wrongpath" or "model")cp=cp with {Results=rows};Contract.WriteJson(file,cp);
                var r=ParallelProbeReview.Evaluate(trial);Check(!r.Passed&&!r.Sessions[0].Passed&&r.Sessions[1].Passed);
                if(kind=="failed")Check(r.Sessions[0].Models[0].Outcome=="failed"&&r.Sessions[0].Models[1].Outcome=="savedVerified");
            }
        });
        yield return Case("Each model requires its own accepted callback after the previous result", dir =>
        {
            foreach(var kind in new[]{"rejected","missing","early"})
            {
                var trial=Path.Combine(dir,kind);var p=Setup(trial);Seed(p,1);Seed(p,2);Observe(p);
                Edit(trial,1,list=>
                {
                    var at=list.FindLastIndex(e=>e.Type=="externalEventRaised");
                    if(kind=="rejected")list[at]=list[at] with {Data=Data(new{result="Denied"})};
                    if(kind=="missing")list[at]=list[at] with {Type="notRaised"};
                    if(kind=="early"){var e=list[at];list.RemoveAt(at);list.Insert(3,e);}
                });
                Check(!ParallelProbeReview.Evaluate(trial).Sessions[0].Passed);
            }
        });
        yield return Case("Queue verification rejects foreign API model/path, missing return and false file evidence", dir =>
        {
            foreach(var kind in new[]{"model","path","return","length","finish"})
            {
                var trial=Path.Combine(dir,kind);var p=Setup(trial);Seed(p,1);Seed(p,2);Observe(p);
                Edit(trial,2,list=>
                {
                    var at=list.FindLastIndex(e=>e.Type==(kind=="length"?"modelVerified":kind=="finish"?"sequenceModelFinished":"apiReturned"));var e=list[at];var data=e.Data.Deserialize<Dictionary<string,JsonElement>>(Contract.Json)!;
                    if(kind=="model")data["modelIndex"]=Data(1);if(kind=="path")data["outputPath"]=Data("wrong.rvt");if(kind=="length")data["length"]=Data(0L);
                    if(kind=="finish")data["result"]=Data(new ProbeModelResult(new(2,"wrong","wrong.rvt"),"failed",null,"bad",DateTimeOffset.UtcNow,DateTimeOffset.UtcNow));
                    list[at]=e with {Type=kind=="return"?"notReturned":e.Type,Data=Data(data)};
                });Check(!ParallelProbeReview.Evaluate(trial).Passed);
            }
        });
        yield return Case("Queued afterSave and final main inventory reject changed/missing/foreign documents", dir =>
        {
            foreach(var kind in new[]{"modified","worksets","central","final","extra"})
            {
                var trial=Path.Combine(dir,kind);var p=Setup(trial);Seed(p,1);Seed(p,2);Observe(p);
                Edit(trial,1,list=>
                {
                    if(kind is "final" or "extra")
                    {
                        var at=list.FindIndex(e=>e.Type=="sequenceDocumentsChecked");var docs=list[at].Data.GetProperty("documents").Deserialize<ProbeOpenDocument[]>(Contract.Json)!;
                        docs[0]=docs[0] with {PathName=Path.Combine(trial,"peer.rvt"),IsModified=true};
                        list[at]=list[at] with {Data=Data(new{documents=docs,missingSuccessfulModels=Array.Empty<int>()})};
                        if(kind=="extra"){at=list.FindIndex(e=>e.Type=="parallelQueueDocumentsChecked");list[at]=list[at] with {Data=Data(new{mainDocuments=3,linkedDocuments=0})};}
                    }
                    else
                    {
                        var at=list.FindLastIndex(e=>e.Type=="documentSnapshot"&&e.Stage=="afterSave");var data=list[at].Data.Deserialize<Dictionary<string,JsonElement>>(Contract.Json)!;
                        if(kind=="modified")data["isModified"]=Data(true);if(kind=="worksets")data["worksets"]=Data(new[]{new{isOpen=true}});if(kind=="central")data["centralPath"]=Data("RSN://revit/Test/other.rvt");list[at]=list[at] with {Data=Data(data)};
                    }
                });Check(!ParallelProbeReview.Evaluate(trial).Passed);
            }
        });
        yield return Case("A queued session result/completion must match checkpoint rows and terminal time", dir =>
        {
            foreach(var kind in new[]{"result","time","completion"})
            {
                var trial=Path.Combine(dir,kind);var p=Setup(trial);Seed(p,1);Seed(p,2);Observe(p);
                if(kind=="completion")Edit(trial,2,list=>{var at=list.FindIndex(e=>e.Type=="sequenceCompleted");list[at]=list[at] with {Data=Data(new{results=Array.Empty<ProbeModelResult>(),missingSuccessfulModels=Array.Empty<int>(),outcome="sequenceVerified"})};});
                else{var file=FileOf(trial,"session-2.result.json");var r=Contract.ReadJson<SessionResult>(file);Contract.WriteJson(file,kind=="result"?r with {Outcome="savedVerified"}:r with {FinishedUtc=DateTimeOffset.MinValue});}
                Check(!ParallelProbeReview.Evaluate(trial).Passed);
            }
        });
        yield return Case("Queue initialization and result timing cannot contradict the model events", dir =>
        {
            foreach(var kind in new[]{"sources","timing"})
            {
                var trial=Path.Combine(dir,kind);var p=Setup(trial);Seed(p,1);Seed(p,2);Observe(p);
                if(kind=="sources")Edit(trial,1,list=>{var at=list.FindIndex(e=>e.Type=="parallelQueueStarted");list[at]=list[at] with {Data=Data(new{documentsBefore=0,sequenceSources=p.Sources(2)})};});
                else
                {
                    var path=FileOf(trial,"session-1.sequence-progress.json");var cp=Contract.ReadJson<ParallelQueueCheckpoint>(path);var rows=cp.Results.ToArray();rows[0]=rows[0] with {FinishedUtc=rows[0].StartedUtc};Contract.WriteJson(path,cp with {Results=rows});
                    Edit(trial,1,list=>{var at=list.FindIndex(e=>e.Type=="sequenceModelFinished");list[at]=list[at] with {Data=Data(new{modelIndex=1,result=rows[0]})};});
                }
                Check(!ParallelProbeReview.Evaluate(trial).Passed);
            }
        });
        yield return Case("Queued RSN central comparison normalizes separators without filesystem conversion", dir =>
        {
            var p=Setup(dir);Seed(p,1);Seed(p,2);Observe(p);
            Edit(dir,2,list=>
            {
                for(var at=0;at<list.Count;at++)
                {
                    var e=list[at];if(e.Type=="documentSnapshot")
                    {var data=e.Data.Deserialize<Dictionary<string,JsonElement>>(Contract.Json)!;data["centralPath"]=Data(data["centralPath"].GetString()!.Replace("RSN://revit/","rsn://REVIT/").Replace('/','\\'));list[at]=e with {Data=Data(data)};}
                }
            });Check(ParallelProbeReview.Evaluate(dir).Passed);
        });
        yield return ("An unfinished first queue cannot inherit its peer's completion or checkpoint",()=>InDirectory(async dir=>
        {
            var p=Setup(dir);long ticks=0;bool peerStarted=false,released=false;string? fullEvents=null;ParallelQueueCheckpoint? cp=null;SessionResult? result=null;
            var r=await ParallelProbeRunner.Run(p,[Manifest(p,1),Manifest(p,2)],"synthetic.exe",180,new EventWriter(Path.Combine(dir,"_logs"),p.RunId,"parallel-monitor"),new StringWriter(),default,
                (m,_)=>
                {
                    Seed(p,m.SessionIndex);
                    if(m.SessionIndex==1)
                    {
                        var file=FileOf(dir,"session-1.events.jsonl");fullEvents=File.ReadAllText(file);var all=EventReader.Read(file).Events.ToList();var last=all.FindIndex(e=>e.Type=="sequenceModelFinished");Write(dir,1,all.Take(last+1));
                        cp=Contract.ReadJson<ParallelQueueCheckpoint>(FileOf(dir,"session-1.sequence-progress.json"));Contract.WriteJson(FileOf(dir,"session-1.sequence-progress.json"),cp with {Results=[cp.Results[0]],IsComplete=false,AllSavesVerified=false});
                        result=Contract.ReadJson<SessionResult>(FileOf(dir,"session-1.result.json"));File.Delete(FileOf(dir,"session-1.result.json"));
                    }
                    else peerStarted=true;
                    return new FakeProcess(1000+m.SessionIndex);
                },()=>ticks,()=>
                {
                    ticks+=1000;
                    if(peerStarted&&!released&&ticks>=5000)
                    {
                        Check(Contract.ReadJson<ParallelQueueCheckpoint>(FileOf(dir,"session-1.sequence-progress.json")).Results.Length==1&&Contract.ReadJson<ParallelQueueCheckpoint>(FileOf(dir,"session-2.sequence-progress.json")).Results.Length==2);
                        File.WriteAllText(FileOf(dir,"session-1.events.jsonl"),fullEvents);Contract.WriteJson(FileOf(dir,"session-1.sequence-progress.json"),cp!);Contract.WriteJson(FileOf(dir,"session-1.result.json"),result!);released=true;
                    }
                    return Task.CompletedTask;
                });
            Check(released&&r.Passed&&r.Sessions.All(x=>x.Models.Length==2));
        }));
        yield return ("A failed queue does not prevent the peer queue from completing",()=>InDirectory(async dir=>
        {
            var p=Setup(dir);long ticks=0;var processes=new List<FakeProcess>();
            var r=await ParallelProbeRunner.Run(p,[Manifest(p,1),Manifest(p,2)],"synthetic.exe",180,new EventWriter(Path.Combine(dir,"_logs"),p.RunId,"parallel-monitor"),new StringWriter(),default,
                (m,_)=>{Seed(p,m.SessionIndex);if(m.SessionIndex==1){var path=FileOf(dir,"session-1.result.json");var result=Contract.ReadJson<SessionResult>(path);Contract.WriteJson(path,result with {Outcome="sequenceIncomplete",Error="synthetic first save failed"});}var f=new FakeProcess(1000+m.SessionIndex);processes.Add(f);return f;},()=>ticks,()=>{ticks+=1000;return Task.CompletedTask;});
            Check(!r.Passed&&!r.Sessions[0].Passed&&r.Sessions[1].Passed&&r.Sessions[1].Models.Length==2&&processes.All(f=>f.Disposed&&!f.HasExited));
        }));
        yield return ("Two real synthetic OS children each publish two-model checkpoints and remain alive through review",()=>InDirectory(async dir=>
        {
            var p=Setup(dir);var originals=new List<Process>();
            try
            {
                var r=await ParallelProbeRunner.Run(p,[Manifest(p,1),Manifest(p,2)],"synthetic.exe",10,new EventWriter(Path.Combine(dir,"_logs"),p.RunId,"parallel-monitor"),new StringWriter(),default,(m,path)=>
                {
                    var psi=new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH")??Environment.ProcessPath!) {UseShellExecute=false};
                    psi.ArgumentList.Add(typeof(ParallelQueueProbeTests).Assembly.Location);psi.ArgumentList.Add("--synthetic-parallel-child");psi.Environment[Contract.ManifestVariable]=path;psi.Environment[Contract.TokenVariable]=m.Token;
                    var proc=Process.Start(psi)!;originals.Add(proc);return new NativeProbeProcess(Process.GetProcessById(proc.Id));
                });
                Check(r.Passed&&r.Queued&&r.Sessions.All(s=>s.Models.Length==2)&&originals.Count==2&&originals.All(x=>!x.HasExited));
                foreach(var i in new[]{1,2})Check(File.Exists(FileOf(dir,$"session-{i}.sequence-progress.json")));
            }
            finally
            {
                File.WriteAllText(Path.Combine(dir,"synthetic-release"),"release");
                foreach(var process in originals){await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(25));Check(process.ExitCode==0);process.Dispose();}
            }
        }));
    }

    public static async Task<int> SyntheticChild(SessionManifest m)
    {
        using var current=Process.GetCurrentProcess();var p=ParallelProbePlan.Load(m.RunDirectory);
        Seed(p,m.SessionIndex,current.Id,new DateTimeOffset(current.StartTime.ToUniversalTime()),true);
        var until=Stopwatch.StartNew();while(!File.Exists(Path.Combine(m.RunDirectory,"synthetic-release"))&&until.Elapsed<TimeSpan.FromSeconds(20))await Task.Delay(20);
        return 0;
    }
    internal static ParallelProbePlan Setup(string dir, bool threeProcesses = false, bool background = false)
    {
        Directory.CreateDirectory(Path.Combine(dir,"_logs"));var p=ParallelProbePlan.Create(Guid.NewGuid().ToString("N"),dir,true,threeProcesses,background);
        Contract.WriteJson(FileOf(dir,"run-plan.json"),new{runId=p.RunId,buildId=p.BuildId,operation=p.JobOperation,runDirectory=dir});Contract.WriteJson(FileOf(dir,"parallel-plan.json"),p);
        foreach(var i in Enumerable.Range(1,p.SessionCount)){var m=p.Manifest(i);Contract.WriteJson(FileOf(dir,m.SessionName+".manifest.json"),m);}return p;
    }
    internal static void Seed(ParallelProbePlan p,int slot,int? actualPid=null,DateTimeOffset? started=null,bool claimNew=false,bool relinquish=false)
    {
        var mode=p.Batch?.Mode??"local";var detach=mode=="detach";var audit=p.Batch?.Audit??false;var all=p.Batch?.OpenAllWorksets??false;
        var pid=actualPid??1000+slot;var start=started??FakeProcess.Started;var m=Manifest(p,slot);var prefix=m.SessionName;var identity=new ProcessIdentity(pid,start);
        if(!claimNew)Contract.WriteJson(FileOf(p.RunDirectory,prefix+".pid.json"),identity);
        if(claimNew)SessionClaim.Write(m,pid,start);else Contract.WriteJson(FileOf(p.RunDirectory,prefix+".claim.json"),new SessionClaim(p.RunId,slot,p.BuildId,pid,start));
        var journal=Path.Combine(p.RunDirectory,"journal-queue-"+slot+".txt");File.WriteAllText(journal,"SYNTHETIC QUEUE JOURNAL "+slot);
        var models=p.Batch != null ? BatchLocal.Models(p,slot,"Ewg") : new ProbeQueue(p.Sources(slot),"Ewg").Models.ToArray();var rows=new List<ProbeModelResult>();var events=new List<DiagnosticEvent>();
        void E(string type,string stage,object data)=>events.Add(new(1,p.BuildId,p.RunId,slot,prefix,pid,events.Count+1,DateTimeOffset.UtcNow,events.Count,type,stage,Data(data)));
        E("bootstrapValidated","bootstrap",new{pid,fileVersion=Contract.RevitVersion,synthetic=true});
        if(p.DialogRules != null){var rules=p.DialogRules.Parse().Rules;E("dialogRulesLoaded","rules",new{p.DialogRules.Sha256,ruleCount=rules.Length,enabledRuleIds=rules.Where(r=>r.Enabled).Select(r=>r.Id).ToArray()});}
        E("externalEventRaised","scheduler",new{result="Accepted"});E("ready","ExternalEvent.Execute",new{pid,buildId=p.BuildId,journalPath=journal,username="Ewg"});
        E("parallelQueueStarted","queue",new{documentsBefore=0,sequenceSources=p.Sources(slot)});E("sequencePlanned","queue",new{models,revitUser="Ewg",automaticDialogActions=p.DialogRules != null});
        foreach(var model in models)
        {
            if(model.Index>1)E("externalEventRaised","scheduler",new{result="Accepted"});
            var begin=DateTimeOffset.UtcNow;var path=Path.Combine(p.RunDirectory,model.OutputFileName);
            E("sequenceModelStarting","queue",new{modelIndex=model.Index,sourcePath=model.SourcePath,model.OutputFileName});
            if(p.Batch != null) E("batchOutputReserved","output",BatchLocal.ReserveOutput(p,slot,model.Index,"Ewg"));
            E("options","open",new{modelIndex=model.Index,sourcePath=model.SourcePath,outputPath=path,revitUser="Ewg",mode,audit,openAllWorksets=all,automaticDialogActions=p.DialogRules != null,overwrite=false,detachAndPrompt=false});
            foreach(var api in detach?new[]{"OpenAndActivateDocument","SaveAs"}:new[]{"CreateNewLocal","OpenAndActivateDocument","Save"}){if(api=="SaveAs")E("saveAsOptions","SaveAs",new{modelIndex=model.Index,outputPath=path,saveAsCentral=true,overwriteExistingFile=false,openWorksetsDefault=all?"AllWorksets":"AllEditable",detachFromCentral="DetachAndPreserveWorksets"});E("apiStarting",api,new{modelIndex=model.Index,outputPath=path});
                var rule=p.DialogRules?.Parse().Rules.SingleOrDefault(r=>r.Enabled&&r.DialogId=="TaskDialog_Unresolved_References");
                if(api=="OpenAndActivateDocument"&&rule!=null)
                {
                    var actionId=Guid.NewGuid().ToString("N");
                    E("dialogActionRequested",api,new{actionId,ruleId=rule.Id,rulesSha256=p.DialogRules!.Sha256,dialogId=rule.DialogId,resultCode=rule.Result,action=rule.Action,argsType="TaskDialogShowingEventArgs",modelIndex=model.Index,sourcePath=model.SourcePath,outputPath=path,message="synthetic missing links"});
                    E("dialogActionResult",api,new{actionId,ruleId=rule.Id,rulesSha256=p.DialogRules!.Sha256,dialogId=rule.DialogId,resultCode=rule.Result,modelIndex=model.Index,sourcePath=model.SourcePath,outputPath=path,accepted=true,exception=(string?)null});
                }
                E("apiReturned",api,new{modelIndex=model.Index,outputPath=path,elapsedMs=1});}
            E("documentSnapshot","afterSave",new{modelIndex=model.Index,pathName=path,centralPath=detach?path:model.SourcePath,isWorkshared=true,isDetached=false,isModified=false,isReadOnly=false,worksets=new[]{new{isOpen=all,owner=detach&&relinquish?"Ewg":"",isEditable=detach&&relinquish}}});
            if(detach&&relinquish)
            {
                E("apiStarting","RelinquishOwnership",new{modelIndex=model.Index,outputPath=path});E("apiReturned","RelinquishOwnership",new{modelIndex=model.Index,outputPath=path,elapsedMs=1});
                E("documentSnapshot","afterRelinquish",new{modelIndex=model.Index,pathName=path,centralPath=path,isWorkshared=true,isDetached=false,isModified=false,isReadOnly=false,worksets=new[]{new{isOpen=all,owner="",isEditable=false}}});
            }
            E("modelVerified","verification",new{modelIndex=model.Index,outputPath=path,length=1234});
            var result=new ProbeModelResult(model,"savedVerified",path,null,begin,DateTimeOffset.UtcNow);rows.Add(result);E("sequenceModelFinished","queue",new{modelIndex=model.Index,result});
        }
        Contract.WriteJson(FileOf(p.RunDirectory,prefix+".sequence-progress.json"),new ParallelQueueCheckpoint(p.RunId,slot,models,rows.ToArray(),true,true));
        var docs=models.Select(model=>new ProbeOpenDocument(model.OutputFileName[..^4],Path.Combine(p.RunDirectory,model.OutputFileName),false,false,false,true,detach?Path.Combine(p.RunDirectory,model.OutputFileName):model.SourcePath,false)).ToArray();
        E("sequenceDocumentsChecked","verification",new{documents=docs,missingSuccessfulModels=Array.Empty<int>()});E("parallelQueueDocumentsChecked","verification",new{mainDocuments=models.Length,linkedDocuments=0});E("sequenceCompleted","finished",new{results=rows,missingSuccessfulModels=Array.Empty<int>(),outcome="sequenceVerified"});
        Write(p.RunDirectory,slot,events);Contract.WriteJson(FileOf(p.RunDirectory,prefix+".result.json"),new SessionResult(p.RunId,slot,"sequenceVerified",null,null,DateTimeOffset.UtcNow));
    }
    private static void Observe(ParallelProbePlan p)
    {
        var log=new EventWriter(Path.Combine(p.RunDirectory,"_logs"),p.RunId,"parallel-monitor");foreach(var phase in new[]{"secondStarted","completed"})log.Write("parallelProcessesObserved","monitor",new{phase,bothAlive=true,pids=new[]{1001,1002}});
    }
    private sealed class FakeProcess(int pid):IProbeProcess
    {public static readonly DateTimeOffset Started=DateTimeOffset.UtcNow.AddMinutes(-1);public int Id=>pid;public DateTimeOffset StartedUtc=>Started;public bool HasExited=>false;public bool Disposed{get;private set;}public void Dispose()=>Disposed=true;}
    internal static SessionManifest Manifest(ParallelProbePlan p,int slot)=>Contract.ReadJson<SessionManifest>(FileOf(p.RunDirectory,$"session-{slot}.manifest.json"));
    private static string FileOf(string dir,string name)=>Path.Combine(dir,"_logs",name);
    private static JsonElement Data(object data)=>JsonSerializer.SerializeToElement(data,Contract.Json);
    internal static void Edit(string dir,int slot,Action<List<DiagnosticEvent>> mutate)
    {var list=EventReader.Read(FileOf(dir,$"session-{slot}.events.jsonl")).Events.ToList();mutate(list);Write(dir,slot,list.Select((e,i)=>e with {Sequence=i+1}));}
    private static void Write(string dir,int slot,IEnumerable<DiagnosticEvent> events)=>File.WriteAllLines(FileOf(dir,$"session-{slot}.events.jsonl"),events.Select(e=>JsonSerializer.Serialize(e,Contract.Json)));
    private static void Check(bool value){if(!value)throw new Exception("Parallel queue assertion failed");}
    private static void Throws(Action action){try{action();}catch(Exception ex)when(ex is IOException or InvalidDataException){return;}throw new Exception("Expected queue rejection");}
    private static (string Name,Func<Task> Run) Case(string name,Action<string> run)=>(name,()=>InDirectory(dir=>{run(dir);return Task.CompletedTask;}));
    private static async Task InDirectory(Func<string,Task> run){var dir=Path.Combine(Path.GetTempPath(),"RevitBatch-queue-test-"+Guid.NewGuid().ToString("N"));try{await run(dir);}finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}}
}
