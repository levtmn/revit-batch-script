using System.Text.Json;
using System.Text.Json.Serialization;

namespace RevitBatch.Core;

public sealed record UiMenuItem(int Index, uint Id, uint Type, uint State, long SubMenu, string Text, UiPixelRect Bounds);
public sealed record UiMenuFrame(long Window, int Pid, uint Thread, uint DialogThread, long Owner, uint GuiFlags,
    long Menu, string ClassName, bool Visible, UiPixelRect Bounds, UiMenuItem[] Items, int CheckedChildren, [property: JsonRequired] bool ContentAllowed);
public sealed record UiMenuOwnerHint(uint Thread, uint Flags, UiContainerIdentity Owner);
public sealed record UiOpenMenuObservation(string Status, UiDialogVisualFrame? DialogBefore, UiDialogVisualFrame? DialogAfter,
    UiChoiceContext? ContextBefore, UiChoiceContext? ContextAfter, UiMenuFrame? Before, UiMenuFrame? After, UiPngPayload? Image, string? Error, UiMenuOwnerHint? Hint = null);

public static class UiOpenMenu
{
    public const string Operation = "inspect-open-menu";
    public static void Validate(UiOpenMenuObservation? observation, int pid, long window)
    {
        if (observation == null) return;
        var o = observation;
        if (o.Hint is { } hint)
        {
            var h = hint.Owner;
            if (hint.Thread == 0 || (hint.Flags & ~0x1Cu) != 0 || h.RuntimeId != null || h.ControlType.Length > 128 || h.ClassName.Length > 128 || h.AutomationId.Length > 32 ||
                h.ContentExcluded && (h.Handle != 0 || h.ControlType != "" || h.ClassName != "" || h.AutomationId != "" || h.Offscreen != null) ||
                !h.ContentExcluded && (h.Pid != pid || h.Handle <= 0 || h.ControlType != "nativeMenuOwner"))
                throw new InvalidDataException("Некорректные диагностические сведения владельца меню.");
        }
        if (o.Status is not ("absent" or "complete" or "error") || o.Error?.Length > 512) throw new InvalidDataException("Некорректный статус осмотра меню.");
        foreach (var d in new[] { o.DialogBefore, o.DialogAfter })
            if (d != null) UiDialogVisualProof.Validate(new("error", "PrintWindow", d, null, null, null, 0, 0, 0, null, null, "Metadata only."), pid, window);
        foreach (var c in new[] { o.ContextBefore, o.ContextAfter })
            if (c != null && (c.FileName.Length > 512 || c.Folder.Items.Length > 32 || c.Folder.Items.Any(n => n.Length > 512))) throw new InvalidDataException("Превышены границы контекста меню.");
        foreach (var f in new[] { o.Before, o.After })
        {
            if (f == null) continue;
            var d = o.DialogBefore ?? throw new InvalidDataException("У меню нет собственного окна открытия.");
            if (!f.ContentAllowed || f.CheckedChildren is < 0 or > 64 || f.Window <= 0 || f.Window == window || f.Window == d.Open.Handle || f.Pid != pid || f.Thread == 0 || f.Thread != f.DialogThread ||
                f.Owner != window && f.Owner != d.Open.Handle || (f.GuiFlags & 0x14) != 0x14 || (f.GuiFlags & ~0x1Cu) != 0 || (f.GuiFlags & 8) != 0 ||
                f.Menu <= 0 || f.ClassName != "#32768" || !f.Visible || !Dimensions(f.Bounds) || !Near(f.Bounds, d.OpenBounds, d.Dpi) || f.Items.Length is < 1 or > 32 ||
                f.Items.Where((n, i) => n.Index != i || n.Text.Length > 512 || n.SubMenu < 0 || !Inside(n.Bounds, f.Bounds)).Any())
                throw new InvalidDataException("Меню не связано с собственным видимым окном/потоком/владельцем/геометрией.");
        }
        if (o.Status != "complete")
        {
            if (o.Image != null || o.Status == "error" && string.IsNullOrEmpty(o.Error) || o.Status == "absent" && (o.Before != null || o.After != null || o.Error != null))
                throw new InvalidDataException("Незавершённое меню не должно содержать пиксели или готовое меню.");
            return;
        }
        if (o.Error != null || o.DialogBefore == null || o.DialogBefore != o.DialogAfter || o.ContextBefore == null || o.ContextAfter == null ||
            JsonSerializer.Serialize(o.ContextBefore, Contract.Json) != JsonSerializer.Serialize(o.ContextAfter, Contract.Json) || o.Before == null || o.After == null ||
            JsonSerializer.Serialize(o.Before, Contract.Json) != JsonSerializer.Serialize(o.After, Contract.Json) || o.Image == null ||
            o.Image.Width != o.Before.Bounds.Right - o.Before.Bounds.Left || o.Image.Height != o.Before.Bounds.Bottom - o.Before.Bounds.Top)
            throw new InvalidDataException("Меню/контекст/границы изменились или снимок неполон.");
        UiDialogVisualProof.ValidatePng(o.Image);
        if (o.Hint is { } current && (current.Thread != o.Before.DialogThread || current.Flags != o.Before.GuiFlags ||
            current.Owner.ContentExcluded || current.Owner.Pid != pid || current.Owner.Handle != o.Before.Owner))
            throw new InvalidDataException("Диагностический владелец не согласуется с готовым снимком меню.");
    }
    public static bool Bound(UiOpenMenuObservation o, UiDefaultSample sample, string expected, int pid)
    {
        Validate(o, pid, sample.WindowHandle);
        if (o.Status != "complete" || !sample.Complete || sample.ClassName != "#32770" || !VerificationTarget.SamePath(sample.FilePath, expected) ||
            UiFileSelectionProof.FromSample(sample, expected, pid) != expected || sample.Accessibility!.Nodes.Any(n => n.ContentExcluded) ||
            UiFileSelectionProof.Resolve(sample.Accessibility.FileSelection, o.ContextBefore!, expected, pid) != expected) return false;
        var d = o.DialogBefore!;
        return sample.Controls != null && new[] { d.Anchor.Parent, d.Anchor.List, d.Open, d.Worksets }.All(n => sample.Controls.Count(c => c == n) == 1) &&
            sample.Accessibility.FileSelection!.ListHandle == d.Anchor.List.Handle;
    }
    // Adjacency helps scope diagnostics; it does not prove which physical button was clicked.
    private static bool Near(UiPixelRect menu, UiPixelRect button, int dpi)
    {
        var gap = 32L * dpi / 96;
        return menu.Left <= (long)button.Right + gap && menu.Right >= (long)button.Left - gap &&
            Math.Min(Math.Abs((long)menu.Top - button.Bottom), Math.Abs((long)menu.Bottom - button.Top)) <= gap;
    }
    private static bool Dimensions(UiPixelRect r) => (long)r.Right - r.Left is > 0 and <= UiDialogVisualProof.MaxWidth && (long)r.Bottom - r.Top is > 0 and <= UiDialogVisualProof.MaxHeight;
    private static bool Inside(UiPixelRect r, UiPixelRect outer) => r.Left >= outer.Left && r.Top >= outer.Top && r.Right <= outer.Right && r.Bottom <= outer.Bottom && r.Right > r.Left && r.Bottom > r.Top;
}
