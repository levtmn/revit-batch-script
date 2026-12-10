using System.Text.Json;

namespace RevitBatch.Core;

public sealed record FailureObservationContext(string Operation, string Stage, bool OwnsClaim, bool Active,
    bool Executing, bool ApiInProgress, bool Finished, bool NewMainDocument, int ModelIndex=1, string? SourcePath=null, string? OutputPath=null)
{
    public bool MayObserve => (MessageInspection.IsOperation(Operation) || Operation==BatchFailures.Operation && ModelIndex>0 && SourcePath!=null && OutputPath!=null) && Stage == "OpenAndActivateDocument" &&
        OwnsClaim && Active && Executing && ApiInProgress && !Finished && NewMainDocument;
}

public sealed record FailureResolutionInfo(string Type, string? Caption, bool? Available, bool? Permitted, string? Error);
public sealed record FailureDefinitionInfo(string Key, Guid FailureDefinitionId, string? Severity, string? Text,
    string? DefaultResolutionType, FailureResolutionInfo[] Resolutions, string? Error);
public sealed record MessageInspectionCheck(bool Passed, bool OpenSucceeded, int FailureMessages,
    string[] ObservedCandidates, string[] Issues);

public static class MessageInspection
{
    public const string Operation = "inspect-messages";
    public static bool IsOperation(string operation) => operation is Operation or DimensionResolution.Operation or CoordinationResolution.Operation;
    public static readonly string[] CandidateKeys = ["DimensionReferencesInvalid", "LinkInstanceNeedsReconcile"];
    public static void Validate(SessionManifest manifest)
    {
        if (IsOperation(manifest.Operation) && (manifest.Mode != "detach" || manifest.Audit || !manifest.OpenAllWorksets ||
            manifest.DialogRules != null || manifest.RuleRemovalSource != null || manifest.ParallelRules || manifest.Verification != null ||
            manifest.SaveFailureModelIndex != null || manifest.SequenceSources == null || manifest.SequenceSources.Length != 0))
            throw new InvalidDataException("Исследование сообщений требует отсоединения, всех наборов, без Audit, правил диалогов и сохранения.");
        if ((manifest.Operation is DimensionResolution.Operation or CoordinationResolution.Operation) && manifest.SourcePath != DimensionResolution.Source)
            throw new InvalidDataException("Опыт размеров ограничен согласованной Test_ALL_R25.");
    }

    public static MessageInspectionCheck Review(string directory)
    {
        var openSucceeded = false;
        var failureMessages = 0;
        string[] observedCandidates = [];
        try
        {
            var logs = Path.Combine(directory, "_logs");
            var manifestPath = Path.Combine(logs, "session-1.manifest.json");
            var m = Contract.ReadJson<SessionManifest>(manifestPath);
            if (!IsOperation(m.Operation)) throw new InvalidDataException("Это не задание исследования сообщений.");
            m.Validate(m.Token, Contract.BuildId, manifestPath);
            var automatic=m.Operation is DimensionResolution.Operation or CoordinationResolution.Operation;
            var coordination=m.Operation==CoordinationResolution.Operation;
            if (m.BuildId != Contract.BuildId || m.SessionIndex != 1 || !VerificationTarget.SamePath(m.RunDirectory, directory))
                throw new InvalidDataException("Чужая сборка или папка исследования.");
            var plan=Contract.ReadJson<JsonElement>(Path.Combine(logs,"run-plan.json"));
            if (plan.GetProperty("runId").GetString()!=m.RunId || plan.GetProperty("buildId").GetString()!=m.BuildId ||
                plan.GetProperty("operation").GetString()!=m.Operation || plan.GetProperty("source").GetString()!=m.SourcePath ||
                plan.GetProperty("mode").GetString()!="detach" || plan.GetProperty("audit").GetBoolean() || !plan.GetProperty("openAllWorksets").GetBoolean())
                throw new InvalidDataException("План не соответствует исследуемой модели.");
            if (automatic && plan.GetProperty("dimensionRules").Deserialize<DialogRulesSnapshot>(Contract.Json)!=m.DimensionRules)
                throw new InvalidDataException("План не связан со снимком правила размеров.");
            if (coordination && plan.GetProperty("coordinationRules").Deserialize<DialogRulesSnapshot>(Contract.Json)!=m.CoordinationRules)
                throw new InvalidDataException("План не связан со снимком правила координаций.");
            var identity = Contract.ReadJson<ProcessIdentity>(Path.Combine(logs, "session-1.pid.json"));
            var claim = Contract.ReadJson<SessionClaim>(Path.Combine(logs, "session-1.claim.json"));
            if (identity.Pid <= 0 || claim.Pid != identity.Pid || claim.StartedUtc != identity.StartedUtc ||
                claim.RunId != m.RunId || claim.BuildId != m.BuildId || claim.SessionIndex != 1)
                throw new InvalidDataException("Не подтверждён собственный процесс исследования.");
            var read = EventReader.Read(Path.Combine(logs, "session-1.events.jsonl"));
            var es = read.Events.ToArray();
            if (read.Issues.Count != 0 || es.Length == 0 || es.Where((e,i) => e.Sequence != i+1).Any() ||
                es.Any(e => e.SchemaVersion!=Contract.SchemaVersion || e.RunId != m.RunId || e.BuildId != m.BuildId || e.Pid != identity.Pid || e.SessionIndex != 1 || e.Source != "session-1" || e.LogWriteError != null) ||
                es.Zip(es.Skip(1)).Any(p => p.First.TimestampUtc > p.Second.TimestampUtc || p.First.ElapsedMs > p.Second.ElapsedMs))
                throw new InvalidDataException("Неполные или несогласованные события исследования.");
            DiagnosticEvent One(string type) => es.Single(e => e.Type == type);
            var bootstrap = One("bootstrapValidated"); var ready = One("ready");
            if (bootstrap.Data.GetProperty("pid").GetInt32()!=identity.Pid || bootstrap.Data.GetProperty("processStart").GetDateTimeOffset()!=identity.StartedUtc ||
                bootstrap.Data.GetProperty("fileVersion").GetString() != Contract.RevitVersion ||
                ready.Data.GetProperty("versionBuild").GetString() != Contract.RevitVersion ||
                ready.Data.GetProperty("pid").GetInt32() != identity.Pid || ready.Data.GetProperty("buildId").GetString() != m.BuildId)
                throw new InvalidDataException("Не подтверждена точная сборка Revit.");
            var catalog = One("messageInspectionCatalog");
            var definitions = catalog.Data.GetProperty("definitions").Deserialize<FailureDefinitionInfo[]>(Contract.Json)!;
            if (!definitions.Select(d => d.Key).SequenceEqual(CandidateKeys) || definitions.Select(d => d.FailureDefinitionId).Distinct().Count()!=2 ||
                definitions.Any(d => d.FailureDefinitionId == Guid.Empty || d.Error != null || string.IsNullOrWhiteSpace(d.Text) || string.IsNullOrWhiteSpace(d.Severity)))
                throw new InvalidDataException("Каталог предполагаемых сообщений прочитан не полностью.");
            var options = One("messageInspectionOptions");
            if (options.Data.GetProperty("sourcePath").GetString() != m.SourcePath ||
                options.Data.GetProperty("detachFromCentral").GetString() != "DetachAndPreserveWorksets" ||
                !options.Data.GetProperty("openAllWorksets").GetBoolean() || options.Data.GetProperty("audit").GetBoolean() ||
                options.Data.GetProperty("saveAllowed").GetBoolean() || options.Data.GetProperty("automaticDialogActions").GetBoolean())
                throw new InvalidDataException("Изменены параметры безопасного исследования.");
            if (options.Data.TryGetProperty("automaticCoordinationActions",out var coordinationOption) && coordinationOption.GetBoolean()!=coordination)
                throw new InvalidDataException("Режим обработки координаций не соответствует операции.");
            var start = One("apiStarting"); var end = One("apiReturned");
            if (start.Stage != "OpenAndActivateDocument" || end.Stage != start.Stage ||
                !(bootstrap.Sequence < ready.Sequence && ready.Sequence < catalog.Sequence && catalog.Sequence < options.Sequence && options.Sequence < start.Sequence && start.Sequence < end.Sequence))
                throw new InvalidDataException("Не подтверждено отдельное открытие без сохранения.");
            foreach (var e in new[] { start,end })
                if (e.Data.GetProperty("modelIndex").GetInt32() != 1 || e.Data.GetProperty("sourcePath").GetString() != m.SourcePath ||
                    e.Data.GetProperty("outputPath").ValueKind != JsonValueKind.Null)
                    throw new InvalidDataException("Чужая модель или выходной файл в исследовании.");
            var failures = es.Where(e => e.Type == "messageInspectionFailure").ToArray();
            foreach (var e in failures)
            {
                var d=e.Data;
                if (!(start.Sequence < e.Sequence && e.Sequence < end.Sequence) || e.Stage != start.Stage ||
                    d.GetProperty("modelIndex").GetInt32() != 1 || d.GetProperty("sourcePath").GetString() != m.SourcePath ||
                    d.GetProperty("documentScope").GetString() != "newMainDocument" || d.GetProperty("action").GetString() != (automatic ? "observedBeforeAction" : "manual") ||
                    !Guid.TryParse(d.GetProperty("failureDefinitionId").GetString(),out var id) || id == Guid.Empty ||
                    d.GetProperty("cycle").GetInt32()<1 || string.IsNullOrWhiteSpace(d.GetProperty("severity").GetString()) || string.IsNullOrWhiteSpace(d.GetProperty("text").GetString()) ||
                    d.GetProperty("failingElementIds").EnumerateArray().Any(v=>!v.TryGetInt64(out _)) || d.GetProperty("additionalElementIds").EnumerateArray().Any(v=>!v.TryGetInt64(out _)) ||
                    d.GetProperty("resolutions").EnumerateArray().Any(r => r.GetProperty("error").ValueKind != JsonValueKind.Null ||
                        string.IsNullOrWhiteSpace(r.GetProperty("type").GetString()) || string.IsNullOrWhiteSpace(r.GetProperty("caption").GetString()) ||
                        r.GetProperty("available").ValueKind is not (JsonValueKind.True or JsonValueKind.False) || r.GetProperty("permitted").ValueKind is not (JsonValueKind.True or JsonValueKind.False)))
                    throw new InvalidDataException("Неполная или чужая запись сообщения.");
            }
            failureMessages = failures.Length;
            observedCandidates = definitions.Where(d=>failures.Any(e=>e.Data.GetProperty("failureDefinitionId").GetGuid()==d.FailureDefinitionId)).Select(d=>d.Key).ToArray();
            var opened=One("messageInspectionOpened"); var completed=One("messageInspectionCompleted");
            if (!(end.Sequence < opened.Sequence && opened.Sequence < completed.Sequence) ||
                opened.Data.GetProperty("sourcePath").GetString()!=m.SourcePath || !opened.Data.GetProperty("isDetached").GetBoolean() ||
                !opened.Data.GetProperty("isWorkshared").GetBoolean() || opened.Data.GetProperty("mainDocuments").GetInt32()!=1 ||
                opened.Data.GetProperty("worksets").EnumerateArray().Any(w=>!w.GetProperty("isOpen").GetBoolean()) ||
                completed.Data.GetProperty("failureMessages").GetInt32()!=failures.Length || completed.Data.GetProperty("saved").GetBoolean())
                throw new InvalidDataException("Не подтверждено открытое несохранённое отсоединение.");
            var result=Contract.ReadJson<SessionResult>(Path.Combine(logs,"session-1.result.json"));
            if (result.RunId!=m.RunId || result.SessionIndex!=1 || result.Outcome!=(coordination ? "coordinationProbeCompleted" : automatic ? "dimensionProbeCompleted" : "messagesInspected") || result.OutputPath!=null || result.Error!=null || result.FinishedUtc<completed.TimestampUtc)
                throw new InvalidDataException("Нет успешного результата исследования.");
            openSucceeded = true;
            List<string> issues = [];
            if (automatic) DimensionResolution.Verify(m,es);
            if (coordination) CoordinationResolution.Verify(m,es);
            var skipped = es.Count(e => e.Type == "inspectionObserverSkipped");
            if (skipped != 0) issues.Add($"Пропущено наблюдений FailuresProcessing: {skipped}; принадлежность документов не подтверждена.");
            var forbidden = new[] { "dialogActionRequested", "dialogActionResult", "modelVerified", "dialogRulesLoaded", "observerFailed", "messageInspectionObserverFailed", "messageInspectionFailed", "ruleParallelDialogReady" };
            if (es.Any(e => !coordination && e.Type.StartsWith("coordination",StringComparison.Ordinal) || forbidden.Contains(e.Type) || !automatic && (e.Type.StartsWith("dimension",StringComparison.Ordinal) || e.Type=="inspectionLinkedSkipped"))) issues.Add("Есть автоматическое действие или отказ наблюдения; полнота исследования не подтверждена.");
            if (automatic)
                foreach(var skippedEvent in es.Where(e=>e.Type=="inspectionLinkedSkipped"))
                {
                    var d=skippedEvent.Data;
                    if (!(start.Sequence<skippedEvent.Sequence && skippedEvent.Sequence<end.Sequence) || skippedEvent.Stage!=start.Stage ||
                        d.GetProperty("sourcePath").GetString()!=m.SourcePath || !d.GetProperty("isLinked").GetBoolean() ||
                        !d.GetProperty("validDocument").GetBoolean() || !d.GetProperty("ownedOpenContext").GetBoolean())
                        issues.Add("Не подтверждён пропуск связанного документа внутри собственного открытия.");
                }
            return new(issues.Count == 0, openSucceeded, failureMessages, observedCandidates, issues.ToArray());
        }
        catch (Exception ex) { return new(false,openSucceeded,failureMessages,observedCandidates,[ex.Message]); }
    }
}
