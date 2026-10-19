using RevitBatch.Core;

namespace RevitBatch.Launcher;

internal static class ListServerCheckCommand
{
    public static async Task<int> Run(string? supplied, TextReader input, TextWriter output, string? logsRoot = null,
        string? defaultFile = null, string? settingsPath = null,
        Func<BatchListDocument, Settings, EventWriter, Task<ListServerCheckResult>>? check = null)
    {
        var id = Guid.NewGuid().ToString("N");
        var directory = Path.Combine(logsRoot ?? Contract.LocalLogs, id);
        var logs = Path.Combine(directory, "_logs");
        Directory.CreateDirectory(logs);
        var log = new EventWriter(logs, id, "list-server-check");
        Contract.WriteJson(Path.Combine(logs, "run-plan.json"), new { runId = id, buildId = Contract.BuildId, operation = "check-list-server", diagnosticOnly = true, revitStarted = false });
        var info = Path.Combine(AppContext.BaseDirectory, "build-info.json");
        if (File.Exists(info)) File.Copy(info, Path.Combine(logs, "build-info.json"));
        log.Write("launcherStarting", "list-server-check", new { command = "--check-list-server", bootLogPath = Environment.GetEnvironmentVariable("REVIT_BATCH_BOOT_LOG") });
        log.Write("listServerCheckStarting", "list-server-check", new { supplied });
        output.WriteLine("Проверка списка и наличия моделей через REST. Revit не запускается; модели не открываются и не сохраняются.");
        output.WriteLine("Папка диагностического задания: " + directory);
        var example = defaultFile ?? Path.Combine(AppContext.BaseDirectory, "examples", "Revit_Batch_server-check.txt");
        settingsPath ??= Path.Combine(AppContext.BaseDirectory, "settings.json");
        check ??= (document, settings, events) => ListServerCheck.Check(document, settings, events);
        List<BatchListDocument> lists = [];
        List<object> attempts = [];
        string outcome = "incomplete";
        void Persist() => Contract.WriteJson(Path.Combine(logs, "list-server-check.json"), new { runId = id, buildId = Contract.BuildId, revitStarted = false, outcome, lists, attempts });
        var exitCode = 1;
        try
        {
            while (true)
            {
                var path = supplied;
                supplied = null;
                if (path == null)
                {
                    output.WriteLine("Выберите файл со списком файлов:");
                    if (File.Exists(example)) output.WriteLine("Enter: " + example);
                    path = input.ReadLine();
                    if (path == null) break;
                    if (string.IsNullOrWhiteSpace(path) && File.Exists(example)) path = example;
                    else if (string.IsNullOrWhiteSpace(path)) { output.WriteLine("Введите путь к текстовому файлу."); continue; }
                }
                var document = BatchListParser.Read(path);
                lists.Add(document);
                if (document.OriginalBytes != null) File.WriteAllBytes(Path.Combine(logs, $"list-attempt-{lists.Count:D3}.txt"), document.OriginalBytes);
                log.Write("listServerInputRead", "list", new { attempt = lists.Count, document });
                Persist();
                if (!document.Accepted)
                {
                    if (document.Issues.Any(e => e.LineNumber != null)) output.WriteLine($"Ошибки в файле {document.FilePath}:");
                    foreach (var issue in document.Issues) output.WriteLine(issue.LineNumber is { } line ? $"  строка {line}: {issue.Message}" : issue.Message);
                    output.WriteLine("Исправьте файл или выберите другой; путь запрашивается повторно.");
                    continue;
                }
                var retryFile = false;
                while (true)
                {
                    ListServerCheckResult result;
                    Settings? settings = null;
                    string? settingsError = null;
                    try
                    {
                        settings = Contract.ReadJson<Settings>(settingsPath);
                        if (settings.ServerHosts == null || settings.RestEndpointTemplate == null || settings.RestEndpointTemplates == null || settings.RestCredentialHosts == null || settings.RestEndpointTemplates.Values.Any(v => v == null))
                            throw new InvalidDataException("Параметры REST не могут иметь значение null.");
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidDataException)
                    { settings = null; settingsError = "Не удалось прочитать настройки " + settingsPath + ": " + ex.Message; }
                    // Endpoint user-info/query/fragment are unsupported; never copy accidental secrets into diagnostics.
                    static string EndpointForLog(string value) => Uri.TryCreate(value.Replace("{server}", "revit"), UriKind.Absolute, out var uri) &&
                        uri.Scheme is "http" or "https" && uri.UserInfo.Length == 0 && uri.Query.Length == 0 && uri.Fragment.Length == 0 ? value : "[недопустимый адрес исключён]";
                    var recordedSettings = settings == null ? null : settings with
                    {
                        RestEndpointTemplate = EndpointForLog(settings.RestEndpointTemplate),
                        RestEndpointTemplates = settings.RestEndpointTemplates?.ToDictionary(p => p.Key, p => EndpointForLog(p.Value)) ?? []
                    };
                    log.Write("listServerSettingsRead", "REST", new { settingsPath, settings = recordedSettings, error = settingsError });
                    result = settings == null
                        ? new(document.Groups.SelectMany(g => g.Models.Select(m => new ListModelCheck(g.SessionIndex, m.LineNumber, m.SourcePath, "unverified", settingsError))).ToArray())
                        : await check(document, settings, log);
                    attempts.Add(new { inputAttempt = lists.Count, settings = recordedSettings, settingsError, result });
                    log.Write("listServerCheckAttempted", "REST", new { attempt = attempts.Count, inputAttempt = lists.Count, result });
                    Persist();
                    foreach (var model in result.Models)
                        output.WriteLine($"  строка {model.LineNumber}: {model.SourcePath} — {(model.Status == "found" ? "найдена" : model.Status == "missing" ? "не найдена" : "не проверена")}{(model.ModelSize is { } bytes ? $"; ModelSize: {bytes}" : "")}");
                    if (result.HasMissing)
                    {
                        output.WriteLine("Модели не найдены на Revit Server:");
                        foreach (var model in result.Models.Where(m => m.Status == "missing"))
                            output.WriteLine($"  строка {model.LineNumber}: {model.SourcePath}" + (model.Reason == "папка не найдена" ? " (папка не найдена)" : ""));
                        output.WriteLine("Исправьте файл или выберите другой; путь запрашивается повторно.");
                        output.WriteLine("Отчёт текущей попытки: " + ReportExporter.Export(directory));
                        retryFile = true;
                        break;
                    }
                    if (result.HasUnverified)
                    {
                        output.WriteLine("Не удалось проверить наличие моделей на Revit Server: " + string.Join("; ", result.Models.Where(m => m.Status == "unverified").Select(m => RsnPath.Parse(m.SourcePath).Host + " — " + m.Reason).Distinct()) + ".");
                        output.WriteLine("[1] - Повторить проверку\n[2] - Продолжить без проверки\n[3] - Отмена");
                        string? choice;
                        while (true)
                        {
                            choice = input.ReadLine();
                            if (choice == null || choice is "1" or "2" or "3") break;
                            output.WriteLine("Введите 1, 2 или 3.");
                        }
                        log.Write("listServerCheckChoice", "REST", new { attempt = attempts.Count, choice });
                        if (choice == "1") continue;
                        if (choice != "2") break;
                    }
                    File.WriteAllBytes(Path.Combine(logs, "list.txt"), document.OriginalBytes!);
                    outcome = result.HasUnverified ? "acceptedWithoutFullCheck" : "verified";
                    Persist();
                    output.WriteLine(result.AcceptedSummary());
                    output.WriteLine($"Список принят для диагностики. Групп: {document.Groups.Length}; моделей: {result.Models.Length}.");
                    output.WriteLine("Проверка завершена. Revit не запускался; пакетная обработка этим действием не выполняется.");
                    log.Write("listServerCheckCompleted", "REST", new { outcome, summary = result.AcceptedSummary(), document.Sha256, result });
                    exitCode = 0;
                    break;
                }
                if (!retryFile) break;
            }
            if (exitCode != 0) { outcome = "cancelled"; log.Write("listServerCheckCancelled", "REST"); Persist(); }
        }
        catch (Exception ex)
        {
            outcome = "failed";
            log.Write("listServerCheckFailed", "REST", new { exception = ex.ToString() });
            Persist();
            output.WriteLine("Проверка сервера прервана: " + ex.Message);
        }
        output.WriteLine("Отчёт: " + ReportExporter.Export(directory));
        return exitCode;
    }
}
