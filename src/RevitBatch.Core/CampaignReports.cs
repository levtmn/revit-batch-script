using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace RevitBatch.Core;

// A transport envelope, not a combined acceptance verdict. Source reports stay byte-exact.
public static class CampaignReports
{
    private const string EnvelopeHeader = "Revit Batch — объединённый перенос отчётов; это не итог приёмки.";
    public static string CreateBatchHandoff(string sourceReport, string verificationReport, string outputDirectory,
        BatchReopenTarget target, string verificationRunId)
    {
        var hashes = new[] { CheckPlan(sourceReport, target.RunId, target.BuildId, target.RunDirectory, null),
            CheckPlan(verificationReport, verificationRunId, Contract.BuildId, outputDirectory, target.RunId) };
        return CreateCore([sourceReport, verificationReport], outputDirectory, hashes);
    }

    public static string CreateBatchContentHandoff(string sourceReport, string verificationReport, string outputDirectory,
        VerificationTarget target, string verificationRunId)
    {
        var batch = target.Batch ?? throw new InvalidDataException("Нет исходного пакетного задания.");
        var hashes = new[] { CheckPlan(sourceReport, batch.RunId, batch.BuildId, batch.RunDirectory, null),
            CheckPlan(verificationReport, verificationRunId, Contract.BuildId, outputDirectory, null, target) };
        return CreateCore([sourceReport, verificationReport], outputDirectory, hashes);
    }

    private static string CheckPlan(string path, string runId, string buildId, string directory, string? sourceRunId, VerificationTarget? contentTarget = null)
    {
        var bytes = File.ReadAllBytes(path);
        var text = new UTF8Encoding(false, true).GetString(bytes).TrimStart('\uFEFF');
        var sections = Regex.Split(text, @"(?m)^=== (.*?) ===\r?\n");
        var indexes = Enumerable.Range(0, sections.Length).Where(i => sections[i] == "run-plan.json").ToArray();
        if (indexes.Length != 1 || indexes[0] + 1 >= sections.Length) throw new InvalidDataException("В отчёте отсутствует единственный план задания.");
        using var parsed = JsonDocument.Parse(sections[indexes[0] + 1].Trim()); var p = parsed.RootElement;
        if (p.GetProperty("runId").GetString() != runId || p.GetProperty("buildId").GetString() != buildId ||
            !VerificationTarget.SamePath(p.GetProperty("runDirectory").GetString()!, directory) ||
            sourceRunId != null && (p.GetProperty("operation").GetString() != BatchReopenCheck.Operation || p.GetProperty("batchReopen").GetProperty("runId").GetString() != sourceRunId) ||
            contentTarget != null && (p.GetProperty("operation").GetString() != "verify-detach" || !System.Text.Json.Nodes.JsonNode.DeepEquals(System.Text.Json.Nodes.JsonNode.Parse(p.GetProperty("verification").GetRawText()), JsonSerializer.SerializeToNode(contentTarget, Contract.Json))))
            throw new InvalidDataException("План отчёта относится к другому заданию.");
        return Convert.ToHexString(SHA256.HashData(bytes));
    }

    public static string Create(IEnumerable<string> inputPaths, string outputDirectory) => CreateCore(inputPaths, outputDirectory, null);

    private static string CreateCore(IEnumerable<string> inputPaths, string outputDirectory, string[]? expectedHashes)
    {
        var paths = inputPaths.Select(Path.GetFullPath).ToArray();
        if (paths.Length < 2 || paths.Distinct(StringComparer.OrdinalIgnoreCase).Count() != paths.Length)
            throw new InvalidDataException("Нужны как минимум два разных диагностических TXT.");
        var reports = paths.Select(path =>
        {
            var bytes = File.ReadAllBytes(path);
            var hashes = LeafHashes(bytes, allowEnvelope: true);
            return (Name: Path.GetFileName(path), Bytes: bytes, Sha: Convert.ToHexString(SHA256.HashData(bytes)), Leaves: hashes);
        }).ToArray();
        if (expectedHashes != null && !reports.Select(r => r.Sha).SequenceEqual(expectedHashes, StringComparer.Ordinal))
            throw new IOException("Исходные отчёты изменились во время объединения.");
        var leaves = reports.SelectMany(r => r.Leaves).ToArray();
        if (leaves.Distinct(StringComparer.Ordinal).Count() != leaves.Length)
            throw new InvalidDataException("Одинаковые отчёты нельзя включать дважды.");
        if (!Directory.Exists(outputDirectory)) throw new DirectoryNotFoundException("Папка сохранения отсутствует.");
        var target = Path.Combine(Path.GetFullPath(outputDirectory), "RevitBatch_Campaign_" + Guid.NewGuid().ToString("N") + ".txt");
        using var stream = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        writer.WriteLine(EnvelopeHeader);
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

    private static string[] LeafHashes(byte[] bytes, bool allowEnvelope)
    {
        var text = new UTF8Encoding(false, true).GetString(bytes).TrimStart('\uFEFF');
        if (text.StartsWith("Revit Batch — диагностический отчёт", StringComparison.Ordinal) && text.Contains("=== ИТОГ ===", StringComparison.Ordinal))
            return [Convert.ToHexString(SHA256.HashData(bytes))];
        if (!allowEnvelope || !text.StartsWith(EnvelopeHeader, StringComparison.Ordinal))
            throw new InvalidDataException("Файл не является отчётом Revit Batch.");
        var count = Regex.Match(text, @"(?m)^Отчётов: ([0-9]+)\r?$");
        var matches = Regex.Matches(text, @"(?m)^=== ОТЧЁТ [^\r\n]*; BYTES=([0-9]+); SHA256=([A-F0-9]{64}) ===\r?\n([A-Za-z0-9+/=\r\n]+)^=== КОНЕЦ ОТЧЁТА ===\r?$");
        if (!count.Success || !int.TryParse(count.Groups[1].Value, out var expected) || expected < 2 || matches.Count != expected)
            throw new InvalidDataException("Объединённый отчёт неполон.");
        var hashes = new List<string>();
        foreach (Match m in matches)
        {
            var raw = Convert.FromBase64String(m.Groups[3].Value);
            if (!long.TryParse(m.Groups[1].Value, out var length) || raw.LongLength != length || Convert.ToHexString(SHA256.HashData(raw)) != m.Groups[2].Value)
                throw new InvalidDataException("Размер или SHA-256 вложенного отчёта не совпадает.");
            hashes.AddRange(LeafHashes(raw, allowEnvelope: false));
        }
        return hashes.ToArray();
    }
}
