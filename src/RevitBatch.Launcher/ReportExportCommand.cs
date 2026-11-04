using System.Text.Json;
using RevitBatch.Core;

namespace RevitBatch.Launcher;

internal static class ReportExportCommand
{
    internal sealed record Candidate(string RunId, string Directory, string InitialDirectory, DateTime LastWriteUtc);

    internal static Candidate? FindLatestBatch(string historyRoot)
    {
        if (!Directory.Exists(historyRoot)) return null;
        var candidates = new List<Candidate>();
        try
        {
            foreach (var initial in Directory.EnumerateDirectories(historyRoot))
            {
                try
                {
                    var id = Path.GetFileName(initial);
                    if (!Guid.TryParseExact(id, "N", out _)) continue;
                    var logs = Path.Combine(initial, "_logs");
                    var locationFile = Path.Combine(logs, "run-location.json");
                    var location = Contract.ReadJson<RunLocation>(locationFile);
                    var source = Contract.ReadJson<JsonElement>(Path.Combine(logs, "run-plan.json"));
                    if (location.RunId != id || source.GetProperty("runId").GetString() != id || !Path.IsPathFullyQualified(location.RunDirectory)) continue;
                    var target = Path.GetFullPath(location.RunDirectory);
                    var targetPlan = Contract.ReadJson<JsonElement>(Path.Combine(target, "_logs", "run-plan.json"));
                    var operation = targetPlan.GetProperty("operation").GetString();
                    if (targetPlan.GetProperty("runId").GetString() != id || !BatchLocal.IsOperation(operation ?? "") || source.GetProperty("operation").GetString() != operation || targetPlan.GetProperty("buildId").GetString() != Contract.BuildId ||
                        targetPlan.GetProperty("buildId").GetString() != source.GetProperty("buildId").GetString() ||
                        !VerificationTarget.SamePath(targetPlan.GetProperty("runDirectory").GetString()!, target)) continue;
                    candidates.Add(new(id, target, initial, File.GetLastWriteTimeUtc(locationFile)));
                }
                catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or JsonException or InvalidOperationException or ArgumentException or KeyNotFoundException or FormatException) { }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
        return candidates.OrderByDescending(c => c.LastWriteUtc).ThenBy(c => c.RunId, StringComparer.Ordinal).FirstOrDefault();
    }

    internal static string Select(string? supplied, TextReader input, TextWriter output, string historyRoot)
    {
        if (supplied != null)
        {
            var path = supplied.Trim().Trim('"');
            if (!Directory.Exists(path)) throw new DirectoryNotFoundException(path);
            return path;
        }
        var latest = FindLatestBatch(historyRoot);
        if (latest != null)
        {
            output.WriteLine($"Последнее найденное подходящее пакетное задание: {latest.Directory}\nRunId: {latest.RunId}");
            output.WriteLine("Проверьте путь: Enter выбирает показанное задание; другой полный путь выбирает другое задание. Revit не запускается.");
        }
        else output.WriteLine("Подходящее задание в истории не найдено. Введите полный путь к папке задания. Revit не запускается.");
        while (true)
        {
            output.WriteLine("Папка задания:");
            var line = input.ReadLine();
            if (line == null) throw new EndOfStreamException("Ввод завершён; папка задания не выбрана.");
            var value = line.Trim().Trim('"');
            if (value.Length == 0 && latest != null)
            {
                // Revalidate the pointer immediately before using a proposed history candidate.
                var current = FindLatestBatch(historyRoot);
                if (current == latest && Directory.Exists(latest.Directory)) return latest.Directory;
                latest = null;
                output.WriteLine("Предложенная папка задания изменилась или недоступна. Введите полный путь вручную.");
                continue;
            }
            if (value.Length != 0 && Directory.Exists(value)) return value;
            output.WriteLine("Папка отсутствует или недоступна. Проверьте путь и повторите ввод.");
        }
    }
}
