using System.Text.Json;

namespace RevitBatch.Core;

public sealed record UiNativeListAnchor(UiNativeControl Window, UiNativeControl Parent, UiNativeControl List);
public sealed record UiAliasAnchor(string Status, UiNativeListAnchor? Before, UiNativeListAnchor? After,
    UiContainerIdentity? Element, UiContainerIdentity? Root, bool? SameAsList, bool? SameAsContainer, string? Error);

public static class UiContainerAlias
{
    private static bool Id(int[]? a, int[]? b) => a is { Length: > 0 and <= 32 } && b != null && a.SequenceEqual(b);
    private static bool Own(UiContainerIdentity? n, int pid) => n is { ContentExcluded: false, Offscreen: false } && n.Pid == pid;
    private static bool Frame(UiNativeListAnchor n, int pid, long list, long window) =>
        new[] { n.Window, n.Parent, n.List }.All(c => c.Pid == pid && c.Handle > 0 && c.Visible && c.Enabled && c.Text == "") &&
        n.Window.Handle == window && n.Window.ClassName == "#32770" && n.Parent.ParentHandle == window && n.Parent.ClassName == "SHELLDLL_DefView" &&
        n.List.Handle == list && n.List.ParentHandle == n.Parent.Handle && n.List.ClassName == "SysListView32" && n.List.ControlId == 1;
    public static bool Matches(UiContainerObservation c, int pid, long list, long window)
    {
        var a = c.Anchor;
        return c.Status == "complete" && c.Error == null && c.SameElement == true && c.Ancestors.All(n => n.Pid == pid && !n.ContentExcluded) &&
            Own(c.List, pid) && c.List!.Handle == list && c.List.ControlType == "ControlType.DataGrid" && c.List.ClassName == "SysListView32" && c.List.AutomationId == "1" &&
            Own(c.Container, pid) && c.Container!.Handle == 0 && c.Container.ControlType == "ControlType.DataGrid" && c.Container.ClassName == "" && c.Container.AutomationId == "" &&
            a is { Status: "complete", Error: null, SameAsList: true, SameAsContainer: true, Before: { }, After: { } } &&
            Frame(a.Before, pid, list, window) && Frame(a.After, pid, list, window) && JsonSerializer.Serialize(a.Before, Contract.Json) == JsonSerializer.Serialize(a.After, Contract.Json) &&
            Own(a.Element, pid) && (a.Element!.Handle == 0 || a.Element.Handle == list) && a.Element.ControlType == "ControlType.DataGrid" &&
            Own(a.Root, pid) && a.Root!.Handle == window && a.Root.ControlType == "ControlType.Window" && a.Root.ClassName == "#32770" &&
            Id(c.List.RuntimeId, c.Container.RuntimeId) && Id(c.List.RuntimeId, a.Element.RuntimeId) && a.Root.RuntimeId is { Length: > 0 and <= 32 } && !Id(c.List.RuntimeId, a.Root.RuntimeId);
    }
    public static bool Pair(UiContainerObservation[]? checks, int pid, long list, long window)
    {
        UiContainerMetadata.Validate(checks, pid);
        if (checks is not { Length: 2 } || window <= 0 || checks[0].Phase != "beforeRowName" || checks[1].Phase != "afterRowRead" || !checks.All(c => Matches(c, pid, list, window))) return false;
        return JsonSerializer.Serialize(checks[0].Anchor!.Before, Contract.Json) == JsonSerializer.Serialize(checks[1].Anchor!.Before, Contract.Json) &&
            Id(checks[0].List!.RuntimeId, checks[1].List!.RuntimeId) && Id(checks[0].Anchor!.Root!.RuntimeId, checks[1].Anchor!.Root!.RuntimeId);
    }
}
