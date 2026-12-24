using System.Text.Json.Serialization;

namespace RevitBatch.Core;

// Identity only: no Name/Value is collected. Foreign/protected identities expose only PID and exclusion.
public sealed record UiContainerIdentity(int Pid, long Handle, string ControlType, string AutomationId, string ClassName,
    [property: JsonRequired] bool ContentExcluded, bool? Offscreen, int[]? RuntimeId = null);
public sealed record UiContainerObservation(string Phase, string Status, UiContainerIdentity? List, UiContainerIdentity? Container,
    UiContainerIdentity[] Ancestors, bool? SameElement, string? Error, UiAliasAnchor? Anchor = null);

public static class UiContainerMetadata
{
    public static bool NativeChecksMatch(UiContainerObservation[]? checks, int pid, long handle)
    {
        if (checks == null) return true; // Older DTOs have no supplemental identity evidence.
        Validate(checks, pid);
        return checks.Length == 2 && checks[0].Phase == "beforeRowName" && checks[1].Phase == "afterRowRead" &&
            checks.All(c => c.Status == "complete" && c.Error == null && c.Anchor == null && c.Ancestors.All(n => n.Pid == pid && !n.ContentExcluded) && c.List is { ContentExcluded: false } l && l.Pid == pid && l.Handle == handle &&
                c.Container is { ContentExcluded: false } n && n.Pid == pid && n.Handle == handle);
    }
    public static void Validate(UiContainerObservation[]? checks, int pid)
    {
        if (checks == null) return; // Legacy metadata cannot establish a new permission.
        if (checks.Length > 2 || checks.Select(c => c.Phase).Distinct().Count() != checks.Length ||
            checks.Length == 2 && (checks[0].Phase != "beforeRowName" || checks[1].Phase != "afterRowRead")) throw new InvalidDataException("Некорректные фазы сведений о контейнере UIA.");
        foreach (var c in checks)
        {
            if (c.Phase is not ("beforeRowName" or "afterRowRead") || c.Status is not ("complete" or "excluded" or "truncated" or "error") ||
                c.Ancestors.Length > 8 || c.Error?.Length > 512) throw new InvalidDataException("Превышены границы сведений о контейнере UIA.");
            if (c.Anchor is { } a)
            {
                if (a.Status is not ("complete" or "error") || a.Error?.Length > 512) throw new InvalidDataException("Некорректная привязка UIA к HWND.");
                foreach (var frame in new[] { a.Before, a.After }.Where(f => f != null))
                    if (new[] { frame!.Window, frame.Parent, frame.List }.Any(n => n.Pid != pid || n.Handle <= 0 || n.ParentHandle < 0 || n.ClassName.Length > 128 || n.Text != "")) throw new InvalidDataException("Чужая нативная привязка списка.");
            }
            foreach (var n in new[] { c.List, c.Container, c.Anchor?.Element, c.Anchor?.Root }.Concat(c.Ancestors).Where(n => n != null))
            {
                if (n!.Pid < 0 || n.Handle < 0 || n.ControlType.Length > 128 || n.ClassName.Length > 512 || n.AutomationId.Length > 512 || n.RuntimeId?.Length > 32 ||
                    (n.Pid != pid || n.ContentExcluded) && (!n.ContentExcluded || n.Handle != 0 || n.ControlType != "" || n.ClassName != "" || n.AutomationId != "" || n.Offscreen != null || n.RuntimeId is { Length: > 0 }))
                    throw new InvalidDataException("Чужие/защищённые сведения о контейнере UIA не исключены.");
            }
        }
    }
}
