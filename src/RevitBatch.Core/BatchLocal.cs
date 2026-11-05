using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace RevitBatch.Core;

// Shared list execution. The original operation remains fixed; selectable options use a distinct operation.
public static class BatchLocal
{
    public const string Operation = "batch-local";
    public const string OptionsOperation = "batch-options";
    public const string RulesOperation = "batch-rules";
    public static bool IsOperation(string operation) => operation is Operation or OptionsOperation or RulesOperation or BatchFailures.Operation;
    public static ParallelProbePlan Create(string id, BatchOutputPlan output, bool options = false, DialogRulesSnapshot? rules = null, DialogRulesSnapshot? ruleRemovalSource = null, bool parallelRules = false, DialogRulesSnapshot? dimensionRules = null, DialogRulesSnapshot? coordinationRules = null, bool batchSaveFaultTest = false) => new(id, Contract.BuildId, output.RunDirectory, Environment.ProcessId,
        output.Groups.Select(g => new ParallelSessionPlan(g.SessionIndex, g.Models[0].SourcePath, g.Models.Select(m => m.SourcePath).ToArray())).ToArray(), Queued: true, Batch: output, BatchOptions: options, DialogRules: rules, RuleRemovalSource: ruleRemovalSource, ParallelRules: parallelRules, DimensionRules: dimensionRules, CoordinationRules: coordinationRules) { BatchSaveFaultTest = batchSaveFaultTest };

    public static void Validate(ParallelProbePlan plan)
    {
        var b = plan.Batch!;
        if (b.Mode is not ("local" or "detach") || !plan.BatchOptions && (b.Mode != "local" || b.Audit || b.OpenAllWorksets) || b.Groups == null || b.Groups.Length == 0 ||
            b.Groups.Where((g, i) => g == null || g.SessionIndex != i + 1 || g.Models == null || g.Models.Length == 0).Any() ||
            b.ListSha256 == null || b.ListSha256.Length != 64 || b.ListSha256.Any(c => !Uri.IsHexDigit(c)) || !VerificationTarget.SamePath(b.RunDirectory, plan.RunDirectory))
            throw new InvalidDataException("Неверный план обработки списка.");
        var models = b.Groups.SelectMany(g => g.Models).ToArray();
        if (models.Any(m => m == null) || models.Select(m => m.SourcePath).Distinct(StringComparer.OrdinalIgnoreCase).Count() != models.Length ||
            models.Any(m => m.LineNumber <= 0) || models.Select(m => m.LineNumber).Distinct().Count() != models.Length || !models.Select(m => m.LineNumber).SequenceEqual(models.Select(m => m.LineNumber).Order()))
            throw new InvalidDataException("Неверный порядок или повтор моделей в плане.");
        var document = new BatchListDocument(b.ListFilePath, null, b.ListSha256, b.Groups.Select(g => new BatchListGroup(g.SessionIndex,
            g.Models.Select(m => new BatchListModel(m.LineNumber, m.SourcePath)).ToArray())).ToArray(), [], null);
        var expected = BatchOutputPlanner.Create(document, b.OutputRoot, b.StartedLocal, b.Mode, b.Audit, b.OpenAllWorksets, b.WindowsUser,
            b.MaxResultPathLength, b.SessionWarningThreshold, selectedDirectory: b.RunDirectory);
        if (!expected.Valid || JsonSerializer.Serialize(expected, Contract.Json) != JsonSerializer.Serialize(b, Contract.Json))
            throw new InvalidDataException("Имена или пути плана не соответствуют исходным моделям и настройкам.");
    }

    public static ProbeQueueModel[] Models(ParallelProbePlan plan, int index, string? revitUser) => plan.Batch!.Groups[index - 1].Models
        .Select((m, i) => new ProbeQueueModel(i + 1, m.SourcePath, m.Name.Compose(revitUser, plan.Batch.WindowsUser))).ToArray();

    public static string CheckRuntime(ParallelProbePlan plan, int index, int modelIndex, string? revitUser)
    {
        var b = plan.Batch!; var target = b.Groups[index - 1].Models[modelIndex - 1];
        var name = target.Name.Compose(revitUser, b.WindowsUser);
        // Keep the prelaunch ordinals fixed. A new actual-user alias skips the later source.
        foreach (var m in b.Groups.SelectMany(g => g.Models))
        {
            if (m.LineNumber == target.LineNumber) break;
            if (string.Equals(m.Name.Compose(revitUser, b.WindowsUser), name, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Имя результата совпало после подстановки пользователя Revit: " + name);
        }
        var paths = BatchOutputPlanner.Measure(b.RunDirectory, name);
        if (paths.ResultLength > b.MaxResultPathLength || paths.BackupDirectoryLength > Math.Min(247, b.MaxResultPathLength) || paths.BackupFileLength > b.MaxResultPathLength)
            throw new IOException("Путь результата или резервных копий слишком длинный после подстановки пользователя Revit: " + paths.ResultPath);
        if (File.Exists(paths.ResultPath) || Directory.Exists(paths.ResultPath) || File.Exists(paths.BackupDirectory) || Directory.Exists(paths.BackupDirectory))
            throw new IOException("Результат или папка резервных копий уже существуют: " + paths.ResultPath);
        return paths.ResultPath;
    }

    public static object ReserveOutput(ParallelProbePlan plan, int index, int modelIndex, string? revitUser, string? expectedFileName = null)
    {
        var path = CheckRuntime(plan, index, modelIndex, revitUser);
        if (expectedFileName != null && !string.Equals(Path.GetFileName(path), expectedFileName, StringComparison.OrdinalIgnoreCase))
            throw new IOException("Имя пользователя Revit изменилось во время очереди; модель пропускается.");
        var claims = Path.Combine(plan.RunDirectory, "_logs", "output-claims"); Directory.CreateDirectory(claims);
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFileName(path).ToUpperInvariant())));
        var claim = new { plan.RunId, sessionIndex = index, modelIndex, outputPath = path, revitUser };
        var claimPath = Path.Combine(claims, key + ".json");
        FileStream file;
        try { file = new FileStream(claimPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read); }
        catch (IOException ex) when (File.Exists(claimPath))
        { throw new IOException("Имя результата уже закреплено другой попыткой: " + path, ex); }
        using (file) { JsonSerializer.Serialize(file, claim, Contract.Json); file.Flush(true); }
        return claim;
    }
}
