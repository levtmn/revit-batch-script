namespace RevitBatch.Core;

public sealed record BatchOutcomeModel(int Index, string SourcePath, string Status, string? OutputPath, string? ReportedOutcome, string? ReportedError);
public sealed record BatchOutcomeSession(int SessionIndex, int? Pid, int Planned, int Confirmed, int Unconfirmed, BatchOutcomeModel[] Models, string? Reason, BatchInterruptedApi? InterruptedApi);
public sealed record BatchOutcomeSummary(int Planned, int Confirmed, int Unconfirmed, BatchOutcomeSession[] Sessions)
{
    // A partial checkpoint is not independently verified. Never promote its rows to confirmed.
    public static BatchOutcomeSummary Create(ParallelProbePlan plan, ParallelProbeReview review)
    {
        if (plan.Batch == null) throw new InvalidDataException("Для сводки нужен план пакетного задания.");
        IReadOnlyList<DiagnosticEvent> monitor;
        try { monitor = ParallelProbeReview.Events(plan.RunDirectory, plan.RunId, "parallel-monitor"); }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or System.Text.Json.JsonException or ArgumentException)
        { monitor = []; }
        var sessions = plan.Batch.Groups.Select(group =>
        {
            var matches = review.Sessions.Where(s => s.SessionIndex == group.SessionIndex).ToArray();
            var session = matches.Length == 1 ? matches[0] : null;
            var models = group.Models.Select((model, i) =>
            {
                var rows = session?.Models.Where(m => m.Model.Index == i + 1 && m.Model.SourcePath == model.SourcePath).ToArray() ?? [];
                var row = rows.Length == 1 ? rows[0] : null;
                var confirmed = session?.Passed == true && row?.Outcome == "savedVerified" && row.Error == null && !string.IsNullOrWhiteSpace(row.OutputPath);
                var reported = !confirmed && row?.Outcome is ("failed" or "savedVerified") ? row.Outcome : null;
                var message = reported == "failed" ? FirstLine(row!.Error) : null;
                return new BatchOutcomeModel(i + 1, model.SourcePath, confirmed ? "confirmed" : "unconfirmed", confirmed ? row!.OutputPath : null, reported, message);
            }).ToArray();
            var count = models.Count(m => m.Status == "confirmed");
            var reason = session?.Passed == false ? ExitReason(plan, group.SessionIndex, session.Pid, monitor) : null;
            var interrupted = reason != null && session != null ? BatchInterruptedApiReview.Find(plan, session, monitor) : null;
            return new BatchOutcomeSession(group.SessionIndex, session?.Pid, models.Length, count, models.Length - count, models, reason, interrupted);
        }).ToArray();
        return new(sessions.Sum(s => s.Planned), sessions.Sum(s => s.Confirmed), sessions.Sum(s => s.Unconfirmed), sessions);
    }

    private static string? ExitReason(ParallelProbePlan plan, int index, int? pid, IReadOnlyList<DiagnosticEvent> monitor)
    {
        try
        {
            if (pid == null || monitor.Any(e => e.Pid != plan.LauncherPid || e.SessionIndex != 0 || e.BuildId != plan.BuildId)) return null;
            var identity = Contract.ReadJson<ProcessIdentity>(Path.Combine(plan.RunDirectory, "_logs", $"session-{index}.pid.json"));
            var starts = monitor.Where(e => e.Type == "parallelProcessStarted" && e.Data.GetProperty("sessionIndex").GetInt32() == index).ToArray();
            var exits = monitor.Where(e => e.Type == "parallelProcessExitedWithoutResult" && e.Data.GetProperty("sessionIndex").GetInt32() == index).ToArray();
            if (identity.Pid != pid || starts.Length != 1 || exits.Length != 1 || starts[0].Sequence >= exits[0].Sequence || starts[0].TimestampUtc > exits[0].TimestampUtc ||
                starts[0].Data.GetProperty("pid").GetInt32() != pid || exits[0].Data.GetProperty("pid").GetInt32() != pid ||
                Math.Abs((starts[0].Data.GetProperty("startedUtc").GetDateTimeOffset() - identity.StartedUtc).TotalSeconds) > 1 ||
                Math.Abs((exits[0].Data.GetProperty("startedUtc").GetDateTimeOffset() - identity.StartedUtc).TotalSeconds) > 1) return null;
            return exits[0].Data.GetProperty("readyObserved").GetBoolean()
                ? "Процесс завершился до итогового файла после наблюдения готовности."
                : "Процесс завершился до итогового файла и до наблюдения готовности.";
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidOperationException or ArgumentException or KeyNotFoundException or FormatException)
        { return null; }
    }

    private static string? FirstLine(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var line = new string(value.Split('\r', '\n')[0].Where(c => !char.IsControl(c)).ToArray()).Trim();
        return line.Length <= 400 ? line : line[..400] + "…";
    }
}
