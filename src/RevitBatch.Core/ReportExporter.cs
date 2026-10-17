using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace RevitBatch.Core;

public static class ReportExporter
{
    public static string Export(string runDirectory)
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
        var b = new StringBuilder();
        b.AppendLine("Revit Batch — диагностический отчёт прототипа 0.1.0");
        b.AppendLine($"Формат: {Contract.SchemaVersion}; экспортёр: {Contract.BuildId}; время UTC: {DateTimeOffset.UtcNow:O}");
        b.AppendLine($"Папка задания: {runDirectory}");
        if (requestedDirectory != runDirectory) b.AppendLine($"Исходная папка диагностики: {requestedDirectory}; конечная папка найдена по run-location.json с проверкой RunId.");
        b.AppendLine("Это диагностический снимок, а не протокол приёмки П01–П19.");
        b.AppendLine("\n=== ИТОГ ===");
        b.AppendLine(Describe(events));
        var lastCall = events.LastOrDefault(e => e.Type == "apiStarting");
        if (lastCall != null) b.AppendLine($"Последний начатый API-вызов: {lastCall.Stage}, {lastCall.TimestampUtc:O}");
        var ready = events.LastOrDefault(e => e.Type == "ready");
        if (ready == null && events.Any(e => e.Type is "processStarting" or "processStarted" or "bootstrapValidated" or "failedToStart")) b.AppendLine("Нет подтверждения ready от add-in. Это не доказывает, что процесс не запущен.");
        var pidPath = Path.Combine(logs, "session-1.pid.json");
        if (File.Exists(pidPath))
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
        b.AppendLine("\n=== ПОЛНОТА ДАННЫХ ===");
        if (events.Count == 0) issues.Add("Нет читаемых событий.");
        b.AppendLine(issues.Count == 0 ? "Повреждения читаемых событий не обнаружены. Отсутствующие события восстановить невозможно." : string.Join('\n', issues));
        foreach (var name in new[] { "run-plan.json", "run-location.json", "environment.json", "settings.snapshot.json", "build-info.json", "session-1.pid.json", "session-1.result.json", "verification-summary.json", "verification-controlled.json", "verification-source.json", "verification-output.json" })
        {
            var path = Path.Combine(logs, name);
            b.AppendLine($"\n=== {name} ===");
            try { b.AppendLine(File.Exists(path) ? Redact(ReadShared(path)) : "Файл отсутствует."); }
            catch (Exception ex) { b.AppendLine("Недоступен: " + ex); }
        }
        b.AppendLine("\n=== СОБЫТИЯ (JSONL) ===");
        b.Append(evidence);
        var boot = events.FirstOrDefault(e => e.Type == "launcherStarting");
        var bootPath = boot?.Data.TryGetProperty("bootLogPath", out var bootValue) == true && bootValue.ValueKind == JsonValueKind.String ? bootValue.GetString() : null;
        b.AppendLine("\n=== BOOT LOG ===");
        try { b.AppendLine(!string.IsNullOrEmpty(bootPath) && File.Exists(bootPath) ? ReadShared(bootPath) : "Не получен; запуск мог выполняться без Start.cmd."); }
        catch (Exception ex) { b.AppendLine("Недоступен: " + ex.Message); }
        var journal = ready?.Data.TryGetProperty("journalPath", out var j) == true ? j.GetString() : null;
        b.AppendLine("\n=== REVIT JOURNAL ===");
        if (!string.IsNullOrEmpty(journal))
        {
            try
            {
                var snapshot = JournalSnapshot.Read(journal);
                b.AppendLine($"Источник: {journal}; размер при чтении: {snapshot.FileLength}; начальное смещение байтов: {snapshot.ByteOffset}; байт в снимке: {snapshot.Bytes.Length}.");
                b.AppendLine($"Кодировка: {snapshot.EncodingDescription}. Текст: последние <=1000 строк из <=2 MiB; первая неполная строка отброшена при обрезке.");
                b.AppendLine(snapshot.Text);
                b.AppendLine($"\n=== JOURNAL RAW BYTES BASE64; SHA256={snapshot.Sha256} ===");
                b.AppendLine("Исходный фрагмент до преобразования текста, включая неполную первую строку; может содержать больше 1000 строк.");
                b.AppendLine(Convert.ToBase64String(snapshot.Bytes, Base64FormattingOptions.InsertLineBreaks));
                b.AppendLine("=== END JOURNAL RAW BYTES ===");
            }
            catch (Exception ex) { b.AppendLine("Не удалось прочитать journal: " + ex); }
        }
        else b.AppendLine("Путь не получен от add-in; journal постороннего сеанса не подставляется.");
        var target = Path.Combine(runDirectory, $"RevitBatch_Diagnostic_{runId ?? "unknown"}.txt");
        try { File.WriteAllText(target, b.ToString(), new UTF8Encoding(true)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            var fallback = Path.Combine(Contract.LocalLogs, runId ?? "export");
            Directory.CreateDirectory(fallback);
            target = Path.Combine(fallback, Path.GetFileName(target));
            File.WriteAllText(target, b.AppendLine("\nОтказ записи отчёта в папку задания: " + ex).ToString(), new UTF8Encoding(true));
        }
        return target;
    }

    public static string Describe(IReadOnlyList<DiagnosticEvent> events)
    {
        var completed = events.LastOrDefault(e => e.Type is "probeCompleted" or "probeFailed" or "verificationCompleted" or "verificationFailed" or "failedToStart" or "launcherFailed");
        if (completed?.Type == "verificationCompleted") return "Сравнение структуры, владельцев, заданной загрузки, количества и UniqueId элементов подтверждено add-in. Обычная настройка загрузки UI и геометрия/параметры элементов не проверены; это не полная приёмка.";
        if (completed?.Type == "probeCompleted") return "Сохранение и основные постусловия подтверждены add-in. Остальные проверки приёмки не выполнены.";
        if (completed != null)
        {
            var prelaunch = completed.Type == "launcherFailed" && !events.Any(e => e.Type is "processStarting" or "processStarted" or "bootstrapValidated" or "ready" or "apiStarting");
            return (prelaunch ? "Ошибка до запуска Revit: " : "Ошибка: ") + Redact(completed.Data.GetRawText(), false);
        }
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
