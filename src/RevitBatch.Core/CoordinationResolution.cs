using System.Text.Json;
using System.Text.Json.Serialization;

namespace RevitBatch.Core;

public sealed record CoordinationRule(int SchemaVersion,string Id,Guid FailureDefinitionId,string Action,bool Enabled,int MaxAttempts);

public sealed record CoordinationDeleteCheck(bool WarningAbsent,string Before,string After);

public static class CoordinationResolution
{
    public const string Operation="probe-coordination";
    public static readonly Guid FailureId=Guid.Parse("3d983f31-9ee3-4c3a-bed8-663b32cecec5");
    public static CoordinationRule Parse(DialogRulesSnapshot snapshot)
    {
        try
        {
            var bytes=snapshot.Bytes();using var document=JsonDocument.Parse(bytes);
            var fields=new[] {"schemaVersion","id","failureDefinitionId","action","enabled","maxAttempts"};
            if (document.RootElement.ValueKind!=JsonValueKind.Object || !document.RootElement.EnumerateObject().Select(p=>p.Name).Order().SequenceEqual(fields.Order()))
                throw new InvalidDataException("Неизвестные, повторные или пропущенные поля правила координаций.");
            var rule=JsonSerializer.Deserialize<CoordinationRule>(bytes,new JsonSerializerOptions(Contract.Json)
                {PropertyNameCaseInsensitive=false,UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow})!;
            if (rule.SchemaVersion!=1 || string.IsNullOrWhiteSpace(rule.Id) || rule.FailureDefinitionId!=FailureId || rule.Action!="deleteWarning" || rule.MaxAttempts!=2)
                throw new InvalidDataException("Правило координаций выходит за согласованное предупреждение и предел двух циклов.");
            return rule;
        }
        catch(Exception ex) when (ex is JsonException or InvalidOperationException or FormatException or ArgumentException)
        {throw new InvalidDataException("Не удалось прочитать правило координаций: "+ex.Message,ex);}
    }
    public static bool MayApply(CoordinationRule rule,FailureObservationContext context,string source,Guid id,string severity,
        long[] ids,bool hasResolutions,FailureResolutionInfo[] resolutions,bool committing,string[] nativeAttempts,int cycle)=>
        rule.Enabled && BatchFailures.AllowsSource(context,source,coordination:true) && context.MayObserve && id==rule.FailureDefinitionId &&
        severity=="Warning" && ids.Length>0 && ids.All(id=>id>0) && ids.Distinct().Count()==ids.Length && !hasResolutions && resolutions.Length==0 && committing && nativeAttempts.Length==0 && cycle>0;

    public static void Verify(SessionManifest m,IReadOnlyList<DiagnosticEvent> es)
    {
        var snapshot=m.CoordinationRules!;var rule=Parse(snapshot);
        if (Contract.ReadJson<DialogRulesSnapshot>(Path.Combine(m.LogsDirectory,"coordination-rule.snapshot.json"))!=snapshot)
            throw new InvalidDataException("Снимок правила координаций не соответствует манифесту.");
        var loaded=es.Single(e=>e.Type=="coordinationRuleLoaded");
        if (!(es.Single(e=>e.Type=="bootstrapValidated").Sequence<loaded.Sequence && loaded.Sequence<es.Single(e=>e.Type=="ready").Sequence) ||
            loaded.Data.GetProperty("sha256").GetString()!=snapshot.Sha256 || loaded.Data.GetProperty("rule").Deserialize<CoordinationRule>(Contract.Json)!=rule)
            throw new InvalidDataException("Не подтверждена загрузка правила координаций.");
        var definition=es.Single(e=>e.Type=="messageInspectionCatalog").Data.GetProperty("definitions")[1];
        if (definition.GetProperty("failureDefinitionId").GetGuid()!=FailureId || definition.GetProperty("severity").GetString()!="Warning" ||
            definition.GetProperty("defaultResolutionType").ValueKind!=JsonValueKind.Null || definition.GetProperty("resolutions").GetArrayLength()!=0 ||
            !es.Single(e=>e.Type=="messageInspectionOptions").Data.GetProperty("automaticCoordinationActions").GetBoolean())
            throw new InvalidDataException("Не подтверждён GUID или режим координаций.");
        var start=es.Single(e=>e.Type=="apiStarting");var end=es.Single(e=>e.Type=="apiReturned");
        var failures=es.Where(e=>e.Type=="messageInspectionFailure" && e.Data.GetProperty("failureDefinitionId").GetGuid()==FailureId).ToArray();
        var requests=es.Where(e=>e.Type=="coordinationActionRequested").ToArray();var results=es.Where(e=>e.Type=="coordinationActionResult").ToArray();
        if (failures.Length==0 || failures.Length!=requests.Length || requests.Length!=results.Length ||
            requests.Select(e=>e.Data.GetProperty("actionId").GetString()).Distinct().Count()!=requests.Length ||
            requests.Select(e=>e.Data.GetProperty("observationId").GetString()).Distinct().Count()!=requests.Length)
            throw new InvalidDataException("Не каждое предупреждение координаций имеет отдельное принятое действие.");
        Dictionary<string,int> counts=[];Dictionary<string,int> cycles=[];
        foreach(var request in requests)
        {
            var a=request.Data;var failure=failures.Single(e=>e.Data.GetProperty("observationId").GetString()==a.GetProperty("observationId").GetString());var f=failure.Data;
            var result=results.Single(e=>e.Data.GetProperty("actionId").GetString()==a.GetProperty("actionId").GetString());var r=result.Data;
            var ids=f.GetProperty("failingElementIds").Deserialize<long[]>(Contract.Json)!;
            var key=DimensionRuleDispatcher.Key(FailureId,ids);var cycle=f.GetProperty("cycle").GetInt32();
            var scope=f.GetProperty("scope").Deserialize<FailureObservationContext>(Contract.Json)!;
            var attempt=counts.GetValueOrDefault(key)+1;counts[key]=attempt;
            if (!MayApply(rule,scope,m.SourcePath,f.GetProperty("failureDefinitionId").GetGuid(),f.GetProperty("severity").GetString()!,ids,
                    f.GetProperty("hasResolutions").GetBoolean(),f.GetProperty("resolutions").Deserialize<FailureResolutionInfo[]>(Contract.Json)!,
                    f.GetProperty("transactionBeingCommitted").GetBoolean(),f.GetProperty("attemptedResolutionTypes").Deserialize<string[]>(Contract.Json)!,cycle) ||
                !Guid.TryParseExact(a.GetProperty("actionId").GetString(),"N",out _) || !Guid.TryParseExact(a.GetProperty("observationId").GetString(),"N",out _) ||
                cycle<=cycles.GetValueOrDefault(key) || attempt>rule.MaxAttempts ||
                !(start.Sequence<failure.Sequence && failure.Sequence<request.Sequence && request.Sequence<result.Sequence && result.Sequence<end.Sequence) ||
                !r.GetProperty("accepted").GetBoolean() || r.GetProperty("warningPresentAfterAction").GetBoolean() || r.GetProperty("exception").ValueKind!=JsonValueKind.Null ||
                r.GetProperty("processingResultBefore").GetString() is not ("Continue" or "ProceedWithCommit") ||
                r.GetProperty("processingResultAfter").GetString()!=r.GetProperty("processingResultBefore").GetString())
                throw new InvalidDataException("Не подтверждено допустимое удаление своего предупреждения внутри открытия.");
            cycles[key]=cycle;
            foreach(var e in new[] {request,result})
            {
                var d=e.Data;
                if (e.Stage!="OpenAndActivateDocument" || d.GetProperty("ruleId").GetString()!=rule.Id || d.GetProperty("rulesSha256").GetString()!=snapshot.Sha256 ||
                    d.GetProperty("modelIndex").GetInt32()!=1 || d.GetProperty("sourcePath").GetString()!=m.SourcePath || d.GetProperty("failureDefinitionId").GetGuid()!=FailureId ||
                    d.GetProperty("action").GetString()!="deleteWarning" || d.GetProperty("failureKey").GetString()!=key || d.GetProperty("observationId").GetString()!=f.GetProperty("observationId").GetString() ||
                    d.GetProperty("cycle").GetInt32()!=cycle || d.GetProperty("attempt").GetInt32()!=attempt || d.GetProperty("processingResultMode").GetString()!="unchanged")
                    throw new InvalidDataException("Действие координаций не связано с правилом, моделью и циклом.");
            }
        }
        var post=es.Single(e=>e.Type=="coordinationPostcondition");
        var expected=failures.SelectMany(e=>e.Data.GetProperty("failingElementIds").Deserialize<long[]>(Contract.Json)!).Distinct().Order().ToArray();
        var elements=post.Data.GetProperty("elements").EnumerateArray().ToArray();
        if (!(end.Sequence<post.Sequence && post.Sequence<es.Single(e=>e.Type=="messageInspectionOpened").Sequence) || post.Data.GetProperty("sourcePath").GetString()!=m.SourcePath ||
            post.Data.GetProperty("acceptedActions").GetInt32()!=requests.Length || !elements.Select(e=>e.GetProperty("id").GetInt64()).Order().SequenceEqual(expected) ||
            elements.Any(e=>!e.GetProperty("exists").GetBoolean()))
            throw new InvalidDataException("Не подтверждена сохранность элементов связи после удаления предупреждения.");
        foreach(var e in es.Where(e=>e.Type=="awaitingUser"))
            if (!(start.Sequence<e.Sequence && e.Sequence<end.Sequence) || e.Stage!=start.Stage || e.Data.GetProperty("modelIndex").GetInt32()!=1 ||
                e.Data.GetProperty("sourcePath").GetString()!=m.SourcePath || e.Data.GetProperty("dialogId").GetString()!="TaskDialog_Unresolved_References" ||
                e.Data.GetProperty("argsType").GetString()!="Autodesk.Revit.UI.Events.TaskDialogShowingEventArgs" || e.Data.GetProperty("action").GetString()!="manual" ||
                e.Data.GetProperty("outputPath").ValueKind!=JsonValueKind.Null)
                throw new InvalidDataException("Есть ручное предупреждение или неизвестное окно; автоматическое прохождение не подтверждено.");
        if (es.Any(e=>e.Type=="coordinationActionBlocked" || e.Type=="messageInspectionFailure" &&
            e.Data.GetProperty("failureDefinitionId").GetGuid()!=FailureId && e.Data.GetProperty("failureDefinitionId").GetGuid()!=DimensionResolution.FailureId))
            throw new InvalidDataException("Есть повторное блокирование или неизвестное сообщение.");
    }
}

public sealed class CoordinationRuleDispatcher
{
    private readonly DialogRulesSnapshot snapshot;
    private readonly CoordinationRule rule;
    private readonly Dictionary<string,int> attempts=[];
    private readonly Dictionary<string,int> cycles=[];
    public CoordinationRuleDispatcher(DialogRulesSnapshot snapshot){this.snapshot=snapshot;rule=CoordinationResolution.Parse(snapshot);}
    public bool TryApply(FailureObservationContext context,string source,Guid id,string severity,long[] ids,bool hasResolutions,
        FailureResolutionInfo[] resolutions,bool committing,string[] nativeAttempts,int cycle,string observationId,EventWriter log,Func<CoordinationDeleteCheck> deleteAndCheckAbsent)
    {
        if (!CoordinationResolution.MayApply(rule,context,source,id,severity,ids,hasResolutions,resolutions,committing,nativeAttempts,cycle)) return false;
        var key=DimensionRuleDispatcher.Key(id,ids);var attempt=attempts.GetValueOrDefault(key)+1;
        if (attempt>rule.MaxAttempts || cycle<=cycles.GetValueOrDefault(key))
        {log.Write("coordinationActionBlocked",context.Stage,new {failureKey=key,cycle,reason="Предел обработки предупреждения достигнут; дальнейшее действие ручное."});return false;}
        attempts[key]=attempt;cycles[key]=cycle;
        var data=new {actionId=Guid.NewGuid().ToString("N"),ruleId=rule.Id,rulesSha256=snapshot.Sha256,modelIndex=context.Operation==BatchFailures.Operation?context.ModelIndex:1,sourcePath=source,outputPath=context.OutputPath,
            failureDefinitionId=id,action=rule.Action,failureKey=key,observationId,cycle,attempt,processingResultMode="unchanged"};
        if (!log.WriteConfirmed("coordinationActionRequested",context.Stage,data)) return false;
        try
        {
            var check=deleteAndCheckAbsent();
            var accepted=check.WarningAbsent && (check.Before is "Continue" or "ProceedWithCommit") && check.After==check.Before;
            log.Write("coordinationActionResult",context.Stage,new {data.actionId,data.ruleId,data.rulesSha256,data.modelIndex,data.sourcePath,data.outputPath,data.failureDefinitionId,
                data.action,data.failureKey,data.observationId,data.cycle,data.attempt,data.processingResultMode,accepted,warningPresentAfterAction=!check.WarningAbsent,processingResultBefore=check.Before,processingResultAfter=check.After,exception=(string?)null});
            return accepted;
        }
        catch(Exception ex)
        {
            log.Write("coordinationActionResult",context.Stage,new {data.actionId,data.ruleId,data.rulesSha256,data.modelIndex,data.sourcePath,data.outputPath,data.failureDefinitionId,
                data.action,data.failureKey,data.observationId,data.cycle,data.attempt,data.processingResultMode,accepted=false,warningPresentAfterAction=(bool?)null,processingResultBefore=(string?)null,processingResultAfter=(string?)null,exception=ex.ToString()});
            return false;
        }
    }
}
