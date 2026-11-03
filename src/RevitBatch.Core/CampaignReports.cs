using System.Security.Cryptography;
using System.Text;

namespace RevitBatch.Core;

// A transport envelope, not a combined acceptance verdict. Source reports stay byte-exact.
public static class CampaignReports
{
    public static string Create(IEnumerable<string> inputPaths, string outputDirectory)
    {
        var paths = inputPaths.Select(Path.GetFullPath).ToArray();
        if (paths.Length < 2 || paths.Distinct(StringComparer.OrdinalIgnoreCase).Count() != paths.Length)
            throw new InvalidDataException("Нужны как минимум два разных диагностических TXT.");
        var reports = paths.Select(path =>
        {
            var bytes = File.ReadAllBytes(path);
            var text = new UTF8Encoding(false, true).GetString(bytes).TrimStart('\uFEFF');
            if (!text.StartsWith("Revit Batch — диагностический отчёт", StringComparison.Ordinal) || !text.Contains("=== ИТОГ ===", StringComparison.Ordinal))
                throw new InvalidDataException("Файл не является отчётом Revit Batch: " + path);
            return (Name: Path.GetFileName(path), Bytes: bytes, Sha: Convert.ToHexString(SHA256.HashData(bytes)));
        }).ToArray();
        if (reports.Select(r => r.Sha).Distinct(StringComparer.Ordinal).Count() != reports.Length)
            throw new InvalidDataException("Одинаковые отчёты нельзя включать дважды.");
        if (!Directory.Exists(outputDirectory)) throw new DirectoryNotFoundException("Папка сохранения отсутствует.");
        var target = Path.Combine(Path.GetFullPath(outputDirectory), "RevitBatch_Campaign_" + Guid.NewGuid().ToString("N") + ".txt");
        using var stream = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        writer.WriteLine("Revit Batch — объединённый перенос отчётов; это не итог приёмки.");
        writer.WriteLine("Каждый исходный TXT записан байт-в-байт в Base64; SHA-256 относится к исходным байтам.");
        writer.WriteLine("Отчётов: " + reports.Length);
        foreach (var r in reports)
        {
            writer.WriteLine($"\n=== ОТЧЁТ {r.Name}; BYTES={r.Bytes.Length}; SHA256={r.Sha} ===");
            writer.WriteLine(Convert.ToBase64String(r.Bytes, Base64FormattingOptions.InsertLineBreaks));
            writer.WriteLine("=== КОНЕЦ ОТЧЁТА ===");
        }
        return target;
    }
}
