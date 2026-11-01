using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using RevitBatch.Core;

namespace RevitBatch.Addin;

// A single non-UI MTA worker. Only detached DTOs leave it; no UIA element crosses threads.
// A slow provider can retain at most one background task, never a lock or the Revit callback.
internal sealed class UiDefaultAccessReader : IDisposable
{
    private readonly CancellationTokenSource stop = new();
    private Task<UiAccessibleSnapshot>? pending;
    private long window;
    public UiAccessibleSnapshot Capture(nint handle, int pid)
    {
        if (stop.IsCancellationRequested) return new(handle.ToInt64(), pid, "truncated", [], "Observer disposed.");
        if (pending != null)
        {
            if (!pending.IsCompleted) return new(handle.ToInt64(), pid, "pending", [], null);
            var completed = pending.GetAwaiter().GetResult(); pending = null;
            if (window == handle.ToInt64()) return completed;
        }
        window = handle.ToInt64();
        pending = Task.Run(() => Read(handle, pid, stop.Token));
        return new(window, pid, "pending", [], null);
    }
    private static UiAccessibleSnapshot Read(nint handle, int pid, CancellationToken stop)
    {
        var nodes = new List<UiAccessibleNode>(); var watch = Stopwatch.StartNew();
        try
        {
            if (Thread.CurrentThread.GetApartmentState() != ApartmentState.MTA) throw new InvalidOperationException("UIA requires a separate MTA worker.");
            stop.ThrowIfCancellationRequested();
            if (!UiDefaultDialogReader.CustomFileDialog(handle, pid)) throw new InvalidOperationException("Native dialog identity changed before UIA reading.");
            var root = AutomationElement.FromHandle(handle);
            var stack = new Stack<(AutomationElement Element, int Parent, int Depth)>(); stack.Push((root, -1, 0));
            while (stack.Count > 0)
            {
                if (stop.IsCancellationRequested || watch.ElapsedMilliseconds > 1500 || nodes.Count >= 256)
                    return new(handle.ToInt64(), pid, "truncated", nodes.ToArray(), "Bounded UIA read stopped; this is not selector proof.");
                var (element, parent, depth) = stack.Pop();
                // Check process and password before any name/value; foreign subtrees are not traversed.
                if ((int)element.GetCurrentPropertyValue(AutomationElement.ProcessIdProperty) != pid) continue;
                var password = (bool)element.GetCurrentPropertyValue(AutomationElement.IsPasswordProperty);
                var index = nodes.Count;
                if (password)
                {
                    nodes.Add(new(index, parent, pid, 0, "passwordExcluded", "", "", "", null, null, true, false));
                    continue;
                }
                string Bound(string value) => value.Length <= 512 ? value : throw new InvalidOperationException("UIA text exceeds limit.");
                var type = ((ControlType)element.GetCurrentPropertyValue(AutomationElement.ControlTypeProperty)).ProgrammaticName;
                var id = Bound((string)element.GetCurrentPropertyValue(AutomationElement.AutomationIdProperty));
                string? value = null; bool? selected = null;
                // Do not read arbitrary edit values. Native filename is collected separately after its layout guard.
                if (type == "ControlType.ComboBox" && element.TryGetCurrentPattern(ValuePattern.Pattern, out var v)) value = Bound(((ValuePattern)v).Current.Value);
                if (element.TryGetCurrentPattern(SelectionItemPattern.Pattern, out var s)) selected = ((SelectionItemPattern)s).Current.IsSelected;
                nodes.Add(new(index, parent, pid, (int)element.GetCurrentPropertyValue(AutomationElement.NativeWindowHandleProperty), type, id,
                    Bound((string)element.GetCurrentPropertyValue(AutomationElement.ClassNameProperty)), Bound((string)element.GetCurrentPropertyValue(AutomationElement.NameProperty)),
                    value, selected, false, (bool)element.GetCurrentPropertyValue(AutomationElement.IsOffscreenProperty)));
                if (depth >= 12) return new(handle.ToInt64(), pid, "truncated", nodes.ToArray(), "UIA depth limit.");
                // Siblings are collected before children are visited; both counts and elapsed time are bounded.
                var children = new List<AutomationElement>();
                for (var child = TreeWalker.RawViewWalker.GetFirstChild(element); child != null; child = TreeWalker.RawViewWalker.GetNextSibling(child))
                {
                    if (stop.IsCancellationRequested || watch.ElapsedMilliseconds > 1500 || children.Count + nodes.Count + stack.Count >= 256)
                        return new(handle.ToInt64(), pid, "truncated", nodes.ToArray(), "UIA child/time limit.");
                    children.Add(child);
                }
                for (var i = children.Count - 1; i >= 0; i--) stack.Push((children[i], index, depth + 1));
            }
            if (!UiDefaultDialogReader.CustomFileDialog(handle, pid)) throw new InvalidOperationException("Native dialog identity changed during UIA reading.");
            if (watch.ElapsedMilliseconds > 1500 || stop.IsCancellationRequested) return new(handle.ToInt64(), pid, "truncated", nodes.ToArray(), "UIA completion exceeded budget.");
            return new(handle.ToInt64(), pid, "complete", nodes.ToArray(), null);
        }
        catch (Exception ex) { return new(handle.ToInt64(), pid, "error", nodes.ToArray(), ex.GetType().Name + ": " + ex.Message); }
    }
    public void Dispose() => stop.Cancel(); // No join/Abort or provider call on the UI thread.
}
