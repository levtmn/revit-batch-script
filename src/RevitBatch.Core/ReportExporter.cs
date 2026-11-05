using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace RevitBatch.Core;

public static class ReportExporter
{
    public static string Export(string runDirectory, bool preserveExisting = false)
    {
        runDirectory = Path.GetFullPath(runDirectory);
        var requestedDirectory = runDirectory;
        List<string> issues = [];
        var logs = Directory.Exists(Path.Combine(runDirectory, "_logs")) ? Path.Combine(runDirectory, "_logs") : runDirectory;
        var planPath = Path.Combine(logs, "run-plan.json");
        var plan = "{}";
        string? planError = null;
        try { if (File.Exists(planPath)) plan = ReadShared(planPath); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { planError = "План недоступен: " + ex.Message; }
        string? runId = null;
        try { runId = JsonNode.Parse(plan)?["runId"]?.GetValue<string>(); } catch (Exception ex) when (ex is JsonException or InvalidOperationException) { }
        var locationPath = Path.Combine(logs, "run-location.json");
        if (File.Exists(locationPath))
        {
            try
            {
                var location = Contract.ReadJson<RunLocation>(locationPath);
                if (runId == null || !Guid.TryParseExact(runId, "N", out _) || location.RunId != runId) throw new InvalidDataException("RunId указателя не совпадает с исходным планом.");
                var relocatedDirectory = Path.GetFullPath(location.RunDirectory);
                var targetLogs = Path.Combine(relocatedDirectory, "_logs");
                var targetPlan = ReadShared(Path.Combine(targetLogs, "run-plan.json"));
                if (JsonNode.Parse(targetPlan)?["runId"]?.GetValue<string>() != runId) throw new InvalidDataException("RunId конечной папки не совпадает с исходным планом.");
                runDirectory = relocatedDirectory;
                logs = targetLogs;
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or JsonException or InvalidOperationException or ArgumentException)
            { issues.Add("Не удалось прочитать указатель конечной папки run-location.json или получить данные по нему. Этот отчёт может быть неполным: " + ex.Message); }
        }
        var dirs = new List<string> { logs };
        if (runId is not null && Guid.TryParseExact(runId, "N", out _))
        {
            dirs.Add(Path.Combine(Contract.LocalLogs, runId));
            dirs.Add(Path.Combine(Path.GetTempPath(), "RevitBatch", runId));
        }
        List<DiagnosticEvent> all = [];
        if (planError != null) issues.Add(planError);
        var evidence = new StringBuilder();
        foreach (var dir in dirs.Distinct(StringComparer.OrdinalIgnoreCase).Where(Directory.Exists))
        {
            string[] paths;
            try { paths = Directory.GetFiles(dir, "*.events.jsonl"); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { issues.Add(dir + ": " + ex.Message); continue; }
            foreach (var path in paths.Order())
            {
                try
                {
                    var result = EventReader.Read(path);
                    issues.AddRange(result.Issues);
                    all.AddRange(result.Events);
                    evidence.AppendLine($"\n=== {path} ===");
                    foreach (var e in result.Events) evidence.AppendLine(Redact(JsonSerializer.Serialize(e, Contract.Json), false));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { issues.Add(path + ": " + ex); }
            }
        }
        var events = all.DistinctBy(e => (e.RunId, e.Source, e.Pid, e.Sequence)).OrderBy(e => e.TimestampUtc).ThenBy(e => e.Sequence).ToList();
        if (runId is not null && events.Any(e => e.RunId != runId)) issues.Add("Обнаружены события чужого RunId; они не учитываются в итоге.");
        events = events.Where(e => runId == null || e.RunId == runId).ToList();
        if (events.Select(e => e.BuildId).Distinct().Count() > 1) issues.Add("События содержат несколько BuildId. Проверьте версии Launcher и установленного add-in.");
        foreach (var stream in events.GroupBy(e => (e.Source, e.Pid)))
        {
            var sequences = stream.Select(e => e.Sequence).Order().ToArray();
            if (sequences.Length > 0 && (sequences[0] != 1 || sequences.Zip(sequences.Skip(1)).Any(p => p.Second != p.First + 1))) issues.Add($"Пробел в последовательности: {stream.Key}.");
        }
        var parallel = File.Exists(Path.Combine(logs, "parallel-plan.json")) ? ParallelProbeReview.Evaluate(runDirectory) : null;
        var inspection = events.Any(e => e.Type == "launcherStarting" && e.Data.TryGetProperty("command", out var c) && c.GetString() is "--inspect-messages" or "--probe-dimension" or "--probe-coordination")
            ? MessageInspection.Review(runDirectory) : null;
        var dimension=events.Any(e=>e.Type=="launcherStarting" && e.Data.TryGetProperty("command",out var c) && c.GetString()=="--probe-dimension");
        var coordination=events.Any(e=>e.Type=="launcherStarting" && e.Data.TryGetProperty("command",out var c) && c.GetString()=="--probe-coordination");
        var menuInspection = events.Any(e => e.Type == "launcherStarting" && e.Data.TryGetProperty("command", out var c) && c.GetString() == "--inspect-open-menu");
        var selectionReview = events.Any(e => e.Type == "launcherStarting" && e.Data.TryGetProperty("command", out var c) && c.GetString() is "--inspect-ui-selection" or "--inspect-workset-choice" or "--inspect-open-menu") ? UiSelection.Review(runDirectory, events.Any(e => e.Type == "launcherStarting" && e.Data.TryGetProperty("command", out var c) && c.GetString() == "--inspect-workset-choice"), menuInspection) : null;
        var uiReview = events.Any(e => e.Type == "launcherStarting" && e.Data.TryGetProperty("command", out var c) && c.GetString() == "--inspect-ui-default") ? UiDefault.Review(runDirectory) : null;
        var savedReview = events.Any(e => e.Type == "launcherStarting" && e.Data.TryGetProperty("command", out var c) && c.GetString() == "--verify-saved-failures") ? SavedFailures.Review(runDirectory) : null;
        var batchContentReview = events.Any(e => e.Type == "launcherStarting" && e.Data.TryGetProperty("command", out var c) && c.GetString() == "--verify-batch-content") ? BatchContentReview.Review(runDirectory) : null;
        var batchReopenReview = events.Any(e => e.Type == "launcherStarting" && e.Data.TryGetProperty("command", out var c) && c.GetString() == "--verify-batch-reopen") ? BatchReopenCheck.Review(runDirectory) : null;
        var b = new StringBuilder();
        b.AppendLine("Revit Batch — диагностический отчёт прототипа 0.1.0");
        b.AppendLine($"Формат: {Contract.SchemaVersion}; экспортёр: {Contract.BuildId}; время UTC: {DateTimeOffset.UtcNow:O}");
        b.AppendLine($"Папка задания: {runDirectory}");
        if (requestedDirectory != runDirectory) b.AppendLine($"Исходная папка диагностики: {requestedDirectory}; конечная папка найдена по run-location.json с проверкой RunId.");
        b.AppendLine("Это диагностический снимок, а не протокол приёмки П01–П19.");
        b.AppendLine("\n=== ИТОГ ===");
        b.AppendLine(batchContentReview != null ? batchContentReview.Passed ? "Содержимое проверяемой модели совпало с текущим серверным источником по учтённым элементам; геометрия и UI-режим не проверены." : "Сравнение содержимого подтверждено не полностью; смотрите независимую проверку и события." : batchReopenReview != null ? batchReopenReview.Passed ? "Фоновое повторное открытие и выбранное состояние наборов подтверждены событиями; сохранённый UI-режим и геометрия не проверены." : "Повторное открытие пакета подтверждено не полностью; смотрите проверку и события." : selectionReview != null ? menuInspection ? selectionReview.Passed ? "Меню собственного окна осмотрено без открытия модели. Значение наборов по умолчанию не подтверждено; требуется нативный разбор." : "Осмотр меню неполный; смотрите снимки и события." : selectionReview.Passed ? selectionReview.ProposedAllObserved ? "Предложенный вариант «Все» подтверждён связанными снимками. Это не полная приёмка; нативный журнал требует разбора." : "Осмотр выбранного пути без открытия завершён. Предложенное значение рабочих наборов не подтверждено; нативный журнал требует анализа." : "Осмотр выбора без открытия подтверждён не полностью; смотрите события." : uiReview != null ? uiReview.Passed ? "Наблюдение интерфейса и загрузки всех наборов подтверждено. Документ оставлен открытым; нативный журнал требует отдельного анализа. Прямого чтения сохранённого параметра нет." : "Наблюдение интерфейса подтверждено не полностью; смотрите снимки и события." : savedReview != null ? savedReview.Passed ? "Повторное открытие результатов подтверждено: элементы, рабочие наборы и неизменность RVT. Это не полная приёмка." : "Повторное открытие подтверждено не полностью; смотрите отдельную проверку и события." : coordination ? inspection?.Passed==true ? "Размеры и предупреждение координаций обработаны по событиям API; элементы связи сохранены, модель не сохранена. Нативный журнал требует отдельного анализа; это не полная приёмка." : "Автоматическая обработка координаций не подтверждена полностью; см. проверку и события." : dimension ? inspection?.Passed==true ? "Автоисправление размеров подтверждено событиями API; модель не сохранена. Нативный журнал требует отдельного анализа; это не полная приёмка." : "Автоисправление размеров не подтверждено полностью; см. проверку и события." : inspection != null ? inspection.Passed ? $"Исследование без сохранения подтверждено. Сообщений FailuresProcessing: {inspection.FailureMessages}; кандидатов из ТЗ: {inspection.ObservedCandidates.Length}. Автоматическое исправление не проверялось." : "Исследование сообщений не подтверждено полностью; см. отдельную проверку и события."
            : parallel == null ? Describe(events) : parallel.Passed
            ? parallel.ParallelRules?.Passed == true ? "Два сообщения о недоступных связях обработаны в собственных сеансах после общей диагностической паузы. Оба результата сохранены; это не полная приёмка." : parallel.RuleRemoval?.Passed == true ? "Опыт удаления правила подтверждён: ручное ожидание первого сеанса, работа второго и оба сохранения. Это не полная приёмка." : parallel.Batch ? "Обработка списка подтверждена: результаты всех сеансов сохранены, модели остаются открытыми. Это не полная приёмка." : parallel.Background ? "Фоновый опыт подтверждён: паузы не менее десяти минут, отклики API и продолжение трёх очередей. Все шесть моделей открыты. Это не полная приёмка." : parallel.SessionCount == 3 ? "Три параллельные очереди по две модели подтверждены. Все шесть документов остаются открытыми. Это не полная приёмка." : parallel.Queued ? "Две параллельные очереди по две модели подтверждены. Все четыре документа остаются открытыми. Это не полная приёмка." : "Двухпроцессный Probe подтверждён по двум привязкам, моделям и наблюдениям Launcher. Это не полная пакетная приёмка."
            : parallel.Batch ? "Обработка списка подтверждена не полностью. Смотрите результаты каждого сеанса; запущенные Revit не закрываются." : "Параллельный Probe подтверждён не полностью. Смотрите отдельную проверку каждого сеанса; запущенные Revit не закрываются.");
        if (parallel != null) b.AppendLine($"\n=== ПРОВЕРКА СЕАНСОВ ({parallel.SessionCount}) ===\n" + Redact(JsonSerializer.Serialize(parallel, Contract.Json)));
        if (parallel?.Batch == true)
        {
            try
            {
                var summary = BatchOutcomeSummary.Create(ParallelProbePlan.Load(runDirectory), parallel);
                b.AppendLine("\n=== ИТОГИ МОДЕЛЕЙ ПАКЕТА ===\n" + Redact(JsonSerializer.Serialize(summary, Contract.Json)));
                b.AppendLine("Неподтверждённые модели не обязательно пропущены. ReportedOutcome и ReportedError — предварительная запись контрольной точки, а не независимое подтверждение; подробности в событиях.");
                if (summary.Sessions.Any(s => s.InterruptedApi != null)) b.AppendLine("InterruptedApi: запуск операции записан, возврат не записан; это не доказывает отсутствие или неизменность файла.");
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or JsonException or InvalidOperationException or ArgumentException or KeyNotFoundException or FormatException)
            { b.AppendLine("\n=== ИТОГИ МОДЕЛЕЙ ПАКЕТА ===\nСводка недоступна: план задания не подтверждён. " + Redact(ex.Message)); }
        }
        if (parallel?.Batch == true)
        {
            var resources = BatchResourceReview.Review(runDirectory);
            b.AppendLine("\n=== РЕСУРСЫ ПАКЕТНОГО ЗАДАНИЯ ===\n" + Redact(JsonSerializer.Serialize(resources, Contract.Json)));
            b.AppendLine("Пиковая память — максимум рабочего набора отдельного процесса по данным ОС, а не общий одновременный пик компьютера; длительность включает запуск и ожидание.");
        }
        if (parallel != null && parallel.Queued && parallel.SessionCount >= 2)
        {
            var apiOverlap = ParallelApiOverlap.Evaluate(runDirectory);
            b.AppendLine("\n=== ПЕРЕСЕЧЕНИЕ ИНТЕРВАЛОВ API ===\n" + Redact(JsonSerializer.Serialize(apiOverlap, Contract.Json)));
            b.AppendLine("Интервал — время по часам компьютера между началом и возвратом API, включая ожидание диалогов; он не доказывает одновременное выполнение кода или показ окон.");
        }
        if (batchContentReview != null) b.AppendLine("\n=== СРАВНЕНИЕ СОДЕРЖИМОГО ПАКЕТА ===\n" + Redact(JsonSerializer.Serialize(batchContentReview, Contract.Json)));
        if (inspection != null) b.AppendLine("\n=== ПРОВЕРКА ИССЛЕДОВАНИЯ СООБЩЕНИЙ ===\n" + Redact(JsonSerializer.Serialize(inspection, Contract.Json)));
        if (selectionReview != null)
        {
            b.AppendLine((menuInspection ? "\n=== ОСМОТР МЕНЮ ОТКРЫТИЯ ===\n" : "\n=== ОСМОТР ВЫБОРА БЕЗ ОТКРЫТИЯ ===\n") + JsonSerializer.Serialize(selectionReview, Contract.Json));
            b.AppendLine(selectionReview.SourceHashCompared ? selectionReview.SourceHashUnchanged
                ? "Записанные размер и SHA-256 исходного RVT до/после совпадают." : "Записанные размер или SHA-256 исходного RVT до/после различаются."
                : "Сравнение размера и SHA-256 исходного RVT не подтверждено.");
            b.AppendLine(selectionReview.AfterHashPhaseValid ? "Порядок завершающего хеша после отмены подтверждён." : "Порядок завершающего хеша после отмены не подтверждён; это не означает различие хешей.");
            if (menuInspection) b.AppendLine($"Связанных снимков меню: {selectionReview.BoundMenuSamples}; PNG: {selectionReview.BoundMenuImages}. Пункты/отметки — диагностические данные, а не подтверждение сохранённого значения наборов.");
            if (menuInspection) b.AppendLine($"Снимков с отмеченным «Все» и тремя снятыми флажками: {selectionReview.CentralOpenReadySamples}. Это осмотр, команда открытия не выполнялась.");
            if (selectionReview.MenuProposal is { } proposal)
            {
                b.AppendLine("\n=== ПРОВЕРКА ОТМЕТКИ ВСЕ В МЕНЮ ===\n" + JsonSerializer.Serialize(proposal, Contract.Json));
                b.AppendLine(proposal.VisibleAllObserved
                    ? "В двух связанных снимках показанного меню отмечено «Все». Сохранённое значение и применение при открытии не проверены."
                    : "Отметка «Все» не подтверждена полностью; смотрите причины. Повторный запуск автоматически не требуется.");
            }
            if (selectionReview.BoundDialogImages > 0) b.AppendLine($"Снимков собственного окна с подтверждённым выбранным файлом: {selectionReview.BoundDialogImages}. PNG встроены в события TXT; изображение не подтверждает режим наборов автоматически.");
        }
        if (uiReview != null) b.AppendLine("\n=== НАБЛЮДЕНИЕ UI РАБОЧИХ НАБОРОВ ===\n" + JsonSerializer.Serialize(uiReview, Contract.Json));
        if (savedReview != null) b.AppendLine("\n=== ПОВТОРНОЕ ОТКРЫТИЕ РЕЗУЛЬТАТОВ ===\n" + JsonSerializer.Serialize(savedReview, Contract.Json));
        if (batchReopenReview != null) b.AppendLine("\n=== ПОВТОРНОЕ ОТКРЫТИЕ ПАКЕТА ===\n" + JsonSerializer.Serialize(batchReopenReview, Contract.Json));
        var lastCall = events.LastOrDefault(e => e.Type == "apiStarting");
        if (lastCall != null) b.AppendLine($"Последний начатый API-вызов: {lastCall.Stage}, {lastCall.TimestampUtc:O}");
        var ready = events.LastOrDefault(e => e.Type == "ready");
        if (ready == null && events.Any(e => e.Type is "processStarting" or "processStarted" or "bootstrapValidated" or "failedToStart")) b.AppendLine("Нет подтверждения ready от add-in. Это не доказывает, что процесс не запущен.");
        var pidPath = Path.Combine(logs, "session-1.pid.json");
        if (parallel == null && File.Exists(pidPath))
        {
            try
            {
                var pid = Contract.ReadJson<ProcessIdentity>(pidPath);
                using var process = Process.GetProcessById(pid.Pid);
                var actual = new DateTimeOffset(process.StartTime.ToUniversalTime());
                b.AppendLine(Math.Abs((actual - pid.StartedUtc).TotalSeconds) < 1
                    ? $"Процесс PID {pid.Pid} существует; память сейчас: {process.WorkingSet64} байт. Отсутствие событий не доказывает зависание."
                    : $"PID {pid.Pid} занят другим процессом (время старта отличается).");
            }
            catch (ArgumentException) { b.AppendLine("Записанный процесс Revit сейчас отсутствует."); }
            catch (Exception ex) { issues.Add("Не удалось проверить процесс: " + ex.Message); }
        }
        if (events.Any(e=>e.Type=="launcherStarting" && e.Data.TryGetProperty("command",out var c) && c.GetString() is "--batch-failures" or "--batch-save-fault"))
        {
            b.AppendLine("\n=== ПРАВИЛА ОШИБОК СПИСКА ===");
            b.AppendLine(JsonSerializer.Serialize(new {passed=parallel?.Passed??false,
                actualFailureRecords=events.Count(e=>e.Type=="messageInspectionFailure"),
                acceptedDimensionActions=events.Count(e=>e.Type=="dimensionActionResult" && e.Data.TryGetProperty("accepted",out var a) && a.GetBoolean()),
                acceptedCoordinationActions=events.Count(e=>e.Type=="coordinationActionResult" && e.Data.TryGetProperty("accepted",out var a) && a.GetBoolean()),
                note="Итог пересчитан по очередям, снимкам и фазам. Ноль сообщений не подтверждает реальные правила; нативный журнал и сохранность после повторного открытия требуют отдельного разбора."},Contract.Json));
        }
        b.AppendLine("\n=== ПОЛНОТА ДАННЫХ ===");
        if (events.Count == 0) issues.Add("Нет читаемых событий.");
        b.AppendLine(issues.Count == 0 ? "Повреждения читаемых событий не обнаружены. Отсутствующие события восстановить невозможно." : string.Join('\n', issues));
        foreach (var name in new[] { "run-plan.json", "run-location.json", "environment.json", "settings.snapshot.json", "build-info.json", "list-validation.json", "list-server-check.json", "preview-plan.json", "run-preparation.json", "dialog-rules.snapshot.json", "dimension-rule.snapshot.json", "coordination-rule.snapshot.json", "rule-removal-source.json", ParallelRuleProbe.MarkerFile, ParallelRuleProbe.ReleaseFile, "prepared-plan.json", "plan-summary.txt", "session-1.pid.json", "session-1.result.json", "sequence-progress.json", "save-failure-evidence.json", "save-failure-check.json", "saveas-failure-evidence.json", "saveas-failure-check.json", "verification-summary.json", "verification-controlled.json", "verification-source.json", "verification-output.json" }.Concat(parallel == null ? Array.Empty<string>() :
            new[] { "parallel-plan.json", "parallel-check.json" }
                .Concat(Enumerable.Range(1, parallel.SessionCount).SelectMany(i => new[] { "manifest", "pid", "claim", "result", "launch-failure", "sequence-progress" }.Select(suffix => $"session-{i}.{suffix}.json")))
                .Concat(parallel.Sessions.Where(s => s.Pid != null).Select(s => "bootstrap-rejection-" + s.Pid + ".json")))
                .Concat(inspection == null && savedReview == null && batchReopenReview == null && batchContentReview == null && uiReview == null && selectionReview == null ? Array.Empty<string>() : new[] { "session-1.manifest.json", "session-1.claim.json" }).Distinct())
        {
            var path = Path.Combine(logs, name);
            b.AppendLine($"\n=== {name} ===");
            try { b.AppendLine(File.Exists(path) ? (name == "plan-summary.txt" ? ReadShared(path) : Redact(ReadShared(path))) : "Файл отсутствует."); }
            catch (Exception ex) { b.AppendLine("Недоступен: " + ex); }
        }
        b.AppendLine("\n=== СОБЫТИЯ (JSONL) ===");
        b.Append(evidence);
        AppendOriginalProbe(b, logs, runDirectory);
        var boot = events.FirstOrDefault(e => e.Type is "launcherStarting" or "listValidationStarting");
        var bootPath = boot?.Data.TryGetProperty("bootLogPath", out var bootValue) == true && bootValue.ValueKind == JsonValueKind.String ? bootValue.GetString() : null;
        b.AppendLine("\n=== BOOT LOG ===");
        try { b.AppendLine(!string.IsNullOrEmpty(bootPath) && File.Exists(bootPath) ? ReadShared(bootPath) : "Не получен; запуск мог выполняться без Start.cmd."); }
        catch (Exception ex) { b.AppendLine("Недоступен: " + ex.Message); }
        if (parallel == null) AppendJournal(b, ready, "");
        else foreach (var session in parallel.Sessions) AppendJournal(b, session.Ready, $"СЕАНС {session.SessionIndex} ");
        var target = Path.Combine(runDirectory, $"RevitBatch_Diagnostic_{runId ?? "unknown"}.txt");
        try { target = WriteReport(target, b.ToString(), preserveExisting); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            var fallback = Path.Combine(Contract.LocalLogs, runId ?? "export");
            Directory.CreateDirectory(fallback);
            target = Path.Combine(fallback, Path.GetFileName(target));
            target = WriteReport(target, b.AppendLine("\nОтказ записи отчёта в папку задания: " + ex).ToString(), preserveExisting);
        }
        return target;
    }

    private static string WriteReport(string path, string content, bool preserveExisting)
    {
        if (!preserveExisting) { File.WriteAllText(path, content, new UTF8Encoding(true)); return path; }
        var directory = Path.GetDirectoryName(path)!; var stem = Path.GetFileNameWithoutExtension(path); var extension = Path.GetExtension(path);
        // Keep the canonical name free for the running launcher's final automatic export.
        for (var n = 2; ; n++)
        {
            var candidate = Path.Combine(directory, stem + "_" + n.ToString("D2", System.Globalization.CultureInfo.InvariantCulture) + extension);
            FileStream file;
            try { file = new FileStream(candidate, FileMode.CreateNew, FileAccess.Write, FileShare.Read); }
            catch (IOException) when (File.Exists(candidate)) { continue; }
            using (file)
            using (var writer = new StreamWriter(file, new UTF8Encoding(true))) writer.Write(content);
            return candidate;
        }
    }

    private static void AppendJournal(StringBuilder report, DiagnosticEvent? ready, string prefix)
    {
        string? journal;
        try { journal = ready?.Data.TryGetProperty("journalPath", out var j) == true ? j.GetString() : null; }
        catch (Exception ex) { report.AppendLine("Не удалось прочитать путь journal: " + ex); return; }
        report.AppendLine($"\n=== {prefix}REVIT JOURNAL ===");
        if (!string.IsNullOrEmpty(journal))
        {
            try
            {
                var snapshot = JournalSnapshot.Read(journal);
                report.AppendLine($"Источник: {journal}; размер при чтении: {snapshot.FileLength}; начальное смещение байтов: {snapshot.ByteOffset}; байт в снимке: {snapshot.Bytes.Length}.");
                report.AppendLine($"Кодировка: {snapshot.EncodingDescription}. Текст: последние <=1000 строк из <=2 MiB; первая неполная строка отброшена при обрезке.");
                report.AppendLine(snapshot.Text);
                report.AppendLine($"\n=== {prefix}JOURNAL RAW BYTES BASE64; SHA256={snapshot.Sha256} ===");
                report.AppendLine("Исходный фрагмент до преобразования текста, включая неполную первую строку; может содержать больше 1000 строк.");
                report.AppendLine(Convert.ToBase64String(snapshot.Bytes, Base64FormattingOptions.InsertLineBreaks));
                report.AppendLine($"=== END {prefix}JOURNAL RAW BYTES ===");
            }
            catch (Exception ex) { report.AppendLine("Не удалось прочитать journal: " + ex); }
        }
        else report.AppendLine("Путь не получен от add-in; journal постороннего сеанса не подставляется.");
    }

    private static void AppendOriginalProbe(StringBuilder report, string verificationLogs, string verificationDirectory)
    {
        try
        {
            using var plan = JsonDocument.Parse(ReadShared(Path.Combine(verificationLogs, "run-plan.json")));
            if (!plan.RootElement.TryGetProperty("operation", out var operation) || operation.GetString() != "verify-detach") return;
            report.AppendLine("\n=== ИСХОДНЫЙ PROBE ===");
            var reference = plan.RootElement.GetProperty("verification").Deserialize<VerificationTarget>(Contract.Json)
                ?? throw new InvalidDataException("В плане проверки отсутствует ссылка на Probe.");
            if (!Guid.TryParseExact(reference.RunId, "N", out _) || !Path.IsPathFullyQualified(reference.RunDirectory) ||
                reference.RunDirectory.StartsWith(@"\\") || reference.RunDirectory.StartsWith("//") || VerificationTarget.SamePath(reference.RunDirectory, verificationDirectory))
                throw new InvalidDataException("Неверная локальная папка или RunId исходного Probe.");
            if (reference.Batch != null)
            {
                reference.Validate();
                report.AppendLine($"Пакетное задание {reference.RunId}; проверяемый файл: {reference.OutputPath}");
                report.AppendLine("Исходный отчёт пакетного задания передаётся отдельно или в объединённом TXT.");
                return;
            }
            var logs = Path.Combine(reference.RunDirectory, "_logs");
            var sourcePlan = ReadShared(Path.Combine(logs, "run-plan.json"));
            using var original = JsonDocument.Parse(sourcePlan);
            var p = original.RootElement;
            if (p.GetProperty("runId").GetString() != reference.RunId || p.GetProperty("mode").GetString() != "detach" ||
                RsnPath.Parse(p.GetProperty("source").GetString()!).Normalized != reference.SourcePath ||
                p.GetProperty("audit").GetBoolean() != reference.Audit || p.GetProperty("openAllWorksets").GetBoolean() != reference.OpenAllWorksets ||
                p.TryGetProperty("operation", out var originalOperation) && originalOperation.GetString() != "probe")
                throw new InvalidDataException("План исходного Probe не соответствует выбранной ссылке.");
            report.AppendLine($"RunId: {reference.RunId}; папка: {reference.RunDirectory}");
            report.AppendLine("Данные сохранения приведены отдельно; они не изменяют итог текущей проверки. RVT для экспорта не открывается и не изменяется.");
            foreach (var name in new[] { "run-plan.json", "session-1.result.json", "build-info.json", "session-1.pid.json" })
            {
                report.AppendLine($"\n=== PROBE {name} ===");
                try
                {
                    var path = Path.Combine(logs, name);
                    if (!File.Exists(path)) { report.AppendLine("Файл отсутствует."); continue; }
                    var content = name == "run-plan.json" ? sourcePlan : ReadShared(path);
                    if (name is "session-1.result.json")
                    {
                        using var result = JsonDocument.Parse(content);
                        if (result.RootElement.GetProperty("runId").GetString() != reference.RunId) throw new InvalidDataException("RunId результата исходного Probe не совпадает.");
                    }
                    report.AppendLine(Redact(content));
                }
                catch (Exception ex) { report.AppendLine("Недоступен: " + ex); }
            }
            List<string> issues = [];
            List<DiagnosticEvent> events = [];
            foreach (var directory in new[] { logs, Path.Combine(Contract.LocalLogs, reference.RunId), Path.Combine(Path.GetTempPath(), "RevitBatch", reference.RunId) }.Distinct(StringComparer.OrdinalIgnoreCase).Where(Directory.Exists))
            {
                try
                {
                    foreach (var path in Directory.GetFiles(directory, "*.events.jsonl").Order())
                    {
                        try
                        {
                            var read = EventReader.Read(path);
                            issues.AddRange(read.Issues);
                            if (read.Events.Any(e => e.RunId != reference.RunId)) issues.Add("Чужие события в исходном Probe исключены: " + path);
                            report.AppendLine($"\n=== PROBE {path} ===");
                            foreach (var e in read.Events.Where(e => e.RunId == reference.RunId))
                            {
                                events.Add(e);
                                report.AppendLine(Redact(JsonSerializer.Serialize(e, Contract.Json), false));
                            }
                        }
                        catch (Exception ex) { issues.Add(path + ": " + ex); }
                    }
                }
                catch (Exception ex) { issues.Add(directory + ": " + ex); }
            }
            var ordered = events.DistinctBy(e => (e.RunId, e.Source, e.Pid, e.Sequence)).OrderBy(e => e.TimestampUtc).ThenBy(e => e.Sequence).ToList();
            if (ordered.Count == 0) issues.Add("Нет читаемых событий исходного Probe.");
            foreach (var stream in ordered.GroupBy(e => (e.Source, e.Pid)))
            {
                var sequences = stream.Select(e => e.Sequence).Order().ToArray();
                if (sequences[0] != 1 || sequences.Zip(sequences.Skip(1)).Any(pair => pair.Second != pair.First + 1)) issues.Add($"Пробел в последовательности исходного Probe: {stream.Key}.");
            }
            report.AppendLine("\n=== ПОЛНОТА ИСХОДНОГО PROBE ===");
            report.AppendLine(issues.Count == 0 ? "Повреждения читаемых событий исходного Probe не обнаружены. Отсутствующие события восстановить невозможно." : string.Join('\n', issues));
            report.AppendLine("Итог только по событиям исходного Probe: " + Describe(ordered));
            AppendJournal(report, ordered.LastOrDefault(e => e.Type == "ready"), "PROBE ");
        }
        catch (Exception ex) { report.AppendLine("Исходный Probe не включён: " + ex); }
    }

    public static string Describe(IReadOnlyList<DiagnosticEvent> events)
    {
        var completed = events.LastOrDefault(e => e.Type is "probeCompleted" or "probeFailed" or "verificationCompleted" or "verificationFailed" or "sequenceCompleted" or "sequenceFailed" or "failedToStart" or "launcherFailed" or "listValidationCompleted" or "listValidationFailed" or "listValidationCancelled" or "listServerCheckCompleted" or "listServerCheckCancelled" or "listServerCheckFailed" or "planPreviewCompleted" or "planPreviewCancelled" or "planPreviewFailed" or "parallelProbeCompleted" or "parallelProbeCancelled" or "parallelProbeFailed" or "batchLaunchFailed" or "batchLaunchCancelled" or "runPreparationCompleted" or "runPreparationCancelled" or "runPreparationFailed");
        if (completed?.Type is "batchLaunchFailed" or "batchLaunchCancelled") return "Запуск по списку не завершён: " + Redact(completed.Data.GetRawText(), false);
        if (completed?.Type == "parallelProbeCompleted") return completed.Data.TryGetProperty("passed", out var passed) && passed.ValueKind == JsonValueKind.True
            ? "Launcher сообщил об успешном двухпроцессном Probe; независимая проверка выполняется при экспорте."
            : "Двухпроцессный Probe завершён без полного подтверждения; см. отдельные результаты.";
        if (completed?.Type == "parallelProbeCancelled") return "Двухпроцессный Probe отменён. Ранее запущенные Revit не закрываются.";
        if (completed?.Type == "parallelProbeFailed") return "Ошибка двухпроцессного Probe: " + Redact(completed.Data.GetRawText(), false);
        if (completed?.Type == "runPreparationCompleted") return "Подготовка задания завершена: список, REST, параметры и пути объединены; диагностический план подтверждён. Revit не запускался, папка результатов не создавалась. Это не обработка моделей и не полная приёмка.";
        if (completed?.Type == "runPreparationCancelled") return "Подготовка задания отменена. Подтверждённого плана нет; Revit не запускался, папка результатов не создавалась.";
        if (completed?.Type == "runPreparationFailed") return "Ошибка подготовки задания: " + Redact(completed.Data.GetRawText(), false);
        if (completed?.Type == "planPreviewCompleted") return "Предварительный расчёт имён, путей и сводки завершён. Revit не запускался, папка результатов не создавалась; наличие моделей на сервере не проверялось. Это не подтверждение запуска или обработки моделей.";
        if (completed?.Type == "planPreviewCancelled") return "Предварительный расчёт отменён. Запуск и обработка моделей не выполнялись.";
        if (completed?.Type == "planPreviewFailed") return "Ошибка предварительного расчёта: " + Redact(completed.Data.GetRawText(), false);
        if (completed?.Type == "listServerCheckCompleted") return "Проверка списка через REST завершена: " + Redact(completed.Data.GetRawText(), false) + " Revit не запускался; это не результат открытия/сохранения моделей или полная приёмка.";
        if (completed?.Type == "listServerCheckCancelled") return "Проверка списка через REST отменена без принятого результата. Revit не запускался.";
        if (completed?.Type == "listServerCheckFailed") return "Ошибка проверки списка через REST: " + Redact(completed.Data.GetRawText(), false);
        if (completed?.Type == "listValidationCompleted") return "Формат списка и группы проверены. Revit не запускался; наличие моделей на сервере не проверялось. Это не результат обработки моделей или полная приёмка П01–П19.";
        if (completed?.Type == "listValidationCancelled") return "Проверка списка завершена без принятого файла. См. ошибки попыток; Revit не запускался.";
        if (completed?.Type == "listValidationFailed") return "Ошибка проверки списка: " + Redact(completed.Data.GetRawText(), false);
        var faultCheck = events.LastOrDefault(e => e.Type == "saveFailureProbeChecked");
        var saveAsCheck = events.LastOrDefault(e => e.Type == "saveAsFailureProbeChecked");
        if (completed?.Type == "sequenceFailed" && completed.Data.TryGetProperty("outcome", out var saveAsOutcome) && saveAsOutcome.ValueKind == JsonValueKind.String && saveAsOutcome.GetString() == "sequenceIncomplete" && saveAsCheck?.Data.TryGetProperty("passed", out var saveAsObserved) == true && saveAsObserved.ValueKind == JsonValueKind.True)
            return "Управляемый отказ SaveAs первой отсоединённой модели и продолжение второй подтверждены add-in. Первая модель остаётся открытой без сохранения; собственная тестовая папка удалена. Вторая модель сохранена как независимый central. Итог очереди остаётся неполным; ExitCode 1 в этом опыте ожидаем. Это не полная приёмка П15.";
        if (completed?.Type == "sequenceFailed" && completed.Data.TryGetProperty("outcome", out var outcome) && outcome.ValueKind == JsonValueKind.String && outcome.GetString() == "sequenceIncomplete" && faultCheck?.Data.TryGetProperty("passed", out var observed) == true && observed.ValueKind == JsonValueKind.True)
            return "Управляемый отказ Save первой модели и продолжение второй подтверждены add-in. Первая модель остаётся открытой, атрибуты файла восстановлены. Итог очереди остаётся неполным; ExitCode 1 в этом опыте ожидаем. Это не полная приёмка П15.";
        if (completed?.Type == "sequenceCompleted") return "Две модели последовательно сохранены и остались открытыми по проверке add-in. Это не проверка параллельных сеансов, содержимого элементов или полная приёмка.";
        if (completed?.Type == "verificationCompleted") return "Сравнение структуры, владельцев, заданной загрузки, количества и UniqueId элементов подтверждено add-in. Обычная настройка загрузки UI и геометрия/параметры элементов не проверены; это не полная приёмка.";
        if (completed?.Type == "probeCompleted") return "Сохранение и основные постусловия подтверждены add-in. Остальные проверки приёмки не выполнены.";
        if (completed != null)
        {
            var prelaunch = completed.Type == "launcherFailed" && !events.Any(e => e.Type is "processStarting" or "processStarted" or "bootstrapValidated" or "ready" or "apiStarting");
            return (prelaunch ? "Ошибка до запуска Revit: " : "Ошибка: ") + Redact(completed.Data.GetRawText(), false);
        }
        if (events.Any(e => e.Type == "parallelProbeStarting")) return "Двухпроцессный Probe не завершён; см. сохранённый план и отдельные результаты.";
        if (events.Any(e => e.Type == "runPreparationStarting")) return "Подготовка задания не завершена. См. сохранённые попытки; запуск и обработка моделей не выполнялись.";
        if (events.Any(e => e.Type == "planPreviewStarting")) return "Предварительный расчёт не завершён. См. сохранённые попытки; запуск и обработка моделей не выполнялись.";
        if (events.Any(e => e.Type == "listServerCheckStarting")) return "Проверка списка через REST не завершена. См. сохранённые попытки; Revit не запускался.";
        if (events.Any(e => e.Type == "listValidationStarting")) return "Проверка списка не завершена. См. сохранённые попытки; Revit не запускался.";
        if (events.Any(e => e.Type == "sequencePlanned")) return "Последовательный Probe не завершён. Результат каждой модели смотрите в sequence-progress.json и событиях; оставшиеся модели не подтверждены.";
        if (events.Any(e => e.Type == "apiReturned" && e.Stage is "Save" or "SaveAs")) return "Save/SaveAs вернулся, но итоговая проверка не подтверждена. Автоматический повтор не выполняется.";
        if (events.Any(e => e.Type == "apiStarting")) return "Операция начата; результат не подтверждён. Процесс мог ещё работать или завершиться аварийно.";
        if (events.Any(e => e.Type == "diagnosisCompleted")) return "Проверка среды завершена. Открытие модели не запрашивалось.";
        if (events.Any(e => e.Type == "cancelled")) return "Запуск отменён пользователем до старта Revit.";
        return "Обработка модели не подтверждена; доступны только сведения запуска/среды.";
    }
    public static string Redact(string json, bool indent = true)
    {
        var node = JsonNode.Parse(json);
        void Visit(JsonNode? n)
        {
            if (n is JsonObject obj)
                foreach (var key in obj.Select(p => p.Key).ToArray())
                    if (key.Equals("token", StringComparison.OrdinalIgnoreCase) || key.Equals("password", StringComparison.OrdinalIgnoreCase) || key.Equals("authorization", StringComparison.OrdinalIgnoreCase)) obj[key] = "[excluded]";
                    else Visit(obj[key]);
            else if (n is JsonArray array) foreach (var item in array) Visit(item);
        }
        Visit(node);
        return node?.ToJsonString(new JsonSerializerOptions { WriteIndented = indent, Encoder = Contract.Json.Encoder }) ?? "null";
    }
    private static string ReadShared(string path)
    {
        using var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(f, Encoding.UTF8, true);
        return reader.ReadToEnd();
    }
}

public sealed record ProcessIdentity(int Pid, DateTimeOffset StartedUtc);
public sealed record RunLocation(string RunId, string RunDirectory);
