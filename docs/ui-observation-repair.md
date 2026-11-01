# Diagnostic .30: inspect the real Revit Open dialog and initialization

Field c86ce9b5 now verifies new inspection/after-hash delivery while complete default acceptance fails. See [review](field-test-2026-11-01-ui-controls33.md). Do not repeat this historical recipe: manual local overwrite and the missing selector/empty path require a revised handoff after development. No replacement binary is delivered by that review.

This increment follows incomplete .29/[ea817326](field-test-2026-11-01-ui-default32.md). It keeps **Inspect-UI-Default.cmd / --inspect-ui-default / menu28** and the original pinned .27 Test_ALL target, with no new rule or execution permission. Its immediate field purpose is to recover the real custom control structure and opening/change metadata, not to declare the proposed workset default proved by a generic accessible name. Requirements remain v1.4. The .27/.28 recipes remain complete; .29 is not repeated with unchanged binaries.

## Read-only native and accessible inventory

The Win32 sampler now records up to512 own-PID child handles, parent handles, IDs/classes, visibility/enabled state, and Button/Static labels. It does not read arbitrary native Edit values. The original standard common-file-dialog guard remains mandatory before CDM_GETFILEPATH; **no CDM message is sent to AFileNavDialog or arbitrary warnings**.

The real .29 layout is recognized for inspection only by own visible #32770 root, native ComboBox IDs13001/13002/13006 and the exact Russian/English project-file filter. Its filename ComboBox13006 current text is read with WM_GETTEXT, separately from its history; only a fully qualified .rvt text can populate FilePath. The filePathSource field distinguishes this from a standard common-dialog path. A selected basename/folder history is never invented into an absolute path. The effective native journal selection remains separately reviewed.

Only that identified custom file dialog receives UI Automation inspection. One non-UI MTA task uses read-only AutomationElement properties, TreeWalker, ValuePattern.Current.Value for nonpassword ComboBoxes and SelectionItemPattern.Current.IsSelected. It never invokes, expands, selects, focuses, types, changes values, registers UIA handlers or calls Revit APIs. Microsoft documents the [separate MTA thread requirement](https://learn.microsoft.com/en-us/windows/win32/winauto/uiauto-threading). No automation element crosses threads; the timer receives detached DTOs only.

The accessible inventory records index/parent/process/native handle, control type, automation ID/class, Name, eligible ComboBox value, selected state and offscreen/password flags. Process ID and password status precede names/values; foreign subtrees and password contents are excluded. Arbitrary Edit values are excluded. Reads have a1500-ms cooperative budget,256-node/12-depth/512-character limits and cancellation checks. Individual UIA provider calls cannot be forcibly cancelled: a slow provider can retain at most one background task, while native polling and the Revit callback never join or wait for it. Pending/truncated/error status remains explicit; no unbounded queue/retry/Abort/UI pumping is added. No screenshot/desktop scan or foreign process control occurs. Disposal requests cancellation between provider calls and drops late samples.

The accessible tree is **diagnostic data**, not a new selector-acceptance rule. Complete UIA data containing «Все» does not replace the two existing native path/control observations. An unsupported selector can still leave the .30 run incomplete; the returned tree is the discriminator for a later evidence-based adapter. It would be premature to authorize an unobserved control or weaken selection identity. Inventory PID/window/bounds/password/parent/value-shape violations reject review.

## Opening and failed-completion evidence

The observer records IsModified/IsReadOnly/path/link/document identity in DocumentOpened and ViewActivated. Read-only DocumentChanged adds operation, transaction names/count, added/modified/deleted element counts and up to128 IDs per category; transaction names are limited to32 and512 characters. At most64 state/change events are allowed. Truncation is explicit and cannot pass complete review. This records what the API delivers; no event does not establish an absence of all internal changes, and a transaction label is not proof of the responsible add-in.

The second ExternalEvent collects a document snapshot, the after-file length/hash and full original-source revalidation **before rejecting a modified/invalid document**. Snapshot/observer/hash/revalidation failures accumulate, uiDefaultValidation records them, and success is withheld. Logging failure remains a failure; no unavailable evidence is fabricated. Cancel/observer failures also attempt completion evidence when their scheduled callback can execute. Startup failure before a native open does not promise an after hash; a dialog still blocking native Revit requires a partial export.

The IsModified requirement is unchanged. No flag clearing, transaction, Save, SaveAs, sync or close is added. The execution stage now distinguishes uiDefault and uiDefaultCompletion from bootstrap. Distinct snapshot predicates identify dirty state, central/path mismatch, read-only state, active-document count and worksets separately.

## Independent partial review

Canonical root/manifest/target and strict primary identity/clock bindings precede any partial facts. The review accumulates independent issues rather than stopping at the generic error/action disjunction. It reports observed/matching samples, bound opened-document state, all expected open/released worksets, nullable IsModified, and before/after/source-validation hash proof independently. Failed/foreign/unknown/API/action/late/incomplete evidence still prevents passed=true.

The review requires exact OpenProject command ID/target, native opening and two Accepted callbacks, initial DocumentOpened state, scoped diagnostic change records, snapshot/hash/source-validation/validation/completion order and a matching successful result. Unknown event types are rejected. Even independently valid partial facts cannot turn an IsModified=true result into success. Native journal review is still required; managed fixtures and exact API compilation do not prove custom controls or native change callbacks.

## One new field handoff

Use **ПРОВЕРКА окна Revit.txt**: same .27 workstation/Revit username, close old test sessions without saving, one new .30 extraction/install, one Inspect-UI-Default.cmd, source/root Enter when correct, confirmation1, then the single normal native file selection with no workset/checkbox changes. Pause five seconds after selecting Test_ALL and click Open. Return one TXT; a partial verdict/ExitCode1 is possible and is useful evidence for this inspection. Do not repeat the run to obtain success. Unknown/overwrite/dimension/coordination windows require an untouched partial export. The test document stays open; no manual plan/3D/content assessment is requested.

Stored-default acceptance, causal attribution of the dirty state, AllEditable/default contrast and the remaining full acceptance gates remain open until returned native evidence supports them.
