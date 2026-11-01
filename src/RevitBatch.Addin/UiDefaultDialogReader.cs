using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using RevitBatch.Core;

namespace RevitBatch.Addin;

// Read-only Win32 messages, confined to visible native dialogs in this exact process.
// No click, focus, key, selection, value-setting, or Revit document API occurs here.
internal sealed partial class UiDefaultDialogReader : IDisposable
{
    private readonly UiDefaultAccessReader accessibility = new();
    private const uint CdmGetFilePath = 0x465, CbGetCount = 0x146, CbGetCurSel = 0x147, CbGetLbText = 0x148, CbGetLbTextLen = 0x149, WmGetText = 0x0D;
    public UiDefaultSample[] Capture(string? expectedChoice = null, bool inspectMenu = false)
    {
        var result = new List<UiDefaultSample>(); var watch = Stopwatch.StartNew(); var pid = Environment.ProcessId;
        EnumWindows((window, _) =>
        {
            if (watch.ElapsedMilliseconds > 1500 || result.Count >= 8) return false;
            if (!Owned(window, pid) || !IsWindowVisible(window) || Class(window) != "#32770") return true;
            // CDM_* are class-specific WM_USER messages: never send them to an arbitrary #32770 warning.
            // Require the standard common-file-dialog control layout and its native Open button first.
            var button = GetDlgItem(window, 1);
            var nameEdit = GetDlgItem(window, 0x480); var nameCombo = GetDlgItem(window, 0x47C); var fileType = GetDlgItem(window, 0x470);
            var buttonText = Owned(button, pid) && Class(button) == "Button" ? Text(button, WmGetText, 128, pid, out var buttonTextRead) : "";
            var openButton = buttonText.Replace("&", "", StringComparison.Ordinal).Trim() is "Открыть" or "Open";
            var fileLayout = openButton && (Owned(nameEdit, pid) && Class(nameEdit) == "Edit" || Owned(nameCombo, pid) && Class(nameCombo) is "ComboBoxEx32" or "ComboBox") &&
                Owned(fileType, pid) && Class(fileType) == "ComboBox";
            var custom = CustomFileDialog(window, pid);
            var fileOk = false;
            var file = fileLayout ? Text(window, CdmGetFilePath, 1024, pid, out fileOk) : "";
            var source = fileLayout ? "standardCommonDialog" : "unsupported";
            var filenameText = ""; var filenameRead = false; var guardedEdit = false;
            if (!fileOk && custom)
            {
                // The real .29 Revit filename field is 13006. Read its current text, never its history as a path.
                var filename = FindControl(window, 13006, pid);
                var edit = GetDlgItem(filename, 1001);
                // .30 identifies this filename-only child. Do not read unrelated or password edits.
                guardedEdit = Owned(edit, pid) && Class(edit) == "Edit" && (GetWindowLong(edit, -16) & 0x20) == 0;
                file = Text(guardedEdit ? edit : filename, WmGetText, 1024, pid, out fileOk).Trim();
                if (file.Length > 1 && file[0] == '"' && file[^1] == '"') file = file[1..^1];
                filenameText = file; filenameRead = fileOk;
                fileOk &= Path.IsPathFullyQualified(file) && file.EndsWith(".rvt", StringComparison.OrdinalIgnoreCase);
                if (!fileOk) file = "";
                source = guardedEdit ? "revitFilename13006.edit1001" : "revitFilename13006";
            }
            var combos = new List<UiComboState>(); var controls = new List<UiNativeControl>(); var complete = true; var visited = 0;
            EnumChildWindows(window, (child, _) =>
            {
                if (++visited > 512 || watch.ElapsedMilliseconds > 1500) { complete = false; return false; }
                if (!Owned(child, pid)) return true;
                var cls = Class(child); var label = cls is "Static" or "Button" ? Text(child, WmGetText, 512, pid, out var textRead) : "";
                long? style = null, buttonState = null;
                if (cls == "Button")
                {
                    style = unchecked((uint)GetWindowLong(child, -16));
                    if (Number(child, 0xF2, 0, pid, out var state)) buttonState = unchecked((uint)state); // BM_GETSTATE, never BM_SET*.
                }
                controls.Add(new(child.ToInt64(), GetParent(child).ToInt64(), pid, GetDlgCtrlID(child), cls, IsWindowVisible(child), IsWindowEnabled(child), label, style, buttonState));
                if (cls != "ComboBox") return true;
                if (!Number(child, CbGetCount, 0, pid, out var count)) { complete = false; return true; }
                if (count < 0 || count > 32) { complete = false; return true; }
                if (!Number(child, CbGetCurSel, 0, pid, out var selected)) { complete = false; return true; }
                var items = new List<string>();
                for (var i = 0; i < count; i++)
                {
                    if (watch.ElapsedMilliseconds > 1500 || !Number(child, CbGetLbTextLen, i, pid, out var length) || length < 0 || length > 511)
                    { complete = false; break; }
                    var text = Text(child, CbGetLbText, 512, pid, out var ok, i);
                    if (!ok || text.Length != length) { complete = false; break; }
                    items.Add(text);
                }
                var currentRead = true;
                var current = custom ? Text(child, WmGetText, 512, pid, out currentRead) : "";
                if (!currentRead) complete = false;
                combos.Add(new(child.ToInt64(), GetDlgCtrlID(child), "ComboBox", selected, items.ToArray(), current, IsWindowVisible(child)));
                return true;
            }, 0);
            if (expectedChoice != null && custom && guardedEdit && filenameRead && !fileOk && combos.SingleOrDefault(c => c.ControlId == 13001) is { } folder)
            {
                file = UiChoice.ResolveFile(filenameText, folder, expectedChoice); fileOk = file.Length != 0;
                source = "revitFilename13006.edit1001+folder13001";
            }
            var access = custom ? accessibility.Capture(window, pid, expectedChoice, inspectMenu) : null;
            if (expectedChoice != null && custom && guardedEdit && filenameRead && !fileOk && combos.SingleOrDefault(c => c.ControlId == 13001) is { } selectedFolder)
            {
                var selected = access?.FileSelection;
                if (controls.Any(c => c.Handle == selected?.ListHandle && c.Pid == pid && c.ControlId == 1 && c.ClassName == "SysListView32" && c.Visible && c.Enabled))
                {
                    file = UiFileSelectionProof.Resolve(selected, new(filenameText, selectedFolder), expectedChoice, pid);
                    fileOk = file.Length != 0;
                    source = "revitFilename13006.edit1001+selectedFile";
                }
            }
            result.Add(new(window.ToInt64(), pid, "#32770", file, combos.ToArray(), complete && fileOk, controls.ToArray(),
                access, source, custom && guardedEdit && filenameRead ? filenameText : null));
            return true;
        }, 0);
        return result.ToArray();
    }
    internal static bool CustomFileDialog(nint window, int pid)
    {
        if (!Owned(window, pid) || Class(window) != "#32770" || !IsWindowVisible(window)) return false;
        foreach (var id in new[] { 13001, 13002, 13006 })
        {
            var child = FindControl(window, id, pid);
            if (!Owned(child, pid) || Class(child) != "ComboBox") return false;
        }
        var filter = Text(FindControl(window, 13002, pid), WmGetText, 128, pid, out var read);
        return read && filter.Trim() is "Файлы проектов (*.rvt, *.rte)" or "Project Files (*.rvt, *.rte)";
    }
    internal static UiNativeListAnchor ReadListAnchor(nint window, nint list, int pid, Stopwatch watch, System.Threading.CancellationToken stop)
    {
        stop.ThrowIfCancellationRequested();
        if (watch.ElapsedMilliseconds > 1500 || !CustomFileDialog(window, pid) || !Owned(list, pid) || Class(list) != "SysListView32" || GetDlgCtrlID(list) != 1) throw new InvalidOperationException("Native list anchor is unavailable.");
        var parent = GetParent(list);
        if (!Owned(parent, pid) || Class(parent) != "SHELLDLL_DefView" || GetParent(parent) != window) throw new InvalidOperationException("Native list parent is not the file dialog.");
        var count = 0; var visited = 0;
        EnumChildWindows(window, (child, _) =>
        {
            if (++visited > 512 || watch.ElapsedMilliseconds > 1500 || stop.IsCancellationRequested) return false;
            if (Owned(child, pid) && Class(child) == "SysListView32" && GetDlgCtrlID(child) == 1) count++;
            return true;
        }, 0);
        if (count != 1 || visited > 512 || watch.ElapsedMilliseconds > 1500 || stop.IsCancellationRequested) throw new InvalidOperationException("Native list anchor is ambiguous or incomplete.");
        UiNativeControl Node(nint h)
        {
            if (!Owned(h, pid)) throw new InvalidOperationException("Native anchor ownership changed.");
            return new(h.ToInt64(), GetParent(h).ToInt64(), pid, GetDlgCtrlID(h), Class(h), IsWindowVisible(h), IsWindowEnabled(h), "");
        }
        var anchor = new UiNativeListAnchor(Node(window), Node(parent), Node(list));
        if (!anchor.Window.Visible || !anchor.Window.Enabled || !anchor.Parent.Visible || !anchor.Parent.Enabled || !anchor.List.Visible || !anchor.List.Enabled) throw new InvalidOperationException("Native list anchor is hidden or disabled.");
        return anchor;
    }
    internal static UiChoiceContext ReadChoiceContext(nint window, int pid, Stopwatch watch, System.Threading.CancellationToken stop)
    {
        stop.ThrowIfCancellationRequested();
        if (watch.ElapsedMilliseconds > 1500 || !CustomFileDialog(window, pid)) throw new InvalidOperationException("File dialog identity changed or budget exceeded.");
        var filename = FindControl(window, 13006, pid); var edit = GetDlgItem(filename, 1001);
        if (!Owned(edit, pid) || Class(edit) != "Edit" || (GetWindowLong(edit, -16) & 0x20) != 0) throw new InvalidOperationException("Unsupported filename edit.");
        var text = Text(edit, WmGetText, 512, pid, out var ok);
        var folder = FindControl(window, 13001, pid);
        if (!ok || !IsWindowVisible(folder) || !Number(folder, CbGetCount, 0, pid, out var count) || count < 1 || count > 32 ||
            !Number(folder, CbGetCurSel, 0, pid, out var index)) throw new InvalidOperationException("Folder context unavailable.");
        var items = new List<string>();
        for (var i = 0; i < count; i++)
        {
            stop.ThrowIfCancellationRequested();
            if (watch.ElapsedMilliseconds > 1500) throw new InvalidOperationException("Folder read exceeded budget.");
            if (!Number(folder, CbGetLbTextLen, i, pid, out var length) || length < 0 || length > 511) throw new InvalidOperationException("Invalid folder item length.");
            var item = Text(folder, CbGetLbText, 512, pid, out ok, i);
            if (!ok || item.Length != length) throw new InvalidOperationException("Incomplete folder context.");
            items.Add(item);
        }
        var current = Text(folder, WmGetText, 512, pid, out ok);
        if (!ok) throw new InvalidOperationException("Unreadable folder text.");
        return new(text, new(folder.ToInt64(), 13001, "ComboBox", index, items.ToArray(), current, true));
    }
    private static nint FindControl(nint window, int id, int pid)
    {
        nint found = 0; var count = 0; var visited = 0;
        EnumChildWindows(window, (child, _) =>
        {
            if (++visited > 512) return false;
            if (Owned(child, pid) && GetDlgCtrlID(child) == id) { found = child; if (++count > 1) return false; }
            return true;
        }, 0);
        return count == 1 && visited <= 512 ? found : 0;
    }
    public void Dispose() => accessibility.Dispose();
    private static bool Owned(nint handle, int pid) => GetWindowThreadProcessId(handle, out var owner) != 0 && owner == pid;
    private static string Class(nint handle) { var text = new StringBuilder(128); return GetClassName(handle, text, text.Capacity) == 0 ? "" : text.ToString(); }
    private static bool Number(nint handle, uint message, int parameter, int pid, out int value)
    {
        value = -1;
        if (!Owned(handle, pid) || SendNumber(handle, message, parameter, 0, 3, 100, out var result) == 0) return false;
        value = unchecked((int)result.ToInt64()); return true;
    }
    private static string Text(nint handle, uint message, int capacity, int pid, out bool ok, int index = 0)
    {
        var text = new StringBuilder(capacity);
        nint result = 0;
        ok = Owned(handle, pid) && SendText(handle, message, message is CdmGetFilePath or WmGetText ? capacity : index, text, 3, 100, out result) != 0;
        var length = result.ToInt64();
        ok = ok && (message == CdmGetFilePath ? length == text.Length + 1 && length > 1 && length <= capacity : length == text.Length && length >= 0 && length < capacity);
        return ok ? text.ToString() : "";
    }
    private delegate bool EnumCallback(nint handle, nint parameter);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool EnumWindows(EnumCallback callback, nint parameter);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool EnumChildWindows(nint parent, EnumCallback callback, nint parameter);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint handle, out int pid);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool IsWindowVisible(nint handle);
    [DllImport("user32.dll")] private static extern nint GetDlgItem(nint handle, int id);
    [DllImport("user32.dll")] private static extern int GetDlgCtrlID(nint handle);
    [DllImport("user32.dll")] private static extern nint GetParent(nint handle);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(nint handle, int index);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool IsWindowEnabled(nint handle);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(nint handle, StringBuilder name, int maxCount);
    [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW")] private static extern nint SendNumber(nint handle, uint message, nint wParam, nint lParam, uint flags, uint timeout, out nint result);
    [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW", CharSet = CharSet.Unicode)] private static extern nint SendText(nint handle, uint message, nint wParam, StringBuilder lParam, uint flags, uint timeout, out nint result);
}
