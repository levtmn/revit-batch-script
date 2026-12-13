using RevitBatch.Core;
using System.Text.Json;

namespace RevitBatch.Launcher;

public static class OutputFolderPrompt
{
    public static string Read(TextReader input, TextWriter output, EventWriter log, string? profileDirectory = null,
        Func<string, string?>? validate = null, string? prompt = null)
    {
        profileDirectory ??= Path.GetDirectoryName(Contract.LocalLogs)!;
        var preferencesPath = Path.Combine(profileDirectory, "preferences.json");
        var previous = LoadPrevious(profileDirectory, preferencesPath, log);
        while (true)
        {
            output.WriteLine(prompt ?? "Укажите существующую локальную папку для сохранения тестового результата:");
            if (previous != null) output.WriteLine($"Последняя папка: {previous}\nНажмите Enter, чтобы использовать её, или введите другой полный путь.");
            var raw = input.ReadLine() ?? throw new OperationCanceledException("Ввод закрыт пользователем.");
            string? normalized = null;
            var understood = raw;
            var reason = "invalidPath";
            try
            {
                var usedPreviousPath = string.IsNullOrWhiteSpace(raw) && previous != null;
                string path;
                if (usedPreviousPath) path = previous!;
                else
                {
                    // Typed and dropped paths are one whole path, even with spaces or a deleted quote.
                    path = PathInput.Normalize(raw, out var inputError) ?? "";
                    if (inputError != null) { reason = "multiplePaths"; throw new ArgumentException(inputError); }
                }
                understood = path;
                if (path.StartsWith("\\\\", StringComparison.Ordinal) || path.StartsWith("//", StringComparison.Ordinal))
                { reason = "networkPath"; throw new IOException("Нужна локальная папка; сетевой путь не поддерживается прототипом."); }
                if (!Path.IsPathFullyQualified(path)) throw new ArgumentException("Укажите полный путь, например C:\\RevitTest.");
                normalized = Path.GetFullPath(path);
                if (!Directory.Exists(normalized))
                { reason = "directoryMissing"; throw new DirectoryNotFoundException("Папка отсутствует или недоступна. Создайте её и повторите ввод."); }
                reason = "writeProbeFailed";
                var probe = Path.Combine(normalized, ".revitbatch-write-" + Guid.NewGuid().ToString("N"));
                using (new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose)) { }
                reason = "planRejected";
                var rejection = validate?.Invoke(normalized);
                if (rejection != null) throw new IOException(rejection);
                log.Write("outputFolderAccepted", "outputFolder", new { rawInput = raw, normalizedPath = normalized, usedPreviousPath });
                try { Contract.WriteJson(preferencesPath, new OutputFolderPreferences(normalized, UserPreferences.TryRead(preferencesPath)?.ListFile)); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    log.Write("outputFolderPreferenceWriteFailed", "outputFolder", new { preferencesPath, exception = ex.ToString() });
                    output.WriteLine("Папка принята, но запомнить её не удалось: " + ex.Message + ". При следующем запуске может потребоваться повторный ввод.");
                }
                return normalized;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                log.Write("outputFolderRejected", "outputFolder", new { rawInput = raw, normalizedPath = normalized, reason, exception = ex.ToString() });
                output.WriteLine($"Папка не принята: {understood}\nПричина: {ex.Message}\nПовторите ввод пути.");
            }
        }
    }

    private static string? LoadPrevious(string profile, string preferencesPath, EventWriter log)
    {
        try
        {
            if (File.Exists(preferencesPath))
            {
                var preferences = Contract.ReadJson<OutputFolderPreferences>(preferencesPath);
                var saved = preferences.OutputDirectory;
                if (!string.IsNullOrWhiteSpace(saved))
                {
                    log.Write("outputFolderDefault", "outputFolder", new { path = saved, source = "preferences" });
                    return saved;
                }
                // Only a list file is remembered so far; fall back to accepted history.
                if (preferences.ListFile == null) throw new InvalidDataException("Сохранённая папка не указана.");
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        { log.Write("outputFolderPreferenceReadFailed", "outputFolder", new { preferencesPath, exception = ex.ToString() }); }
        // One-time migration uses only paths previously accepted by this launcher.
        DiagnosticEvent? latest = null;
        var logs = Path.Combine(profile, "logs");
        if (!Directory.Exists(logs)) return null;
        try
        {
            foreach (var file in Directory.EnumerateFiles(logs, "launcher.events.jsonl", SearchOption.AllDirectories))
            {
                try
                {
                    foreach (var e in EventReader.Read(file).Events.Where(e => e.Type == "outputFolderAccepted"))
                        if (e.Data.ValueKind == JsonValueKind.Object && e.Data.TryGetProperty("normalizedPath", out var path) && path.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(path.GetString()) && (latest == null || e.TimestampUtc > latest.TimestampUtc)) latest = e;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                { log.Write("outputFolderHistoryReadFailed", "outputFolder", new { file, exception = ex.ToString() }); }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        { log.Write("outputFolderHistoryReadFailed", "outputFolder", new { logs, exception = ex.ToString() }); }
        var previous = latest?.Data.GetProperty("normalizedPath").GetString();
        if (previous != null) log.Write("outputFolderDefault", "outputFolder", new { path = previous, source = "history" });
        return previous;
    }
}

/// <summary>Per-user preferences: the last accepted output root (v1.3) and list file (v1.5).</summary>
public sealed record OutputFolderPreferences(string? OutputDirectory, string? ListFile = null);

internal static class UserPreferences
{
    internal static OutputFolderPreferences? TryRead(string preferencesPath)
    {
        try { return File.Exists(preferencesPath) ? Contract.ReadJson<OutputFolderPreferences>(preferencesPath) : null; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException) { return null; }
    }
}
