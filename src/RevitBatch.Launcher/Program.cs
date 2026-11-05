using System.Diagnostics;
using System.Text;
using System.Text.Json;
using RevitBatch.Core;
using RevitBatch.Launcher;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.Unicode;
var startedLocal = DateTimeOffset.Now;
string? runDirectory = null;
EventWriter? log = null;
try
{
    var command = args.FirstOrDefault() ?? "--menu";
    if (command == "--combine-reports")
    {
        Console.WriteLine("Объединение готовых диагностических TXT. Revit не запускается.");
        List<string> reports = [];
        while (true)
        {
            Console.WriteLine("Введите полный путь к очередному TXT; после последнего нажмите Enter:");
            var line = Console.ReadLine()?.Trim().Trim('"');
            if (string.IsNullOrEmpty(line)) break;
            reports.Add(line);
        }
        Console.WriteLine("Введите существующую папку для объединённого TXT:");
        var folder = Console.ReadLine()?.Trim().Trim('"');
        if (string.IsNullOrWhiteSpace(folder)) throw new InvalidDataException("Папка сохранения не указана.");
        Console.WriteLine("Объединённый отчёт: " + CampaignReports.Create(reports, folder));
        return 0;
    }
    if (command == "--menu")
    {
        Console.WriteLine($"Revit Batch — диагностический прототип {Contract.BuildId}");
        Console.WriteLine("[1] - Проверка среды без открытия моделей\n[2] - Проверка одной тестовой модели\n[3] - Собрать TXT по папке задания\n[4] - Установить add-in\n[5] - Удалить add-in\n[6] - Сравнить сохранённую отсоединённую модель с источником\n[7] - Две тестовые модели по очереди в одном Revit\n[8] - Тест отказа Save первой модели и продолжения второй\n[9] - Тест отказа SaveAs отсоединённой модели и продолжения второй\n[10] - Проверить формат списка и группы без запуска Revit\n[11] - Проверить список и наличие моделей через REST без запуска Revit\n[12] - Предварительный расчёт имён, путей и сводки без запуска Revit\n[13] - Два новых Revit, по одной тестовой модели в каждом\n[14] - Два новых Revit, по две тестовые модели в каждом\n[15] - Три новых Revit, по две тестовые модели в каждом\n[16] - Три Revit: десять минут в фоне между моделями\n[17] - Подготовить задание по списку с REST и подтверждением без запуска Revit\n[18] - Запустить локальные копии по списку (Audit: Нет; наборы закрыты)\n[19] - Запустить по списку с выбором режима, Audit и рабочих наборов\n[20] - Запустить список с правилами автоответов\n[21] - Опыт удаления правила и работы второго сеанса\n[22] - Автоответы о недоступных связях в двух сеансах\n[23] - Исследовать сообщения модели без сохранения\n[24] - Проверить автоисправление размеров без сохранения\n[25] - Проверить автообработку размеров и координаций без сохранения\n[26] - Запустить список с правилами связей, размеров и координаций\n[27] - Проверить сохранённые результаты .27 повторным открытием\n[28] - Наблюдать рабочие наборы в стандартном окне открытия\n[29] - Осмотреть выбор файла и отменить без открытия\n[30] - Осмотреть предложенный режим наборов и отменить\n[31] - Осмотреть меню маленькой стрелки без открытия\n[0] - Выход");
        command = ReadChoice("Выберите действие:", "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "11", "12", "13", "14", "15", "16", "17", "18", "19", "20", "21", "22", "23", "24", "25", "26", "27", "28", "29", "30", "31") switch
        { "31" => "--inspect-open-menu", "1" => "--diagnose", "2" => "--probe", "3" => "--export-report", "4" => "--install-addin", "5" => "--uninstall-addin", "6" => "--verify-detach", "7" => "--probe-sequence", "8" => "--probe-save-failure", "9" => "--probe-saveas-failure", "10" => "--validate-list", "11" => "--check-list-server", "12" => "--preview-plan", "13" => "--probe-parallel", "14" => "--probe-parallel-queue", "15" => "--probe-three-queues", "16" => "--probe-background", "17" => "--prepare-run", "18" => "--batch-local", "19" => "--batch", "20" => "--batch-rules", "21" => "--probe-rule-removal", "22" => "--probe-parallel-rules", "23" => "--inspect-messages", "24" => "--probe-dimension", "25" => "--probe-coordination", "26" => "--batch-failures", "27" => "--verify-saved-failures", "30" => "--inspect-workset-choice", "29" => "--inspect-ui-selection", "28" => "--inspect-ui-default", _ => "--exit" };
    }
    if (command == "--exit") return 0;
    if (command == "--batch-save-fault")
    {
        if (args.Length != 1) throw new ArgumentException("Тест отказа использует только комплектный список; параметры не принимаются.");
        var fixture = Path.Combine(AppContext.BaseDirectory, "examples", "Revit_Batch_save-fault.txt");
        return await BatchLocalCommand.Run(fixture, Console.In, Console.Out, startedLocal, options: true, rules: true, failureRules: true, batchSaveFaultTest: true);
    }
    if (command is "--probe-parallel" or "--probe-parallel-queue" or "--probe-three-queues" or "--probe-background") return await ParallelProbeCommand.Run(Console.In, Console.Out, startedLocal, command != "--probe-parallel", command is "--probe-three-queues" or "--probe-background", command == "--probe-background");
    if (command is "--batch-local" or "--batch" or "--batch-rules" or "--probe-rule-removal" or "--probe-parallel-rules" or "--batch-failures") return await BatchLocalCommand.Run(args.Length > 1 ? args[1] : null, Console.In, Console.Out, startedLocal, options: command != "--batch-local", rules: command is "--batch-rules" or "--probe-rule-removal" or "--probe-parallel-rules" or "--batch-failures", failureRules: command=="--batch-failures", ruleRemoval: command == "--probe-rule-removal", parallelRules: command == "--probe-parallel-rules");
    if (command == "--prepare-run") return await PrepareRunCommand.Run(args.Length > 1 ? args[1] : null, Console.In, Console.Out, startedLocal: startedLocal);
    if (command == "--preview-plan") return PreviewPlanCommand.Run(args.Length > 1 ? args[1] : null, Console.In, Console.Out, startedLocal: startedLocal);
    if (command == "--check-list-server") return await ListServerCheckCommand.Run(args.Length > 1 ? args[1] : null, Console.In, Console.Out);
    if (command == "--validate-list") return ListValidationCommand.Run(args.Length > 1 ? args[1] : null, Console.In, Console.Out);
    if (command is "--install-addin" or "--uninstall-addin") { Installer.Change(command == "--uninstall-addin"); return 0; }
    if (command == "--export-report")
    {
        var path = ReportExportCommand.Select(args.Length > 1 ? args[1] : null, Console.In, Console.Out, Contract.LocalLogs);
        Console.WriteLine("Отчёт: " + ReportExporter.Export(path, preserveExisting: true));
        return 0;
    }
    if (command is not ("--diagnose" or "--probe" or "--verify-detach" or "--probe-sequence" or "--probe-save-failure" or "--probe-saveas-failure" or "--inspect-messages" or "--probe-dimension" or "--probe-coordination" or "--verify-saved-failures" or "--inspect-ui-default" or "--inspect-ui-selection" or "--inspect-workset-choice" or "--inspect-open-menu" or "--verify-batch-reopen" or "--verify-batch-content")) throw new ArgumentException("Неизвестный режим. Используйте --inspect-open-menu, --inspect-workset-choice, --inspect-ui-selection, --inspect-ui-default, --verify-saved-failures, --probe-coordination, --probe-dimension, --inspect-messages, --probe-parallel-rules, --probe-rule-removal, --batch-rules, --batch, --batch-local, --prepare-run, --probe-background, --probe-three-queues, --probe-parallel-queue, --probe-parallel, --preview-plan, --check-list-server, --validate-list, --diagnose, --probe, --probe-sequence, --probe-save-failure, --probe-saveas-failure, --verify-detach, --export-report, --install-addin или --uninstall-addin.");
    var runId = Guid.NewGuid().ToString("N");
    runDirectory = Path.Combine(Contract.LocalLogs, runId);
    var logs = Path.Combine(runDirectory, "_logs");
    Directory.CreateDirectory(logs);
    log = new EventWriter(logs, runId, "launcher");
    log.Write("launcherStarting", "startup", new { buildId = Contract.BuildId, command, processStart = Process.GetCurrentProcess().StartTime.ToUniversalTime(), bootLogPath = Environment.GetEnvironmentVariable("REVIT_BATCH_BOOT_LOG") });
    Contract.WriteJson(Path.Combine(logs, "run-plan.json"), new { runId, buildId = Contract.BuildId, diagnosticOnly = true, mode = command });
    var settingsPath = Path.Combine(AppContext.BaseDirectory, "settings.json");
    var settings = File.Exists(settingsPath) ? Contract.ReadJson<Settings>(settingsPath) : new Settings();
    Contract.WriteJson(Path.Combine(logs, "settings.snapshot.json"), settings);
    var buildInfo = Path.Combine(AppContext.BaseDirectory, "build-info.json");
    if (File.Exists(buildInfo)) File.Copy(buildInfo, Path.Combine(logs, "build-info.json"));
    Console.WriteLine("Папка диагностического задания: " + runDirectory);
    if (command is "--inspect-messages" or "--probe-dimension" or "--probe-coordination" or "--verify-saved-failures" or "--inspect-ui-default" or "--inspect-ui-selection" or "--inspect-workset-choice" or "--inspect-open-menu" or "--verify-batch-reopen" or "--verify-batch-content")
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("Исследование сообщений выполняется на Windows с Revit 2025.1.");
        if (!EnvironmentProbe.IsTarget(EnvironmentProbe.FindRevit(settings))) throw new InvalidOperationException("Требуется Revit 2025.1 (сборка 25.1.0.44).");
        Installer.RequireCurrentBuild();
        log.Write("messageInspectionInstallationChecked", "environment", new { installedAddin = Installer.Inventory() });
    }
    await EnvironmentProbe.Collect(settings, logs, log);
    if (command == "--diagnose") { log.Write("diagnosisCompleted", "environment"); Console.WriteLine("Отчёт: " + ReportExporter.Export(runDirectory)); return 0; }
    if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("Проверка модели выполняется на Windows с Revit 2025.1.");
    var exe = EnvironmentProbe.FindRevit(settings);
    if (!EnvironmentProbe.IsTarget(exe)) throw new InvalidOperationException($"Требуется Revit 2025.1 (сборка 25.1.0.44); найдено: {(exe is null || !File.Exists(exe) ? "не установлен" : FileVersionInfo.GetVersionInfo(exe).FileVersion)}.");
    Console.WriteLine(command=="--probe-coordination" ? "Диагностическая обработка размеров и предупреждения координаций. Другие сообщения ручные; модель не сохраняется." : command=="--probe-dimension" ? "Диагностическое автоисправление точной ошибки размеров. Другие сообщения обрабатываются вручную; модель не сохраняется." : "Это диагностическая команда. Все диалоги Revit обрабатываются вручную.");
    DialogRulesSnapshot? dimensionRules=null;
    DialogRulesSnapshot? coordinationRules=null;
    VerificationTarget? verification = null;
    SavedFailureTarget? savedFailures = null;
    BatchReopenTarget? batchReopen = null;
    string[] sequenceSources = [];
    RsnPath source;
    string mode;
    bool audit, all;
    if (command == "--verify-batch-reopen")
    {
        batchReopen = BatchTargetPrompt.Read(args.Length > 1 ? args[1] : null, Console.In, Console.Out, detachOnly: false);
        source = RsnPath.Parse(batchReopen.Models[0].SourcePath); mode = batchReopen.Mode; audit = false; all = batchReopen.OpenAllWorksets;
        log.Write("batchReopenSelected", "verification", new { batchReopen.RunId, batchReopen.RunDirectory, models = batchReopen.Models.Select(m => new { m.SessionIndex, m.ModelIndex, m.OutputPath, m.Sha256 }) });
    }
    else if (command == "--verify-batch-content")
    {
        var batch = BatchTargetPrompt.Read(args.Length > 1 ? args[1] : null, Console.In, Console.Out, detachOnly: true);
        Console.WriteLine("Выберите одну сохранённую модель для сравнения с текущим состоянием сервера:");
        for (var i = 0; i < batch.Models.Length; i++) Console.WriteLine($"[{i + 1}] {batch.Models[i].SourcePath} -> {batch.Models[i].OutputPath}");
        var choices = Enumerable.Range(1, batch.Models.Length).Select(i => i.ToString()).ToArray();
        var choice = int.Parse(ReadChoice("Номер модели:", choices)) - 1;
        var model = batch.Models[choice];
        verification = VerificationTarget.FromBatch(batch, model.SessionIndex, model.ModelIndex);
        source = RsnPath.Parse(verification.SourcePath); mode = "detach"; audit = verification.Audit; all = verification.OpenAllWorksets;
        log.Write("verificationSelected", "verification", verification);
    }
    else if (command is "--verify-saved-failures" or "--inspect-ui-default" or "--inspect-ui-selection" or "--inspect-workset-choice" or "--inspect-open-menu")
    {
        savedFailures = ReadSavedFailureTarget(args.Length > 1 ? args[1] : null);
        source = RsnPath.Parse(savedFailures.Models[0].SourcePath); mode = "detach"; audit = false; all = true;
        log.Write("savedVerificationSelected", "verification", new { savedFailures.RunId, savedFailures.RunDirectory, models = savedFailures.Models.Select(m => new { m.Index, m.OutputPath, m.Sha256 }) });
    }
    else if (command is "--inspect-messages" or "--probe-dimension" or "--probe-coordination")
    {
        source = command is "--probe-dimension" or "--probe-coordination" ? RsnPath.Parse(DimensionResolution.Source) : args.Length > 1 ? RsnPath.Parse(args[1]) : ReadRsn("Модель для исследования", "RSN://revit/Test/Test_S2_R25.rvt");
        if (command is "--probe-dimension" or "--probe-coordination")
        {
            if (args.Length>1) throw new ArgumentException("Опыт сообщений использует только фиксированную Test_ALL_R25; параметры не принимаются.");
            dimensionRules=DialogRulesSnapshot.Capture(Path.Combine(AppContext.BaseDirectory,"dimension-rule.json"));
            DimensionResolution.Parse(dimensionRules);
            Contract.WriteJson(Path.Combine(logs,"dimension-rule.snapshot.json"),dimensionRules);
            if (command=="--probe-coordination")
            {
                coordinationRules=DialogRulesSnapshot.Capture(Path.Combine(AppContext.BaseDirectory,"coordination-rule.json"));
                CoordinationResolution.Parse(coordinationRules);
                Contract.WriteJson(Path.Combine(logs,"coordination-rule.snapshot.json"),coordinationRules);
                Console.WriteLine("Точное предупреждение о просмотре координаций обрабатывается автоматически; элемент связи не удаляется. Сам просмотр координаций не выполняется.");
            }
            Console.WriteLine("Модель: "+source.Normalized+"\nПравило размеров: сначала удаление опорных объектов; при недоступности — удаление размера, если разрешено Revit.\nОдин новый Revit; временное отсоединение; все наборы открыты; Audit выключен. Save/SaveAs и синхронизации нет.");
        }
        mode = "detach"; audit = false; all = true;
        log.Write("messageInspectionSourceSelected", "inspection", new { sourcePath = source.Normalized });
        if (command=="--inspect-messages") Console.WriteLine("Исследование сообщений: один новый Revit, временное отсоединение с сохранением рабочих наборов.\nВсе пользовательские наборы открыты; Audit выключен. Автоответов, Save/SaveAs и синхронизации нет.\nДокумент остаётся открытым без сохранения. Каталог API не доказывает появление предупреждений в модели.");
    }
    else if (command == "--verify-detach")
    {
        verification = ReadVerificationTarget(args.Length > 1 ? args[1] : null);
        source = RsnPath.Parse(verification.SourcePath); mode = "detach"; audit = verification.Audit; all = verification.OpenAllWorksets;
        log.Write("verificationSelected", "verification", verification);
    }
    else if (command is "--probe-sequence" or "--probe-save-failure" or "--probe-saveas-failure")
    {
        mode = command == "--probe-saveas-failure" ? "detach" : "local";
        Console.WriteLine($"Последовательный Probe: один новый Revit, две разные тестовые модели.\nРежим: {(mode == "detach" ? "отсоединение с сохранением рабочих наборов" : "новый локальный")}; Audit: Нет; рабочие наборы: Редактируемые (все пользовательские закрыты).\nПосле обработки обе модели остаются открытыми. Это ещё не полный пакетный режим.");
        if (command == "--probe-save-failure") Console.WriteLine("ТЕСТ ОТКАЗА SAVE: перед сохранением первой локальной копии временно включается только чтение.\nОжидаются отказ Save первой модели и успешное сохранение второй. Итог очереди остаётся неполным, ExitCode 1 ожидаем.\nАтрибут файла восстанавливается после вызова. Дополнительные изменения в модель для теста не вносятся.");
        if (command == "--probe-saveas-failure") Console.WriteLine("ТЕСТ ОТКАЗА SAVEAS: перед SaveAs первой отсоединённой модели создаётся собственная временная папка с именем будущего RVT.\nОжидаются отказ SaveAs первой модели и успешное сохранение второй как независимого файла хранилища.\nТестовая папка удаляется только при подтверждении её принадлежности и содержимого. При неожиданном содержимом очередь останавливается.\nПервая модель остаётся открытой без сохранения. Итог очереди неполный; ExitCode 1 ожидаем. Дополнительные изменения в модели не вносятся.");
        while (true)
        {
            var first = Read("Модель 1 (Enter: RSN://revit/Test/Test_S1_R25.rvt):", "RSN://revit/Test/Test_S1_R25.rvt");
            var second = Read("Модель 2 (Enter: RSN://revit/Test/Test_S2_R25.rvt):", "RSN://revit/Test/Test_S2_R25.rvt");
            try
            {
                sequenceSources = new[] { first, second }.Select(p => RsnPath.Parse(p).Normalized).ToArray();
                ProbeQueue.ValidateSources(sequenceSources);
                break;
            }
            catch (Exception ex) when (ex is FormatException or InvalidDataException)
            { Console.WriteLine("Список двух моделей не принят: " + ex.Message + " Повторите ввод."); }
        }
        source = RsnPath.Parse(sequenceSources[0]); audit = all = false;
    }
    else
    {
        var sourceText = Read($"Полный RSN-путь тестовой модели (Enter: {settings.TestModel}):", settings.TestModel);
        source = RsnPath.Parse(sourceText);
        mode = ReadChoice("Выберите вариант открытия файлов:\n[1] - Создать новый локальный\n[2] - Отсоединить от файла хранилища", "1", "2") == "1" ? "local" : "detach";
        audit = ReadChoice("Выполнить проверку моделей?\n[1] - Нет\n[2] - Да", "1", "2") == "2";
        all = ReadChoice("Выберите способ открытия рабочих наборов:\n[1] - Редактируемые\n[2] - Все", "1", "2") == "2";
    }
    var output = OutputFolderPrompt.Read(Console.In, Console.Out, log);
    var sources = sequenceSources.Length == 0 ? new[] { source } : sequenceSources.Select(RsnPath.Parse).ToArray();
    var checks = savedFailures == null && batchReopen == null ? await RestProbe.CheckModels(settings, sources, log) : new Dictionary<string,string>();
    foreach (var item in checks) log.Write("precheck", "REST", new { source = item.Key, outcome = item.Value });
    if (checks.Any(c => c.Value == "missing")) throw new InvalidOperationException("Модель отсутствует в успешно прочитанном списке Models сервера. Revit не запущен.\n" + string.Join('\n', checks.Where(c => c.Value == "missing").Select(c => c.Key)));
    if (checks.Any(c => c.Value == "unverified") && ReadChoice("Наличие модели не подтверждено REST.\n[1] - Продолжить без проверки\n[2] - Отмена", "1", "2") == "2")
    { log.Write("cancelled", "confirmation"); Console.WriteLine("Отчёт: " + ReportExporter.Export(runDirectory)); return 0; }
    if (batchReopen != null)
        Console.WriteLine($"Повторное открытие {batchReopen.Models.Length} сохранённых моделей из {batchReopen.RunDirectory}.\nПеред продолжением закройте эти модели во всех других сеансах Revit.\nБудет запущен новый Revit; модели откроются по очереди в фоне с явно заданным режимом наборов и закроются без сохранения.\nСохранённый UI-режим и геометрия этим способом не проверяются. Неизвестные окна обрабатываются вручную; при таком окне верните частичный TXT.");
    else if (command == "--inspect-open-menu")
    {
        Console.WriteLine($"Осмотр МЕНЮ без открытия модели.\n1. В окне «Открыть» перейдите в папку {savedFailures!.RunDirectory}.\n2. ОДИН РАЗ щёлкните {Path.GetFileName(savedFailures.Models[0].OutputPath)}, подождите 3 секунды.\n3. ОДИН РАЗ нажмите только маленькую стрелку ВНИЗ справа от «Открыть».\n4. Оставьте меню раскрытым 10 секунд; пункты не выбирайте.\n5. Нажмите Esc ОДИН РАЗ, чтобы закрыть меню; затем МЫШЬЮ «Отмена» в окне «Открыть».\nЕсли Esc закрыл всё окно, повторно ничего не нажимайте — дождитесь отчёта.\nПри неизвестном окне/замене: Export-Diagnostics.cmd, затем «Отмена». Замену/штемпель не выбирать. Инструкция: ПРОВЕРКА меню открытия.txt.");
    }
    else if (command == "--inspect-workset-choice")
    {
        Console.WriteLine("Новый TXT включает до двух PNG только окна «Открыть» с выбранным файлом. Захват рабочего стола не выполняется. При отказе захвата верните частичный TXT без повтора.");
        Console.WriteLine($"Осмотр окна без открытия модели.\n1. В окне «Открыть» перейдите в папку {savedFailures!.RunDirectory}.\n2. ОДИН РАЗ щёлкните {Path.GetFileName(savedFailures.Models[0].OutputPath)}.\n3. Подождите 10 секунд.\n4. МЫШЬЮ нажмите «Отмена» в окне «Открыть».\nПри окне существующей копии: Export-Diagnostics.cmd, затем «Отмена». ЗАМЕНУ/ШТЕМПЕЛЬ НЕ ВЫБИРАТЬ. Подробности — ПРОВЕРКА предложения наборов.txt.");
    }
    else if (command == "--inspect-ui-selection")
        Console.WriteLine($"Осмотр выбора без открытия модели. В новом окне вставьте полный путь в поле «Имя файла»:\n{savedFailures!.Models[0].OutputPath}\nПодождите пять секунд, нажмите Tab, подождите ещё пять секунд, затем нажмите «Отмена». Модель открывать и настройки менять не требуется. Инструкция — ПРОВЕРКА выбора без открытия.txt.");
    else if (command == "--inspect-ui-default")
        Console.WriteLine($"Откроется стандартное окно «Открыть» в одном новом Revit.\nНужно выбрать только файл {Path.GetFileName(savedFailures!.Models[0].OutputPath)} из папки {savedFailures.RunDirectory}, НЕ меняя поле рабочих наборов. Это сбор структуры окна и изменений при открытии; неполная проверка возможна.\nПосле выбора файла подождите три секунды и нажмите «Открыть». Подробные действия — в ПРОВЕРКА окна Revit.txt.\nНаблюдатель только читает своё окно и документ; Save/SaveAs, синхронизация, автоисправления и автоматические нажатия выключены.\nДокумент останется открытым. При неизвестном окне оставьте его и верните частичный TXT через Export-Diagnostics.cmd.");
    else if (savedFailures != null)
        Console.WriteLine($"Проверяются два сохранённых RVT из {savedFailures.RunDirectory}.\nОдин новый Revit; фоновое открытие всех наборов без Audit, отсоединения, Save/SaveAs и синхронизации.\nАвтоисправления отключены. При сообщении о недоступных связях выберите «Игнорировать и продолжить открытие проекта».\nПри окне удаления размера, просмотра координаций или другом неизвестном окне не отвечайте: соберите частичный TXT через Export-Diagnostics.cmd.\nЗакройте проверяемые модели в других сеансах перед подтверждением. Временные документы проверки закроются без сохранения; сам Revit останется открытым.\nОбычная настройка загрузки и вся геометрия этим способом не проверяются.");
    else if (command=="--probe-coordination")
        Console.WriteLine($"Модель: {source.Normalized}\nДва правила зафиксированы до подтверждения: размеры {dimensionRules!.Sha256}; координации {coordinationRules!.Sha256}.\nОжидается автоматическая обработка размеров и предупреждения координаций. При недоступных связях выберите «Игнорировать и продолжить открытие проекта». Если остаётся окно координаций, удаления размера или неизвестное окно — оставьте его открытым и соберите TXT через Export-Diagnostics.cmd, не отвечая в нём и не повторяя запуск.\nМодель остаётся открытой без сохранения.");
    else if (command=="--probe-dimension")
        Console.WriteLine($"Модель: {source.Normalized}\nПравило зафиксировано до подтверждения; SHA-256: {dimensionRules!.Sha256}\nПри недоступных связях выберите «Игнорировать и продолжить открытие проекта». Если останется только «Просмотр координации», нажмите «ОК». Если предлагается удалить размер вручную или появилось другое окно — оставьте его и соберите TXT через Export-Diagnostics.cmd.\nМодель остаётся открытой без сохранения.");
    else if (command=="--inspect-messages")
        Console.WriteLine($"Исследуемая модель: {source.Normalized}\nПапка содержит только диагностику: {output}\\Revit_Batch_<время>\nПри недоступных связях выберите «Игнорировать и продолжить открытие проекта». Действия для двух других согласованных сообщений указаны в ПРОВЕРКА сообщений.txt. При неизвестном окне оставьте его и верните частичный TXT через Export-Diagnostics.cmd.");
    else if (verification != null)
        Console.WriteLine($"Проверяемый RVT: {verification.OutputPath}\nИсточник сравнения: {source.Normalized}\nПроверка выполняется без сохранения моделей и без синхронизации. Исходник открывается временно отсоединённым.\nФоновые документы проверки будут закрыты без сохранения; другие сеансы Revit не используются.\nЗакройте проверяемую модель в других сеансах, чтобы она не менялась во время сравнения.\nОбычная настройка загрузки UI и геометрия/параметры элементов этой командой не проверяются.\nПапка журналов: {output}\\Revit_Batch_<время>");
    else if (sequenceSources.Length != 0)
    {
        foreach (var model in new ProbeQueue(sequenceSources, Environment.UserName, mode).Models)
            Console.WriteLine($"[Сеанс 1] {model.Index}/2: {model.SourcePath}\n  {(mode == "local" ? "Имя результата (оценка по пользователю Windows)" : "Имя результата")}: {model.OutputFileName}");
        Console.WriteLine($"{(mode == "local" ? "При сохранении используется имя пользователя Revit.\nРежим: новый локальный" : "Режим: отсоединение с сохранением рабочих наборов")}; Audit: Нет; все пользовательские наборы закрыты.\nПапка результатов: {output}\\Revit_Batch_<время>\nСинхронизация с исходными моделями не выполняется.");
        if (command == "--probe-save-failure") Console.WriteLine("ТЕСТОВЫЙ ОТКАЗ: Save модели 1 будет вызван при атрибуте только чтение у её нового файла. Это проверка продолжения после ошибки.");
        if (command == "--probe-saveas-failure") Console.WriteLine("ТЕСТОВЫЙ ОТКАЗ: SaveAs модели 1 будет вызван при папке с именем будущего RVT. Первая модель не будет сохранена; затем проверяется сохранение второй.");
    }
    else
        Console.WriteLine($"Модель: {source.Normalized}\nРежим: {mode}; Audit: {audit}; все рабочие наборы: {all}\nПапка результатов: {output}\\Revit_Batch_<время>\nСинхронизация с исходной моделью не выполняется.");
    if (ReadChoice("Начать обработку?\n[1] - Да\n[2] - Нет", "1", "2") == "2")
    { log.Write("cancelled", "confirmation"); Console.WriteLine("Отчёт: " + ReportExporter.Export(runDirectory)); return 0; }
    if (command is "--inspect-messages" or "--probe-dimension" or "--probe-coordination" or "--verify-saved-failures" or "--inspect-ui-default" or "--inspect-ui-selection" or "--inspect-workset-choice" or "--inspect-open-menu" or "--verify-batch-reopen" or "--verify-batch-content")
    {
        Installer.RequireCurrentBuild();
        if (!EnvironmentProbe.IsTarget(EnvironmentProbe.FindRevit(settings))) throw new InvalidOperationException("Сборка Revit изменилась после подтверждения; исследование отменено.");
    }
    savedFailures?.Validate();
    batchReopen?.Validate();
    verification?.Validate();
    var originalDirectory = runDirectory;
    runDirectory = CreateRunDirectory(output);
    var targetLogs = Path.Combine(runDirectory, "_logs");
    foreach (var file in Directory.EnumerateFiles(logs)) File.Copy(file, Path.Combine(targetLogs, Path.GetFileName(file)));
    logs = targetLogs;
    log = new EventWriter(logs, runId, "session-launcher");
    log.Write("confirmed", "launch", new { originalDirectory, runDirectory });
    var manifest = new SessionManifest { RunId = runId, RunDirectory = runDirectory, SourcePath = source.Normalized, Mode = mode, Audit = audit, OpenAllWorksets = all, DimensionRules=dimensionRules, CoordinationRules=coordinationRules, Operation = command=="--verify-batch-reopen" ? BatchReopenCheck.Operation : command=="--inspect-open-menu" ? UiOpenMenu.Operation : command=="--inspect-workset-choice" ? UiChoice.Operation : command=="--inspect-ui-selection" ? UiSelection.Operation : command=="--inspect-ui-default" ? UiDefault.Operation : command=="--verify-saved-failures" ? SavedFailures.Operation : command=="--probe-coordination" ? CoordinationResolution.Operation : command=="--probe-dimension" ? DimensionResolution.Operation : command == "--inspect-messages" ? MessageInspection.Operation : command == "--probe-saveas-failure" ? "probe-saveas-failure" : command == "--probe-save-failure" ? "probe-save-failure" : command == "--probe-sequence" ? "probe-sequence" : verification == null ? "probe" : "verify-detach", Verification = verification, SavedFailures = savedFailures, BatchReopen = batchReopen, SequenceSources = sequenceSources, SaveFailureModelIndex = command is "--probe-save-failure" or "--probe-saveas-failure" ? 1 : null };
    var manifestPath = Path.Combine(logs, "session-1.manifest.json");
    Contract.WriteJson(manifestPath, manifest);
    Contract.WriteJson(Path.Combine(logs, "run-plan.json"), new { runId, buildId = Contract.BuildId, sessionIndex = 1, source = source.Normalized, mode, audit, openAllWorksets = all, operation = manifest.Operation, sequenceSources, manifest.SaveFailureModelIndex, verification, savedFailures, batchReopen, runDirectory, initialDiagnosticDirectory = originalDirectory, manifest.DimensionRules, manifest.CoordinationRules });
    if (manifest.SaveFailureModelIndex != null) log.Write("testFaultInjectionEnabled", "testFaultInjection", new { manifest.SaveFailureModelIndex, mode = command == "--probe-saveas-failure" ? "directoryCollision" : "readOnlyLocalFile", automaticRetry = false });
    Contract.WriteJson(Path.Combine(originalDirectory, "_logs", "run-location.json"), new RunLocation(runId, runDirectory));
    var start = new ProcessStartInfo(exe!) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe!)! };
    start.ArgumentList.Add("/language"); start.ArgumentList.Add("RUS");
    start.Environment[Contract.ManifestVariable] = manifestPath;
    start.Environment[Contract.TokenVariable] = manifest.Token;
    log.Write("processStarting", "Process.Start", new { exe });
    using var revit = Process.Start(start) ?? throw new InvalidOperationException("Process.Start не вернул процесс.");
    var identity = new ProcessIdentity(revit.Id, new DateTimeOffset(revit.StartTime.ToUniversalTime()));
    Contract.WriteJson(Path.Combine(logs, "session-1.pid.json"), identity);
    log.Write("processStarted", "Process.Start", identity);
    Console.WriteLine($"[Сеанс 1] Revit запущен, PID {revit.Id}\nПапка задания: {runDirectory}\nЗакрытие Launcher оставляет этот Revit работающим. Для отчёта позже используйте Export-Diagnostics.cmd.");
    if (command == "--inspect-open-menu") Console.WriteLine("МЕНЮ: один щелчок Test_ALL → 3с → только маленькая стрелка ВНИЗ → 10с без выбора пунктов → один Esc → мышью «Отмена». При неожиданном окне — частичный TXT без повтора.");
    else if (command == "--inspect-workset-choice") Console.WriteLine("ОСМОТР: папка → один щелчок Test_ALL → 10 секунд → МЫШЬЮ «Отмена». При окне замены: Export-Diagnostics.cmd, затем «Отмена». ЗАМЕНУ НЕ ВЫБИРАТЬ.");
    else if (command == "--inspect-ui-selection") Console.WriteLine($"ДЕЙСТВИЕ: поле «Имя файла» → {savedFailures!.Models[0].OutputPath} → пять секунд → Tab → пять секунд → «Отмена».");
    else if (command == "--inspect-ui-default") Console.WriteLine($"ДЕЙСТВИЕ В REVIT: выберите файл {Path.GetFileName(savedFailures!.Models[0].OutputPath)}.\nПапка для перехода в окне «Открыть»: {savedFailures.RunDirectory}\nПоле рабочих наборов не меняйте; после выбора файла подождите три секунды и нажмите «Открыть».");
    var resultPath = Path.Combine(logs, "session-1.result.json");
    var clock = Stopwatch.StartNew();
    long printed = 0;
    var warned = false; var selectionHintShown = false;
    string? terminalType = null;
    while (!File.Exists(resultPath) && !revit.HasExited && terminalType == null)
    {
        var paths = new[] { Path.Combine(logs, "session-1.events.jsonl"), Path.Combine(Contract.LocalLogs, runId, "session-1.events.jsonl"), Path.Combine(Path.GetTempPath(), "RevitBatch", runId, "session-1.events.jsonl") };
        foreach (var e in paths.Where(File.Exists).SelectMany(p => EventReader.Read(p).Events).Where(e => e.RunId == runId && e.Sequence > printed).OrderBy(e => e.Sequence))
        {
            var modelLabel = e.Data.TryGetProperty("modelIndex", out var index) && index.ValueKind == JsonValueKind.Number
                ? command == "--verify-batch-reopen" ? $" модель {index}" : $" {index}/{(command is "--inspect-messages" or "--probe-dimension" or "--probe-coordination" ? 1 : 2)}" : "";
            Console.WriteLine($"[Сеанс 1]{modelLabel} {e.Stage}: {e.Type}"); printed = e.Sequence;
            if (e.Pid != revit.Id) log.Write("pidMismatch", "monitor", new { expected = revit.Id, reported = e.Pid });
            if (!selectionHintShown && command == "--inspect-workset-choice" && e.Pid == revit.Id && e.Type == "uiDefaultSample")
            {
                var sample = e.Data.Deserialize<UiDefaultSample>(Contract.Json);
                if (sample?.Complete == true && sample.FilePath == savedFailures!.Models[0].OutputPath)
                {
                    Console.WriteLine("Путь выбранного файла прочитан. Это ещё не проверка наборов. Ничего не подтверждайте; подождите десять секунд и МЫШЬЮ нажмите «Отмена» в окне «Открыть».");
                    selectionHintShown = true;
                }
            }
            if (command is not ("--verify-batch-reopen" or "--verify-saved-failures" or "--inspect-ui-default" or "--inspect-ui-selection" or "--inspect-workset-choice" or "--inspect-open-menu") && e.Type is ("probeCompleted" or "probeFailed" or "verificationCompleted" or "verificationFailed" or "sequenceCompleted" or "sequenceFailed" or "failedToStart")) terminalType = e.Type;
            // Inspection completion is published before its result file: wait for the file, or an explicit write failure.
            if ((command is "--verify-batch-reopen" or "--inspect-messages" or "--probe-dimension" or "--probe-coordination" or "--verify-saved-failures" or "--inspect-ui-default" or "--inspect-ui-selection" or "--inspect-workset-choice" or "--inspect-open-menu") && e.Type == "resultWriteFailed") terminalType = e.Type;
        }
        if (!warned && clock.Elapsed.TotalSeconds > settings.ReadinessWarningSeconds)
        { Console.WriteLine("Ожидание продолжается. Проверьте диалоги и запрос загрузки add-in в Revit. Процесс по таймеру не завершается."); warned = true; }
        await Task.Delay(1000);
    }
    if (!File.Exists(resultPath) && revit.HasExited) log.Write("processExited", "monitor", new { revit.ExitCode });
    else if (!File.Exists(resultPath)) log.Write("resultUnavailable", "monitor", new { terminalType });
    else log.Write("sessionFinished", "monitor", new { result = Contract.ReadJson<SessionResult>(resultPath) });
    if (sequenceSources.Length != 0)
    {
        var progressPath = Path.Combine(logs, "sequence-progress.json");
        try
        {
            var progress = Contract.ReadJson<ProbeQueueProgress>(progressPath);
            if (progress.RunId != runId) throw new InvalidDataException("RunId результатов очереди не совпадает.");
            foreach (var model in progress.Models)
            {
                var result = progress.Results.SingleOrDefault(r => r.Model.Index == model.Index);
                var status = result == null ? "Не обработана: результат не подтверждён" : result.Outcome == "savedVerified" ? "Готово: " + result.OutputPath : "Пропускается: " + result.Error?.Split('\n')[0].TrimEnd('\r');
                Console.WriteLine($"[Сеанс 1] {model.Index}/2 {model.SourcePath} — {status}");
            }
        }
        catch (Exception ex) { log.Write("queueSummaryUnavailable", "monitor", new { exception = ex.ToString() }); Console.WriteLine("Сводка очереди недоступна: " + ex.Message + " См. TXT."); }
    }
    if (command == "--probe-save-failure")
    {
        var checkPath = Path.Combine(logs, "save-failure-check.json");
        try
        {
            var check = Contract.ReadJson<SaveFailureCheck>(checkPath);
            Console.WriteLine(check.Passed ? "Проверка отказа Save подтверждена. Очередь остаётся неполной из-за первой модели; ExitCode 1 ожидаем." : "Проверка отказа Save не подтверждена: " + string.Join("; ", check.Issues));
        }
        catch (Exception ex) { log.Write("saveFailureCheckUnavailable", "monitor", new { exception = ex.ToString() }); Console.WriteLine("Итог проверки отказа Save отсутствует. Верните TXT; повторный запуск автоматически не выполняется."); }
    }
    if (command == "--probe-saveas-failure")
    {
        try
        {
            var check = Contract.ReadJson<SaveAsFailureCheck>(Path.Combine(logs, "saveas-failure-check.json"));
            Console.WriteLine(check.Passed ? "Проверка отказа SaveAs подтверждена. Первая модель открыта без сохранения, вторая сохранена; ExitCode 1 ожидаем из-за неполной очереди." : "Проверка отказа SaveAs не подтверждена: " + string.Join("; ", check.Issues));
        }
        catch (Exception ex) { log.Write("saveAsFailureCheckUnavailable", "monitor", new { exception = ex.ToString() }); Console.WriteLine("Итог проверки отказа SaveAs отсутствует. Верните TXT; повторный запуск автоматически не выполняется."); }
    }
    if (command is "--inspect-messages" or "--probe-dimension" or "--probe-coordination")
    {
        var check = MessageInspection.Review(runDirectory);
        log.Write("messageInspectionReviewed", "inspection", check);
        Console.WriteLine(command=="--probe-coordination"
            ? check.Passed ? "Обработка размеров и предупреждения координаций подтверждена событиями API. Модель не сохранена; верните TXT для проверки нативного журнала." : "Обработка сообщений не подтверждена полностью: "+string.Join("; ",check.Issues)
            : command=="--probe-dimension"
            ? check.Passed ? "Автоисправление размеров подтверждено событиями API. Модель не сохранена; верните TXT для проверки нативного журнала." : "Автоисправление не подтверждено полностью: "+string.Join("; ",check.Issues)
            : check.Passed
            ? $"Исследование завершено. Событий FailuresProcessing: {check.FailureMessages}; кандидатов из ТЗ: {check.ObservedCandidates.Length}. Автоматические исправления не проверялись. Модель не сохранена."
            : "Исследование подтверждено не полностью: " + string.Join("; ", check.Issues));
        Console.WriteLine("Отчёт: " + ReportExporter.Export(runDirectory));
        return check.Passed ? 0 : 1;
    }
    if (batchReopen != null)
    {
        var check = BatchReopenCheck.Review(runDirectory);
        Console.WriteLine(check.Passed ? $"Повторно открыто и проверено моделей: {check.ModelsChecked}. Сохранённый UI-режим не проверялся." : "Повторное открытие подтверждено не полностью: " + string.Join("; ", check.Issues));
        var verificationReport = ReportExporter.Export(runDirectory);
        Console.WriteLine("Отчёт проверки: " + verificationReport);
        try
        {
            var name = $"RevitBatch_Diagnostic_{batchReopen.RunId}.txt";
            var sourceReport = Path.Combine(batchReopen.RunDirectory, name);
            if (!File.Exists(sourceReport)) sourceReport = Path.Combine(Contract.LocalLogs, batchReopen.RunId, name);
            var combined = CampaignReports.CreateBatchHandoff(sourceReport, verificationReport, runDirectory, batchReopen, runId);
            Console.WriteLine("ЕДИНЫЙ ОТЧЁТ ДЛЯ ПЕРЕДАЧИ: " + combined);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or JsonException or InvalidOperationException or ArgumentException or KeyNotFoundException)
        {
            Console.WriteLine("Не удалось объединить отчёты: " + ex.Message + ". Сохраните оба отдельных TXT; данные не удалялись.");
            return 1;
        }
        return check.Passed ? 0 : 1;
    }
    if (savedFailures != null)
    {
        if (command is "--inspect-ui-selection" or "--inspect-workset-choice" or "--inspect-open-menu")
        {
            var selectionCheck = UiSelection.Review(runDirectory, command == "--inspect-workset-choice", command == "--inspect-open-menu");
            Console.WriteLine(command == "--inspect-open-menu" ? selectionCheck.Passed ? "Меню собственного окна осмотрено. Это не проверка сохранённого значения рабочих наборов; верните TXT." : "Осмотр меню неполный: " + string.Join("; ", selectionCheck.Issues) : selectionCheck.Passed ? selectionCheck.ProposedAllObserved ? "Предложенный вариант «Все» подтверждён снимками; верните TXT для нативного разбора." : "Осмотр выбранного пути без открытия завершён. Значение наборов по умолчанию не подтверждено; верните TXT." : "Осмотр неполный: " + string.Join("; ", selectionCheck.Issues));
            Console.WriteLine("Отчёт: " + ReportExporter.Export(runDirectory));
            return selectionCheck.Passed ? 0 : 1;
        }
        if (command == "--inspect-ui-default")
        {
            var observed = UiDefault.Review(runDirectory);
            Console.WriteLine(observed.Passed ? "Наблюдение UI и загрузки наборов завершено. Верните TXT для сверки нативного журнала; модель остаётся открытой." : "Наблюдение UI не подтверждено полностью: " + string.Join("; ", observed.Issues));
            Console.WriteLine("Отчёт: " + ReportExporter.Export(runDirectory));
            return observed.Passed ? 0 : 1;
        }
        var check = SavedFailures.Review(runDirectory);
        Console.WriteLine(check.Passed ? "Повторное открытие подтверждено: элементы и рабочие наборы проверены, байты RVT не изменились. Верните один TXT." : "Повторное открытие подтверждено не полностью: " + string.Join("; ", check.Issues));
        Console.WriteLine("Отчёт: " + ReportExporter.Export(runDirectory));
        return check.Passed ? 0 : 1;
    }
    if (command == "--verify-batch-content" && verification?.Batch != null)
    {
        var check = BatchContentReview.Review(runDirectory);
        Console.WriteLine(check.Passed ? "Сравнение элементов и рабочих наборов подтверждено; верните TXT." : "Сравнение подтверждено не полностью: " + string.Join("; ", check.Issues));
        var verificationReport = ReportExporter.Export(runDirectory);
        Console.WriteLine("Отчёт проверки: " + verificationReport);
        try
        {
            var name = $"RevitBatch_Diagnostic_{verification.RunId}.txt";
            var sourceReport = Path.Combine(verification.RunDirectory, name);
            if (!File.Exists(sourceReport)) sourceReport = Path.Combine(Contract.LocalLogs, verification.RunId, name);
            var combined = CampaignReports.CreateBatchContentHandoff(sourceReport, verificationReport, runDirectory, verification, runId);
            Console.WriteLine("ЕДИНЫЙ ОТЧЁТ ДЛЯ ПЕРЕДАЧИ: " + combined);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or JsonException or InvalidOperationException or ArgumentException or KeyNotFoundException)
        {
            Console.WriteLine("Не удалось объединить отчёты: " + ex.Message + ". Сохраните оба отдельных TXT.");
            return 1;
        }
        return check.Passed ? 0 : 1;
    }
    Console.WriteLine("Отчёт: " + ReportExporter.Export(runDirectory));
    return terminalType is "probeCompleted" or "verificationCompleted" or "sequenceCompleted" || File.Exists(resultPath) && Contract.ReadJson<SessionResult>(resultPath).Outcome is "savedVerified" or "contentVerified" or "sequenceVerified" ? 0 : 1;
}
catch (Exception ex)
{
    log?.Write("launcherFailed", "launcher", new { exception = ex.ToString() });
    Console.Error.WriteLine(ex);
    if (runDirectory != null)
    {
        try { Console.WriteLine("Отчёт: " + ReportExporter.Export(runDirectory)); }
        catch (Exception reportError) { Console.Error.WriteLine("Не удалось собрать отчёт: " + reportError + "\nПапка задания: " + runDirectory); }
    }
    return 1;
}

static string Read(string prompt, string? defaultValue = null)
{
    Console.WriteLine(prompt);
    while (true)
    {
        var text = Console.ReadLine() ?? throw new OperationCanceledException("Ввод закрыт пользователем.");
        if (string.IsNullOrWhiteSpace(text) && defaultValue != null) return defaultValue;
        if (!string.IsNullOrWhiteSpace(text)) return text.Trim();
    }
}
static string ReadChoice(string prompt, params string[] choices)
{
    while (true)
    {
        var input = Read(prompt);
        if (choices.Contains(input)) return input;
        Console.WriteLine("Неверный вариант. Введите один из указанных номеров.");
    }
}
static string Unquote(string value) => value.Trim().Trim('"');
static RsnPath ReadRsn(string prompt, string defaultValue)
{
    while (true)
    {
        var value = Read($"{prompt} (Enter: {defaultValue}):", defaultValue);
        try { return RsnPath.Parse(value); }
        catch (FormatException ex) { Console.WriteLine("Путь модели не принят: " + ex.Message + " Повторите ввод."); }
    }
}
static VerificationTarget ReadVerificationTarget(string? supplied)
{
    if (supplied != null) return VerificationTarget.Load(Unquote(supplied));
    var latest = VerificationTarget.FindLatest(Contract.LocalLogs);
    if (latest != null) Console.WriteLine("Последний успешный отсоединённый результат: " + latest.OutputPath);
    while (true)
    {
        var folder = Read(latest == null ? "Перетащите папку результата Revit_Batch_<время> сюда и нажмите Enter:" : $"Папка исходного Probe (Enter: {latest.RunDirectory}):", latest?.RunDirectory);
        try { return VerificationTarget.Load(Unquote(folder)); }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or KeyNotFoundException or ArgumentException or FormatException)
        { Console.WriteLine("Папка проверки не принята: " + ex.Message + " Повторите ввод."); }
    }
}
static string CreateRunDirectory(string root)
{
    var name = "Revit_Batch_" + DateTime.Now.ToString("yyyy.MM.dd.HH.mm.ss", System.Globalization.CultureInfo.InvariantCulture);
    for (var suffix = 1; ; suffix++)
    {
        var directory = Path.Combine(root, name + (suffix == 1 ? "" : "_" + suffix.ToString("D2")));
        if (Directory.Exists(directory)) continue;
        Directory.CreateDirectory(Path.Combine(directory, "_logs"));
        try { using var claim = new FileStream(Path.Combine(directory, "_logs", "run.claim"), FileMode.CreateNew); return directory; }
        catch (IOException) when (File.Exists(Path.Combine(directory, "_logs", "run.claim"))) { }
    }
}

static SavedFailureTarget ReadSavedFailureTarget(string? supplied)
{
    if (supplied != null) return SavedFailureTarget.Load(Unquote(supplied));
    var latest = SavedFailureTarget.FindLatest(Contract.LocalLogs);
    Console.WriteLine("Папка результатов .27: папка с двумя RVT и подпапкой _logs. Это не папка новой программы.");
    if (latest != null) Console.WriteLine("Последнее подходящее задание (Enter): " + latest.RunDirectory);
    else Console.WriteLine(@"Для испытания 0483b37d обычно: C:\revittest\Revit_Batch_2026.11.01.02.02.52");
    while (true)
    {
        var folder = Read("Укажите папку результатов .27:", latest?.RunDirectory);
        try { return SavedFailureTarget.Load(Unquote(folder)); }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or JsonException or InvalidOperationException or ArgumentException or KeyNotFoundException or FormatException)
        { Console.WriteLine("Папка не принята: " + ex.Message + " Исправьте путь; Revit ещё не запущен."); }
    }
}
