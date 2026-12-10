using System.Text.Json;

namespace RevitBatch.Core;

public sealed record BatchResourceSession(int SessionIndex, int Pid, double DurationSeconds, int Samples,
    long MaximumObservedWorkingSetBytes, long MaximumObservedPrivateBytes, long OsPeakWorkingSetBytes);
public sealed record BatchResourceResult(string Status, double? ElapsedSeconds, BatchResourceSession[] Sessions, string[] Issues);

// Reports owned processes only. OS peak is a process-lifetime peak, not an aggregate machine peak.
public static class BatchResourceReview
{
    public static BatchResourceResult Review(string directory)
    {
        List<string> issues = []; List<BatchResourceSession> summaries = [];
        try
        {
            var plan = ParallelProbePlan.Load(directory);
            if (plan.Batch == null) return new("notApplicable", null, [], []);
            var review = ParallelProbeReview.Evaluate(directory);
            var monitor = ParallelProbeReview.Events(directory, plan.RunId, "parallel-monitor");
            if (!review.Passed || review.Sessions.Length != plan.SessionCount || monitor.Any(e => e.Pid != plan.LauncherPid || e.SessionIndex != 0) ||
                monitor.Zip(monitor.Skip(1)).Any(x => x.First.TimestampUtc > x.Second.TimestampUtc || x.First.ElapsedMs > x.Second.ElapsedMs))
                throw new InvalidDataException("Задание или последовательность наблюдений подтверждены не полностью.");
            var observations = monitor.Where(e => e.Type == "batchResourcesObserved").ToArray();
            if (observations.Length == 0) throw new InvalidDataException("Нет наблюдений ресурсов пакетного задания.");
            var samples = new List<(DiagnosticEvent Event, BackgroundResourceSample Sample)>();
            foreach (var observation in observations)
            {
                if (observation.Stage != "resources" || observation.SchemaVersion != Contract.SchemaVersion)
                    throw new InvalidDataException("Некорректный этап или схема наблюдения ресурсов.");
                var rows = observation.Data.GetProperty("samples").Deserialize<BackgroundResourceSample[]>(Contract.Json) ?? throw new InvalidDataException("Нет списка ресурсов.");
                if (rows.GroupBy(s => s.SessionIndex).Any(g => g.Count() != 1) || rows.Any(s => s.SessionIndex < 1 || s.SessionIndex > plan.SessionCount))
                    throw new InvalidDataException("Повтор или чужой сеанс в наблюдении ресурсов.");
                samples.AddRange(rows.Select(s => (observation, s)));
            }
            var starts = new List<DateTimeOffset>(); var finishes = new List<DateTimeOffset>();
            foreach (var session in review.Sessions)
            {
                var identity = Contract.ReadJson<ProcessIdentity>(Path.Combine(directory, "_logs", $"session-{session.SessionIndex}.pid.json"));
                var result = Contract.ReadJson<SessionResult>(Path.Combine(directory, "_logs", $"session-{session.SessionIndex}.result.json"));
                var rows = samples.Where(x => x.Sample.SessionIndex == session.SessionIndex).ToArray();
                if (identity.Pid != session.Pid || result.RunId != plan.RunId || result.SessionIndex != session.SessionIndex || result.FinishedUtc < identity.StartedUtc ||
                    rows.Any(x => x.Sample.Pid != identity.Pid || Math.Abs((x.Sample.StartedUtc - identity.StartedUtc).TotalSeconds) > 1 || x.Event.TimestampUtc < identity.StartedUtc))
                    throw new InvalidDataException("Наблюдение относится к другому процессу или времени.");
                var valid = rows.Where(x => x.Sample.Error == null && x.Sample.WorkingSetBytes is > 0 && x.Sample.PrivateBytes is > 0 &&
                    x.Sample.PeakWorkingSetBytes is > 0 && x.Sample.PeakWorkingSetBytes >= x.Sample.WorkingSetBytes).ToArray();
                var final = valid.LastOrDefault(x => x.Event.TimestampUtc >= result.FinishedUtc);
                if (final.Sample == null || valid.Length == 0 || valid.Any(x => x.Sample.PeakWorkingSetBytes > final.Sample.PeakWorkingSetBytes))
                    throw new InvalidDataException("Нет корректного завершающего замера ресурсов сеанса " + session.SessionIndex + ".");
                starts.Add(identity.StartedUtc); finishes.Add(result.FinishedUtc);
                summaries.Add(new(session.SessionIndex, identity.Pid, (result.FinishedUtc - identity.StartedUtc).TotalSeconds, valid.Length,
                    valid.Max(x => x.Sample.WorkingSetBytes!.Value), valid.Max(x => x.Sample.PrivateBytes!.Value), final.Sample.PeakWorkingSetBytes!.Value));
                if (valid.Length != rows.Length) issues.Add("Некоторые промежуточные замеры сеанса " + session.SessionIndex + " недоступны или некорректны.");
            }
            var elapsed = (finishes.Max() - starts.Min()).TotalSeconds;
            if (elapsed < 0) throw new InvalidDataException("Отрицательная длительность задания.");
            return new("observed", elapsed, summaries.ToArray(), issues.ToArray());
        }
        catch (Exception ex) { issues.Add(ex.Message); return new("incomplete", null, summaries.ToArray(), issues.ToArray()); }
    }
}
