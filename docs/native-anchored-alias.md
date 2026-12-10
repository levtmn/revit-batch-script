# Diagnostic .35: native-anchored UIA alias and control presentation

Native field update: [87eb5643](field-test-2026-11-01-anchor39.md) verifies the anchored alias, both row-read phases, candidate scan and control metadata. Two selected-file samples are999ms apart. This run has a full .rvt name, so hidden-extension recovery is unexercised; the visible proposal remains incomplete. No repeat/install/export is requested. The one-run recipe below is historical.

Native .34/5afe23f2 identifies an own DataGrid container with HWND0 and SameElement=true against the real SysListView32. This increment adds an explicit **anchoredAlias** selected-file adapter through the same Inspect-Workset-Choice.cmd/--inspect-workset-choice/menu30. It does not remove the existing native-handle branch or accept zero HWND alone. The new adapter identifies a selected file only; two visible selected/current native All observations remain required for the proposal gate. Requirements stay v1.4/full acceptance open. No new automatic answer/input/document-open API/save/sync/close/cleanup is introduced.

## Positive native binding

The candidate signature is the observed own, unprotected, onscreen DataGrid alias with HWND0, empty class/id and SameElement=true. Only the existing choice route requests selected-file reading; old commands never request the adapter. A separate anchoredAlias identity method and dialog HWND prevent old native metadata from silently acquiring alias permission.

Before row-name access and again after selection/disk/context reading, the single MTA worker:

1. Rechecks the exact visible owned Revit custom Open dialog and unique visible/enabled SysListView32/id1. Native ownership/class/id/parent chain must be SysListView32 → SHELLDLL_DefView → this #32770 dialog. Enumeration is bounded at512 children.
2. Captures the native root/parent/list identity frame, calls [AutomationElement.FromHandle](https://learn.microsoft.com/en-us/dotnet/api/system.windows.automation.automationelement.fromhandle) for the exact list HWND and root HWND, and reads bounded own nonpassword identity/runtime IDs without Name/Value.
3. Requires direct from-HWND UIA equality to both the captured list and selection container. List/container/reference must have the same nonempty opaque RuntimeId (at most32 integers), and the owned Window/#32770 root must have its actual HWND and a different nonempty ID.
4. Captures native identity again. Native frames must match within and across the two phases; list/root IDs must also stay identical across phases. Current filename/folder, single selected row, candidate uniqueness and unchanged source hash requirements remain.

[Runtime IDs](https://learn.microsoft.com/en-us/dotnet/api/system.windows.automation.automationelement.getruntimeid) are desktop-local, can be reused over time and are treated as opaque comparison values. They are used only within bounded current native frames and the owned PID/start/session, never as persistent or cross-process identity. SameElement, a matching ancestor, missing/empty ID, another HWND/PID, a hidden/disabled control, changed root/list/frame, incomplete/error/protected evidence cannot enable this branch. Unknown container signatures keep the previous rejection.

New alias evidence is independently checked in FromSample against the current captured native list/parent, UIA DataGrid and exact dialog. Both identity phases must be complete. Foreign/password identities omit runtime IDs and all other protected fields; partial/error observations retain available metadata for diagnosis. Individual providers may stall; only one pending non-UI MTA task exists, with existing cooperative1500ms/depth/node/text/cancellation bounds and no callback join.

## File observation and workset presentation are separate

SelectedFileSamples/StableSelectedFileObserved/AnchoredAliasSamples expose successful current selected-row proof independently of overall Passed/ProposedAllObserved. Correct full-filename native observations can still use their original provenance; a new selected-file proof does not claim that a hidden extension was actually encountered in the field.

Existing .34 trees already show the owned Open/Cancel buttons and hidden2389, but not their presentation styles. Native Button-only [BM_GETSTATE](https://learn.microsoft.com/en-us/windows/win32/controls/bm-getstate) and raw GWL_STYLE are now captured read-only; UIA Button/ComboBox ExpandCollapseState is diagnostic only. This records evidence needed to determine actual visible workset controls without presuming the hidden combo is user-facing. No button press, popup expansion, selection/value change or new selector acceptance is added. Styles/states are bounded and cannot certify a default. The [button style documentation](https://learn.microsoft.com/en-us/windows/desktop/controls/button-styles) is a reference, not proof of Revit's actual control style.

## Checks and native boundary

Focused adversarial tests cover native frames, runtime/reference comparisons, root/list changes, foreign/protected/missing IDs, phase/window/method isolation, current sample binding, structured redaction and additional control-state bounds. Existing hash/cancel/default/IsModified/rule tests remain. Exact API/package/managed tests do not exercise the Windows provider.

One new .35 install/same wrapper/directory-only navigation/single click/10seconds/mouse Cancel/one TXT. No Open button or workset popup action is requested. Unsupported/partial evidence is returned without retry. Passed .31/.34 cancel/metadata recipes are not repeated unchanged; this is a distinct native anchor/selected-row/presentation handoff. Native anchor/afterRowRead/disk-scan delivery is now verified by87eb5643. Hidden-extension recovery, actual visible proposal/default loading, AllEditable/IsModified cause/full geometry and complete acceptance remain open.
