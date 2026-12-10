using System.Diagnostics;
using System.Text;
using System.Text.Json;
using RevitBatch.Core;
using RevitBatch.Launcher;

internal static class BatchLocalTests
{
    private static readonly DateTimeOffset Started = new(2026, 10, 21, 10, 11, 12, TimeSpan.FromHours(5));
    private const string Input = "RSN://a/A/x.rvt\n\nRSN://a/B/x.rvt\nRSN://a/z.rvt\nRSN://a/t.rvt\n\nRSN://a/C/x.rvt\nRSN://a/y.rvt";
    public static IEnumerable<(string Name, Func<Task> Run)> Cases()
    {
        yield return Case("List execution freezes global suffixes across variable groups before actual username resolution", dir =>
        {
            var p=Setup(dir); p.Validate();
            Check(p.SessionCount==3 && p.Sessions.Select(s=>s.SequenceSources!.Length).SequenceEqual(new[]{1,3,2}));
            Check(BatchLocal.Models(p,1,"Ewg")[0].OutputFileName=="x_Ewg.rvt");
            Check(BatchLocal.Models(p,2,"Ewg")[0].OutputFileName=="x_Ewg_02.rvt" && BatchLocal.Models(p,3,"Ewg")[0].OutputFileName=="x_Ewg_03.rvt");
            Check(BatchLocal.Models(p,3,null)[0].OutputFileName=="x_Windows_03.rvt");
            foreach(var i in Enumerable.Range(1,3)){var m=p.Manifest(i);m.Validate(m.Token,Contract.BuildId,FileOf(p,m.SessionName+".manifest.json"));}
        });
        yield return Case("List bindings reject renamed outputs, changed options, source order, foreign roots and operation downgrade", dir =>
        {
            var p=Setup(dir);var b=p.Batch!;var g=b.Groups.ToArray();var ms=g[1].Models.ToArray();ms[0]=ms[0] with {EstimatedFileName="tampered.rvt"};g[1]=g[1] with {Models=ms};
            foreach(var bad in new[]{p with {Batch=b with {Groups=g}},p with {Batch=b with {Audit=true}},p with {Batch=b with {OpenAllWorksets=true}},
                p with {Batch=b with {RunDirectory=dir}},p with {Batch=b with {ListSha256="invalid"}},p with {Queued=false},p with {Background=true}}) Throws(bad.Validate);
            var m=p.Manifest(2);
            foreach(var bad in new[]{m with {Operation=ParallelQueueProbe.ThreeOperation},m with {SequenceSources=m.SequenceSources.Reverse().ToArray()},m with {Mode="detach"},m with {SessionIndex=4}})
                Throws(()=>bad.Validate(bad.Token,Contract.BuildId,FileOf(p,m.SessionName+".manifest.json")));
        });
        yield return Case("Legacy fixed probes remain bounded and cannot gain arbitrary groups without a list plan", dir =>
        {
            var p=Setup(dir);
            Throws(()=>(p with {Batch=null}).Validate());
            Throws(()=>(p.Manifest(1) with {Operation="probe-sequence"}).Validate(p.Manifest(1).Token,Contract.BuildId));
        });
        yield return ("Variable 1/3/2 queues execute separate callbacks and export all six bound results",()=>InDirectory(async dir=>
        {
            var p=Setup(dir);var output=new StringWriter();var r=await Run(p,output);
            Check(r.Passed&&r.Batch&&r.Sessions.Select(s=>s.Models.Length).SequenceEqual(new[]{1,3,2}));
            Check(output.ToString().Contains("3/3")&&!output.ToString().Contains("3/2"));
            var report=File.ReadAllText(ReportExporter.Export(p.RunDirectory));Check(report.Contains("Обработка списка подтверждена")&&report.Contains("session-3.sequence-progress.json")&&report.Contains("ИТОГИ МОДЕЛЕЙ ПАКЕТА"));
            foreach(var m in p.Sessions.Select(s=>p.Manifest(s.SessionIndex)))Check(!report.Contains(m.Token));
            Check(Directory.GetFiles(Path.Combine(p.RunDirectory,"_logs","output-claims")).Length==6);
        }));
        yield return ("Incomplete or missing session never promotes partial saved rows to confirmed",()=>InDirectory(async dir=>
        {
            var p=Setup(dir); var good=await Run(p,new StringWriter()); Check(good.Passed);
            var partial=good.Sessions[1] with { Passed=false, Models=good.Sessions[1].Models.Take(1).ToArray() };
            var review=good with { Passed=false, Sessions=[good.Sessions[0], partial] };
            var summary=BatchOutcomeSummary.Create(p,review);
            Check(summary.Planned==6&&summary.Confirmed==1&&summary.Unconfirmed==5);
            Check(summary.Sessions.Select(s=>s.Planned).SequenceEqual(new[]{1,3,2}));
            Check(summary.Sessions[1].Models.All(m=>m.Status=="unconfirmed"&&m.OutputPath==null));
            Check(summary.Sessions[2].Pid==null&&summary.Sessions[2].Unconfirmed==2);
            var duplicate=review with { Sessions=[good.Sessions[0],good.Sessions[0]] };
            Check(BatchOutcomeSummary.Create(p,duplicate).Confirmed==0);
        }));
        yield return Case("Interrupted batch retains a bound checkpoint as unverified diagnostic evidence", dir=>
        {
            var p=Setup(dir);foreach(var i in Enumerable.Range(1,p.SessionCount))ParallelQueueProbeTests.Seed(p,i);Observe(p);
            var file=FileOf(p,"session-2.sequence-progress.json");
            var checkpoint=Contract.ReadJson<ParallelQueueCheckpoint>(file);
            var failed=checkpoint.Results[0] with {Outcome="failed",OutputPath=null,Error="IOException: permission denied\nstack trace"};
            Contract.WriteJson(file,checkpoint with {Results=[failed],IsComplete=false,AllSavesVerified=false});
            File.Delete(FileOf(p,"session-2.result.json"));
            var review=ParallelProbeReview.Evaluate(p.RunDirectory);
            Check(!review.Sessions[1].Passed&&review.Sessions[1].Models.Length==1);
            var summary=BatchOutcomeSummary.Create(p,review);var model=summary.Sessions[1].Models[0];
            Check(model.Status=="unconfirmed"&&model.OutputPath==null&&model.ReportedOutcome=="failed"&&model.ReportedError=="IOException: permission denied");
            Check(summary.Sessions[1].Unconfirmed==3&&summary.Sessions[1].Models[1].ReportedOutcome==null);
            var report=File.ReadAllText(ReportExporter.Export(p.RunDirectory));
            Check(report.Contains("ИТОГИ МОДЕЛЕЙ ПАКЕТА")&&report.Contains("permission denied"));
            Contract.WriteJson(file,checkpoint with {RunId=Guid.NewGuid().ToString("N"),Results=[failed],IsComplete=false,AllSavesVerified=false});
            Check(ParallelProbeReview.Evaluate(p.RunDirectory).Sessions[1].Models.Length==0);
            Contract.WriteJson(file,checkpoint with {Results=[failed with {Model=failed.Model with {SourcePath="RSN://a/foreign.rvt"}}],IsComplete=false,AllSavesVerified=false});
            Check(ParallelProbeReview.Evaluate(p.RunDirectory).Sessions[1].Models.Length==0);
        });
        yield return ("One and five file groups are supported without a fixed process cap",()=>InDirectory(async dir=>
        {
            foreach(var n in new[]{1,5})
            {
                var p=Setup(Path.Combine(dir,n.ToString()),string.Join("\n\n",Enumerable.Range(1,n).Select(i=>$"RSN://a/m{i}.rvt")));
                var r=await Run(p,new StringWriter()); Check(r.Passed&&r.SessionCount==n&&r.Sessions.Length==n);
                if(n==5)Check(BatchOutputPlanner.Summary(p.Batch!,"checked",true).Contains("рекомендуется не более 4"));
            }
        }));
        yield return Case("Third callback and per-model reservation evidence are required by independent review", dir=>
        {
            foreach(var kind in new[]{"callback","claim","claimPath","claimOrder"})
            {
                var p=Setup(Path.Combine(dir,kind));foreach(var i in Enumerable.Range(1,p.SessionCount))ParallelQueueProbeTests.Seed(p,i);Observe(p);
                ParallelQueueProbeTests.Edit(p.RunDirectory,2,events=>
                {
                    var at=events.FindLastIndex(e=>e.Type==(kind=="callback"?"externalEventRaised":"batchOutputReserved"));var e=events[at];
                    if(kind is "callback" or "claim")events.RemoveAt(at);
                    else if(kind=="claimOrder"){events.RemoveAt(at);events.Add(e);}
                    else {var d=e.Data.Deserialize<Dictionary<string,JsonElement>>(Contract.Json)!;d["outputPath"]=JsonSerializer.SerializeToElement("wrong.rvt");events[at]=e with {Data=JsonSerializer.SerializeToElement(d,Contract.Json)};}
                });
                var r=ParallelProbeReview.Evaluate(p.RunDirectory);Check(!r.Passed&&!r.Sessions[1].Passed&&r.Sessions[0].Passed&&r.Sessions[2].Passed);
            }
        });
        yield return Case("Actual-user path overflow skips the long model and permits the next model", dir=>
        {
            var p=Setup(dir,"RSN://a/"+new string('m',45)+".rvt\nRSN://a/y.rvt");var user=new string('u',50);
            var q=new ProbeQueue(BatchLocal.Models(p,1,user));q.Advance(m=>BatchLocal.CheckRuntime(p,1,m.Index,user));q.Advance(m=>BatchLocal.CheckRuntime(p,1,m.Index,user));
            Check(q.IsComplete&&!q.Passed&&q.Results[0].Outcome=="failed"&&q.Results[1].Outcome=="savedVerified");
        });
        yield return Case("Actual numeric username aliases skip the later source without changing prelaunch ordinals", dir=>
        {
            var p=Setup(dir,"RSN://a/A/x.rvt\nRSN://a/B/x.rvt\n\nRSN://a/x_02.rvt\nRSN://a/y.rvt");
            Check(BatchLocal.CheckRuntime(p,1,1,"02").EndsWith("x_02.rvt"));
            Throws(()=>BatchLocal.CheckRuntime(p,2,1,"02"));Check(BatchLocal.CheckRuntime(p,2,2,"02").EndsWith("y_02.rvt"));
        });
        yield return Case("Changed Revit user cannot reserve a path different from the frozen queue filename", dir=>
        {
            var p=Setup(dir,"RSN://a/x.rvt");var model=BatchLocal.Models(p,1,"First")[0];
            Throws(()=>BatchLocal.ReserveOutput(p,1,1,"Second",model.OutputFileName));
            Check(!Directory.Exists(Path.Combine(p.RunDirectory,"_logs","output-claims")));
            BatchLocal.ReserveOutput(p,1,1,"First",model.OutputFileName);
        });
        yield return ("Output reservations are atomic and preserve existing RVT and backup targets",()=>InDirectory(async dir=>
        {
            var p=Setup(dir,"RSN://a/x.rvt");
            var trials=await Task.WhenAll(Enumerable.Range(0,2).Select(_=>Task.Run(()=>{try{BatchLocal.ReserveOutput(p,1,1,"Ewg");return true;}catch(IOException){return false;}})));
            Check(trials.Count(x=>x)==1);
            var path=BatchLocal.CheckRuntime(p,1,1,"Ewg");File.WriteAllText(path,"keep existing RVT");Throws(()=>BatchLocal.ReserveOutput(p,1,1,"Ewg"));Check(File.ReadAllText(path)=="keep existing RVT");
        }));
        yield return Case("Existing result and backup directory are rejected without modifying their contents", dir=>
        {
            var p=Setup(dir,"RSN://a/x.rvt");var path=BatchLocal.CheckRuntime(p,1,1,"Ewg");var backup=BatchOutputPlanner.Measure(p.RunDirectory,"x_Ewg.rvt").BackupDirectory;
            Directory.CreateDirectory(backup);File.WriteAllText(Path.Combine(backup,"keep.txt"),"keep");Throws(()=>BatchLocal.CheckRuntime(p,1,1,"Ewg"));
            Check(File.ReadAllText(Path.Combine(backup,"keep.txt"))=="keep");Directory.Delete(backup,true);
            File.WriteAllText(path,"keep RVT");Throws(()=>BatchLocal.CheckRuntime(p,1,1,"Ewg"));Check(File.ReadAllText(path)=="keep RVT");
        });
        yield return ("Final refusal and EOF never call the native executor or create a result folder",()=>InDirectory(async dir=>
        {
            foreach(var answer in new[]{"2\n",""})
            {
                var folder=Path.Combine(dir,answer.Length.ToString());Directory.CreateDirectory(folder);var list=Path.Combine(folder,"list.txt");File.WriteAllText(list,Input);
                var settings=Path.Combine(folder,"settings.json");Contract.WriteJson(settings,new Settings());var called=false;var output=new StringWriter();
                var code=await PrepareRunCommand.Run(list,new StringReader(folder+"\n"+answer),output,Path.Combine(folder,"logs"),settingsPath:settings,profileDirectory:Path.Combine(folder,"profile"),
                    inspect:_=>new(true,"Revit.exe",Contract.RevitVersion),check:(doc,_,_,_)=>Task.FromResult(Checked(doc)),execute:_=>{called=true;return Task.FromResult(0);});
                Check(code==1&&!called&&!Directory.GetDirectories(folder,"Revit_Batch_*").Any()&&output.ToString().Contains("Начать обработку?"));
            }
        }));
        yield return ("Confirmed file execution writes the complete plan and every manifest before first child",()=>InDirectory(async dir=>
        {
            var list=Path.Combine(dir,"list.txt");File.WriteAllText(list,Input);var bytes=File.ReadAllBytes(list);var settings=Path.Combine(dir,"settings.json");Contract.WriteJson(settings,new Settings());var output=new StringWriter();var calls=0;
            var code=await PrepareRunCommand.Run(list,new StringReader(dir+"\n1\n"),output,Path.Combine(dir,"logs"),settingsPath:settings,profileDirectory:Path.Combine(dir,"profile"),startedLocal:Started,
                inspect:_=>new(true,"Revit.exe",Contract.RevitVersion),check:(doc,_,_,_)=>{File.WriteAllText(list,"RSN://a/changed.rvt");return Task.FromResult(Checked(doc));},execute:ctx=>BatchLocalCommand.Launch(ctx,output,async (p,m,log)=>
                {
                    calls++;Check(m.Length==3&&m.All(x=>File.Exists(FileOf(p,x.SessionName+".manifest.json")))) ;
                    Check(bytes.SequenceEqual(File.ReadAllBytes(FileOf(p,"list.txt"))));
                    Check(!File.Exists(FileOf(p,"prepared-plan.json")));return await Run(p,output,log);
                }));
            Check(code==0&&calls==1&&Directory.GetDirectories(dir,"Revit_Batch_*").Length==1);
            Check(output.ToString().Contains("Всего моделей: 6; подтверждено: 6; не подтверждено: 0"));
            Check(!output.ToString().Contains("Сохранить подготовленный план?"));
        }));
        yield return ("Occupied candidate after confirmation gets a new atomic folder and recalculated paths",()=>InDirectory(async dir=>
        {
            var ctx=Context(dir);Directory.CreateDirectory(ctx.Plan.RunDirectory);File.WriteAllText(Path.Combine(ctx.Plan.RunDirectory,"keep.txt"),"keep");var output=new StringWriter();
            Check(await BatchLocalCommand.Launch(ctx,output,(p,m,log)=>Run(p,output,log))==0);
            Check(output.ToString().Contains("занята")&&File.ReadAllText(Path.Combine(ctx.Plan.RunDirectory,"keep.txt"))=="keep");
            var location=Contract.ReadJson<RunLocation>(Path.Combine(ctx.Directory,"_logs","run-location.json"));Check(location.RunDirectory.EndsWith("_02"));
            var p=ParallelProbePlan.Load(location.RunDirectory);Check(p.Batch!.Groups.SelectMany(g=>g.Models).All(m=>m.Paths.ResultPath.StartsWith(location.RunDirectory)));
            Check(File.ReadAllText(ReportExporter.Export(ctx.Directory)).Contains("Обработка списка подтверждена"));
        }));
        yield return ("A longer allocated suffix can reject paths before any process starts",()=>InDirectory(async dir=>
        {
            var ctx=Context(dir);var limit=ctx.Plan.Groups.SelectMany(g=>g.Models).Max(m=>m.Paths.BackupFileLength);ctx=ctx with {Plan=ctx.Plan with {MaxResultPathLength=limit}};
            Directory.CreateDirectory(ctx.Plan.RunDirectory);var called=false;
            Check(await BatchLocalCommand.Launch(ctx,new StringWriter(),(_,_,_)=>{called=true;throw new Exception("must not run");})==1&&!called);
            var location=Contract.ReadJson<RunLocation>(Path.Combine(ctx.Directory,"_logs","run-location.json"));Check(!Directory.GetFiles(Path.Combine(location.RunDirectory,"_logs"),"*.manifest.json").Any());
        }));
        yield return ("Cancellation after first start preserves that child and records every unstarted session",()=>InDirectory(async dir=>
        {
            var p=Setup(dir);using var stop=new CancellationTokenSource();var children=new List<Fake>();long ticks=0;
            var r=await ParallelProbeRunner.Run(p,p.Sessions.Select(s=>ParallelQueueProbeTests.Manifest(p,s.SessionIndex)).ToArray(),"synthetic.exe",180,new EventWriter(Path.Combine(p.RunDirectory,"_logs"),p.RunId,"parallel-monitor"),new StringWriter(),stop.Token,
                (m,_)=>{ParallelQueueProbeTests.Seed(p,m.SessionIndex);var f=new Fake(1000+m.SessionIndex);children.Add(f);stop.Cancel();return f;},()=>ticks,()=>{ticks+=1000;return Task.CompletedTask;});
            Check(!r.Passed&&children.Count==1&&children[0].Disposed&&!children[0].HasExited);
            foreach(var i in new[]{2,3})Check(File.ReadAllText(FileOf(p,$"session-{i}.launch-failure.json")).Contains("сеанс не запущен: окно Launcher закрыто"));
            var summary=BatchOutcomeSummary.Create(p,r);
            Check(summary.Planned==6&&summary.Unconfirmed>=5&&summary.Sessions[1].Unconfirmed==3&&summary.Sessions[2].Unconfirmed==2);
            var report=File.ReadAllText(ReportExporter.Export(p.RunDirectory));
            Check(report.Contains("ИТОГИ МОДЕЛЕЙ ПАКЕТА")&&report.Contains("\"unconfirmed\""));
        }));
        yield return ("Exited session is identified without claiming success and later sessions continue",()=>InDirectory(async dir=>
        {
            foreach (var afterReady in new[]{false,true})
            {
                var p=Setup(Path.Combine(dir,afterReady?"ready":"early"),"RSN://a/x.rvt\n\nRSN://a/y.rvt");
                var output=new StringWriter();long ticks=0;var calls=0;
                var r=await ParallelProbeRunner.Run(p,p.Sessions.Select(s=>ParallelQueueProbeTests.Manifest(p,s.SessionIndex)).ToArray(),"synthetic.exe",180,new EventWriter(Path.Combine(p.RunDirectory,"_logs"),p.RunId,"parallel-monitor"),output,default,
                    (m,_)=>{calls++;if(m.SessionIndex==2||afterReady){ParallelQueueProbeTests.Seed(p,m.SessionIndex);if(m.SessionIndex==1)File.Delete(FileOf(p,"session-1.result.json"));}return new Fake(1000+m.SessionIndex){Exited=m.SessionIndex==1};},()=>ticks,()=>{ticks+=1000;return Task.CompletedTask;});
                Check(calls==2&&!r.Passed&&!r.Sessions[0].Passed&&r.Sessions[1].Passed);
                var events=ParallelProbeReview.Events(p.RunDirectory,p.RunId,"parallel-monitor");
                var exited=events.Single(e=>e.Type=="parallelProcessExitedWithoutResult");
                Check(exited.Data.GetProperty("sessionIndex").GetInt32()==1&&exited.Data.GetProperty("pid").GetInt32()==1001&&exited.Data.GetProperty("readyObserved").GetBoolean()==afterReady);
                Check(output.ToString().Contains("завершился до итогового файла")&&!output.ToString().Contains(" — Готово"));
                if(afterReady)Check(output.ToString().Contains("Сохранение записано; ожидается проверка сеанса"));
                var summary=BatchOutcomeSummary.Create(p,r);Check(summary.Sessions[0].Confirmed==0&&summary.Sessions[1].Confirmed==1);
                Check(summary.Sessions[0].Reason!=null&&summary.Sessions[0].Reason!.Contains(afterReady?"после наблюдения готовности":"до наблюдения готовности"));
                Check(File.ReadAllText(ReportExporter.Export(p.RunDirectory)).Contains(summary.Sessions[0].Reason!));
                var monitorPath=FileOf(p,"parallel-monitor.events.jsonl");var original=File.ReadAllText(monitorPath);
                File.WriteAllText(monitorPath,original.Replace("\"pid\":1001", "\"pid\":9999"));
                Check(BatchOutcomeSummary.Create(p,r).Sessions[0].Reason==null);
            }
        }));
        yield return ("A result already written is not reported as an exit without a result",()=>InDirectory(async dir=>
        {
            var p=Setup(dir,"RSN://a/x.rvt"); var output=new StringWriter();long ticks=0;
            await ParallelProbeRunner.Run(p,[ParallelQueueProbeTests.Manifest(p,1)],"synthetic.exe",180,new EventWriter(Path.Combine(p.RunDirectory,"_logs"),p.RunId,"parallel-monitor"),output,default,
                (m,_)=>{ParallelQueueProbeTests.Seed(p,1);return new Fake(1001){Exited=true};},()=>ticks,()=>{ticks+=1000;return Task.CompletedTask;});
            Check(!ParallelProbeReview.Events(p.RunDirectory,p.RunId,"parallel-monitor").Any(e=>e.Type=="parallelProcessExitedWithoutResult"));
            Check(!output.ToString().Contains("завершился до итогового файла"));
        }));
        yield return ("Interrupted save reports a bound unreturned API without confirming its model",()=>InDirectory(async dir=>
        {
            var p=Setup(dir,"RSN://a/x.rvt\nRSN://a/y.rvt\n\nRSN://a/z.rvt");var output=new StringWriter();long ticks=0;
            var r=await ParallelProbeRunner.Run(p,p.Sessions.Select(s=>ParallelQueueProbeTests.Manifest(p,s.SessionIndex)).ToArray(),"synthetic.exe",180,new EventWriter(Path.Combine(p.RunDirectory,"_logs"),p.RunId,"parallel-monitor"),output,default,
                (m,_)=>{ParallelQueueProbeTests.Seed(p,m.SessionIndex);if(m.SessionIndex==1){var cp=FileOf(p,"session-1.sequence-progress.json");var c=Contract.ReadJson<ParallelQueueCheckpoint>(cp);Contract.WriteJson(cp,c with {Results=[],IsComplete=false,AllSavesVerified=false});File.Delete(FileOf(p,"session-1.result.json"));ParallelQueueProbeTests.Edit(p.RunDirectory,1,es=>{var at=es.FindIndex(e=>e.Type=="apiStarting"&&e.Stage=="Save");es.RemoveRange(at+1,es.Count-at-1);});}return new Fake(1000+m.SessionIndex){Exited=m.SessionIndex==1};},()=>ticks,()=>{ticks+=1000;return Task.CompletedTask;});
            var summary=BatchOutcomeSummary.Create(p,r);var api=summary.Sessions[0].InterruptedApi;
            Check(api is {ModelIndex:1,Stage:"Save",SourcePath:"RSN://a/x.rvt"}&&summary.Sessions[0].Confirmed==0&&summary.Sessions[1].Confirmed==1);
            Check(File.ReadAllText(ReportExporter.Export(p.RunDirectory)).Contains("\"stage\": \"Save\""));
            var eventFile=FileOf(p,"session-1.events.jsonl");var original=File.ReadAllText(eventFile);
            ParallelQueueProbeTests.Edit(p.RunDirectory,1,es=>{var at=es.FindIndex(e=>e.Type=="apiStarting"&&e.Stage=="Save");es[at]=es[at] with {Pid=9999};});
            Check(BatchOutcomeSummary.Create(p,r).Sessions[0].InterruptedApi==null);
            File.WriteAllText(eventFile,original);
            ParallelQueueProbeTests.Edit(p.RunDirectory,1,es=>{var at=es.FindIndex(e=>e.Type=="apiStarting"&&e.Stage=="Save");es[at]=es[at] with {Stage="SaveAs"};});
            Check(BatchOutcomeSummary.Create(p,r).Sessions[0].InterruptedApi==null);
            File.WriteAllText(eventFile,original);
            ParallelQueueProbeTests.Edit(p.RunDirectory,1,es=>{var at=es.FindIndex(e=>e.Type=="apiStarting"&&e.Stage=="Save");es[at]=es[at] with {Data=JsonSerializer.SerializeToElement(new {modelIndex=1,outputPath="wrong.rvt"},Contract.Json)};});
            Check(BatchOutcomeSummary.Create(p,r).Sessions[0].InterruptedApi==null);
        }));
        yield return ("A result appearing as the process exits is not reported missing",()=>InDirectory(async dir=>
        {
            var p=Setup(dir,"RSN://a/x.rvt\n\nRSN://a/y.rvt");var output=new StringWriter();long ticks=0;
            await ParallelProbeRunner.Run(p,p.Sessions.Select(s=>ParallelQueueProbeTests.Manifest(p,s.SessionIndex)).ToArray(),"synthetic.exe",180,new EventWriter(Path.Combine(p.RunDirectory,"_logs"),p.RunId,"parallel-monitor"),output,default,
                (m,_)=>{ParallelQueueProbeTests.Seed(p,m.SessionIndex);if(m.SessionIndex!=1)return new Fake(1002);var path=FileOf(p,"session-1.result.json");var bytes=File.ReadAllBytes(path);File.Delete(path);return new ExitWithResult(1001,path,bytes);},()=>ticks,()=>{ticks+=1000;return Task.CompletedTask;});
            Check(!ParallelProbeReview.Events(p.RunDirectory,p.RunId,"parallel-monitor").Any(e=>e.Type=="parallelProcessExitedWithoutResult"));
            Check(!output.ToString().Contains("завершился до итогового файла"));
        }));
        yield return ("A renewed in-memory token cannot start a child against a different stored manifest",()=>InDirectory(async dir=>
        {
            var p=Setup(dir);var starts=0;var rejected=false;
            try{await ParallelProbeRunner.Run(p,p.Sessions.Select(s=>p.Manifest(s.SessionIndex)).ToArray(),"synthetic.exe",180,new EventWriter(Path.Combine(p.RunDirectory,"_logs"),p.RunId,"parallel-monitor"),new StringWriter(),default,
                (_,_)=>{starts++;throw new Exception("must not start");});}catch(InvalidDataException){rejected=true;}
            Check(rejected&&starts==0);
        }));
        yield return ("An installation guard failure before REST cannot be bypassed as unavailable REST",()=>InDirectory(async dir=>
        {
            var list=Path.Combine(dir,"list.txt");File.WriteAllText(list,Input);var settings=Path.Combine(dir,"settings.json");Contract.WriteJson(settings,new Settings());var guards=0;var output=new StringWriter();var native=false;
            var code=await PrepareRunCommand.Run(list,new StringReader("2\n"),output,Path.Combine(dir,"logs"),settingsPath:settings,profileDirectory:Path.Combine(dir,"profile"),
                inspect:_=>new(true,"Revit.exe",Contract.RevitVersion),check:(_,_,_,_)=>throw new Exception("REST must not run"),
                execute:_=>{native=true;return Task.FromResult(0);},additionalGuard:_=>{if(++guards==2)throw new InvalidDataException("installation gate failed");});
            Check(code==1&&!native&&guards==2&&!output.ToString().Contains("Продолжить без проверки")&&!Directory.GetDirectories(dir,"Revit_Batch_*").Any());
        }));
        yield return ("Two real helper processes execute file-defined 1/3 queues and survive handle disposal",()=>InDirectory(async dir=>
        {
            var p=Setup(dir,"RSN://a/x.rvt\n\nRSN://a/y.rvt\nRSN://a/z.rvt\nRSN://a/t.rvt");var children=new List<Process>();
            try
            {
                var result=await ParallelProbeRunner.Run(p,p.Sessions.Select(s=>ParallelQueueProbeTests.Manifest(p,s.SessionIndex)).ToArray(),"synthetic.exe",10,new EventWriter(Path.Combine(p.RunDirectory,"_logs"),p.RunId,"parallel-monitor"),new StringWriter(),default,(m,path)=>
                {
                    var psi=new ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=false};psi.ArgumentList.Add(typeof(BatchLocalTests).Assembly.Location);psi.ArgumentList.Add("--synthetic-parallel-child");psi.Environment[Contract.ManifestVariable]=path;psi.Environment[Contract.TokenVariable]=m.Token;
                    var process=Process.Start(psi)!;children.Add(process);return new NativeProbeProcess(Process.GetProcessById(process.Id));
                });
                Check(result.Passed&&result.Sessions.Select(s=>s.Models.Length).SequenceEqual(new[]{1,3})&&children.All(c=>!c.HasExited));
                var resources = BatchResourceReview.Review(p.RunDirectory);
                Check(resources.Status == "observed" && resources.Sessions.Length == 2 && resources.Sessions.All(x => x.OsPeakWorkingSetBytes > 0));
            }
            finally{File.WriteAllText(Path.Combine(p.RunDirectory,"synthetic-release"),"release");foreach(var c in children){await c.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(25));Check(c.ExitCode==0);c.Dispose();}}
        }));
    }
    private static ParallelProbePlan Setup(string dir,string input=Input)
    {
        Directory.CreateDirectory(dir);var doc=BatchListParser.Parse(Encoding.UTF8.GetBytes(input),Path.Combine(dir,"list.txt"));
        var output=BatchOutputPlanner.Create(doc,dir,Started,"local",false,false,"Windows");Check(output.Valid);var p=BatchLocal.Create(Guid.NewGuid().ToString("N"),output);
        Directory.CreateDirectory(Path.Combine(p.RunDirectory,"_logs"));Contract.WriteJson(FileOf(p,"run-plan.json"),new{runId=p.RunId,buildId=p.BuildId,operation=p.JobOperation,runDirectory=p.RunDirectory});
        Contract.WriteJson(FileOf(p,"parallel-plan.json"),p);foreach(var s in p.Sessions)Contract.WriteJson(FileOf(p,$"session-{s.SessionIndex}.manifest.json"),p.Manifest(s.SessionIndex));return p;
    }
    private static PreparationLaunch Context(string dir)
    {
        Directory.CreateDirectory(dir);var original=Path.Combine(dir,"original");Directory.CreateDirectory(Path.Combine(original,"_logs"));var doc=BatchListParser.Parse(Encoding.UTF8.GetBytes(Input),Path.Combine(dir,"list.txt"));
        var output=BatchOutputPlanner.Create(doc,dir,Started,"local",false,false,"Windows");var id=Guid.NewGuid().ToString("N");Contract.WriteJson(Path.Combine(original,"_logs","run-plan.json"),new{runId=id,buildId=Contract.BuildId});
        return new(id,original,doc,output,Checked(doc),new Settings(),default);
    }
    private static ListServerCheckResult Checked(BatchListDocument doc)=>new(doc.Groups.SelectMany(g=>g.Models.Select(m=>new ListModelCheck(g.SessionIndex,m.LineNumber,m.SourcePath,"found",null))).ToArray());
    private static Task<ParallelProbeReview> Run(ParallelProbePlan p,TextWriter output,EventWriter? monitor=null)
    {
        long ticks=0;return ParallelProbeRunner.Run(p,p.Sessions.Select(s=>ParallelQueueProbeTests.Manifest(p,s.SessionIndex)).ToArray(),"synthetic.exe",180,
            monitor??new EventWriter(Path.Combine(p.RunDirectory,"_logs"),p.RunId,"parallel-monitor"),output,default,
            (m,_)=>{ParallelQueueProbeTests.Seed(p,m.SessionIndex);return new Fake(1000+m.SessionIndex);},()=>ticks,()=>{ticks+=1000;return Task.CompletedTask;});
    }
    private static void Observe(ParallelProbePlan p){var log=new EventWriter(Path.Combine(p.RunDirectory,"_logs"),p.RunId,"parallel-monitor");foreach(var phase in new[]{"allStarted","completed"})log.Write("parallelProcessesObserved","monitor",new{phase,allAlive=true,sessionCount=p.SessionCount,pids=Enumerable.Range(1,p.SessionCount).Select(i=>1000+i).ToArray()});}
    private sealed class Fake(int pid):IProbeProcess{public int Id=>pid;public DateTimeOffset StartedUtc=>ParallelQueueProbeTests.SyntheticStarted;public bool Exited{get;init;}public bool HasExited=>Exited;public bool Disposed;public void Dispose()=>Disposed=true;}
    private sealed class ExitWithResult(int pid,string path,byte[] bytes):IProbeProcess{public int Id=>pid;public DateTimeOffset StartedUtc=>ParallelQueueProbeTests.SyntheticStarted;public bool HasExited{get{if(!File.Exists(path))File.WriteAllBytes(path,bytes);return true;}}public void Dispose(){}}
    private static string FileOf(ParallelProbePlan p,string name)=>Path.Combine(p.RunDirectory,"_logs",name);
    private static void Throws(Action action){try{action();}catch(Exception e)when(e is IOException or InvalidDataException or ArgumentException){return;}throw new Exception("Expected batch rejection");}
    private static void Check(bool ok){if(!ok)throw new Exception("Batch assertion failed");}
    private static (string,Func<Task>) Case(string name,Action<string> run)=>(name,()=>InDirectory(dir=>{run(dir);return Task.CompletedTask;}));
    private static async Task InDirectory(Func<string,Task> run){var dir=Path.Combine(Path.GetTempPath(),"RBlist-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);try{await run(dir);}finally{Directory.Delete(dir,true);}}
}
