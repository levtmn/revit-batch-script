using RevitBatch.Core;
using RevitBatch.Launcher;

/// <summary>ТЗ v1.5 section 5.3 / decisions 45–46: whole-path input and the remembered list file.</summary>
internal static class PathInputTests
{
    private const string ValidList = "RSN://revit/Test/Test_S1_R25.rvt\n";

    public static IEnumerable<(string Name, Action Run)> Cases()
    {
        yield return ("Typed, dropped and half-quoted paths with spaces normalize to one whole path", () =>
        {
            const string path = @"D:\02_Revit Batch\Revit_Batch.txt";
            foreach (var raw in new[] { path, $"\"{path}\"", $"\"{path}", $"{path}\"", $"  \t\"{path}\"  ", $" {path} " })
            {
                Check(PathInput.Normalize(raw, out var error) == path, "normalized " + raw);
                Check(error == null, "no error for " + raw);
            }
            Check(PathInput.Normalize(@"""D:\01_Revit Резервные копии\""", out _) == @"D:\01_Revit Резервные копии\", "Cyrillic folder");
            Check(PathInput.Normalize("   ", out var empty) == "" && empty == null, "empty line");
            Check(PathInput.Normalize(@"""D:\a b.txt"" ""D:\c.txt""", out var two) == null && two == PathInput.MultiplePathsMessage, "two dropped paths");
        });

        yield return ("List prompt offers the remembered file, Enter selects it and several paths re-prompt", () => InDirectory(dir =>
        {
            var folder = Path.Combine(dir, "02_Revit Batch"); Directory.CreateDirectory(folder);
            var list = Path.Combine(folder, "Revit_Batch.txt"); File.WriteAllText(list, ValidList);
            var profile = Path.Combine(dir, "profile");
            ListFilePrompt.Remember(profile, list, null);
            Check(Prefs(profile).ListFile == list, "remembered");
            var output = new StringWriter();
            var chosen = ListFilePrompt.Read(new StringReader($"\"{list}\" \"{list}\"\n\n"), output, profile, null);
            Check(chosen == list, "Enter selected the remembered file");
            Check(output.ToString().Contains($"Выберите файл со списком файлов (Enter — {list}):"), "remembered prompt text");
            Check(output.ToString().Contains(PathInput.MultiplePathsMessage), "multiple paths message");
            // A path whose closing quote was deleted is still one path.
            Check(ListFilePrompt.Read(new StringReader($"\"{list}\n"), new StringWriter(), profile, null) == list, "half-quoted path");
            Check(ListFilePrompt.Read(new StringReader(""), new StringWriter(), profile, null) == null, "EOF");
        }));

        yield return ("A missing remembered file is not offered and the plain prompt or example is used", () => InDirectory(dir =>
        {
            var profile = Path.Combine(dir, "profile");
            var gone = Path.Combine(dir, "gone.txt"); File.WriteAllText(gone, ValidList);
            ListFilePrompt.Remember(profile, gone, null);
            File.Delete(gone);
            var example = Path.Combine(dir, "example.txt"); File.WriteAllText(example, ValidList);
            var output = new StringWriter();
            Check(ListFilePrompt.Read(new StringReader("\n"), output, profile, example) == example, "example fallback");
            Check(!output.ToString().Contains("(Enter —") && output.ToString().Contains("Enter: " + example), "no remembered hint");
            output = new StringWriter();
            Check(ListFilePrompt.Read(new StringReader("\n" + example + "\n"), output, profile, null) == example, "plain prompt repeats on empty input");
            Check(output.ToString().Contains("Введите путь к текстовому файлу."), "empty input re-prompts");
        }));

        yield return ("List and output preferences share one file without overwriting each other; the example is not remembered", () => InDirectory(dir =>
        {
            var profile = Path.Combine(dir, "profile");
            var list = Path.Combine(dir, "list one.txt"); File.WriteAllText(list, ValidList);
            var example = Path.Combine(dir, "example.txt"); File.WriteAllText(example, ValidList);
            ListFilePrompt.Remember(profile, example, example);
            Check(!File.Exists(Path.Combine(profile, "preferences.json")), "bundled example not remembered");
            ListFilePrompt.Remember(profile, list, example);
            var output = Path.Combine(dir, "Папка с пробелом"); Directory.CreateDirectory(output);
            var writer = new EventWriter(dir, Guid.NewGuid().ToString("N"), "launcher");
            Check(OutputFolderPrompt.Read(new StringReader(output + "\"\n"), new StringWriter(), writer, profile) == output, "half-quoted folder");
            Check(Prefs(profile) == new OutputFolderPreferences(output, list), "both kept after output write");
            ListFilePrompt.Remember(profile, list, example);
            Check(Prefs(profile) == new OutputFolderPreferences(output, list), "both kept after list write");
            // A list-only preference file falls back to history without a read failure.
            Contract.WriteJson(Path.Combine(profile, "preferences.json"), new OutputFolderPreferences(null, list));
            var second = new EventWriter(dir, Guid.NewGuid().ToString("N"), "launcher");
            Check(OutputFolderPrompt.Read(new StringReader(output + "\n"), new StringWriter(), second, profile) == output, "list-only preferences");
            Check(!EventReader.Read(second.PrimaryPath).Events.Any(e => e.Type == "outputFolderPreferenceReadFailed"), "no read failure");
        }));

        yield return ("Output folder rejects several dropped folders and retries", () => InDirectory(dir =>
        {
            var output = Path.Combine(dir, "01_Revit Резервные копии"); Directory.CreateDirectory(output);
            var writer = new EventWriter(dir, Guid.NewGuid().ToString("N"), "launcher");
            var console = new StringWriter();
            Check(OutputFolderPrompt.Read(new StringReader($"\"{output}\" \"{dir}\"\n\"{output}\n"), console, writer, Path.Combine(dir, "profile")) == output, "accepted after retry");
            Check(console.ToString().Contains(PathInput.MultiplePathsMessage), "message shown");
            Check(EventReader.Read(writer.PrimaryPath).Events.First().Data.GetProperty("reason").GetString() == "multiplePaths", "reason logged");
        }));

        yield return ("List validation remembers only an accepted prompted file and reuses it on Enter", () => InDirectory(dir =>
        {
            var profile = Path.Combine(dir, "profile");
            var folder = Path.Combine(dir, "02_Revit Batch"); Directory.CreateDirectory(folder);
            var list = Path.Combine(folder, "Revit_Batch.txt"); File.WriteAllText(list, ValidList);
            var bad = Path.Combine(folder, "bad list.txt"); File.WriteAllText(bad, "not a path\n");
            // Dropped path with its opening quote deleted; inner spaces kept.
            Check(ListValidationCommand.Run(null, new StringReader(list + "\"\n"), new StringWriter(), Path.Combine(dir, "logs"), profileDirectory: profile) == 0, "accepted");
            Check(Prefs(profile).ListFile == list, "remembered after acceptance");
            // A rejected file does not replace the remembered one; Enter then selects the remembered file.
            var output = new StringWriter();
            Check(ListValidationCommand.Run(null, new StringReader($"\"{bad}\"\n\n"), output, Path.Combine(dir, "logs"), profileDirectory: profile) == 0, "Enter after rejection");
            Check(Prefs(profile).ListFile == list, "rejected file not remembered");
            Check(output.ToString().Contains($"(Enter — {list})"), "hint shown");
            // A supplied (command-line) file is not remembered; without a profile nothing is stored.
            Check(ListValidationCommand.Run(list, new StringReader(""), new StringWriter(), Path.Combine(dir, "other-logs")) == 0, "supplied path");
            Check(!File.Exists(Path.Combine(dir, "other-logs", "preferences.json")), "no stray preferences");
        }));
    }

    private static OutputFolderPreferences Prefs(string profile) =>
        Contract.ReadJson<OutputFolderPreferences>(Path.Combine(profile, "preferences.json"));

    private static void InDirectory(Action<string> action)
    {
        var dir = Path.Combine(Path.GetTempPath(), "revitbatch-pathinput-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try { action(dir); } finally { Directory.Delete(dir, true); }
    }

    private static void Check(bool condition, string what) { if (!condition) throw new Exception("Path input test failed: " + what); }
}
