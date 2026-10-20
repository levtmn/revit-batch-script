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
        var count = plan.SessionCount;
        if (readinessSeconds < 1 || manifests.Length != count || manifests.Select(m => m.Token).Distinct().Count() != count)
            throw new InvalidDataException("Неверные параметры запуска параллельных сеансов.");
        foreach (var m in manifests) m.Validate(m.Token, Contract.BuildId, Path.Combine(m.LogsDirectory, m.SessionName + ".manifest.json"));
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
        long[] printed = new long[count], startedAt = new long[count];
        string?[] readErrors = new string?[count];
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
                for (var i = 0; i < count; i++) Poll(i);
                var next = Array.FindIndex(attempted, a => !a);
                if (next > 0 && (processes[next - 1] == null || ParallelProbePlan.MayStartSecond(ticks() - startedAt[next - 1], ready[next - 1], terminal[next - 1] || processes[next - 1]!.HasExited, readinessSeconds)))
                {
                    if (!ready[next - 1] && processes[next - 1] != null)
                    {
                        log.Write("parallelReadinessReleased", "startup", new { sessionIndex = next, nextSessionIndex = next + 1, readinessSeconds, firstExited = processes[next - 1]!.HasExited });
                        output.WriteLine($"[Сеанс {next}] Ожидание готовности завершено для запуска сеанса {next + 1}. Работающий Revit не останавливается.");
                    }
                    if (!stop.IsCancellationRequested) { Start(next); Observe(next == 1 ? "secondStarted" : "thirdStarted"); }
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
                startedAt[i] = ticks();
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
        void Observe(string phase)
        {
            var alive = processes.All(p => p != null && !p.HasExited);
            var pids = processes.Where(p => p != null).Select(p => p!.Id).ToArray();
            if (count == 3) log.Write("parallelProcessesObserved", "monitor", new { phase, allAlive = alive, sessionCount = count, pids });
            else log.Write("parallelProcessesObserved", "monitor", new { phase, bothAlive = alive, pids });
        }
    }
}
