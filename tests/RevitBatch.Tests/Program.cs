using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using RevitBatch.Core;
using RevitBatch.Launcher;

if (args.FirstOrDefault() == "--reference-info")
{
    var files = args.Skip(1).Select(path => new { name = Path.GetFileName(path), version = FileVersionInfo.GetVersionInfo(path).FileVersion, sha256 = Contract.Hash(path) }).ToArray();
    if (files.Length != 2 || files.Any(f => f.version != Contract.RevitVersion)) throw new InvalidDataException("Expected both API files at " + Contract.RevitVersion);
    Console.WriteLine(JsonSerializer.Serialize(new { buildId = Contract.BuildId, files }, Contract.Json));
    return 0;
}

var failed = 0;
var count = 0;
await Test("RSN normalization, Cyrillic, folder escaping and names", () =>
{
    var p = RsnPath.Parse(" \"rsn:\\\\revit\\Тест A\\модель.RVT\" ");
    Equal("RSN://revit/Тест A/модель.RVT", p.Normalized);
    Equal(Uri.EscapeDataString("Тест A"), p.RestFolder);
    Equal("модель_Иван_Петров.rvt", p.OutputName("local", "Иван:Петров"));
    Equal("модель_отсоединено.rvt", p.OutputName("detach", "any"));
    Equal("|", RsnPath.Parse("RSN://revit/x.rvt").RestFolder);
});
await Test("RSN rejects invalid sources", () =>
{
    foreach (var p in new[] { "http://revit/a.rvt", "RSN:///a.rvt", "RSN://revit/../a.rvt", "RSN://revit/a//b.rvt", "RSN://revit/a?.rvt", "RSN://revit/.rvt", "RSN://revit/a.txt" }) Throws<FormatException>(() => RsnPath.Parse(p));
});
await Test("Manifest refuses token, build, schema and mode mismatches", () => WithDirectory(dir =>
{
    Directory.CreateDirectory(Path.Combine(dir, "_logs"));
    var m = new SessionManifest { RunDirectory = dir, SourcePath = "RSN://revit/Test/x.rvt" };
    m.Validate(m.Token, Contract.BuildId);
    Throws<InvalidDataException>(() => m.Validate("bad", Contract.BuildId));
    Throws<InvalidDataException>(() => m.Validate(m.Token, "other"));
    Throws<InvalidDataException>(() => (m with { SchemaVersion = 999 }).Validate(m.Token, Contract.BuildId));
    Throws<InvalidDataException>(() => (m with { Mode = "overwrite" }).Validate(m.Token, Contract.BuildId));
}));
await Test("Durable events survive missing result and ignore unfinished line", () => WithDirectory(dir =>
{
    var w = new EventWriter(dir, Guid.NewGuid().ToString("N"), "session-1", 1);
    w.Write("apiStarting", "SaveAs", new { path = "Тест.rvt" });
    File.AppendAllText(w.PrimaryPath, "{\"schemaVersion\":1");
    var result = EventReader.Read(w.PrimaryPath);
    Equal(1, result.Events.Count);
    Equal(1, result.Issues.Count);
    Check(ReportExporter.Describe(result.Events).Contains("результат не подтверждён"));
}));
await Test("Corrupt middle line is reported and later valid event recovered", () => WithDirectory(dir =>
{
    var w = new EventWriter(dir, Guid.NewGuid().ToString("N"), "s");
    w.Write("apiStarting", "Save");
    File.AppendAllText(w.PrimaryPath, "not json\n");
    w.Write("apiReturned", "Save");
    var result = EventReader.Read(w.PrimaryPath);
    Equal(2, result.Events.Count); Equal(1, result.Issues.Count);
    Check(ReportExporter.Describe(result.Events).Contains("итоговая проверка не подтверждена"));
}));
await Test("Log failure redirects to per-run fallback with original error", () => WithDirectory(dir =>
{
    var primary = Path.Combine(dir, "blocked"); File.WriteAllText(primary, "file blocks folder");
    var writer = new EventWriter(primary, Guid.NewGuid().ToString("N"), "s", 1, Path.Combine(dir, "fallback"));
    writer.Write("apiStarting", "Open");
    var events = EventReader.Read(writer.FallbackPath).Events;
    Equal(1, events.Count); Check(events[0].LogWriteError != null);
}));
await Test("Exporter works without result, excludes manifest token, embeds snapshot", () => WithDirectory(dir =>
{
    var runId = Guid.NewGuid().ToString("N"); var logs = Path.Combine(dir, "_logs"); Directory.CreateDirectory(logs);
    Contract.WriteJson(Path.Combine(logs, "run-plan.json"), new { runId });
    Contract.WriteJson(Path.Combine(logs, "settings.snapshot.json"), new { setting = "значение", nested = new { token = "SECRET" } });
    Contract.WriteJson(Path.Combine(logs, "session-1.manifest.json"), new { token = "MANIFEST_SECRET" });
    var writer = new EventWriter(logs, runId, "session-1", 1);
    writer.Write("apiStarting", "SaveAs", new { token = "EVENT_SECRET" });
    File.WriteAllText(Path.Combine(dir, "looks-successful.rvt"), "not proof");
    var text = File.ReadAllText(ReportExporter.Export(dir));
    Check(text.Contains("результат не подтверждён")); Check(text.Contains("значение"));
    Check(!text.Contains("SECRET")); Check(text.Contains("Файл отсутствует.")); Check(!text.Contains("Сохранение и основные постусловия подтверждены"));
}));
await Test("Exporter survives malformed run-plan and unsupported event schema", () => WithDirectory(dir =>
{
    File.WriteAllText(Path.Combine(dir, "run-plan.json"), "{\"runId\":123}");
    File.WriteAllText(Path.Combine(dir, "s.events.jsonl"), "{\"schemaVersion\":999}\n");
    var text = File.ReadAllText(ReportExporter.Export(dir));
    Check(text.Contains("Несовместимое"));
}));
await Test("Exporter embeds journal tail and reports missing journal", () => WithDirectory(dir =>
{
    var id = Guid.NewGuid().ToString("N");
    Contract.WriteJson(Path.Combine(dir, "run-plan.json"), new { runId = id });
    var journal = Path.Combine(dir, "journal.log"); File.WriteAllText(journal, "Journal evidence: код 1002");
    var writer = new EventWriter(dir, id, "session-1"); writer.Write("ready", "startup", new { journalPath = journal });
    Check(File.ReadAllText(ReportExporter.Export(dir)).Contains("Journal evidence: код 1002"));
    File.Delete(journal);
    Check(File.ReadAllText(ReportExporter.Export(dir)).Contains("Не удалось прочитать journal"));
}));
await Test("Atomic result has complete JSON and no temporary files", () => WithDirectory(dir =>
{
    var path = Path.Combine(dir, "result.json");
    Contract.WriteJson(path, new SessionResult("run", 1, "failed", null, "test", DateTimeOffset.UtcNow));
    Equal("failed", Contract.ReadJson<SessionResult>(path).Outcome);
    Equal(1, Directory.EnumerateFiles(dir).Count());
}));
await Test("Exporter handles a large UTF-16 Revit journal tail", () => WithDirectory(dir =>
{
    var id = Guid.NewGuid().ToString("N");
    Contract.WriteJson(Path.Combine(dir, "run-plan.json"), new { runId = id });
    var journal = Path.Combine(dir, "journal.log");
    File.WriteAllText(journal, new string('x', 1100000) + "\nДиагностика: кнопка 1002\n", Encoding.Unicode);
    new EventWriter(dir, id, "session-1").Write("ready", "startup", new { journalPath = journal });
    Check(File.ReadAllText(ReportExporter.Export(dir)).Contains("Диагностика: кнопка 1002"));
}));
await Test("Output folder rejection records input and retries without creating missing directories", () => WithDirectory(dir =>
{
    var valid = Path.Combine(dir, "Результат с пробелом"); Directory.CreateDirectory(valid);
    var missing = Path.Combine(dir, "missing");
    var writer = new EventWriter(dir, Guid.NewGuid().ToString("N"), "launcher");
    using var input = new StringReader($"\\\\server\\share\nrelative\n{missing}\n\"{valid}\"\n");
    using var console = new StringWriter();
    Equal(valid, OutputFolderPrompt.Read(input, console, writer));
    var events = EventReader.Read(writer.PrimaryPath).Events;
    Equal(4, events.Count);
    Equal("networkPath", events[0].Data.GetProperty("reason").GetString());
    Equal("invalidPath", events[1].Data.GetProperty("reason").GetString());
    Equal(missing, events[2].Data.GetProperty("rawInput").GetString());
    Equal(missing, events[2].Data.GetProperty("normalizedPath").GetString());
    Equal("directoryMissing", events[2].Data.GetProperty("reason").GetString());
    Equal("outputFolderAccepted", events[3].Type);
    Check(!Directory.Exists(missing)); Equal(0, Directory.EnumerateFileSystemEntries(valid).Count());
    Check(console.ToString().Contains("Повторите ввод пути"));
}));
await Test("CP1251 journal remains readable and raw bytes survive TXT export exactly", () => WithDirectory(dir =>
{
    Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    var bytes = Encoding.GetEncoding(1251).GetBytes("CodeSet : 1251\r\nОшибка: отсутствует связь, рабочий набор № 1\r\n");
    var journal = Path.Combine(dir, "journal.txt"); File.WriteAllBytes(journal, bytes);
    var snapshot = JournalSnapshot.Read(journal);
    Check(snapshot.Text.Contains("Ошибка: отсутствует связь")); Check(snapshot.EncodingDescription.Contains("windows-1251"));
    Check(snapshot.Bytes.SequenceEqual(bytes)); Equal(Contract.Hash(journal), snapshot.Sha256);
    var id = Guid.NewGuid().ToString("N"); Contract.WriteJson(Path.Combine(dir, "run-plan.json"), new { runId = id });
    new EventWriter(dir, id, "session-1").Write("ready", "startup", new { journalPath = journal });
    var report = File.ReadAllText(ReportExporter.Export(dir));
    var base64 = report.Split("Исходный фрагмент до преобразования текста, включая неполную первую строку; может содержать больше 1000 строк.")[1].Split("=== END JOURNAL RAW BYTES ===")[0];
    Check(Convert.FromBase64String(base64).SequenceEqual(bytes)); Check(!report.Contains('\uFFFD'));
}));
await Test("Journal BOMs, invalid declared Unicode and multibyte tail boundary preserve evidence", () => WithDirectory(dir =>
{
    var journal = Path.Combine(dir, "journal.txt");
    foreach (var encoding in new Encoding[] { new UTF8Encoding(true), Encoding.BigEndianUnicode })
    {
        File.WriteAllText(journal, "Ошибка: рабочий набор\n", encoding);
        Check(JournalSnapshot.Read(journal).Text.Contains("Ошибка: рабочий набор"));
    }
    File.WriteAllBytes(journal, new byte[] { 0xEF, 0xBB, 0xBF, 0xFF });
    var invalid = JournalSnapshot.Read(journal);
    Check(invalid.EncodingDescription.Contains("ошибка декодирования")); Equal(4, invalid.Bytes.Length);
    File.WriteAllText(journal, new string('я', 1100000) + "\nПоследняя строка\n", new UTF8Encoding(false));
    var tail = JournalSnapshot.Read(journal);
    Check(tail.ByteOffset > 0); Equal(2 * 1024 * 1024, tail.Bytes.Length);
    Check(tail.EncodingDescription.StartsWith("utf-8")); Check(tail.Text.Contains("Последняя строка"));
}));
await Test("Environment-only and prelaunch failure reports do not imply a missing add-in", () => WithDirectory(dir =>
{
    var id = Guid.NewGuid().ToString("N"); Contract.WriteJson(Path.Combine(dir, "run-plan.json"), new { runId = id });
    var writer = new EventWriter(dir, id, "launcher"); writer.Write("diagnosisCompleted", "environment");
    var report = File.ReadAllText(ReportExporter.Export(dir));
    Check(report.Contains("Открытие модели не запрашивалось")); Check(!report.Contains("Нет подтверждения ready"));
    writer.Write("launcherFailed", "launcher", new { exception = "output path rejected" });
    report = File.ReadAllText(ReportExporter.Export(dir)); Check(report.Contains("Ошибка до запуска Revit"));
    var addinEvents = new EventWriter(dir, id, "session-1"); addinEvents.Write("failedToStart", "bootstrap", new { exception = "add-in startup" });
    Check(!ReportExporter.Describe(EventReader.Read(addinEvents.PrimaryPath).Events).Contains("до запуска Revit"));
}));
await Test("Exporter follows a matching relocation pointer and rejects a foreign or missing target", () => WithDirectory(dir =>
{
    var initial = Path.Combine(dir, "initial"); var target = Path.Combine(dir, "output");
    var originalLogs = Path.Combine(initial, "_logs"); var finalLogs = Path.Combine(target, "_logs");
    Directory.CreateDirectory(originalLogs); Directory.CreateDirectory(finalLogs);
    var id = Guid.NewGuid().ToString("N");
    Contract.WriteJson(Path.Combine(originalLogs, "run-plan.json"), new { runId = id });
    Contract.WriteJson(Path.Combine(finalLogs, "run-plan.json"), new { runId = id });
    Contract.WriteJson(Path.Combine(originalLogs, "run-location.json"), new RunLocation(id, target));
    new EventWriter(finalLogs, id, "session-1").Write("probeCompleted", "finished");
    var path = ReportExporter.Export(initial);
    Equal(target, Path.GetDirectoryName(path)); Check(File.ReadAllText(path).Contains("подтверждены add-in"));
    Contract.WriteJson(Path.Combine(finalLogs, "run-plan.json"), new { runId = "foreign" });
    var report = File.ReadAllText(ReportExporter.Export(initial));
    Check(report.Contains("RunId конечной папки не совпадает")); Check(!report.Contains("подтверждены add-in"));
    Directory.Delete(target, true);
    Check(File.ReadAllText(ReportExporter.Export(initial)).Contains("Этот отчёт может быть неполным"));
}));
await TestAsync("REST BOM and model presence; non-success is unverified", async () =>
{
    await WithServer(200, "\uFEFF{\"Models\":[{\"Name\":\"x.rvt\"}]}", async (settings, events) => Equal("found", await RestProbe.CheckModel(settings, RsnPath.Parse("RSN://localhost/Test/X.RVT"), events)));
    await WithServer(200, "{\"Models\":[]}", async (settings, events) => Equal("missing", await RestProbe.CheckModel(settings, RsnPath.Parse("RSN://localhost/Test/X.RVT"), events)));
    foreach (var status in new[] { 401, 403, 404, 500 })
        await WithServer(status, "error", async (settings, events) => Equal("unverified", await RestProbe.CheckModel(settings, RsnPath.Parse("RSN://localhost/Test/X.RVT"), events)));
    await WithServer(200, "not json", async (settings, events) => Equal("unverified", await RestProbe.CheckModel(settings, RsnPath.Parse("RSN://localhost/Test/X.RVT"), events)));
    foreach (var malformed in new[] { "[]", "null", "{\"Models\":[{\"Name\":123}]}" })
        await WithServer(200, malformed, async (settings, events) => Equal("unverified", await RestProbe.CheckModel(settings, RsnPath.Parse("RSN://localhost/Test/X.RVT"), events)));
});
await TestAsync("REST refuses unlisted host before sending request", async () =>
{
    var dir = Temp();
    try
    {
        var writer = new EventWriter(dir, Guid.NewGuid().ToString("N"), "rest");
        Equal(null, await RestProbe.Request(new Settings { ServerHosts = [] }, "not-listed", "serverProperties", writer));
        Check(EventReader.Read(writer.PrimaryPath).Events.Single().Type == "restFailed");
    }
    finally { Directory.Delete(dir, true); }
});
Console.WriteLine($"{count - failed}/{count} test groups passed.");
return failed == 0 ? 0 : 1;

async Task Test(string name, Action action) => await TestAsync(name, () => { action(); return Task.CompletedTask; });
async Task TestAsync(string name, Func<Task> action)
{
    count++;
    try { await action(); Console.WriteLine("PASS " + name); }
    catch (Exception ex) { failed++; Console.Error.WriteLine("FAIL " + name + "\n" + ex); }
}
static void Equal<T>(T expected, T actual) { if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new Exception($"Expected {expected}, got {actual}"); }
static void Check(bool condition) { if (!condition) throw new Exception("Assertion failed"); }
static void Throws<T>(Action action) where T : Exception { try { action(); } catch (T) { return; } throw new Exception("Expected " + typeof(T).Name); }
static string Temp() { var d = Path.Combine(Path.GetTempPath(), "revitbatch-tests", Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d); return d; }
static void WithDirectory(Action<string> action) { var d = Temp(); try { action(d); } finally { Directory.Delete(d, true); } }
static async Task WithServer(int status, string body, Func<Settings, EventWriter, Task> test)
{
    using var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
    var port = ((IPEndPoint)listener.LocalEndpoint).Port;
    var dir = Temp();
    var serving = Task.Run(async () =>
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var client = await listener.AcceptTcpClientAsync(timeout.Token);
        using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII, false, 1024, true);
        var request = await reader.ReadLineAsync(timeout.Token);
        Check(request != null && request.Contains("/Test/contents"));
        var headers = new List<string>();
        string? line;
        while (!string.IsNullOrEmpty(line = await reader.ReadLineAsync(timeout.Token))) headers.Add(line);
        Check(!headers.Any(h => h.StartsWith("Authorization:", StringComparison.OrdinalIgnoreCase)));
        Check(headers.Any(h => h.StartsWith("Operation-GUID:", StringComparison.OrdinalIgnoreCase)));
        var bytes = Encoding.UTF8.GetBytes(body);
        await stream.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 {status} Result\r\nContent-Length: {bytes.Length}\r\nConnection: close\r\n\r\n"));
        await stream.WriteAsync(bytes);
    });
    try
    {
        var settings = new Settings { ServerHosts = ["localhost"], RestEndpointTemplate = $"http://{{server}}:{port}/api", RestTimeoutSeconds = 2 };
        await test(settings, new EventWriter(dir, Guid.NewGuid().ToString("N"), "rest"));
        await serving;
    }
    finally { listener.Stop(); Directory.Delete(dir, true); }
}
