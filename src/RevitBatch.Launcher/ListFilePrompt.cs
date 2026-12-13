using RevitBatch.Core;

namespace RevitBatch.Launcher;

/// <summary>
/// Step-1 list-file prompt (ТЗ v1.5 section 5.3, decisions 45–46): one line is one whole path,
/// typed or dropped; the last accepted list file is remembered per Windows user.
/// </summary>
public static class ListFilePrompt
{
    /// <summary>
    /// Production uses the per-user profile. A caller with its own logs root (tests, diagnostics)
    /// gets no remembered list file unless it passes an explicit profile directory.
    /// </summary>
    public static string? ResolveProfile(string? profileDirectory, string? logsRoot) =>
        profileDirectory ?? (logsRoot == null ? Path.GetDirectoryName(Contract.LocalLogs) : null);

    /// <summary>Returns the selected path, or null when input ends.</summary>
    public static string? Read(TextReader input, TextWriter output, string? profileDirectory, string? example, EventWriter? log = null)
    {
        var remembered = LoadRemembered(profileDirectory, log);
        var fallback = example != null && File.Exists(example) ? example : null;
        while (true)
        {
            if (remembered != null) output.WriteLine($"Выберите файл со списком файлов (Enter — {remembered}):");
            else
            {
                output.WriteLine("Выберите файл со списком файлов:");
                if (fallback != null) output.WriteLine("Enter: " + fallback);
            }
            var raw = input.ReadLine();
            if (raw == null) return null;
            var path = PathInput.Normalize(raw, out var error);
            if (error != null)
            {
                log?.Write("listFileInputRejected", "list", new { rawInput = raw, reason = "multiplePaths" });
                output.WriteLine(error);
                continue;
            }
            if (path!.Length > 0) return path;
            if (remembered != null)
            {
                log?.Write("listFileDefaultUsed", "list", new { path = remembered, source = "preferences" });
                return remembered;
            }
            if (fallback != null) return fallback;
            output.WriteLine("Введите путь к текстовому файлу.");
        }
    }

    /// <summary>
    /// Remembers an accepted list file. The bundled example is not remembered, and a failure
    /// to write preferences never blocks the run.
    /// </summary>
    public static void Remember(string? profileDirectory, string? filePath, string? example, EventWriter? log = null)
    {
        if (profileDirectory == null || string.IsNullOrWhiteSpace(filePath)) return;
        var preferencesPath = Path.Combine(profileDirectory, "preferences.json");
        try
        {
            var full = Path.GetFullPath(filePath);
            if (example != null && string.Equals(full, Path.GetFullPath(example), StringComparison.OrdinalIgnoreCase)) return;
            var current = UserPreferences.TryRead(preferencesPath);
            Contract.WriteJson(preferencesPath, new OutputFolderPreferences(current?.OutputDirectory, full));
            log?.Write("listFileRemembered", "list", new { path = full });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        { log?.Write("listFilePreferenceWriteFailed", "list", new { preferencesPath, exception = ex.ToString() }); }
    }

    private static string? LoadRemembered(string? profileDirectory, EventWriter? log)
    {
        if (profileDirectory == null) return null;
        var preferencesPath = Path.Combine(profileDirectory, "preferences.json");
        if (!File.Exists(preferencesPath)) return null;
        var saved = UserPreferences.TryRead(preferencesPath);
        if (saved == null) { log?.Write("listFilePreferenceReadFailed", "list", new { preferencesPath }); return null; }
        if (string.IsNullOrWhiteSpace(saved.ListFile)) return null;
        // A remembered file that no longer exists is not offered (ТЗ v1.5 section 5.3).
        if (!File.Exists(saved.ListFile)) { log?.Write("listFileRememberedMissing", "list", new { path = saved.ListFile }); return null; }
        log?.Write("listFileDefault", "list", new { path = saved.ListFile, source = "preferences" });
        return saved.ListFile;
    }
}
