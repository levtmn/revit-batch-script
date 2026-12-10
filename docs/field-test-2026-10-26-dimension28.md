# Diagnostic .25: native automatic dimension fallback passes

Run **cee8e7fa7e914d04840cf4728e452d17** verifies the bounded .25 automatic DeleteElements fallback on **RSN://revit/Test/Test_ALL_R25.rvt**. The exact permitted action, one scoped accepted API attempt, native deletion before the remaining warning dialog, absence of a manual dimension button press and post-open absence of element **2557354** agree. This establishes this fallback in the temporary unsaved detached document, not saved-model persistence, every dimension variant, batch integration, coordination automation or full acceptance. Requirements stay **v1.4**. No executable fix, new package/install or repeat of this recipe is indicated.

## Identity and integrity

Returned TXT: `/home/jinger/RevitBatch_Diagnostic_cee8e7fa7e914d04840cf4728e452d17.txt`, **874,058 bytes**, SHA-256 **25FFCB34DD7C58B208EE0DD25C550F975963B0CB31C4C2A17042F5F9F17CCA11**. All **51 events**, streams **16/30/5** (launcher/session-1/session-launcher), are contiguous from 1 with correct schema/run/build/source/PID/index, nondecreasing UTC/elapsed time and null primary-log errors. Canonical root plan, manifest, rule snapshot, PID/start, claim, result, stored/inline independent reviews agree. The token is deliberately excluded from TXT; its actual bytes are not independently recoverable.

Launcher PID **3020**, owned Revit PID **4960**, start **2026-10-26T20:56:39.5264463Z**, exact file/API version **25.1.0.44**, one Accepted ExternalEvent, workstation **GAR**, Windows user **s.kvasnikova**, Revit user **Medvedeva Svetlana**, Russian UI. The differing Windows/Revit usernames are legitimate. Installed four-file hashes match published .25. Returned build-info equals both package copies; all **259 inventory hashes** and ZIP CRC pass. Executable/source commit **4932c29cd3a95fcf03f5d897ced5822af4ce6baa**, BuildId **0.1.0+4932c29cd3a9.4932c29cd3a95fcf03f5d897ced5822af4ce6baa**. ZIP SHA-256 **31CCF16A6BDB421C326CE3E82690158794B19708E26900BF7BF5D23A42F588EF**. The `(1)` in the extracted package folder does not change these bytes or identities.

Four matched HTTP-200 REST pairs and the actual Test contents body confirm Test_ALL_R25.rvt, ModelSize **54,803,497**. The previous **C:\revittest** is offered from preferences and accepted by **Enter**, rawInput empty/usedPreviousPath=true. Confirmation precedes process creation. Folder **Revit_Batch_2026.10.27.01.56.39** uses local +05:00, while UTC remains 26 October; this is expected.

## One allowed error, one automatic attempt

The plan/manifest/snapshot/loaded event bind identical **270-byte** `dimension-rule.json` bytes, SHA-256 **99E319B382AACF7FB0B4F169FC8DABEEC63AAA088BB7790734D89F22AC1D820B**, ID **dimension-detach-or-delete-approved-20261026**. Exact dimension GUID, enabled=true, preferred DetachElements/fallback DeleteElements and maxAttempts=1 match the shipped data. Load occurs after own bootstrap and before ready. Mode detach/Audit=false/all-open, automaticFailureActions=true, automaticDialogActions=false and no save permission agree. No TaskDialog rule or foreign operation is borrowed.

| Own sequence | Evidence |
| --- | --- |
| 8 | OpenAndActivateDocument begins for model 1/source Test_ALL with null output path. |
| 9–20 | Twelve callbacks explicitly report valid linked documents inside the owned Open and are left untouched. |
| 21 | Cycle 5 DimensionReferencesInvalid, Error, GUID b44c8ba0-7a86-44c1-bbf1-2de8e2017266, failing ID 2557354, additional IDs empty. Own/active/executing/in-flight/new-main scope, transaction commit and no prior native attempts are recorded. |
| 22–23 | Bound action 017ea3a4c870490a85f992cb609578c4 requests DeleteElements and returns accepted=true, ProceedWithCommit, exception=null. |
| 24–25 | The same coordination warning/element 2557099 appears in cycles 5 and 6 after the recommit request; there is no second dimension error or automatic action. |
| 26 | One manual base Dialog_Revit_DocWarnDialog remains. |
| 27–30 | Open returns; element 2557354 is absent; the detached writable model and both user worksets are open; saved=false/completion is published. |

Instance metadata explicitly reports DetachElements unavailable/not permitted and DeleteElements available/permitted. Its catalog default remains DetachElements; that default alone must not choose the action. The consented fallback is the actual selected type. Observation and intent precede the API action; request/result are **20:56:59.1661518–20:56:59.1720642 UTC**, approximately **5.9 ms**. `accepted=true` means the exact compiled SetCurrentResolutionType/ResolveFailure/ProceedWithCommit sequence returned without exception. It is not an independent Revit boolean or a save proof. The native journal and postcondition supply independent corroboration below.

All twelve skips are now classified linked callbacks inside the current owned Open, coinciding with normal Test/AR/Test_S1_AR_R25 loading. There are no unclassified skips or observer errors. This does not retrospectively classify .24's twelve unexplained callbacks. This run's independent `passed=true`, openSucceeded=true, failureMessages=3, two candidate keys and issues=[] are consistent with the complete evidence. Three records mean one dimension error plus the same coordination warning in two processing cycles, not three distinct problems.

## Native journal and the remaining manual warning

The complete journal.0007.txt is recovered from strict Base64, offset zero, **484,648 bytes**, SHA-256 **22C0BD95FF5ED37FCA1F69F445B7BC11EBF70B1E84E6CC5CFE35EAD7ABFCC5C8**. Ready path, own registration/unregistration, RSN source, linked load, failure text/IDs and final opening agree.

At local **01:56:59.170** (UTC **20:56:59.170**), inside the own action pair, native Undo tracing records **missing Delete element 2557354**, immediately followed by removal of the dimension failure message. This is the same internal deletion diagnostic pattern seen after the previous manual action; it is not an application exception. Revit then presents **“0 failures, 0 errors, 1 warnings”**, with only the coordination-review warning for linked instance **2557099**. The sole warning-dialog button event is:

```text
Jrn.PushButton "Modal , Autodesk Revit 2025 , Dialog_Revit_DocWarnDialog"
    , "OK, IDOK"
```

That manual OK occurs at local **02:23:56.294**, over 26 minutes after deletion. There is **no IDRETRY/manual DeleteDimensions** and no generic-dialog override/TaskDialog API-answer marker. Earlier native Internal profile/model-browser commands occur before the owned Open; there are no Jrn.Command executions inside its scope. This proves the remaining screenshot window is the expected coordination warning after automatic dimension correction, not a failed dimension action. The warning itself remains manual.

Open's logged API duration is **1,626,078 ms** (27 minutes 6 seconds), including approximately **1,617.103 seconds** of awaitingUser before manual OK. This interval is explained by the open dialog; it does not indicate a model-opening deadlock, failed automatic resolution or save timeout. About three seconds after OK, Open returns. The modified/workshared/detached document stays writable with exactly one main document and two open/editable user worksets owned by the Revit user. This is temporary unsaved state, not failed ownership release on a saved central.

Result **dimensionProbeCompleted/output=null/error=null** and completion saved=false agree; there is one Open API pair and no CreateNewLocal/Save/SaveAs/sync/ownership-release call. Native save phase/save command is absent. Both dialog/failure handlers unregister. Revit remains alive at export. RVT/runtime API bytes, later operator choices and actual post-exit CMD status are not returned. No saved content or persistence is inferred.

## Follow-up

The .25 first fallback gate is complete. Keep the tested package, do not reinstall, export again or repeat this native run. Closing this temporary document can use «Не сохранять». No new native task is requested by this review. The next bounded development gate can dismiss only the exact observed coordination Warning within owned Open, then integrate verified failure handling with list queues. Preferred available DetachElements, other instances, repeat/refusal/log-fault/foreign/post-queue handling, saved persistence and full acceptance remain separate. The generic warning dialog must not be universally clicked.

Reproducible audit/extracted evidence remain ignored locally in `artifacts/field-cee8e7fa/`; raw user diagnostics are not added to Git or release assets. Only this analysis and handoff state are changed; no runtime/API/configuration build or extra native test is needed. Four unrelated user files are preserved.
