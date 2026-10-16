using System.Diagnostics;
using System.Text;
using RevitBatch.Core;
using RevitBatch.Launcher;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.Unicode;
string? runDirectory = null;
EventWriter? log = null;
try
{
    var command = args.FirstOrDefault() ?? "--menu";
    if (command == "--menu")
    {
        Console.WriteLine($"Revit Batch — диагностический прототип {Contract.BuildId}");
        Console.WriteLine("[1] - Проверка среды без открытия моделей\n[2] - Проверка одной тестовой модели\n[3] - Собрать TXT по папке задания\n[4] - Установить add-in\n[5] - Удалить add-in\n[0] - Выход");
        command = ReadChoice("Выберите действие:", "0", "1", "2", "3", "4", "5") switch
        { "1" => "--diagnose", "2" => "--probe", "3" => "--export-report", "4" => "--install-addin", "5" => "--uninstall-addin", _ => "--exit" };
    }
    if (command == "--exit") return 0;
    if (command is "--install-addin" or "--uninstall-addin") { Installer.Change(command == "--uninstall-addin"); return 0; }
    if (command == "--export-report")
    {
        var path = args.Length > 1 ? args[1] : Read("Перетащите папку задания сюда и нажмите Enter:");
        if (!Directory.Exists(Unquote(path))) throw new DirectoryNotFoundException(path);
        Console.WriteLine("Отчёт: " + ReportExporter.Export(Unquote(path)));
        return 0;
    }
    if (command is not ("--diagnose" or "--probe")) throw new ArgumentException("Неизвестный режим. Используйте --diagnose, --probe, --export-report, --install-addin или --uninstall-addin.");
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
    await EnvironmentProbe.Collect(settings, logs, log);
    if (command == "--diagnose") { log.Write("diagnosisCompleted", "environment"); Console.WriteLine("Отчёт: " + ReportExporter.Export(runDirectory)); return 0; }
    if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("Проверка модели выполняется на Windows с Revit 2025.1.");
    var exe = EnvironmentProbe.FindRevit(settings);
    if (!EnvironmentProbe.IsTarget(exe)) throw new InvalidOperationException($"Требуется Revit 2025.1 (сборка 25.1.0.44); найдено: {(exe is null || !File.Exists(exe) ? "не установлен" : FileVersionInfo.GetVersionInfo(exe).FileVersion)}.");
    Console.WriteLine("Это проверка ОДНОЙ тестовой модели. Пакетная обработка ещё не реализована. Все диалоги Revit обрабатываются вручную.");
    var sourceText = Read($"Полный RSN-путь тестовой модели (Enter: {settings.TestModel}):", settings.TestModel);
    var source = RsnPath.Parse(sourceText);
    var mode = ReadChoice("Выберите вариант открытия файлов:\n[1] - Создать новый локальный\n[2] - Отсоединить от файла хранилища", "1", "2") == "1" ? "local" : "detach";
    var audit = ReadChoice("Выполнить проверку моделей?\n[1] - Нет\n[2] - Да", "1", "2") == "2";
    var all = ReadChoice("Выберите способ открытия рабочих наборов:\n[1] - Редактируемые\n[2] - Все", "1", "2") == "2";
    var output = Path.GetFullPath(Unquote(Read("Укажите существующую локальную папку для сохранения тестового результата:")));
    if (!Directory.Exists(output) || output.StartsWith("\\\\", StringComparison.Ordinal)) throw new IOException("Для прототипа нужна существующая локальная папка.");
    var probePath = Path.Combine(output, ".revitbatch-write-" + runId);
    using (File.Create(probePath)) { }
    File.Delete(probePath);
    var check = await RestProbe.CheckModel(settings, source, log);
    log.Write("precheck", "REST", new { source = source.Normalized, outcome = check });
    if (check == "missing") throw new InvalidOperationException("Модель отсутствует в успешно прочитанном списке Models сервера. Revit не запущен.");
    if (check == "unverified" && ReadChoice("Наличие модели не подтверждено REST.\n[1] - Продолжить без проверки\n[2] - Отмена", "1", "2") == "2")
    { log.Write("cancelled", "confirmation"); Console.WriteLine("Отчёт: " + ReportExporter.Export(runDirectory)); return 0; }
    Console.WriteLine($"Модель: {source.Normalized}\nРежим: {mode}; Audit: {audit}; все рабочие наборы: {all}\nПапка результатов: {output}\\Revit_Batch_<время>\nСинхронизация с исходной моделью не выполняется.");
    if (ReadChoice("Начать обработку?\n[1] - Да\n[2] - Нет", "1", "2") == "2")
    { log.Write("cancelled", "confirmation"); Console.WriteLine("Отчёт: " + ReportExporter.Export(runDirectory)); return 0; }
    var originalDirectory = runDirectory;
    runDirectory = CreateRunDirectory(output);
    var targetLogs = Path.Combine(runDirectory, "_logs");
    foreach (var file in Directory.EnumerateFiles(logs)) File.Copy(file, Path.Combine(targetLogs, Path.GetFileName(file)));
    logs = targetLogs;
    log = new EventWriter(logs, runId, "session-launcher");
    log.Write("confirmed", "launch", new { originalDirectory, runDirectory });
    var manifest = new SessionManifest { RunId = runId, RunDirectory = runDirectory, SourcePath = source.Normalized, Mode = mode, Audit = audit, OpenAllWorksets = all };
    var manifestPath = Path.Combine(logs, "session-1.manifest.json");
    Contract.WriteJson(manifestPath, manifest);
    Contract.WriteJson(Path.Combine(logs, "run-plan.json"), new { runId, buildId = Contract.BuildId, sessionIndex = 1, source = source.Normalized, mode, audit, openAllWorksets = all, runDirectory, initialDiagnosticDirectory = originalDirectory });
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
    var resultPath = Path.Combine(logs, "session-1.result.json");
    var clock = Stopwatch.StartNew();
    long printed = 0;
    var warned = false;
    string? terminalType = null;
    while (!File.Exists(resultPath) && !revit.HasExited && terminalType == null)
    {
        var paths = new[] { Path.Combine(logs, "session-1.events.jsonl"), Path.Combine(Contract.LocalLogs, runId, "session-1.events.jsonl"), Path.Combine(Path.GetTempPath(), "RevitBatch", runId, "session-1.events.jsonl") };
        foreach (var e in paths.Where(File.Exists).SelectMany(p => EventReader.Read(p).Events).Where(e => e.RunId == runId && e.Sequence > printed).OrderBy(e => e.Sequence))
        {
            Console.WriteLine($"[Сеанс 1] {e.Stage}: {e.Type}"); printed = e.Sequence;
            if (e.Pid != revit.Id) log.Write("pidMismatch", "monitor", new { expected = revit.Id, reported = e.Pid });
            if (e.Type is "probeCompleted" or "probeFailed" or "failedToStart") terminalType = e.Type;
        }
        if (!warned && clock.Elapsed.TotalSeconds > settings.ReadinessWarningSeconds)
        { Console.WriteLine("Ожидание продолжается. Проверьте диалоги и запрос загрузки add-in в Revit. Процесс по таймеру не завершается."); warned = true; }
        await Task.Delay(1000);
    }
    if (!File.Exists(resultPath) && revit.HasExited) log.Write("processExited", "monitor", new { revit.ExitCode });
    else if (!File.Exists(resultPath)) log.Write("resultUnavailable", "monitor", new { terminalType });
    else log.Write("sessionFinished", "monitor", new { result = Contract.ReadJson<SessionResult>(resultPath) });
    Console.WriteLine("Отчёт: " + ReportExporter.Export(runDirectory));
    return terminalType == "probeCompleted" || File.Exists(resultPath) && Contract.ReadJson<SessionResult>(resultPath).Outcome == "savedVerified" ? 0 : 1;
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
