using System.Text.Json;

namespace RevitBatch.Core;

// Monotonic, per-session pause; no API call, thread sleep or document mutation here.
public sealed class BackgroundPause(Func<long> ticks)
{
    private readonly long started = ticks();
    private long next = BackgroundProbe.HeartbeatSeconds * 1000;
    public long ElapsedMs => ticks() - started;
    public long SampledElapsedMs { get; private set; }
    public bool Due => ElapsedMs >= next;
    public bool Sample()
    {
        if (!Due) throw new InvalidOperationException("Фоновая проверка ещё не наступила.");
        SampledElapsedMs = ElapsedMs;
        next = SampledElapsedMs + BackgroundProbe.HeartbeatSeconds * 1000;
        return SampledElapsedMs >= BackgroundProbe.WaitSeconds * 1000;
    }
}

public sealed record BackgroundResourceSample(int SessionIndex, int Pid, DateTimeOffset StartedUtc, long? WorkingSetBytes,
    long? PrivateBytes, long? PeakWorkingSetBytes, bool? Minimized, string? Error);
public sealed record BackgroundResourceSummary(int SessionIndex, int Samples, int MinimizedSamples,
    long MaxObservedWorkingSetBytes, long MaxObservedPrivateBytes, long OsPeakWorkingSetBytes);

public static class BackgroundProbe
{
    public const string Operation = "probe-background";
    public const int WaitSeconds = 600;
    public const int HeartbeatSeconds = 30;
    public const int ResourceSeconds = 10;

    public static void VerifyQueue(ParallelProbePlan plan, int index, IReadOnlyList<DiagnosticEvent> events, ParallelQueueCheckpoint checkpoint)
    {
        var start = events.Single(e => e.Type == "backgroundWaitStarted");
        var end = events.Single(e => e.Type == "backgroundWaitCompleted");
        var first = events.Single(e => e.Type == "sequenceModelFinished" && e.Data.GetProperty("modelIndex").GetInt32() == 1);
        var second = events.Single(e => e.Type == "sequenceModelStarting" && e.Data.GetProperty("modelIndex").GetInt32() == 2);
        var beats = events.Where(e => e.Type == "backgroundHeartbeat").ToArray();
        var raises = events.Where(e => e.Type == "backgroundExternalEventRaised").ToArray();
        if (start.Sequence <= first.Sequence || end.Sequence <= start.Sequence || second.Sequence <= end.Sequence ||
            start.Data.GetProperty("waitSeconds").GetInt32() != WaitSeconds || start.Data.GetProperty("heartbeatSeconds").GetInt32() != HeartbeatSeconds ||
            end.Data.GetProperty("elapsedMs").GetInt64() < WaitSeconds * 1000 || (end.TimestampUtc - start.TimestampUtc).TotalSeconds < WaitSeconds - 1 ||
            beats.Length < 2 || raises.Length != beats.Length || raises.Any(e => e.Data.GetProperty("result").GetString() != "Accepted") ||
            events.Any(e => e.Type == "backgroundWakeFailed"))
            throw new InvalidDataException("Не подтверждены десятиминутная пауза и фоновые callback своего сеанса.");
        var expected = Path.Combine(plan.RunDirectory, checkpoint.Models[0].OutputFileName);
        long previous = 0;
        for (var i = 0; i < beats.Length; i++)
        {
            var beat = beats[i]; var elapsed = beat.Data.GetProperty("elapsedMs").GetInt64();
            var docs = beat.Data.GetProperty("documents").Deserialize<ProbeOpenDocument[]>(Contract.Json)!;
            if (raises[i].Sequence <= (i == 0 ? start.Sequence : beats[i - 1].Sequence) || beat.Sequence <= raises[i].Sequence || beat.Sequence >= end.Sequence ||
                elapsed < previous + HeartbeatSeconds * 1000 || docs.Length != 1 || !VerificationTarget.SamePath(docs[0].PathName, expected) ||
                !docs[0].IsWorkshared || docs[0].IsDetached || docs[0].IsModified || docs[0].IsReadOnly ||
                docs[0].CentralPath == null || !string.Equals(RsnPath.Parse(docs[0].CentralPath!).Normalized, plan.Sources(index)[0], StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Фоновый отклик, порядок или открытая модель сеанса не согласованы.");
            previous = elapsed;
        }
        if (previous < WaitSeconds * 1000 || previous != end.Data.GetProperty("elapsedMs").GetInt64())
            throw new InvalidDataException("Нет завершающего фонового отклика после десяти минут.");
    }

    public static BackgroundResourceSummary[] VerifyResources(ParallelProbePlan plan, IReadOnlyList<DiagnosticEvent> monitor, ParallelSessionReview[] reviews)
    {
        var observations = monitor.Where(e => e.Type == "parallelResourcesObserved").ToArray();
        if (observations.Length < 2) throw new InvalidDataException("Недостаточно наблюдений ресурсов фонового опыта.");
        if (observations.Any(e => e.Data.GetProperty("samples").Deserialize<BackgroundResourceSample[]>(Contract.Json)!.GroupBy(s => s.SessionIndex).Any(g => g.Count() != 1)))
            throw new InvalidDataException("Повтор номера сеанса в одном наблюдении ресурсов.");
        var samples = observations.SelectMany(e => e.Data.GetProperty("samples").Deserialize<BackgroundResourceSample[]>(Contract.Json)!.Select(s => (Event: e, Sample: s))).ToArray();
        foreach (var (observation, sample) in samples)
        {
            var slot = reviews.SingleOrDefault(r => r.SessionIndex == sample.SessionIndex);
            var identity = Contract.ReadJson<ProcessIdentity>(Path.Combine(plan.RunDirectory, "_logs", $"session-{sample.SessionIndex}.pid.json"));
            if (slot == null || sample.Pid != slot.Pid || identity.Pid != sample.Pid || Math.Abs((sample.StartedUtc - identity.StartedUtc).TotalSeconds) > 1 ||
                observation.TimestampUtc < sample.StartedUtc || sample.Error != null || sample.WorkingSetBytes is not > 0 || sample.PrivateBytes is not > 0 || sample.PeakWorkingSetBytes < sample.WorkingSetBytes || sample.PeakWorkingSetBytes == null)
                throw new InvalidDataException("Ресурсы не прочитаны либо относятся к другому процессу.");
        }
        return reviews.Select(slot =>
        {
            var native = ParallelProbeReview.Events(plan.RunDirectory, plan.RunId, "session-" + slot.SessionIndex);
            var a = native.Single(e => e.Type == "backgroundWaitStarted").TimestampUtc;
            var z = native.Single(e => e.Type == "backgroundWaitCompleted").TimestampUtc;
            var own = samples.Where(s => s.Sample.SessionIndex == slot.SessionIndex).ToArray();
            var minimized = own.Count(s => s.Sample.Minimized == true && s.Event.TimestampUtc >= a && s.Event.TimestampUtc <= z);
            if (own.Length < 2 || minimized == 0 || own.Max(s => s.Event.TimestampUtc) < slot.FinishedUtc)
                throw new InvalidDataException("Нет наблюдения свёрнутого окна в паузе либо ресурсов после результата сеанса.");
            return new BackgroundResourceSummary(slot.SessionIndex, own.Length, minimized, own.Max(s => s.Sample.WorkingSetBytes!.Value),
                own.Max(s => s.Sample.PrivateBytes!.Value), own.Max(s => s.Sample.PeakWorkingSetBytes!.Value));
        }).ToArray();
    }
}
