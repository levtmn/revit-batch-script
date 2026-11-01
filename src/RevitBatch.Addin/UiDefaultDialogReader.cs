using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using RevitBatch.Core;

namespace RevitBatch.Addin;

// Read-only Win32 messages, confined to visible native dialogs in this exact process.
// No click, focus, key, selection, value-setting, or Revit document API occurs here.
internal static class UiDefaultDialogReader
{
    private const uint CdmGetFilePath = 0x465, CbGetCount = 0x146, CbGetCurSel = 0x147, CbGetLbText = 0x148, CbGetLbTextLen = 0x149, WmGetText = 0x0D;
    public static UiDefaultSample[] Capture()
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
            var fileOk = false;
            var file = fileLayout ? Text(window, CdmGetFilePath, 1024, pid, out fileOk) : "";
            var combos = new List<UiComboState>(); var complete = fileOk; var visited = 0;
            EnumChildWindows(window, (child, _) =>
            {
                if (++visited > 512 || watch.ElapsedMilliseconds > 1500) { complete = false; return false; }
                if (!Owned(child, pid) || Class(child) != "ComboBox") return true;
                if (!Number(child, CbGetCount, 0, pid, out var count)) { complete = false; return true; }
                if (count <= 0 || count > 32) return true;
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
                combos.Add(new(child.ToInt64(), GetDlgCtrlID(child), "ComboBox", selected, items.ToArray()));
                return true;
            }, 0);
            result.Add(new(window.ToInt64(), pid, "#32770", file, combos.ToArray(), complete));
            return true;
        }, 0);
        return result.ToArray();
    }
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
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(nint handle, StringBuilder name, int maxCount);
    [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW")] private static extern nint SendNumber(nint handle, uint message, nint wParam, nint lParam, uint flags, uint timeout, out nint result);
    [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW", CharSet = CharSet.Unicode)] private static extern nint SendText(nint handle, uint message, nint wParam, StringBuilder lParam, uint flags, uint timeout, out nint result);
}
