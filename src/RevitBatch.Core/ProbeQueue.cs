namespace RevitBatch.Core;

public sealed record ProbeQueueModel(int Index, string SourcePath, string OutputFileName);
public sealed record ProbeModelResult(ProbeQueueModel Model, string Outcome, string? OutputPath,
    string? Error, DateTimeOffset StartedUtc, DateTimeOffset FinishedUtc);
public sealed record ProbeQueueProgress(string RunId, ProbeQueueModel[] Models, ProbeModelResult[] Results,
    bool IsComplete, bool AllSavesVerified);

// Bounded Stage 1 pilot: one process, two models, no batch/group parser yet.
public sealed class ProbeQueue
{
    private readonly ProbeQueueModel[] models;
    private readonly List<ProbeModelResult> results = [];
    public IReadOnlyList<ProbeQueueModel> Models => models;
    public IReadOnlyList<ProbeModelResult> Results => results;
    public bool IsComplete => results.Count == models.Length;
    public bool Passed => IsComplete && results.All(r => r.Outcome == "savedVerified");

    public ProbeQueue(string[] sources, string user, string mode = "local")
    {
        ValidateSources(sources);
        if (mode is not ("local" or "detach")) throw new InvalidDataException("Неизвестный режим очереди Probe.");
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        models = sources.Select((source, index) =>
        {
            var path = RsnPath.Parse(source);
            var original = path.OutputName(mode, user);
            var name = original;
            for (var suffix = 2; !names.Add(name); suffix++) name = original[..^4] + "_" + suffix.ToString("D2") + ".rvt";
            return new ProbeQueueModel(index + 1, path.Normalized, name);
        }).ToArray();
    }

    public ProbeQueue(ProbeQueueModel[] plannedModels)
    {
        if (plannedModels == null || plannedModels.Length == 0 || plannedModels.Where((m, i) => m.Index != i + 1 ||
                string.IsNullOrWhiteSpace(m.OutputFileName) || m.OutputFileName.IndexOfAny(['/', '\\']) >= 0).Any() ||
            plannedModels.Select(m => RsnPath.Parse(m.SourcePath).Normalized).Distinct(StringComparer.OrdinalIgnoreCase).Count() != plannedModels.Length)
            throw new InvalidDataException("Неверный план очереди из списка.");
        models = plannedModels.ToArray();
    }

    public static void ValidateSources(string[] sources)
    {
        if (sources is null || sources.Length != 2 || sources.Any(string.IsNullOrWhiteSpace)) throw new InvalidDataException("Последовательный Probe требует ровно две тестовые модели.");
        var paths = sources.Select(s => RsnPath.Parse(s).Normalized).ToArray();
        if (paths.Distinct(StringComparer.OrdinalIgnoreCase).Count() != paths.Length)
            throw new InvalidDataException("Для последовательного Probe нужны две разные модели; повтор RSN-пути не допускается.");
    }

    // The caller persists this result before scheduling the next ExternalEvent.
    public ProbeModelResult Advance(Func<ProbeQueueModel, string> execute)
    {
        if (IsComplete) throw new InvalidOperationException("Очередь Probe уже завершена.");
        var model = models[results.Count];
        var started = DateTimeOffset.UtcNow;
        ProbeModelResult result;
        try { result = new(model, "savedVerified", execute(model), null, started, DateTimeOffset.UtcNow); }
        catch (Exception ex) { result = new(model, "failed", null, ex.ToString(), started, DateTimeOffset.UtcNow); }
        results.Add(result);
        return result;
    }
}
