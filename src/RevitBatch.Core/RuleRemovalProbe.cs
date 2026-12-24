using System.Text.Json;

namespace RevitBatch.Core;

public sealed record RuleRemovalCheck(bool Passed, string[] Issues, int? WaitingPid = null, int? PeerPid = null,
    DateTimeOffset? WaitingSinceUtc = null, DateTimeOffset? PeerFinishedUtc = null, DateTimeOffset? OpenReturnedUtc = null);

// A bounded missing-rule/sibling-progress test. The customer's original file is never written.
public static class RuleRemovalProbe
{
    public const string DialogId = "TaskDialog_Unresolved_References";
    public static string Source(int index) => index switch
    {
        1 => "RSN://revit/Test/Test_S2_R25.rvt",
        2 => "RSN://revit/Test/Test_S1_R25.rvt",
        _ => throw new InvalidDataException("Опыт удаления правила допускает два сеанса.")
    };
    public static void ValidateDocument(BatchListDocument document)
    {
        if (!document.Accepted || document.Groups.Length != 2 || document.Groups.Where((g, i) =>
            g.Models.Length != 1 || g.Models[0].SourcePath != Source(i + 1)).Any())
            throw new InvalidDataException("Для опыта нужны ровно две группы: Test_S2_R25, пустая строка, Test_S1_R25.");
    }
    public static void ValidateSource(DialogRulesSnapshot source)
    {
        var rules = source.Parse().Rules;
        if (rules.Length != 1 || !rules[0].Enabled || rules[0].DialogId != DialogId || rules[0].Result != 1002)
            throw new InvalidDataException("Для опыта требуется исходный файл с одним включённым правилом недоступных связей/1002.");
    }
    public static DialogRulesSnapshot RemoveFromCopy(DialogRulesSnapshot source, string path)
    {
        ValidateSource(source);
        if (VerificationTarget.SamePath(source.SourcePath, path)) throw new InvalidDataException("Нельзя менять исходный файл правил.");
        File.WriteAllText(path, JsonSerializer.Serialize(new DialogRuleFile(1, []), Contract.Json));
        return DialogRulesSnapshot.Read(path);
    }
    public static void Validate(ParallelProbePlan plan)
    {
        if (plan.RuleRemovalSource == null) return;
        ValidateSource(plan.RuleRemovalSource);
        if (plan.Batch == null || !plan.BatchOptions || plan.DialogRules == null || plan.DialogRules.Parse().Rules.Length != 0 ||
            VerificationTarget.SamePath(plan.DialogRules.SourcePath, plan.RuleRemovalSource.SourcePath) || plan.SessionCount != 2 ||
            plan.Batch.Mode != "local" || plan.Batch.Audit || plan.Batch.OpenAllWorksets ||
            Enumerable.Range(1, 2).Any(i => !plan.Sources(i).SequenceEqual(new[] { Source(i) })))
            throw new InvalidDataException("План опыта удаления правила изменён: нужны пустые правила и два фиксированных локальных сеанса без Audit с закрытыми наборами.");
    }
    public static bool IsWaiting(IReadOnlyList<DiagnosticEvent> events)
    {
        var wait = events.LastOrDefault(e => e.Type == "awaitingUser" && e.Stage == "OpenAndActivateDocument" &&
            e.Data.GetProperty("dialogId").GetString() == DialogId && e.Data.GetProperty("modelIndex").GetInt32() == 1 &&
            e.Data.GetProperty("sourcePath").GetString() == Source(1));
        return wait != null && !events.Any(e => e.Sequence > wait.Sequence && e.Type is "apiReturned" or "sequenceModelFinished" or "sequenceFailed" or "sequenceCompleted");
    }
    public static RuleRemovalCheck Check(ParallelProbePlan plan, ParallelSessionReview[] sessions, IReadOnlyList<DiagnosticEvent> monitor)
    {
        try
        {
            Validate(plan);
            if (plan.RuleRemovalSource == null || sessions.Length != 2 || sessions.Any(s => !s.Passed || s.Pid == null))
                throw new InvalidDataException("Оба сеанса опыта должны независимо подтвердить сохранение.");
            var own = ParallelProbeReview.Events(plan.RunDirectory, plan.RunId, "session-1");
            var peer = ParallelProbeReview.Events(plan.RunDirectory, plan.RunId, "session-2");
            if (own.Any(e => e.Pid != sessions[0].Pid || e.SessionIndex != 1) || peer.Any(e => e.Pid != sessions[1].Pid || e.SessionIndex != 2) ||
                own.Concat(peer).Any(e => e.Type is "dialogActionRequested" or "dialogActionResult"))
                throw new InvalidDataException("Чужие события или автоответ при удалённом правиле.");
            var wait = own.Single(e => e.Type == "awaitingUser");
            var d = wait.Data;
            var open = own.Single(e => e.Type == "apiStarting" && e.Stage == "OpenAndActivateDocument");
            var returned = own.Single(e => e.Type == "apiReturned" && e.Stage == "OpenAndActivateDocument");
            var peerStart = peer.Single(e => e.Type == "apiStarting" && e.Stage == "CreateNewLocal");
            var peerFinish = peer.Single(e => e.Type == "sequenceCompleted");
            var prompt = monitor.Single(e => e.Type == "ruleRemovalPeerCompleted");
            var p = prompt.Data;
            if (wait.Stage != "OpenAndActivateDocument" || d.GetProperty("dialogId").GetString() != DialogId || d.GetProperty("action").GetString() != "manual" ||
                d.GetProperty("argsType").GetString() != "Autodesk.Revit.UI.Events.TaskDialogShowingEventArgs" || d.GetProperty("modelIndex").GetInt32() != 1 ||
                d.GetProperty("sourcePath").GetString() != Source(1) || !VerificationTarget.SamePath(d.GetProperty("outputPath").GetString()!, sessions[0].Models.Single().OutputPath!) ||
                !(open.Sequence < wait.Sequence && wait.Sequence < returned.Sequence) || !(open.TimestampUtc <= wait.TimestampUtc &&
                    wait.TimestampUtc < peerStart.TimestampUtc && peerStart.TimestampUtc < peerFinish.TimestampUtc && peerFinish.TimestampUtc <= prompt.TimestampUtc && prompt.TimestampUtc < returned.TimestampUtc) ||
                prompt.Pid != plan.LauncherPid || prompt.SessionIndex != 0 || p.GetProperty("waitingPid").GetInt32() != sessions[0].Pid ||
                p.GetProperty("peerPid").GetInt32() != sessions[1].Pid || p.GetProperty("waitingSequence").GetInt64() != wait.Sequence || p.GetProperty("peerSequence").GetInt64() != peerFinish.Sequence)
                throw new InvalidDataException("Не подтверждены ручное ожидание первой модели и работа второго сеанса внутри её незавершённого открытия.");
            return new(true, [], sessions[0].Pid, sessions[1].Pid, wait.TimestampUtc, peerFinish.TimestampUtc, returned.TimestampUtc);
        }
        catch (Exception ex) { return new(false, [ex.Message]); }
    }
}
