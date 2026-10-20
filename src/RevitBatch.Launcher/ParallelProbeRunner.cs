using System.Diagnostics;
using RevitBatch.Core;

namespace RevitBatch.Launcher;

internal interface IProbeProcess : IDisposable
{
    int Id { get; }
    DateTimeOffset StartedUtc { get; }
    bool HasExited { get; }
}

internal sealed class NativeProbeProcess(Process process) : IProbeProcess
{
    public int Id => process.Id;
    public DateTimeOffset StartedUtc => new(process.StartTime.ToUniversalTime());
    public bool HasExited => process.HasExited;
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
        if (readinessSeconds < 1 || manifests.Length != 2 || manifests.Select(m => m.Token).Distinct().Count() != 2)
            throw new InvalidDataException("Неверные параметры запуска двух сеансов.");
        foreach (var m in manifests) m.Validate(m.Token, Contract.BuildId, Path.Combine(m.LogsDirectory, m.SessionName + ".manifest.json"));
        if (!manifests.Select(m => m.SessionIndex).SequenceEqual(new[] { 1, 2 })) throw new InvalidDataException("Неверный порядок сеансов.");
        ticks ??= () => Environment.TickCount64;
        pause ??= () => Task.Delay(250);
        start ??= (m, path) =>
        {
            var command = StartInfo(exe, m, path);
            return new NativeProbeProcess(Process.Start(command) ?? throw new IOException("Process.Start не вернул процесс."));
        };
        IProbeProcess?[] processes = new IProbeProcess?[2];
        bool[] attempted = new bool[2], terminal = new bool[2], ready = new bool[2];
        long[] printed = new long[2];
        string?[] readErrors = new string?[2];
        long firstStarted = 0;
        var timeoutReported = false;
        var logs = Path.Combine(plan.RunDirectory, "_logs");
        try
        {
            if (!stop.IsCancellationRequested) Start(0);
            while (true)
            {
                if (stop.IsCancellationRequested)
                {
                    log.Write("parallelMonitoringStopped", "monitor", new { reason = "Launcher закрывается; ранее запущенные Revit продолжают работу", attempted });
                    output.WriteLine("Наблюдение остановлено. Ранее запущенные Revit продолжают работу; новые сеансы не запускаются.");
                    break;
                }
                for (var i = 0; i < 2; i++) Poll(i);
                if (!attempted[1] && (processes[0] == null || ParallelProbePlan.MayStartSecond(ticks() - firstStarted, ready[0], terminal[0] || processes[0]!.HasExited, readinessSeconds)))
                {
                    if (!ready[0] && processes[0] != null && !timeoutReported)
                    {
                        log.Write("parallelReadinessReleased", "startup", new { readinessSeconds, firstExited = processes[0]!.HasExited });
                        output.WriteLine("[Сеанс 1] Ожидание готовности завершено для запуска второго сеанса. Работающий Revit не останавливается.");
                        timeoutReported = true;
                    }
                    if (!stop.IsCancellationRequested) { Start(1); Observe("secondStarted"); }
                }
                if (attempted.All(x => x) && terminal.All(x => x)) { Observe("completed"); break; }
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
                if (i == 0) firstStarted = ticks();
                identity = new ProcessIdentity(processes[i]!.Id, processes[i]!.StartedUtc);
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
                    if (e.Sequence <= printed[i]) continue;
                    var model = plan.Queued && e.Data.TryGetProperty("modelIndex", out var mi) && mi.ValueKind == System.Text.Json.JsonValueKind.Number ? $" {mi.GetInt32()}/2" : "";
                    output.WriteLine($"[Сеанс {i + 1}]{model} {e.Stage}: {(e.Type == "awaitingUser" ? "Ожидает ответа пользователя" : e.Type)}");
                    printed[i] = e.Sequence;
                }
                readErrors[i] = null;
            }
            catch (Exception ex)
            {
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
            if (File.Exists(Path.Combine(logs, m.SessionName + ".result.json")) || process.HasExited) terminal[i] = true;
        }
        void Observe(string phase) => log.Write("parallelProcessesObserved", "monitor", new { phase,
            bothAlive = processes.All(p => p != null && !p.HasExited), pids = processes.Where(p => p != null).Select(p => p!.Id).ToArray() });
    }
}
