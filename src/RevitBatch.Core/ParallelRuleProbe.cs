using System.Diagnostics;
using System.Text.Json;

namespace RevitBatch.Core;

public sealed record ParallelRuleParticipant(int SessionIndex, int Pid, DateTimeOffset StartedUtc, long ArrivalSequence);
public sealed record ParallelRuleRelease(string RunId, string BuildId, string ReleaseId, DateTimeOffset CreatedUtc,
    ParallelRuleParticipant[] Participants);
public sealed record ParallelRuleCheck(bool Passed, string[] Issues, string? ReleaseId = null);

// Diagnostic only: two real, owned callbacks are held before their ordinary rule dispatch.
// No Revit object is inspected here; production rules never wait at this barrier.
public static class ParallelRuleProbe
{
    public const int WaitSeconds = 90;
    public const string ReleaseFile = "parallel-rules.release.json";
    public const string MarkerFile = "parallel-rules.probe.json";
    public static string Source(int index) => index switch
    {
        1 => "RSN://revit/Test/Test_S2_R25.rvt",
        2 => "RSN://revit/Test/AR/Test_S2_AR_R25.rvt",
        _ => throw new InvalidDataException("Опыт автоответов допускает два сеанса.")
    };
    public static void ValidateRules(DialogRulesSnapshot rules) => RuleRemovalProbe.ValidateSource(rules);
    public static void ValidateDocument(BatchListDocument document)
    {
        if (!document.Accepted || document.Groups.Length != 2 || document.Groups.Where((g, i) =>
            g.Models.Length != 1 || g.Models[0].SourcePath != Source(i + 1)).Any())
            throw new InvalidDataException("Для опыта нужны две группы: Test_S2_R25, пустая строка, Test/AR/Test_S2_AR_R25.");
    }
    public static void Validate(ParallelProbePlan plan)
    {
        if (!plan.ParallelRules) return;
        if (plan.Batch == null || !plan.BatchOptions || plan.DialogRules == null || plan.RuleRemovalSource != null ||
            plan.SessionCount != 2 || plan.Batch.Mode != "local" || plan.Batch.Audit || plan.Batch.OpenAllWorksets ||
            Enumerable.Range(1, 2).Any(i => !plan.Sources(i).SequenceEqual(new[] { Source(i) })))
            throw new InvalidDataException("Изменены фиксированные параметры опыта двух автоответов.");
        ValidateRules(plan.DialogRules);
    }
    public static string FileOf(ParallelProbePlan plan) => Path.Combine(plan.RunDirectory, "_logs", ReleaseFile);
    private static bool Equal(ParallelRuleRelease a, ParallelRuleRelease b) =>
        JsonSerializer.Serialize(a, Contract.Json) == JsonSerializer.Serialize(b, Contract.Json);
    private static IReadOnlyList<DiagnosticEvent> Events(ParallelProbePlan plan, int index, bool live = false)
    {
        var events = ParallelProbeReview.Events(plan.RunDirectory, plan.RunId, "session-" + index, forensicPrefix: live);
        if (events.Any(e => e.LogWriteError != null)) throw new InvalidDataException("Основная запись диагностического события не подтверждена.");
        return events;
    }
    private static DiagnosticEvent Arrival(ParallelProbePlan plan, int index, IReadOnlyList<DiagnosticEvent> events)
    {
        var pid = Contract.ReadJson<ProcessIdentity>(Path.Combine(plan.RunDirectory, "_logs", $"session-{index}.pid.json"));
        var claim = Contract.ReadJson<SessionClaim>(Path.Combine(plan.RunDirectory, "_logs", $"session-{index}.claim.json"));
        var ready = events.Single(e => e.Type == "ready");
        var bootstrap = events.Single(e => e.Type == "bootstrapValidated");
        var arrival = events.Single(e => e.Type == "ruleParallelDialogReady");
        var data = arrival.Data;
        var user = ready.Data.GetProperty("username").GetString();
        var output = Path.Combine(plan.RunDirectory, BatchLocal.Models(plan, index, user).Single().OutputFileName);
        var open = events.Single(e => e.Type == "apiStarting" && e.Stage == "OpenAndActivateDocument");
        if (pid.Pid <= 0 || claim.Pid != pid.Pid || claim.StartedUtc != pid.StartedUtc || claim.RunId != plan.RunId || claim.SessionIndex != index || claim.BuildId != plan.BuildId ||
            events.Any(e => e.Pid != pid.Pid || e.SessionIndex != index) || ready.Data.GetProperty("pid").GetInt32() != pid.Pid || ready.Data.GetProperty("buildId").GetString() != plan.BuildId ||
            bootstrap.Data.GetProperty("pid").GetInt32() != pid.Pid || bootstrap.Data.GetProperty("fileVersion").GetString() != Contract.RevitVersion ||
            ready.Data.GetProperty("versionBuild").GetString() != Contract.RevitVersion || bootstrap.Sequence >= ready.Sequence ||
            arrival.Stage != "OpenAndActivateDocument" || !(open.Sequence < arrival.Sequence && open.TimestampUtc <= arrival.TimestampUtc) ||
            open.Data.GetProperty("modelIndex").GetInt32() != 1 || open.Data.GetProperty("sourcePath").GetString() != Source(index) ||
            !VerificationTarget.SamePath(open.Data.GetProperty("outputPath").GetString()!, output) ||
            data.GetProperty("modelIndex").GetInt32() != 1 || data.GetProperty("sourcePath").GetString() != Source(index) ||
            !VerificationTarget.SamePath(data.GetProperty("outputPath").GetString()!, output) ||
            data.GetProperty("dialogId").GetString() != RuleRemovalProbe.DialogId ||
            data.GetProperty("argsType").GetString() != "Autodesk.Revit.UI.Events.TaskDialogShowingEventArgs" ||
            data.GetProperty("rulesSha256").GetString() != plan.DialogRules!.Sha256)
            throw new InvalidDataException("Не подтверждён собственный callback сообщения о связях.");
        return arrival;
    }
    private static void ValidateRelease(ParallelProbePlan plan, ParallelRuleRelease release, bool live = false)
    {
        Validate(plan);
        if (!plan.ParallelRules || release.RunId != plan.RunId || release.BuildId != plan.BuildId ||
            !Guid.TryParseExact(release.ReleaseId, "N", out _) || release.Participants.Length != 2 ||
            release.Participants.Select(p => p.Pid).Distinct().Count() != 2)
            throw new InvalidDataException("Чужое разрешение двух автоответов.");
        for (var i = 1; i <= 2; i++)
        {
            var arrival = Arrival(plan, i, Events(plan, i, live));
            var pid = Contract.ReadJson<ProcessIdentity>(Path.Combine(plan.RunDirectory, "_logs", $"session-{i}.pid.json"));
            if (release.Participants[i - 1] != new ParallelRuleParticipant(i, pid.Pid, pid.StartedUtc, arrival.Sequence) || release.CreatedUtc < arrival.TimestampUtc)
                throw new InvalidDataException("Разрешение не соответствует двум callback/PID/времени старта.");
        }
        var monitor = ParallelProbeReview.Events(plan.RunDirectory, plan.RunId, "parallel-monitor", forensicPrefix: live);
        if (monitor.Any(e => e.LogWriteError != null)) throw new InvalidDataException("Нет основной записи разрешения Launcher.");
        var intent = monitor.Single(e => e.Type == "ruleParallelRelease");
        if (intent.Pid != plan.LauncherPid || intent.SessionIndex != 0 || intent.Stage != "rules" || intent.TimestampUtc < release.CreatedUtc ||
            !Equal(intent.Data.Deserialize<ParallelRuleRelease>(Contract.Json)!, release))
            throw new InvalidDataException("Нет согласованной записи Launcher перед разрешением.");
    }
    public static bool TryRelease(ParallelProbePlan plan, EventWriter monitor)
    {
        Validate(plan);
        if (!plan.ParallelRules) return false;
        // A writer can be between append and flush. Only complete contiguous records may grant permission.
        var streams = Enumerable.Range(1, 2).Select(i => Events(plan, i, live: true)).ToArray();
        if (streams.Any(es => !es.Any(e => e.Type == "ruleParallelDialogReady"))) return false;
        var participants = Enumerable.Range(1, 2).Select(i =>
        {
            var arrival = Arrival(plan, i, streams[i - 1]);
            if (streams[i - 1].Any(e => e.Type is "dialogActionRequested" or "dialogActionResult" or "awaitingUser" or "ruleParallelWaitFailed" ||
                e.Sequence > arrival.Sequence && e.Type is "apiReturned" or "sequenceModelFinished" or "sequenceCompleted" or "sequenceFailed"))
                throw new InvalidDataException("Один callback уже завершил ожидание; разрешение не выдано.");
            var pid = Contract.ReadJson<ProcessIdentity>(Path.Combine(plan.RunDirectory, "_logs", $"session-{i}.pid.json"));
            return new ParallelRuleParticipant(i, pid.Pid, pid.StartedUtc, arrival.Sequence);
        }).ToArray();
        var release = new ParallelRuleRelease(plan.RunId, plan.BuildId, Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow, participants);
        if (File.Exists(FileOf(plan)) || !monitor.WriteConfirmed("ruleParallelRelease", "rules", release))
            throw new IOException("Нельзя сохранить основную запись разрешения опыта.");
        ValidateRelease(plan, release, live: true);
        Contract.WriteJson(FileOf(plan), release);
        return true;
    }
    public static bool Wait(SessionManifest manifest, DialogActionContext context, string dialogId, bool taskDialog,
        EventWriter log, Func<long>? ticks = null, Action? pause = null)
    {
        if (!manifest.ParallelRules || manifest.SessionIndex is not (1 or 2) || !context.MayRespond || !taskDialog || dialogId != RuleRemovalProbe.DialogId ||
            context.ModelIndex != 1 || context.SourcePath != Source(manifest.SessionIndex)) return false;
        ticks ??= () => Environment.TickCount64;
        pause ??= () => Thread.Sleep(100);
        try
        {
            var plan = ParallelProbePlan.Load(manifest.RunDirectory);
            plan.ValidateBinding(manifest, Path.Combine(manifest.LogsDirectory, manifest.SessionName + ".manifest.json"));
            var user = Events(plan, manifest.SessionIndex).Single(e => e.Type == "ready").Data.GetProperty("username").GetString();
            var expectedOutput = Path.Combine(plan.RunDirectory, BatchLocal.Models(plan, manifest.SessionIndex, user).Single().OutputFileName);
            if (!VerificationTarget.SamePath(context.OutputPath!, expectedOutput)) return false;
            var claim = Contract.ReadJson<SessionClaim>(Path.Combine(manifest.LogsDirectory, manifest.SessionName + ".claim.json"));
            using var process = Process.GetCurrentProcess();
            if (claim.RunId != manifest.RunId || claim.BuildId != manifest.BuildId || claim.SessionIndex != manifest.SessionIndex ||
                claim.Pid != Environment.ProcessId || Math.Abs((claim.StartedUtc - new DateTimeOffset(process.StartTime.ToUniversalTime())).TotalSeconds) > 1)
                throw new InvalidDataException("Callback принадлежит другому процессу.");
            var started = ticks();
            if (!log.WriteConfirmed("ruleParallelDialogReady", "OpenAndActivateDocument", new { context.ModelIndex, context.SourcePath, context.OutputPath,
                dialogId, argsType = "Autodesk.Revit.UI.Events.TaskDialogShowingEventArgs", rulesSha256 = manifest.DialogRules!.Sha256 })) return false;
            while (ticks() - started < WaitSeconds * 1000)
            {
                if (File.Exists(FileOf(plan)))
                {
                    var bytes = File.ReadAllBytes(FileOf(plan));
                    var release = JsonSerializer.Deserialize<ParallelRuleRelease>(bytes, Contract.Json)!;
                    if (!bytes.SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(release, Contract.Json)))
                        throw new InvalidDataException("Изменены байты разрешения опыта.");
                    ValidateRelease(plan, release, live: true);
                    return log.WriteConfirmed("ruleParallelReleased", "OpenAndActivateDocument", new { release.ReleaseId,
                        releaseSha256 = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)) });
                }
                pause();
            }
            throw new TimeoutException("Диагностическое ожидание второго callback завершено через 90 секунд; сообщение остаётся ручным.");
        }
        catch (Exception ex) { log.Write("ruleParallelWaitFailed", "rules", new { exception = ex.ToString() }); return false; }
    }
    public static ParallelRuleCheck Check(ParallelProbePlan plan, ParallelSessionReview[] sessions)
    {
        try
        {
            if (!plan.ParallelRules || sessions.Length != 2 || sessions.Any(s => !s.Passed)) throw new InvalidDataException("Оба сеанса должны подтвердить сохранение.");
            var bytes = File.ReadAllBytes(FileOf(plan));
            var release = JsonSerializer.Deserialize<ParallelRuleRelease>(bytes, Contract.Json)!;
            if (!bytes.SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(release, Contract.Json))) throw new InvalidDataException("Изменён файл разрешения.");
            ValidateRelease(plan, release);
            var intent = ParallelProbeReview.Events(plan.RunDirectory, plan.RunId, "parallel-monitor").Single(e => e.Type == "ruleParallelRelease");
            for (var i = 1; i <= 2; i++)
            {
                var events = Events(plan, i);
                var arrival = Arrival(plan, i, events);
                var user = events.Single(e => e.Type == "ready").Data.GetProperty("username").GetString();
                DialogRulesProof.Verify(plan, events, BatchLocal.Models(plan, i, user));
                var released = events.Single(e => e.Type == "ruleParallelReleased");
                var request = events.Single(e => e.Type == "dialogActionRequested");
                var result = events.Single(e => e.Type == "dialogActionResult");
                if (events.Any(e => e.Type is "awaitingUser" or "ruleParallelWaitFailed") ||
                    !(arrival.Sequence < released.Sequence && released.Sequence < request.Sequence && request.Sequence < result.Sequence) ||
                    released.ElapsedMs < arrival.ElapsedMs || released.ElapsedMs - arrival.ElapsedMs >= WaitSeconds * 1000 ||
                    !(arrival.TimestampUtc <= intent.TimestampUtc && intent.TimestampUtc <= released.TimestampUtc && released.TimestampUtc <= request.TimestampUtc) ||
                    released.Stage != "OpenAndActivateDocument" || released.Data.GetProperty("releaseId").GetString() != release.ReleaseId ||
                    released.Data.GetProperty("releaseSha256").GetString() != Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)) ||
                    request.Data.GetProperty("modelIndex").GetInt32() != 1 || request.Data.GetProperty("sourcePath").GetString() != Source(i) ||
                    request.Data.GetProperty("dialogId").GetString() != RuleRemovalProbe.DialogId || request.Data.GetProperty("resultCode").GetInt32() != 1002 ||
                    !result.Data.GetProperty("accepted").GetBoolean())
                    throw new InvalidDataException("Не подтверждены два ожидавших callback и два собственных автоответа.");
            }
            return new(true, [], release.ReleaseId);
        }
        catch (Exception ex) { return new(false, [ex.Message]); }
    }
}
