using RevitBatch.Core;

namespace RevitBatch.Launcher;

internal static class PreviewPlanCommand
{
    public static int Run(string? supplied, TextReader input, TextWriter output, string? logsRoot = null,
        string? defaultFile = null, string? settingsPath = null, string? profileDirectory = null,
        DateTimeOffset? startedLocal = null)
    {
        var started = startedLocal ?? DateTimeOffset.Now;
        var id = Guid.NewGuid().ToString("N");
        var directory = Path.Combine(logsRoot ?? Contract.LocalLogs, id);
        var logs = Path.Combine(directory, "_logs");
        Directory.CreateDirectory(logs);
        var log = new EventWriter(logs, id, "plan-preview");
        Contract.WriteJson(Path.Combine(logs, "run-plan.json"), new { runId = id, buildId = Contract.BuildId,
            operation = "preview-plan", diagnosticOnly = true, revitStarted = false, serverCheckPerformed = false, startedLocal = started });
        var info = Path.Combine(AppContext.BaseDirectory, "build-info.json");
        if (File.Exists(info)) File.Copy(info, Path.Combine(logs, "build-info.json"));
        log.Write("launcherStarting", "plan-preview", new { command = "--preview-plan", bootLogPath = Environment.GetEnvironmentVariable("REVIT_BATCH_BOOT_LOG") });
        log.Write("planPreviewStarting", "planning", new { supplied, startedLocal = started });
        output.WriteLine("Предварительный расчёт имён, путей и сводки. Наличие моделей на сервере не проверяется; Revit не запускается.");
        output.WriteLine("Папка диагностического задания: " + directory);
        var example = defaultFile ?? Path.Combine(AppContext.BaseDirectory, "examples", "Revit_Batch_plan-preview.txt");
        List<BatchListDocument> inputs = [];
        List<BatchOutputPlan> attempts = [];
        BatchOutputPlan? plan = null;
        var outcome = "incomplete";
        void Persist() => Contract.WriteJson(Path.Combine(logs, "preview-plan.json"), new { runId = id, buildId = Contract.BuildId,
            revitStarted = false, serverCheckPerformed = false, outcome, inputs, attempts, plan });
        var exitCode = 1;
        Persist();
        try
        {
            var settings = Contract.ReadJson<Settings>(settingsPath ?? Path.Combine(AppContext.BaseDirectory, "settings.json"));
            BatchOutputPlanner.ValidateLimits(settings.MaxResultPathLength, settings.SessionWarningThreshold);
            log.Write("planPreviewSettings", "planning", new { settings.MaxResultPathLength, settings.SessionWarningThreshold });
            BatchListDocument document;
            while (true)
            {
                var path = supplied;
                supplied = null;
                if (path == null)
                {
                    output.WriteLine("Выберите файл со списком файлов:");
                    if (File.Exists(example)) output.WriteLine("Enter: " + example);
                    path = input.ReadLine() ?? throw new OperationCanceledException("Ввод закрыт пользователем.");
                    if (string.IsNullOrWhiteSpace(path) && File.Exists(example)) path = example;
                    else if (string.IsNullOrWhiteSpace(path)) { output.WriteLine("Введите путь к текстовому файлу."); continue; }
                }
                document = BatchListParser.Read(path);
                inputs.Add(document);
                if (document.OriginalBytes != null) File.WriteAllBytes(Path.Combine(logs, $"list-attempt-{inputs.Count:D3}.txt"), document.OriginalBytes);
                log.Write("planPreviewInputRead", "list", new { attempt = inputs.Count, document });
                Persist();
                if (document.Accepted) break;
                if (document.Issues.Any(e => e.LineNumber != null)) output.WriteLine($"Ошибки в файле {document.FilePath}:");
                foreach (var issue in document.Issues) output.WriteLine(issue.LineNumber is { } line ? $"  строка {line}: {issue.Message}" : issue.Message);
                output.WriteLine("Исправьте файл или выберите другой; путь запрашивается повторно.");
            }
            var mode = Choice("Выберите вариант открытия файлов:\n[1] - Создать новый локальный\n[2] - Отсоединить от файла хранилища") == "1" ? "local" : "detach";
            var audit = Choice("Выполнить проверку моделей?\n[1] - Нет\n[2] - Да") == "2";
            var all = Choice("Выберите способ открытия рабочих наборов:\n[1] - Редактируемые\n[2] - Все") == "2";
            log.Write("planPreviewOptions", "planning", new { mode, audit, openAllWorksets = all });
            OutputFolderPrompt.Read(input, output, log, profileDirectory, root =>
            {
                var candidate = BatchOutputPlanner.Create(document, root, started, mode, audit, all,
                    Environment.UserName, settings.MaxResultPathLength, settings.SessionWarningThreshold);
                attempts.Add(candidate);
                log.Write("planPreviewCalculated", "planning", new { attempt = attempts.Count, candidate });
                Persist();
                if (candidate.Valid) { plan = candidate; return null; }
                return "Пути результатов не приняты:\n" + string.Join('\n', candidate.Issues.Select(e =>
                    $"  строка {e.LineNumber}: {e.SourcePath} — {e.Reason}: {e.Length}, допустимо {e.Limit}."));
            }, "Укажите путь для сохранения файлов:");
            File.WriteAllBytes(Path.Combine(logs, "list.txt"), document.OriginalBytes!);
            var summary = BatchOutputPlanner.Summary(plan!, "Наличие моделей на сервере: не проверено (предварительный расчёт без REST)");
            File.WriteAllText(Path.Combine(logs, "plan-summary.txt"), summary);
            output.WriteLine(summary);
            outcome = "previewed";
            Persist();
            log.Write("planPreviewCompleted", "planning", new { outcome, document.Sha256, groups = plan!.Groups.Length, models = plan.ModelCount,
                plan.RunDirectory, resultDirectoryCreated = false, revitStarted = false, serverCheckPerformed = false });
            exitCode = 0;
        }
        catch (OperationCanceledException ex)
        {
            outcome = "cancelled"; log.Write("planPreviewCancelled", "planning", new { reason = ex.Message }); Persist();
            output.WriteLine("Предварительный расчёт отменён: " + ex.Message);
        }
        catch (Exception ex)
        {
            outcome = "failed"; log.Write("planPreviewFailed", "planning", new { exception = ex.ToString() }); Persist();
            output.WriteLine("Ошибка предварительного расчёта: " + ex.Message);
        }
        output.WriteLine("Отчёт: " + ReportExporter.Export(directory));
        return exitCode;

        string Choice(string prompt)
        {
            output.WriteLine(prompt);
            while (true)
            {
                var value = input.ReadLine() ?? throw new OperationCanceledException("Ввод закрыт пользователем.");
                if (value is "1" or "2") return value;
                output.WriteLine("Введите 1 или 2.");
            }
        }
    }
}
