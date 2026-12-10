using RevitBatch.Core;

namespace RevitBatch.Launcher;

public static class ListValidationCommand
{
    public static int Run(string? supplied, TextReader input, TextWriter output, string? logsRoot = null, string? defaultFile = null)
    {
        var id = Guid.NewGuid().ToString("N");
        var directory = Path.Combine(logsRoot ?? Contract.LocalLogs, id);
        var logs = Path.Combine(directory, "_logs");
        Directory.CreateDirectory(logs);
        var log = new EventWriter(logs, id, "list-validator");
        Contract.WriteJson(Path.Combine(logs, "run-plan.json"), new { runId = id, buildId = Contract.BuildId, operation = "validate-list", diagnosticOnly = true, revitStarted = false, restRequested = false });
        var info = Path.Combine(AppContext.BaseDirectory, "build-info.json");
        if (File.Exists(info)) File.Copy(info, Path.Combine(logs, "build-info.json"));
        log.Write("listValidationStarting", "list", new { supplied, bootLogPath = Environment.GetEnvironmentVariable("REVIT_BATCH_BOOT_LOG") });
        output.WriteLine("Проверка формата списка. Revit не запускается; наличие моделей на сервере не проверяется.");
        output.WriteLine("Папка диагностического задания: " + directory);
        var example = defaultFile ?? Path.Combine(AppContext.BaseDirectory, "examples", "Revit_Batch_parser-edge-cases.txt");
        List<BatchListDocument> attempts = [];
        var exitCode = 1;
        try
        {
            while (true)
            {
                string? path = supplied;
                supplied = null;
                if (path == null)
                {
                    output.WriteLine("Выберите файл со списком файлов:");
                    if (File.Exists(example)) output.WriteLine("Enter: " + example);
                    path = input.ReadLine();
                    if (path == null) { log.Write("listValidationCancelled", "list"); break; }
                    if (string.IsNullOrWhiteSpace(path) && File.Exists(example)) path = example;
                    else if (string.IsNullOrWhiteSpace(path)) { output.WriteLine("Введите путь к текстовому файлу."); continue; }
                }
                var document = BatchListParser.Read(path);
                attempts.Add(document);
                log.Write("listValidationAttempted", "list", new { attempt = attempts.Count, document });
                if (document.OriginalBytes != null)
                    File.WriteAllBytes(Path.Combine(logs, $"list-attempt-{attempts.Count:D3}.txt"), document.OriginalBytes);
                Contract.WriteJson(Path.Combine(logs, "list-validation.json"), new { runId = id, buildId = Contract.BuildId, revitStarted = false, restRequested = false, attempts });
                if (!document.Accepted)
                {
                    if (document.Issues.Any(e => e.LineNumber != null)) output.WriteLine($"Ошибки в файле {document.FilePath}:");
                    foreach (var issue in document.Issues)
                        output.WriteLine(issue.LineNumber is { } line ? $"  строка {line}: {issue.Message}" : issue.Message);
                    output.WriteLine("Исправьте файл или выберите другой; путь запрашивается повторно.");
                    continue;
                }
                File.WriteAllBytes(Path.Combine(logs, "list.txt"), document.OriginalBytes!);
                output.WriteLine($"Кодировка: {document.EncodingName}; SHA-256: {document.Sha256}");
                output.WriteLine($"Формат принят. Групп: {document.Groups.Length}; моделей: {document.Groups.Sum(g => g.Models.Length)}.");
                foreach (var group in document.Groups)
                {
                    output.WriteLine($"Сеанс {group.SessionIndex} (моделей: {group.Models.Length}):");
                    foreach (var model in group.Models) output.WriteLine($"  строка {model.LineNumber}: {model.SourcePath}");
                }
                log.Write("listValidationCompleted", "list", new { document.FilePath, document.EncodingName, document.Sha256, groups = document.Groups.Length, models = document.Groups.Sum(g => g.Models.Length) });
                exitCode = 0;
                break;
            }
        }
        catch (Exception ex)
        {
            log.Write("listValidationFailed", "list", new { exception = ex.ToString() });
            output.WriteLine("Проверка списка прервана: " + ex.Message);
        }
        output.WriteLine("Отчёт: " + ReportExporter.Export(directory));
        return exitCode;
    }
}
