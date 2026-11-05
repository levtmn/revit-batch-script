using System.Text.Json;
using System.Text.Json.Serialization;

namespace RevitBatch.Core;

public sealed record ParallelSessionPlan(int SessionIndex, string SourcePath, string[]? SequenceSources = null);
public sealed record ParallelProbePlan(string RunId, string BuildId, string RunDirectory, int LauncherPid, ParallelSessionPlan[] Sessions, bool Queued = false, bool ThreeProcesses = false, bool Background = false, BatchOutputPlan? Batch = null, bool BatchOptions = false, DialogRulesSnapshot? DialogRules = null, DialogRulesSnapshot? RuleRemovalSource = null, bool ParallelRules = false, DialogRulesSnapshot? DimensionRules = null, DialogRulesSnapshot? CoordinationRules = null)
{
    public bool BatchSaveFaultTest { get; init; }
    public const string Operation = "probe-parallel";
    public static string Source(int index) => index switch
    {
        1 => "RSN://revit/Test/Test_S1_R25.rvt",
        2 => "RSN://revit/Test/Test_S2_R25.rvt",
        _ => throw new InvalidDataException("Двухпроцессный Probe допускает только сеансы 1 и 2.")
    };
    public static bool IsParallelOperation(string operation) => operation is Operation or ParallelQueueProbe.Operation or ParallelQueueProbe.ThreeOperation or BackgroundProbe.Operation or BatchLocal.Operation or BatchLocal.OptionsOperation or BatchLocal.RulesOperation or BatchFailures.Operation;
    [JsonIgnore] public int SessionCount => Batch?.Groups.Length ?? (ThreeProcesses ? 3 : 2);
    [JsonIgnore] public string JobOperation => Batch != null ? DimensionRules != null ? BatchFailures.Operation : DialogRules != null ? BatchLocal.RulesOperation : BatchOptions ? BatchLocal.OptionsOperation : BatchLocal.Operation : Background ? BackgroundProbe.Operation : ThreeProcesses ? ParallelQueueProbe.ThreeOperation : Queued ? ParallelQueueProbe.Operation : Operation;
    public string[] Sources(int index) => index >= 1 && index <= SessionCount
        ? Batch != null ? Batch.Groups[index - 1].Models.Select(m => m.SourcePath).ToArray() : Queued ? ParallelQueueProbe.Sources(index) : [Source(index)]
        : throw new InvalidDataException("Номер сеанса выходит за границы диагностического плана.");
    public static ParallelProbePlan Create(string id, string directory, bool queued = false, bool threeProcesses = false, bool background = false) =>
        new(id, Contract.BuildId, directory, Environment.ProcessId, Enumerable.Range(1, threeProcesses || background ? 3 : 2).Select(i =>
        {
            var sources = queued || threeProcesses || background ? ParallelQueueProbe.Sources(i) : [Source(i)];
            return new ParallelSessionPlan(i, sources[0], queued || threeProcesses || background ? sources : null);
        }).ToArray(), queued || threeProcesses || background, threeProcesses || background, background);
    public void Validate() => ValidateBuild(Contract.BuildId);
    internal void ValidateBuild(string expectedBuild)
    {
        if (Batch != null) BatchLocal.Validate(this);
        DialogRules?.Parse();
        BatchFailures.Validate(this);
        BatchSaveFault.ValidatePlan(this);
        RuleRemovalProbe.Validate(this);
        ParallelRuleProbe.Validate(this);
        if (!Guid.TryParseExact(RunId, "N", out _) || BuildId != expectedBuild || LauncherPid <= 0 ||
            !Path.IsPathFullyQualified(RunDirectory) || (DialogRules != null && (Batch == null || !BatchOptions)) || (BatchOptions && Batch == null) || (ThreeProcesses && !Queued) || (Background && !ThreeProcesses) || (Batch != null && (!Queued || ThreeProcesses || Background)) || Sessions == null || Sessions.Length != SessionCount ||
            Sessions.Where((s, i) => s == null || s.SessionIndex != i + 1 || s.SourcePath != Sources(i + 1)[0] || (Queued ? s.SequenceSources == null || !s.SequenceSources.SequenceEqual(Sources(i + 1)) : s.SequenceSources is { Length: > 0 })).Any())
            throw new InvalidDataException("Неверный план параллельного Probe.");
    }
    public void ValidateBinding(SessionManifest manifest, string? manifestPath)
    {
        Validate();
        if (manifest.RunId != RunId || manifest.BuildId != BuildId || !VerificationTarget.SamePath(manifest.RunDirectory, RunDirectory) ||
            manifestPath == null || !VerificationTarget.SamePath(manifestPath, Path.Combine(RunDirectory, "_logs", manifest.SessionName + ".manifest.json")) ||
            manifest.Operation != JobOperation || manifest.SaveFailureModelIndex != (BatchSaveFaultTest ? BatchSaveFault.ModelIndex : null) || manifest.DimensionRules != DimensionRules || manifest.CoordinationRules != CoordinationRules || manifest.DialogRules != DialogRules || manifest.RuleRemovalSource != RuleRemovalSource || manifest.ParallelRules != ParallelRules || manifest.SourcePath != Sources(manifest.SessionIndex)[0] ||
            !manifest.SequenceSources.SequenceEqual(Queued ? Sources(manifest.SessionIndex) : []) || manifest.Mode != (Batch?.Mode ?? "local") || manifest.Audit != (Batch?.Audit ?? false) || manifest.OpenAllWorksets != (Batch?.OpenAllWorksets ?? false))
            throw new InvalidDataException("Задание не соответствует своему сеансу параллельного Probe.");
    }
    public SessionManifest Manifest(int index) => new() { RunId = RunId, RunDirectory = RunDirectory,
        SourcePath = Sources(index)[0], SessionIndex = index, Operation = JobOperation, SequenceSources = Queued ? Sources(index) : [],
        Mode = Batch?.Mode ?? "local", Audit = Batch?.Audit ?? false, OpenAllWorksets = Batch?.OpenAllWorksets ?? false, DialogRules = DialogRules, DimensionRules = DimensionRules, CoordinationRules = CoordinationRules, RuleRemovalSource = RuleRemovalSource, ParallelRules = ParallelRules, SaveFailureModelIndex = BatchSaveFaultTest ? BatchSaveFault.ModelIndex : null };
    public static ParallelProbePlan Load(string directory) => LoadBuild(directory, Contract.BuildId);
    internal static ParallelProbePlan LoadBuild(string directory, string expectedBuild)
    {
        var logs = Path.Combine(directory, "_logs");
        var plan = Contract.ReadJson<ParallelProbePlan>(Path.Combine(logs, "parallel-plan.json")); plan.ValidateBuild(expectedBuild);
        var root = Contract.ReadJson<JsonElement>(Path.Combine(logs, "run-plan.json"));
        if (!VerificationTarget.SamePath(directory, plan.RunDirectory) || root.GetProperty("runId").GetString() != plan.RunId ||
            root.GetProperty("buildId").GetString() != plan.BuildId || root.GetProperty("operation").GetString() != plan.JobOperation ||
            !VerificationTarget.SamePath(root.GetProperty("runDirectory").GetString()!, directory))
            throw new InvalidDataException("Параллельный план не соответствует корневому заданию.");
        var rootFault = root.TryGetProperty("batchSaveFaultTest", out var fault) && fault.ValueKind == JsonValueKind.True;
        if (rootFault != plan.BatchSaveFaultTest) throw new InvalidDataException("Признак тестового отказа не соответствует корневому плану.");
        if (plan.DialogRules != null && !File.ReadAllBytes(Path.Combine(logs, "dialog-rules.snapshot.json")).SequenceEqual(plan.DialogRules.Bytes()))
            throw new InvalidDataException("Файл правил задания изменён после подтверждения.");
        BatchFailures.ValidateSnapshots(plan, root, logs);
        var parallelRules = root.TryGetProperty("parallelRules", out var flag) && flag.GetBoolean();
        var markerPath = Path.Combine(logs, ParallelRuleProbe.MarkerFile);
        if (parallelRules != plan.ParallelRules || File.Exists(markerPath) != plan.ParallelRules || !plan.ParallelRules && File.Exists(ParallelRuleProbe.FileOf(plan)))
            throw new InvalidDataException("Снят или изменён признак опыта двух автоответов.");
        if (plan.ParallelRules)
        {
            var marker = Contract.ReadJson<JsonElement>(markerPath);
            if (marker.GetProperty("runId").GetString() != plan.RunId || marker.GetProperty("buildId").GetString() != plan.BuildId || !marker.GetProperty("parallelRules").GetBoolean())
                throw new InvalidDataException("Чужой маркер опыта двух автоответов.");
        }
        var removalSource = root.TryGetProperty("ruleRemovalSource", out var removal) ? removal.Deserialize<DialogRulesSnapshot>(Contract.Json) : null;
        if (removalSource != plan.RuleRemovalSource || File.Exists(Path.Combine(logs, "rule-removal-source.json")) != (plan.RuleRemovalSource != null) ||
            plan.RuleRemovalSource != null && Contract.ReadJson<DialogRulesSnapshot>(Path.Combine(logs, "rule-removal-source.json")) != plan.RuleRemovalSource)
            throw new InvalidDataException("Исходные правила опыта не соответствуют подтверждённому плану.");
        return plan;
    }
    public static bool MayStartSecond(long elapsedMs, bool ready, bool exited, int timeoutSeconds) =>
        elapsedMs >= 3000 && (ready || exited || elapsedMs >= (long)timeoutSeconds * 1000);
}

public sealed record SessionClaim(string RunId, int SessionIndex, string BuildId, int Pid, DateTimeOffset StartedUtc)
{
    public static void Write(SessionManifest manifest, int pid, DateTimeOffset startedUtc)
    {
        using var file = new FileStream(Path.Combine(manifest.LogsDirectory, manifest.SessionName + ".claim.json"),
            FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        JsonSerializer.Serialize(file, new SessionClaim(manifest.RunId, manifest.SessionIndex, manifest.BuildId, pid, startedUtc), Contract.Json);
        file.Flush(true);
    }
}

public sealed record ParallelSessionReview(int SessionIndex, string SourcePath, int? Pid, string? Outcome, string? OutputPath,
    bool Passed, string[] Issues, [property: JsonIgnore] DiagnosticEvent? Ready)
{
    public DateTimeOffset? FinishedUtc { get; init; }
    public string? RevitUser { get; init; }
    public ProbeModelResult[] Models { get; init; } = [];
    public string? JournalPath => Ready != null && Ready.Data.TryGetProperty("journalPath", out var j) && j.ValueKind == JsonValueKind.String ? j.GetString() : null;
}
public sealed record ParallelProbeReview(bool Passed, bool ProcessOverlapObserved, bool CompletionLivenessObserved,
    ParallelSessionReview[] Sessions, string[] Issues)
{
    public bool Queued { get; init; }
    public int SessionCount { get; init; } = 2;
    public bool Background { get; init; }
    public bool Batch { get; init; }
    public RuleRemovalCheck? RuleRemoval { get; init; }
    public ParallelRuleCheck? ParallelRules { get; init; }
    public BackgroundResourceSummary[] Resources { get; init; } = [];
    public static IReadOnlyList<DiagnosticEvent> Events(string directory, string runId, string source, bool forensicPrefix = false) => ReadEvents(directory, runId, source, Contract.BuildId, forensicPrefix);
    internal static IReadOnlyList<DiagnosticEvent> ReadEvents(string directory, string runId, string source, string expectedBuild, bool forensicPrefix = false)
    {
        var folders = new[] { Path.Combine(directory, "_logs"), Path.Combine(Contract.LocalLogs, runId), Path.Combine(Path.GetTempPath(), "RevitBatch", runId) };
        var events = new List<DiagnosticEvent>();
        foreach (var folder in folders.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var file = Path.Combine(folder, source + ".events.jsonl");
            if (!File.Exists(file)) continue;
            var read = EventReader.Read(file);
            if (!forensicPrefix && read.Issues.Count > 0) throw new InvalidDataException("Повреждён поток событий " + source + ": " + string.Join("; ", read.Issues));
            events.AddRange(read.Events);
        }
        if ((!forensicPrefix && events.Any(e => e.LogWriteError != null)) || events.GroupBy(e => (e.Pid, e.Sequence))
            .Any(g => g.Select(e => JsonSerializer.Serialize(e, Contract.Json)).Distinct().Count() > 1))
            throw new InvalidDataException("Ошибки записи или противоречивые дубликаты событий " + source + ".");
        var ordered = events.DistinctBy(e => (e.Pid, e.Sequence)).OrderBy(e => e.Sequence).ToArray();
        if (ordered.Where((e, i) => e.Sequence != i + 1 || e.RunId != runId || e.BuildId != expectedBuild || e.Source != source || (!forensicPrefix && e.LogWriteError != null)).Any())
            throw new InvalidDataException("Нарушена последовательность или привязка событий " + source + ".");
        return ordered;
    }

    private static DiagnosticEvent BoundReady(IReadOnlyList<DiagnosticEvent> events, int index, int pid, string build)
    {
        if (events.Any(e => e.SessionIndex != index || e.Pid != pid)) throw new InvalidDataException("Чужой PID или номер сеанса в потоке.");
        var ready = events.SingleOrDefault(e => e.Type == "ready");
        var bootstrap = events.SingleOrDefault(e => e.Type == "bootstrapValidated");
        var journal = ready?.Data.GetProperty("journalPath").GetString();
        if (ready == null || bootstrap == null || bootstrap.Sequence >= ready.Sequence || bootstrap.Data.GetProperty("fileVersion").GetString() != Contract.RevitVersion ||
            bootstrap.Data.GetProperty("pid").GetInt32() != pid || ready.Data.GetProperty("pid").GetInt32() != pid ||
            ready.Data.GetProperty("buildId").GetString() != build || journal == null || !Path.IsPathFullyQualified(journal))
            throw new InvalidDataException("Нет согласованного bootstrap/ready целевой сборки.");
        return ready;
    }

    public static ParallelProbeReview Evaluate(string directory) => EvaluateBuild(directory, Contract.BuildId);
    internal static ParallelProbeReview EvaluateBuild(string directory, string expectedBuild)
    {
        List<string> issues = []; List<ParallelSessionReview> reviews = [];
        bool overlap = false, completion = false, queued = false, background = false; var count = 2; var batch = false; BackgroundResourceSummary[] resources = []; RuleRemovalCheck? removal = null; ParallelRuleCheck? rules = null;
        try
        {
            var logs = Path.Combine(directory, "_logs");
            var plan = ParallelProbePlan.LoadBuild(directory, expectedBuild); queued = plan.Queued; count = plan.SessionCount; background = plan.Background; batch = plan.Batch != null;
            foreach (var session in plan.Sessions)
            {
                List<string> failures = []; int? pid = null; SessionResult? result = null; DiagnosticEvent? ready = null; var readyBound = false; var claimBound = false; string? revitUser = null;
                ProbeModelResult[] models = [];
                var prefix = "session-" + session.SessionIndex;
                try
                {
                    var identity = Contract.ReadJson<ProcessIdentity>(Path.Combine(logs, prefix + ".pid.json")); pid = identity.Pid;
                    var claim = Contract.ReadJson<SessionClaim>(Path.Combine(logs, prefix + ".claim.json"));
                    if (identity.Pid <= 0 || claim.Pid != identity.Pid || claim.RunId != plan.RunId || claim.SessionIndex != session.SessionIndex ||
                        claim.BuildId != plan.BuildId || Math.Abs((claim.StartedUtc - identity.StartedUtc).TotalSeconds) > 1)
                        throw new InvalidDataException("Claim не соответствует PID/сеансу/сборке Launcher.");
                    claimBound = true;
                    var events = ReadEvents(directory, plan.RunId, prefix, expectedBuild);
                    ready = BoundReady(events, session.SessionIndex, pid.Value, plan.BuildId);
                    readyBound = true;
                    revitUser = ready.Data.GetProperty("username").GetString();
                    ParallelQueueCheckpoint? progress = null;
                    if (plan.Queued)
                    {
                        progress = Contract.ReadJson<ParallelQueueCheckpoint>(Path.Combine(logs, prefix + ".sequence-progress.json"));
                        if (progress.RunId != plan.RunId || progress.SessionIndex != session.SessionIndex)
                            throw new InvalidDataException("Контрольная точка очереди относится к другому заданию/сеансу.");
                        if (plan.Batch != null)
                        {
                            var expected = BatchLocal.Models(plan, session.SessionIndex, revitUser);
                            if (progress.Models == null || !progress.Models.SequenceEqual(expected) || progress.Results == null ||
                                progress.Results.Length > expected.Length || progress.Results.Where((r, i) => r == null || r.Model != expected[i]).Any())
                                throw new InvalidDataException("Контрольная точка не соответствует плану моделей сеанса.");
                        }
                        models = progress.Results;
                    }
                    result = Contract.ReadJson<SessionResult>(Path.Combine(logs, prefix + ".result.json"));
                    if (plan.Queued)
                    {
                        ParallelQueueProbe.Verify(plan, session.SessionIndex, events, ready, result, progress!);
                        if (plan.Background) BackgroundProbe.VerifyQueue(plan, session.SessionIndex, events, progress!);
                    }
                    else
                    {
                        var options = events.Single(e => e.Type == "options").Data;
                        var user = options.GetProperty("revitUser").GetString() ?? "";
                        revitUser = ready.Data.GetProperty("username").GetString();
                        if (string.IsNullOrWhiteSpace(revitUser) || user != revitUser)
                            throw new InvalidDataException("Не подтверждено фактическое имя пользователя Revit для имени файла.");
                        var expectedPath = Path.Combine(directory, RsnPath.Parse(session.SourcePath).OutputName("local", user));
                        if (result.RunId != plan.RunId || result.SessionIndex != session.SessionIndex || result.Outcome != "savedVerified" || result.Error != null ||
                            result.OutputPath == null || !VerificationTarget.SamePath(expectedPath, result.OutputPath) ||
                            options.GetProperty("sourcePath").GetString() != session.SourcePath || options.GetProperty("mode").GetString() != "local" ||
                            options.GetProperty("audit").GetBoolean() || options.GetProperty("openAllWorksets").GetBoolean() || options.GetProperty("automaticDialogActions").GetBoolean())
                            throw new InvalidDataException("Результат/параметры не соответствуют модели своего сеанса.");
                        var previous = ready.Sequence;
                        foreach (var api in new[] { "CreateNewLocal", "OpenAndActivateDocument", "Save" })
                        {
                            var starts = events.Where(e => e.Type == "apiStarting" && e.Stage == api).ToArray();
                            var returns = events.Where(e => e.Type == "apiReturned" && e.Stage == api).ToArray();
                            if (starts.Length != 1 || returns.Length != 1 || starts[0].Sequence <= previous || starts[0].Sequence >= returns[0].Sequence)
                                throw new InvalidDataException("Не подтверждена пара API " + api + ".");
                            previous = returns[0].Sequence;
                        }
                        var snapshot = events.Single(e => e.Type == "documentSnapshot" && e.Stage == "afterSave").Data;
                        if (snapshot.GetProperty("isDetached").GetBoolean() || !snapshot.GetProperty("isWorkshared").GetBoolean() ||
                            snapshot.GetProperty("isModified").GetBoolean() || snapshot.GetProperty("isReadOnly").GetBoolean() ||
                            !VerificationTarget.SamePath(snapshot.GetProperty("pathName").GetString()!, expectedPath) ||
                            !string.Equals(RsnPath.Parse(snapshot.GetProperty("centralPath").GetString()!).Normalized, session.SourcePath, StringComparison.OrdinalIgnoreCase) ||
                            snapshot.GetProperty("worksets").EnumerateArray().Any(w => w.GetProperty("isOpen").GetBoolean()))
                            throw new InvalidDataException("Неверное состояние сохранённого локального документа.");
                        var documents = events.Single(e => e.Type == "parallelDocumentsChecked").Data;
                        if (documents.GetProperty("documentsBefore").GetInt32() != 0 || documents.GetProperty("documentsAfter").GetInt32() != 1 || !documents.GetProperty("ownDocumentPresent").GetBoolean())
                            throw new InvalidDataException("Не подтверждён единственный основной документ своего сеанса.");
                        if (!events.Any(e => e.Type == "probeCompleted") || events.Any(e => e.Type is "probeFailed" or "failedToStart"))
                            throw new InvalidDataException("Нет успешного завершения add-in.");
                        var verified = events.Single(e => e.Type == "modelVerified");
                        var completed = events.Single(e => e.Type == "probeCompleted");
                        if (verified.Sequence <= previous || completed.Sequence <= verified.Sequence || verified.Data.GetProperty("length").GetInt64() <= 0 ||
                            !VerificationTarget.SamePath(verified.Data.GetProperty("outputPath").GetString()!, expectedPath) ||
                            !VerificationTarget.SamePath(completed.Data.GetProperty("outputPath").GetString()!, expectedPath) || result.FinishedUtc < completed.TimestampUtc)
                            throw new InvalidDataException("Не подтверждены файл, порядок завершения и результат модели.");
                    }
                }
                catch (Exception ex)
                {
                    failures.Add(ex.Message);
                    if (claimBound && !readyBound)
                        try { ready = BoundReady(ReadEvents(directory, plan.RunId, prefix, expectedBuild, forensicPrefix: true), session.SessionIndex, pid!.Value, plan.BuildId); readyBound = true; }
                        catch (Exception) { } // Never substitute an unbound or ambiguous journal.
                }
                reviews.Add(new(session.SessionIndex, session.SourcePath, pid, result?.Outcome, result?.OutputPath, failures.Count == 0, failures.ToArray(), readyBound ? ready : null) { FinishedUtc = result?.FinishedUtc, RevitUser = revitUser, Models = models });
            }
            if (reviews.Select(s => s.Pid).Distinct().Count() != count || reviews.Any(s => s.Pid is null)) issues.Add($"Не подтверждены разные привязанные PID всех сеансов ({count}).");
            if (reviews.Any(s => s.Pid == plan.LauncherPid)) issues.Add("PID сеанса совпадает с Launcher.");
            if (reviews.Any(s => string.IsNullOrWhiteSpace(s.RevitUser)) || reviews.Select(s => s.RevitUser).Distinct(StringComparer.Ordinal).Count() != 1)
                issues.Add("Не подтверждено одно имя пользователя Revit для всех сеансов.");
            var journals = reviews.Select(s => s.JournalPath?.Replace('\\', '/')).ToArray();
            if (journals.Any(string.IsNullOrWhiteSpace) || journals.Distinct(StringComparer.OrdinalIgnoreCase).Count() != count) issues.Add("Не подтверждены разные привязанные journal всех сеансов.");
            var monitor = ReadEvents(directory, plan.RunId, "parallel-monitor", expectedBuild);
            if (monitor.Any(e => e.Pid != plan.LauncherPid || e.SessionIndex != 0)) issues.Add("Чужая привязка Launcher.");
            bool Observed(string phase) => monitor.Any(e => e.Type == "parallelProcessesObserved" && e.Data.GetProperty("phase").GetString() == phase &&
                (phase != "completed" || reviews.All(s => s.FinishedUtc != null && e.TimestampUtc >= s.FinishedUtc)) &&
                e.Data.TryGetProperty(batch || count == 3 ? "allAlive" : "bothAlive", out var alive) && alive.GetBoolean() &&
                (!batch && count != 3 || e.Data.GetProperty("sessionCount").GetInt32() == count) &&
                e.Data.GetProperty("pids").EnumerateArray().Select(p => (int?)p.GetInt32()).SequenceEqual(reviews.Select(s => s.Pid)));
            overlap = Observed(batch ? "allStarted" : count == 3 ? "thirdStarted" : "secondStarted"); completion = Observed("completed");
            if (plan.RuleRemovalSource != null)
            {
                removal = RuleRemovalProbe.Check(plan, reviews.ToArray(), monitor);
                issues.AddRange(removal.Issues);
            }
            if (plan.Background) resources = BackgroundProbe.VerifyResources(plan, monitor, reviews.ToArray());
            if (plan.ParallelRules)
            {
                rules = ParallelRuleProbe.Check(plan, reviews.ToArray());
                issues.AddRange(rules.Issues);
            }
            if (!overlap) issues.Add("Одновременное существование всех процессов не подтверждено.");
            if (!completion) issues.Add("Все процессы не подтверждены работающими после результатов всех сеансов; Launcher мог быть закрыт раньше.");
        }
        catch (Exception ex) { issues.Add(ex.Message); }
        return new(issues.Count == 0 && reviews.Count == count && reviews.All(s => s.Passed), overlap, completion, reviews.ToArray(), issues.ToArray()) { Queued = queued, SessionCount = count, Background = background, Batch = batch, Resources = resources, RuleRemoval = removal, ParallelRules = rules };
    }
}
