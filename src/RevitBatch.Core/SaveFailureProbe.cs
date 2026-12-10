using System.Security.Cryptography;

namespace RevitBatch.Core;

public sealed record SaveFaultEvidence(string OutputPath)
{
    public string Phase { get; init; } = "preparing";
    public FileAttributes? OriginalAttributes { get; init; }
    public bool Armed { get; init; }
    public bool SaveAttempted { get; init; }
    public bool SaveReturned { get; init; }
    public string? SaveException { get; init; }
    public string? SaveExceptionType { get; init; }
    public bool SaveDialogObserved { get; init; }
    public bool AttributesRestored { get; init; }
    public string? BeforeSha256 { get; init; }
    public string? AfterSha256 { get; init; }
    public string? SetupError { get; init; }
    public string? CleanupError { get; init; }
}
public sealed record SaveFaultAttempt(SaveFaultEvidence Evidence, Exception? SaveException);
public sealed record ProbeOpenDocument(string Title, string PathName, bool IsModified, bool IsReadOnly,
    bool IsDetached = false, bool IsWorkshared = false, string? CentralPath = null, bool IsFaultDocument = false);
public sealed record SaveFailureCheck(bool Passed, string[] Issues)
{
    public static SaveFailureCheck Evaluate(SaveFaultEvidence? evidence, IReadOnlyList<ProbeModelResult> results, ProbeOpenDocument[] documents)
    {
        List<string> issues = [];
        if (evidence == null) return new(false, ["Нет данных управляемого отказа Save."]);
        if (evidence.Phase != "completed" || !evidence.Armed || !evidence.SaveAttempted || evidence.SaveReturned || evidence.SaveException == null || evidence.SaveExceptionType == null || evidence.SetupError != null || evidence.SaveDialogObserved || evidence.SaveExceptionType.Contains("Cancel", StringComparison.OrdinalIgnoreCase))
            issues.Add("Отказ реального вызова Save при включённом атрибуте только чтение не подтверждён.");
        if (!evidence.AttributesRestored || evidence.CleanupError != null) issues.Add("Восстановление исходных атрибутов файла не подтверждено.");
        if (evidence.BeforeSha256 is not { Length: 64 } || evidence.BeforeSha256 != evidence.AfterSha256) issues.Add("Неизменность локального RVT во время отказа Save не подтверждена.");
        if (results.Count != 2 || results[0].Model.Index != 1 || results[0].Outcome != "failed" || results[0].Error == null || results[1].Model.Index != 2 || results[1].Outcome != "savedVerified")
            issues.Add("Требуются отказ первой модели и успешное сохранение второй в исходном порядке.");
        if (results.Count == 0 || !string.Equals(Path.GetFileName(evidence.OutputPath), results[0].Model.OutputFileName, StringComparison.OrdinalIgnoreCase))
            issues.Add("Файл управляемого отказа не соответствует первой модели очереди.");
        if (!documents.Any(d => VerificationTarget.SamePath(d.PathName, evidence.OutputPath) && !d.IsReadOnly))
            issues.Add("Первая модель не подтверждена как открытый доступный документ после отказа Save.");
        if (results.Count < 2 || results[1].OutputPath == null || !documents.Any(d => VerificationTarget.SamePath(d.PathName, results[1].OutputPath!) && !d.IsModified && !d.IsReadOnly))
            issues.Add("Вторая сохранённая модель не подтверждена как открытый документ без изменений.");
        return new(issues.Count == 0, issues.ToArray());
    }
}

// Executes the supplied real Save; it never substitutes a synthetic exception for it.
public static class ReadOnlySaveFault
{
    public static SaveFaultAttempt Run(string runDirectory, string outputPath, Action save, Action<SaveFaultEvidence> checkpoint)
    {
        var evidence = new SaveFaultEvidence(outputPath);
        Exception? saveError = null;
        var attributesChanged = false;
        try
        {
            var root = Path.GetFullPath(runDirectory);
            var path = Path.GetFullPath(outputPath);
            var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            if (!Path.IsPathFullyQualified(outputPath) || path.StartsWith("\\\\") || path.StartsWith("//") ||
                !string.Equals(Path.GetDirectoryName(path), root, comparison) || !path.EndsWith(".rvt", StringComparison.OrdinalIgnoreCase) ||
                (File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Управляемый отказ разрешён только для нового локального RVT непосредственно в папке задания.");
            var original = File.GetAttributes(path);
            if ((original & (FileAttributes.ReadOnly | FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                throw new InvalidDataException("Для управляемого отказа требуется обычный доступный для записи файл результата.");
            evidence = evidence with { OriginalAttributes = original, BeforeSha256 = HashShared(path) };
            // Set this before attempting the mutation, so cleanup also covers a partial failure.
            attributesChanged = true;
            File.SetAttributes(path, original | FileAttributes.ReadOnly);
            if ((File.GetAttributes(path) & FileAttributes.ReadOnly) == 0) throw new IOException("Атрибут только чтение не установлен.");
            evidence = evidence with { Phase = "armed", Armed = true };
            checkpoint(evidence); // Durable evidence precedes the native API call.
            evidence = evidence with { SaveAttempted = true };
            try { save(); evidence = evidence with { SaveReturned = true }; }
            catch (Exception ex) { saveError = ex; evidence = evidence with { SaveException = ex.ToString(), SaveExceptionType = ex.GetType().FullName }; }
        }
        catch (Exception ex) { evidence = evidence with { SetupError = ex.ToString() }; }
        finally
        {
            if (attributesChanged)
            {
                try
                {
                    File.SetAttributes(outputPath, evidence.OriginalAttributes!.Value);
                    evidence = evidence with { AttributesRestored = File.GetAttributes(outputPath) == evidence.OriginalAttributes.Value };
                }
                catch (Exception ex) { evidence = evidence with { CleanupError = ex.ToString() }; }
            }
        }
        try { if (evidence.BeforeSha256 != null) evidence = evidence with { AfterSha256 = HashShared(outputPath) }; }
        catch (Exception ex) { evidence = evidence with { CleanupError = (evidence.CleanupError + "\n" + ex).Trim() }; }
        evidence = evidence with { Phase = "completed" };
        checkpoint(evidence);
        return new(evidence, saveError);
    }

    private static string HashShared(string path)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return Convert.ToHexString(SHA256.HashData(file));
    }
}
