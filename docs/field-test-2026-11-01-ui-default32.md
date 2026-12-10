# Diagnostic .29: native UI opens, default observation remains incomplete

Run **ea817326d8d64958b892ae5e43b96147** is a valid returned **Inspect-UI-Default.cmd** run, with **failed / passed=false**, not a passed stored-default gate. The owner selected the intended .27 Test_ALL result; native Revit created and opened a local copy with **WorksetConfig=All**. Both expected user worksets are open, ownerless and noneditable. However, the sampler captured neither the selected file path nor the workset selector, and the returned active document has **IsModified=true**. The latter triggers the actual exception. These facts require a diagnostic implementation correction before another owner run; repeating the unchanged .29 recipe cannot repair the unsupported control reader. Requirements remain **v1.4**. This review changes documentation only: no binary/rule/package replacement or new native acceptance is claimed.

## Identity, package and source evidence

Returned TXT: **1,142,333 bytes**, SHA-256 **3E4351174EDD9E3912F394E3DCFE99C68C5F88454AFF9C09E3F1B8B735305A61**. All **38** events, streams **13/21/4** (launcher/session-1/session-launcher), have contiguous sequence numbers, correct schema/run/build/source/index/PID, nondecreasing UTC/elapsed and null primary-log errors. Root/manifest/source target, PID/start/claim, parent result and failed session result agree. Export's generic issue text is explained below; it does not independently assert an automatic action.

Launcher PID **1296**, Revit PID **10700**, start **2026-11-01T08:48:03.0730722Z**, exact **25.1.0.44**, Russian, **EMU / VERTIKAL / e.svyatkina**, Revit user **EkaterinaII**. Windows **10.0.19045.6456**, X64, **34,188,017,664 physical-memory bytes**. Reported installation API hashes match the exact compilation references; three launcher modules and four installed add-in files match the .29 ZIP. Returned raw DLL bytes are absent.

Source commit **570b3b087cdb1badbc95a9757709e11e6580c143**, BuildId **0.1.0+570b3b087cdb.570b3b087cdb1badbc95a9757709e11e6580c143**. ZIP **RevitBatch-0.1.0-diagnostic-570b3b087cdb.zip**, **33,986,069 bytes**, SHA-256 **3EEFE5FCA863ADFD184758AD2A15F1354302D27E82E5847B608A66580C514896**. CRC, all **269 inventory entries / 270 files** and both build-info copies agree. This is the correct .29 installation; reinstalling it is not the discriminator.

The entire frozen target equals the target in passed .28/1b723dfc. Its **12 redactedBase64** evidence files decode to their recorded hashes and match the separately returned original .27/0483b37d JSON/event evidence. Original unredacted manifest/token bytes remain excluded. Source root **C:\revittest\Revit_Batch_2026.11.01.02.02.52** and both selected RVT lengths/hashes match .28. New diagnostic root **C:\revittest\Revit_Batch_2026.11.01.13.48.03** uses local UTC+05:00 correctly. Enter reuses **C:\revittest**, rawInput="" / usedPreviousPath=true. Environment collection makes three anonymous/direct HTTP-200 serverProperties reads (28/4/5 ms), with no source-list REST check.

## Native opening and positive observations

Two own ExternalEvent raises are Accepted. With no initial document, the first records no automatic responses/save/sync/API OpenOptions/direct persisted-default read, hashes the target and posts **OpenProject / ID_APPMENU_PROJECT_OPEN** once. Events 17/18 then record the main native local opening and Succeeded completion; callback two records the document snapshot.

Full own **journal.0114.txt**: **437,264 bytes**, offset0, SHA-256 **0CA58FE32F6BA4981EC2C2D8D8F097FD795753C475D443F602B69AE0E4BE7377**. Raw Base64 bytes, path, length and hash agree. It independently records:

- **13:48:39.118 local:** posted OpenProject appears as a KeyboardShortcut journal command; this is consistent with PostCommand, not evidence that the owner typed a shortcut.
- **13:52:37.870–38.106:** OpenAsLocalCheckBox=True, AFileNavDialog::OnFileNameOK selects the exact original **Test_ALL_R25_отсоединено.rvt**, native createNewLocal completes, then **WorksetConfig / All / 0** is recorded.
- SLOG central is the original independent .27 result; native local is **C:\Users\e.svyatkina.VERTIKAL\Documents\Test_ALL_R25_отсоединено_EkaterinaII.rvt**. Native Revit creates this copy; RevitBatch does not call CreateNewLocal.
- One linked **RSN://revit/Test/AR/Test_S1_AR_R25.rvt** loads. The main file reaches Content.Open; two ExternalEventExecution markers agree with callbacks.

The final snapshot has exactly one active main document, workshared/not detached/writable, at the same native-local path and expected central. Worksets **0 / «Рабочий набор 1»** and **183 / «Общие уровни и сетки»** exactly match the source expectations and are open/ownerless/noneditable. The only violated CheckSnapshot predicate is **IsModified=true**. Thus the exception is not evidence of the wrong central or closed/owned worksets.

## Why the gate cannot pass

**Unsupported native dialog.** Eight own-PID samples, all before DocumentOpening, read one #32770 window **197740**. Every sample has filePath="" and complete=false. Only ComboBox IDs **13006** (filename history), **13002** (project-file filter) and **13001** (folder hierarchy) are returned. None contains the required All/Editable labels. The reader recognizes standard Windows common-file-dialog filename/filetype IDs; this is Revit's custom **AFileNavDialog**. Its layout fails the guard, so CDM_GETFILEPATH is correctly not sent blindly. History entries, including an earlier folder and an old family path, are not the selected file and must not be used as proof of owner error. The actual file is established separately by the native journal.

The collector does not inventory unsupported controls/classes or an accessible UI tree, so this TXT cannot identify the actual workset control or its proposed value. Waiting longer alone cannot make the existing reader support it. **WorksetConfig=All proves the effective native opening choice, not two pre-opening observations of the proposed default.** Absence of a journaled selection change does not prove the absence of every human input. Keep the stored-default acceptance gate open.

**Modified active local.** Event20 at **08:52:50.6940796Z** records IsModified=true; event21 throws from **UiDefault.CheckSnapshot**, before the after-file hash. The new-local/UI/worksharing/view initialization differs from .28's background central opening. Native WSConfig and installed handlers execute in that interval, but the report does not record DocumentChanged transactions/element changes or pre/post initialization state. It cannot attribute the dirty flag to Revit, an installed component, a specific model edit or the owner. Do not call this corruption, clear it, save it, or simply remove the predicate to manufacture success.

**Evidence is truncated by validation order.** Selected target and uiDefaultFileBefore agree at **51,924,992 bytes / 7355DCFFC9E534BAB114E4C9CAE7951743775DAAE128EA5232256B78C9A6CF31**. Since CheckSnapshot throws first, **uiDefaultFileAfter**, final target revalidation and uiDefaultCompleted are absent. No source RVT byte-stability claim through the end of this run is possible. Prior .28 stability is unaffected; raw RVT bytes were not returned.

**Misleading failure presentation.** The session is already bootstrapped and has opened the document, but the generic catch retains stage="bootstrap". Export review short-circuits on probeFailed with «Есть ошибка, чужое доказательство или автоматическое действие.» and matchingSamples=0. The disjunction is a generic rejection reason, not evidence that a foreign process or automatic action occurred. Here there is a real CheckSnapshot error and independently zero matching samples; opened-document/workset facts should remain visible beside the failures.

## Actions and separate environment findings

No primary automatic-action/API-open/save pair, native TaskDialog answer/API-result marker, warning dialog, Save/SaveAs/synchronization/close marker or subsequent editing command is present in the job interval. The native UI does create a local file; this is not a globally no-writes experiment. No close is attempted. PID10700 is alive at export, observed working set **1,525,510,144 bytes**; no post-exit code is supplied.

Native **33 API_ERROR** entries comprise **31 startup assembly-reference conflicts** and two **Collaborate** handler exceptions: ApplicationInitialized MethodAccessException before the command, ViewActivated TypeLoadException while activating the model. Both name Collaborate **14f73f04-900e-4e24-8d85-44c71092b6e9**; none identifies a RevitBatch handler. These errors neither prove the cause of IsModified nor certify a healthy installation. No component is disabled/updated/removed.

## Development boundary and owner handoff

Do not repeat .29, .27 or .28, reinstall, or request another export of this completed snapshot. The owner may close **this test local** with **«Не сохранять»**; no synchronization or save is needed. Retain the original .27 directory and _logs.

The next bounded executable increment should first capture supported read-only evidence from the real owned Revit dialog: bounded nonsecret control/class/ID inventory and, if needed, an owned accessible control tree; prove filename and workset-selector binding before interpreting values. Do not bypass the guard or send CDM messages to arbitrary warnings. Add initialization/change metadata and separate in-memory modified state from source-file stability without assuming a cause. Preserve after-file hash evidence even when document validation fails, report the actual phase and each failed predicate, and retain verified partial facts without allowing passed=true. Tests must include these returned unsupported-control/modified-state shapes. Existing no-action/no-save/process-isolation gates stay in force. A new field recipe comes only after that implementation/package review; no new run is prescribed here.

Ignored reproducible audit: **artifacts/field-ea817326/audit.py** and **validation.json**, with extracted events, redacted source payloads and full raw/native journal. All assertions pass for the **incomplete** verdict, not for native UI/default acceptance. Raw customer evidence is not published.
