namespace RevitBatch.Core;

// Cross-process in-flight intervals are diagnostic evidence, not proof of simultaneous CPU work or visible dialogs.
public sealed record ParallelApiInterval(int SessionIndex, int Pid, int ModelIndex, string Stage, DateTimeOffset StartedUtc, DateTimeOffset ReturnedUtc);
public sealed record ParallelApiOverlapResult(string Status, ParallelApiInterval[] Intervals, string? Error);

public static class ParallelApiOverlap
{
    private static readonly string[] Stages = ["CreateNewLocal", "OpenAndActivateDocument", "Save", "SaveAs"];

    public static ParallelApiOverlapResult Evaluate(string directory)
    {
        try
        {
            var review = ParallelProbeReview.Evaluate(directory);
            if (!review.Passed || !review.Queued || review.SessionCount < 2)
                return new("unverified", [], "Требуются полностью проверенные очереди минимум двух сеансов.");
            var plan = ParallelProbePlan.Load(directory);
            var intervals = new List<ParallelApiInterval>();
            foreach (var session in review.Sessions)
            {
                var events = ParallelProbeReview.Events(directory, plan.RunId, "session-" + session.SessionIndex);
                var calls = events.Where(e => (e.Type == "apiStarting" || e.Type == "apiReturned") && Stages.Contains(e.Stage)).ToArray();
                foreach (var group in calls.GroupBy(e => (e.Stage, Index: e.Data.GetProperty("modelIndex").GetInt32())))
                {
                    var start = group.Single(e => e.Type == "apiStarting"); var end = group.Single(e => e.Type == "apiReturned");
                    if (group.Count() != 2 || start.Pid != session.Pid || end.Pid != session.Pid || start.Sequence >= end.Sequence || start.TimestampUtc > end.TimestampUtc || start.ElapsedMs > end.ElapsedMs)
                        throw new InvalidDataException("Неполная или чужая пара API-вызовов.");
                    intervals.Add(new(session.SessionIndex, start.Pid, group.Key.Index, group.Key.Stage, start.TimestampUtc, end.TimestampUtc));
                }
            }
            if (intervals.Count == 0) throw new InvalidDataException("Пары API-вызовов отсутствуют.");
            return new(HasOverlap(intervals) ? "observed" : "notObserved", intervals.ToArray(), null);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or InvalidOperationException or KeyNotFoundException or System.Text.Json.JsonException or ArgumentException)
        { return new("unverified", [], ex.Message); }
    }

    public static bool HasOverlap(IReadOnlyCollection<ParallelApiInterval> intervals) =>
        intervals.Any(a => intervals.Any(b => a.SessionIndex != b.SessionIndex && a.Pid != b.Pid &&
            a.StartedUtc < b.ReturnedUtc && b.StartedUtc < a.ReturnedUtc && a.StartedUtc < a.ReturnedUtc && b.StartedUtc < b.ReturnedUtc));
}
