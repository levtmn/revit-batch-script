using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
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
    private int visualAttempts;
    private int menuAttempts;
    public UiAccessibleSnapshot Capture(nint handle, int pid, string? expectedChoice = null, bool inspectMenu = false)
    {
        if (stop.IsCancellationRequested) return new(handle.ToInt64(), pid, "truncated", [], "Observer disposed.");
        if (pending != null)
        {
            if (!pending.IsCompleted) return new(handle.ToInt64(), pid, "pending", [], null, "dialogControls");
            var completed = pending.GetAwaiter().GetResult(); pending = null;
            if (window == handle.ToInt64()) return completed;
        }
        window = handle.ToInt64();
        pending = Task.Run(() => Read(handle, pid, stop.Token, expectedChoice, inspectMenu));
        return new(window, pid, "pending", [], null, "dialogControls");
    }
    private UiAccessibleSnapshot Read(nint handle, int pid, CancellationToken stop, string? expectedChoice, bool inspectMenu)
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
                    return new(handle.ToInt64(), pid, "truncated", nodes.ToArray(), "Bounded UIA read stopped; this is not selector proof.", "dialogControls", fileSelection);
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
                string? expansion = null;
                if (type is "ControlType.Button" or "ControlType.ComboBox" && element.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out var expand)) expansion = ((ExpandCollapsePattern)expand).Current.ExpandCollapseState.ToString();
                nodes.Add(new(index, parent, pid, (int)element.GetCurrentPropertyValue(AutomationElement.NativeWindowHandleProperty), type, id,
                    Bound((string)element.GetCurrentPropertyValue(AutomationElement.ClassNameProperty)), Bound((string)element.GetCurrentPropertyValue(AutomationElement.NameProperty)),
                    value, selected, false, (bool)element.GetCurrentPropertyValue(AutomationElement.IsOffscreenProperty), expansion));
                if (expectedChoice != null && type == "ControlType.DataGrid" && id == "1" &&
                    nodes[index].ClassName == "SysListView32" && parent >= 0 && nodes[parent].ClassName == "SHELLDLL_DefView" && nodes[index].Handle > 0)
                {
                    if (fileSelection != null) throw new InvalidOperationException("Ambiguous file list.");
                    fileSelection = ReadSelected(element, handle, pid, expectedChoice, stop, watch);
                }
                // Read dialog controls first; enumerate no file rows/navigation descendants.
                if (type is "ControlType.DataGrid" or "ControlType.DataItem" || type == "ControlType.List" && id == "13000") continue;
                if (depth >= 12) return new(handle.ToInt64(), pid, "truncated", nodes.ToArray(), "UIA depth limit.", "dialogControls", fileSelection);
                // Siblings are collected before children are visited; both counts and elapsed time are bounded.
                var children = new List<AutomationElement>();
                for (var child = TreeWalker.RawViewWalker.GetFirstChild(element); child != null; child = TreeWalker.RawViewWalker.GetNextSibling(child))
                {
                    if (stop.IsCancellationRequested || watch.ElapsedMilliseconds > 1500 || children.Count + nodes.Count + queue.Count >= 256)
                        return new(handle.ToInt64(), pid, "truncated", nodes.ToArray(), "UIA child/time limit.", "dialogControls", fileSelection);
                    children.Add(child);
                }
                foreach (var child in children) queue.Enqueue((child, index, depth + 1));
            }
            if (!UiDefaultDialogReader.CustomFileDialog(handle, pid)) throw new InvalidOperationException("Native dialog identity changed during UIA reading.");
            if (watch.ElapsedMilliseconds > 1500 || stop.IsCancellationRequested) return new(handle.ToInt64(), pid, "truncated", nodes.ToArray(), "UIA completion exceeded budget.", "dialogControls", fileSelection);
            UiDialogVisual? visual = null;
            if (!inspectMenu && expectedChoice != null && fileSelection is { Status: "complete" } && visualAttempts < 2 && !nodes.Any(n => n.ContentExcluded))
            {
                visualAttempts++;
                visual = UiDefaultDialogReader.CaptureVisual(handle, pid, expectedChoice, fileSelection, watch, stop);
            }
            UiOpenMenuObservation? menu = null;
            if (inspectMenu && expectedChoice != null && fileSelection is { Status: "complete" } && menuAttempts < 2 && !nodes.Any(n => n.ContentExcluded))
            {
                menu = UiDefaultDialogReader.CaptureOpenMenu(handle, pid, expectedChoice, fileSelection, watch, stop);
                if (menu.Status != "absent") menuAttempts++;
            }
            return new(handle.ToInt64(), pid, "complete", nodes.ToArray(), null, "dialogControls", fileSelection, visual, menu);
        }
        catch (Exception ex) { return new(handle.ToInt64(), pid, "error", nodes.ToArray(), ex.GetType().Name + ": " + ex.Message, "dialogControls", fileSelection); }
    }
    private static UiFileSelection ReadSelected(AutomationElement list, nint window, int pid, string expected, CancellationToken stop, Stopwatch watch)
    {
        var handle = (int)list.GetCurrentPropertyValue(AutomationElement.NativeWindowHandleProperty);
        var checks = new List<UiContainerObservation>(); UiChoiceContext? before = null, after = null;
        try
        {
            before = UiDefaultDialogReader.ReadChoiceContext(window, pid, watch, stop);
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
            var check = ObserveContainer("beforeRowName", list, container, window, handle, pid, stop, watch); checks.Add(check);
            RequireNativeContainer(check, handle, pid, window.ToInt64());
            if ((int)row.GetCurrentPropertyValue(AutomationElement.ProcessIdProperty) != pid || (bool)row.GetCurrentPropertyValue(AutomationElement.IsPasswordProperty) ||
                ((ControlType)row.GetCurrentPropertyValue(AutomationElement.ControlTypeProperty)).ProgrammaticName != type)
                return new(handle, pid, "excluded", null, null, null, null, before, null, [], false, null, checks.ToArray());
            var name = (string)row.GetCurrentPropertyValue(AutomationElement.NameProperty);
            if (name.Length > 512) throw new InvalidOperationException("Selected name exceeds limit.");
            var selected = item.Current.IsSelected; var offscreen = (bool)row.GetCurrentPropertyValue(AutomationElement.IsOffscreenProperty);
            stop.ThrowIfCancellationRequested();
            var candidates = UiFileSelectionProof.Candidates(System.IO.Path.GetDirectoryName(expected)!, name, out var complete, stop);
            after = UiDefaultDialogReader.ReadChoiceContext(window, pid, watch, stop);
            var finalRows = ((SelectionPattern)pattern).Current.GetSelection();
            var finalContainer = item.Current.SelectionContainer;
            check = ObserveContainer("afterRowRead", list, finalContainer, window, handle, pid, stop, watch); checks.Add(check);
            RequireNativeContainer(check, handle, pid, window.ToInt64());
            if (finalRows.Length != 1 || !Automation.Compare(row, finalRows[0]) ||
                (bool)row.GetCurrentPropertyValue(AutomationElement.IsOffscreenProperty) ||(int)row.GetCurrentPropertyValue(AutomationElement.ProcessIdProperty) != pid || (bool)row.GetCurrentPropertyValue(AutomationElement.IsPasswordProperty) ||
                !item.Current.IsSelected || name != (string)row.GetCurrentPropertyValue(AutomationElement.NameProperty) ||
                watch.ElapsedMilliseconds > 1500 || stop.IsCancellationRequested) throw new InvalidOperationException("Selection changed or exceeded budget.");
            var identityMethod = checks.Any(c => c.Container?.Handle == 0) ? "anchoredAlias" : "native";
            if (identityMethod == "anchoredAlias" && !UiContainerAlias.Pair(checks.ToArray(), pid, handle, window.ToInt64())) throw new InvalidOperationException("Native-anchored alias changed between selection phases.");
            return new(handle, pid, "complete", name, type, selected, offscreen, before, after, candidates, complete, null, checks.ToArray(), identityMethod, window.ToInt64());
        }
        catch (Exception ex) { return new(handle, pid, "error", null, null, null, null, before, after, [], false, BoundError(ex), checks.ToArray()); }
    }
    private static string BoundError(Exception ex)
    {
        var text = ex.GetType().Name + ": " + ex.Message; return text.Length <= 512 ? text : text[..512];
    }
    private static void RequireNativeContainer(UiContainerObservation check, long handle, int pid, long window)
    {
        if (check.Container is { } observed && observed.Pid != pid) throw new InvalidOperationException("Selection container PID does not match the owned process; see ContainerChecks.");
        if (check.Status != "complete" || check.List is not { ContentExcluded: false } list || list.Pid != pid || list.Handle != handle ||
            check.Container is not { ContentExcluded: false } container) throw new InvalidOperationException("Selection container metadata is " + check.Status + " or excluded; see ContainerChecks.");
        if (container.Pid != pid) throw new InvalidOperationException("Selection container PID does not match the owned process.");
        if (container.Handle == 0 && UiContainerAlias.Matches(check, pid, handle, window)) return;
        if (container.Handle != handle) throw new InvalidOperationException("Selection container HWND does not match the native file list; see ContainerChecks.");
    }
    private static UiContainerObservation ObserveContainer(string phase, AutomationElement list, AutomationElement container, nint window, long listHandle, int pid, CancellationToken stop, Stopwatch watch)
    {
        UiContainerIdentity? expected = null, actual = null; bool? same = null; var ancestors = new List<UiContainerIdentity>();
        void Budget() { stop.ThrowIfCancellationRequested(); if (watch.ElapsedMilliseconds > 1500) throw new InvalidOperationException("Container observation exceeded budget."); }
        UiContainerIdentity Identity(AutomationElement element, bool runtime = false)
        {
            Budget(); var owner = (int)element.GetCurrentPropertyValue(AutomationElement.ProcessIdProperty);
            if (owner != pid || (bool)element.GetCurrentPropertyValue(AutomationElement.IsPasswordProperty)) return new(owner, 0, "", "", "", true, null);
            string Bound(string value) => value.Length <= 512 ? value : throw new InvalidOperationException("Container metadata exceeds limit.");
            var runtimeId = runtime ? element.GetRuntimeId() : null;
            if (runtimeId?.Length > 32) throw new InvalidOperationException("UIA runtime ID exceeds limit.");
            return new(owner, unchecked((uint)(int)element.GetCurrentPropertyValue(AutomationElement.NativeWindowHandleProperty)),
                ((ControlType)element.GetCurrentPropertyValue(AutomationElement.ControlTypeProperty)).ProgrammaticName,
                Bound((string)element.GetCurrentPropertyValue(AutomationElement.AutomationIdProperty)), Bound((string)element.GetCurrentPropertyValue(AutomationElement.ClassNameProperty)),
                false, (bool)element.GetCurrentPropertyValue(AutomationElement.IsOffscreenProperty), runtimeId);
        }
        try
        {
            expected = Identity(list); actual = Identity(container);
            if (expected.ContentExcluded || actual.ContentExcluded) return new(phase, "excluded", expected, actual, [], null, null);
            Budget(); same = Automation.Compare(list, container);
            if (actual.Handle == 0 && actual.ControlType == "ControlType.DataGrid" && actual.ClassName == "" && actual.AutomationId == "" && same == true)
            {
                UiNativeListAnchor? before = null, after = null; UiContainerIdentity? anchored = null, root = null; bool? sameList = null, sameContainer = null;
                UiAliasAnchor anchor;
                try
                {
                    expected = Identity(list, true); actual = Identity(container, true);
                    before = UiDefaultDialogReader.ReadListAnchor(window, (nint)listHandle, pid, watch, stop);
                    var fromHandle = AutomationElement.FromHandle((nint)listHandle);
                    anchored = Identity(fromHandle, true); root = Identity(AutomationElement.FromHandle(window), true);
                    if (anchored.ContentExcluded || root.ContentExcluded) throw new InvalidOperationException("Native UIA anchor is excluded.");
                    Budget(); sameList = Automation.Compare(fromHandle, list); sameContainer = Automation.Compare(fromHandle, container);
                    after = UiDefaultDialogReader.ReadListAnchor(window, (nint)listHandle, pid, watch, stop);
                    anchor = new("complete", before, after, anchored, root, sameList, sameContainer, null);
                }
                catch (Exception ex) { anchor = new("error", before, after, anchored, root, sameList, sameContainer, BoundError(ex)); }
                return new(phase, "complete", expected, actual, [], same, null, anchor);
            }
            // Unrecognized mismatches remain diagnostic; ancestry is never a fallback.

            if (actual.Handle == listHandle) return new(phase, "complete", expected, actual, [], same, null);
            var current = container;
            for (var i = 0; i < 8; i++)
            {
                Budget(); current = TreeWalker.RawViewWalker.GetParent(current);
                if (current == null) return new(phase, "complete", expected, actual, ancestors.ToArray(), same, null);
                var parent = Identity(current); ancestors.Add(parent);
                if (parent.ContentExcluded) return new(phase, "excluded", expected, actual, ancestors.ToArray(), same, null);
                if (parent.Handle == listHandle || parent.Handle == window.ToInt64()) return new(phase, "complete", expected, actual, ancestors.ToArray(), same, null);
            }
            return new(phase, "truncated", expected, actual, ancestors.ToArray(), same, null);
        }
        catch (Exception ex) { return new(phase, "error", expected, actual, ancestors.ToArray(), same, BoundError(ex)); }
    }
    public void Dispose() => stop.Cancel(); // No join/Abort or provider call on the UI thread.
}
