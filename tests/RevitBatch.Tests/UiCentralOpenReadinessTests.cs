using RevitBatch.Core;

internal static partial class UiDefaultTests
{
    private static IEnumerable<(string Name, Func<Task> Run)> CentralOpenReadinessCases()
    {
        foreach (var kind in new[] { "valid", "local", "detach", "audit", "missing", "duplicate", "foreign", "parent", "hidden", "disabled", "name", "style", "indeterminate", "missingState", "wrongFile", "badMenu" })
            yield return Case("Central-open observation requires the bound file and three unchecked options: " + kind, dir =>
            {
                var (_, sample) = ProposalFixture();
                var options = new[] {
                    new UiNativeControl(301, 100, 2001, 3601, "Button", true, true, "Создать новый локальный", 1342373891, 0),
                    new UiNativeControl(302, 100, 2001, 2274, "Button", true, true, "Отсое&динить от файла хранилища", 1342382083, 0),
                    new UiNativeControl(303, 100, 2001, 2275, "Button", true, true, "Проверит&ь", 1342242819, 0) };
                if (kind == "local") options[0] = options[0] with { ButtonState = 1 };
                if (kind == "detach") options[1] = options[1] with { ButtonState = 1 };
                if (kind == "audit") options[2] = options[2] with { ButtonState = 1 };
                if (kind == "missing") options = options.Skip(1).ToArray();
                if (kind == "duplicate") options = [.. options, options[0]];
                if (kind == "foreign") options[0] = options[0] with { Pid = 999 };
                if (kind == "parent") options[0] = options[0] with { ParentHandle = 999 };
                if (kind == "hidden") options[0] = options[0] with { Visible = false };
                if (kind == "disabled") options[0] = options[0] with { Enabled = false };
                if (kind == "name") options[0] = options[0] with { Text = "Other" };
                if (kind == "style") options[0] = options[0] with { Style = 0 };
                if (kind == "indeterminate") options[0] = options[0] with { ButtonState = 2 };
                if (kind == "missingState") options[0] = options[0] with { ButtonState = null };
                sample = sample with { Controls = [.. sample.Controls!, .. options] };
                if (kind == "wrongFile") sample = sample with { FilePath = @"C:\Other.rvt" };
                if (kind == "badMenu") sample = sample with { Accessibility = sample.Accessibility! with { OpenMenu = null } };
                if (kind == "valid") UiCentralOpenReadiness.Check(sample, @"C:\revittest\Run\File.rvt", 2001);
                else Throws(() => UiCentralOpenReadiness.Check(sample, @"C:\revittest\Run\File.rvt", 2001));
            });
    }
}
