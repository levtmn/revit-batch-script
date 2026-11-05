using System.Diagnostics;
using RevitBatch.Core;

namespace RevitBatch.Launcher;

// Integrated preparation only. No process factory, manifest token or result-folder creator belongs here.
internal sealed record PreparationLaunch(string RunId, string Directory, BatchListDocument Document, BatchOutputPlan Plan,
    ListServerCheckResult Check, Settings Settings, CancellationToken Stop, DialogRulesSnapshot? DialogRules = null, DialogRulesSnapshot? RuleRemovalSource = null, bool ParallelRules = false, DialogRulesSnapshot? DimensionRules = null, DialogRulesSnapshot? CoordinationRules = null, bool BatchSaveFaultTest = false);

internal static class PrepareRunCommand
{
    internal sealed record RevitEnvironment(bool Windows, string? Path, string? Version)
    {
        public bool Valid => Windows && Version == Contract.RevitVersion && Path != null;
    }

    public static async Task<int> Run(string? supplied, TextReader input, TextWriter output, string? logsRoot = null,
        string? defaultFile = null, string? settingsPath = null, string? profileDirectory = null,
        DateTimeOffset? startedLocal = null, Func<Settings, RevitEnvironment>? inspect = null,
        Func<BatchListDocument, Settings, EventWriter, CancellationToken, Task<ListServerCheckResult>>? check = null,
        CancellationToken cancellationToken = default, Func<PreparationLaunch, Task<int>>? execute = null, Action<Settings>? additionalGuard = null, bool selectExecutionOptions = false, bool useDialogRules = false, bool ruleRemoval = false, bool parallelRules = false, bool failureRules = false, bool batchSaveFaultTest = false)
    {
        var started = startedLocal ?? DateTimeOffset.Now;
        var id = Guid.NewGuid().ToString("N");
        var directory = Path.Combine(logsRoot ?? Contract.LocalLogs, id);
        var logs = Path.Combine(directory, "_logs");
        Directory.CreateDirectory(logs);
        var log = new EventWriter(logs, id, "run-preparation");
        Contract.WriteJson(Path.Combine(logs, "run-plan.json"), new { runId = id, buildId = Contract.BuildId,
            operation = execute == null ? "prepare-run" : failureRules ? BatchFailures.Operation : useDialogRules ? BatchLocal.RulesOperation : selectExecutionOptions ? BatchLocal.OptionsOperation : BatchLocal.Operation, diagnosticOnly = true, revitStarted = false, startedLocal = started, batchSaveFaultTest });
        var buildInfo = Path.Combine(AppContext.BaseDirectory, "build-info.json");
        if (File.Exists(buildInfo)) File.Copy(buildInfo, Path.Combine(logs, "build-info.json"));
        log.Write("launcherStarting", "preparation", new { command = batchSaveFaultTest ? "--batch-save-fault" : failureRules ? "--batch-failures" : parallelRules ? "--probe-parallel-rules" : ruleRemoval ? "--probe-rule-removal" : execute == null ? "--prepare-run" : useDialogRules ? "--batch-rules" : selectExecutionOptions ? "--batch" : "--batch-local", bootLogPath = Environment.GetEnvironmentVariable("REVIT_BATCH_BOOT_LOG") });
        log.Write("runPreparationStarting", "preparation");
        output.WriteLine(execute == null ? "Подготовка задания: список, REST, настройки открытия и пути результатов. Revit не запускается." : failureRules ? "Запуск списка: правила недоступных связей, размеров и координаций. Другие сообщения ручные; исправленные результаты сохраняются. Модели остаются открытыми." : ruleRemoval ? "Опыт удаления правила: два новых Revit, все сообщения ручные. Модели остаются открытыми." : useDialogRules ? "Запуск по списку с правилами сообщений. Подтверждённые TaskDialog получают автоответ; остальные сообщения ручные. Модели остаются открытыми." : selectExecutionOptions ? "Запуск по списку с выбором режима, Audit и рабочих наборов. Все диалоги ручные. Модели остаются открытыми." : "Запуск по списку: новые локальные копии; Audit: Нет; рабочие наборы: Редактируемые. Все диалоги ручные. Модели остаются открытыми.");
        output.WriteLine("Папка диагностического задания: " + directory);
        if (batchSaveFaultTest) output.WriteLine("ТЕСТ ОТКАЗА: у второй тестовой модели будет намеренно вызвана ошибка сохранения. Ожидается продолжение к третьей модели. Это не обычное задание.");
        if (parallelRules) output.WriteLine("ОПЫТ ДВУХ АВТООТВЕТОВ: два новых Revit, Test_S2 и Test/AR/Test_S2_AR. Сообщение о связях в первом сеансе кратко ожидает такое же сообщение второго (до 90 секунд); затем оба получают автоответ. Пауза только диагностическая; неизвестные сообщения ручные.");
        if (ruleRemoval) output.WriteLine("ОПЫТ УДАЛЕНИЯ ПРАВИЛА: два новых Revit. Test_S2 ждёт ручного ответа, Test_S1 во втором сеансе должен сохраниться. Исходный JSON не изменяется. Не отвечайте на сообщение о связях до подсказки Launcher.");
        settingsPath ??= Path.Combine(AppContext.BaseDirectory, "settings.json");
        var example = defaultFile ?? Path.Combine(AppContext.BaseDirectory, "examples", failureRules ? "Revit_Batch_run-failures.txt" : parallelRules ? "Revit_Batch_parallel-rules.txt" : ruleRemoval ? "Revit_Batch_rule-removal.txt" : execute == null ? "Revit_Batch_prepare-run.txt" : useDialogRules ? "Revit_Batch_run-rules.txt" : selectExecutionOptions ? "Revit_Batch_run-options.txt" : "Revit_Batch_run-local.txt");
        inspect ??= settings =>
        {
            var exe = EnvironmentProbe.FindRevit(settings);
            return new(OperatingSystem.IsWindows(), exe, exe != null && File.Exists(exe) ? FileVersionInfo.GetVersionInfo(exe).FileVersion : null);
        };
        check ??= (document, settings, events, token) => ListServerCheck.Check(document, settings, events, cancellationToken: token);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        ConsoleCancelEventHandler cancel = (_, e) => { e.Cancel = true; stop.Cancel(); };
        Console.CancelKeyPress += cancel;
        var reader = new CancellableReader(input, stop.Token);
        List<BatchListDocument> inputs = [];
        List<object> serverAttempts = [];
        List<BatchOutputPlan> pathAttempts = [];
        BatchOutputPlan? plan = null;
        ListServerCheckResult? acceptedCheck = null;
        DialogRulesSnapshot? dialogRules = null;
        DialogRulesSnapshot? ruleRemovalSource = null;
        List<DialogRulesSnapshot> ruleAttempts = [];
        DialogRulesSnapshot? dimensionRules=null; DialogRulesSnapshot? coordinationRules=null;
        List<object> failureRuleAttempts=[];
        string outcome = "incomplete";
        void Persist() => Contract.WriteJson(Path.Combine(logs, "run-preparation.json"), new { runId = id,
            buildId = Contract.BuildId, diagnosticOnly = true, revitStarted = false, resultDirectoryCreated = false,
            outcome, inputs, serverAttempts, pathAttempts, acceptedCheck, plan, dialogRules, ruleAttempts, ruleRemovalSource, parallelRules, dimensionRules, coordinationRules, failureRuleAttempts, batchSaveFaultTest });
        Persist();
        var exitCode = 1;
        try
        {
            if (failureRules && (!useDialogRules || ruleRemoval || parallelRules)) throw new InvalidDataException("Исправление ошибок требует отдельного запуска списка с тремя правилами.");
            if (batchSaveFaultTest && (!failureRules || execute == null || !selectExecutionOptions)) throw new InvalidDataException("Тестовый отказ требует отдельной тестовой команды.");
            if (parallelRules && (!useDialogRules || ruleRemoval)) throw new InvalidDataException("Опыт двух автоответов требует правил и отдельного режима.");
            if (ruleRemoval && !useDialogRules) throw new InvalidDataException("Опыт удаления требует режима правил.");
            if (useDialogRules && (execute == null || !selectExecutionOptions)) throw new InvalidDataException("Правила разрешены только запуску списка с выбором параметров.");
            var settings = Contract.ReadJson<Settings>(settingsPath);
            Guard(settings); // Before the first input prompt and before any REST request.
            BatchListDocument document;
            while (true)
            {
                stop.Token.ThrowIfCancellationRequested();
                var path = supplied;
                supplied = null;
                if (path == null)
                {
                    output.WriteLine("Выберите файл со списком файлов:");
                    if (File.Exists(example)) output.WriteLine("Enter: " + example);
                    path = reader.ReadLine() ?? throw new OperationCanceledException("Ввод закрыт пользователем.");
                    if (string.IsNullOrWhiteSpace(path) && File.Exists(example)) path = example;
                    else if (string.IsNullOrWhiteSpace(path)) { output.WriteLine("Введите путь к текстовому файлу."); continue; }
                }
                document = BatchListParser.Read(path);
                inputs.Add(document);
                if (document.OriginalBytes != null) File.WriteAllBytes(Path.Combine(logs, $"list-attempt-{inputs.Count:D3}.txt"), document.OriginalBytes);
                log.Write("runPreparationInputRead", "list", new { attempt = inputs.Count, document,
                    originalBytesBase64 = document.OriginalBytes == null ? null : Convert.ToBase64String(document.OriginalBytes) });
                Persist();
                if (!document.Accepted)
                {
                    output.WriteLine($"Ошибки в файле {document.FilePath}:");
                    foreach (var issue in document.Issues) output.WriteLine(issue.LineNumber is { } line ? $"  строка {line}: {issue.Message}" : issue.Message);
                    output.WriteLine("Исправьте файл или выберите другой; путь запрашивается повторно.");
                    continue;
                }
                if (batchSaveFaultTest)
                {
                    try { BatchSaveFault.ValidateDocument(document); }
                    catch (InvalidDataException ex) { output.WriteLine(ex.Message + " Повторите выбор файла."); continue; }
                }
                if (ruleRemoval || parallelRules)
                {
                    try { if (parallelRules) ParallelRuleProbe.ValidateDocument(document); else RuleRemovalProbe.ValidateDocument(document); }
                    catch (InvalidDataException ex) { output.WriteLine(ex.Message + " Повторите выбор файла."); continue; }
                }
                while (true)
                {
                    stop.Token.ThrowIfCancellationRequested();
                    // Retry always rereads settings; failed reads must never silently reuse the old endpoint.
                    Settings? restSettings = null;
                    string? settingsError = null;
                    try { restSettings = Contract.ReadJson<Settings>(settingsPath); }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
                    { settingsError = "Не удалось прочитать настройки " + settingsPath + ": " + ex.Message; }
                    if (restSettings != null)
                    {
                        Guard(restSettings); // Build/install failures cannot become a bypassable REST failure.
                        settings = restSettings;
                        if (restSettings.ServerHosts == null || restSettings.RestEndpointTemplate == null || restSettings.RestEndpointTemplates == null ||
                            restSettings.RestCredentialHosts == null || restSettings.RestEndpointTemplates.Values.Any(v => v == null))
                        { restSettings = null; settingsError = "Параметры REST не могут иметь значение null."; }
                    }
                    log.Write("runPreparationSettingsRead", "REST", new { settingsPath, settings = SafeSettings(restSettings), error = settingsError });
                    output.WriteLine("Проверка наличия моделей на Revit Server…");
                    var result = restSettings == null
                        ? new ListServerCheckResult(document.Groups.SelectMany(g => g.Models.Select(m => new ListModelCheck(g.SessionIndex, m.LineNumber, m.SourcePath, "unverified", settingsError))).ToArray())
                        : await check(document, restSettings, log, stop.Token);
                    stop.Token.ThrowIfCancellationRequested();
                    ValidateCheck(document, result);
                    serverAttempts.Add(new { inputAttempt = inputs.Count, settings = SafeSettings(restSettings), settingsError, result });
                    log.Write("runPreparationServerChecked", "REST", new { attempt = serverAttempts.Count, inputAttempt = inputs.Count, result });
                    Persist();
                    if (result.HasMissing)
                    {
                        output.WriteLine("Модели не найдены на Revit Server:");
                        foreach (var model in result.Models.Where(m => m.Status == "missing"))
                            output.WriteLine($"  строка {model.LineNumber}: {model.SourcePath}" + (model.Reason == "папка не найдена" ? " (папка не найдена)" : ""));
                        output.WriteLine("Исправьте файл или выберите другой; путь запрашивается повторно.");
                        break; // Missing takes priority over any unverified host; never offer bypass here.
                    }
                    if (result.HasUnverified)
                    {
                        var reason = string.Join("; ", result.Models.Where(m => m.Status == "unverified")
                            .Select(m => RsnPath.Parse(m.SourcePath).Host + " — " + m.Reason).Distinct());
                        var choice = Choice("Не удалось проверить наличие моделей на Revit Server: " + reason + ".\n[1] - Повторить проверку\n[2] - Продолжить без проверки\n[3] - Отмена", "1", "2", "3");
                        log.Write("runPreparationServerChoice", "REST", new { attempt = serverAttempts.Count, choice });
                        if (choice == "1") continue;
                        if (choice == "3") throw new OperationCanceledException("Проверка сервера отменена пользователем.");
                    }
                    acceptedCheck = result;
                    break;
                }
                if (acceptedCheck != null) break;
            }
            File.WriteAllBytes(Path.Combine(logs, "list.txt"), document.OriginalBytes!);
            BatchOutputPlanner.ValidateLimits(settings.MaxResultPathLength, settings.SessionWarningThreshold);
            var mode = ruleRemoval || parallelRules || execute != null && !selectExecutionOptions ? "local" : Choice("Выберите вариант открытия файлов:\n[1] - Создать новый локальный\n[2] - Отсоединить от файла хранилища", "1", "2") == "1" ? "local" : "detach";
            var audit = !batchSaveFaultTest && !ruleRemoval && !parallelRules && (execute == null || selectExecutionOptions) && Choice("Выполнить проверку моделей?\n[1] - Нет\n[2] - Да", "1", "2") == "2";
            var all = !batchSaveFaultTest && !ruleRemoval && !parallelRules && (execute == null || selectExecutionOptions) && Choice("Выберите способ открытия рабочих наборов:\n[1] - Редактируемые\n[2] - Все", "1", "2") == "2";
            if (batchSaveFaultTest) output.WriteLine("Параметры теста: Audit: Нет; все пользовательские рабочие наборы закрыты.");
            if (ruleRemoval || parallelRules) output.WriteLine("Параметры опыта: новый локальный; Audit: Нет; рабочие наборы: Редактируемые (закрыты).");
            log.Write("runPreparationOptions", "preparation", new { mode, audit, openAllWorksets = all });
            OutputFolderPrompt.Read(reader, output, log, profileDirectory, root =>
            {
                stop.Token.ThrowIfCancellationRequested();
                var candidate = BatchOutputPlanner.Create(document, root, started, mode, audit, all,
                    Environment.UserName, settings.MaxResultPathLength, settings.SessionWarningThreshold);
                pathAttempts.Add(candidate);
                log.Write("runPreparationPathsCalculated", "preparation", new { attempt = pathAttempts.Count, candidate });
                Persist();
                if (candidate.Valid) { plan = candidate; return null; }
                return "Пути результатов не приняты:\n" + string.Join('\n', candidate.Issues.Select(e =>
                    $"  строка {e.LineNumber}: {e.SourcePath} — {e.Reason}: {e.Length}, допустимо {e.Limit}."));
            }, "Укажите путь для сохранения файлов:");
            var summary = BatchOutputPlanner.Summary(plan!, acceptedCheck.AcceptedSummary(), execute != null);
            if (dialogRules != null) summary = summary.Replace("Все диалоги обрабатываются вручную.", ruleRemoval ? "Все сообщения этого опыта обрабатываются вручную; правило недоступных связей удалено из копии." : "Известные TaskDialog получают автоответ; остальные сообщения обрабатываются вручную.");
            if (dialogRules != null) summary += $"Правила сообщений: {dialogRules.SourcePath}; SHA-256: {dialogRules.Sha256}; включено: {dialogRules.Parse().Rules.Count(r => r.Enabled)}.\n";
            if (failureRules) summary += $"Размеры и координации: снимки {dimensionRules!.Sha256}; {coordinationRules!.Sha256}. Разрешённое исправление выполняется только при открытии текущей модели, затем результат сохраняется. Неизвестные сообщения ручные; при неожиданном окне верните частичный TXT без повтора.\n";
            if (batchSaveFaultTest) summary += "ТЕСТ: намеренный отказ сохранения второй модели; третья должна обрабатываться после него. Итог очереди неполный, код 1 ожидается.\n";
            if (parallelRules) summary += "Опыт двух автоответов: сообщения о связях обоих сеансов кратко ожидают друг друга (не более 90 с). Не отвечайте вручную; при неожиданном сообщении верните частичный TXT.\n";
            if (ruleRemoval) summary += "Опыт удаления правила: включённых правил 0. Не отвечайте на сообщение о связях, пока Launcher не подтвердит сохранение сеанса 2.\n";
            File.WriteAllText(Path.Combine(logs, "plan-summary.txt"), summary);
            outcome = "awaitingConfirmation";
            Persist();
            output.WriteLine(summary);
            if (execute == null) output.WriteLine("Подтверждение ниже сохраняет только диагностический план. Папка результатов и сеансы Revit этим действием не создаются.");
            var confirm = Choice(execute == null ? "Сохранить подготовленный план?\n[1] - Да\n[2] - Нет" : "Начать обработку?\n[1] - Да\n[2] - Нет", "1", "2");
            log.Write("runPreparationConfirmation", "preparation", new { choice = confirm });
            if (confirm == "2") throw new OperationCanceledException(execute == null ? "Сохранение подготовленного плана отменено пользователем." : "Запуск отменён до создания папки результатов.");
            stop.Token.ThrowIfCancellationRequested();
            if (execute != null)
            {
                outcome = "launchConfirmed"; Persist();
                log.Write("batchLaunchConfirmed", "preparation", new { document.Sha256 });
                return await execute(new(id, directory, document, plan!, acceptedCheck, settings, stop.Token, dialogRules, ruleRemovalSource, parallelRules, dimensionRules, coordinationRules, batchSaveFaultTest));
            }
            Contract.WriteJson(Path.Combine(logs, "prepared-plan.json"), new { schemaVersion = 1, runId = id,
                buildId = Contract.BuildId, diagnosticOnly = true, executable = false, confirmedUtc = DateTimeOffset.UtcNow,
                plan, availabilitySummary = acceptedCheck.AcceptedSummary(), serverCheck = acceptedCheck });
            outcome = "prepared";
            Persist();
            log.Write("runPreparationCompleted", "preparation", new { document.Sha256, groups = plan!.Groups.Length,
                models = plan.ModelCount, plan.RunDirectory, availabilitySummary = acceptedCheck.AcceptedSummary(), revitStarted = false, resultDirectoryCreated = false });
            output.WriteLine("Подготовленный план сохранён. Revit не запускался; обработка моделей не выполнялась.");
            exitCode = 0;
        }
        catch (OperationCanceledException ex)
        {
            outcome = "cancelled"; Persist();
            log.Write("runPreparationCancelled", "preparation", new { reason = ex.Message });
            output.WriteLine("Подготовка задания отменена. Revit не запускался.");
        }
        catch (Exception ex)
        {
            outcome = "failed"; Persist();
            log.Write("runPreparationFailed", "preparation", new { exception = ex.ToString() });
            output.WriteLine("Ошибка подготовки задания: " + ex.Message);
        }
        finally { Console.CancelKeyPress -= cancel; }
        output.WriteLine("Отчёт: " + ReportExporter.Export(directory));
        return exitCode;

        void Guard(Settings settings)
        {
            stop.Token.ThrowIfCancellationRequested();
            var found = inspect(settings);
            log.Write("runPreparationEnvironmentChecked", "environment", found);
            if (!found.Valid) throw new InvalidOperationException($"Требуется Revit 2025.1 (сборка 25.1.0.44); найдено: {found.Version ?? "не установлен"}." +
                (found.Windows ? "" : " Подготовка задания выполняется на Windows."));
            additionalGuard?.Invoke(settings);
            if (useDialogRules)
            {
                if (string.IsNullOrWhiteSpace(settings.RulesFile)) throw new InvalidDataException("Не указан rulesFile в настройках.");
                var rulesPath = Path.GetFullPath(settings.RulesFile, Path.GetDirectoryName(Path.GetFullPath(settingsPath))!);
                log.Write("dialogRulesReading", "rules", new { sourcePath = rulesPath });
                dialogRules = DialogRulesSnapshot.Capture(rulesPath);
                ruleAttempts.Add(dialogRules);
                Persist(); // Preserve attempted bytes even if the JSON/rules are rejected.
                if (ruleRemoval)
                {
                    ruleRemovalSource = dialogRules;
                    Contract.WriteJson(Path.Combine(logs, "rule-removal-source.json"), ruleRemovalSource);
                    dialogRules = RuleRemovalProbe.RemoveFromCopy(ruleRemovalSource, Path.Combine(logs, "rule-removal.rules.json"));
                    ruleAttempts.Add(dialogRules);
                    log.Write("ruleRemovalPrepared", "rules", new { original = ruleRemovalSource, removed = dialogRules });
                }
                if (parallelRules) ParallelRuleProbe.ValidateRules(dialogRules);
                log.Write("dialogRulesRead", "rules", new { dialogRules.SourcePath, dialogRules.Sha256, rules = dialogRules.Parse() });
                Persist();
            }
            if (failureRules)
            {
                dimensionRules=null;coordinationRules=null;
                var root=Path.GetDirectoryName(Path.GetFullPath(settingsPath))!;
                dimensionRules=DialogRulesSnapshot.Capture(Path.Combine(root,"dimension-rule.json"));
                failureRuleAttempts.Add(new {kind="dimension",snapshot=dimensionRules}); Persist();
                DimensionResolution.Parse(dimensionRules);
                coordinationRules=DialogRulesSnapshot.Capture(Path.Combine(root,"coordination-rule.json"));
                failureRuleAttempts.Add(new {kind="coordination",snapshot=coordinationRules}); Persist();
                CoordinationResolution.Parse(coordinationRules);
                log.Write("batchFailureRulesRead","rules",new {dimensionRules,coordinationRules});
                Persist();
            }
        }
        string Choice(string prompt, params string[] choices)
        {
            while (true)
            {
                output.WriteLine(prompt);
                var value = reader.ReadLine() ?? throw new OperationCanceledException("Ввод закрыт пользователем.");
                if (choices.Contains(value)) return value;
                output.WriteLine(choices.Length == 2 ? "Введите 1 или 2." : "Введите 1, 2 или 3.");
            }
        }
    }

    private static Settings? SafeSettings(Settings? settings)
    {
        static string Endpoint(string value) => Uri.TryCreate(value.Replace("{server}", "revit"), UriKind.Absolute, out var uri) &&
            uri.Scheme is "http" or "https" && uri.UserInfo.Length == 0 && uri.Query.Length == 0 && uri.Fragment.Length == 0
                ? value : "[недопустимый адрес исключён]";
        return settings == null ? null : settings with { RestEndpointTemplate = Endpoint(settings.RestEndpointTemplate),
            RestEndpointTemplates = settings.RestEndpointTemplates.ToDictionary(p => p.Key, p => Endpoint(p.Value)) };
    }

    private static void ValidateCheck(BatchListDocument document, ListServerCheckResult result)
    {
        var expected = document.Groups.SelectMany(g => g.Models.Select(m => (g.SessionIndex, m.LineNumber, m.SourcePath))).ToArray();
        if (!expected.SequenceEqual(result.Models.Select(m => (m.SessionIndex, m.LineNumber, m.SourcePath))) ||
            result.Models.Any(m => m.Status is not ("found" or "missing" or "unverified")))
            throw new InvalidDataException("Результат REST не соответствует принятому списку.");
    }

    private sealed class CancellableReader(TextReader inner, CancellationToken token) : TextReader
    {
        // Console.In can block synchronously even in ReadLineAsync. A cancelled console read remains only on a background thread.
        public override string? ReadLine()
        {
            token.ThrowIfCancellationRequested();
            return Task.Run(inner.ReadLine, token).WaitAsync(token).GetAwaiter().GetResult();
        }
    }
}
