using System.Text.Json;
using RevitBatch.Core;

namespace RevitBatch.Launcher;

internal static class BatchTargetPrompt
{
    internal static BatchReopenTarget Read(string? supplied, TextReader input, TextWriter output, bool detachOnly,
        Func<string, BatchReopenTarget>? load = null)
    {
        load ??= BatchReopenTarget.Load;
        BatchReopenTarget Validate(string path)
        {
            var target = load(path.Trim().Trim('"'));
            if (detachOnly && target.Mode != "detach")
                throw new InvalidDataException("Для сравнения содержимого нужен результат отсоединения.");
            return target;
        }

        // Explicit command-line input remains non-interactive and fails immediately.
        if (supplied != null) return Validate(supplied);
        output.WriteLine("Нужна папка конкретного задания Revit_Batch_<дата и время>, содержащая файлы RVT и подпапку _logs.");
        output.WriteLine(@"Например: C:\revittest\Revit_Batch_2026.11.04.13.24.22 (ваша дата будет другой).");
        output.WriteLine("Путь к одной общей папке C:\\revittest недостаточен. Revit ещё не запущен.");
        while (true)
        {
            output.WriteLine("Укажите папку результатов завершённого задания:");
            var line = input.ReadLine();
            if (line == null) throw new EndOfStreamException("Ввод завершён; папка задания не выбрана.");
            try
            {
                if (string.IsNullOrWhiteSpace(line)) throw new InvalidDataException("Путь не указан.");
                return Validate(line);
            }
            catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or ArgumentException or KeyNotFoundException or FormatException)
            {
                output.WriteLine("Папка не принята: " + ex.Message);
                output.WriteLine("Проверьте, что выбрана папка конкретного задания с _logs, и повторите ввод. Revit ещё не запущен.");
            }
        }
    }
}
