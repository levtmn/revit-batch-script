using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using RevitBatch.Core;
using RevitBatch.Launcher;

internal static class BatchListParserTests
{
    private static string Fixture(string name) => Path.Combine(AppContext.BaseDirectory, "fixtures", "Revit_Batch_" + name + ".txt");
    public static IEnumerable<(string Name, Action Run)> Cases()
    {
        yield return ("List parser matches customer 3/4/2, acceptance 2/2 and edge 3/2/1 fixtures", () =>
        {
            foreach (var (name, counts) in new[] { ("customer-example", new[] { 3, 4, 2 }), ("acceptance-test", new[] { 2, 2 }), ("parser-edge-cases", new[] { 3, 2, 1 }) })
            {
                var doc = BatchListParser.Read(Fixture(name)); Check(doc.Accepted && doc.Groups.Select(g => g.Models.Length).SequenceEqual(counts));
                Check(doc.Groups.Select(g => g.SessionIndex).SequenceEqual(Enumerable.Range(1, counts.Length)));
                Check(doc.Groups.SelectMany(g => g.Models).Select(m => m.LineNumber).SequenceEqual(doc.Groups.SelectMany(g => g.Models).Select(m => m.LineNumber).Order()));
            }
            var edge = BatchListParser.Read(Fixture("parser-edge-cases"));
            Check(edge.Groups[1].Models[0].SourcePath.EndsWith("Test_S1_AR1_R25.RVT"));
            Check(edge.Groups[1].Models[1].SourcePath == "RSN://revit/Test/Test_S2_R25.rvt");
        });
        yield return ("All specified encodings and CRLF/LF/CR preserve the identical physical-line plan", () =>
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            var source = File.ReadAllText(Fixture("parser-edge-cases")).Replace("\r\n", "\n");
            var expected = BatchListParser.Parse(Encoding.UTF8.GetBytes(source), "test.txt");
            foreach (var enc in new Encoding[] { new UTF8Encoding(false), new UTF8Encoding(true), new UnicodeEncoding(false, true), new UnicodeEncoding(true, true), Encoding.GetEncoding(1251) })
                foreach (var eol in new[] { "\r\n", "\n", "\r" })
                {
                    var bytes = enc.GetPreamble().Concat(enc.GetBytes(source.Replace("\n", eol))).ToArray();
                    var actual = BatchListParser.Parse(bytes, "test.txt");
                    Check(actual.Accepted && JsonSerializer.Serialize(actual.Groups) == JsonSerializer.Serialize(expected.Groups));
                    Check(actual.Sha256 == Convert.ToHexString(SHA256.HashData(bytes)) && actual.OriginalBytes!.SequenceEqual(bytes));
                }
        });
        yield return ("Blank lines collapse and comments neither split nor create groups", () =>
        {
            var doc = Parse("\n# leading\n\nRSN://b/z.rvt\n \t# inside\nRSN://a/a#tag.rvt\n\n# between\n\nRSN://192.168.0.99/x.rvt\n\n# end\n");
            Check(doc.Accepted && doc.Groups.Select(g => g.Models.Length).SequenceEqual(new[] { 2, 1 }));
            Check(doc.Groups[0].Models.Select(m => m.LineNumber).SequenceEqual(new[] { 4, 6 }));
            Check(doc.Groups[0].Models[0].SourcePath == "RSN://b/z.rvt" && doc.Groups[0].Models[1].SourcePath.EndsWith("a#tag.rvt"));
        });
        yield return ("Error fixture collects every physical line and rejects the entire plan", () =>
        {
            var doc = BatchListParser.Read(Fixture("parser-errors"));
            Check(!doc.Accepted && doc.Groups.Length == 0 && doc.Issues.Select(i => i.LineNumber).SequenceEqual(new int?[] { 13, 14, 15, 16, 17, 18, 19, 21, 23, 24 }));
            Check(doc.Issues.Single(i => i.LineNumber == 18).Message == "пустой путь");
            Check(doc.Issues.Where(i => i.LineNumber >= 21).All(i => i.Message.Contains("впервые указан в строке 20")));
        });
        yield return ("Duplicates cross groups and normalize case and separators but do not alias different servers", () =>
        {
            var doc = Parse("RSN://revit/A/x.rvt\n\nrsn:\\\\REVIT\\a\\X.RVT\nRSN://other/A/x.rvt\nRSN://revit/A/x.rvt");
            Check(!doc.Accepted && doc.Groups.Length == 0 && doc.Issues.Select(i => i.LineNumber).SequenceEqual(new int?[] { 3, 5 }));
            Check(doc.Issues.All(i => i.Message.Contains("впервые указан в строке 1")));
            Check(Parse("RSN://revit/A/x.rvt\nRSN://other/A/x.rvt").Accepted);
        });
        yield return ("Exactly one surrounding quote pair is removed without accepting nested or unbalanced quotes", () =>
        {
            Check(Parse(" \t\" RSN://revit/A/x.rvt \t\" \t").Accepted);
            foreach (var value in new[] { "\"\"RSN://revit/x.rvt\"\"", "\"RSN://revit/x.rvt", "RSN://revit/x.rvt\"", "RSN://revit/x\"y.rvt", "\"# not a comment\"" })
                Check(!Parse(value).Accepted);
            var empty = Parse("RSN://revit/x.rvt\n\" \t\"\nRSN://revit/y.rvt");
            Check(empty.Groups.Length == 0 && empty.Issues.Single().LineNumber == 2 && empty.Issues[0].Message == "пустой путь");
        });
        yield return ("Invalid host, extension, components, controls and Unicode outer whitespace stay rejected", () =>
        {
            foreach (var value in new[] { "https://revit/x.rvt", "RSN:///x.rvt", "RSN://user:pass@revit/x.rvt", "RSN://revit/.rvt", "RSN://revit/x.rfa", "RSN://revit/A//x.rvt", "RSN://revit/../x.rvt", "RSN://revit/./x.rvt", "RSN://revit/x?.rvt", "RSN://revit/x\u0001.rvt", "\u00a0RSN://revit/x.rvt", "RSN://revit/x.rvt\u00a0", "\ufeffRSN://revit/x.rvt" })
            {
                // UTF-8 BOM is consumed only at byte offset zero; put this character after a newline.
                var doc = Parse("# header\n" + value); Check(!doc.Accepted && doc.Issues.Single().LineNumber == 2);
            }
            Check(Parse("RSN://revit/A\u00a0B/x.rvt").Accepted);
        });
        yield return ("Declared malformed Unicode is rejected without CP1251 fallback or silent replacement", () =>
        {
            foreach (var bytes in new byte[][] { [0xEF, 0xBB, 0xBF, 0xFF], [0xFF, 0xFE, 0x52], [0xFE, 0xFF, 0xD8, 0x00] })
            {
                var doc = BatchListParser.Parse(bytes, "bad.txt");
                Check(!doc.Accepted && doc.Groups.Length == 0 && doc.Issues.Single().Message.Contains("неверный текст в кодировке"));
                Check(doc.OriginalBytes!.SequenceEqual(bytes) && doc.EncodingName != "Windows-1251");
            }
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            Check(BatchListParser.Parse(Encoding.GetEncoding(1251).GetBytes("RSN://revit/Тест/модель.rvt"), "cp.txt").EncodingName == "Windows-1251");
        });
        yield return ("Original snapshot is independent of later file and caller-buffer changes", () => InDirectory(dir =>
        {
            var path = Path.Combine(dir, "input with spaces.txt"); var original = Encoding.UTF8.GetBytes("RSN://revit/Тест/first.rvt");
            File.WriteAllBytes(path, original); var doc = BatchListParser.Read('"' + path + '"');
            File.WriteAllText(path, "RSN://other/changed.rvt");
            Check(doc.Accepted && doc.OriginalBytes!.SequenceEqual(original) && doc.Groups[0].Models[0].SourcePath.EndsWith("first.rvt"));
            var parsed = BatchListParser.Parse(original, path); original[0] = 0;
            Check(parsed.OriginalBytes![0] == (byte)'R' && parsed.Sha256 == doc.Sha256);
        }));
        yield return ("Missing, unreadable and comment-only files have the specified file-level messages", () => InDirectory(dir =>
        {
            var missing = Path.Combine(dir, "missing.txt");
            Check(BatchListParser.Read(missing).Issues.Single().Message == $"Файл не найден: {missing}.");
            Check(BatchListParser.Read(dir).Issues.Single().Message.StartsWith($"Не удалось прочитать файл {dir}:"));
            foreach (var text in new[] { "", "\r\n \t\r# only comments\n" })
                Check(Parse(text).Issues.Single().Message == "В файле test.txt нет ни одного пути к модели.");
        }));
        yield return ("List command retries a rejected file and retains both snapshots and the accepted plan in TXT", () => InDirectory(dir =>
        {
            var output = new StringWriter();
            var code = ListValidationCommand.Run(Fixture("parser-errors"), new StringReader('"' + Fixture("parser-edge-cases") + "\"\n"), output, dir);
            Check(code == 0 && output.ToString().Contains("строка 24:") && output.ToString().Contains("Групп: 3; моделей: 6"));
            var job = Directory.GetDirectories(dir).Single(); var logs = Path.Combine(job, "_logs");
            Check(File.ReadAllBytes(Path.Combine(logs, "list-attempt-001.txt")).SequenceEqual(File.ReadAllBytes(Fixture("parser-errors"))));
            Check(File.ReadAllBytes(Path.Combine(logs, "list.txt")).SequenceEqual(File.ReadAllBytes(Fixture("parser-edge-cases"))));
            using var data = JsonDocument.Parse(File.ReadAllText(Path.Combine(logs, "list-validation.json")));
            var attempts = data.RootElement.GetProperty("attempts"); Check(attempts.GetArrayLength() == 2 && !attempts[0].GetProperty("accepted").GetBoolean() && attempts[1].GetProperty("accepted").GetBoolean());
            var events = EventReader.Read(Path.Combine(logs, "list-validator.events.jsonl")).Events;
            Check(events.Select(e => e.Type).SequenceEqual(new[] { "listValidationStarting", "listValidationAttempted", "listValidationAttempted", "listValidationCompleted" }));
            Check(!Directory.GetFiles(logs).Any(p => p.EndsWith("manifest.json") || p.EndsWith("pid.json") || p.EndsWith("environment.json")));
            var report = File.ReadAllText(Directory.GetFiles(job, "RevitBatch_Diagnostic_*.txt").Single());
            Check(report.Contains("Формат списка и группы проверены") && report.Contains("=== list-validation.json ===") && report.Contains("впервые указан в строке 20"));
            Check(!report.Contains("Нет подтверждения ready") && !report.Contains("Сохранение и основные постусловия подтверждены"));
        }));
        yield return ("List command accepts Enter default and copies the chosen file bytes once", () => InDirectory(dir =>
        {
            var output = new StringWriter();
            Check(ListValidationCommand.Run(null, new StringReader("\n"), output, dir, Fixture("acceptance-test")) == 0);
            Check(output.ToString().Contains("Групп: 2; моделей: 4"));
            var job = Directory.GetDirectories(dir).Single();
            Check(File.ReadAllBytes(Path.Combine(job, "_logs", "list.txt")).SequenceEqual(File.ReadAllBytes(Fixture("acceptance-test"))));
        }));
        yield return ("Exporter includes bootstrap text for list validation and ordinary launcher starts", () => InDirectory(dir =>
        {
            foreach (var type in new[] { "listValidationStarting", "launcherStarting" })
            {
                var job = Path.Combine(dir, type); var logs = Path.Combine(job, "_logs"); var id = Guid.NewGuid().ToString("N");
                var boot = Path.Combine(dir, "boot с пробелами " + type + ".log"); File.WriteAllText(boot, "Revit Batch bootstrap\nbootstrap evidence " + type);
                Contract.WriteJson(Path.Combine(logs, "run-plan.json"), new { runId = id, operation = "validate-list" });
                var writer = new EventWriter(logs, id, "list-validator");
                writer.Write(type, "startup", new { bootLogPath = boot }); writer.Write("listValidationCompleted", "list");
                var report = File.ReadAllText(ReportExporter.Export(job));
                Check(report.Contains("bootstrap evidence " + type) && !report.Contains("Не получен; запуск мог выполняться без Start.cmd."));
                File.Delete(boot);
                report = File.ReadAllText(ReportExporter.Export(job));
                Check(report.Contains("Не получен; запуск мог выполняться без Start.cmd.") && report.Contains("Формат списка и группы проверены"));
            }
        }));
        yield return ("EOF after list rejection produces a partial TXT and no accepted file", () => InDirectory(dir =>
        {
            var output = new StringWriter(); Check(ListValidationCommand.Run(Path.Combine(dir, "missing.txt"), new StringReader(""), output, dir) == 1);
            var job = Directory.GetDirectories(dir).Single(); Check(!File.Exists(Path.Combine(job, "_logs", "list.txt")));
            var report = File.ReadAllText(Directory.GetFiles(job, "RevitBatch_Diagnostic_*.txt").Single());
            Check(report.Contains("без принятого файла") && report.Contains("Файл не найден:") && !report.Contains("Формат списка и группы проверены"));
        }));
        yield return ("Interrupted list report and later failure never become a successful model or list run", () => InDirectory(dir =>
        {
            var id = Guid.NewGuid().ToString("N"); var logs = Path.Combine(dir, "_logs"); var writer = new EventWriter(logs, id, "list-validator");
            Contract.WriteJson(Path.Combine(logs, "run-plan.json"), new { runId = id, operation = "validate-list" });
            writer.Write("listValidationStarting", "list");
            Check(File.ReadAllText(ReportExporter.Export(dir)).Contains("Проверка списка не завершена"));
            writer.Write("listValidationCompleted", "list"); writer.Write("listValidationFailed", "list", new { exception = "snapshot failed" });
            Check(ReportExporter.Describe(EventReader.Read(writer.PrimaryPath).Events).StartsWith("Ошибка проверки списка:"));
            writer.Write("launcherFailed", "launcher", new { exception = "later failure" });
            Check(ReportExporter.Describe(EventReader.Read(writer.PrimaryPath).Events).Contains("Ошибка до запуска Revit:"));
        }));
    }
    private static BatchListDocument Parse(string value) => BatchListParser.Parse(new UTF8Encoding(false).GetBytes(value), "test.txt");
    private static void Check(bool condition) { if (!condition) throw new Exception("Batch list assertion failed"); }
    private static void InDirectory(Action<string> action)
    {
        var dir = Path.Combine(Path.GetTempPath(), "RevitBatchListTests-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try { action(dir); } finally { Directory.Delete(dir, true); }
    }
}
