namespace RevitBatch.Core;

public static class UiChoice
{
    public const string Operation = "inspect-workset-choice";
    // Local drive breadcrumb must match every directory component. Never use filename history.
    public static string ResolveFile(string text, UiComboState folder, string expected)
    {
        text = text.Trim().Trim('"');
        if (Path.IsPathFullyQualified(text)) return text.EndsWith(".rvt", StringComparison.OrdinalIgnoreCase) ? text : "";
        var path = expected.Replace('/', '\\'); var slash = path.LastIndexOf('\\');
        if (path.Length < 4 || path[1] != ':' || path[2] != '\\' || slash < 2 || text.Contains('\\') || text.Contains('/') ||
            !string.Equals(text, path[(slash + 1)..], StringComparison.OrdinalIgnoreCase) || folder.ControlId != 13001 || folder.ClassName != "ComboBox" || folder.Visible != true) return "";
        var parts = slash > 2 ? path[3..slash].Split('\\', StringSplitOptions.RemoveEmptyEntries) : [];
        var drive = "(" + path[..2] + ")";
        var anchors = folder.Items.Select((x, i) => (x, i)).Where(x => x.x.EndsWith(drive, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (anchors.Length != 1) return "";
        var start = anchors[0].i;
        if (folder.SelectedIndex != start + parts.Length || folder.Items.Length != folder.SelectedIndex + 1 ||
            !folder.Items.Skip(start + 1).SequenceEqual(parts, StringComparer.OrdinalIgnoreCase) ||
            folder.CurrentText != folder.Items[folder.SelectedIndex]) return "";
        return expected;
    }
    public static bool ProposedAll(UiDefaultSample sample, string path, int pid)
    {
        var c = UiDefault.SelectedAll(sample, path, pid);
        return c.ControlId == 2389 && c.Visible == true && c.CurrentText?.Replace("&", "", StringComparison.Ordinal).Trim() == "Все" &&
            sample.Controls?.Any(n => n.Handle == c.Handle && n.Pid == pid && n.ControlId == 2389 && n.ClassName == "ComboBox" && n.Visible && n.Enabled) == true;
    }
}
