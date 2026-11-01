# Diagnostic .31: pending collision after native file acceptance

Run **8f7d2a7a1234435a9e6c1f9edc104c02** is a partial export of an unfinished **inspect-ui-selection** job. The correct .31 command/installation is present. Native Revit accepts the intended file with **IDOK**, then waits on **TaskDialog_File_Name_In_Use**. The desired cancel-only flow was not achieved. At export there is no native dialog answer, local-creation marker, document-opening event or terminal result. Do not describe this as a completed replacement, model-open failure or successful cancellation. No new executable/package/rule is delivered by this review; requirements v1.4/full acceptance remain open.

## Identity and integrity

TXT **1,452,643 bytes**, SHA-256 **C12A14FF595CEECB7E28E6B8004CA05BF6D45B6E35B2B905EE2F435681A00D86**; export **2026-11-01T11:46:29.9359449Z**. All **47 events**, streams **13/31/3**, are contiguous and monotonic with correct bindings/null primary-log errors. Root/manifest explicitly say **inspect-ui-selection**, launcher **--inspect-ui-selection**. Parent has confirmed/processStarting/processStarted only. One Accepted callback, no session result, completion or after-file hash is supplied.

Owned Revit PID **9432**, start **2026-11-01T11:44:07.454641Z**, exact **25.1.0.44**, Russian, Revit user **EkaterinaII**, original EMU/e.svyatkina workstation. Diagnostic root **C:\revittest\Revit_Batch_2026.11.01.16.44.07** uses local UTC+05:00 correctly. Enter reuses C:\revittest. Three environment serverProperties requests are anonymous/direct HTTP200.

BuildId **0.1.0+99a2305ce484.99a2305ce48450263f319f2f4a917a405ca85e44**. Returned build info, launcher/installed modules and exact API hashes match .31. ZIP **34,021,656 bytes**, SHA-256 **4582BFE5B17D45AC061CA3C29E83D84FF8CAEECA1DEFB656EA05545C74EEC5A5**, CRC/all272 inventory hashes/273 files agree. All12 frozen .27 source payloads match the original separately returned JSON/events; the target is identical to .30. Raw runtime DLL/RVT bytes and unredacted manifest token are not supplied.

## What happened before the export

- **11:44:23.816–23.820Z:** primary intent/post for OpenProject/ID_APPMENU_PROJECT_OPEN, intended .27 Test_ALL target. The add-in posts a dialog command, not a document-opening API or typed filename.
- **11:44:25.330–41.337Z:** twenty samples from the file dialog. UIA gives10 pending /3 truncated /7 complete trees; complete counts97/114/95/95/95/96/96. Native controls30, briefly33. Current filename text/path remains empty; folder hierarchy changes through C:, revittest and the original .27 folder. Full source RVT appears in the existing hidden history, which cannot prove current selection. Hidden ComboBox2389 remains empty; no proposed All/Editable selector proof appears.
- **16:44:41.329–41.528 local:** native OpenAsLocalCheckBox=True, AFileNavDialog::OnFileNameOK selects the correct Test_ALL, then **File Name / IDOK**. The original file dialog releases its extensions.
- **11:44:41.5369034Z:** owned primary manual-only File_Name_In_Use observation. Two later21-control snapshots show the replace/timestamp/Cancel window.
- **11:46:29Z export:** the full native journal still ends at that pending dialog. There is no TaskDialogResult or API-answer marker, createNewLocal start/finish, WorksetConfig, DocumentOpening/Opened/snapshot, Save/sync/close or terminal session result in this snapshot. Subsequent owner cancellation is outside the returned time boundary.

Full own **journal.0116.txt**, **332,176 bytes**, offset0, SHA-256 **5AA6B91CF769F45700094559FF709AC157EC60176206FE7D0836C22FC10724CB**; raw Base64/path/hash agree. It proves file acceptance before the collision, not the physical input responsible. Enter, a mouse action, Tab behavior or another trigger cannot be distinguished from this journal. No keyboard/UI input is issued by the instrumented reader. Do not blame the owner or invent a key event. A concise clarification of the last action was requested separately; the current native conclusion does not depend on it.

Before-file **51,924,992 bytes / 7355DCFFC9E534BAB114E4C9CAE7951743775DAAE128EA5232256B78C9A6CF31** agrees with .27/.28/.30 selection. There is no after hash or completed source revalidation in this pending export; end-of-run byte stability is not established, even though no local-creation or model-save marker is recorded. No successful cancellation/zero-document completion is claimed.

## Diagnostic limitations now identified

The .31 review rejects the unknown dialog before examining samples and reports targetSamples=0. Independently, every exported sample path is empty, so there is also no pair of matching current target paths. The counter is not a general count of captured observations;22 native samples were delivered.

The exporter redacts the UIA **Password boolean flag** to the string **[excluded]**, like secret-valued properties. This is a metadata type-loss defect: exported trees cannot be faithfully deserialized back to the bool DTO for independent replay. It does not reveal credentials. A later fix must preserve/rename only this nonsensitive flag with regression coverage while keeping real credentials/session tokens excluded. Do not substitute guessed false values in this audit or treat masked flags as native password observations.

The original instruction did not produce the intended cancel-only outcome on this workstation. The next bounded fix must establish the triggering action, provide a more reliable inspection/cancellation boundary and preserve existing locals. No overwrite/timestamp automatic rule or success exception is authorized by this failed recipe. Actual selector identity and reliable current-filename reads remain open; the native correct file acceptance does not turn hidden history into earlier proof.

## Owner handoff

No repeat, installation or additional export is requested for this snapshot. If the collision dialog remains, choose **Cancel**; do not replace or timestamp a local for this inspection. Do not request a repeat of the same uncertain input sequence. Keep the original .27 folder/_logs. This export is sufficient to analyze the pending branch; final cancellation is not silently asserted.

Ignored reproducible audit **artifacts/field-8f7d2a7a/audit.py** and **validation.json** verifies package/API/provenance/events/journal and the incomplete verdict. Extracted customer data stays ignored; release assets/source tag remain unchanged.

## Subsequent owner clarification

The owner now explicitly reports double-clicking the file and supplies `/home/jinger/qwdqwd.png`. The screenshot shows the same duplicate-name dialog, existing Test_ALL_R25_отсоединено_EkaterinaII.rvt in Documents, replace/timestamp choices and Cancel. Double-click is consistent with the native IDOK sequence; the input cause is no longer wholly unknown after incorporating this human evidence. The screenshot does not prove a subsequent answer or local/file outcome.

For this flow clarification no executable change/reinstall is indicated. One corrected inspection may use the already installed .31: cancel the pending collision, close the empty test Revit, start Inspect-UI-Selection.cmd once, click only inside the filename field, Ctrl+A/paste the full target path, wait5s, Tab, wait5s, Cancel. Do not activate a file-list entry or confirm Open. Return one TXT; the old interrupted job need not be exported again. This is a clarified input recipe, not a repeat of a passed gate or authorization to overwrite. The empty-path/selector and typed-export-flag limitations remain open; no native success is claimed.
