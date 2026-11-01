# Diagnostic .32: scoped observation delivered; workset proposal remains unverified

Run **1d399cc73fc84071bd4ce4ffd8311c9c** is a completed diagnostic collection with an **incomplete inspect-workset-choice gate**. The .32 scoped UIA and typed nonsensitive flag fixes are delivered: 17 complete dialogControls trees, no truncated trees, and 905 boolean ContentExcluded values. The desired visible selected workset proposal is absent. Native Revit records **File Name / IDOK**, an existing-local collision and then **TaskDialogResult / Cancel / IDCANCEL**. This is cancellation of the collision, not cancellation of the original Open dialog. No document opens; final zero documents, unchanged source hashes and full source revalidation survive the failed gate. Do not repeat/reinstall/export. No executable/rule/package change is delivered by this review. Requirements v1.4/full acceptance remain open.

## Identity and integrity

TXT **1,493,522 bytes**, SHA-256 **84FCEA1D8ACDF7A6D2BB8E72CCA7E353BEF855586F2BA44C7A8A3EFAC2809DC9**, export **2026-11-01T16:35:56.5287627Z**. All **67 events**, streams **13/50/4**, are contiguous, bound and monotonic without primary-log errors. Root/manifest/claim/PID/start/result agree. The launcher command is **--inspect-workset-choice**, not the old .31 route. Owned Revit PID **10036**, start **2026-11-01T16:33:51.2925651Z**, exact **25.1.0.44**, Russian, EMU/e.svyatkina, Revit user **EkaterinaII**. Root **C:\revittest\Revit_Batch_2026.11.01.21.33.51** correctly uses UTC+05:00. Enter reuses C:\revittest. Three environment serverProperties requests return HTTP200 (26/4/3ms); no source-model REST recheck is claimed.

BuildId **0.1.0+92a17afc44eb.92a17afc44eb82da85d6ca743ae96352717a7721**. Returned build info/launcher/installed modules/exact API hashes match published .32. ZIP **34,031,257 bytes**, SHA-256 **B593DEB1195F58C35B2E455C6C6D23D12FC292337A11449CB92D49298BE70607**; CRC/all 274 inventory hashes/275 files agree. All 12 frozen .27 source payloads match original separately returned JSON/events and the source target equals .31. Raw runtime DLL/RVT/unredacted token bytes remain absent. No asset/tag change is made.

## What the observer captured

There are **36 native samples**: 34 from Open and 2 from the collision window. Open-window native inventories have 30 controls; the collision inventories have 21. The Open window is **591224 / PID10036**. Guarded filename text is initially empty, then names an existing EkaterinaII local, then **Test_ALL_R25_отсоединено without .rvt** in 24 samples. Folder metadata moves through Documents, This PC, C:, revittest, the new diagnostic folder and finally the original .27 directory. Physical input actions causing these changes are not reconstructed from metadata.

The strict basename resolver requires the exact .rvt filename plus the full drive/directory breadcrumb. It correctly does not bind earlier extensionless text or text under another directory to the target. At **sequence 42 /16:35:21.0291583Z**, one complete current-path sample finally binds **Test_ALL_R25_отсоединено.rvt** through guarded filename13006/Edit1001 plus folder13001. Folder anchor ssd(C:), revittest, original .27 directory, selected last item/current text all agree. One sample cannot supply the required stable pair.

At that last sample, native ComboBox **2389 / handle525424** has four catalog entries: All, Editable, Last viewed and Specify. It remains **visible=false, selectedIndex=-1, CurrentText empty**, with matching native inventory visibility=false/enabled=true. Every earlier 2389 is also hidden/unselected. A populated hidden catalog is not a visible selected proposal, and no "All" default is proved. No UIA snapshot establishes a substitute selector.

Scoped UIA has **17 pending /17 complete /0 truncated /0 error** snapshots. Complete scoped trees contain 50–55 nodes, **905 nodes total**, with own PID/window, bounded parent/order/text/value structure and **ContentExcluded as bool in every exported node**. No masked Password key or missing flag is guessed. All observed ContentExcluded values are false, so this field evidence verifies typed metadata delivery, not behavior on a real password control. Scope is **dialogControls**: skipping file-list/navigation descendants is deliberate; complete does not mean a full file-content tree. Values are diagnostic only and do not replace native selector proof.

## Native file acceptance and cancellation

Full own **journal.0119.txt**, **339,849 bytes**, offset0, SHA-256 **F7EF83147E4B3763729D1AABC119DC3400A7A510840F1B2E32E44A6BB0A0FB83**, agrees with raw Base64 bytes. Its OpenProject interval records:

- Local21:35:20.767: OpenAsLocalCheckBox=True and OnFileNameOK for the intended original Test_ALL.
- Local21:35:21.199: File Name / **IDOK**, followed by **TaskDialog_File_Name_In_Use** with replace/timestamp/Cancel choices. Primary sequence43 at16:35:21.2146912Z records manual-only handling.
- Local21:35:54.592: **TaskDialogResult / Cancel / IDCANCEL**. No replace 1001 / timestamp 1002 answer or API-result marker occurs.

The journal does not identify the physical action that confirmed opening. Do not infer a double-click, Enter or user mistake from IDOK alone. The application posts OpenProject but does not issue native input. The initial Open window was accepted; the cancellation belongs to the later collision window. Native journal and primary data contain no local-creation, Content.Open, WorksetConfig, document open/save/sync/close or automatic-answer marker in the job interval. No source result was opened or saved by the job.

Primary **uiSelectionCancelled(seq46)** means the dialog disappeared without an observed document open; it is not independently proof of original-dialog cancellation. Sequence47 is the second Accepted callback. Sequences48/49/50 record equal after hash, full two-model source revalidation and documentsAfter=0/defaultValueVerified=false/localFileOperation=false. The terminal result is **uiSelectionInspected**, null output/error, identically carried by the parent. That collection outcome does not override failed independent review. Process remains alive at export; post-exit/wrapper status is absent. Empty test Revit may close.

Original Test_ALL is reported **51,924,992 bytes /7355DCFFC9E534BAB114E4C9CAE7951743775DAAE128EA5232256B78C9A6CF31** before/after, and both original source results revalidate. This supports reported end-of-run byte stability, not a local rehash of absent RVT bytes or full geometry verification. Unlike the earlier pending .31 collision export, this report contains completed cancellation and final integrity evidence.

The full journal separately contains 31 startup assembly-conflict errors and one foreign Collaborate MethodAccessException. These do not establish a RevitBatch observer exception or explain the native input/default state; no installation repair is inferred here.

## Review limits and next development boundary

Published review fails at the disallowed **uiDefaultDialog** before sample/hash checks and returns targetSamples=0. Independent inspection finds one complete current-target sample, zero visible selected proposal samples and complete final hash/zero-document facts. The zero counter is a short-circuit result, not a count of all delivered observations. Keep the gate failed; do not whitelist collisions or hide the successful partial facts.

Next bounded development should address extension-hidden selection metadata with exact source/folder/file identity, preserve typed scoped observation, expose per-fact incomplete diagnostics and establish a reliable native selection/Cancel boundary before requesting another owner run. Do not simply append an extension based on filename history, treat a hidden catalog as selected, or automate overwrite/timestamp/input/cleanup. Visible proposed All, direct persisted default/default-loading behavior, AllEditable, post-open IsModified cause and full acceptance remain open.

No repeat, installation, model opening, additional export or cleanup is requested. Retain original .27/_logs and current report; the empty test Revit may close. Ignored reproducible audit **artifacts/field-1d399cc7/audit.py** and **validation.json** verifies source/package/API/provenance/events/scoped inventories/terminal hashes and raw native journal. Customer report/journal data stays ignored.
