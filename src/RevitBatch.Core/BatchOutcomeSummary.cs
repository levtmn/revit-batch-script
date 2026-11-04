namespace RevitBatch.Core;

public sealed record BatchOutcomeModel(int Index, string SourcePath, string Status, string? OutputPath, string? ReportedOutcome, string? ReportedError);
public sealed record BatchOutcomeSession(int SessionIndex, int? Pid, int Planned, int Confirmed, int Unconfirmed, BatchOutcomeModel[] Models);
public sealed record BatchOutcomeSummary(int Planned, int Confirmed, int Unconfirmed, BatchOutcomeSession[] Sessions)
{
    // A partial checkpoint is not independently verified. Never promote its rows to confirmed.
    public static BatchOutcomeSummary Create(ParallelProbePlan plan, ParallelProbeReview review)
    {
        if (plan.Batch == null) throw new InvalidDataException("Для сводки нужен план пакетного задания.");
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
            return new BatchOutcomeSession(group.SessionIndex, session?.Pid, models.Length, count, models.Length - count, models);
        }).ToArray();
        return new(sessions.Sum(s => s.Planned), sessions.Sum(s => s.Confirmed), sessions.Sum(s => s.Unconfirmed), sessions);
    }

    private static string? FirstLine(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var line = new string(value.Split('\r', '\n')[0].Where(c => !char.IsControl(c)).ToArray()).Trim();
        return line.Length <= 400 ? line : line[..400] + "…";
    }
}
