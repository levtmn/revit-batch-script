using RevitBatch.Core;

namespace RevitBatch.Launcher;

public static class OutputFolderPrompt
{
    public static string Read(TextReader input, TextWriter output, EventWriter log)
    {
        while (true)
        {
            output.WriteLine("Укажите существующую локальную папку для сохранения тестового результата:");
            var raw = input.ReadLine() ?? throw new OperationCanceledException("Ввод закрыт пользователем.");
            string? normalized = null;
            var reason = "invalidPath";
            try
            {
                var path = raw.Trim();
                if (path.StartsWith('"') && path.EndsWith('"') && path.Length >= 2) path = path[1..^1];
                if (path.StartsWith("\\\\", StringComparison.Ordinal) || path.StartsWith("//", StringComparison.Ordinal))
                { reason = "networkPath"; throw new IOException("Нужна локальная папка; сетевой путь не поддерживается прототипом."); }
                if (!Path.IsPathFullyQualified(path)) throw new ArgumentException("Укажите полный путь, например C:\\RevitTest.");
                normalized = Path.GetFullPath(path);
                if (!Directory.Exists(normalized))
                { reason = "directoryMissing"; throw new DirectoryNotFoundException("Папка отсутствует или недоступна. Создайте её и повторите ввод."); }
                reason = "writeProbeFailed";
                var probe = Path.Combine(normalized, ".revitbatch-write-" + Guid.NewGuid().ToString("N"));
                using (new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose)) { }
                log.Write("outputFolderAccepted", "outputFolder", new { rawInput = raw, normalizedPath = normalized });
                return normalized;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                log.Write("outputFolderRejected", "outputFolder", new { rawInput = raw, normalizedPath = normalized, reason, exception = ex.ToString() });
                output.WriteLine($"Папка не принята: {raw}\nПричина: {ex.Message}\nПовторите ввод пути.");
            }
        }
    }
}
