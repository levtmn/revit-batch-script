using System.Diagnostics;
using RevitBatch.Core;

namespace RevitBatch.Launcher;

internal interface IProbeProcess : IDisposable
{
    int Id { get; }
    DateTimeOffset StartedUtc { get; }
    bool HasExited { get; }
    BackgroundResourceSample Resource(int index) => throw new NotSupportedException("Процесс не предоставляет показатели ресурсов.");
}

internal sealed class NativeProbeProcess(Process process) : IProbeProcess
{
    public int Id => process.Id;
    public DateTimeOffset StartedUtc => new(process.StartTime.ToUniversalTime());
    public bool HasExited => process.HasExited;
    public BackgroundResourceSample Resource(int index)
    {
        process.Refresh();
        var started = StartedUtc;
        var working = process.WorkingSet64; var privateBytes = process.PrivateMemorySize64; var peak = process.PeakWorkingSet64;
        bool? minimized = null;
        if (OperatingSystem.IsWindows() && process.MainWindowHandle is var window && window != IntPtr.Zero &&
            GetWindowThreadProcessId(window, out var owner) != 0 && owner == process.Id) minimized = IsIconic(window);
        return new(index, process.Id, started, working, privateBytes, peak, minimized, null);
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool IsIconic(IntPtr window);
    public void Dispose() => process.Dispose(); // Disposing the handle never terminates Revit.
}

internal static class ParallelProbeRunner
{
    internal static ProcessStartInfo StartInfo(string exe, SessionManifest manifest, string path)
    {
        var command = new ProcessStartInfo(exe) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe)! };
        command.ArgumentList.Add("/language"); command.ArgumentList.Add("RUS");
        command.Environment[Contract.ManifestVariable] = path; command.Environment[Contract.TokenVariable] = manifest.Token;
        return command;
    }
    public static async Task<ParallelProbeReview> Run(ParallelProbePlan plan, SessionManifest[] manifests, string exe,
        int readinessSeconds, EventWriter log, TextWriter output, CancellationToken stop,
        Func<SessionManifest, string, IProbeProcess>? start = null, Func<long>? ticks = null, Func<Task>? pause = null)
    {
        plan.Validate();
        var count = plan.SessionCount;
        if (readinessSeconds < 1 || manifests.Length != count || manifests.Select(m => m.Token).Distinct().Count() != count)
            throw new InvalidDataException("Неверные параметры запуска параллельных сеансов.");
        foreach (var m in manifests)
        {
            var path = Path.Combine(m.LogsDirectory, m.SessionName + ".manifest.json");
            m.Validate(m.Token, Contract.BuildId, path);
            var stored = Contract.ReadJson<SessionManifest>(path);
            if (System.Text.Json.JsonSerializer.Serialize(m, Contract.Json) != System.Text.Json.JsonSerializer.Serialize(stored, Contract.Json))
                throw new InvalidDataException("Манифест на диске отличается от подтверждённого задания.");
        }
        if (!manifests.Select(m => m.SessionIndex).SequenceEqual(Enumerable.Range(1, count))) throw new InvalidDataException("Неверный порядок сеансов.");
        ticks ??= () => Environment.TickCount64;
        pause ??= () => Task.Delay(250);
        start ??= (m, path) =>
        {
            var command = StartInfo(exe, m, path);
            return new NativeProbeProcess(Process.Start(command) ?? throw new IOException("Process.Start не вернул процесс."));
        };
        IProbeProcess?[] processes = new IProbeProcess?[count];
        bool[] attempted = new bool[count], terminal = new bool[count], ready = new bool[count];
        bool[] pauseStarted = new bool[count], pauseActive = new bool[count];
        var pausePromptShown = false;
        var parallelRulesReleased = false;
        var parallelRulesFailed = false;
        var removalPromptShown = false;
        var removalIssueShown = false;
        var removalWaiting = false;
        long[] printed = new long[count], startedAt = new long[count];
        string?[] readErrors = new string?[count];
        ProcessIdentity?[] identities = new ProcessIdentity?[count];
        long lastResource = long.MinValue;
        var logs = Path.Combine(plan.RunDirectory, "_logs");
        try
        {
            if (!stop.IsCancellationRequested) { Start(0); if (plan.Batch != null && count == 1) Observe("allStarted"); }
            while (true)
            {
                if (stop.IsCancellationRequested)
                {
                    log.Write("parallelMonitoringStopped", "monitor", new { reason = "Launcher закрывается; ранее запущенные Revit продолжают работу", attempted });
                    if (plan.Batch != null)
                        for (var i = 0; i < count; i++)
                            if (!attempted[i]) Contract.WriteJson(Path.Combine(logs, manifests[i].SessionName + ".launch-failure.json"), new {
                                plan.RunId, sessionIndex = i + 1, reason = "сеанс не запущен: окно Launcher закрыто", sources = plan.Sources(i + 1) });
                    output.WriteLine("Наблюдение остановлено. Ранее запущенные Revit продолжают работу; новые сеансы не запускаются.");
                    break;
                }
                for (var i = 0; i < count; i++) Poll(i);
                if (plan.ParallelRules && !parallelRulesReleased && !parallelRulesFailed && processes.All(p => p is { HasExited: false }))
                {
                    try
                    {
                        if (ParallelRuleProbe.TryRelease(plan, log))
                        {
                            parallelRulesReleased = true;
                            output.WriteLine("Сообщения о связях обоих сеансов получены. Разрешены два собственных автоответа; далее ожидается сохранение обеих моделей.");
                        }
                    }
                    catch (Exception ex)
                    {
                        parallelRulesFailed = true;
                        log.Write("ruleParallelReleaseFailed", "rules", new { exception = ex.ToString() });
                        output.WriteLine("Разрешение двух автоответов не подтверждено. Нажмите Ctrl+C и верните частичный TXT; диагностический лимит ожидания — 90 секунд.");
                    }
                }
                if (plan.RuleRemovalSource != null && !removalPromptShown && !terminal[0] && terminal[1] && processes[0] is { HasExited: false } && processes[1] != null)
                {
                    try
                    {
                        var own = ParallelProbeReview.Events(plan.RunDirectory, plan.RunId, "session-1");
                        if (own.Any(e => e.Pid != processes[0]!.Id || e.SessionIndex != 1)) throw new InvalidDataException("Событие другого процесса/сеанса.");
                        if (RuleRemovalProbe.IsWaiting(own))
                        {
                            var peerReview = ParallelProbeReview.Evaluate(plan.RunDirectory).Sessions.Single(s => s.SessionIndex == 2);
                            if (peerReview.Passed)
                            {
                                var wait = own.Single(e => e.Type == "awaitingUser");
                                var peerEvents = ParallelProbeReview.Events(plan.RunDirectory, plan.RunId, "session-2");
                                var peer = peerEvents.Single(e => e.Type == "sequenceCompleted");
                                if (peerReview.Pid != processes[1]!.Id || peerEvents.Any(e => e.Pid != processes[1]!.Id || e.SessionIndex != 2) ||
                                    peerEvents.Single(e => e.Type == "apiStarting" && e.Stage == "CreateNewLocal").TimestampUtc <= wait.TimestampUtc || peer.TimestampUtc > DateTimeOffset.UtcNow)
                                    throw new InvalidDataException("Не подтверждён порядок работы соседнего сеанса во время ожидания.");
                                log.Write("ruleRemovalPeerCompleted", "rules", new { waitingPid = processes[0]!.Id, peerPid = processes[1]!.Id,
                                    waitingSequence = wait.Sequence, peerSequence = peer.Sequence });
                                output.WriteLine($"[Сеанс 2, PID {processes[1]!.Id}] Сохранение подтверждено, пока сеанс 1 ждёт ответа. Теперь в окне о недоступных связях сеанса 1 (PID {processes[0]!.Id}) выберите «Игнорировать и продолжить открытие проекта».");
                                removalPromptShown = true;
                            }
                            else if (!removalIssueShown)
                            {
                                output.WriteLine("Сеанс 2 не подтвердил сохранение. Нажмите Ctrl+C в Launcher и верните частичный TXT без повторного запуска.");
                                removalIssueShown = true;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        if (!removalIssueShown)
                        {
                            log.Write("ruleRemovalPromptFailed", "rules", new { exception = ex.ToString() });
                            output.WriteLine("Не удалось проверить подсказку опыта. Нажмите Ctrl+C в Launcher и верните частичный TXT без повторного запуска.");
                        }
                        removalIssueShown = true;
                    }
                }
                if (plan.Background && !pausePromptShown && pauseStarted.All(x => x) && pauseActive.Any(x => x))
                {
                    var waiting = Enumerable.Range(0, count).Where(i => pauseActive[i] && !terminal[i]).Select(i => i + 1).ToArray();
                    if (waiting.Length > 0)
                    {
                        log.Write("backgroundPausePrompt", "background", new { waitingSessions = waiting });
                        output.WriteLine($"Первые модели всех трёх сеансов сохранены. Сейчас в паузе: {string.Join(", ", waiting)}. Нажмите Win+D, подождите 11 минут и вернитесь к окнам. Не закрывайте их.");
                        pausePromptShown = true;
                    }
                }
                var next = Array.FindIndex(attempted, a => !a);
                if (next > 0 && (processes[next - 1] == null || ParallelProbePlan.MayStartSecond(ticks() - startedAt[next - 1], ready[next - 1], terminal[next - 1] || processes[next - 1]!.HasExited, readinessSeconds)))
                {
                    var removalMayStart = plan.RuleRemovalSource == null || removalWaiting || terminal[0] || processes[0] == null || processes[0]!.HasExited || ticks() - startedAt[0] >= (long)readinessSeconds * 1000;
                    if (!removalMayStart) { await pause(); continue; }
                    if (plan.RuleRemovalSource != null && !removalWaiting)
                    {
                        log.Write("ruleRemovalWaitNotObserved", "rules", new { readinessSeconds, firstTerminal = terminal[0] });
                        output.WriteLine("Нужное ожидание связей пока не подтверждено; второй сеанс запускается по завершению первого или таймауту. Опыт может остаться неполным; верните TXT без повторного запуска.");
                    }
                    if (!ready[next - 1] && processes[next - 1] != null)
                    {
                        log.Write("parallelReadinessReleased", "startup", new { sessionIndex = next, nextSessionIndex = next + 1, readinessSeconds, firstExited = processes[next - 1]!.HasExited });
                        output.WriteLine($"[Сеанс {next}] Ожидание готовности завершено для запуска сеанса {next + 1}. Работающий Revit не останавливается.");
                    }
                    if (!stop.IsCancellationRequested) { Start(next); Observe(plan.Batch != null ? next == count - 1 ? "allStarted" : "sessionStarted" : next == 1 ? "secondStarted" : "thirdStarted"); }
                }
                var complete = attempted.All(x => x) && terminal.All(x => x);
                if ((plan.Background || plan.Batch != null) && (lastResource == long.MinValue || ticks() - lastResource >= BackgroundProbe.ResourceSeconds * 1000 || complete))
                    SampleResources(plan.Background ? "parallelResourcesObserved" : "batchResourcesObserved");
                if (complete) { Observe("completed"); break; }
                await pause();
            }
            var review = ParallelProbeReview.Evaluate(plan.RunDirectory);
            Contract.WriteJson(Path.Combine(logs, "parallel-check.json"), review);
            log.Write("parallelProbeCompleted", "finished", new { passed = review.Passed, outcome = review.Passed ? "parallelVerified" : "parallelIncomplete" });
            return review;
        }
        finally { foreach (var process in processes) process?.Dispose(); }

        void Start(int i)
        {
            attempted[i] = true;
            var manifest = manifests[i];
            log.Write("parallelProcessStarting", "Process.Start", new { manifest.SessionIndex, manifest.SourcePath, exe });
            ProcessIdentity identity;
            try
            {
                processes[i] = start(manifest, Path.Combine(logs, manifest.SessionName + ".manifest.json"));
                startedAt[i] = ticks();
                identity = new ProcessIdentity(processes[i]!.Id, processes[i]!.StartedUtc);
                identities[i] = identity;
                Contract.WriteJson(Path.Combine(logs, manifest.SessionName + ".pid.json"), identity);
            }
            catch (Exception ex)
            {
                terminal[i] = true;
                Contract.WriteJson(Path.Combine(logs, manifest.SessionName + ".launch-failure.json"), new { manifest.RunId, manifest.SessionIndex, exception = ex.ToString() });
                log.Write("parallelProcessStartFailed", "Process.Start", new { manifest.SessionIndex, processCreated = processes[i] != null, exception = ex.ToString() });
                output.WriteLine($"[Сеанс {i + 1}] {(processes[i] == null ? "Revit не запущен" : "Процесс создан, но его регистрация не подтверждена")}: {ex.Message}");
                return;
            }
            log.Write("parallelProcessStarted", "Process.Start", new { manifest.SessionIndex, identity.Pid, identity.StartedUtc });
            output.WriteLine($"[Сеанс {i + 1}] Revit запущен, PID {identity.Pid}");
        }
        void Poll(int i)
        {
            if (processes[i] is not { } process || terminal[i]) return;
            var m = manifests[i];
            try
            {
                var events = ParallelProbeReview.Events(plan.RunDirectory, plan.RunId, m.SessionName);
                foreach (var e in events)
                {
                    if (e.Pid != process.Id || e.SessionIndex != m.SessionIndex) throw new InvalidDataException("Событие другого процесса/сеанса.");
                    if (e.Type == "ready")
                    {
                        if (e.Data.GetProperty("pid").GetInt32() != process.Id || e.Data.GetProperty("buildId").GetString() != plan.BuildId)
                            throw new InvalidDataException("PID/сборка ready не совпадает с запущенным процессом.");
                        ready[i] = true;
                    }
                    if (plan.Background && e.Type == "backgroundWakeFailed") terminal[i] = true;
                    if (e.Sequence <= printed[i]) continue;
                    var model = plan.Queued && e.Data.TryGetProperty("modelIndex", out var mi) && mi.ValueKind == System.Text.Json.JsonValueKind.Number
                        ? $" {mi.GetInt32()}/{plan.Sources(i + 1).Length}" + (plan.Batch != null ? " " + RsnPath.Parse(plan.Sources(i + 1)[mi.GetInt32() - 1]).FileName + " —" : "") : "";
                    var status = plan.Batch != null ? e.Type switch
                    {
                        "sequenceModelStarting" => "Открывается",
                        "apiStarting" when e.Stage == "Save" => "Сохраняется",
                        "sequenceModelFinished" => e.Data.GetProperty("result").GetProperty("outcome").GetString() == "savedVerified" ? "Сохранение записано; ожидается проверка сеанса" : "Записана ошибка модели; подробности в TXT: " + e.Data.GetProperty("result").GetProperty("error").GetString(),
                        "ruleParallelDialogReady" => "Сообщение о связях получено; ожидается второй сеанс (пауза опыта, до 90 с)",
                        "ruleParallelWaitFailed" => "Диагностическая пауза не подтверждена; требуется ручное решение, верните TXT",
                        "dialogActionResult" => e.Data.GetProperty("accepted").GetBoolean() ? "Автоответ принят: " + e.Data.GetProperty("dialogId").GetString() + " → " + e.Data.GetProperty("resultCode").GetInt32() : "Автоответ не принят; требуется ручной ответ",
                        "awaitingUser" => $"Ожидает ответа пользователя, PID {process.Id}",
                        "ready" => "Готов к работе",
                        "sequenceCompleted" => "Завершён",
                        _ => null
                    } : e.Type switch
                    {
                        "awaitingUser" => $"Ожидает ответа пользователя, PID {process.Id}",
                        "backgroundWaitStarted" => "Первая модель сохранена. Фоновая пауза десять минут.",
                        "backgroundHeartbeat" => $"Фоновый отклик: {e.Data.GetProperty("elapsedMs").GetInt64() / 1000} из {BackgroundProbe.WaitSeconds} с.",
                        "backgroundWaitCompleted" => "Фоновая пауза завершена; далее вторая модель.",
                        _ => e.Type
                    };
                    if (status != null) output.WriteLine($"[Сеанс {i + 1}]{model} {(plan.Batch == null ? e.Stage + ": " : "")}{status}");
                    if (e.Type == "backgroundWaitStarted")
                    {
                        pauseStarted[i] = true;
                        pauseActive[i] = true;
                    }
                    if (e.Type == "backgroundWaitCompleted") pauseActive[i] = false;
                    printed[i] = e.Sequence;
                }
                if (plan.RuleRemovalSource != null && i == 0) removalWaiting = RuleRemovalProbe.IsWaiting(events);
                readErrors[i] = null;
            }
            catch (Exception ex)
            {
                if (plan.RuleRemovalSource != null && i == 0) removalWaiting = false;
                if (readErrors[i] != ex.Message) log.Write("parallelEvidenceReadIssue", "monitor", new { m.SessionIndex, exception = ex.ToString() });
                readErrors[i] = ex.Message;
            }
            var rejection = Path.Combine(logs, "bootstrap-rejection-" + process.Id + ".json");
            if (File.Exists(rejection))
            {
                var data = Contract.ReadJson<System.Text.Json.JsonElement>(rejection);
                if (data.GetProperty("pid").GetInt32() == process.Id && data.GetProperty("runId").GetString() == plan.RunId &&
                    Math.Abs((data.GetProperty("startedUtc").GetDateTimeOffset() - process.StartedUtc).TotalSeconds) < 1)
                    terminal[i] = true;
            }
            var resultPresent = File.Exists(Path.Combine(logs, m.SessionName + ".result.json"));
            if (!resultPresent && process.HasExited && !File.Exists(Path.Combine(logs, m.SessionName + ".result.json")))
            {
                log.Write("parallelProcessExitedWithoutResult", "monitor", new { m.SessionIndex, pid = process.Id, startedUtc = identities[i]?.StartedUtc, readyObserved = ready[i] });
                output.WriteLine($"[Сеанс {i + 1}, PID {process.Id}] Процесс Revit завершился до итогового файла; результаты сеанса не подтверждены. Остальные сеансы не останавливаются.");
                terminal[i] = true;
            }
            else if (resultPresent) terminal[i] = true;
        }
        void Observe(string phase)
        {
            var alive = processes.All(p => p != null && !p.HasExited);
            var pids = processes.Where(p => p != null).Select(p => p!.Id).ToArray();
            if (plan.Batch != null || count == 3) log.Write("parallelProcessesObserved", "monitor", new { phase, allAlive = alive, sessionCount = count, pids });
            else log.Write("parallelProcessesObserved", "monitor", new { phase, bothAlive = alive, pids });
        }
        void SampleResources(string eventType)
        {
            lastResource = ticks();
            var samples = new List<BackgroundResourceSample>();
            for (var i = 0; i < count; i++)
            {
                if (processes[i] == null || identities[i] == null) continue;
                try
                {
                    var sample = processes[i]!.Resource(i + 1);
                    if (sample.Pid != identities[i]!.Pid || Math.Abs((sample.StartedUtc - identities[i]!.StartedUtc).TotalSeconds) > 1)
                        throw new InvalidDataException("PID или время старта при чтении ресурсов изменились.");
                    samples.Add(sample);
                }
                catch (Exception ex) { samples.Add(new(i + 1, identities[i]!.Pid, identities[i]!.StartedUtc, null, null, null, null, ex.Message)); }
            }
            log.Write(eventType, "resources", new { samples });
        }
    }
}
