using System.Diagnostics;
using System.Text.Json;
using RevitBatch.Core;
using RevitBatch.Launcher;

internal static class ParallelProbeTests
{
    public static IEnumerable<(string Name, Func<Task> Run)> Cases()
    {
        yield return Case("Parallel manifests bind index/source/path/parent plan while legacy operations remain index 1", dir =>
        {
            var plan = Setup(dir); var a = plan.Manifest(1); var b = plan.Manifest(2);
            a.Validate(a.Token, Contract.BuildId, ManifestPath(a)); b.Validate(b.Token, Contract.BuildId, ManifestPath(b));
            Check(a.Token != b.Token && a.SessionName == "session-1" && b.SessionName == "session-2");
            foreach (var bad in new[] { b with { SessionIndex = 3 }, b with { SourcePath = a.SourcePath }, b with { Mode = "detach" },
                b with { Audit = true }, b with { OpenAllWorksets = true }, b with { SequenceSources = [a.SourcePath,b.SourcePath] },
                b with { Operation = "probe" }, a with { Operation = "probe" } })
                Throws(() => bad.Validate(bad.Token, Contract.BuildId, ManifestPath(bad)));
            Throws(() => b.Validate(a.Token, Contract.BuildId, ManifestPath(b)));
            Throws(() => b.Validate(b.Token, Contract.BuildId, ManifestPath(a)));
            Throws(() => b.Validate(b.Token, Contract.BuildId));
            Throws(() => (b with { RunId = Guid.NewGuid().ToString("N") }).Validate(b.Token, Contract.BuildId, ManifestPath(b)));
        });
        yield return Case("Parallel claim is exclusive per session and failed duplicate cannot change its bytes", dir =>
        {
            var plan = Setup(dir); var a = plan.Manifest(1); var b = plan.Manifest(2); var time = DateTimeOffset.UtcNow;
            SessionClaim.Write(a, 1001, time); var path = FileOf(dir, "session-1.claim.json"); var bytes = File.ReadAllBytes(path);
            Throws(() => SessionClaim.Write(a, 1002, time)); SessionClaim.Write(b, 1002, time);
            Check(bytes.SequenceEqual(File.ReadAllBytes(path)) && Contract.ReadJson<SessionClaim>(FileOf(dir, "session-2.claim.json")).SessionIndex == 2);
        });
        yield return Case("Stagger releases on ready/exit/timeout after minimum gap and never before", _ =>
        {
            Check(!ParallelProbePlan.MayStartSecond(2999, true, false, 180));
            Check(ParallelProbePlan.MayStartSecond(3000, true, false, 180));
            Check(ParallelProbePlan.MayStartSecond(3000, false, true, 180));
            Check(!ParallelProbePlan.MayStartSecond(179999, false, false, 180));
            Check(ParallelProbePlan.MayStartSecond(180000, false, false, 180));
        });
        yield return Case("Native start configuration keeps environment per child, arguments separate and working directory local", dir =>
        {
            var p=Setup(dir);var a=Contract.ReadJson<SessionManifest>(FileOf(dir,"session-1.manifest.json"));var b=Contract.ReadJson<SessionManifest>(FileOf(dir,"session-2.manifest.json"));
            var parent=Environment.GetEnvironmentVariable(Contract.TokenVariable);var exe=Path.Combine(dir,"Revit folder","Revit.exe");
            var first=ParallelProbeRunner.StartInfo(exe,a,ManifestPath(a));var second=ParallelProbeRunner.StartInfo(exe,b,ManifestPath(b));
            Check(!first.UseShellExecute&&first.WorkingDirectory==Path.GetDirectoryName(exe)&&first.ArgumentList.SequenceEqual(new[]{"/language","RUS"}));
            Check(first.Environment[Contract.TokenVariable]==a.Token&&second.Environment[Contract.TokenVariable]==b.Token&&first.Environment[Contract.ManifestVariable]==ManifestPath(a));
            Check(Environment.GetEnvironmentVariable(Contract.TokenVariable)==parent&&!first.ArgumentList.Contains(a.Token));
        });
        yield return Case("Two synthetic independent sessions yield a bounded review with distinct journals", dir =>
        {
            var p = Setup(dir); Seed(p, 1, 1001); Seed(p, 2, 1002); Observe(p);
            var review = ParallelProbeReview.Evaluate(dir);
            Check(review.Passed && review.ProcessOverlapObserved && review.CompletionLivenessObserved && review.Sessions.All(s => s.Passed));
            Check(review.Sessions.Select(s => s.Pid).SequenceEqual(new int?[] { 1001, 1002 }));
        });
        yield return Case("Parallel exporter embeds two owned journals and redacts both session tokens", dir =>
        {
            var p = Setup(dir); Seed(p, 1, 1001); Seed(p, 2, 1002); Observe(p);
            var report = File.ReadAllText(ReportExporter.Export(dir));
            Check(report.Contains("Двухпроцессный Probe подтверждён по двум привязкам") && report.Contains("SYNTHETIC JOURNAL 1") && report.Contains("SYNTHETIC JOURNAL 2"));
            Check(report.Contains("СЕАНС 1 JOURNAL RAW") && report.Contains("СЕАНС 2 JOURNAL RAW"));
            foreach (var i in new[] { 1, 2 }) Check(!report.Contains(Contract.ReadJson<SessionManifest>(FileOf(dir, $"session-{i}.manifest.json")).Token));
        });
        yield return Case("Saved rows without concurrent and final-liveness observations do not pass", dir =>
        {
            var p = Setup(dir); Seed(p, 1, 1001); Seed(p, 2, 1002);
            var review = ParallelProbeReview.Evaluate(dir); Check(!review.Passed && review.Sessions.All(s => s.Passed));
            Check(review.Issues.Length >= 2);
        });
        yield return Case("Two valid locals under different Revit usernames are not one verified run", dir =>
        {
            var p=Setup(dir);Seed(p,1,1001);Seed(p,2,1002);Observe(p);
            foreach(var name in new[]{"session-2.events.jsonl","session-2.result.json"})
            {
                var path=FileOf(dir,name);File.WriteAllText(path,File.ReadAllText(path).Replace("Ewg","OtherUser",StringComparison.Ordinal));
            }
            var r=ParallelProbeReview.Evaluate(dir);Check(!r.Passed&&r.Sessions.All(s=>s.Passed)&&r.Issues.Any(i=>i.Contains("имя пользователя")));
        });
        yield return Case("Completion observation before native finish cannot certify both still open", dir =>
        {
            var p = Setup(dir); var writer = new EventWriter(Path.Combine(dir, "_logs"), p.RunId, "parallel-monitor");
            writer.Write("parallelProcessesObserved", "monitor", new { phase = "completed", bothAlive = true, pids = new[] { 1001, 1002 } });
            Seed(p, 1, 1001); Seed(p, 2, 1002); var future = DateTimeOffset.UtcNow.AddSeconds(1);
            var r = Contract.ReadJson<SessionResult>(FileOf(dir, "session-2.result.json")); Contract.WriteJson(FileOf(dir, "session-2.result.json"), r with { FinishedUtc = future });
            Check(!ParallelProbeReview.Evaluate(dir).CompletionLivenessObserved);
        });
        yield return Case("Foreign PID/source/session/build and sequence loss cannot become native evidence", dir =>
        {
            var mutations = new Func<DiagnosticEvent, DiagnosticEvent>[] { e => e with { Pid = 777 }, e => e with { RunId = Guid.NewGuid().ToString("N") },
                e => e with { SessionIndex = 1 }, e => e with { BuildId = "foreign" }, e => e with { Source = "session-1" }, e => e with { Sequence = 99 } };
            foreach (var mutate in mutations)
            {
                var trial = Path.Combine(dir, Guid.NewGuid().ToString("N")); var p = Setup(trial); Seed(p, 1, 1001); Seed(p, 2, 1002); Observe(p);
                Change(trial, 2, "ready", mutate); var review = ParallelProbeReview.Evaluate(trial);
                Check(!review.Passed && !review.Sessions[1].Passed && review.Sessions[1].Ready == null);
            }
        });
        yield return Case("Claim mismatch, foreign result and wrong model path cannot pass", dir =>
        {
            foreach (var which in new[] { "claim", "result", "path", "root" })
            {
                var trial = Path.Combine(dir, which); var p = Setup(trial); Seed(p, 1, 1001); Seed(p, 2, 1002); Observe(p);
                if (which == "claim") { var c = Contract.ReadJson<SessionClaim>(FileOf(trial, "session-2.claim.json")); Contract.WriteJson(FileOf(trial, "session-2.claim.json"), c with { SessionIndex = 1 }); }
                if (which is "result" or "path") { var r = Contract.ReadJson<SessionResult>(FileOf(trial, "session-2.result.json")); Contract.WriteJson(FileOf(trial, "session-2.result.json"), which == "result" ? r with { RunId = "foreign" } : r with { OutputPath = "other.rvt" }); }
                if (which == "root") Contract.WriteJson(FileOf(trial, "run-plan.json"), new { runId = Guid.NewGuid().ToString("N"), buildId = p.BuildId, operation = ParallelProbePlan.Operation, runDirectory = trial });
                Check(!ParallelProbeReview.Evaluate(trial).Passed);
            }
        });
        yield return Case("Missing result retains only its bound journal; failed binding cannot import a foreign journal", dir =>
        {
            var p = Setup(dir); Seed(p, 1, 1001); Seed(p, 2, 1002); Observe(p);
            File.Delete(FileOf(dir, "session-2.result.json")); var incomplete = ParallelProbeReview.Evaluate(dir);
            Check(!incomplete.Passed && incomplete.Sessions[1].Ready != null);
            Change(dir, 2, "ready", e => e with { Pid = 777 });
            var report = File.ReadAllText(ReportExporter.Export(dir)); Check(!report.Contains("SYNTHETIC JOURNAL 2") && report.Contains("SYNTHETIC JOURNAL 1"));
        });
        yield return Case("API mismatch, modified document, open worksets and missing own document reject the review", dir =>
        {
            foreach (var which in new[] { "version", "api", "modified", "worksets", "documents", "file" })
            {
                var trial = Path.Combine(dir, which); var p = Setup(trial); Seed(p, 1, 1001); Seed(p, 2, 1002); Observe(p);
                if (which == "version") Change(trial, 2, "bootstrapValidated", e => e with { Data = Data(new { fileVersion = "25.2", pid = 1002 }) });
                if (which == "api") Change(trial, 2, "apiReturned", e => e.Stage == "CreateNewLocal" ? e with { Stage = "wrong" } : e);
                if (which is "modified" or "worksets") Change(trial, 2, "documentSnapshot", e => e with { Data = Snapshot(Output(p,2), p.Sessions[1].SourcePath, which == "modified", which == "worksets") });
                if (which == "documents") Change(trial, 2, "parallelDocumentsChecked", e => e with { Data = Data(new { documentsBefore = 1, documentsAfter = 2, ownDocumentPresent = false }) });
                if (which == "file") Change(trial, 2, "modelVerified", e => e with { Data = Data(new { length = 0, outputPath = Output(p,2) }) });
                Check(!ParallelProbeReview.Evaluate(trial).Passed);
            }
        });
        yield return Case("Malformed input evidence and same journal across two sessions stay incomplete", dir =>
        {
            var p = Setup(dir); Seed(p, 1, 1001); Seed(p, 2, 1002); Observe(p);
            Change(dir, 2, "ready", e => e with { Data = Data(new { pid = 1002, buildId = p.BuildId, journalPath = Path.Combine(dir,"journal-1.txt") }) });
            Check(!ParallelProbeReview.Evaluate(dir).Passed);
            File.AppendAllText(FileOf(dir, "session-2.events.jsonl"), "{broken}\n");
            Check(!ParallelProbeReview.Evaluate(dir).Passed && File.ReadAllText(ReportExporter.Export(dir)).Contains("не полностью"));
        });
        yield return Case("RSN central comparison normalizes scheme, slash and case without filesystem path APIs", dir =>
        {
            var p=Setup(dir);Seed(p,1,1001);Seed(p,2,1002);Observe(p);
            Change(dir,2,"documentSnapshot",e=>e with {Data=Snapshot(Output(p,2),"rsn:\\\\REVIT\\TEST\\Test_S2_R25.RVT",false,false)});
            Check(ParallelProbeReview.Evaluate(dir).Passed);
        });
        yield return Case("Staging directory move never adopts an existing timestamp folder or file", dir =>
        {
            var stamp = new DateTimeOffset(2026,10,20,10,20,30,TimeSpan.Zero); var name = "Revit_Batch_2026.10.20.10.20.30";
            Directory.CreateDirectory(Path.Combine(dir,name)); File.WriteAllText(Path.Combine(dir,name,"owner.txt"), "untouched");
            File.WriteAllText(Path.Combine(dir,name+"_02"), "file"); var actual = ParallelRunDirectory.Create(dir,stamp);
            Check(actual.EndsWith("_03") && File.Exists(Path.Combine(actual,"_logs","run.claim")) && !Directory.GetDirectories(dir,".RevitBatch-staging-*").Any());
            Check(File.ReadAllText(Path.Combine(dir,name,"owner.txt"))=="untouched" && File.ReadAllText(Path.Combine(dir,name+"_02"))=="file");
        });
        yield return Case("Identical event replay is deduplicated but conflicting duplicates invalidate proof", dir =>
        {
            var p=Setup(dir);Seed(p,1,1001);Seed(p,2,1002);Observe(p);
            var path=FileOf(dir,"session-2.events.jsonl");var ready=EventReader.Read(path).Events.Single(e=>e.Type=="ready");
            File.AppendAllText(path,JsonSerializer.Serialize(ready,Contract.Json)+"\n");Check(ParallelProbeReview.Evaluate(dir).Passed);
            File.AppendAllText(path,JsonSerializer.Serialize(ready with { Stage="conflict" },Contract.Json)+"\n");Check(!ParallelProbeReview.Evaluate(dir).Passed);
        });
        yield return Case("A torn tail keeps the claimed ready journal available without certifying a successful run", dir =>
        {
            var p=Setup(dir);Seed(p,1,1001);Seed(p,2,1002);Observe(p);
            File.AppendAllText(FileOf(dir,"session-2.events.jsonl"),"{torn");
            var r=ParallelProbeReview.Evaluate(dir);Check(!r.Passed&&r.Sessions[1].Ready!=null);
            Check(File.ReadAllText(ReportExporter.Export(dir)).Contains("SYNTHETIC JOURNAL 2"));
        });
        yield return Case("Installed add-in mismatch fails early without altering installed files", dir =>
        {
            var source=Path.Combine(dir,"package"); var installed=Path.Combine(dir,"installed"); Directory.CreateDirectory(source); Directory.CreateDirectory(installed);
            foreach(var name in new[]{"RevitBatch.Addin.dll","RevitBatch.Addin.deps.json","RevitBatch.Core.dll"}) { File.WriteAllText(Path.Combine(source,name),name); File.WriteAllText(Path.Combine(installed,name),name); }
            Contract.WriteJson(Path.Combine(source,"build-info.json"),new{buildId=Contract.BuildId}); File.Copy(Path.Combine(source,"build-info.json"),Path.Combine(installed,"build-info.json"));
            Installer.ValidateInstalledFiles(source,installed); File.WriteAllText(Path.Combine(installed,"RevitBatch.Core.dll"),"old");
            Throws(()=>Installer.ValidateInstalledFiles(source,installed)); Check(File.ReadAllText(Path.Combine(installed,"RevitBatch.Core.dll"))=="old");
        });
        yield return ("Runner starts separate sessions after ready and disposes handles without closing processes", () => InDirectory(async dir =>
        {
            var plan=Setup(dir); var fake=new List<FakeProcess>(); long ticks=0; var starts=new List<long>();
            var review=await Runner(plan, (m,_)=>{starts.Add(ticks); Seed(plan,m.SessionIndex,1000+m.SessionIndex); var p=new FakeProcess(1000+m.SessionIndex); fake.Add(p); return p;}, ()=>ticks, ()=>{ticks+=1000; return Task.CompletedTask;});
            Check(review.Passed && starts.SequenceEqual(new long[]{0,3000}) && fake.All(p=>p.Disposed&&!p.HasExited));
        }));
        yield return ("Readiness timeout releases session two without terminating a live unready first", () => InDirectory(async dir =>
        {
            var p=Setup(dir); long ticks=0; var starts=new List<long>(); var fake=new List<FakeProcess>();
            var review=await Runner(p,(m,_)=>
            {
                starts.Add(ticks); var f=new FakeProcess(1000+m.SessionIndex); fake.Add(f);
                if(m.SessionIndex==2) { Seed(p,2,1002); Seed(p,1,1001); }
                return f;
            },()=>ticks,()=>{ticks+=1000;return Task.CompletedTask;},timeout:5);
            Check(review.Passed && starts.SequenceEqual(new long[]{0,5000}) && fake.All(f=>!f.HasExited));
        }));
        yield return ("A first-session start failure does not prevent launching and finishing the second", () => InDirectory(async dir =>
        {
            var p=Setup(dir); int calls=0;
            var r=await Runner(p,(m,_)=>{calls++;if(m.SessionIndex==1)throw new IOException("synthetic start failure");Seed(p,2,1002);return new FakeProcess(1002);});
            Check(calls==2&&!r.Passed&&r.Sessions[1].Passed&&File.Exists(FileOf(dir,"session-1.launch-failure.json")));
        }));
        yield return ("Unavailable identity of a started first child preserves it and does not block the sibling", () => InDirectory(async dir =>
        {
            var p=Setup(dir); long ticks=0; FakeProcess? first=null; int calls=0;
            var r=await Runner(p,(m,_)=>
            {
                calls++;
                if(m.SessionIndex==1)return first=new FakeProcess(1001){IdentityUnavailable=true};
                Seed(p,2,1002);return new FakeProcess(1002);
            },()=>ticks,()=>{ticks+=1000;return Task.CompletedTask;});
            Check(calls==2&&!r.Passed&&r.Sessions[1].Passed&&first is {Disposed:true,HasExited:false}&&File.Exists(FileOf(dir,"session-1.launch-failure.json")));
        }));
        yield return ("Launcher cancellation before launch starts nothing; after first launch leaves it running", () => InDirectory(async dir =>
        {
            foreach(var already in new[]{true,false})
            {
                var trial=Path.Combine(dir,already?"before":"after");var p=Setup(trial); using var stop=new CancellationTokenSource(); if(already)stop.Cancel();
                var count=0; FakeProcess? first=null;
                var r=await Runner(p,(m,_)=>{count++;first=new FakeProcess(1001);stop.Cancel();return first;},stop:stop.Token);
                Check(!r.Passed&&count==(already?0:1)&&(first==null||first.Disposed&&!first.HasExited));
                Check(!File.Exists(FileOf(trial,"session-2.pid.json")));
            }
        }));
        yield return ("Bootstrap rejection of the owned PID releases the sibling without waiting 180 seconds", () => InDirectory(async dir =>
        {
            var p=Setup(dir);long ticks=0;var times=new List<long>();
            var review=await Runner(p,(m,_)=>
            {
                times.Add(ticks);
                if(m.SessionIndex==1)Contract.WriteJson(FileOf(dir,"bootstrap-rejection-1001.json"),new{runId=p.RunId,pid=1001,startedUtc=FakeProcess.Started,error="synthetic wrong installed build"});
                else Seed(p,2,1002);
                return new FakeProcess(1000+m.SessionIndex);
            },()=>ticks,()=>{ticks+=1000;return Task.CompletedTask;});
            Check(times.SequenceEqual(new long[]{0,3000})&&!review.Passed&&review.Sessions[1].Passed);
        }));
        yield return ("Exited first child does not block the second and never becomes a two-live-process pass", () => InDirectory(async dir =>
        {
            var p=Setup(dir);long ticks=0;int count=0;
            var review=await Runner(p,(m,_)=>{count++;if(m.SessionIndex==2)Seed(p,2,1002);return new FakeProcess(1000+m.SessionIndex){Exited=m.SessionIndex==1};},()=>ticks,()=>{ticks+=1000;return Task.CompletedTask;});
            Check(count==2&&!review.Passed&&review.Sessions[1].Passed&&!review.ProcessOverlapObserved);
        }));
        yield return ("A dialog-held first session does not stop a ready sibling's processing", () => InDirectory(async dir =>
        {
            var p=Setup(dir);long ticks=0;bool secondDone=false;bool released=false; DiagnosticEvent[] remaining=[];
            SessionResult? result=null; List<DiagnosticEvent> held=[];
            var review=await Runner(p,(m,_)=>
            {
                if(m.SessionIndex==1)
                {
                    Seed(p,1,1001); result=Contract.ReadJson<SessionResult>(FileOf(dir,"session-1.result.json"));File.Delete(FileOf(dir,"session-1.result.json"));
                    var all=EventReader.Read(FileOf(dir,"session-1.events.jsonl")).Events.ToArray();held=all.Take(6).ToList();remaining=all.Skip(6).ToArray();
                    held.Add(all[5] with { Sequence=7,Type="awaitingUser",TimestampUtc=all[5].TimestampUtc.AddMilliseconds(1),Data=Data(new{action="manual",message="synthetic link dialog"}) });
                    WriteEvents(dir,1,held);
                }
                else {Seed(p,2,1002);secondDone=true;}
                return new FakeProcess(1000+m.SessionIndex);
            },()=>ticks,()=>
            {
                ticks+=1000;
                if(secondDone&&!released)
                {
                    WriteEvents(dir,1,held.Concat(remaining.Select(e=>e with {Sequence=e.Sequence+1,TimestampUtc=e.TimestampUtc.AddMilliseconds(1)})));
                    Contract.WriteJson(FileOf(dir,"session-1.result.json"),result!);released=true;
                }
                return Task.CompletedTask;
            });
            Check(secondDone&&review.Passed&&ticks>=3000);
        }));
        yield return ("Real child-process harness validates separate environments/PIDs/claims and survives handle disposal", () => InDirectory(async dir =>
        {
            var plan=Setup(dir);var owned=new List<Process>();var host=Environment.ProcessPath!;
            if(Path.GetFileNameWithoutExtension(host)!="dotnet")host="dotnet";
            try
            {
                var review=await Runner(plan,(m,path)=>
                {
                    var command=new ProcessStartInfo(host){UseShellExecute=false};
                    command.ArgumentList.Add(typeof(ParallelProbeTests).Assembly.Location);command.ArgumentList.Add("--synthetic-parallel-child");
                    command.Environment[Contract.ManifestVariable]=path;command.Environment[Contract.TokenVariable]=m.Token;
                    var child=Process.Start(command)!;owned.Add(child);return new NativeProbeProcess(Process.GetProcessById(child.Id));
                });
                if(!review.Passed)throw new Exception(JsonSerializer.Serialize(review,Contract.Json));
                Check(owned.Count==2&&owned.All(p=>!p.HasExited));
                var report=File.ReadAllText(ReportExporter.Export(dir));Check(report.Contains("SYNTHETIC LIVE CHILD 1")&&report.Contains("SYNTHETIC LIVE CHILD 2"));
            }
            finally
            {
                File.WriteAllText(Path.Combine(dir,"synthetic-release"),"exit owned synthetic helpers");
                foreach(var child in owned){await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(25));Check(child.ExitCode==0);child.Dispose();}
            }
        }));
    }

    public static async Task<int> SyntheticChild()
    {
        // Test executable only, never shipped: exercise OS handoff/claims without Revit or model API calls.
        var path=Environment.GetEnvironmentVariable(Contract.ManifestVariable)!;
        var token=Environment.GetEnvironmentVariable(Contract.TokenVariable)!;
        var m=Contract.ReadJson<SessionManifest>(path);m.Validate(token,Contract.BuildId,path);
        if(m.ParallelRules)return await ParallelRuleTests.SyntheticChild(m);
        if(m.Operation is ParallelQueueProbe.Operation or ParallelQueueProbe.ThreeOperation or BatchLocal.Operation)return await ParallelQueueProbeTests.SyntheticChild(m);
        using var own=Process.GetCurrentProcess();SessionClaim.Write(m,own.Id,new DateTimeOffset(own.StartTime.ToUniversalTime()));
        var log=new EventWriter(m.LogsDirectory,m.RunId,m.SessionName,m.SessionIndex);
        var target=Path.Combine(m.RunDirectory,RsnPath.Parse(m.SourcePath).OutputName("local","Ewg"));
        var journal=Path.Combine(m.RunDirectory,"journal-"+m.SessionIndex+".txt");File.WriteAllText(journal,"SYNTHETIC LIVE CHILD "+m.SessionIndex);
        log.Write("bootstrapValidated","bootstrap",new{pid=own.Id,fileVersion=Contract.RevitVersion,synthetic=true});
        log.Write("ready","ready",new{pid=own.Id,buildId=Contract.BuildId,journalPath=journal,username="Ewg",synthetic=true});
        log.Write("options","open",new{sourcePath=m.SourcePath,mode="local",audit=false,openAllWorksets=false,automaticDialogActions=false,revitUser="Ewg"});
        foreach(var api in new[]{"CreateNewLocal","OpenAndActivateDocument","Save"}){log.Write("apiStarting",api);log.Write("apiReturned",api);}
        log.Write("documentSnapshot","afterSave",Snapshot(target,m.SourcePath,false,false));log.Write("modelVerified","verification",new{length=1234,outputPath=target});
        log.Write("parallelDocumentsChecked","verification",new{documentsBefore=0,documentsAfter=1,ownDocumentPresent=true});
        log.Write("probeCompleted","finished",new{outputPath=target});
        Contract.WriteJson(Path.Combine(m.LogsDirectory,m.SessionName+".result.json"),new SessionResult(m.RunId,m.SessionIndex,"savedVerified",target,null,DateTimeOffset.UtcNow));
        var until=Stopwatch.StartNew();while(!File.Exists(Path.Combine(m.RunDirectory,"synthetic-release"))&&until.Elapsed<TimeSpan.FromSeconds(20))await Task.Delay(20);
        return 0;
    }

    private static ParallelProbePlan Setup(string dir)
    {
        Directory.CreateDirectory(Path.Combine(dir,"_logs"));var p=ParallelProbePlan.Create(Guid.NewGuid().ToString("N"),dir);
        Contract.WriteJson(FileOf(dir,"run-plan.json"),new{runId=p.RunId,buildId=p.BuildId,operation=ParallelProbePlan.Operation,runDirectory=dir});
        Contract.WriteJson(FileOf(dir,"parallel-plan.json"),p);
        foreach(var i in new[]{1,2}){var m=p.Manifest(i);Contract.WriteJson(ManifestPath(m),m);}return p;
    }
    private static void Seed(ParallelProbePlan p,int index,int pid)
    {
        var prefix="session-"+index;var at=DateTimeOffset.UtcNow.AddSeconds(-1);var identity=new ProcessIdentity(pid,FakeProcess.Started);
        Contract.WriteJson(FileOf(p.RunDirectory,prefix+".pid.json"),identity);
        Contract.WriteJson(FileOf(p.RunDirectory,prefix+".claim.json"),new SessionClaim(p.RunId,index,p.BuildId,pid,identity.StartedUtc));
        var journal=Path.Combine(p.RunDirectory,"journal-"+index+".txt");File.WriteAllText(journal,"SYNTHETIC JOURNAL "+index);
        var path=Output(p,index); List<DiagnosticEvent> events=[];
        void E(string type,string stage,object data)=>events.Add(new(1,p.BuildId,p.RunId,index,prefix,pid,events.Count+1,at.AddMilliseconds(events.Count),events.Count,type,stage,Data(data)));
        E("bootstrapValidated","bootstrap",new{pid,fileVersion=Contract.RevitVersion});E("ready","ready",new{pid,buildId=p.BuildId,journalPath=journal,username="Ewg"});
        E("options","open",new{sourcePath=ParallelProbePlan.Source(index),mode="local",audit=false,openAllWorksets=false,automaticDialogActions=false,revitUser="Ewg",outputPath=path});
        foreach(var api in new[]{"CreateNewLocal","OpenAndActivateDocument","Save"}){E("apiStarting",api,new{});E("apiReturned",api,new{});}
        E("documentSnapshot","afterSave",Snapshot(path,ParallelProbePlan.Source(index),false,false));
        E("modelVerified","verification",new{length=1234,outputPath=path});E("parallelDocumentsChecked","verification",new{documentsBefore=0,documentsAfter=1,ownDocumentPresent=true});
        E("probeCompleted","finished",new{outputPath=path,outcome="savedVerified"});WriteEvents(p.RunDirectory,index,events);
        Contract.WriteJson(FileOf(p.RunDirectory,prefix+".result.json"),new SessionResult(p.RunId,index,"savedVerified",path,null,DateTimeOffset.UtcNow.AddMilliseconds(-1)));
    }
    private static void Observe(ParallelProbePlan p)
    {
        var writer=new EventWriter(Path.Combine(p.RunDirectory,"_logs"),p.RunId,"parallel-monitor");
        foreach(var phase in new[]{"secondStarted","completed"})writer.Write("parallelProcessesObserved","monitor",new{phase,bothAlive=true,pids=new[]{1001,1002}});
    }
    private static Task<ParallelProbeReview> Runner(ParallelProbePlan p,Func<SessionManifest,string,IProbeProcess> start,Func<long>? ticks=null,Func<Task>? pause=null,int timeout=180,CancellationToken stop=default)=>
        ParallelProbeRunner.Run(p,new[]{Contract.ReadJson<SessionManifest>(FileOf(p.RunDirectory,"session-1.manifest.json")),Contract.ReadJson<SessionManifest>(FileOf(p.RunDirectory,"session-2.manifest.json"))},"synthetic.exe",timeout,new EventWriter(Path.Combine(p.RunDirectory,"_logs"),p.RunId,"parallel-monitor"),new StringWriter(),stop,start,ticks,pause);
    private sealed class FakeProcess(int id):IProbeProcess
    {
        public static readonly DateTimeOffset Started=DateTimeOffset.UtcNow.AddMinutes(-1);
        public int Id=>id;public bool IdentityUnavailable{get;init;}public DateTimeOffset StartedUtc=>IdentityUnavailable?throw new InvalidOperationException("Synthetic unavailable process identity"):Started;public bool Exited{get;init;}public bool HasExited=>Exited;public bool Disposed{get;private set;}public void Dispose()=>Disposed=true;
    }
    private static JsonElement Snapshot(string path,string source,bool modified,bool open)=>Data(new{pathName=path,centralPath=source,isDetached=false,isWorkshared=true,isModified=modified,isReadOnly=false,worksets=new[]{new{isOpen=open}}});
    private static string Output(ParallelProbePlan p,int index)=>Path.Combine(p.RunDirectory,RsnPath.Parse(ParallelProbePlan.Source(index)).OutputName("local","Ewg"));
    private static JsonElement Data(object data)=>JsonSerializer.SerializeToElement(data,Contract.Json);
    private static string FileOf(string dir,string file)=>Path.Combine(dir,"_logs",file);
    private static string ManifestPath(SessionManifest m)=>FileOf(m.RunDirectory,m.SessionName+".manifest.json");
    private static void WriteEvents(string dir,int i,IEnumerable<DiagnosticEvent> events)=>File.WriteAllLines(FileOf(dir,$"session-{i}.events.jsonl"),events.Select(e=>JsonSerializer.Serialize(e,Contract.Json)));
    private static void Change(string dir,int i,string type,Func<DiagnosticEvent,DiagnosticEvent> mutate)=>WriteEvents(dir,i,EventReader.Read(FileOf(dir,$"session-{i}.events.jsonl")).Events.Select(e=>e.Type==type?mutate(e):e));
    private static void Check(bool condition){if(!condition)throw new Exception("Parallel probe assertion failed");}
    private static void Throws(Action action){try{action();}catch(Exception ex)when(ex is IOException or InvalidDataException){return;}throw new Exception("Expected rejection");}
    private static (string Name,Func<Task> Run) Case(string name,Action<string> action)=>(name,()=>InDirectory(dir=>{action(dir);return Task.CompletedTask;}));
    private static async Task InDirectory(Func<string,Task> action)
    {
        var dir=Path.Combine(Path.GetTempPath(),"RevitBatchParallel-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
        try{await action(dir);}finally{Directory.Delete(dir,true);}
    }
}
