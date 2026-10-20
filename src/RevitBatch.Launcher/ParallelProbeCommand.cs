using System.Diagnostics;
using RevitBatch.Core;

namespace RevitBatch.Launcher;

internal static class ParallelProbeCommand
{
    public static async Task<int> Run(TextReader input, TextWriter output, DateTimeOffset started, bool queued = false, bool threeProcesses = false, bool background = false)
    {
        threeProcesses |= background;
        queued |= threeProcesses;
        var count = threeProcesses ? 3 : 2;
        var operation = background ? BackgroundProbe.Operation : threeProcesses ? ParallelQueueProbe.ThreeOperation : queued ? ParallelQueueProbe.Operation : ParallelProbePlan.Operation;
        var id = Guid.NewGuid().ToString("N");
        var original = Path.Combine(Contract.LocalLogs, id);
        var directory = original;
        var logs = Path.Combine(directory, "_logs"); Directory.CreateDirectory(logs);
        var log = new EventWriter(logs, id, "parallel-launcher");
        void InitialPlan() => Contract.WriteJson(Path.Combine(logs, "run-plan.json"), new { runId = id, buildId = Contract.BuildId,
            operation, diagnosticOnly = true, runDirectory = directory, startedLocal = started });
        InitialPlan();
        var info = Path.Combine(AppContext.BaseDirectory, "build-info.json");
        if (File.Exists(info)) File.Copy(info, Path.Combine(logs, "build-info.json"));
        log.Write("launcherStarting", "startup", new { command = "--" + operation, bootLogPath = Environment.GetEnvironmentVariable("REVIT_BATCH_BOOT_LOG") });
        log.Write("parallelProbeStarting", "startup");
        output.WriteLine("Папка диагностического задания: " + directory);
        using var stop = new CancellationTokenSource();
        var confirmed = false;
        ConsoleCancelEventHandler cancel = (_, e) => { e.Cancel = Volatile.Read(ref confirmed); if (e.Cancel) stop.Cancel(); };
        Console.CancelKeyPress += cancel;
        try
        {
            var settings = Contract.ReadJson<Settings>(Path.Combine(AppContext.BaseDirectory, "settings.json"));
            if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("Параллельный Probe выполняется на Windows с Revit 2025.1.");
            var exe = EnvironmentProbe.FindRevit(settings);
            if (!EnvironmentProbe.IsTarget(exe)) throw new InvalidOperationException($"Требуется Revit 2025.1 (сборка 25.1.0.44); найдено: {(exe == null || !File.Exists(exe) ? "не установлен" : FileVersionInfo.GetVersionInfo(exe).FileVersion)}.");
            Installer.RequireCurrentBuild();
            if (settings.ReadinessWarningSeconds < 1) throw new InvalidDataException("readinessWarningSeconds должен быть положительным числом.");
            BatchOutputPlanner.ValidateLimits(settings.MaxResultPathLength, settings.SessionWarningThreshold);
            Contract.WriteJson(Path.Combine(logs, "settings.snapshot.json"), settings);
            await EnvironmentProbe.Collect(settings, logs, log);
            output.WriteLine((background ? "Фоновый опыт: три новых Revit, пауза десять минут между двумя моделями каждого сеанса." : threeProcesses ? "Три параллельные очереди: три новых Revit, по две тестовые модели в каждом." : queued ? "Параллельные очереди: два новых Revit, по две тестовые модели в каждом." : "Двухпроцессный Probe: два новых Revit, по одной известной тестовой модели в каждом.") + "\nРежим: новый локальный; Audit: Нет; рабочие наборы: Редактируемые. Все диалоги обрабатываются вручную.\nСохранённые модели и все запущенные Revit остаются открытыми. Это ещё не полный пакетный режим.");
            if (background) output.WriteLine("После сохранения первой модели во всех трёх сеансах сверните окна Revit и Launcher (Win+D), подождите 11 минут и вернитесь. Во время паузы Revit проверяет документы каждые 30 с; ресурсы записываются каждые 10 с. Затем ответьте на сообщения оставшихся моделей. Не закрывайте окна.");
            var sources = Enumerable.Range(1, count).SelectMany(i => queued ? ParallelQueueProbe.Sources(i) : [ParallelProbePlan.Source(i)]).Select(RsnPath.Parse).ToArray();
            var root = OutputFolderPrompt.Read(input, output, log, validate: p =>
            {
                var candidate = ParallelRunDirectory.Candidate(p, started);
                var errors = sources.Select(s => BatchOutputPlanner.Measure(candidate, s.OutputName("local", Environment.UserName)))
                    .Where(e => e.ResultLength > 220 || e.BackupDirectoryLength > 247 || e.BackupFileLength > settings.MaxResultPathLength).ToArray();
                return errors.Length == 0 ? null : "Путь слишком длинный для диагностического Probe с резервными копиями. Выберите более короткую папку.";
            });
            var checks = await RestProbe.CheckModels(settings, sources, log);
            if (queued) foreach (var check in checks) log.Write("parallelQueueSourceChecked", "precheck", new { sourcePath = check.Key, outcome = check.Value });
            if (checks.Any(p => p.Value == "missing")) throw new InvalidDataException("Тестовая модель отсутствует в ответе сервера. Revit не запущен. " + string.Join("; ", checks.Where(p => p.Value == "missing").Select(p => p.Key)));
            if (checks.Any(p => p.Value == "unverified") && Choice("Наличие тестовых моделей не подтверждено REST.\n[1] - Продолжить без проверки\n[2] - Отмена") == "2")
                throw new OperationCanceledException("Проверка наличия не принята.");
            for (var i = 0; i < sources.Length; i++) output.WriteLine($"[Сеанс {(queued ? i / 2 + 1 : i + 1)}]{(queued ? $" {i % 2 + 1}/2" : "")} {sources[i].Normalized} -> {sources[i].FileName[..^4]}_<пользователь Revit>.rvt");
            output.WriteLine($"Папка результатов (предварительно): {ParallelRunDirectory.Candidate(root, started)}\nСледующий сеанс запускается после готовности предыдущего или через {settings.ReadinessWarningSeconds} с, с интервалом не менее 3 с.\nЗакрытие Launcher оставляет запущенные Revit работающими; ещё не запущенные сеансы не запускаются.");
            if (Choice("Начать обработку?\n[1] - Да\n[2] - Нет") == "2") throw new OperationCanceledException("Запуск отменён до создания папки результатов.");
            Volatile.Write(ref confirmed, true);
            stop.Token.ThrowIfCancellationRequested();
            directory = ParallelRunDirectory.Create(root, started);
            var destination = Path.Combine(directory, "_logs");
            foreach (var file in Directory.EnumerateFiles(logs)) File.Copy(file, Path.Combine(destination, Path.GetFileName(file)));
            logs = destination; InitialPlan();
            Contract.WriteJson(Path.Combine(original, "_logs", "run-location.json"), new RunLocation(id, directory));
            var plan = ParallelProbePlan.Create(id, directory, queued, threeProcesses, background);
            Contract.WriteJson(Path.Combine(logs, "parallel-plan.json"), plan);
            var manifests = Enumerable.Range(1, count).Select(plan.Manifest).ToArray();
            foreach (var m in manifests) Contract.WriteJson(Path.Combine(logs, m.SessionName + ".manifest.json"), m);
            log = new EventWriter(logs, id, "parallel-monitor");
            log.Write("parallelPlanCommitted", "startup", new { plan, readinessSeconds = settings.ReadinessWarningSeconds });
            output.WriteLine("Папка задания: " + directory);
            var review = await ParallelProbeRunner.Run(plan, manifests, exe!, settings.ReadinessWarningSeconds, log, output, stop.Token);
            foreach (var session in review.Sessions)
            {
                foreach (var model in session.Models)
                    output.WriteLine($"[Сеанс {session.SessionIndex}] {model.Model.Index}/2 {model.Model.SourcePath} — {(model.Outcome == "savedVerified" ? "Готово: " + model.OutputPath : "Пропускается: " + model.Error)}");
                output.WriteLine($"[Сеанс {session.SessionIndex}] {(session.Passed ? queued ? "Очередь завершена; обе модели открыты." : "Готово: " + session.OutputPath : "Не подтверждён: " + string.Join("; ", session.Issues))}");
            }
            output.WriteLine(review.Passed ? background ? "Фоновый опыт подтверждён: пауза не менее десяти минут и продолжение очередей. Все шесть моделей остаются открытыми." : threeProcesses ? "Три параллельные очереди завершены. Все шесть моделей остаются открытыми." : queued ? "Обе параллельные очереди завершены. Все четыре модели остаются открытыми." : "Двухпроцессный диагностический опыт подтверждён. Оба Revit остаются открытыми." : "Параллельный опыт подтверждён не полностью. Запущенные Revit не закрываются; причины сохранены в TXT.");
            output.WriteLine("Отчёт: " + ReportExporter.Export(directory));
            return review.Passed ? 0 : 1;
        }
        catch (OperationCanceledException ex) { log.Write("parallelProbeCancelled", "startup", new { reason = ex.Message }); output.WriteLine("Запуск/наблюдение отменены: " + ex.Message); }
        catch (Exception ex) { log.Write("parallelProbeFailed", "startup", new { exception = ex.ToString() }); output.WriteLine("Ошибка параллельного Probe: " + ex.Message); }
        finally { Console.CancelKeyPress -= cancel; }
        output.WriteLine("Отчёт: " + ReportExporter.Export(directory));
        return 1;

        string Choice(string prompt)
        {
            output.WriteLine(prompt);
            while (true)
            {
                stop.Token.ThrowIfCancellationRequested();
                var line = input.ReadLine() ?? throw new OperationCanceledException("Ввод закрыт пользователем.");
                if (line is "1" or "2") return line;
                output.WriteLine("Введите 1 или 2.");
            }
        }
    }
}
