# Diagnostic .34: selection-container metadata and independent hash equality

After .33/8b5092fb, this bounded repair keeps **Inspect-Workset-Choice.cmd / --inspect-workset-choice / menu30**, the pinned .27 source and v1.4 requirements. No automatic response/input/document-open API/save/sync/close/local-copy cleanup is added. Native selected-file container PID/HWND and two visible selected/current All observations remain strict. No full acceptance or retroactive .33 pass is claimed.

## Read-only container identity on the existing MTA task

Before reading a selected row name and before returning a successful selection, the existing one-task observer records **ContainerChecks**. Each includes the actual list/container PID, native HWND, control type/class/automation ID, offscreen/exclusion metadata, a diagnostic Automation.Compare result and up to8 parent identities. Only mismatch ancestry is walked, with [TreeWalker.GetParent](https://learn.microsoft.com/en-us/dotnet/api/system.windows.automation.treewalker.getparent) on the same MTA task. List/row traversal is unchanged; no selected-row subtree or whole file list is enumerated.

Every identity checks PID first, then password status before other properties. Foreign/protected identities expose only PID and required boolean ContentExcluded=true, with zero HWND, empty type/class/ID and null offscreen; their ancestors are not traversed. There is no Name/Value field in the identity DTO. Required flags survive TXT redaction; real password/token masking is unchanged. Row PID/password/type is rechecked after the container observation before reading its name.

At most2 phased checks (beforeRowName/afterRowRead),8 ancestors per check, bounded text/errors and the existing cooperative1500ms deadline/cancellation apply. Individual provider calls may stall; only one pending background task exists, and no Revit callback waits for it. Checks and available before/after native context survive a selection-read error. Error messages distinguish PID mismatch, HWND mismatch, exclusion and incomplete/truncated/error collection rather than calling every case foreign.

Native acceptance still requires the exact own PID and exact positive native file-list HWND at both observations. SameElement=true, a virtual zero HWND or matching ancestry cannot replace that requirement. Independent replay checks supplemental native identities when present and rejects mismatches; legacy absent supplemental metadata does not gain a new permission. Bounds/foreign/protected shape are independently validated. The new metadata diagnoses provider layout only; it is not a new container adapter or default selector.

## Hash equality and cancel-phase validity are separate facts

UiSelection still binds command/build/root/manifest/source/PID/start/version/user/initial conditions before partial facts. **SourceHashCompared** now means one correctly bound after-file record contains a valid size/SHA-256. **SourceHashUnchanged** means those recorded size/hash values equal the original bound before-file values; it is a value comparison, not proof of end-of-run timing or a valid cancel-only scenario. **AfterHashPhaseValid** separately requires posted OpenProject < one uiSelectionCancelled < one after-file record. A missing cancel, wrong phase or opened model fails the gate even when both checksum values match. Changed values, malformed/missing/duplicate hashes and wrong-file hashes remain rejected with specific reasons.

Missing/duplicate primary events now name the expected event and count instead of a generic LINQ Sequence message. TXT adds plain-language recorded-hash equality and after-cancel ordering lines. CollectionCompleted, source revalidation and native journal conclusions retain their separate meanings. Collision/opening/unknown events still fail. DefaultValueVerified remains false. Original-dialog cancellation is not inferred from cancelling a collision window.

## Verification and owner handoff

Focused adversarial tests cover own/virtual/foreign/protected/oversized/misphased metadata, required typed flag/redaction, foreign ancestry, non-substitution of virtual HWND/ancestry, and independent hash equality/phase/source/result/opening failures. Existing selection/default/IsModified/rule routes remain covered. Managed/synthetic/package/API checks cannot establish real native container identity or proposal/default behavior.

One new .34 installation/same wrapper/directory-only navigation/single click/10seconds/mouse Cancel/one TXT. The guide and console separate actions, prominently say to cancel Open, and keep replacement/timestamp manual and unrequested. Unknown/collision windows require partial export then Cancel; no retry. This new metadata handoff is not a repetition of passed .31 or an unchanged .33 recipe. Native container delivery, selectedFile/hidden-extension branch, visible workset proposal/default loading, AllEditable/full content/IsModified cause and full acceptance remain open.
