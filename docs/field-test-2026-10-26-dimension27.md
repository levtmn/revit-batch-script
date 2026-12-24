# Diagnostic .24 native dimension/coordination capture (partial)

## Verdict

Run **e51885cec59149d8b3b01ea1a1210d15** verifies the new native detach/no-save inspection pipeline and captures **both** remaining candidate failures in Test_ALL_R25. Their GUIDs, instance availability and the manual dimension-deletion action are independently corroborated by the full native journal and supplied screenshot. Complete observation remains **partial**, because twelve skipped callbacks carry no document-classification evidence. Neither automatic failure resolution nor a new dimension-deletion policy is accepted.

TXT `/home/jinger/RevitBatch_Diagnostic_e51885cec59149d8b3b01ea1a1210d15.txt`: **872,122 bytes**, SHA-256 **D14D268B0713E577651B842955CDDCC0A80BE853ACB8DBF9FB72418AAEA70E01**. Screenshot `/home/jinger/revit_error.png`: **7,927 bytes**, SHA-256 **46DF6AF1ED68FFAB5F555E9388D1221845A28329E617FBA52929C8459BBDCB2D**. The screenshot shows the matching dimension-error text, **1 error / 1 warning**, enabled «Удалить размер(ы)», disabled OK and no offered «Удаление опорных объектов». It corroborates the UI content; the image alone does not bind a PID or source path.

All **45 events**, streams **15/25/5** (launcher/session-1/session-launcher), are contiguous from 1, with matching schema/run/build/source/PID/index, nondecreasing UTC/elapsed times and null primary-log error. Canonical plan/manifest/PID/claim/result and the inline/stored failed review agree. Launcher PID **11184**, Revit PID **11672**, exact start/build **25.1.0.44**, workstation **GAR**, Windows user **s.kvasnikova**, Revit user **Medvedeva Svetlana**, Russian language and one Accepted ExternalEvent are bound. A different Windows/Revit username is legitimate.

The build is published .24, executable commit **2f532445ce39703fa36eeb06776c702f6b25793e**, BuildId **0.1.0+2f532445ce39.2f532445ce39703fa36eeb06776c702f6b25793e**. Returned build-info equals both package copies. ZIP CRC/all 254 inventory entries and module hashes pass; all four installed-file hashes match the package. Runtime API DLL bytes are not returned.

## Preparation and opening

The owner explicitly selected **RSN://revit/Test/Test_ALL_R25.rvt**. Mode detach, Audit=false, all user worksets open, no rules/parallel/removal/fault/verification data, one model and null output path agree. Four REST HTTP-200 pairs cover serverProperties through three aliases and the selected Test folder. Test_ALL is found at 54,803,497 bytes. The root **C:\revittest** is typed (usedPreviousPath=false), not reused by Enter. Confirmation precedes the process start.

The single recorded API pair is OpenAndActivateDocument, **15:53:24.8842797–15:54:02.1988798 UTC**, **37,313 ms**. There is no CreateNewLocal, Save, SaveAs, ownership release or automatic action pair. The native result is messagesInspected/null-output/error=null, not savedVerified. The document remains detached/workshared/modified/writable, with exactly one main document and two open/editable user worksets owned by the Revit user. This is temporary detached state before saving, not a saved-independent-central ownership failure. Both event handlers unregister after Execute.

Folder **C:\revittest\Revit_Batch_2026.10.26.20.53.10** uses local +05:00; export is at **15:54:03 UTC**. At export Revit remains alive. Later close/save choices, RVT bytes and actual post-exit CMD status are absent.

## Two native failures, one opening

At **15:53:30.6873761 / 15:53:30.6908594 UTC**, sequences **20/21**, cycle 5, the owned new-main-document records contain:

| Candidate | Actual FailureDefinitionId | Severity / element | Instance evidence |
| --- | --- | --- | --- |
| DimensionReferencesInvalid | b44c8ba0-7a86-44c1-bbf1-2de8e2017266 | Error / 2557354 | DeleteElements: «Удалить размер(ы)», available=true/permitted=true. DetachElements: «Удаление опорных объектов», available=false/permitted=false. |
| LinkInstanceNeedsReconcile | 3d983f31-9ee3-4c3a-bed8-663b32cecec5 | Warning / 2557099 | hasResolutions=false, no resolution entries. |

Both texts match their runtime catalog definitions, and both records are manual within the current Open interval. This is actual FailuresProcessing delivery, beyond catalog presence. Test_ALL therefore supplies a native two-message fixture in this opening; separate AR coordination behavior and repeated/two-process failure handling are still unverified.

The registry's default dimension resolution type is DetachElements, but that type is unavailable and not permitted on the actual failure. The instance's default caption and native UI instead offer deletion of the whole dimension. A registry default or caption alone cannot select a valid instance resolution. The original ТЗ §9.1 action «Удаление опорных объектов» is not executable for this element. The BIM shorthand and this manual click do not authorize future automatic whole-dimension deletion; a business decision is required before enabling that fallback or changing the requirements.

Sequence 22 observes **Dialog_Revit_DocWarnDialog** with base DialogBoxShowingEventArgs and null message. It is not a TaskDialog and receives no override. The native journal identifies the posted dimension error on 2557354 and coordination warning on linked instance 2557099. At local **20:53:57.560**, it records:

```text
Jrn.PushButton "Modal , Autodesk Revit 2025 , Dialog_Revit_DocWarnDialog"
    , "Удалить размер(ы), IDRETRY"
```

The following native entry mentions **missing Delete element 2557354**, then deletion of the dimension failure message. This establishes the manual deletion choice. The modified detached document is subsequently returned without a program save. No native API-result marker or application action request/result exists. Do not automate IDRETRY on the generic warning dialog; that would lose failure/document scope and action semantics.

## Partial observation and summary defect

Sequences **8–19**, **15:53:30.4042766–15:53:30.4616169 UTC**, are inspectionObserverSkipped. The native journal concurrently loads **Test/AR/Test_S1_AR_R25** as a linked file, completing at local 20:53:30.464. Linked-document callbacks are a plausible explanation, but .24 recorded only a generic reason, without the relevant context booleans/document classification. The old evidence cannot establish that all twelve were benign linked callbacks. Their incomplete status must remain.

The published reviewer throws on the first skipped event, before counting already valid main-document failures or checking the successful opening. Thus its displayed openSucceeded=false/failureMessages=0/observedCandidates=[] are a short-circuited summary, not evidence that Open failed or messages were absent. Its complete passed=false is appropriate for unexplained skipped observations. There was no automatic action or observer exception in this run.

A **source-only** correction now validates the own records/postconditions/result and retains verified opening/failure facts while separately listing incomplete-observation issues. Skipped/foreign/automatic/error cases still cannot pass. A new regression first reproduces the loss (**8/9 focused groups** before correction), then passes with the corrected code. No native collector, action policy, manifest, API call or published ZIP is changed. This does not retrospectively turn the field run into a complete observation pass. The correction will ship with a later agreed increment; there is no new ZIP or rerun solely for this review.

## Integrity and next decision

The entire **487,990-byte** journal.0005.txt is recovered from strict Base64 at offset zero, SHA-256 **C01C79738850243A5F8F59E2DB4E95221FE2DD00598AC6225D84D4FE04E253FD**. Path, source, posted-error summaries, manual UI event and handler registration/unregistration agree. No native Save Document phase is present in the captured journal. Screenshot bytes and all report/package identities are independently checked by artifacts/field-e51885ce/audit.py.

Do not repeat this inspection to obtain these two IDs or launch the AR inspection before the policy decision. Keep the current .24 package/installation. Before implementing automatic dimension resolution, the owner must choose whether to permit DeleteElements when DetachElements is unavailable, or keep that case manual. Requirements stay v1.3 pending that answer; full П13/П14, automatic warning dismissal, richer skipped-document classification, other scope/fault/load/default/content/acceptance gates remain open.

Ignored audit/validation, raw journal, extracted JSON/events, screenshot source and test logs remain outside Git; four unrelated primary user files are preserved.
