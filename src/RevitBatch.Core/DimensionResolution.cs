using System.Text.Json;
using System.Text.Json.Serialization;

namespace RevitBatch.Core;

public sealed record DimensionRule(int SchemaVersion, string Id, Guid FailureDefinitionId, string PreferredResolution,
    string FallbackResolution, bool Enabled, int MaxAttempts);

// The first failure-resolution gate is deliberately separate from list execution and read-only inspection.
public static class DimensionResolution
{
    public const string Operation = "probe-dimension";
    public const string Source = "RSN://revit/Test/Test_ALL_R25.rvt";
    public static readonly Guid FailureId = Guid.Parse("b44c8ba0-7a86-44c1-bbf1-2de8e2017266");
    public static DimensionRule Parse(DialogRulesSnapshot snapshot)
    {
        try
        {
            using var document = JsonDocument.Parse(snapshot.Bytes());
            var fields = new[] { "schemaVersion", "id", "failureDefinitionId", "preferredResolution", "fallbackResolution", "enabled", "maxAttempts" };
            if (document.RootElement.ValueKind != JsonValueKind.Object ||
                !document.RootElement.EnumerateObject().Select(p=>p.Name).Order().SequenceEqual(fields.Order()))
                throw new InvalidDataException("Неизвестные, повторные или пропущенные поля правила размеров.");
            var rule = JsonSerializer.Deserialize<DimensionRule>(snapshot.Bytes(), new JsonSerializerOptions(Contract.Json)
                { PropertyNameCaseInsensitive=false, UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow })!;
            if (rule.SchemaVersion!=1 || string.IsNullOrWhiteSpace(rule.Id) || rule.FailureDefinitionId!=FailureId ||
                rule.PreferredResolution!="DetachElements" || rule.FallbackResolution!="DeleteElements" || rule.MaxAttempts!=1)
                throw new InvalidDataException("Правило размеров выходит за согласованное действие и предел одной попытки.");
            return rule;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException or ArgumentException)
        { throw new InvalidDataException("Не удалось прочитать правило размеров: "+ex.Message,ex); }
    }
    public static string? Select(DimensionRule rule, Guid id, string severity, FailureResolutionInfo[] resolutions)
    {
        if (!rule.Enabled || id!=rule.FailureDefinitionId || severity!="Error" ||
            resolutions.Any(r=>r.Error!=null) || resolutions.Select(r=>r.Type).Distinct().Count()!=resolutions.Length) return null;
        var preferred=resolutions.SingleOrDefault(r=>r.Type==rule.PreferredResolution);
        var fallback=resolutions.SingleOrDefault(r=>r.Type==rule.FallbackResolution);
        if (preferred?.Available==true) return preferred.Permitted==true ? preferred.Type : null;
        // Missing/unknown availability is not permission to delete the dimension.
        return preferred?.Available==false && fallback?.Available==true && fallback.Permitted==true ? fallback.Type : null;
    }

    public static void Verify(SessionManifest m, IReadOnlyList<DiagnosticEvent> es)
    {
        var snapshot=m.DimensionRules!; var rule=Parse(snapshot);
        if (es.Single(e=>e.Type=="messageInspectionOpened").Data.GetProperty("isReadOnly").GetBoolean())
            throw new InvalidDataException("Модель после исправления доступна только для чтения.");
        if (es.Single(e=>e.Type=="messageInspectionCatalog").Data.GetProperty("definitions")[0].GetProperty("failureDefinitionId").GetGuid()!=FailureId ||
            !es.Single(e=>e.Type=="messageInspectionOptions").Data.GetProperty("automaticFailureActions").GetBoolean())
            throw new InvalidDataException("Изменён GUID каталога или режим исправления размеров.");
        var diskSnapshot=Contract.ReadJson<DialogRulesSnapshot>(Path.Combine(m.LogsDirectory,"dimension-rule.snapshot.json"));
        if (diskSnapshot!=snapshot) throw new InvalidDataException("Снимок правила размеров не соответствует манифесту.");
        var loaded=es.Single(e=>e.Type=="dimensionRuleLoaded");
        var ready=es.Single(e=>e.Type=="ready");
        if (loaded.Sequence>=ready.Sequence || loaded.Data.GetProperty("sha256").GetString()!=snapshot.Sha256 ||
            loaded.Data.GetProperty("rule").Deserialize<DimensionRule>(Contract.Json)!=rule)
            throw new InvalidDataException("Не подтверждена загрузка снимка правила размеров.");
        var start=es.Single(e=>e.Type=="apiStarting"); var end=es.Single(e=>e.Type=="apiReturned");
        var requests=es.Where(e=>e.Type=="dimensionActionRequested").ToArray();
        var results=es.Where(e=>e.Type=="dimensionActionResult").ToArray();
        if (requests.Length==0 || requests.Length!=results.Length ||
            requests.Select(e=>e.Data.GetProperty("actionId").GetString()).Distinct().Count()!=requests.Length ||
            requests.Select(e=>e.Data.GetProperty("failureKey").GetString()).Distinct().Count()!=requests.Length)
            throw new InvalidDataException("Нет отдельной успешной попытки исправления размеров или есть повтор.");
        foreach(var request in requests)
        {
            var d=request.Data;
            var result=results.Single(e=>e.Data.GetProperty("actionId").GetString()==d.GetProperty("actionId").GetString());
            var failure=es.Single(e=>e.Type=="messageInspectionFailure" && e.Data.GetProperty("observationId").GetString()==d.GetProperty("observationId").GetString());
            var f=failure.Data;
            var resolutions=f.GetProperty("resolutions").Deserialize<FailureResolutionInfo[]>(Contract.Json)!;
            var ids=f.GetProperty("failingElementIds").Deserialize<long[]>(Contract.Json)!;
            var scope=f.GetProperty("scope").Deserialize<FailureObservationContext>(Contract.Json)!;
            if (scope.Operation!=m.Operation || !scope.MayObserve) throw new InvalidDataException("Не подтверждена область исправления размеров.");
            var selected=Select(rule,f.GetProperty("failureDefinitionId").GetGuid(),f.GetProperty("severity").GetString()!,resolutions);
            if (!Guid.TryParseExact(f.GetProperty("observationId").GetString(),"N",out _) || selected==null || ids.Length==0 || f.GetProperty("attemptedResolutionTypes").GetArrayLength()!=0 || !f.GetProperty("transactionBeingCommitted").GetBoolean() || !(start.Sequence<failure.Sequence && failure.Sequence<request.Sequence && request.Sequence<result.Sequence && result.Sequence<end.Sequence) ||
                !Guid.TryParseExact(d.GetProperty("actionId").GetString(),"N",out _) ||
                d.GetProperty("failureKey").GetString()!=DimensionRuleDispatcher.Key(FailureId,ids) ||
                d.GetProperty("resolution").GetString()!=selected ||
                !result.Data.GetProperty("accepted").GetBoolean() || result.Data.GetProperty("exception").ValueKind!=JsonValueKind.Null ||
                result.Data.GetProperty("processingResult").GetString()!="ProceedWithCommit")
                throw new InvalidDataException("Не подтверждено допустимое исправление размеров внутри собственного открытия.");
            foreach(var e in new[] {request,result})
            {
                var a=e.Data;
                if (e.Stage!="OpenAndActivateDocument" || a.GetProperty("ruleId").GetString()!=rule.Id || a.GetProperty("rulesSha256").GetString()!=snapshot.Sha256 ||
                    a.GetProperty("modelIndex").GetInt32()!=1 || a.GetProperty("sourcePath").GetString()!=m.SourcePath ||
                    a.GetProperty("failureDefinitionId").GetGuid()!=FailureId || a.GetProperty("resolution").GetString()!=selected ||
                    a.GetProperty("observationId").GetString()!=f.GetProperty("observationId").GetString() || a.GetProperty("failureKey").GetString()!=d.GetProperty("failureKey").GetString())
                    throw new InvalidDataException("Действие не связано с правилом, сообщением и своей моделью.");
            }
        }
        var candidates=es.Where(e=>e.Type=="messageInspectionFailure" && e.Data.GetProperty("failureDefinitionId").GetGuid()==FailureId).ToArray();
        if (candidates.Length!=requests.Length) throw new InvalidDataException("Не каждое сообщение размеров имеет принятое исправление; возможен ручной ответ.");
        var post=es.Single(e=>e.Type=="dimensionPostcondition");
        if (post.Sequence<=end.Sequence || post.Sequence>=es.Single(e=>e.Type=="messageInspectionOpened").Sequence || post.Data.GetProperty("sourcePath").GetString()!=m.SourcePath)
            throw new InvalidDataException("Нет проверки элементов после открытия.");
        var actions=post.Data.GetProperty("actions").EnumerateArray().ToArray();
        if (actions.Length!=requests.Length) throw new InvalidDataException("Не все результаты исправления проверены после открытия.");
        foreach(var request in requests)
        {
            var failure=es.Single(e=>e.Type=="messageInspectionFailure" && e.Data.GetProperty("observationId").GetString()==request.Data.GetProperty("observationId").GetString());
            var ids=failure.Data.GetProperty("failingElementIds").Deserialize<long[]>(Contract.Json)!;
            var action=actions.Single(a=>a.GetProperty("resolution").GetString()==request.Data.GetProperty("resolution").GetString() &&
                a.GetProperty("elements").EnumerateArray().Select(e=>e.GetProperty("id").GetInt64()).SequenceEqual(ids));
            if (action.GetProperty("resolution").GetString()=="DeleteElements" && action.GetProperty("elements").EnumerateArray().Any(e=>e.GetProperty("exists").GetBoolean()))
                throw new InvalidDataException("Удаляемый размер остался в открытом документе.");
        }
        if (es.Any(e=>e.Type is "dimensionActionBlocked" or "dimensionObserverSkipped"))
            throw new InvalidDataException("Исправление блокировалось или область callback не подтверждена.");
    }
}

public sealed class DimensionRuleDispatcher
{
    private readonly DialogRulesSnapshot snapshot;
    private readonly DimensionRule rule;
    private readonly HashSet<string> attempted=[];
    public DimensionRuleDispatcher(DialogRulesSnapshot snapshot) {this.snapshot=snapshot;rule=DimensionResolution.Parse(snapshot);}
    public static string Key(Guid id,long[] ids)=>id+":"+string.Join(',',ids.Order());
    public bool TryApply(FailureObservationContext context,string source,Guid id,string severity,long[] ids,
        FailureResolutionInfo[] resolutions,bool transactionBeingCommitted,string[] nativeAttempts,string observationId,EventWriter log,Action<string> resolveAndRecommit)
    {
        if (!BatchFailures.AllowsSource(context,source,coordination:false) || !context.MayObserve || ids.Length==0 || ids.Any(i=>i<=0) || ids.Distinct().Count()!=ids.Length || !transactionBeingCommitted || nativeAttempts.Length!=0) return false;
        var selected=DimensionResolution.Select(rule,id,severity,resolutions);
        if (selected==null) return false;
        var key=Key(id,ids);
        if (!attempted.Add(key))
        {log.Write("dimensionActionBlocked",context.Stage,new {reason="Одна попытка уже выполнена; дальнейшее действие ручное.",failureKey=key});return false;}
        var actionId=Guid.NewGuid().ToString("N");
        var data=new {actionId,ruleId=rule.Id,rulesSha256=snapshot.Sha256,modelIndex=context.Operation==BatchFailures.Operation?context.ModelIndex:1,sourcePath=source,outputPath=context.OutputPath,failureDefinitionId=id,
            resolution=selected,failureKey=key,observationId};
        if (!log.WriteConfirmed("dimensionActionRequested",context.Stage,data)) return false;
        try {resolveAndRecommit(selected);}
        catch(Exception ex)
        {
            log.Write("dimensionActionResult",context.Stage,new {data.actionId,data.ruleId,data.rulesSha256,data.modelIndex,data.sourcePath,data.outputPath,
                data.failureDefinitionId,data.resolution,data.failureKey,data.observationId,accepted=false,processingResult=(string?)null,exception=ex.ToString()});
            return false;
        }
        log.Write("dimensionActionResult",context.Stage,new {data.actionId,data.ruleId,data.rulesSha256,data.modelIndex,data.sourcePath,data.outputPath,
            data.failureDefinitionId,data.resolution,data.failureKey,data.observationId,accepted=true,processingResult="ProceedWithCommit",exception=(string?)null});
        return true;
    }
}
