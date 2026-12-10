using System.Globalization;
using System.Text;
using RevitBatch.Core;
using RevitBatch.Launcher;

internal static class OutputPlanTests
{
    private static readonly DateTimeOffset Started = new(2026, 10, 19, 17, 11, 25, TimeSpan.FromHours(3));
    public static IEnumerable<(string Name, Action Run)> Cases()
    {
        yield return ("Output plan preserves physical order/groups and allocates case-insensitive suffixes globally", () =>
        {
            var plan = Plan("# comment\nRSN://a/A/X.rvt\nRSN://a/B/x.RVT\n\nRSN://b/X.rvt\nRSN://b/y.rvt");
            Check(plan.Valid && plan.ModelCount == 4 && plan.Groups.Length == 2);
            Check(plan.Groups.SelectMany(g => g.Models).Select(m => m.LineNumber).SequenceEqual(new[] { 2, 3, 5, 6 }));
            Check(Names(plan).SequenceEqual(new[] { "X_Иван.rvt", "x_Иван_02.rvt", "X_Иван_03.rvt", "y_Иван.rvt" }));
            Check(plan.Groups[1].SessionIndex == 2 && Models(plan)[2].Name.CollisionSuffix == "_03");
        });
        yield return ("Output names preserve braces/Cyrillic/spaces and sanitize only generated user suffixes", () =>
        {
            var plan = Plan("RSN://a/Тест/{user} Корпус.rvt", user: "Иван:Петров/А. "); var model = Models(plan)[0];
            Check(model.EstimatedFileName == "{user} Корпус_Иван_Петров_А.rvt");
            Check(model.Name.DisplayName == "{user} Корпус_<пользователь Revit>.rvt");
            Check(model.Name.Compose("Ewg", "fallback") == "{user} Корпус_Ewg.rvt");
            Check(model.Name.Compose(" ", "Windows") == "{user} Корпус_Windows.rvt");
            Check(model.Name.Compose(null, "") == "{user} Корпус_user.rvt");
        });
        yield return ("Numeric user and literal numeric model endings cannot alias estimated output names", () =>
        {
            var plan = Plan("RSN://a/A/x.rvt\nRSN://a/B/x.rvt\nRSN://a/x_02.rvt", user: "02");
            Check(Names(plan).SequenceEqual(new[] { "x_02.rvt", "x_02_02.rvt", "x_02_02_02.rvt" }));
            Check(Models(plan)[2].Name.CollisionSuffix == "_02");
            Check(Models(plan).Select(m => m.Name.DisplayName).Distinct(StringComparer.OrdinalIgnoreCase).Count() == 3);
        });
        yield return ("Detached names are independent of username and retain cross-group ordinals", () =>
        {
            var plan = Plan("RSN://a/A/x.rvt\n\nRSN://a/B/X.rvt", "detach", user: "?");
            Check(Names(plan).SequenceEqual(new[] { "x_отсоединено.rvt", "X_отсоединено_02.rvt" }));
            Check(Models(plan).All(m => !m.Name.NeedsUserSuffix && m.Name.DisplayName == m.EstimatedFileName));
            Check(Models(plan)[1].Name.Compose("another", "different") == "X_отсоединено_02.rvt");
        });
        yield return ("Ordinals beyond 99 stay ordered and culture-independent", () =>
        {
            var original = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-SA");
                var plan = Plan(string.Join('\n', Enumerable.Range(1, 101).Select(i => $"RSN://a/F{i}/x.rvt")));
                Check(Names(plan)[99] == "x_Иван_100.rvt" && Names(plan)[100] == "x_Иван_101.rvt");
                Check(plan.RunDirectory == @"C:\Results\Revit_Batch_2026.10.19.17.11.25");
            }
            finally { CultureInfo.CurrentCulture = original; }
        });
        yield return ("Run folder occupation checks files and folders without reserving anything", () =>
        {
            var queried = new List<string>();
            var plan = BatchOutputPlanner.Create(Parse("RSN://a/x.rvt"), @"C:\Results\", Started, "local", false, false, "Иван",
                occupied: p => { queried.Add(p); return queried.Count < 4; });
            Check(plan.RunDirectory == @"C:\Results\Revit_Batch_2026.10.19.17.11.25_04");
            Check(queried.Select(p => p.Split('_').Last()).SequenceEqual(new[] { "2026.10.19.17.11.25", "02", "03", "04" }));
        });
        yield return ("Backup estimate includes fixed children and the full dynamic slog filename", () =>
        {
            var shortPath = BatchOutputPlanner.Measure(@"C:\X", "a_Иван.rvt");
            Check(shortPath.ResultLength == 15 && shortPath.BackupDirectoryLength == 18 && shortPath.BackupFileLength == 51);
            var longPath = BatchOutputPlanner.Measure(@"C:\X", new string('m', 80) + ".rvt");
            Check(longPath.ResultLength == 89 && longPath.BackupDirectoryLength == 92 && longPath.BackupChildNameLength == 85 && longPath.BackupFileLength == 178);
        });
        yield return ("Backup-only length failures retain every offending physical line and reject summary", () =>
        {
            var document = Parse("# line\nRSN://a/x.rvt\n\nRSN://a/y.rvt");
            var plan = BatchOutputPlanner.Create(document, @"C:\" + new string('r', 130), Started, "local", false, false, "Иван");
            // RVT paths fit while doubled stem inside _backup can exceed a lower configured limit.
            var limit = Models(plan)[0].Paths.ResultLength;
            var rejected = BatchOutputPlanner.Create(document, plan.OutputRoot, Started, "local", false, false, "Иван", limit);
            Check(!rejected.Valid && rejected.Issues.All(i => i.Reason != "путь RVT"));
            Check(rejected.Issues.Select(i => i.LineNumber).Distinct().SequenceEqual(new[] { 2, 4 }));
            Throws(() => BatchOutputPlanner.Summary(rejected, "unchecked"));
            var boundary = BatchOutputPlanner.Create(document, @"C:\X", Started, "local", false, false, "Иван");
            var exact = Models(boundary)[0].Paths.BackupFileLength;
            Check(BatchOutputPlanner.Create(document, @"C:\X", Started, "local", false, false, "Иван", exact).Valid);
            Check(!BatchOutputPlanner.Create(document, @"C:\X", Started, "local", false, false, "Иван", exact - 1).Valid);
        });
        yield return ("Runtime username can exceed the Windows estimate and requires a later measured check", () =>
        {
            var plan = Plan("RSN://a/x.rvt"); var name = Models(plan)[0].Name;
            Check(plan.Valid && BatchOutputPlanner.Measure(plan.RunDirectory, name.Compose(new string('a', 200), "Иван")).BackupFileLength > 250);
        });
        yield return ("Planning rejects invalid list/mode/settings before exposing a successful summary", () =>
        {
            Throws(() => Plan("RSN://a/x.rvt\nRSN://A/X.RVT"));
            Throws(() => Plan("RSN://a/x.rvt", "bad"));
            foreach (var bad in new[] { 0, -1, 260 }) Throws(() => BatchOutputPlanner.ValidateLimits(bad, 4));
            Throws(() => BatchOutputPlanner.ValidateLimits(250, 0));
        });
        yield return ("Summary preserves three availability outcomes and threshold uses greater-than only", () =>
        {
            var plan = Plan("RSN://a/x.rvt\n\nRSN://a/y.rvt");
            foreach (var availability in new[] { "Наличие моделей на сервере: проверено", "Наличие моделей на сервере: не проверено (пропущено пользователем)", "Наличие моделей на сервере: проверено частично (a — проверено; b — пропущено пользователем)" })
            {
                var text = BatchOutputPlanner.Summary(plan with { SessionWarningThreshold = 2, Audit = true, OpenAllWorksets = true }, availability);
                Check(text.Contains(availability) && text.Contains("(Audit): Да; рабочие наборы: Все"));
                Check(text.Contains("x_<пользователь Revit>.rvt") && !text.Contains("Внимание:"));
                Check(text.IndexOf("строка 1:", StringComparison.Ordinal) < text.IndexOf("строка 3:", StringComparison.Ordinal));
            }
            var warning = BatchOutputPlanner.Summary(plan with { SessionWarningThreshold = 1 }, "unchecked");
            Check(warning.Contains("Внимание: одновременно будет запущено сеансов Revit: 2 (рекомендуется не более 1)."));
        });
        yield return ("Preview command validates choices, snapshots input, exports boot/summary and creates no result directory", () => InDirectory(dir =>
        {
            var file = Fixture(dir); var root = Path.Combine(dir, "output"); Directory.CreateDirectory(root);
            var boot = Path.Combine(dir, "boot.log"); File.WriteAllText(boot, "preview boot marker");
            var previous = Environment.GetEnvironmentVariable("REVIT_BATCH_BOOT_LOG"); Environment.SetEnvironmentVariable("REVIT_BATCH_BOOT_LOG", boot);
            try
            {
                var text = new StringWriter();
                Check(Run(dir, "\n\nwrong\n1\n1\n1\n\"" + root + Path.DirectorySeparatorChar + "\"\n", text, file) == 0);
                var job = Job(dir); var logs = Path.Combine(job, "_logs");
                Check(File.ReadAllBytes(file).SequenceEqual(File.ReadAllBytes(Path.Combine(logs, "list.txt"))));
                Check(!Directory.EnumerateFileSystemEntries(root).Any());
                var report = File.ReadAllText(Directory.GetFiles(job, "RevitBatch_Diagnostic_*.txt").Single());
                Check(report.Contains("Предварительный расчёт имён, путей и сводки завершён") && report.Contains("preview boot marker"));
                Check(report.Contains("plan-summary.txt") && report.Contains("Test_<пользователь Revit>_02.rvt"));
                Check(!report.Contains("Нет подтверждения ready") && text.ToString().Contains("Введите 1 или 2."));
                Check(!File.Exists(Path.Combine(logs, "session-1.manifest.json")) && !File.Exists(Path.Combine(logs, "environment.json")));
                var events = EventReader.Read(Path.Combine(logs, "plan-preview.events.jsonl")).Events;
                Check(events.Last().Type == "planPreviewCompleted" && !events.Any(e => e.Type.StartsWith("rest") || e.Type == "processStarted"));
                Check(events.Select(e => e.Sequence).SequenceEqual(Enumerable.Range(1, events.Count).Select(i => (long)i)));
            }
            finally { Environment.SetEnvironmentVariable("REVIT_BATCH_BOOT_LOG", previous); }
        }));
        yield return ("Preview remembers only a length-valid root; rejected previous root is replaced after retry", () => InDirectory(dir =>
        {
            var profile = Path.Combine(dir, "profile"); Directory.CreateDirectory(profile);
            var root = Path.Combine(dir, "output"); Directory.CreateDirectory(root);
            var tooLong = Path.Combine(root, new string('r', 170)); Directory.CreateDirectory(tooLong);
            Contract.WriteJson(Path.Combine(profile, "preferences.json"), new OutputFolderPreferences(tooLong));
            var text = new StringWriter();
            Check(Run(dir, "\n2\n2\n2\n\n" + root + "\n", text, Fixture(dir)) == 0);
            Check(text.ToString().Contains("Пути результатов не приняты:") && text.ToString().Contains("Test_отсоединено_02.rvt"));
            Check(Contract.ReadJson<OutputFolderPreferences>(Path.Combine(profile, "preferences.json")).OutputDirectory == root);
            var data = Contract.ReadJson<System.Text.Json.JsonElement>(Path.Combine(Job(dir), "_logs", "preview-plan.json"));
            Check(data.GetProperty("attempts").GetArrayLength() == 2 && data.GetProperty("outcome").GetString() == "previewed");
            Check(!Directory.EnumerateFileSystemEntries(tooLong).Any() && !Directory.GetDirectories(root, "Revit_Batch_*").Any());
        }));
        yield return ("Preview rejects malformed input before options and accepts the next snapshot", () => InDirectory(dir =>
        {
            var file = Fixture(dir); var bad = Path.Combine(dir, "bad.txt"); File.WriteAllText(bad, "wrong\nRSN://a/x.rvt\nrsn://A/X.rvt");
            var text = new StringWriter();
            Check(Run(dir, bad + "\n\n1\n1\n1\n" + dir + "\n", text, file) == 0);
            Check(text.ToString().Contains("строка 1:") && text.ToString().Contains("строка 3:"));
            Check(File.ReadAllBytes(bad).SequenceEqual(File.ReadAllBytes(Path.Combine(Job(dir), "_logs", "list-attempt-001.txt"))));
        }));
        yield return ("Real occupied folder/file names are skipped without touching them or creating a reservation", () => InDirectory(dir =>
        {
            var root = Path.Combine(dir, "output"); Directory.CreateDirectory(root);
            var name = "Revit_Batch_2026.10.19.17.11.25";
            File.WriteAllText(Path.Combine(root, name), "occupied file"); Directory.CreateDirectory(Path.Combine(root, name + "_02"));
            var text = new StringWriter(); Check(Run(dir, "\n1\n1\n1\n" + root + "\n", text, Fixture(dir)) == 0);
            Check(text.ToString().Contains(name + "_03"));
            Check(!Directory.Exists(Path.Combine(root, name + "_03")) && File.ReadAllText(Path.Combine(root, name)) == "occupied file");
            Check(Directory.EnumerateFileSystemEntries(root).Count() == 2);
        }));
        yield return ("Rejected length and EOF preserve the previously accepted preference", () => InDirectory(dir =>
        {
            var root = Path.Combine(dir, "output"); Directory.CreateDirectory(root);
            var tooLong = Path.Combine(root, new string('r', 170)); Directory.CreateDirectory(tooLong);
            var profile = Path.Combine(dir, "profile"); Directory.CreateDirectory(profile);
            var preferences = Path.Combine(profile, "preferences.json"); Contract.WriteJson(preferences, new OutputFolderPreferences(root));
            var before = File.ReadAllBytes(preferences);
            Check(Run(dir, "\n1\n1\n1\n" + tooLong + "\n", new StringWriter(), Fixture(dir)) == 1);
            Check(before.SequenceEqual(File.ReadAllBytes(preferences)) && !Directory.EnumerateFileSystemEntries(tooLong).Any());
        }));
        yield return ("Preview retains accepted bytes and fixed timestamp after source file changes", () => InDirectory(dir =>
        {
            var file = Fixture(dir); var original = File.ReadAllBytes(file);
            var settings = Path.Combine(dir, "settings.json"); Contract.WriteJson(settings, new Settings());
            var input = new ChangingReader("\n1\n1\n1\n" + dir + "\n", () => File.WriteAllText(file, "RSN://a/changed.rvt"));
            Check(PreviewPlanCommand.Run(null, input, new StringWriter(), Path.Combine(dir, "logs"), file, settings,
                Path.Combine(dir, "profile"), Started) == 0);
            var logs = Path.Combine(Job(dir), "_logs"); Check(original.SequenceEqual(File.ReadAllBytes(Path.Combine(logs, "list.txt"))));
            var data = Contract.ReadJson<System.Text.Json.JsonElement>(Path.Combine(logs, "preview-plan.json"));
            var plan = data.GetProperty("plan"); Check(plan.GetProperty("startedLocal").GetDateTimeOffset() == Started);
            Check(plan.GetProperty("groups")[0].GetProperty("models")[0].GetProperty("sourcePath").GetString() == "RSN://a/A/Test.rvt");
        }));
        yield return ("Preview cancellation at each input stage never becomes a completed plan", () => InDirectory(dir =>
        {
            foreach (var input in new[] { "", "\n", "\n1\n", "\n1\n1\n", "\n1\n1\n1\n" })
            {
                var trial = Path.Combine(dir, Guid.NewGuid().ToString("N")); Directory.CreateDirectory(trial);
                Check(Run(trial, input, new StringWriter(), Fixture(trial)) == 1);
                var job = Job(trial); var report = File.ReadAllText(Directory.GetFiles(job, "RevitBatch_Diagnostic_*.txt").Single());
                Check(report.Contains("Предварительный расчёт отменён") && !report.Contains("расчёт имён, путей и сводки завершён"));
                Check(!File.Exists(Path.Combine(job, "_logs", "list.txt")) && !File.Exists(Path.Combine(trial, "profile", "preferences.json")));
            }
        }));
        yield return ("Preview invalid settings and interrupted/later failed exports stay diagnostic", () => InDirectory(dir =>
        {
            var settings = Path.Combine(dir, "settings.json"); File.WriteAllText(settings, "{\"maxResultPathLength\":0}");
            Check(Run(dir, "", new StringWriter(), Fixture(dir), settings) == 1);
            Check(File.ReadAllText(Directory.GetFiles(Job(dir), "RevitBatch_Diagnostic_*.txt").Single()).Contains("Ошибка предварительного расчёта:"));
            var id = Guid.NewGuid().ToString("N"); var separate = Path.Combine(dir, "interrupted"); var logs = Path.Combine(separate, "_logs");
            Contract.WriteJson(Path.Combine(logs, "run-plan.json"), new { runId = id });
            var writer = new EventWriter(logs, id, "plan-preview"); writer.Write("planPreviewStarting", "planning");
            Check(File.ReadAllText(ReportExporter.Export(separate)).Contains("Предварительный расчёт не завершён"));
            writer.Write("planPreviewCompleted", "planning"); writer.Write("planPreviewFailed", "planning", new { reason = "disk full" });
            Check(ReportExporter.Describe(EventReader.Read(writer.PrimaryPath).Events).StartsWith("Ошибка предварительного расчёта:"));
        }));
    }
    private static BatchListDocument Parse(string value) => BatchListParser.Parse(Encoding.UTF8.GetBytes(value), "test.txt");
    private static BatchOutputPlan Plan(string value, string mode = "local", string user = "Иван") =>
        BatchOutputPlanner.Create(Parse(value), @"C:\Results", Started, mode, false, false, user, occupied: _ => false);
    private static OutputPlanModel[] Models(BatchOutputPlan p) => p.Groups.SelectMany(g => g.Models).ToArray();
    private static string[] Names(BatchOutputPlan p) => Models(p).Select(m => m.EstimatedFileName).ToArray();
    private static string Fixture(string dir)
    { var file = Path.Combine(dir, "input.txt"); File.WriteAllText(file, "RSN://a/A/Test.rvt\n\nRSN://a/B/Test.rvt"); return file; }
    private static int Run(string dir, string input, TextWriter output, string file, string? settings = null)
    {
        if (settings == null) { settings = Path.Combine(dir, "settings.json"); Contract.WriteJson(settings, new Settings()); }
        return PreviewPlanCommand.Run(null, new StringReader(input), output, Path.Combine(dir, "logs"), file, settings,
            Path.Combine(dir, "profile"), Started);
    }
    private static string Job(string dir) => Directory.GetDirectories(Path.Combine(dir, "logs")).Single();
    private sealed class ChangingReader(string content, Action change) : StringReader(content)
    {
        private int reads;
        public override string? ReadLine() { if (++reads == 2) change(); return base.ReadLine(); }
    }
    private static void Throws(Action run) { try { run(); } catch (InvalidDataException) { return; } throw new Exception("Expected InvalidDataException"); }
    private static void Check(bool value) { if (!value) throw new Exception("Output plan assertion failed"); }
    private static void InDirectory(Action<string> action)
    {
        var dir = Path.Combine(Path.GetTempPath(), "RevitBatchPlan-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try { action(dir); } finally { Directory.Delete(dir, true); }
    }
}
