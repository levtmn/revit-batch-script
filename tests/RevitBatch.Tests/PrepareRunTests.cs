using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using RevitBatch.Core;
using RevitBatch.Launcher;

internal static class PrepareRunTests
{
    private static readonly DateTimeOffset Started = new(2026, 10, 20, 12, 13, 14, TimeSpan.FromHours(5));
    public static IEnumerable<(string Name, Func<Task> Run)> Cases()
    {
        yield return ("Preparation composes guarded list/REST/options/global names and exact snapshots without execution", () => InDirectory(async dir =>
        {
            var f = new Fixture(dir);
            var original = File.ReadAllBytes(f.List);
            var calls = 0;
            var result = await f.Run("\n1\n1\n1\n\"" + f.Root + Path.DirectorySeparatorChar + "\"\n1\n", check: (doc, settings, log, ct) =>
            {
                calls++;
                File.WriteAllText(f.List, "RSN://a/changed.rvt");
                return Task.FromResult(Checked(doc));
            });
            Check(result == 0 && calls == 1);
            var json = f.Json("prepared-plan.json"); var plan = json.GetProperty("plan");
            Check(json.GetProperty("executable").ValueKind == JsonValueKind.False);
            Check(plan.GetProperty("startedLocal").GetDateTimeOffset() == Started);
            Check(plan.GetProperty("mode").GetString() == "local" && plan.GetProperty("groups").GetArrayLength() == 2);
            var models = plan.GetProperty("groups").EnumerateArray().SelectMany(g => g.GetProperty("models").EnumerateArray()).ToArray();
            Check(models.Select(m => m.GetProperty("lineNumber").GetInt32()).SequenceEqual(new[] { 2, 3, 5 }));
            Check(models[2].GetProperty("name").GetProperty("collisionSuffix").GetString() == "_03");
            Check(original.SequenceEqual(File.ReadAllBytes(Path.Combine(f.Logs, "list.txt"))));
            Check(original.SequenceEqual(File.ReadAllBytes(Path.Combine(f.Logs, "list-attempt-001.txt"))));
            var events = f.Events();
            Check(original.SequenceEqual(Convert.FromBase64String(events.Single(e => e.Type == "runPreparationInputRead").Data.GetProperty("originalBytesBase64").GetString()!)));
            var exportedLine = f.Report().Split('\n').Single(l => l.StartsWith('{') && l.Contains("\"type\":\"runPreparationInputRead\""));
            var exported = JsonSerializer.Deserialize<DiagnosticEvent>(exportedLine, Contract.Json)!;
            Check(original.SequenceEqual(Convert.FromBase64String(exported.Data.GetProperty("originalBytesBase64").GetString()!)));
            Check(events.FindIndex(e => e.Type == "runPreparationEnvironmentChecked") < events.FindIndex(e => e.Type == "runPreparationInputRead"));
            Check(events.FindIndex(e => e.Type == "runPreparationServerChecked") < events.FindIndex(e => e.Type == "runPreparationOptions"));
            Check(events.Select(e => e.Sequence).SequenceEqual(Enumerable.Range(1, events.Count).Select(n => (long)n)));
            Check(f.Report().Contains("Подготовка задания завершена") && f.Report().Contains("prepared-plan.json"));
            Check(f.Report().Contains("Наличие моделей на сервере: проверено") && !f.Report().Contains("Нет подтверждения ready"));
            f.NoExecution();
        }));
        yield return ("Preparation preserves detach/Audit/all-workset choices and threshold warning", () => InDirectory(async dir =>
        {
            var f = new Fixture(dir); Contract.WriteJson(f.Settings, new Settings { SessionWarningThreshold = 1 });
            Check(await f.Run("\n2\n2\n2\n" + f.Root + "\n1\n") == 0);
            var plan = f.Json("prepared-plan.json").GetProperty("plan");
            Check(plan.GetProperty("mode").GetString() == "detach" && plan.GetProperty("audit").GetBoolean() && plan.GetProperty("openAllWorksets").GetBoolean());
            Check(f.Output.ToString().Contains("Модель_отсоединено_03.rvt") && f.Output.ToString().Contains("рекомендуется не более 1"));
            f.NoExecution();
        }));
        yield return ("Preparation rejects wrong build/OS before reading input or calling REST", () => InDirectory(async dir =>
        {
            foreach (var env in new[] { new PrepareRunCommand.RevitEnvironment(true, "Revit.exe", "25.0.0.1"), new(false, "Revit.exe", Contract.RevitVersion), new(true, null, null) })
            {
                var f = new Fixture(Path.Combine(dir, Guid.NewGuid().ToString("N")));
                Check(await f.Run("", inspect: _ => env, check: (_, _, _, _) => throw new Exception("REST must not run")) == 1);
                Check(!f.Output.ToString().Contains("Выберите файл со списком файлов:") && !f.Events().Any(e => e.Type == "runPreparationInputRead"));
                Check(f.Report().Contains("Требуется Revit 2025.1") && f.Json("run-preparation.json").GetProperty("outcome").GetString() == "failed");
                f.NoExecution();
            }
        }));
        yield return ("Preparation rejects invalid list then missing model before options and snapshots every attempt", () => InDirectory(async dir =>
        {
            var f = new Fixture(dir); var bad = Path.Combine(dir, "bad.txt"); File.WriteAllText(bad, "wrong");
            var calls = 0;
            Check(await f.Run(bad + "\n\n\n1\n1\n1\n" + f.Root + "\n1\n", check: (doc, _, _, _) =>
            {
                calls++; return Task.FromResult(Checked(doc, (i, _) => calls == 1 && i == 0 ? "missing" : calls == 1 ? "unverified" : "found"));
            }) == 0);
            Check(calls == 2 && f.Json("run-preparation.json").GetProperty("inputs").GetArrayLength() == 3);
            Check(File.ReadAllText(Path.Combine(f.Logs, "list-attempt-001.txt")) == "wrong");
            Check(f.Output.ToString().Contains("Модели не найдены") && !f.Output.ToString().Contains("[2] - Продолжить без проверки"));
            f.NoExecution();
        }));
        yield return ("Preparation retry rereads endpoint and planning settings while retaining accepted bytes", () => InDirectory(async dir =>
        {
            var f = new Fixture(dir); var endpoints = new List<string>(); var calls = 0;
            Check(await f.Run("\n1\n1\n1\n1\n" + f.Root + "\n1\n", check: (doc, settings, _, _) =>
            {
                endpoints.Add(settings.RestEndpointTemplate); calls++;
                if (calls == 1) Contract.WriteJson(f.Settings, settings with { RestEndpointTemplate = "http://{server}/fixed", SessionWarningThreshold = 1 });
                return Task.FromResult(Checked(doc, (_, _) => calls == 1 ? "unverified" : "found"));
            }) == 0);
            Check(endpoints.Count == 2 && endpoints[1] == "http://{server}/fixed");
            Check(f.Json("prepared-plan.json").GetProperty("plan").GetProperty("sessionWarningThreshold").GetInt32() == 1);
            Check(f.Events().Count(e => e.Type == "runPreparationEnvironmentChecked") == 3);
            f.NoExecution();
        }));
        yield return ("Preparation failed settings reread never reuses the previous REST endpoint", () => InDirectory(async dir =>
        {
            var f = new Fixture(dir); var calls = 0;
            var reader = new RepairSettingsReader("\n1\n1\n1\n1\n1\n" + f.Root + "\n1\n", () => Contract.WriteJson(f.Settings, new Settings { RestEndpointTemplate = "http://{server}/repaired" }));
            Check(await f.Run(input: reader, check: (doc, settings, _, _) =>
            {
                calls++;
                if (calls == 1) File.WriteAllText(f.Settings, "{ invalid");
                else Check(settings.RestEndpointTemplate == "http://{server}/repaired");
                return Task.FromResult(Checked(doc, (_, _) => calls == 1 ? "unverified" : "found"));
            }) == 0);
            Check(calls == 2 && f.Json("run-preparation.json").GetProperty("serverAttempts").GetArrayLength() == 3);
            Check(f.Report().Contains("Не удалось прочитать настройки")); f.NoExecution();
        }));
        yield return ("Preparation rechecks a changed Revit executable before retrying REST", () => InDirectory(async dir =>
        {
            var f = new Fixture(dir); var calls = 0;
            Check(await f.Run("\n1\n", inspect: settings => new(true, settings.RevitExePath ?? "Revit.exe", settings.RevitExePath == "wrong.exe" ? "25.0" : Contract.RevitVersion),
                check: (doc, settings, _, _) =>
                {
                    calls++; Contract.WriteJson(f.Settings, settings with { RevitExePath = "wrong.exe" });
                    return Task.FromResult(Checked(doc, (_, _) => "unverified"));
                }) == 1);
            Check(calls == 1 && f.Report().Contains("найдено: 25.0") && !f.Output.ToString().Contains("Выберите вариант открытия файлов:")); f.NoExecution();
        }));
        yield return ("Preparation bypass retains found rows and marks only unverified host in partial summary", () => InDirectory(async dir =>
        {
            var f = new Fixture(dir);
            Check(await f.Run("\n2\n1\n1\n1\n" + f.Root + "\n1\n", check: (doc, _, _, _) => Task.FromResult(Checked(doc, (_, host) => host == "b" ? "unverified" : "found"))) == 0);
            var json = f.Json("prepared-plan.json");
            Check(json.GetProperty("availabilitySummary").GetString() == "Наличие моделей на сервере: проверено частично (a — проверено; b — пропущено пользователем)");
            Check(json.GetProperty("serverCheck").GetProperty("models").EnumerateArray().Select(m => m.GetProperty("status").GetString()).SequenceEqual(new[] { "found", "found", "unverified" }));
            f.NoExecution();
        }));
        yield return ("Preparation bypass of wholly unavailable REST uses the unverified summary", () => InDirectory(async dir =>
        {
            var f = new Fixture(dir);
            Check(await f.Run("\n2\n1\n1\n1\n" + f.Root + "\n1\n", check: (doc, _, _, _) => Task.FromResult(Checked(doc, (_, _) => "unverified"))) == 0);
            Check(f.Output.ToString().Contains("Наличие моделей на сервере: не проверено (пропущено пользователем)")); f.NoExecution();
        }));
        yield return ("Preparation REST cancellation and negative confirmation never publish a prepared plan", () => InDirectory(async dir =>
        {
            foreach (var restCancel in new[] { true, false })
            {
                var f = new Fixture(Path.Combine(dir, restCancel.ToString()));
                var lines = restCancel ? "\n3\n" : "\n1\n1\n1\n" + f.Root + "\n2\n";
                Check(await f.Run(lines, check: (doc, _, _, _) => Task.FromResult(Checked(doc, (_, _) => restCancel ? "unverified" : "found"))) == 1);
                Check(!File.Exists(Path.Combine(f.Logs, "prepared-plan.json")) && f.Json("run-preparation.json").GetProperty("outcome").GetString() == "cancelled");
                Check(f.Report().Contains("Подготовка задания отменена")); f.NoExecution();
            }
        }));
        yield return ("Preparation EOF at every input stage cancels without execution or a confirmed plan", () => InDirectory(async dir =>
        {
            for (var stage = 0; stage < 6; stage++)
            {
                var f = new Fixture(Path.Combine(dir, stage.ToString()));
                var lines = new[] { "", "\n", "\n1\n", "\n1\n1\n", "\n1\n1\n1\n", "\n1\n1\n1\n" + f.Root + "\n" }[stage];
                Check(await f.Run(lines) == 1 && !File.Exists(Path.Combine(f.Logs, "prepared-plan.json")));
                Check(f.Json("run-preparation.json").GetProperty("outcome").GetString() == "cancelled"); f.NoExecution();
            }
        }));
        yield return ("Preparation repeats every invalid/empty option including server and confirmation", () => InDirectory(async dir =>
        {
            var f = new Fixture(dir);
            Check(await f.Run("\n\nwrong\n2\n\n3\n1\n0\n1\n\n1\n" + f.Root + "\n\n3\n1\n", check: (doc, _, _, _) => Task.FromResult(Checked(doc, (_, _) => "unverified"))) == 0);
            Check(f.Output.ToString().Contains("Введите 1, 2 или 3.") && f.Output.ToString().Contains("Введите 1 или 2.")); f.NoExecution();
        }));
        yield return ("Preparation rejects overlong root then reuses accepted preference on the next command", () => InDirectory(async dir =>
        {
            var f = new Fixture(dir); var longRoot = Path.Combine(f.Root, new string('r', 170)); Directory.CreateDirectory(longRoot);
            Check(await f.Run("\n1\n1\n1\n" + longRoot + "\n" + f.Root + "\n1\n") == 0);
            Check(f.Output.ToString().Contains("Пути результатов не приняты") && f.Json("run-preparation.json").GetProperty("pathAttempts").GetArrayLength() == 2);
            Check(Contract.ReadJson<OutputFolderPreferences>(Path.Combine(f.Profile, "preferences.json")).OutputDirectory == f.Root);
            Check(!Directory.EnumerateFileSystemEntries(longRoot).Any());
            Check(await f.Run("\n1\n1\n1\n\n1\n") == 0 && f.Output.ToString().Contains("Последняя папка:"));
            Check(!Directory.EnumerateDirectories(f.Root, "Revit_Batch_*").Any());
        }));
        yield return ("Preparation rejects incomplete/reordered/unknown REST results instead of publishing a partial plan", () => InDirectory(async dir =>
        {
            foreach (var kind in new[] { "missingRow", "reordered", "unknown" })
            {
                var f = new Fixture(Path.Combine(dir, kind));
                Check(await f.Run("\n", check: (doc, _, _, _) =>
                {
                    var rows = Checked(doc).Models;
                    return Task.FromResult(new ListServerCheckResult(kind == "missingRow" ? rows[..^1] : kind == "reordered" ? rows.Reverse().ToArray() : rows.Select(r => r with { Status = "bad" }).ToArray()));
                }) == 1);
                Check(f.Report().Contains("Результат REST не соответствует") && !File.Exists(Path.Combine(f.Logs, "prepared-plan.json"))); f.NoExecution();
            }
        }));
        yield return ("Preparation cancels a blocked input promptly and persists cancellation", () => InDirectory(async dir =>
        {
            var f = new Fixture(dir); using var stop = new CancellationTokenSource(); using var input = new BlockingReader();
            var run = Task.Run(() => f.Run(input: input, token: stop.Token));
            await input.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5)); stop.Cancel();
            try { Check(await run.WaitAsync(TimeSpan.FromSeconds(5)) == 1); }
            finally { input.Release.Set(); }
            Check(f.Json("run-preparation.json").GetProperty("outcome").GetString() == "cancelled"); f.NoExecution();
        }));
        yield return ("Preparation cancellation reaches REST and prevents later options", () => InDirectory(async dir =>
        {
            var f = new Fixture(dir); using var stop = new CancellationTokenSource(); var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var run = f.Run("\n", token: stop.Token, check: async (_, _, _, token) => { entered.SetResult(); await Task.Delay(Timeout.Infinite, token); throw new Exception("unreachable"); });
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5)); stop.Cancel();
            Check(await run.WaitAsync(TimeSpan.FromSeconds(5)) == 1);
            Check(!f.Output.ToString().Contains("Выберите вариант открытия файлов:")); f.NoExecution();
        }));
        yield return ("REST external cancellation aborts real HTTP response body instead of becoming an unverified result", () => InDirectory(async dir =>
        {
            using var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            using var stop = new CancellationTokenSource();
            var log = new EventWriter(dir, Guid.NewGuid().ToString("N"), "cancel-http");
            var request = RestProbe.RequestDetailed(new Settings { ServerHosts = ["127.0.0.1"], RestEndpointTemplate = $"http://127.0.0.1:{port}/service", RestTimeoutSeconds = 60 },
                "127.0.0.1", "serverProperties", log, cancellationToken: stop.Token);
            using var peer = await listener.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(5));
            var stream = peer.GetStream(); using var reader = new StreamReader(stream, leaveOpen: true);
            while (!string.IsNullOrEmpty(await reader.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(5)))) { }
            await stream.WriteAsync(Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Length: 999\r\n\r\n{"));
            await stream.FlushAsync(); stop.Cancel();
            try { await request.WaitAsync(TimeSpan.FromSeconds(5)); throw new Exception("HTTP must be cancelled"); }
            catch (OperationCanceledException) { }
        }));
        yield return ("Preparation redacts invalid endpoint credentials from both events and combined TXT", () => InDirectory(async dir =>
        {
            var f = new Fixture(dir); Contract.WriteJson(f.Settings, new Settings { RestEndpointTemplate = "http://user:secret-marker@{server}/service?token=secret-marker" });
            Check(await f.Run("\n2\n1\n1\n1\n" + f.Root + "\n1\n", check: (doc, _, _, _) => Task.FromResult(Checked(doc, (_, _) => "unverified"))) == 0);
            Check(!f.Report().Contains("secret-marker") && !File.ReadAllText(Path.Combine(f.Logs, "run-preparation.events.jsonl")).Contains("secret-marker")); f.NoExecution();
        }));
        yield return ("Preparation interruption exports an unfinished state without inventing ready or model success", () => InDirectory(async dir =>
        {
            var f = new Fixture(dir); Check(await f.Run("\n1\n1\n1\n" + f.Root + "\n1\n") == 0);
            var path = Path.Combine(f.Logs, "run-preparation.events.jsonl");
            File.WriteAllLines(path, File.ReadAllLines(path).Where(l => !l.Contains("runPreparationCompleted")));
            var report = File.ReadAllText(ReportExporter.Export(f.Job));
            Check(report.Contains("Подготовка задания не завершена") && !report.Contains("Нет подтверждения ready")); f.NoExecution();
        }));
    }

    private static ListServerCheckResult Checked(BatchListDocument doc, Func<int, string, string>? status = null) => new(doc.Groups
        .SelectMany(g => g.Models.Select(m => (g.SessionIndex, Model: m))).Select((m, i) => new ListModelCheck(m.SessionIndex, m.Model.LineNumber,
            m.Model.SourcePath, status?.Invoke(i, RsnPath.Parse(m.Model.SourcePath).Host) ?? "found", "test reason")).ToArray());
    private sealed class Fixture
    {
        public string DirectoryPath, List, Root, Settings, Profile;
        public StringWriter Output = new();
        public Fixture(string dir)
        {
            DirectoryPath = dir; Directory.CreateDirectory(dir);
            List = Path.Combine(dir, "Список — пример.txt"); Root = Path.Combine(dir, "Результаты — тест"); Directory.CreateDirectory(Root);
            Settings = Path.Combine(dir, "settings.json"); Profile = Path.Combine(dir, "profile");
            File.WriteAllText(List, "# comment\nRSN://a/A/Модель.rvt\nRSN://a/B/Модель.rvt\n\nRSN://b/C/Модель.rvt");
            Contract.WriteJson(Settings, new Settings());
        }
        public string Job => Directory.GetDirectories(Path.Combine(DirectoryPath, "logs")).OrderByDescending(Directory.GetCreationTimeUtc).First();
        public string Logs => Path.Combine(Job, "_logs");
        public JsonElement Json(string name) => Contract.ReadJson<JsonElement>(Path.Combine(Logs, name));
        public List<DiagnosticEvent> Events() => EventReader.Read(Path.Combine(Logs, "run-preparation.events.jsonl")).Events.ToList();
        public string Report() => File.ReadAllText(Directory.GetFiles(Job, "RevitBatch_Diagnostic_*.txt").Single());
        public Task<int> Run(string lines = "", Func<Settings, PrepareRunCommand.RevitEnvironment>? inspect = null,
            Func<BatchListDocument, Settings, EventWriter, CancellationToken, Task<ListServerCheckResult>>? check = null,
            TextReader? input = null, CancellationToken token = default) => PrepareRunCommand.Run(null, input ?? new StringReader(lines), Output,
                Path.Combine(DirectoryPath, "logs"), List, Settings, Profile, Started,
                inspect ?? (_ => new(true, "Revit.exe", Contract.RevitVersion)), check ?? ((doc, _, _, _) => Task.FromResult(Checked(doc))), token);
        public void NoExecution()
        {
            Check(!Directory.EnumerateFileSystemEntries(Root).Any());
            Check(!Directory.GetFiles(Logs, "*.manifest.json").Any() && !Directory.GetFiles(Logs, "*.pid.json").Any());
            Check(!File.Exists(Path.Combine(Logs, "parallel-plan.json")) && !Events().Any(e => e.Type is "processStarted" or "apiStarting"));
        }
    }
    private sealed class RepairSettingsReader(string lines, Action repair) : StringReader(lines)
    {
        private int reads;
        public override string? ReadLine() { if (++reads == 3) repair(); return base.ReadLine(); }
    }
    private sealed class BlockingReader : TextReader
    {
        public readonly TaskCompletionSource Entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public readonly ManualResetEventSlim Release = new();
        public override string? ReadLine() { Entered.SetResult(); Release.Wait(); return null; }
    }
    private static async Task InDirectory(Func<string, Task> action)
    {
        var dir = Path.Combine(Path.GetTempPath(), "RevitBatch-preparation-tests-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try { await action(dir); } finally { Directory.Delete(dir, true); }
    }
    private static void Check(bool value) { if (!value) throw new Exception("Preparation assertion failed."); }
}
