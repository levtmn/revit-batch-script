using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using RevitBatch.Core;

namespace RevitBatch.Addin;

internal sealed partial class UiDefaultDialogReader
{
    // Called only by the existing single MTA worker, at most twice. Never captures the desktop.
    // PrintWindow is synchronous: a stalled renderer retains this worker, never a Revit callback join.
    internal static UiDialogVisual CaptureVisual(nint window, int pid, string expected, UiFileSelection selection, Stopwatch watch, CancellationToken stop)
    {
        UiDialogVisualFrame? before = null, after = null; UiChoiceContext? contextBefore = null, contextAfter = null;
        try
        {
            Budget();
            contextBefore = ReadChoiceContext(window, pid, watch, stop);
            if (UiFileSelectionProof.Resolve(selection, contextBefore, expected, pid) != expected)
                throw new InvalidOperationException("Selected file is not bound before window rendering.");
            before = VisualFrame(window, (nint)selection.ListHandle, pid, watch, stop);
            var png = RenderPng(window, before.Bounds, watch, stop);
            Budget();
            after = VisualFrame(window, (nint)selection.ListHandle, pid, watch, stop);
            contextAfter = ReadChoiceContext(window, pid, watch, stop);
            var image = new UiDialogVisual("complete", "PrintWindow", before, after, contextBefore, contextAfter, png.Width, png.Height,
                png.ByteLength, png.Sha256, png.PngBase64, null);
            UiDialogVisualProof.Validate(image, pid, window.ToInt64());
            Budget();
            return image;
        }
        catch (Exception ex)
        {
            // Discard all pixels on changed/protected/foreign/late/failed evidence.
            var error = ex.GetType().Name + ": " + ex.Message;
            return new("error", "PrintWindow", before, after, contextBefore, contextAfter, 0, 0, 0, null, null, error.Length <= 512 ? error : error[..512]);
        }
        void Budget() { stop.ThrowIfCancellationRequested(); if (watch.ElapsedMilliseconds > 1500) throw new InvalidOperationException("Dialog image exceeded the shared worker budget."); }
    }
    private static UiPngPayload RenderPng(nint window, UiPixelRect bounds, Stopwatch watch, CancellationToken stop)
    {
        void Budget() { stop.ThrowIfCancellationRequested(); if (watch.ElapsedMilliseconds > 1500) throw new InvalidOperationException("Rendering exceeded the shared worker budget."); }
        Budget(); var width = bounds.Right - bounds.Left; var height = bounds.Bottom - bounds.Top;
        if (width is < 1 or > UiDialogVisualProof.MaxWidth || height is < 1 or > UiDialogVisualProof.MaxHeight) throw new InvalidOperationException("Window image bounds exceeded.");
        using var bitmap = new Bitmap(width, height, PixelFormat.Format24bppRgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(Color.Magenta);
            var dc = graphics.GetHdc();
            try { Budget(); if (!PrintWindow(window, dc, 0)) throw new InvalidOperationException("PrintWindow did not render the owned window."); }
            finally { graphics.ReleaseHdc(dc); }
        }
        Budget(); using var stream = new MemoryStream(); bitmap.Save(stream, ImageFormat.Png); Budget();
        if (stream.Length > UiDialogVisualProof.MaxBytes) throw new InvalidOperationException("PNG exceeds the one MiB bound.");
        var bytes = stream.ToArray(); return new(width, height, bytes.Length, Convert.ToHexString(SHA256.HashData(bytes)), Convert.ToBase64String(bytes));
    }
    private static UiDialogVisualFrame VisualFrame(nint window, nint list, int pid, Stopwatch watch, CancellationToken stop)
    {
        var anchor = ReadListAnchor(window, list, pid, watch, stop);
        var open = GetDlgItem(window, 1); var worksets = FindControl(window, 2389, pid);
        if (!Owned(open, pid) || GetParent(open) != window || Class(open) != "Button" || !Owned(worksets, pid) || GetParent(worksets) != window || Class(worksets) != "ComboBox")
            throw new InvalidOperationException("Expected direct dialog controls are unavailable.");
        var children = 0; var allowed = true;
        EnumChildWindows(window, (child, _) =>
        {
            if (++children > 512 || stop.IsCancellationRequested || watch.ElapsedMilliseconds > 1500 || !Owned(child, pid)) { allowed = false; return false; }
            if (Class(child) == "Edit" && (GetWindowLong(child, -16) & 0x20) != 0) { allowed = false; return false; }
            return true;
        }, 0);
        if (!allowed || children == 0) throw new InvalidOperationException("Dialog pixels excluded by child ownership/privacy/budget guard.");
        UiNativeControl Node(nint h, bool button)
        {
            if (!Owned(h, pid)) throw new InvalidOperationException("Control ownership changed.");
            var text = button ? Text(h, WmGetText, 512, pid, out var read) : "";
            long? state = null; if (button && Number(h, 0xF2, 0, pid, out var value)) state = unchecked((uint)value);
            return new(h.ToInt64(), GetParent(h).ToInt64(), pid, GetDlgCtrlID(h), Class(h), IsWindowVisible(h), IsWindowEnabled(h), text,
                button ? unchecked((uint)GetWindowLong(h, -16)) : null, state);
        }
        UiPixelRect Rect(nint h)
        {
            if (!Owned(h, pid) || !GetWindowRect(h, out var r)) throw new InvalidOperationException("Owned window bounds unavailable.");
            return new(r.Left, r.Top, r.Right, r.Bottom);
        }
        var frame = new UiDialogVisualFrame(anchor, Node(open, true), Node(worksets, false), Rect(window), Rect(open), Rect(worksets), (int)GetDpiForWindow(window), children, true);
        // Validate all metadata before allocating a bitmap or calling the renderer.
        UiDialogVisualProof.Validate(new("error", "PrintWindow", frame, null, null, null, 0, 0, 0, null, null, "Guard check."), pid, window.ToInt64());
        return frame;
    }
    [StructLayout(LayoutKind.Sequential)] private struct NativeRect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetWindowRect(nint hWnd, out NativeRect rect);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(nint window);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool PrintWindow(nint window, nint dc, uint flags);
}
