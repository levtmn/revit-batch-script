using System.Globalization;

namespace RevitBatch.Launcher;

internal static class ParallelRunDirectory
{
    public static string Candidate(string root, DateTimeOffset started)
    {
        var name = "Revit_Batch_" + started.ToString("yyyy.MM.dd.HH.mm.ss", CultureInfo.InvariantCulture);
        for (var i = 1; ; i++)
        {
            var path = Path.Combine(root, name + (i == 1 ? "" : "_" + i.ToString("D2", CultureInfo.InvariantCulture)));
            if (!File.Exists(path) && !Directory.Exists(path)) return path;
        }
    }
    public static string Create(string root, DateTimeOffset started)
    {
        var staging = Path.Combine(root, ".RevitBatch-staging-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(staging, "_logs"));
        File.WriteAllText(Path.Combine(staging, "_logs", "run.claim"), Path.GetFileName(staging));
        while (true)
        {
            var candidate = Candidate(root, started);
            try { Directory.Move(staging, candidate); return candidate; }
            catch (IOException) when (File.Exists(candidate) || Directory.Exists(candidate)) { }
            // Other failures preserve the owned staging folder rather than touching unknown content.
        }
    }
}
