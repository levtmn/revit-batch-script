using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using RevitBatch.Core;

namespace RevitBatch.Addin;

internal sealed partial class UiDefaultDialogReader
{
    // Native getters/rendering only, on the same single MTA worker as selected-file inspection.
    internal static UiOpenMenuObservation CaptureOpenMenu(nint window, int pid, string expected, UiFileSelection selection, Stopwatch watch, CancellationToken stop)
    {
        UiDialogVisualFrame? before = null, after = null; UiChoiceContext? cb = null, ca = null; UiMenuFrame? mb = null, ma = null;
        UiMenuOwnerHint? hint = null;
        try
        {
            Budget();
            if (!CustomFileDialog(window, pid)) throw new InvalidOperationException("Custom Open dialog changed.");
            var thread = GetWindowThreadProcessId(window, out var owner);
            var gui = new GuiThreadInfo { Size = (uint)Marshal.SizeOf<GuiThreadInfo>() };
            if (owner != pid || thread == 0 || !GetGUIThreadInfo(thread, ref gui)) throw new InvalidOperationException("Owned GUI thread unavailable.");
            hint = Hint(thread, gui);
            if ((gui.Flags & 0x14) != 0x14) return new("absent", null, null, null, null, null, null, null, null, hint);
            before = VisualFrame(window, (nint)selection.ListHandle, pid, watch, stop);
            cb = ReadChoiceContext(window, pid, watch, stop);
            if (UiFileSelectionProof.Resolve(selection, cb, expected, pid) != expected) throw new InvalidOperationException("Current file is not bound before menu reading.");
            mb = Frame(before);
            var png = RenderPng((nint)mb.Window, mb.Bounds, watch, stop);
            Budget(); after = VisualFrame(window, (nint)selection.ListHandle, pid, watch, stop);
            ca = ReadChoiceContext(window, pid, watch, stop); ma = Frame(after);
            var observation = new UiOpenMenuObservation("complete", before, after, cb, ca, mb, ma, png, null, hint);
            UiOpenMenu.Validate(observation, pid, window.ToInt64()); Budget(); return observation;
        }
        catch (Exception ex)
        {
            var error = ex.GetType().Name + ": " + ex.Message;
            return new("error", before, after, cb, ca, mb, ma, null, error.Length <= 512 ? error : error[..512], hint);
        }
        void Budget() { stop.ThrowIfCancellationRequested(); if (watch.ElapsedMilliseconds > 1500) throw new InvalidOperationException("Menu observation exceeded the shared worker budget."); }
        UiMenuOwnerHint Hint(uint thread, GuiThreadInfo info)
        {
            Budget(); GetWindowThreadProcessId(info.MenuOwner, out var ownerPid);
            var cls = ownerPid == pid ? Class(info.MenuOwner) : "";
            var excluded = ownerPid != pid || cls == "Edit" && (GetWindowLong(info.MenuOwner, -16) & 0x20) != 0;
            return new(thread, info.Flags & 0x1C, excluded ? new(ownerPid, 0, "", "", "", true, null) :
                new(ownerPid, info.MenuOwner.ToInt64(), "nativeMenuOwner", GetDlgCtrlID(info.MenuOwner).ToString(System.Globalization.CultureInfo.InvariantCulture), cls, false, !IsWindowVisible(info.MenuOwner)));
        }
        UiMenuFrame Frame(UiDialogVisualFrame dialog)
        {
            Budget();
            var rootThread = GetWindowThreadProcessId(window, out var rootPid);
            var info = new GuiThreadInfo { Size = (uint)Marshal.SizeOf<GuiThreadInfo>() };
            if (rootPid != pid || rootThread == 0 || !GetGUIThreadInfo(rootThread, ref info)) throw new InvalidOperationException("Owned menu thread changed.");
            hint = Hint(rootThread, info);
            if (info.MenuOwner != window && info.MenuOwner.ToInt64() != dialog.Open.Handle || !Owned(info.MenuOwner, pid))
                throw new InvalidOperationException("Active menu owner is not the exact Open dialog/button.");
            nint popup = 0; var count = 0; var visited = 0;
            EnumWindows((h, _) =>
            {
                if (++visited > 512 || stop.IsCancellationRequested || watch.ElapsedMilliseconds > 1500) return false;
                if (Owned(h, pid) && IsWindowVisible(h) && Class(h) == "#32768" && GetWindowThreadProcessId(h, out var popupPid) == rootThread) { popup = h; count++; }
                return true;
            }, 0);
            Budget();
            if (visited > 512 || count != 1 || !Owned(popup, pid) || !GetWindowRect(popup, out var rect)) throw new InvalidOperationException("A unique owned native popup is unavailable.");
            var bar = new MenuBarInfo { Size = (uint)Marshal.SizeOf<MenuBarInfo>() };
            if (!GetMenuBarInfo(popup, -4, 0, ref bar) || bar.Menu == 0) throw new InvalidOperationException("Popup HMENU binding unavailable.");
            var bounds = new UiPixelRect(rect.Left, rect.Top, rect.Right, rect.Bottom);
            var children = 0; var allowed = true;
            EnumChildWindows(popup, (child, _) =>
            {
                if (++children > 64 || stop.IsCancellationRequested || watch.ElapsedMilliseconds > 1500 || !Owned(child, pid) ||
                    Class(child) == "Edit" && (GetWindowLong(child, -16) & 0x20) != 0) { allowed = false; return false; }
                return true;
            }, 0);
            if (!allowed) throw new InvalidOperationException("Popup pixels/text excluded by child ownership/privacy/budget guard.");
            // Validate owner/thread/native class/adjacency before accessing menu text or rendering pixels.
            var frame = new UiMenuFrame(popup.ToInt64(), pid, GetWindowThreadProcessId(popup, out _), rootThread, info.MenuOwner.ToInt64(), info.Flags & 0x1C,
                bar.Menu.ToInt64(), Class(popup), IsWindowVisible(popup), bounds, [new(0, 0, 0, 0, 0, "", bounds)], children, true);
            UiOpenMenu.Validate(new("error", dialog, null, null, null, frame, null, null, "Guard check."), pid, window.ToInt64());
            var total = GetMenuItemCount(bar.Menu); if (total is < 1 or > 32) throw new InvalidOperationException("Menu item count exceeded bounds.");
            var items = new List<UiMenuItem>();
            for (var i = 0; i < total; i++)
            {
                Budget();
                if (!Owned(popup, pid) || !IsWindowVisible(popup)) throw new InvalidOperationException("Popup disappeared before item read.");
                var item = new MenuItemInfo { Size = (uint)Marshal.SizeOf<MenuItemInfo>(), Mask = 0x147 };
                if (!GetMenuItemInfo(bar.Menu, (uint)i, true, ref item) || item.Length > 512) throw new InvalidOperationException("Menu item metadata unavailable or excessive.");
                var buffer = Marshal.AllocHGlobal(513 * 2);
                try
                {
                    item.Text = buffer; item.Length = 513;
                    if (!GetMenuItemInfo(bar.Menu, (uint)i, true, ref item) || item.Length > 512 || !GetMenuItemRect(0, bar.Menu, (uint)i, out var r)) throw new InvalidOperationException("Menu item text/rectangle unavailable.");
                    var text = Marshal.PtrToStringUni(buffer, (int)item.Length) ?? "";
                    items.Add(new(i, item.Id, item.Type, item.State, item.SubMenu.ToInt64(), text, new(r.Left, r.Top, r.Right, r.Bottom)));
                }
                finally { Marshal.FreeHGlobal(buffer); }
            }
            Budget(); if (GetMenuItemCount(bar.Menu) != total) throw new InvalidOperationException("Menu item count changed.");
            return frame with { Items = items.ToArray() };
        }
    }
    [StructLayout(LayoutKind.Sequential)] private struct GuiThreadInfo { public uint Size, Flags; public nint Active, Focus, Capture, MenuOwner, MoveSize, Caret; public NativeRect CaretRect; }
    [StructLayout(LayoutKind.Sequential)] private struct MenuBarInfo { public uint Size; public NativeRect Bounds; public nint Menu, MenuWindow; public uint Flags; }
    [StructLayout(LayoutKind.Sequential)] private struct MenuItemInfo { public uint Size, Mask, Type, State, Id; public nint SubMenu, Checked, Unchecked; public nuint Data; public nint Text; public uint Length; public nint Bitmap; }
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetGUIThreadInfo(uint thread, ref GuiThreadInfo info);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetMenuBarInfo(nint window, int objectId, int item, ref MenuBarInfo info);
    [DllImport("user32.dll")] private static extern int GetMenuItemCount(nint menu);
    [DllImport("user32.dll", EntryPoint = "GetMenuItemInfoW")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetMenuItemInfo(nint menu, uint item, [MarshalAs(UnmanagedType.Bool)] bool byPosition, ref MenuItemInfo info);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetMenuItemRect(nint window, nint menu, uint item, out NativeRect rect);
}
