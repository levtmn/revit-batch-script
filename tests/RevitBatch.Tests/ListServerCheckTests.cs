using System.Net;
using System.Net.Sockets;
using System.Text;
using RevitBatch.Core;
using RevitBatch.Launcher;

internal static class ListServerCheckTests
{
    public static IEnumerable<(string Name, Func<Task> Run)> Cases()
    {
        yield return ("List REST preserves file order, groups, case-insensitive folders and ModelSize across servers", () => InDirectory(async dir =>
        {
            var doc = Parse("RSN://a/Test/x.rvt\nRSN://b/z.rvt\n\nRSN://A/test/y.RVT");
            var calls = new List<string>();
            var result = await ListServerCheck.Check(doc, new(), Log(dir), (host, path) =>
            {
                calls.Add(host + "/" + path);
                return Task.FromResult(Ok(path == "serverProperties" ? "{}" : "\uFEFF{\"Models\":[{\"Name\":\"X.RVT\",\"ModelSize\":123},{\"Name\":\"Y.rvt\"},{\"Name\":\"z.rvt\"}],\"Folders\":[]}"));
            });
            Check(calls.SequenceEqual(new[] { "a/serverProperties", "a/Test/contents", "b/serverProperties", "b/|/contents" }));
            Check(!result.HasMissing && !result.HasUnverified && result.Models.Select(m => m.LineNumber).SequenceEqual(new[] { 1, 2, 4 }));
            Check(result.Models.Select(m => m.SessionIndex).SequenceEqual(new[] { 1, 1, 2 }) && result.Models[0].ModelSize == 123);
            Check(result.AcceptedSummary() == "Наличие моделей на сервере: проверено");
        }));
        yield return ("Model absent or represented only by a folder is missing without ancestor queries", () => CheckRoutes("RSN://a/Test/x.rvt", new()
        {
            ["serverProperties"] = Ok("{}"), ["Test/contents"] = Ok("{\"Models\":[],\"Folders\":[{\"Name\":\"x.rvt\"}]}")
        }, r => Check(r.HasMissing && r.Models[0].Reason == "модель отсутствует в Models"), "serverProperties", "Test/contents"));
        yield return ("404 climbs only ancestors, confirms absent folder, reuses shared listings", () => CheckRoutes("RSN://a/A/B/x.rvt\nRSN://a/a/b/y.rvt\nRSN://a/A/C/z.rvt", new()
        {
            ["serverProperties"] = Ok("{}"), ["A|B/contents"] = Error(404), ["A|C/contents"] = Error(404),
            ["A/contents"] = Error(404), ["|/contents"] = Ok("{\"Folders\":[]}")
        }, r => Check(r.Models.All(m => m.Status == "missing" && m.Reason == "папка не найдена")), "serverProperties", "A|B/contents", "A/contents", "|/contents", "A|C/contents"));
        yield return ("404 with existing parent entry stays unverified, including case differences", () => CheckRoutes("RSN://a/A/B/x.rvt", new()
        {
            ["serverProperties"] = Ok("{}"), ["A|B/contents"] = Error(404), ["A/contents"] = Ok("{\"Folders\":[{\"Name\":\"b\"}]}")
        }, r => Check(!r.HasMissing && r.HasUnverified), "serverProperties", "A|B/contents", "A/contents"));
        yield return ("Wrong endpoint/root 404 cannot establish a missing folder or root model", () => InDirectory(async dir =>
        {
            foreach (var path in new[] { "RSN://a/A/B/x.rvt", "RSN://a/x.rvt" })
            {
                var result = await ListServerCheck.Check(Parse(path), new(), Log(dir), (_, resource) => Task.FromResult(resource == "serverProperties" ? Ok("{}") : Error(404)));
                Check(!result.HasMissing && result.HasUnverified);
            }
        }));
        yield return ("HTTP errors, malformed models and malformed ancestors never prove absence", () => InDirectory(async dir =>
        {
            foreach (var reply in new[] { Error(400), Error(401), Error(403), Error(500), new RestReply(null, null, "timeout"), Ok("[]"), Ok("not json"), Ok("{}"), Ok("{\"Models\":[{\"Name\":5}]}"), Ok("{\"Models\":[{}]}"), Ok("{\"Models\":[null]}"), Ok("{\"Models\":null}") })
            {
                var calls = new List<string>();
                var result = await ListServerCheck.Check(Parse("RSN://a/Test/x.rvt"), new(), Log(dir), (_, path) => { calls.Add(path); return Task.FromResult(path == "serverProperties" ? Ok("{}") : reply); });
                Check(result.HasUnverified && !result.HasMissing && calls.Count == 2 && result.Models[0].Reason != null);
            }
            var malformed = await ListServerCheck.Check(Parse("RSN://a/Test/x.rvt"), new(), Log(dir), (_, path) => Task.FromResult(path == "serverProperties" ? Ok("{}") : path == "Test/contents" ? Error(404) : Ok("{\"Folders\":[{}]}")));
            Check(malformed.HasUnverified && !malformed.HasMissing);
        }));
        yield return ("Failed/malformed liveness stops folder queries for that host only", () => InDirectory(async dir =>
        {
            foreach (var alive in new[] { Error(401), Ok("null"), Ok("not json") })
            {
                var calls = new List<string>();
                var result = await ListServerCheck.Check(Parse("RSN://a/Test/x.rvt\nRSN://b/y.rvt"), new(), Log(dir), (host, path) =>
                { calls.Add(host + "/" + path); return Task.FromResult(host == "a" ? alive : Ok(path == "serverProperties" ? "{}" : "{\"Models\":[{\"Name\":\"y.rvt\"}]}")); });
                Check(result.Models[0].Status == "unverified" && result.Models[1].Status == "found" && !calls.Contains("a/Test/contents"));
            }
        }));
        yield return ("REST encodes Unicode, percent, hash and space separately, retaining only level separators", () => CheckRoutes("RSN://a/Тест A/100%#&/x.rvt", new()
        {
            ["serverProperties"] = Ok("{}"), [Uri.EscapeDataString("Тест A") + "|" + Uri.EscapeDataString("100%#&") + "/contents"] = Ok("{\"Models\":[{\"Name\":\"x.rvt\"}]}")
        }, r => Check(!r.HasUnverified), "serverProperties", Uri.EscapeDataString("Тест A") + "|" + Uri.EscapeDataString("100%#&") + "/contents"));
        yield return ("Retry reloads settings, retains single input snapshot and boot log in exported TXT", () => InDirectory(async dir =>
        {
            var input = Path.Combine(dir, "list.txt"); File.WriteAllText(input, "RSN://a/Test/x.rvt");
            var original = File.ReadAllBytes(input);
            var settingsPath = Path.Combine(dir, "settings.json"); Contract.WriteJson(settingsPath, new Settings { RestEndpointTemplate = "http://a/wrong" });
            var boot = Path.Combine(dir, "boot.log"); File.WriteAllText(boot, "BOOT_LIST_SERVER_SENTINEL");
            var prior = Environment.GetEnvironmentVariable("REVIT_BATCH_BOOT_LOG"); Environment.SetEnvironmentVariable("REVIT_BATCH_BOOT_LOG", boot);
            try
            {
                var calls = 0; var output = new StringWriter();
                var code = await ListServerCheckCommand.Run(input, new StringReader("\ninvalid\n1\n"), output, Path.Combine(dir, "jobs"), settingsPath: settingsPath, check: (doc, settings, _) =>
                {
                    calls++; Check(doc.OriginalBytes!.SequenceEqual(original));
                    if (calls == 1)
                    {
                        Check(settings.RestEndpointTemplate.EndsWith("wrong")); File.WriteAllText(input, "changed during retry");
                        Contract.WriteJson(settingsPath, settings with { RestEndpointTemplate = "http://a/fixed" });
                        return Task.FromResult(Result(doc, "unverified", "endpoint unavailable"));
                    }
                    Check(settings.RestEndpointTemplate.EndsWith("fixed")); return Task.FromResult(Result(doc, "found"));
                });
                Check(code == 0 && calls == 2 && output.ToString().Contains("Введите 1, 2 или 3."));
                var job = Directory.GetDirectories(Path.Combine(dir, "jobs")).Single();
                Check(File.ReadAllBytes(Path.Combine(job, "_logs", "list.txt")).SequenceEqual(original));
                var report = File.ReadAllText(Directory.GetFiles(job, "*.txt").Single());
                Check(report.Contains("BOOT_LIST_SERVER_SENTINEL") && report.Contains("list-server-check.json") && report.Contains("verified") && !report.Contains("Нет подтверждения ready"));
                Check(Directory.GetFiles(Path.Combine(job, "_logs"), "list-attempt-*.txt").Length == 1);
            }
            finally { Environment.SetEnvironmentVariable("REVIT_BATCH_BOOT_LOG", prior); }
        }));
        yield return ("Malformed settings are retryable and reread without requesting or modifying models", () => InDirectory(async dir =>
        {
            var list = Path.Combine(dir, "input.txt"); File.WriteAllText(list, "RSN://a/x.rvt");
            var settings = Path.Combine(dir, "settings.json"); File.WriteAllText(settings, "bad json"); var output = new StringWriter();
            var code = await ListServerCheckCommand.Run(list, new StringReader("2\n"), output, Path.Combine(dir, "jobs"), settingsPath: settings,
                check: (_, _, _) => throw new Exception("must not request REST"));
            Check(code == 0 && output.ToString().Contains("не проверено (пропущено пользователем)") && output.ToString().Contains("Не удалось прочитать настройки"));
            File.WriteAllText(settings, "{\"restEndpointTemplate\":null}");
            output = new StringWriter();
            Check(await ListServerCheckCommand.Run(list, new StringReader("3\n"), output, Path.Combine(dir, "null-jobs"), settingsPath: settings) == 1);
            Check(output.ToString().Contains("не могут иметь значение null"));
        }));
        yield return ("Confirmed missing wins over bypass, retries list and preserves attempted snapshots", () => InDirectory(async dir =>
        {
            var first = Path.Combine(dir, "first.txt"); var second = Path.Combine(dir, "second.txt");
            File.WriteAllText(first, "RSN://a/x.rvt\nRSN://b/y.rvt"); File.WriteAllText(second, "RSN://a/z.rvt");
            var settings = Path.Combine(dir, "settings.json"); Contract.WriteJson(settings, new Settings()); var output = new StringWriter(); var calls = 0;
            var code = await ListServerCheckCommand.Run(first, new StringReader(second + "\n"), output, Path.Combine(dir, "jobs"), settingsPath: settings, check: (doc, _, _) =>
            {
                calls++;
                return Task.FromResult(calls == 1 ? new ListServerCheckResult([new(1, 1, "RSN://a/x.rvt", "missing", "папка не найдена"), new(1, 2, "RSN://b/y.rvt", "unverified", "HTTP 403")]) : Result(doc, "found"));
            });
            Check(code == 0 && calls == 2 && output.ToString().Contains("(папка не найдена)") && !output.ToString().Contains("[2] - Продолжить без проверки"));
            var job = Directory.GetDirectories(Path.Combine(dir, "jobs")).Single();
            Check(Directory.GetFiles(Path.Combine(job, "_logs"), "list-attempt-*.txt").Length == 2);
        }));
        yield return ("Invalid list never reaches REST and Enter selects the safe test fixture on retry", () => InDirectory(async dir =>
        {
            var list = Path.Combine(dir, "input.txt"); File.WriteAllText(list, "not RSN"); var good = Path.Combine(dir, "good.txt"); File.WriteAllText(good, "RSN://a/x.rvt");
            var settings = Path.Combine(dir, "settings.json"); Contract.WriteJson(settings, new Settings()); var output = new StringWriter(); var calls = 0;
            var code = await ListServerCheckCommand.Run(list, new StringReader("\n"), output, Path.Combine(dir, "jobs"), good, settings, (doc, _, _) => { calls++; return Task.FromResult(Result(doc, "found")); });
            Check(code == 0 && calls == 1 && output.ToString().Contains("строка 1:"));
        }));
        yield return ("Explicit bypass retains found and unverified models and records a partial summary", () => InDirectory(async dir =>
        {
            var doc = Parse("RSN://a/x.rvt\nRSN://b/y.rvt");
            var list = Path.Combine(dir, "list.txt"); File.WriteAllBytes(list, doc.OriginalBytes!);
            var settings = Path.Combine(dir, "settings.json"); Contract.WriteJson(settings, new Settings()); var output = new StringWriter();
            var code = await ListServerCheckCommand.Run(list, new StringReader("2\n"), output, Path.Combine(dir, "jobs"), settingsPath: settings,
                check: (_, _, _) => Task.FromResult(new ListServerCheckResult([new(1, 1, "RSN://a/x.rvt", "found", null), new(1, 2, "RSN://b/y.rvt", "unverified", "HTTP 403")])));
            Check(code == 0 && output.ToString().Contains("проверено частично (a — проверено; b — пропущено пользователем)"));
            var job = Directory.GetDirectories(Path.Combine(dir, "jobs")).Single();
            var report = File.ReadAllText(Directory.GetFiles(job, "*.txt").Single()); Check(report.Contains("acceptedWithoutFullCheck") && report.Contains("listServerCheckChoice"));
        }));
        yield return ("Cancellation, EOF and interrupted export cannot claim successful server validation", () => InDirectory(async dir =>
        {
            var list = Path.Combine(dir, "list.txt"); File.WriteAllText(list, "RSN://a/x.rvt"); var settings = Path.Combine(dir, "settings.json"); Contract.WriteJson(settings, new Settings());
            foreach (var answer in new[] { "3\n", "" })
            {
                var jobs = Path.Combine(dir, Guid.NewGuid().ToString("N")); var output = new StringWriter();
                Check(await ListServerCheckCommand.Run(list, new StringReader(answer), output, jobs, settingsPath: settings, check: (doc, _, _) => Task.FromResult(Result(doc, "unverified", "unavailable"))) == 1);
                var job = Directory.GetDirectories(jobs).Single(); Check(!File.Exists(Path.Combine(job, "_logs", "list.txt")));
                Check(File.ReadAllText(Directory.GetFiles(job, "*.txt").Single()).Contains("отменена без принятого результата"));
            }
            var events = Log(dir); events.Write("listServerCheckStarting", "REST");
            Check(ReportExporter.Describe(EventReader.Read(events.PrimaryPath).Events).Contains("не завершена"));
        }));
        yield return ("REST transport records status, distinct request IDs and anonymous headers; redirects are not followed", () => Wire(async (settings, events, reply) =>
        {
            var first = await RestProbe.RequestDetailed(settings, "localhost", "serverProperties", events, true);
            Check(first.Status == 200 && first.Body == "{}" && first.Error == null);
            var second = await RestProbe.RequestDetailed(settings, "localhost", "redirect", events, true);
            Check(second.Status == 302 && second.Body == null && second.Error!.Contains("302"));
            var starts = EventReader.Read(events.PrimaryPath).Events.Where(e => e.Type == "restStarting").ToArray();
            Check(starts.Length == 2 && starts.All(e => e.Data.GetProperty("authentication").GetString() == "anonymous"));
            Check(starts[0].Data.GetProperty("operationId").GetString() != starts[1].Data.GetProperty("operationId").GetString());
        }, new[] { (200, "{}"), (302, "redirect") }));
        yield return ("Only explicit credential host enables Windows policy, endpoint overrides match case-insensitively", () => Wire(async (settings, events, _) =>
        {
            var configured = settings with { RestEndpointTemplate = "http://localhost:1/wrong", RestEndpointTemplates = new() { ["LOCALHOST"] = settings.RestEndpointTemplate }, RestCredentialHosts = ["LOCALHOST"] };
            Check((await RestProbe.RequestDetailed(configured, "localhost", "serverProperties", events, true)).Status == 200);
            Check((await RestProbe.RequestDetailed(configured, "localhost", "serverProperties", events)).Status == 200);
            var starts = EventReader.Read(events.PrimaryPath).Events.Where(e => e.Type == "restStarting").ToArray();
            Check(starts[0].Data.GetProperty("authentication").GetString() == "windows-default" && starts[1].Data.GetProperty("authentication").GetString() == "anonymous");
        }, new[] { (200, "{}"), (200, "{}") }));
        yield return ("Untrusted hosts, endpoint authority changes, secrets and unsupported schemes fail before HTTP", () => InDirectory(async dir =>
        {
            var events = Log(dir);
            foreach (var template in new[] { "http://elsewhere/api", "file:///tmp/api", "http://SECRET:password@localhost/api", "http://localhost/api?secret=SECRET", "http://localhost/api#SECRET", "bad URI" })
            {
                var reply = await RestProbe.RequestDetailed(new Settings { ServerHosts = ["localhost"], RestEndpointTemplate = template, RestCredentialHosts = ["localhost"] }, "localhost", "serverProperties", events, true);
                Check(reply.Status == null && reply.Error != null);
            }
            Check((await RestProbe.RequestDetailed(new Settings { ServerHosts = [] }, "localhost", "serverProperties", events, true)).Status == null);
            var read = EventReader.Read(events.PrimaryPath).Events;
            Check(read.All(e => e.Type == "restFailed") && !File.ReadAllText(events.PrimaryPath).Contains("SECRET"));
        }));
        yield return ("Complete list diagnostic performs only liveness and one folder GET, exporting native HTTP evidence", () => Wire(async (settings, events, _) =>
        {
            await InDirectory(async dir =>
            {
                var list = Path.Combine(dir, "list.txt"); File.WriteAllText(list, "RSN://localhost/Test/x.rvt\n\nRSN://LOCALHOST/test/y.RVT");
                var settingsPath = Path.Combine(dir, "settings.json"); Contract.WriteJson(settingsPath, settings); var output = new StringWriter();
                Check(await ListServerCheckCommand.Run(list, new StringReader(""), output, Path.Combine(dir, "jobs"), settingsPath: settingsPath) == 0);
                var job = Directory.GetDirectories(Path.Combine(dir, "jobs")).Single(); var report = File.ReadAllText(Directory.GetFiles(job, "*.txt").Single());
                Check(output.ToString().Contains("проверено") && output.ToString().Contains("Групп: 2; моделей: 2"));
                Check(report.Contains("restReturned") && report.Contains("ModelSize") && report.Contains("123456") && !report.Contains("processStarted"));
                var rows = EventReader.Read(Path.Combine(job, "_logs", "list-server-check.events.jsonl")).Events;
                Check(rows.Count(e => e.Type == "restStarting") == 2 && rows.Count(e => e.Type == "listModelChecked") == 2);
            });
        }, new[] { (200, "{\"MachineName\":\"LOCALHOST\",\"ServerRoles\":[0,1,2]}"), (200, "{\"Models\":[{\"Name\":\"x.rvt\",\"ModelSize\":123456},{\"Name\":\"y.rvt\"}],\"Folders\":[]}") }));
        yield return ("List diagnostic excludes accidental endpoint secrets from events, JSON and TXT", () => InDirectory(async dir =>
        {
            var list = Path.Combine(dir, "list.txt"); File.WriteAllText(list, "RSN://localhost/x.rvt");
            var settings = Path.Combine(dir, "settings.json"); Contract.WriteJson(settings, new Settings { ServerHosts = ["localhost"], RestEndpointTemplate = "http://SECRET:password@localhost/api", RestEndpointTemplates = new() { ["other"] = "http://other/api?secret=SECRET" } });
            var jobs = Path.Combine(dir, "jobs");
            Check(await ListServerCheckCommand.Run(list, new StringReader("3\n"), new StringWriter(), jobs, settingsPath: settings) == 1);
            Check(Directory.GetFiles(jobs, "*", SearchOption.AllDirectories).All(p => !File.ReadAllText(p).Contains("SECRET")));
        }));
        yield return ("Oversized REST body remains unverified with a bounded transport error", () => Wire(async (settings, events, _) =>
        {
            var reply = await RestProbe.RequestDetailed(settings, "localhost", "serverProperties", events);
            Check(reply.Status == null && reply.Body == null && reply.Error!.Contains("4 MiB"));
        }, new[] { (200, new string('x', 4 * 1024 * 1024 + 1)) }));
    }

    private static BatchListDocument Parse(string text) => BatchListParser.Parse(Encoding.UTF8.GetBytes(text), "test.txt");
    private static RestReply Ok(string body) => new(200, body, null);
    private static RestReply Error(int status) => new(status, null, "HTTP " + status);
    private static EventWriter Log(string dir) => new(dir, Guid.NewGuid().ToString("N"), "list-rest-tests");
    private static ListServerCheckResult Result(BatchListDocument doc, string status, string? reason = null) => new(doc.Groups.SelectMany(g => g.Models.Select(m => new ListModelCheck(g.SessionIndex, m.LineNumber, m.SourcePath, status, reason))).ToArray());
    private static void Check(bool value) { if (!value) throw new Exception("Assertion failed"); }
    private static async Task InDirectory(Func<string, Task> action)
    {
        var dir = Path.Combine(Path.GetTempPath(), "revitbatch-tests", Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try { await action(dir); } finally { Directory.Delete(dir, true); }
    }
    private static Task CheckRoutes(string text, Dictionary<string, RestReply> routes, Action<ListServerCheckResult> assertion, params string[] expected) => InDirectory(async dir =>
    {
        var calls = new List<string>();
        var result = await ListServerCheck.Check(Parse(text), new(), Log(dir), (_, path) => { calls.Add(path); return Task.FromResult(routes[path]); });
        Check(calls.SequenceEqual(expected)); assertion(result);
    });
    private static Task Wire(Func<Settings, EventWriter, int, Task> test, (int Status, string Body)[] replies) => InDirectory(async dir =>
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start(); var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var serve = Task.Run(async () =>
        {
            foreach (var reply in replies)
            {
                using var client = await listener.AcceptTcpClientAsync(timeout.Token); using var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.ASCII, false, 1024, true);
                Check((await reader.ReadLineAsync(timeout.Token))!.StartsWith("GET /api/"));
                var headers = new List<string>(); string? line;
                while (!string.IsNullOrEmpty(line = await reader.ReadLineAsync(timeout.Token))) headers.Add(line);
                Check(!headers.Any(h => h.StartsWith("Authorization:", StringComparison.OrdinalIgnoreCase)));
                Check(headers.Any(h => h.StartsWith("User-Name:")) && headers.Any(h => h.StartsWith("User-Machine-Name:")) && headers.Any(h => h.StartsWith("Operation-GUID:")));
                var bytes = Encoding.UTF8.GetBytes(reply.Body);
                var header = Encoding.ASCII.GetBytes($"HTTP/1.1 {reply.Status} Test\r\nContent-Length: {bytes.Length}\r\nConnection: close\r\nLocation: http://127.0.0.1:1/must-not-follow\r\n\r\n");
                await stream.WriteAsync(header, timeout.Token); await stream.WriteAsync(bytes, timeout.Token);
            }
        });
        try { await test(new Settings { ServerHosts = ["localhost"], RestEndpointTemplate = $"http://{{server}}:{port}/api", RestTimeoutSeconds = 2 }, Log(dir), port); }
        finally { timeout.CancelAfter(TimeSpan.FromSeconds(1)); await serve; }
    });
}
