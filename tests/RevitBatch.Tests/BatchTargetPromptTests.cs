using RevitBatch.Core;
using RevitBatch.Launcher;

internal static class BatchTargetPromptTests
{
    public static void Run()
    {
        var local = new BatchReopenTarget("local", "id", "build", "user", "local", false, false, []);
        var detached = local with { RunDirectory = "right", Mode = "detach" };
        var seen = new List<string>();
        BatchReopenTarget Load(string path)
        {
            seen.Add(path);
            return path switch { "right" => detached, "local" => local, _ => throw new DirectoryNotFoundException("Нет _logs") };
        }
        var output = new StringWriter();
        var result = BatchTargetPrompt.Read(null, new StringReader("\nwrong\nlocal\n\"right\"\n"), output, true, Load);
        Check(result == detached && seen.SequenceEqual(new[] { "wrong", "local", "right" }));
        Check(output.ToString().Contains("папка конкретного задания") && output.ToString().Contains("нужен результат отсоединения"));
        seen.Clear();
        result = BatchTargetPrompt.Read(null, new StringReader("local\n"), new StringWriter(), false, Load);
        Check(result == local && seen.SequenceEqual(new[] { "local" }));
        try { BatchTargetPrompt.Read("wrong", new StringReader("right\n"), new StringWriter(), false, Load); throw new Exception("Explicit invalid path accepted"); }
        catch (DirectoryNotFoundException) { }
        try { BatchTargetPrompt.Read(null, new StringReader(""), new StringWriter(), false, Load); throw new Exception("EOF accepted"); }
        catch (EndOfStreamException) { }
    }

    private static void Check(bool condition) { if (!condition) throw new Exception("Batch target prompt test failed"); }
}
