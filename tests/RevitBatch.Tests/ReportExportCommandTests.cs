using RevitBatch.Core;
using RevitBatch.Launcher;

internal static class ReportExportCommandTests
{
    public static void Run()
    {
        var root = Path.Combine(Path.GetTempPath(), "RBexport-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var history = Path.Combine(root, "history");
            var first = Seed(history, Path.Combine(root, "one"));
            var second = Seed(history, Path.Combine(root, "two"));
            File.SetLastWriteTimeUtc(first.Pointer, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            File.SetLastWriteTimeUtc(second.Pointer, new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc));
            var output = new StringWriter();
            Check(ReportExportCommand.Select(null, new StringReader("\n"), output, history) == second.Target);
            Check(output.ToString().Contains(second.Id) && output.ToString().Contains(second.Target));
            Check(ReportExportCommand.Select(null, new StringReader("\"" + first.Target + "\"\n"), new StringWriter(), history) == first.Target);
            Check(ReportExportCommand.Select(null, new StringReader("missing\n" + first.Target + "\n"), new StringWriter(), history) == first.Target);
            var early = ReportExporter.Export(first.Target, preserveExisting: true); var earlyBytes = File.ReadAllBytes(early);
            var automatic = ReportExporter.Export(first.Target);
            Check(early != automatic && earlyBytes.SequenceEqual(File.ReadAllBytes(early)) && File.Exists(automatic));
            var report = ReportExporter.Export(ReportExportCommand.Select(null, new StringReader("\n"), new StringWriter(), history));
            Check(File.Exists(report) && File.ReadAllText(report).Contains(second.Id));
            var original = File.ReadAllBytes(report);
            var next = ReportExporter.Export(second.Target, preserveExisting: true);
            var next2 = ReportExporter.Export(second.Target, preserveExisting: true);
            Check(next != report && next2 != next && File.Exists(next) && File.Exists(next2) && original.SequenceEqual(File.ReadAllBytes(report)));
            Contract.WriteJson(Path.Combine(second.Target, "_logs", "run-plan.json"), new { runId = first.Id, buildId = Contract.BuildId, operation = BatchLocal.Operation, runDirectory = second.Target });
            Check(ReportExportCommand.FindLatestBatch(history)?.RunId == first.Id);
            File.Delete(first.Pointer);
            Check(ReportExportCommand.FindLatestBatch(history) == null);
            try { ReportExportCommand.Select(null, new StringReader(""), new StringWriter(), history); throw new Exception("EOF accepted"); }
            catch (EndOfStreamException) { }
            try { ReportExportCommand.Select(Path.Combine(root, "missing"), new StringReader(first.Target), new StringWriter(), history); throw new Exception("Missing supplied path accepted"); }
            catch (DirectoryNotFoundException) { }
        }
        finally { Directory.Delete(root, true); }
    }

    private static (string Id, string Pointer, string Target) Seed(string history, string target)
    {
        var id = Guid.NewGuid().ToString("N"); var source = Path.Combine(history, id, "_logs");
        var destination = Path.Combine(target, "_logs"); Directory.CreateDirectory(source); Directory.CreateDirectory(destination);
        Contract.WriteJson(Path.Combine(source, "run-plan.json"), new { runId = id, buildId = Contract.BuildId, operation = BatchLocal.Operation });
        Contract.WriteJson(Path.Combine(destination, "run-plan.json"), new { runId = id, buildId = Contract.BuildId, operation = BatchLocal.Operation, runDirectory = target });
        var pointer = Path.Combine(source, "run-location.json"); Contract.WriteJson(pointer, new RunLocation(id, target));
        return (id, pointer, target);
    }

    private static void Check(bool value) { if (!value) throw new Exception("Report export selection test failed"); }
}
