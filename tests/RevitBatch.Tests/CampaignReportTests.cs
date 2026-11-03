using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using RevitBatch.Core;

internal static class CampaignReportTests
{
    public static void Run()
    {
        var dir = Path.Combine(Path.GetTempPath(), "RB-campaign-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var a = Path.Combine(dir, "один.txt"); var b = Path.Combine(dir, "два.txt");
            var first = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes("Revit Batch — диагностический отчёт\r\n=== ИТОГ ===\r\nПервый\r\n")).ToArray();
            var second = Encoding.UTF8.GetBytes("Revit Batch — диагностический отчёт\n=== ИТОГ ===\nВторой\n");
            File.WriteAllBytes(a, first); File.WriteAllBytes(b, second);
            var output = CampaignReports.Create([a, b], dir); var contents = File.ReadAllText(output);
            var matches = Regex.Matches(contents, @"SHA256=([A-F0-9]{64}) ===\r?\n([A-Za-z0-9+/=\r\n]+)=== КОНЕЦ ОТЧЁТА ===");
            if (matches.Count != 2) throw new Exception("Campaign envelope missing reports");
            for (var i = 0; i < 2; i++)
            {
                var recovered = Convert.FromBase64String(matches[i].Groups[2].Value); var expected = i == 0 ? first : second;
                if (!recovered.SequenceEqual(expected) || matches[i].Groups[1].Value != Convert.ToHexString(SHA256.HashData(expected))) throw new Exception("Campaign bytes changed");
            }
            foreach (var paths in new[] { new[] { a }, new[] { a, a }, new[] { a, output } })
            {
                try { CampaignReports.Create(paths, dir); throw new Exception("Invalid source accepted"); }
                catch (InvalidDataException) { }
            }
            File.WriteAllBytes(b, first);
            try { CampaignReports.Create([a, b], dir); throw new Exception("Duplicate content accepted"); }
            catch (InvalidDataException) { }
            if (!File.ReadAllBytes(a).SequenceEqual(first)) throw new Exception("Source report changed");
        }
        finally { Directory.Delete(dir, true); }
    }
}
