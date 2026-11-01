using System.Text.Json;

namespace RevitBatch.Core;

public sealed record UiChoiceContext(string FileName, UiComboState Folder);
public sealed record UiFileSelection(long ListHandle, int Pid, string Status, string? Name, string? ItemType, bool? Selected,
    bool? Offscreen, UiChoiceContext? Before, UiChoiceContext? After, string[] CandidateNames, bool DirectoryScanComplete, string? Error, UiContainerObservation[]? ContainerChecks = null, string IdentityMethod = "native", long? DialogHandle = null);

public static class UiFileSelectionProof
{
    // The row, current filename, complete native folder and unique on-disk display candidate must agree.
    // A hidden extension alone never authorizes appending .rvt or borrowing a history entry.
    public static string Resolve(UiFileSelection? selection, UiChoiceContext current, string expected, int pid)
    {
        if (selection is not { Status: "complete", Error: null, Selected: true, Offscreen: false, DirectoryScanComplete: true } s ||
            s.Pid != pid || s.ListHandle <= 0 || !(s.IdentityMethod == "native" ? UiContainerMetadata.NativeChecksMatch(s.ContainerChecks, pid, s.ListHandle) : s.IdentityMethod == "anchoredAlias" && UiContainerAlias.Pair(s.ContainerChecks, pid, s.ListHandle, s.DialogHandle ?? 0)) || s.ItemType is not ("ControlType.DataItem" or "ControlType.ListItem") ||
            s.Before == null || s.After == null || s.Name == null || s.Name.Length > 512 || s.CandidateNames.Length != 1 ||
            JsonSerializer.Serialize(s.Before, Contract.Json) != JsonSerializer.Serialize(s.After, Contract.Json) ||
            JsonSerializer.Serialize(s.After, Contract.Json) != JsonSerializer.Serialize(current, Contract.Json)) return "";
        var file = expected.Replace('/', '\\').Split('\\')[^1];
        if (!file.EndsWith(".rvt", StringComparison.OrdinalIgnoreCase)) return "";
        var stem = file[..^4];
        if (!string.Equals(s.Name, file, StringComparison.OrdinalIgnoreCase) && !string.Equals(s.Name, stem, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(current.FileName, file, StringComparison.OrdinalIgnoreCase) && !string.Equals(current.FileName, stem, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(s.CandidateNames[0], file, StringComparison.OrdinalIgnoreCase)) return "";
        return UiChoice.ResolveFile(file, current.Folder, expected);
    }
    public static string FromSample(UiDefaultSample sample, string expected, int pid)
    {
        if (sample.Accessibility is not { Status: "complete", Error: null, Scope: "dialogControls", FileSelection: { } selection } a ||
            a.Pid != pid || a.WindowHandle != sample.WindowHandle || selection.IdentityMethod == "anchoredAlias" && selection.DialogHandle != sample.WindowHandle || sample.Pid != pid || sample.FileNameText == null || sample.Controls == null) return "";
        var lists = sample.Controls.Where(c => c.Handle == selection.ListHandle && c.Pid == pid && c.ControlId == 1 && c.ClassName == "SysListView32" && c.Visible && c.Enabled).ToArray();
        var nodes = a.Nodes.Where(n => n.Handle == selection.ListHandle && n.Pid == pid && n.ControlType == "ControlType.DataGrid" && n.ClassName == "SysListView32" && n.AutomationId == "1" && !n.Offscreen && !n.ContentExcluded).ToArray();
        if (lists.Length != 1 || nodes.Length != 1 || !sample.Controls.Any(c => c.Handle == lists[0].ParentHandle && c.Pid == pid && c.ClassName == "SHELLDLL_DefView") ||
            nodes[0].Parent < 0 || nodes[0].Parent >= a.Nodes.Length || a.Nodes[nodes[0].Parent].ClassName != "SHELLDLL_DefView") return "";
        if (selection.IdentityMethod == "anchoredAlias" && (selection.ContainerChecks is not { Length: 2 } ||
            selection.ContainerChecks.Any(c => c.Anchor?.Before is not { } b || b.List != lists[0] || !sample.Controls.Contains(b.Parent)))) return "";
        var folders = sample.Combos.Where(c => c.ControlId == 13001).ToArray();
        return folders.Length == 1 ? Resolve(selection, new(sample.FileNameText, folders[0]), expected, pid) : "";
    }
    public static string[] Candidates(string directory, string displayed, out bool complete, CancellationToken stop = default)
    {
        stop.ThrowIfCancellationRequested();
        complete = false; var names = new List<string>(); var count = 0; var watch = System.Diagnostics.Stopwatch.StartNew();
        if (string.IsNullOrEmpty(displayed) || displayed.IndexOfAny(['\\', '/', ':']) >= 0) return [];
        foreach (var entry in Directory.EnumerateFileSystemEntries(directory))
        {
            stop.ThrowIfCancellationRequested();
            if (++count > 512 || watch.ElapsedMilliseconds > 1500) return names.ToArray();
            var name = Path.GetFileName(entry); var attrs = File.GetAttributes(entry);
            var shown = (attrs & FileAttributes.Directory) != 0 ? name : Path.GetFileNameWithoutExtension(name);
            if (name.Equals(displayed, StringComparison.OrdinalIgnoreCase) || shown.Equals(displayed, StringComparison.OrdinalIgnoreCase))
            {
                // Directories/reparse points are ambiguity, never an expected RVT candidate.
                names.Add((attrs & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0 ? "[non-file]" + name : name);
            }
        }
        complete = true; return names.ToArray();
    }
}
