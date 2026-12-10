using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;

namespace RevitBatch.Core;

public sealed record BatchListModel(int LineNumber, string SourcePath);
public sealed record BatchListGroup(int SessionIndex, BatchListModel[] Models);
public sealed record BatchListIssue(int? LineNumber, string Message);
public sealed record BatchListDocument(string FilePath, string? EncodingName, string? Sha256,
    BatchListGroup[] Groups, BatchListIssue[] Issues, [property: JsonIgnore] byte[]? OriginalBytes)
{
    public bool Accepted => Issues.Length == 0 && Groups.Length > 0;
    public int? ByteCount => OriginalBytes?.Length;
}

// Independent input logic only. No REST, filesystem model access or Revit calls.
public static class BatchListParser
{
    public static BatchListDocument Read(string filePath)
    {
        var path = filePath.Trim();
        if (path.Length >= 2 && path.StartsWith('"') && path.EndsWith('"')) path = path[1..^1];
        try { return Parse(File.ReadAllBytes(path), Path.GetFullPath(path)); }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        { return new(path, null, null, [], [new(null, $"Файл не найден: {path}.")], null); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        { return new(path, null, null, [], [new(null, $"Не удалось прочитать файл {path}: {ex.Message}.")], null); }
    }

    public static BatchListDocument Parse(byte[] bytes, string filePath)
    {
        var original = (byte[])bytes.Clone();
        var hash = Convert.ToHexString(SHA256.HashData(original));
        string text;
        string encoding = "UTF-8";
        try
        {
            if (original.AsSpan().StartsWith(new byte[] { 0xEF, 0xBB, 0xBF }))
            { encoding = "UTF-8 BOM"; text = new UTF8Encoding(false, true).GetString(original, 3, original.Length - 3); }
            else if (original.AsSpan().StartsWith(new byte[] { 0xFF, 0xFE }))
            { encoding = "UTF-16 LE BOM"; text = new UnicodeEncoding(false, false, true).GetString(original, 2, original.Length - 2); }
            else if (original.AsSpan().StartsWith(new byte[] { 0xFE, 0xFF }))
            { encoding = "UTF-16 BE BOM"; text = new UnicodeEncoding(true, false, true).GetString(original, 2, original.Length - 2); }
            else
            {
                try { text = new UTF8Encoding(false, true).GetString(original); }
                catch (DecoderFallbackException)
                {
                    encoding = "Windows-1251";
                    Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
                    text = Encoding.GetEncoding(1251, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback).GetString(original);
                }
            }
        }
        catch (DecoderFallbackException)
        { return new(filePath, encoding, hash, [], [new(null, $"Не удалось прочитать файл {filePath}: неверный текст в кодировке {encoding}.")], original); }

        List<BatchListGroup> groups = [];
        List<BatchListModel> group = [];
        List<BatchListIssue> issues = [];
        Dictionary<string, int> firstLines = new(StringComparer.OrdinalIgnoreCase);
        var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim(' ', '\t');
            if (line.Length == 0)
            {
                if (group.Count > 0) { groups.Add(new(groups.Count + 1, group.ToArray())); group.Clear(); }
                continue;
            }
            if (line.StartsWith('#')) continue;
            if (line.Length >= 2 && line.StartsWith('"') && line.EndsWith('"')) line = line[1..^1].Trim(' ', '\t');
            if (line.Length == 0) { issues.Add(new(i + 1, "пустой путь")); continue; }
            line = line.Replace('\\', '/');
            string path;
            try
            {
                // RsnPath accepts console quoting; here exactly one pair was already removed.
                if (line.Contains('"')) throw new FormatException();
                path = RsnPath.Parse(line).Normalized;
            }
            catch (FormatException)
            {
                issues.Add(new(i + 1, "не является путём к модели Revit Server (ожидается RSN://сервер/.../имя.rvt): " + line));
                continue;
            }
            if (!firstLines.TryAdd(path, i + 1))
                issues.Add(new(i + 1, $"путь повторяется (впервые указан в строке {firstLines[path]}): {path}"));
            else group.Add(new(i + 1, path));
        }
        if (group.Count > 0) groups.Add(new(groups.Count + 1, group.ToArray()));
        if (issues.Count == 0 && groups.Count == 0) issues.Add(new(null, $"В файле {filePath} нет ни одного пути к модели."));
        // No partial group plan may escape a rejected file.
        return new(filePath, encoding, hash, issues.Count == 0 ? groups.ToArray() : [], issues.ToArray(), original);
    }
}
