using System.Text.Json;

namespace RevitBatch.Core;

// A distinct list route; old list commands never acquire failure-resolution permissions.
public static class BatchFailures
{
    public const string Operation="batch-failures";
    public static bool AllowsSource(FailureObservationContext context,string source,bool coordination)
    {
        if (context.Operation==Operation)
            return context.ModelIndex>0 && context.SourcePath==source && context.OutputPath!=null && Path.IsPathFullyQualified(context.OutputPath) && RsnPath.Parse(source).Normalized==source;
        return source==DimensionResolution.Source && (context.Operation==CoordinationResolution.Operation || !coordination && context.Operation==DimensionResolution.Operation);
    }
    public static void Validate(ParallelProbePlan plan)
    {
        var enabled=plan.DimensionRules!=null || plan.CoordinationRules!=null;
        if (!enabled) return;
        if (plan.DimensionRules==null || plan.CoordinationRules==null || plan.DialogRules==null || plan.Batch==null || !plan.BatchOptions || plan.RuleRemovalSource!=null || plan.ParallelRules)
            throw new InvalidDataException("Обработка ошибок списка требует трёх снимков и отдельного режима без диагностических пауз.");
        DimensionResolution.Parse(plan.DimensionRules);CoordinationResolution.Parse(plan.CoordinationRules);
    }
    public static void ValidateSnapshots(ParallelProbePlan plan,JsonElement root,string logs)
    {
        if (plan.JobOperation==Operation && (!root.TryGetProperty("dialogRules",out var dialogs) || dialogs.Deserialize<DialogRulesSnapshot>(Contract.Json)!=plan.DialogRules))
            throw new InvalidDataException("Снимок диалогов не связан с корневым планом исправления ошибок.");
        foreach(var (key,file,snapshot) in new[] {("dimensionRules","dimension-rule.snapshot.json",plan.DimensionRules),("coordinationRules","coordination-rule.snapshot.json",plan.CoordinationRules)})
        {
            var stored=root.TryGetProperty(key,out var value)?value.Deserialize<DialogRulesSnapshot>(Contract.Json):null;
            if (stored!=snapshot || File.Exists(Path.Combine(logs,file))!=(snapshot!=null) || snapshot!=null && Contract.ReadJson<DialogRulesSnapshot>(Path.Combine(logs,file))!=snapshot)
                throw new InvalidDataException("Снимок обработки ошибок не соответствует корневому/параллельному плану: "+key);
        }
    }
    public static void Verify(ParallelProbePlan plan,IReadOnlyList<DiagnosticEvent> events,ProbeQueueModel[] models)
    {
        bool Evidence(DiagnosticEvent e)=>e.Type.StartsWith("dimension",StringComparison.Ordinal) || e.Type.StartsWith("coordination",StringComparison.Ordinal) ||
            e.Type.StartsWith("batchFailure",StringComparison.Ordinal) || e.Type is "messageInspectionFailure" or "inspectionLinkedSkipped" or "inspectionObserverSkipped" or "messageInspectionObserverFailed";
        if (plan.JobOperation!=Operation)
        {
            if (events.Any(Evidence)) throw new InvalidDataException("Доказательства исправления ошибок переданы прежней команде списка.");
            return;
        }
        if (events.Zip(events.Skip(1)).Any(p=>p.First.TimestampUtc>p.Second.TimestampUtc || p.First.ElapsedMs>p.Second.ElapsedMs))
            throw new InvalidDataException("Нарушен порядок времени первичных событий ошибок.");
        var dim=DimensionResolution.Parse(plan.DimensionRules!);var coord=CoordinationResolution.Parse(plan.CoordinationRules!);
        var ready=events.Single(e=>e.Type=="ready");var bootstrap=events.Single(e=>e.Type=="bootstrapValidated");
        var identity=Contract.ReadJson<ProcessIdentity>(Path.Combine(plan.RunDirectory,"_logs",$"session-{ready.SessionIndex}.pid.json"));
        var claim=Contract.ReadJson<SessionClaim>(Path.Combine(plan.RunDirectory,"_logs",$"session-{ready.SessionIndex}.claim.json"));
        if (claim.StartedUtc!=identity.StartedUtc || bootstrap.Data.GetProperty("processStart").GetDateTimeOffset()!=identity.StartedUtc || ready.Data.GetProperty("versionBuild").GetString()!=Contract.RevitVersion)
            throw new InvalidDataException("Не подтверждены точный старт и версия собственного процесса ошибок.");
        foreach(var (type,snapshot,rule) in new (string,DialogRulesSnapshot,object)[] {("dimensionRuleLoaded",plan.DimensionRules!,dim),("coordinationRuleLoaded",plan.CoordinationRules!,coord)})
        {
            var loaded=events.Single(e=>e.Type==type);
            if (!(bootstrap.Sequence<loaded.Sequence && loaded.Sequence<ready.Sequence) || loaded.Data.GetProperty("sha256").GetString()!=snapshot.Sha256 ||
                JsonSerializer.Serialize(loaded.Data.GetProperty("rule"),Contract.Json)!=JsonSerializer.Serialize(rule,Contract.Json))
                throw new InvalidDataException("Нет первичной загрузки точного правила: "+type);
        }
        if (events.Any(e=>e.Type is "dimensionActionBlocked" or "coordinationActionBlocked" or "inspectionObserverSkipped" or "observerFailed" or "messageInspectionObserverFailed" or "failureObserved" or "awaitingUser"))
            throw new InvalidDataException("Есть ручное сообщение, заблокированная попытка или ошибка наблюдения; автоматическое прохождение не подтверждено.");
        var evidence=events.Where(Evidence).Where(e=>e.Type is not ("dimensionRuleLoaded" or "coordinationRuleLoaded")).ToArray();
        var allowed=new[] {"batchFailureModelStarted","batchFailurePostcondition","messageInspectionFailure","inspectionLinkedSkipped","dimensionActionRequested","dimensionActionResult","coordinationActionRequested","coordinationActionResult"};
        if (evidence.Any(e=>!allowed.Contains(e.Type) || !e.Data.TryGetProperty("modelIndex",out var index) || !models.Any(m=>m.Index==index.GetInt32())))
            throw new InvalidDataException("Неизвестные или чужие события обработки ошибок.");
        var failures=events.Where(e=>e.Type=="messageInspectionFailure").ToArray();
        var requests=events.Where(e=>e.Type is "dimensionActionRequested" or "coordinationActionRequested").ToArray();
        if (failures.Select(e=>e.Data.GetProperty("observationId").GetString()).Distinct().Count()!=failures.Length ||
            requests.Select(e=>e.Data.GetProperty("actionId").GetString()).Distinct().Count()!=requests.Length)
            throw new InvalidDataException("Повтор идентификаторов наблюдения или действия.");
        foreach(var model in models)
        {
            var path=Path.Combine(plan.RunDirectory,model.OutputFileName);
            var own=evidence.Where(e=>e.Data.GetProperty("modelIndex").GetInt32()==model.Index).ToArray();
            var begin=events.Single(e=>e.Type=="apiStarting" && e.Stage=="OpenAndActivateDocument" && e.Data.GetProperty("modelIndex").GetInt32()==model.Index);
            var end=events.Single(e=>e.Type=="apiReturned" && e.Stage==begin.Stage && e.Data.GetProperty("modelIndex").GetInt32()==model.Index);
            foreach(var api in events.Where(e=>e.Type is "apiStarting" or "apiReturned" && e.Data.GetProperty("modelIndex").GetInt32()==model.Index))
                if (api.Data.GetProperty("sourcePath").GetString()!=model.SourcePath)
                    throw new InvalidDataException("API-вызов относится к другому источнику.");
            var catalog=own.Single(e=>e.Type=="batchFailureModelStarted");
            var definitions=catalog.Data.GetProperty("definitions").Deserialize<FailureDefinitionInfo[]>(Contract.Json)!;
            if (!(ready.Sequence<catalog.Sequence && catalog.Sequence<begin.Sequence) ||
                !definitions.Select(d=>d.Key).SequenceEqual(MessageInspection.CandidateKeys) ||
                !definitions.Select(d=>d.FailureDefinitionId).SequenceEqual(new[]{DimensionResolution.FailureId,CoordinationResolution.FailureId}) ||
                definitions.Any(d=>d.Error!=null || string.IsNullOrWhiteSpace(d.Text)) || definitions[0].Severity!="Error" || definitions[1].Severity!="Warning")
                throw new InvalidDataException("Не подтверждён каталог ошибок текущей модели.");
            foreach(var e in own)
                if (e.Data.GetProperty("sourcePath").GetString()!=model.SourcePath || !VerificationTarget.SamePath(e.Data.GetProperty("outputPath").GetString()!,path))
                    throw new InvalidDataException("Сообщение или действие заимствовано у другой модели.");
            var fs=own.Where(e=>e.Type=="messageInspectionFailure").ToArray();
            foreach(var e in own.Where(e=>e.Type is not ("batchFailureModelStarted" or "batchFailurePostcondition")))
                if (!(begin.Sequence<e.Sequence && e.Sequence<end.Sequence) || e.Stage!=begin.Stage)
                    throw new InvalidDataException("Действие/наблюдение вне текущего открытия.");
            foreach(var e in own.Where(e=>e.Type=="inspectionLinkedSkipped"))
                if (!e.Data.GetProperty("isLinked").GetBoolean() || !e.Data.GetProperty("validDocument").GetBoolean() || !e.Data.GetProperty("ownedOpenContext").GetBoolean())
                    throw new InvalidDataException("Не подтверждён связанный документ.");
            Dictionary<string,int> attempts=[];Dictionary<string,int> cycles=[];
            foreach(var failure in fs)
            {
                var f=failure.Data;var id=f.GetProperty("failureDefinitionId").GetGuid();var isDim=id==DimensionResolution.FailureId;
                var ids=f.GetProperty("failingElementIds").Deserialize<long[]>(Contract.Json)!;
                var context=f.GetProperty("scope").Deserialize<FailureObservationContext>(Contract.Json)!;
                var resolutions=f.GetProperty("resolutions").Deserialize<FailureResolutionInfo[]>(Contract.Json)!;
                var cycle=f.GetProperty("cycle").GetInt32();var key=DimensionRuleDispatcher.Key(id,ids);
                if (!Guid.TryParseExact(f.GetProperty("observationId").GetString(),"N",out _) || context.Operation!=Operation || !context.MayObserve ||
                    context.ModelIndex!=model.Index || context.SourcePath!=model.SourcePath || !VerificationTarget.SamePath(context.OutputPath!,path) ||
                    f.GetProperty("documentScope").GetString()!="newMainDocument" || f.GetProperty("action").GetString()!="observedBeforeAction" ||
                    string.IsNullOrWhiteSpace(f.GetProperty("text").GetString()) || ids.Length==0 || ids.Any(i=>i<=0) || ids.Distinct().Count()!=ids.Length || cycle<1 ||
                    !f.GetProperty("transactionBeingCommitted").GetBoolean() || f.GetProperty("attemptedResolutionTypes").GetArrayLength()!=0 ||
                    id!=DimensionResolution.FailureId && id!=CoordinationResolution.FailureId)
                    throw new InvalidDataException("Неполное, неизвестное или чужое наблюдение ошибки.");
                var request=own.Single(e=>e.Type==(isDim?"dimensionActionRequested":"coordinationActionRequested") && e.Data.GetProperty("observationId").GetString()==f.GetProperty("observationId").GetString());
                var result=own.Single(e=>e.Type==(isDim?"dimensionActionResult":"coordinationActionResult") && e.Data.GetProperty("actionId").GetString()==request.Data.GetProperty("actionId").GetString());
                var a=request.Data;var r=result.Data;
                if (!(failure.Sequence<request.Sequence && request.Sequence<result.Sequence) || !Guid.TryParseExact(a.GetProperty("actionId").GetString(),"N",out _) || !r.GetProperty("accepted").GetBoolean() || r.GetProperty("exception").ValueKind!=JsonValueKind.Null)
                    throw new InvalidDataException("Нет принятого действия после первичного намерения.");
                foreach(var d in new[]{a,r})
                    if (d.GetProperty("ruleId").GetString()!=(isDim?dim.Id:coord.Id) || d.GetProperty("rulesSha256").GetString()!=(isDim?plan.DimensionRules!.Sha256:plan.CoordinationRules!.Sha256) ||
                        d.GetProperty("failureDefinitionId").GetGuid()!=id || d.GetProperty("failureKey").GetString()!=key || d.GetProperty("observationId").GetString()!=f.GetProperty("observationId").GetString())
                        throw new InvalidDataException("Действие не связано с точным снимком/сообщением.");
                attempts[key]=attempts.GetValueOrDefault(key)+1;
                if (isDim)
                {
                    var selected=DimensionResolution.Select(dim,id,f.GetProperty("severity").GetString()!,resolutions);
                    if (!f.GetProperty("hasResolutions").GetBoolean() || selected==null || attempts[key]!=1 || a.GetProperty("resolution").GetString()!=selected || r.GetProperty("resolution").GetString()!=selected || r.GetProperty("processingResult").GetString()!="ProceedWithCommit")
                        throw new InvalidDataException("Нет единственного допустимого исправления размеров.");
                }
                else
                {
                    if (!CoordinationResolution.MayApply(coord,context,model.SourcePath,id,f.GetProperty("severity").GetString()!,ids,f.GetProperty("hasResolutions").GetBoolean(),resolutions,true,[],cycle) ||
                        attempts[key]>coord.MaxAttempts || cycle<=cycles.GetValueOrDefault(key) || r.GetProperty("warningPresentAfterAction").GetBoolean() ||
                        r.GetProperty("processingResultBefore").GetString() is not ("Continue" or "ProceedWithCommit") || r.GetProperty("processingResultBefore").GetString()!=r.GetProperty("processingResultAfter").GetString())
                        throw new InvalidDataException("Не подтверждено ограниченное удаление предупреждения без сброса recommit.");
                    foreach(var d in new[]{a,r})
                        if (d.GetProperty("action").GetString()!="deleteWarning" || d.GetProperty("cycle").GetInt32()!=cycle || d.GetProperty("attempt").GetInt32()!=attempts[key] || d.GetProperty("processingResultMode").GetString()!="unchanged")
                            throw new InvalidDataException("Неверное действие или цикл координаций.");
                    cycles[key]=cycle;
                }
            }
            if (own.Count(e=>e.Type is "dimensionActionRequested" or "coordinationActionRequested")!=fs.Length || own.Count(e=>e.Type is "dimensionActionResult" or "coordinationActionResult")!=fs.Length)
                throw new InvalidDataException("Лишнее действие без своего наблюдения.");
            var posts=own.Where(e=>e.Type=="batchFailurePostcondition").ToArray();
            if (posts.Length!=2) throw new InvalidDataException("Нет двух проверок элементов: после открытия и сохранения.");
            var saveStart=events.Single(e=>e.Type=="apiStarting" && e.Stage==(plan.Batch!.Mode=="detach"?"SaveAs":"Save") && e.Data.GetProperty("modelIndex").GetInt32()==model.Index);
            var saveEnd=events.Single(e=>e.Type=="apiReturned" && e.Stage==saveStart.Stage && e.Data.GetProperty("modelIndex").GetInt32()==model.Index);
            var verified=events.Single(e=>e.Type=="modelVerified" && e.Data.GetProperty("modelIndex").GetInt32()==model.Index);
            foreach(var post in posts)
            {
                var afterOpen=post.Stage=="afterOpen";
                if (afterOpen?!(end.Sequence<post.Sequence && post.Sequence<saveStart.Sequence):post.Stage!="afterSave" || !(saveEnd.Sequence<post.Sequence && post.Sequence<verified.Sequence))
                    throw new InvalidDataException("Проверка элементов вне своей фазы.");
                if (posts.Count(e=>e.Stage==post.Stage)!=1) throw new InvalidDataException("Повтор фазы проверки элементов.");
                var d=post.Data;var ds=d.GetProperty("dimensionActions").EnumerateArray().ToArray();var dr=own.Where(e=>e.Type=="dimensionActionRequested").ToArray();
                if (ds.Length!=dr.Length || d.GetProperty("coordinationAcceptedActions").GetInt32()!=fs.Count(e=>e.Data.GetProperty("failureDefinitionId").GetGuid()==CoordinationResolution.FailureId))
                    throw new InvalidDataException("Не все действия проверены после открытия/сохранения.");
                foreach(var req in dr)
                {
                    var f=fs.Single(e=>e.Data.GetProperty("observationId").GetString()==req.Data.GetProperty("observationId").GetString()).Data;
                    var elements=ds.Single(a=>a.GetProperty("resolution").GetString()==req.Data.GetProperty("resolution").GetString() && a.GetProperty("elements").EnumerateArray().Select(e=>e.GetProperty("id").GetInt64()).SequenceEqual(f.GetProperty("failingElementIds").Deserialize<long[]>(Contract.Json)!)).GetProperty("elements");
                    if (req.Data.GetProperty("resolution").GetString()=="DeleteElements" && elements.EnumerateArray().Any(e=>e.GetProperty("exists").GetBoolean()))
                        throw new InvalidDataException("Удалённый размер существует после открытия/сохранения.");
                }
                var expected=fs.Where(e=>e.Data.GetProperty("failureDefinitionId").GetGuid()==CoordinationResolution.FailureId).SelectMany(e=>e.Data.GetProperty("failingElementIds").Deserialize<long[]>(Contract.Json)!).Distinct().Order();
                var links=d.GetProperty("coordinationElements").EnumerateArray().ToArray();
                if (!links.Select(e=>e.GetProperty("id").GetInt64()).Order().SequenceEqual(expected) || links.Any(e=>!e.GetProperty("exists").GetBoolean()))
                    throw new InvalidDataException("Элемент связи потерян после открытия/сохранения.");
            }
        }
    }
}
