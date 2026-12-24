# Diagnostic .34: container metadata and cancel/hash delivery verified; proposal incomplete

Run **5afe23f202df4764848a6e0a63a62e3b** verifies the selected .34 **native diagnostic delivery and correct cancel/no-open/hash flow**. Native File Name/IDCANCEL corroborates zero documents and no replacement/local creation/open/save. The new container metadata pinpoints an own-PID UIA alias with SameElement=true but HWND=0 against the native list4719954; the strict native guard rejects it before row-name access. Hash comparison/cancel-phase fields and plain-language TXT lines agree with the raw events. The overall proposal gate correctly stays **passed=false**: no visible selected All observation exists. Owner actions followed the intended cancel-only path. No repeat/install/export/new owner run is requested. Requirements v1.4/full acceptance remain open; no executable/rule/package change is delivered by this review.

## Identity and integrity

TXT **1,247,677 bytes**, SHA-256 **767D031A89329C5472BEFB92D46302E6A61D747C4862EE2160434759E7A2AAA4**, export **2026-11-01T19:22:26.0719407Z**. All **45 events**, streams **13/28/4**, are contiguous, bound and monotonic without primary-log errors. Correct **--inspect-workset-choice**/operation/build/root/manifest/claim/PID/start/result agree. Owned Revit PID **12092**, start **2026-11-01T19:21:37.4300221Z**, exact **25.1.0.44**, Russian, EMU/e.svyatkina, Revit user **EkaterinaII**. New root **C:\revittest\Revit_Batch_2026.11.02.00.21.37** correctly uses UTC+05:00 across midnight; this is not a date mismatch. Enter reuses C:\revittest. Three anonymous/direct environment serverProperties requests return200 (27/4/3ms); no source-model REST recheck is claimed.

BuildId **0.1.0+abb0be36464e.abb0be36464eec775cb2049b565c97e4729d7232**. Returned build info/launcher/installed modules/exact API hashes match published .34. ZIP **34,057,112 bytes**, SHA-256 **011F3A94D89665B555894A260AD198C0002DA9D744C8AD1590D5AF99D84D81E9**, CRC/all274 inventory hashes/275 files agree. All12 frozen .27 source payloads match original separately returned JSON/events and prior target. Raw runtime DLL/RVT/unredacted token bytes remain absent. Source tag/assets remain unchanged by this review.

## Native file observation and container identity

Fifteen own visible Open-window samples bind **window2228424/PID12092**. Five complete current filename/folder samples **seq19–23** span **2000ms**, using existing **revitFilename13006.edit1001+folder13001**, exact **Test_ALL_R25_отсоединено.rvt** and the original .27 directory. No extensionless-path selectedFile success is recorded. Fingerprint suppression limits repeated identical samples; this2-second observation span is not proof of a short owner pause or all physical input history.

Scoped UIA delivers **7 pending /8 complete /0 truncated** trees, **435 typed ContentExcluded=false nodes**. FileSelection is **3 unbound /3 noSingleSelection /2 error**; no selected row name, candidate names or completed disk scan is returned. Both seq21/23 error observations now preserve **beforeRowName** ContainerChecks:

| Field | Native-list UIA object | Selection container |
| --- | --- | --- |
| PID | 12092 | 12092 |
| HWND | 4719954 | 0 |
| ControlType | DataGrid | DataGrid |
| AutomationId | 1 | empty |
| ClassName | SysListView32 | empty |
| ContentExcluded / Offscreen | false / false | false / false |

**SameElement=true**, status=complete, error=null, ancestors=[] in both checks. No Name/Value is included. The parent walk returned no ancestor for this alias; no usable ancestry proof is available. These observations identify a zero-HWND UIA representation in the owned process, not the previously implied foreign PID. Automation.Compare reports equality; it does not satisfy the exact native HWND criterion, and it is not a new permission to admit the alias. FileSelection returns the explicit **Selection container HWND does not match the native file list** error before reading the name. **afterRowRead** is not reached, so delivery of that phase and hidden-extension binding remain unverified. Real foreign/password branches are not exercised by this run.

Native2389 remains **hidden/unselected/empty CurrentText** throughout. Its four-item All/Editable/Last viewed/Specify catalog populates by seq19, but a populated hidden catalog is not a visible selected default. There are **zero proposed-All samples**. No UIA container identity or successful file-path observation substitutes the two visible native selector observations.

## Cancellation and final integrity

Full own **journal.0121.txt**, **338,114 bytes**, offset0, SHA-256 **C973F8C6D652255E6BC67C5463B673DA0A24067BFEC8F90567501DD5E3C34130**, agrees with raw Base64 bytes. The posted OpenProject interval contains one **File Name/IDCANCEL** at local **2026-11-02 00:22:23.517**, with no IDOK, collision/TaskDialog, createNewLocal, Content.Open, WorksetConfig, save/sync/close or automatic-answer marker. OpenAsLocalCheckBox=True was observed before cancellation; this flag is not actual local creation. The earlier startup unsigned-add-in dialog is outside the job interval and must not be mislabeled as a job collision.

Primary seq24 records disappearance without document opening, seq25 is the second Accepted callback, seq26 is after-file hash, seq27 revalidates both source models and seq28 completes collection with **documentsAfter=0/defaultValueVerified=false/localFileOperation=false**. Session **uiSelectionInspected**, null output/error and matching parent result follow. No model-opening/state/change, dialog, observer-failure or probeFailed event occurs. Process remains alive at export (reported working set926,437,376 bytes); post-exit/wrapper status is absent. The empty test Revit may close.

Original Test_ALL reports identical before/after **51,924,992 bytes /7355DCFFC9E534BAB114E4C9CAE7951743775DAAE128EA5232256B78C9A6CF31**, and both .27 source results revalidate. **SourceHashCompared=true, SourceHashUnchanged=true, AfterHashPhaseValid=true, SourceModelsValidated=2, CollectionCompleted=true** now correctly describe independent facts. TXT equality and after-cancel wording agree. The invalid/missing-cancel counterfactual from .33 is not rerun here or silently upgraded. Raw RVT bytes are absent; this verifies reported value/phase binding, not an independent local RVT rehash, geometry or server-content certification.

The full journal separately contains31 startup assembly conflicts and one foreign Collaborate MethodAccessException. They are not evidence that RevitBatch's container guard failed because of a foreign process, nor a reason to repair the installation in this review.

## Outcome and next development boundary

The owner completed the requested input/cancel flow. The .34 metadata/hash-reporting increment has native evidence, while the proposal gate remains incomplete for its explicit selector requirements. No repeat, installation, extra export or source cleanup is requested. Close empty test Revit; retain .27/_logs/current TXT.

Next bounded development can design an explicit native-anchored UIA identity adapter for the observed alias and inspect how the actual visible workset option is represented. It must not simply accept HWND=0 or treat SameElement/hidden2389 as the default. Reuse the already captured controls to avoid repeating unchanged diagnostics. Native afterRowRead/disk-scan/hidden-extension delivery, actual visible proposal/default loading, AllEditable/post-open IsModified cause/full geometry and complete acceptance remain open. No new owner recipe is prescribed until that implementation is concrete and validated.

Ignored reproducible audit **artifacts/field-5afe23f2/audit.py** and **validation.json** verifies package/API/source provenance/events/current paths/container metadata/cancel/hash/terminal result and full raw journal. Customer raw data remains ignored; assets/tag/rules are unchanged.
