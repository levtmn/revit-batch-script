# Diagnostic .33: manual local replacement and opened-model rejection

Run **8b5092fb69a94dde9923cdd2cbca98b6** is an incomplete **inspect-workset-choice** gate, with the intended guard rejecting an opened model. The owner explicitly reports clicking replacement and asks whether it was requested. The .33 handoff requested manual Cancel in Open and partial export/Cancel for an unexpected collision; it did not authorize replacement. Native journal **File Name/IDOK → File_Name_In_Use → manual1001 → createNewLocal start/finish** corroborates replacement and opening of the Documents local. This is not approval for an automatic overwrite rule. Requirements remain v1.4/full acceptance open. No new package/rule/executable change or owner repeat is requested by this review.

## Identity and integrity

TXT **1,349,803 bytes**, SHA-256 **F7591DED1F25C84A61A247CC01C1ACFF0CFBFBAF3626DCA093B44C7984261A5D**, export **2026-11-01T18:50:12.1989750Z**. All **51 events**, streams **13/34/4**, are contiguous, bound and monotonic without primary-log errors. Correct launcher **--inspect-workset-choice**, operation/build/root/manifest/claim/PID/start/result agree. Owned Revit PID **10748**, start **2026-11-01T18:49:24.4944619Z**, exact **25.1.0.44**, Russian, EMU/e.svyatkina, Revit user **EkaterinaII**. Root **C:\revittest\Revit_Batch_2026.11.01.23.49.24** uses UTC+05:00. Enter reuses C:\revittest. Three anonymous/direct environment serverProperties requests return200 (26/4/3ms); no source-model REST recheck is claimed.

BuildId **0.1.0+a4c4c09bc352.a4c4c09bc352bb400432890b562d70dc5611dad7**. Returned build info/launcher/installed modules/exact API hashes match published .33. ZIP **34,048,353 bytes**, SHA-256 **E021333C2B3E347D5A0C86B6EFF9349FA9632B67FA0E4122645C9875D2CB632D**; CRC/all274 inventory hashes/275 files agree. All12 frozen .27 source payloads match original separately returned JSON/events and prior target. Raw runtime DLL/RVT/unredacted token bytes remain absent. This documentation review does not change assets/tag.

## Selection and provider evidence

There are **17 native samples**:15 from Open and2 from the collision. Four exact current-target samples **seq20–23** span **1500ms**, with full filename **Test_ALL_R25_отсоединено.rvt** plus exact folder13001 proof. The successful provenance is the existing **revitFilename13006.edit1001+folder13001**, not the new hidden-extension selectedFile branch. An earlier filename names Test_S2; this is visible metadata, not proof of a particular physical click. Native2389 remains hidden/unselected with empty CurrentText; there are **zero proposed-All observations**. Later native WorksetConfig=All proves a load instruction, not the earlier visible/default selector state.

UIA delivers **7 pending /8 complete /0 truncated** scoped dialogControls trees,435 typed boolean ContentExcluded nodes. FileSelection status is **3 unbound /3 noSingleSelection /2 error**. Both errors are **InvalidOperationException: Foreign selection container.** No selected row name, candidate list or completed disk scan is delivered. The guard rejects PID or native-handle mismatch, but actual container PID/handle/ancestry are not exported, so the message alone cannot establish a foreign process rather than an unsupported/virtualized UIA container. Do not weaken it, guess a zero handle or claim new branch success. Next development should retain bounded own-container identity/ancestry metadata and distinguish individual failures.

## What was replaced and opened

Full owned **journal.0120.txt**, **436,676 bytes**, offset0, SHA-256 **9D9450F462AE75254F3046711BAD34F32AA8CA9088F65BD3F0EB12A4217A0947**, agrees with raw Base64 bytes. The native interval records:

- Local23:49:48.842–52.432: OpenAsLocalCheckBox=True, OnFileNameOK for the original .27 Test_ALL, then **File Name/IDOK**. The physical confirming input before this is not identified by the journal.
- Local23:49:52.432: **TaskDialog_File_Name_In_Use**, replace1001/timestamp1002/Cancel choices. Primary seq24 records manual-only handling.
- Local23:50:00.123: **TaskDialogResult / Заменить существующую копию /1001**. The owner reports this manual action. It is not an API override or task permission to automate it.
- Native createNewLocal start/finish from the .27 source, then **WorksetConfig/All** and Content.Open. There is no native IDCANCEL in this interval.

Owned DocumentOpening/Opened bind the local path:

`C:\Users\e.svyatkina.VERTIKAL\Documents\Test_ALL_R25_отсоединено_EkaterinaII.rvt`

This Documents copy was recreated and opened. The old local's bytes/unsaved history are absent, so its previous contents cannot be checked/recovered from this report. The pinned source in **C:\revittest\Revit_Batch_2026.11.01.02.02.52** is a separate file and reports the same before/after **51,924,992 bytes /7355DCFFC9E534BAB114E4C9CAE7951743775DAAE128EA5232256B78C9A6CF31**. Both source results revalidate at seq33. Raw RVT bytes are absent; this is reported byte stability, not a local independent RVT rehash or server-content certification.

Two document-state records are unmodified/writable at ViewActivated and DocumentOpened; no later snapshot establishes final IsModified or workset ownership. Do not infer a later dirty state or its cause. The second Accepted callback attempts integrity checks, then the explicit no-open guard throws **Требуется «Отмена» без открытия документа**. Terminal result **failed**, null output and identical parent result agree. The application leaves the model open for inspection; no job save/sync/close or automatic answer marker occurs. Closing the test instance without saving is the owner cleanup action, not an automatic program action.

The native journal separately contains31 startup assembly conflicts and two foreign Collaborate exceptions (MethodAccess at initialization, TypeLoad at ViewActivated). They are not proof of a RevitBatch opening/dirty-state cause or a reason to repair the installation in this task.

## Partial-review semantics and next boundary

The revised .33 reviewer preserves **targetSamples=4, stableTargetObserved=true, sourceModelsValidated=2** and names the collision/opening/state/guard events, correctly keeping Passed=false/ProposedAllObserved=false/CollectionCompleted=false. It does not claim zero documents; DocumentsAfter=null is correct because no cancel-only completion exists.

However **SourceHashUnchanged=false** is misleading here as a byte-change indicator. The actual before/after hashes agree. The reviewer rejects its after-hash phase because no uiSelectionCancelled exists (cancelSequence=long.MaxValue), then emits the generic absent/changed/unbound hash issue. A future correction must separate byte equality from cancel-phase validity while still rejecting this run. The final generic **Sequence contains no matching element** likewise needs an explicit missing-cancel/terminal-phase explanation. Neither limitation authorizes changing the failed verdict or suppressing native replacement/opening evidence.

No repeat/install/additional export is needed. Close only the test Revit started for this run, choosing **Не сохранять** if asked about saving changes; retain original .27/_logs/current report. Do not delete or rename old locals to force a later inspection through. Next bounded development should inspect actual own UIA selection-container identity, expose hash-equality versus phase validity and provide a shorter observation-only handoff before requesting any new owner action. Hidden-extension provider delivery, visible/default proposal, AllEditable/full geometry/IsModified cause/full acceptance remain open. The passed .31 is not repeated.

Ignored reproducible audit **artifacts/field-8b5092fb/audit.py** and **validation.json** verifies package/API/source provenance/events/current samples/provider states/final source hashes/manual1001/native opening and raw journal. Customer raw data stays ignored. No binary/asset/tag/rule change is delivered.
