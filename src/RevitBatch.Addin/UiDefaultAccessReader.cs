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
    public UiAccessibleSnapshot Capture(nint handle, int pid, string? expectedChoice = null)
    {
        if (stop.IsCancellationRequested) return new(handle.ToInt64(), pid, "truncated", [], "Observer disposed.");
        if (pending != null)
        {
            if (!pending.IsCompleted) return new(handle.ToInt64(), pid, "pending", [], null, "dialogControls");
            var completed = pending.GetAwaiter().GetResult(); pending = null;
            if (window == handle.ToInt64()) return completed;
        }
        window = handle.ToInt64();
        pending = Task.Run(() => Read(handle, pid, stop.Token, expectedChoice));
        return new(window, pid, "pending", [], null, "dialogControls");
    }
    private static UiAccessibleSnapshot Read(nint handle, int pid, CancellationToken stop, string? expectedChoice)
    {
        var nodes = new List<UiAccessibleNode>(); UiFileSelection? fileSelection = null; var watch = Stopwatch.StartNew();
        try
        {
            if (Thread.CurrentThread.GetApartmentState() != ApartmentState.MTA) throw new InvalidOperationException("UIA requires a separate MTA worker.");
            stop.ThrowIfCancellationRequested();
            if (!UiDefaultDialogReader.CustomFileDialog(handle, pid)) throw new InvalidOperationException("Native dialog identity changed before UIA reading.");
            var root = AutomationElement.FromHandle(handle);
            var queue = new Queue<(AutomationElement Element, int Parent, int Depth)>(); queue.Enqueue((root, -1, 0));
            while (queue.Count > 0)
            {
                if (stop.IsCancellationRequested || watch.ElapsedMilliseconds > 1500 || nodes.Count >= 256)
                    return new(handle.ToInt64(), pid, "truncated", nodes.ToArray(), "Bounded UIA read stopped; this is not selector proof.", "dialogControls");
                var (element, parent, depth) = queue.Dequeue();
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
                if (expectedChoice != null && type == "ControlType.DataGrid" && id == "1" &&
                    nodes[index].ClassName == "SysListView32" && parent >= 0 && nodes[parent].ClassName == "SHELLDLL_DefView" && nodes[index].Handle > 0)
                {
                    if (fileSelection != null) throw new InvalidOperationException("Ambiguous file list.");
                    fileSelection = ReadSelected(element, handle, pid, expectedChoice, stop, watch);
                }
                // Read dialog controls first; enumerate no file rows/navigation descendants.
                if (type is "ControlType.DataGrid" or "ControlType.DataItem" || type == "ControlType.List" && id == "13000") continue;
                if (depth >= 12) return new(handle.ToInt64(), pid, "truncated", nodes.ToArray(), "UIA depth limit.", "dialogControls");
                // Siblings are collected before children are visited; both counts and elapsed time are bounded.
                var children = new List<AutomationElement>();
                for (var child = TreeWalker.RawViewWalker.GetFirstChild(element); child != null; child = TreeWalker.RawViewWalker.GetNextSibling(child))
                {
                    if (stop.IsCancellationRequested || watch.ElapsedMilliseconds > 1500 || children.Count + nodes.Count + queue.Count >= 256)
                        return new(handle.ToInt64(), pid, "truncated", nodes.ToArray(), "UIA child/time limit.", "dialogControls");
                    children.Add(child);
                }
                foreach (var child in children) queue.Enqueue((child, index, depth + 1));
            }
            if (!UiDefaultDialogReader.CustomFileDialog(handle, pid)) throw new InvalidOperationException("Native dialog identity changed during UIA reading.");
            if (watch.ElapsedMilliseconds > 1500 || stop.IsCancellationRequested) return new(handle.ToInt64(), pid, "truncated", nodes.ToArray(), "UIA completion exceeded budget.", "dialogControls");
            return new(handle.ToInt64(), pid, "complete", nodes.ToArray(), null, "dialogControls", fileSelection);
        }
        catch (Exception ex) { return new(handle.ToInt64(), pid, "error", nodes.ToArray(), ex.GetType().Name + ": " + ex.Message, "dialogControls"); }
    }
    private static UiFileSelection ReadSelected(AutomationElement list, nint window, int pid, string expected, CancellationToken stop, Stopwatch watch)
    {
        var handle = (int)list.GetCurrentPropertyValue(AutomationElement.NativeWindowHandleProperty);
        try
        {
            var before = UiDefaultDialogReader.ReadChoiceContext(window, pid, watch, stop);
            var file = System.IO.Path.GetFileName(expected);
            if (UiChoice.ResolveFile(file, before.Folder, expected) != expected) return new(handle, pid, "unbound", null, null, null, null, before, null, [], false, null);
            if (!list.TryGetCurrentPattern(SelectionPattern.Pattern, out var pattern)) return new(handle, pid, "unsupported", null, null, null, null, before, null, [], false, null);
            var rows = ((SelectionPattern)pattern).Current.GetSelection();
            if (rows.Length != 1) return new(handle, pid, "noSingleSelection", null, null, null, null, before, null, [], false, null);
            var row = rows[0];
            // Identity and password checks precede name; no item subtree/value/input is read.
            if ((int)row.GetCurrentPropertyValue(AutomationElement.ProcessIdProperty) != pid || (bool)row.GetCurrentPropertyValue(AutomationElement.IsPasswordProperty))
                return new(handle, pid, "excluded", null, null, null, null, before, null, [], false, null);
            var type = ((ControlType)row.GetCurrentPropertyValue(AutomationElement.ControlTypeProperty)).ProgrammaticName;
            if (type is not ("ControlType.DataItem" or "ControlType.ListItem") || !row.TryGetCurrentPattern(SelectionItemPattern.Pattern, out var itemPattern))
                return new(handle, pid, "unsupported", null, null, null, null, before, null, [], false, null);
            var item = (SelectionItemPattern)itemPattern; var container = item.Current.SelectionContainer;
            if ((int)container.GetCurrentPropertyValue(AutomationElement.ProcessIdProperty) != pid ||
                (int)container.GetCurrentPropertyValue(AutomationElement.NativeWindowHandleProperty) != handle) throw new InvalidOperationException("Foreign selection container.");
            var name = (string)row.GetCurrentPropertyValue(AutomationElement.NameProperty);
            if (name.Length > 512) throw new InvalidOperationException("Selected name exceeds limit.");
            var selected = item.Current.IsSelected; var offscreen = (bool)row.GetCurrentPropertyValue(AutomationElement.IsOffscreenProperty);
            stop.ThrowIfCancellationRequested();
            var candidates = UiFileSelectionProof.Candidates(System.IO.Path.GetDirectoryName(expected)!, name, out var complete, stop);
            var after = UiDefaultDialogReader.ReadChoiceContext(window, pid, watch, stop);
            var finalRows = ((SelectionPattern)pattern).Current.GetSelection();
            var finalContainer = item.Current.SelectionContainer;
            if (finalRows.Length != 1 || !Automation.Compare(row, finalRows[0]) ||
                (int)finalContainer.GetCurrentPropertyValue(AutomationElement.ProcessIdProperty) != pid ||
                (int)finalContainer.GetCurrentPropertyValue(AutomationElement.NativeWindowHandleProperty) != handle ||
                (bool)row.GetCurrentPropertyValue(AutomationElement.IsOffscreenProperty) ||(int)row.GetCurrentPropertyValue(AutomationElement.ProcessIdProperty) != pid || (bool)row.GetCurrentPropertyValue(AutomationElement.IsPasswordProperty) ||
                !item.Current.IsSelected || name != (string)row.GetCurrentPropertyValue(AutomationElement.NameProperty) ||
                watch.ElapsedMilliseconds > 1500 || stop.IsCancellationRequested) throw new InvalidOperationException("Selection changed or exceeded budget.");
            return new(handle, pid, "complete", name, type, selected, offscreen, before, after, candidates, complete, null);
        }
        catch (Exception ex) { return new(handle, pid, "error", null, null, null, null, null, null, [], false, ex.GetType().Name + ": " + ex.Message); }
    }
    public void Dispose() => stop.Cancel(); // No join/Abort or provider call on the UI thread.
}
