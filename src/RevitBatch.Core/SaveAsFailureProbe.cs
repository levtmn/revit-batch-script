using System.Security.Cryptography;
using System.Text;

namespace RevitBatch.Core;

public sealed record SaveAsFaultEvidence(string OutputPath)
{
    public string Phase { get; init; } = "preparing";
    public string? StagingDirectory { get; init; }
    public string? MarkerSha256 { get; init; }
    public bool TargetWasAbsent { get; init; }
    public bool Armed { get; init; }
    public bool SaveAsAttempted { get; init; }
    public bool SaveAsReturned { get; init; }
    public string? SaveAsException { get; init; }
    public string? SaveAsExceptionType { get; init; }
    public bool SaveAsDialogObserved { get; init; }
    public bool CollisionRemoved { get; init; }
    public bool TargetAbsentAfter { get; init; }
    public string[] UnexpectedEntries { get; init; } = [];
    public string? SetupError { get; init; }
    public string? CleanupError { get; init; }
}
public sealed record SaveAsFaultAttempt(SaveAsFaultEvidence Evidence, Exception? SaveAsException);
public sealed record SaveAsFailureCheck(bool Passed, string[] Issues)
{
    public static SaveAsFailureCheck Evaluate(SaveAsFaultEvidence? evidence, IReadOnlyList<ProbeModelResult> results, ProbeOpenDocument[] documents)
    {
        List<string> issues = [];
        if (evidence == null) return new(false, ["Нет данных управляемого отказа SaveAs."]);
        if (evidence.Phase != "completed" || !evidence.TargetWasAbsent || !evidence.Armed || !evidence.SaveAsAttempted || evidence.SaveAsReturned || evidence.SaveAsException == null || evidence.SaveAsExceptionType?.StartsWith("Autodesk.Revit.Exceptions.", StringComparison.Ordinal) != true || evidence.SaveAsExceptionType.Contains("Cancel", StringComparison.OrdinalIgnoreCase) || evidence.SaveAsDialogObserved || evidence.SetupError != null)
            issues.Add("Отказ реального SaveAs при коллизии папки результата не подтверждён.");
        if (!evidence.CollisionRemoved || !evidence.TargetAbsentAfter || evidence.CleanupError != null || evidence.UnexpectedEntries.Length != 0)
            issues.Add("Удаление собственной тестовой папки и отсутствие неожиданного результата не подтверждены.");
        if (results.Count != 2 || results[0].Model.Index != 1 || results[0].Outcome != "failed" || results[0].Error == null || results[1].Model.Index != 2 || results[1].Outcome != "savedVerified")
            issues.Add("Требуются отказ первой модели и успешное сохранение второй в исходном порядке.");
        if (results.Count == 0 || !string.Equals(Path.GetFileName(evidence.OutputPath), results[0].Model.OutputFileName, StringComparison.OrdinalIgnoreCase))
            issues.Add("Путь отказа SaveAs не соответствует первой модели очереди.");
        var retained = documents.Where(d => d.IsFaultDocument).ToArray();
        if (documents.Length != 2 || retained.Length != 1 || !retained[0].IsDetached || !retained[0].IsWorkshared || retained[0].IsReadOnly)
            issues.Add("Исходный документ первой модели не подтверждён как открытый отсоединённый документ с рабочими наборами.");
        if (results.Count < 2 || results[1].OutputPath == null || !documents.Any(d => SameOutput(d.PathName, results[1].OutputPath!) && d.IsWorkshared && !d.IsDetached && !d.IsModified && !d.IsReadOnly && SameOutput(d.CentralPath, results[1].OutputPath!)))
            issues.Add("Вторая модель не подтверждена как открытый сохранённый независимый central без изменений.");
        return new(issues.Count == 0, issues.ToArray());
    }
    private static bool SameOutput(string? actual, string expected) => !string.IsNullOrWhiteSpace(actual) &&
        string.Equals(actual.Replace('\\', '/').TrimEnd('/'), expected.Replace('\\', '/').TrimEnd('/'), StringComparison.OrdinalIgnoreCase);
}

public static class DirectorySaveAsFault
{
    public const string MarkerName = ".rbf-owner";

    public static SaveAsFaultAttempt Run(string runDirectory, string outputPath, Action saveAs, Action<SaveAsFaultEvidence> checkpoint)
    {
        var evidence = new SaveAsFaultEvidence(outputPath);
        Exception? saveError = null;
        string? ownedDirectory = null;
        string? root = null;
        string[]? originalEntries = null;
        var nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        try
        {
            root = Path.GetFullPath(runDirectory);
            var path = Path.GetFullPath(outputPath);
            var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            if (!Path.IsPathFullyQualified(outputPath) || path.StartsWith("\\\\") || path.StartsWith("//") ||
                !string.Equals(Path.GetDirectoryName(path), root, comparison) || !path.EndsWith(".rvt", StringComparison.OrdinalIgnoreCase) ||
                (File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0 || File.Exists(path) || Directory.Exists(path))
                throw new InvalidDataException("Для отказа SaveAs требуется свободный локальный путь RVT непосредственно в папке задания.");
            originalEntries = Directory.GetFileSystemEntries(root);
            var staging = Path.Combine(root, ".rbf-" + Guid.NewGuid().ToString("N"));
            evidence = evidence with { StagingDirectory = staging, TargetWasAbsent = true, MarkerSha256 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(nonce))) };
            checkpoint(evidence);
            Directory.CreateDirectory(staging);
            ownedDirectory = staging;
            using (var marker = new FileStream(Path.Combine(staging, MarkerName), FileMode.CreateNew, FileAccess.Write, FileShare.Read))
            {
                marker.Write(Encoding.UTF8.GetBytes(nonce)); marker.Flush(true);
            }
            // Move refuses an occupied destination; never adopt/delete an existing target.
            Directory.Move(staging, path);
            ownedDirectory = path;
            evidence = evidence with { Phase = "armed", Armed = true };
            checkpoint(evidence);
            evidence = evidence with { SaveAsAttempted = true };
            try { saveAs(); evidence = evidence with { SaveAsReturned = true }; }
            catch (Exception ex) { saveError = ex; evidence = evidence with { SaveAsException = ex.ToString(), SaveAsExceptionType = ex.GetType().FullName }; }
        }
        catch (Exception ex) { evidence = evidence with { SetupError = ex.ToString() }; }
        finally
        {
            if (ownedDirectory != null)
            {
                try
                {
                    var marker = Path.Combine(ownedDirectory, MarkerName);
                    if ((File.GetAttributes(ownedDirectory) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != FileAttributes.Directory ||
                        (File.GetAttributes(marker) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0 ||
                        File.ReadAllText(marker) != nonce || Directory.GetFileSystemEntries(ownedDirectory).Length != 1)
                        throw new IOException("Тестовая папка SaveAs изменилась или не принадлежит текущей попытке; её содержимое сохранено.");
                    File.Delete(marker);
                    Directory.Delete(ownedDirectory, false); // Never recursive; unexpected files must survive.
                    evidence = evidence with { CollisionRemoved = evidence.Armed };
                }
                catch (Exception ex) { evidence = evidence with { CleanupError = ex.ToString() }; }
            }
        }
        try
        {
            if (originalEntries != null)
                evidence = evidence with { TargetAbsentAfter = !File.Exists(outputPath) && !Directory.Exists(outputPath), UnexpectedEntries = Directory.GetFileSystemEntries(root!).Except(originalEntries, StringComparer.OrdinalIgnoreCase).Select(Path.GetFileName).Select(n => n!).ToArray() };
        }
        catch (Exception ex) { evidence = evidence with { CleanupError = (evidence.CleanupError + "\n" + ex).Trim() }; }
        evidence = evidence with { Phase = "completed" };
        checkpoint(evidence);
        return new(evidence, saveError);
    }
}
