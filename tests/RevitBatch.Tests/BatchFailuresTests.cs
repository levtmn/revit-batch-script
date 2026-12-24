using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using RevitBatch.Core;
using RevitBatch.Launcher;

internal static class BatchFailuresTests
{
    public static IEnumerable<(string Name,Func<Task> Run)> Cases()
    {
        foreach (var mode in new[] { "local", "detach" })
        yield return Case("Save fault is bound to model two of the fixed three-model test: " + mode, dir =>
        {
            var document=BatchListParser.Read(Path.Combine(AppContext.BaseDirectory,"fixtures","Revit_Batch_save-fault.txt"));
            BatchSaveFault.ValidateDocument(document);
            var output=BatchOutputPlanner.Create(document,dir,new DateTimeOffset(2026,11,5,12,0,0,TimeSpan.Zero),mode,false,false,"Windows");
            var rules=Rules(dir);
            var p=BatchLocal.Create(Guid.NewGuid().ToString("N"),output,true,rules.Dialog,dimensionRules:rules.Dimension,coordinationRules:rules.Coordination,batchSaveFaultTest:true);
            WritePlan(p);p.Validate();
            var m=p.Manifest(1);Check(m.SaveFailureModelIndex==2&&m.SequenceSources.SequenceEqual(BatchSaveFault.Sources));
            m.Validate(m.Token,Contract.BuildId,FileOf(p,m.SessionName+".manifest.json"));
            Throws(()=>ParallelQueueProbe.Verify(p,1,[],null!,null!,null!));
            foreach(var bad in new[]{m with {SaveFailureModelIndex=null},m with {SaveFailureModelIndex=1},m with {Operation=BatchLocal.RulesOperation},m with {Mode=mode=="local"?"detach":"local"}})
                Throws(()=>bad.Validate(bad.Token,Contract.BuildId,FileOf(p,m.SessionName+".manifest.json")));
            var queue=new ProbeQueue(BatchLocal.Models(p,1,"Ewg"));
            for(var i=0;i<3;i++)queue.Advance(model=>
            {
                var path=Path.Combine(p.RunDirectory,model.OutputFileName);
                if(model.Index!=2){File.WriteAllText(path,"synthetic saved model");return path;}
                if(mode=="local")
                {
                    File.WriteAllText(path,"synthetic local copy");
                    var attempt=ReadOnlySaveFault.Run(p.RunDirectory,path,()=>throw new IOException("synthetic save failure"),_=>{});
                    Check(attempt.Evidence.Armed&&attempt.Evidence.AttributesRestored&&attempt.Evidence.BeforeSha256==attempt.Evidence.AfterSha256);
                    throw attempt.SaveException!;
                }
                var detached=DirectorySaveAsFault.Run(p.RunDirectory,path,()=>throw new IOException("synthetic saveas failure"),_=>{});
                Check(detached.Evidence.Armed&&detached.Evidence.CollisionRemoved&&detached.Evidence.TargetAbsentAfter);
                throw detached.SaveAsException!;
            });
            Check(queue.IsComplete&&!queue.Passed&&queue.Results.Select(r=>r.Outcome).SequenceEqual(new[]{"savedVerified","failed","savedVerified"}));
            var root=JsonNode.Parse(File.ReadAllText(FileOf(p,"run-plan.json")))!;root["batchSaveFaultTest"]=false;File.WriteAllText(FileOf(p,"run-plan.json"),root.ToJsonString());
            Throws(()=>ParallelProbePlan.Load(p.RunDirectory));
        });
        yield return Case("Save fault rejects any other input, options or ordinary batch manifest",dir=>
        {
            var document=BatchListParser.Read(Path.Combine(AppContext.BaseDirectory,"fixtures","Revit_Batch_save-fault.txt"));
            foreach(var text in new[]{"RSN://revit/Test/Test_S1_R25.rvt",string.Join("\n",BatchSaveFault.Sources.Reverse()),string.Join("\n\n",BatchSaveFault.Sources)})
                Throws(()=>BatchSaveFault.ValidateDocument(BatchListParser.Parse(Encoding.UTF8.GetBytes(text),"test.txt")));
            var rules=Rules(dir);
            foreach(var pair in new[]{(true,false),(false,true)})
            {
                var output=BatchOutputPlanner.Create(document,dir,new DateTimeOffset(2026,11,5,12,0,0,TimeSpan.Zero),"local",pair.Item1,pair.Item2,"Windows");
                Throws(()=>BatchLocal.Create(Guid.NewGuid().ToString("N"),output,true,rules.Dialog,dimensionRules:rules.Dimension,coordinationRules:rules.Coordination,batchSaveFaultTest:true).Validate());
            }
            var normalOutput=BatchOutputPlanner.Create(document,dir,new DateTimeOffset(2026,11,5,12,0,0,TimeSpan.Zero),"local",false,false,"Windows");
            var normal=BatchLocal.Create(Guid.NewGuid().ToString("N"),normalOutput,true,rules.Dialog,dimensionRules:rules.Dimension,coordinationRules:rules.Coordination);WritePlan(normal);
            var m=normal.Manifest(1);Check(m.SaveFailureModelIndex==null);
            Throws(()=>(m with {SaveFailureModelIndex=2}).Validate(m.Token,Contract.BuildId,FileOf(normal,m.SessionName+".manifest.json")));
        });
        yield return ("Save fault preparation commits an explicit guarded plan before launch",()=>InDirectory(async dir=>
        {
            foreach(var choice in new[]{"1","2"})
            {
            var trial=Path.Combine(dir,choice);Rules(trial); var settings=Path.Combine(trial,"settings.json");Contract.WriteJson(settings,new Settings());
            var fixture=Path.Combine(AppContext.BaseDirectory,"fixtures","Revit_Batch_save-fault.txt");
            var output=new StringWriter();var launched=false;
            var result=await PrepareRunCommand.Run(fixture,new StringReader(choice+"\n"+trial+"\n1\n"),output,Path.Combine(trial,"history"),settingsPath:settings,profileDirectory:Path.Combine(trial,"profile"),
                inspect:_=>new(true,"Revit.exe",Contract.RevitVersion),check:(doc,_,_,_)=>Task.FromResult(new ListServerCheckResult(doc.Groups.SelectMany(g=>g.Models.Select(m=>new ListModelCheck(g.SessionIndex,m.LineNumber,m.SourcePath,"found",null))).ToArray())),
                execute:ctx=>BatchLocalCommand.Launch(ctx,output,(p,manifests,_)=>
                {
                    launched=true;Check(p.BatchSaveFaultTest&&p.SessionCount==1&&manifests.Single().SaveFailureModelIndex==2&&p.Batch!.Mode==(choice=="1"?"local":"detach"));
                    Check(ParallelProbePlan.Load(p.RunDirectory).BatchSaveFaultTest);
                    manifests.Single().Validate(manifests.Single().Token,Contract.BuildId,FileOf(p,"session-1.manifest.json"));
                    return Task.FromResult(new ParallelProbeReview(false,false,false,[],[]) {Batch=true,SessionCount=1});
                },options:true),selectExecutionOptions:true,useDialogRules:true,failureRules:true,batchSaveFaultTest:true);
            Check(launched&&result==1&&output.ToString().Contains("намеренный отказ сохранения второй модели")&&output.ToString().Contains("ExitCode 1 ожидаемы"));
            }
        }));
        yield return ("Save fault rejects a foreign list before REST or process launch",()=>InDirectory(async dir=>
        {
            Rules(dir);var settings=Path.Combine(dir,"settings.json");Contract.WriteJson(settings,new Settings());
            var foreign=Path.Combine(dir,"foreign.txt");File.WriteAllText(foreign,"RSN://revit/Test/Test_S1_R25.rvt\n");
            var output=new StringWriter();var checkedServer=false;var launched=false;
            var code=await PrepareRunCommand.Run(foreign,new StringReader(""),output,Path.Combine(dir,"history"),settingsPath:settings,profileDirectory:Path.Combine(dir,"profile"),
                inspect:_=>new(true,"Revit.exe",Contract.RevitVersion),check:(_,_,_,_)=>{checkedServer=true;throw new Exception("REST must not run");},
                execute:_=>{launched=true;return Task.FromResult(0);},selectExecutionOptions:true,useDialogRules:true,failureRules:true,batchSaveFaultTest:true);
            Check(code==1&&!checkedServer&&!launched&&output.ToString().Contains("только одну группу из трёх заданных тестовых моделей"));
        }));
        yield return Case("Small resource fixture has four distinct known models across three queues", dir =>
        {
            var document = BatchListParser.Read(Path.Combine(AppContext.BaseDirectory, "fixtures", "Revit_Batch_small-resource.txt"));
            Check(document.Accepted && document.Groups.Select(g => g.Models.Length).SequenceEqual(new[] { 2, 1, 1 }));
            var sources = document.Groups.SelectMany(g => g.Models).Select(m => m.SourcePath).ToArray();
            Check(sources.Distinct(StringComparer.OrdinalIgnoreCase).Count() == 4 && sources.SequenceEqual(new[] {
                "RSN://revit/Test/Test_S2_R25.rvt", "RSN://revit/Test/Test_S1_R25.rvt", "RSN://revit/Test/AR/Test_S1_AR_R25.rvt", "RSN://revit/Test/AR/Test_S2_AR_R25.rvt" }));
            var output = BatchOutputPlanner.Create(document, dir, new DateTimeOffset(2026,11,4,12,0,0,TimeSpan.Zero), "local", false, false, "Windows");
            var rules = Rules(dir);
            var plan = BatchLocal.Create(Guid.NewGuid().ToString("N"), output, true, rules.Dialog, dimensionRules: rules.Dimension, coordinationRules: rules.Coordination);
            plan.Validate(); Check(output.Valid && plan.SessionCount == 3 && plan.JobOperation == BatchFailures.Operation);
        });
        yield return Case("Overlap and audit campaign fixture has distinct models and a three-model first queue", dir =>
        {
            var document = BatchListParser.Read(Path.Combine(AppContext.BaseDirectory, "fixtures", "Revit_Batch_overlap-audit.txt"));
            Check(document.Accepted && document.Groups.Length == 2 && document.Groups[0].Models.Length == 3 && document.Groups[1].Models.Length == 1);
            Check(document.Groups.SelectMany(g => g.Models).Select(m => m.SourcePath).Distinct(StringComparer.OrdinalIgnoreCase).Count() == 4);
            var output = BatchOutputPlanner.Create(document, dir, new DateTimeOffset(2026,11,4,12,0,0,TimeSpan.Zero), "local", true, false, "Windows");
            Check(output.Valid && output.Audit && !output.OpenAllWorksets && output.ModelCount == 4);
            var rules = Rules(dir);
            var plan = BatchLocal.Create(Guid.NewGuid().ToString("N"), output, true, rules.Dialog, dimensionRules: rules.Dimension, coordinationRules: rules.Coordination);
            plan.Validate(); Check(plan.JobOperation == BatchFailures.Operation && plan.SessionCount == 2);
        });
        yield return Case("Parallel campaign fixture keeps three distinct sources in two queues", dir =>
        {
            var fixture = Path.Combine(AppContext.BaseDirectory, "fixtures", "Revit_Batch_parallel-failures.txt");
            var document = BatchListParser.Read(fixture);
            Check(document.Accepted && document.Groups.Length == 2);
            Check(document.Groups[0].Models.Select(m => m.SourcePath).SequenceEqual(new[] { "RSN://revit/Test/Test_ALL_R25.rvt", "RSN://revit/Test/Test_S1_R25.rvt" }));
            Check(document.Groups[1].Models.Select(m => m.SourcePath).SequenceEqual(new[] { "RSN://revit/Test/Test_S2_R25.rvt" }));
            var output = BatchOutputPlanner.Create(document, dir, new DateTimeOffset(2026,11,4,12,0,0,TimeSpan.Zero), "detach", false, true, "Windows");
            Check(output.Valid && output.ModelCount == 3 && output.Groups.Length == 2);
            var rules = Rules(dir);
            var plan = BatchLocal.Create(Guid.NewGuid().ToString("N"), output, true, rules.Dialog, dimensionRules: rules.Dimension, coordinationRules: rules.Coordination);
            plan.Validate();
            Check(plan.JobOperation == BatchFailures.Operation && plan.SessionCount == 2 && !plan.ParallelRules);
        });
        foreach(var mode in new[]{"local","detach"}) foreach(var audit in new[]{false,true}) foreach(var all in new[]{false,true})
            yield return Case($"Failure list binds three snapshots and reviews repeated element IDs across models: {mode}/{audit}/{all}",dir=>
            {
                var p=Setup(dir,mode,audit,all);Seed(p);Check(ParallelProbeReview.Evaluate(p.RunDirectory).Passed);
                foreach(var m in Enumerable.Range(1,p.SessionCount).Select(p.Manifest))m.Validate(m.Token,Contract.BuildId,FileOf(p,m.SessionName+".manifest.json"));
                var txt=File.ReadAllText(ReportExporter.Export(p.RunDirectory));Check(txt.Contains("ПРАВИЛА ОШИБОК СПИСКА") && txt.Contains("batch-failures") && txt.Contains("coordination-rule.snapshot.json"));
            });
        yield return Case("Failure list permits no observed failures without inventing native warning proof",dir=>
        {
            var p=Setup(dir);Seed(p,none:true);Check(ParallelProbeReview.Evaluate(p.RunDirectory).Passed);
        });
        yield return Case("Failure list supports warning-only Continue and two ascending warning cycles",dir=>
        {
            foreach(var warningOnly in new[]{false,true})
            {
                var p=Setup(Path.Combine(dir,warningOnly.ToString()));Seed(p,warningOnly:warningOnly,twoCycles:true);Check(ParallelProbeReview.Evaluate(p.RunDirectory).Passed);
            }
        });
        yield return Case("Failure list supports available permitted preferred dimension resolution",dir=>
        {
            var p=Setup(dir);Seed(p,preferred:true);Check(ParallelProbeReview.Evaluate(p.RunDirectory).Passed);
        });
        yield return Case("Failure plan rejects stripped, mixed, foreign-operation and mismatched snapshots",dir=>
        {
            var p=Setup(dir);
            foreach(var bad in new[]{p with {DimensionRules=null},p with {CoordinationRules=null},p with {DialogRules=null},p with {BatchOptions=false},p with {Batch=null},p with {ParallelRules=true},p with {RuleRemovalSource=p.DialogRules}})Throws(bad.Validate);
            var m=p.Manifest(1);foreach(var op in new[]{BatchLocal.Operation,BatchLocal.OptionsOperation,BatchLocal.RulesOperation,DimensionResolution.Operation,CoordinationResolution.Operation})
                Throws(()=>(m with {Operation=op}).Validate(m.Token,Contract.BuildId,FileOf(p,m.SessionName+".manifest.json")));
            foreach(var changed in new[]{m with {DimensionRules=null},m with {CoordinationRules=null},m with {DialogRules=null}})
                Throws(()=>changed.Validate(changed.Token,Contract.BuildId,FileOf(p,changed.SessionName+".manifest.json")));
            var old=p with {DimensionRules=null,CoordinationRules=null};Contract.WriteJson(FileOf(p,"parallel-plan.json"),old);
            Throws(()=>ParallelProbePlan.Load(p.RunDirectory));
        });
        yield return Case("Failure snapshots bind root, parallel plan and copied files independently",dir=>
        {
            foreach(var file in new[]{"dimension-rule.snapshot.json","coordination-rule.snapshot.json","run-plan.json","parallel-plan.json"})
            {
                var p=Setup(Path.Combine(dir,file));Seed(p);var node=JsonNode.Parse(File.ReadAllText(FileOf(p,file)))!;
                if(file.EndsWith("snapshot.json"))node["sha256"]="wrong";else node["dimensionRules"]=null;
                File.WriteAllText(FileOf(p,file),node.ToJsonString());Check(!ParallelProbeReview.Evaluate(p.RunDirectory).Passed,file);
            }
        });
        yield return Case("Failure dispatcher acts only for the own bound model/source during in-flight Open",dir=>
        {
            var p=Setup(dir);var m=BatchLocal.Models(p,1,"Ewg")[1];var path=Path.Combine(p.RunDirectory,m.OutputFileName);
            var context=new FailureObservationContext(BatchFailures.Operation,"OpenAndActivateDocument",true,true,true,true,false,true,m.Index,m.SourcePath,path);
            foreach(var bad in new[]{context with {OwnsClaim=false},context with {Active=false},context with {Executing=false},context with {ApiInProgress=false},context with {Finished=true},context with {NewMainDocument=false},context with {Stage="SaveAs"},context with {SourcePath="RSN://foreign/a.rvt"},context with {ModelIndex=0},context with {OutputPath=null},context with {Operation=BatchLocal.RulesOperation}})
            {
                var log=new EventWriter(Path.Combine(dir,Guid.NewGuid().ToString("N")),p.RunId,"test");var calls=0;
                Check(!new DimensionRuleDispatcher(p.DimensionRules!).TryApply(bad,m.SourcePath,DimensionResolution.FailureId,"Error",[1],Resolutions(false),true,[],Guid.NewGuid().ToString("N"),log,_=>calls++));
                Check(!new CoordinationRuleDispatcher(p.CoordinationRules!).TryApply(bad,m.SourcePath,CoordinationResolution.FailureId,"Warning",[2],false,[],true,[],5,Guid.NewGuid().ToString("N"),log,()=>{calls++;return new(true,"Continue","Continue");}));Check(calls==0);
            }
        });
        yield return Case("Bound batch actions keep primary-log failure manual and enforce per-model attempt limits",dir=>
        {
            var p=Setup(dir);var model=BatchLocal.Models(p,1,"Ewg")[0];var path=Path.Combine(p.RunDirectory,model.OutputFileName);
            var context=new FailureObservationContext(BatchFailures.Operation,"OpenAndActivateDocument",true,true,true,true,false,true,1,model.SourcePath,path);
            var blocked=Path.Combine(dir,"blocked");File.WriteAllText(blocked,"not a directory");
            var log=new EventWriter(blocked,p.RunId,"failed-primary");var calls=0;
            Check(!new DimensionRuleDispatcher(p.DimensionRules!).TryApply(context,model.SourcePath,DimensionResolution.FailureId,"Error",[1],Resolutions(false),true,[],Guid.NewGuid().ToString("N"),log,_=>calls++));
            Check(!new CoordinationRuleDispatcher(p.CoordinationRules!).TryApply(context,model.SourcePath,CoordinationResolution.FailureId,"Warning",[2],false,[],true,[],5,Guid.NewGuid().ToString("N"),log,()=>{calls++;return new(true,"Continue","Continue");}));Check(calls==0);
            var ordinary=new EventWriter(Path.Combine(dir,"limits"),p.RunId,"limits");var engine=new CoordinationRuleDispatcher(p.CoordinationRules!);
            foreach(var cycle in new[]{5,6,7})
            {
                var ok=engine.TryApply(context,model.SourcePath,CoordinationResolution.FailureId,"Warning",[2],false,[],true,[],cycle,Guid.NewGuid().ToString("N"),ordinary,()=>{calls++;return new(true,"Continue","Continue");});Check(ok==(cycle<7));
            }
            Check(calls==2);
        });
        yield return Case("Failure review rejects borrowed, incomplete, late, unknown, manual and failed action evidence",dir=>
        {
            foreach(var kind in new[]{"source","output","model","scope","stage","guid","permission","nativeAttempt","commit","ruleHash","accepted","exception","observation","recommit","pending","attempt","cycle","unknown","manual","logError","missingResult","extraAction","late","lostLink","retainedDimension","missingPost","missingLoaded"})
            {
                var p=Setup(Path.Combine(dir,kind));Seed(p);
                ParallelQueueProbeTests.Edit(p.RunDirectory,1,es=>
                {
                    var type=kind is "recommit" or "pending" or "attempt" or "cycle"?"coordinationActionResult":kind is "lostLink" or "retainedDimension" or "missingPost"?"batchFailurePostcondition":kind=="missingLoaded"?"dimensionRuleLoaded":kind is "source" or "output" or "model" or "scope" or "guid" or "permission" or "nativeAttempt" or "commit" or "unknown"?"messageInspectionFailure":kind is "ruleHash" or "observation" or "extraAction"?"dimensionActionRequested":"dimensionActionResult";
                    var at=es.FindIndex(e=>e.Type==type);var e=es[at];var n=JsonNode.Parse(e.Data.GetRawText())!;
                    if(kind is "missingResult" or "missingPost" or "missingLoaded"){es.RemoveAt(at);return;}
                    if(kind=="extraAction"){es.Insert(at+1,e);return;}
                    if(kind=="late"){es.RemoveAt(at);es.Add(e);return;}
                    if(kind=="stage"){es[at]=e with {Stage="SaveAs"};return;}
                    if(kind=="logError"){es[at]=e with {LogWriteError="primary write failed"};return;}
                    if(kind=="manual"){es.Insert(at,e with {Type="awaitingUser"});return;}
                    switch(kind)
                    {
                        case "source":n["sourcePath"]="RSN://foreign/a.rvt";break;
                        case "output":n["outputPath"]=Path.Combine(dir,"foreign.rvt");break;
                        case "model":n["modelIndex"]=2;break;
                        case "scope":n["scope"]!["newMainDocument"]=false;break;
                        case "guid":case "unknown":n["failureDefinitionId"]=Guid.NewGuid();break;
                        case "permission":n["resolutions"]![0]!["permitted"]=false;break;
                        case "nativeAttempt":n["attemptedResolutionTypes"]=new JsonArray("DeleteElements");break;
                        case "commit":n["transactionBeingCommitted"]=false;break;
                        case "ruleHash":n["rulesSha256"]="wrong";break;
                        case "accepted":n["accepted"]=false;break;
                        case "exception":n["exception"]="API threw";break;
                        case "observation":n["observationId"]=Guid.NewGuid().ToString("N");break;
                        case "recommit":n["processingResultAfter"]="Continue";break;
                        case "pending":n["warningPresentAfterAction"]=true;break;
                        case "attempt":n["attempt"]=2;break;
                        case "cycle":n["cycle"]=4;break;
                        case "lostLink":n["coordinationElements"]![0]!["exists"]=false;break;
                        case "retainedDimension":n["dimensionActions"]![0]!["elements"]![0]!["exists"]=true;break;
                    }
                    es[at]=e with {Data=JsonSerializer.SerializeToElement(n,Contract.Json)};
                });
                var review=ParallelProbeReview.Evaluate(p.RunDirectory);Check(!review.Passed && !review.Sessions[0].Passed && review.Sessions[1].Passed,kind);
            }
        });
        yield return Case("Old list route rejects failure events even after operation and snapshots are stripped",dir=>
        {
            var p=Setup(dir);Seed(p);var old=p with {DimensionRules=null,CoordinationRules=null};WritePlan(old);
            foreach(var f in new[]{"dimension-rule.snapshot.json","coordination-rule.snapshot.json"})File.Delete(FileOf(old,f));
            Check(!ParallelProbeReview.Evaluate(old.RunDirectory).Passed);
        });
        yield return Case("Exporter recomputes failure checks after saved evidence tampering",dir=>
        {
            var p=Setup(dir);Seed(p);Check(ParallelProbeReview.Evaluate(p.RunDirectory).Passed);
            ParallelQueueProbeTests.Edit(p.RunDirectory,1,es=>es.RemoveAt(es.FindIndex(e=>e.Type=="batchFailurePostcondition" && e.Stage=="afterSave")));
            var txt=File.ReadAllText(ReportExporter.Export(p.RunDirectory));Check(txt.Contains("ПРАВИЛА ОШИБОК СПИСКА") && !ParallelProbeReview.Evaluate(p.RunDirectory).Passed);
        });
        yield return ("Failure preparation freezes all rule bytes and commits every manifest before synthetic children",()=>InDirectory(async dir=>
        {
            var config=Rules(dir);var list=Path.Combine(dir,"list.txt");File.WriteAllText(list,Input);var settings=Path.Combine(dir,"settings.json");Contract.WriteJson(settings,new Settings{RulesFile=config.Dialog.SourcePath});var output=new StringWriter();var called=false;
            var code=await PrepareRunCommand.Run(list,new StringReader("2\n1\n2\n"+dir+"\n1\n"),output,Path.Combine(dir,"logs"),settingsPath:settings,profileDirectory:Path.Combine(dir,"profile"),
                inspect:_=>new(true,"Revit.exe",Contract.RevitVersion),check:(d,_,_,_)=>Task.FromResult(new ListServerCheckResult(d.Groups.SelectMany(g=>g.Models.Select(m=>new ListModelCheck(g.SessionIndex,m.LineNumber,m.SourcePath,"found",null))).ToArray())),
                selectExecutionOptions:true,useDialogRules:true,failureRules:true,execute:ctx=>BatchLocalCommand.Launch(ctx,output,(p,ms,_)=>
                {
                    called=true;Check(p.JobOperation==BatchFailures.Operation && p.DimensionRules==ctx.DimensionRules && p.CoordinationRules==ctx.CoordinationRules);
                    foreach(var m in ms)m.Validate(m.Token,Contract.BuildId,FileOf(p,m.SessionName+".manifest.json"));
                    File.WriteAllText(config.Dimension.SourcePath,"changed after confirmation");File.WriteAllText(config.Coordination.SourcePath,"changed after confirmation");
                    ParallelProbePlan.Load(p.RunDirectory);Seed(p);return Task.FromResult(ParallelProbeReview.Evaluate(p.RunDirectory));
                },options:true));
            Check(code==0 && called && output.ToString().Contains("Размеры и координации: снимки"));
        }));
        yield return ("Failure preparation rejects invalid rule before input, REST or execution",()=>InDirectory(async dir=>
        {
            var config=Rules(dir);File.WriteAllText(config.Coordination.SourcePath,"{}");var settings=Path.Combine(dir,"settings.json");Contract.WriteJson(settings,new Settings{RulesFile=config.Dialog.SourcePath});var called=false;
            var code=await PrepareRunCommand.Run(null,new NoInput(),new StringWriter(),Path.Combine(dir,"logs"),settingsPath:settings,inspect:_=>new(true,"Revit.exe",Contract.RevitVersion),selectExecutionOptions:true,useDialogRules:true,failureRules:true,
                check:(_,_,_,_)=>throw new Exception("REST must not run"),execute:_=>{called=true;return Task.FromResult(0);});Check(code==1 && !called);
        }));
    }
    private const string Input="RSN://revit/Test/Test_ALL_R25.rvt\nRSN://revit/Test/Test_S2_R25.rvt\n\nRSN://revit/Other/Same.rvt";
    private static (DialogRulesSnapshot Dialog,DialogRulesSnapshot Dimension,DialogRulesSnapshot Coordination) Rules(string dir)
    {
        Directory.CreateDirectory(dir);
        var dp=Path.Combine(dir,"dialog-rules.json");Contract.WriteJson(dp,new DialogRuleFile(1,[new("missing","dialog","TaskDialog_Unresolved_References","overrideResult",1002,true,"known")]));
        var dim=Path.Combine(dir,"dimension-rule.json");Contract.WriteJson(dim,new DimensionRule(1,"dim",DimensionResolution.FailureId,"DetachElements","DeleteElements",true,1));
        var coord=Path.Combine(dir,"coordination-rule.json");Contract.WriteJson(coord,new CoordinationRule(1,"coord",CoordinationResolution.FailureId,"deleteWarning",true,2));
        return(DialogRulesSnapshot.Read(dp),DialogRulesSnapshot.Capture(dim),DialogRulesSnapshot.Capture(coord));
    }
    internal static ParallelProbePlan Setup(string dir,string mode="detach",bool audit=false,bool all=true,bool single=false)
    {
        var c=Rules(dir);var document=BatchListParser.Parse(Encoding.UTF8.GetBytes(single?Input.Split("\n\n")[0]:Input),Path.Combine(dir,"list.txt"));
        var output=BatchOutputPlanner.Create(document,dir,new DateTimeOffset(2026,10,31,10,11,12,TimeSpan.Zero),mode,audit,all,"Windows");Check(output.Valid);
        var p=BatchLocal.Create(Guid.NewGuid().ToString("N"),output,true,c.Dialog,dimensionRules:c.Dimension,coordinationRules:c.Coordination);WritePlan(p);return p;
    }
    private static void WritePlan(ParallelProbePlan p)
    {
        Directory.CreateDirectory(Path.Combine(p.RunDirectory,"_logs"));p.Validate();
        Contract.WriteJson(FileOf(p,"run-plan.json"),new {runId=p.RunId,buildId=p.BuildId,operation=p.JobOperation,runDirectory=p.RunDirectory,dimensionRules=p.DimensionRules,coordinationRules=p.CoordinationRules,dialogRules=p.DialogRules,batchSaveFaultTest=p.BatchSaveFaultTest});Contract.WriteJson(FileOf(p,"parallel-plan.json"),p);
        File.WriteAllBytes(FileOf(p,"dialog-rules.snapshot.json"),p.DialogRules!.Bytes());
        if(p.DimensionRules!=null)Contract.WriteJson(FileOf(p,"dimension-rule.snapshot.json"),p.DimensionRules);
        if(p.CoordinationRules!=null)Contract.WriteJson(FileOf(p,"coordination-rule.snapshot.json"),p.CoordinationRules);
        foreach(var i in Enumerable.Range(1,p.SessionCount))Contract.WriteJson(FileOf(p,$"session-{i}.manifest.json"),p.Manifest(i));
    }
    private static FailureResolutionInfo[] Resolutions(bool preferred)=>[new("DeleteElements","delete",true,true,null),new("DetachElements","detach",preferred,preferred,null)];
    internal static void Seed(ParallelProbePlan p,bool none=false,bool warningOnly=false,bool twoCycles=false,bool preferred=false)
    {
        var launcher=new EventWriter(Path.Combine(p.RunDirectory,"_logs"),p.RunId,"fixture-launcher");launcher.Write("launcherStarting","preparation",new {command="--batch-failures"});
        foreach(var slot in Enumerable.Range(1,p.SessionCount))
        {
            ParallelQueueProbeTests.Seed(p,slot,relinquish:p.Batch!.Mode=="detach");
            ParallelQueueProbeTests.Edit(p.RunDirectory,slot,es=>
            {
                var original=es.ToArray();es.Clear();var models=BatchLocal.Models(p,slot,"Ewg");
                DiagnosticEvent Extra(DiagnosticEvent anchor,string type,string stage,object data)=>anchor with {Type=type,Stage=stage,Data=JsonSerializer.SerializeToElement(data,Contract.Json)};
                foreach(var originalEvent in original)
                {
                    var e=originalEvent;
                    if(e.Type is "apiStarting" or "apiReturned")
                    {
                        var n=JsonNode.Parse(e.Data.GetRawText())!;n["sourcePath"]=models[e.Data.GetProperty("modelIndex").GetInt32()-1].SourcePath;
                        e=e with {Data=JsonSerializer.SerializeToElement(n,Contract.Json)};
                    }
                    if(e.Type is "bootstrapValidated" or "ready")
                    {
                        var n=JsonNode.Parse(e.Data.GetRawText())!;
                        if(e.Type=="bootstrapValidated")n["processStart"]=Contract.ReadJson<ProcessIdentity>(FileOf(p,$"session-{slot}.pid.json")).StartedUtc;
                        else n["versionBuild"]=Contract.RevitVersion;
                        e=e with {Data=JsonSerializer.SerializeToElement(n,Contract.Json)};
                    }
                    if(e.Type=="ready")
                    {
                        es.Add(Extra(e,"dimensionRuleLoaded","bootstrap",new {sha256=p.DimensionRules!.Sha256,rule=DimensionResolution.Parse(p.DimensionRules)}));
                        es.Add(Extra(e,"coordinationRuleLoaded","bootstrap",new {sha256=p.CoordinationRules!.Sha256,rule=CoordinationResolution.Parse(p.CoordinationRules)}));
                    }
                    var index=e.Data.TryGetProperty("modelIndex",out var mi)?mi.GetInt32():0;var m=index>0?models[index-1]:null;var path=m==null?null:Path.Combine(p.RunDirectory,m.OutputFileName);
                    if(e.Type=="apiStarting" && e.Stage=="OpenAndActivateDocument")
                    {
                        var definitions=new[]{new FailureDefinitionInfo("DimensionReferencesInvalid",DimensionResolution.FailureId,"Error","dimension","DetachElements",[],null),new FailureDefinitionInfo("LinkInstanceNeedsReconcile",CoordinationResolution.FailureId,"Warning","coordination",null,[],null)};
                        es.Add(Extra(e,"batchFailureModelStarted","open",new {modelIndex=index,sourcePath=m!.SourcePath,outputPath=path,definitions}));
                    }
                    if(e.Type=="modelVerified")es.Add(Extra(e,"batchFailurePostcondition","afterSave",Post(m!,path!)));
                    es.Add(e);
                    if(e.Type=="apiStarting" && e.Stage=="OpenAndActivateDocument")
                    {
                        foreach(var action in Actions(m!,path!))es.Add(Extra(e,action.Type,action.Stage,action.Data));
                    }
                    if(e.Type=="apiReturned" && e.Stage=="OpenAndActivateDocument")es.Add(Extra(e,"batchFailurePostcondition","afterOpen",Post(m!,path!)));
                }
                object Post(ProbeQueueModel model,string path)=>new {modelIndex=model.Index,sourcePath=model.SourcePath,outputPath=path,
                    dimensionActions=none||warningOnly?Array.Empty<object>():[new {resolution=preferred?"DetachElements":"DeleteElements",elements=new[]{new {id=10L,exists=preferred}}}],
                    coordinationAcceptedActions=none?0:twoCycles?2:1,coordinationElements=none?Array.Empty<object>():[new {id=20L,exists=true}],remainingWarnings=Array.Empty<object>()};
                IReadOnlyList<DiagnosticEvent> Actions(ProbeQueueModel model,string path)
                {
                    var log=new EventWriter(Path.Combine(p.RunDirectory,"synthetic-actions",Guid.NewGuid().ToString("N")),p.RunId,"test");
                    if(!none)
                    {
                        var context=new FailureObservationContext(BatchFailures.Operation,"OpenAndActivateDocument",true,true,true,true,false,true,model.Index,model.SourcePath,path);
                        string Failure(Guid id,string severity,long[] ids,FailureResolutionInfo[] rs,int cycle)
                        {
                            var observationId=Guid.NewGuid().ToString("N");
                            log.WriteConfirmed("messageInspectionFailure","OpenAndActivateDocument",new {modelIndex=model.Index,sourcePath=model.SourcePath,outputPath=path,observationId,scope=context,cycle,documentScope="newMainDocument",failureDefinitionId=id,severity,text="SYNTHETIC",failingElementIds=ids,additionalElementIds=Array.Empty<long>(),resolutions=rs,transactionBeingCommitted=true,attemptedResolutionTypes=Array.Empty<string>(),hasResolutions=rs.Length>0,action="observedBeforeAction"});return observationId;
                        }
                        if(!warningOnly)
                        {
                            var observation=Failure(DimensionResolution.FailureId,"Error",[10],Resolutions(preferred),5);
                            Check(new DimensionRuleDispatcher(p.DimensionRules!).TryApply(context,model.SourcePath,DimensionResolution.FailureId,"Error",[10],Resolutions(preferred),true,[],observation,log,_=>Check(EventReader.Read(log.PrimaryPath).Events.Last().Type=="dimensionActionRequested")));
                        }
                        var engine=new CoordinationRuleDispatcher(p.CoordinationRules!);
                        foreach(var cycle in twoCycles?new[]{5,6}:new[]{5})
                        {
                            var observation=Failure(CoordinationResolution.FailureId,"Warning",[20],[],cycle);var processing=warningOnly||cycle>5?"Continue":"ProceedWithCommit";
                            Check(engine.TryApply(context,model.SourcePath,CoordinationResolution.FailureId,"Warning",[20],false,[],true,[],cycle,observation,log,()=>
                            {Check(EventReader.Read(log.PrimaryPath).Events.Last().Type=="coordinationActionRequested");return new(true,processing,processing);}));
                        }
                    }
                    return none?Array.Empty<DiagnosticEvent>():EventReader.Read(log.PrimaryPath).Events;
                }
            });
        }
        var monitor=new EventWriter(Path.Combine(p.RunDirectory,"_logs"),p.RunId,"parallel-monitor");foreach(var phase in new[]{"allStarted","completed"})monitor.Write("parallelProcessesObserved","monitor",new {phase,allAlive=true,sessionCount=p.SessionCount,pids=Enumerable.Range(1,p.SessionCount).Select(i=>1000+i).ToArray()});
    }
    private sealed class NoInput:TextReader {public override string? ReadLine()=>throw new Exception("Input must not be read");}
    private static string FileOf(ParallelProbePlan p,string name)=>Path.Combine(p.RunDirectory,"_logs",name);
    private static void Check(bool ok,string? reason=null){if(!ok)throw new Exception("Batch failures assertion: "+reason);}
    private static void Throws(Action action){try{action();}catch(Exception e)when(e is IOException or InvalidDataException or InvalidOperationException or ArgumentException){return;}throw new Exception("Expected failure binding rejection");}
    private static (string,Func<Task>) Case(string name,Action<string> run)=>(name,()=>InDirectory(dir=>{run(dir);return Task.CompletedTask;}));
    private static async Task InDirectory(Func<string,Task> run){var dir=Path.Combine(Path.GetTempPath(),"RBfail-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);try{await run(dir);}finally{Directory.Delete(dir,true);}}
}
