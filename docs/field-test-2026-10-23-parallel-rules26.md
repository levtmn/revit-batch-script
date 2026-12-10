# Diagnostic .23 native coordinated rule-response review

## Verdict and evidence integrity

Run **15575a5e8bbd4ac1b844c70511df5ce0** passes the bounded .23 recipe. Both owned Revit 25.1.0.44 processes reach their own missing-link TaskDialog callbacks before the parent grants one shared diagnostic release. Each then accepts its own API response 1002 and saves its own local model. Both full native journals independently contain the API-answer marker. This closes the coordinated pending-callback gate; it does not establish two simultaneously visible modal windows or full П13/П14.

Returned TXT `/home/jinger/RevitBatch_Diagnostic_15575a5e8bbd4ac1b844c70511df5ce0.txt`: **1,491,662 bytes**, SHA-256 **112FCBEDEBB7F89FD013C2A56D29821C793EEA2A21FAC7DEDBAD054BCAB8541F**. All **90 events**, in streams **3/8/25/27/27** (batch-launcher/parallel-monitor/run-preparation/session-1/session-2), are contiguous from 1, with matching schema/run/build/source/session/PID, nondecreasing UTC/elapsed times and null logWriteError. Inline and stored checks, root/parallel plans, marker/release, both manifests/claims/PID records/checkpoints/results and final document inventories agree. Tokens are excluded.

Launcher PID **14392** and owned Revit PIDs **15084/8852**, exact process starts, Russian language and Windows/Revit user **k.malikina** agree. BuildId is **0.1.0+1aefd1c65ff9.1aefd1c65ff94be819287c7804b2c4390b03f974**. Returned build-info equals both package copies. ZIP SHA-256 remains **FD18F571A69E8A8574B7B4DA91EE691327A23EE8F29BFB45773363EAD2242FA9**; CRC, all **252 inventory entries**, module metadata and four reported installed add-in hashes match independently hashed package entries. Runtime API DLL bytes are not returned; compile-reference metadata is not a new runtime measurement.

## Preparation and fixed scope

- The recovered UTF-8 list is **258 bytes**, SHA-256 **F0239E5E268760C937D9DA7439A6C8C212BBEE26C10199F59774F4FEDD8173B9**, byte-identical to the committed/released `Revit_Batch_parallel-rules.txt`. Physical lines 2/4 create two one-model groups: Test_S2_R25 and Test/AR/Test_S2_AR_R25.
- Both rule attempts/guard reads, root/parallel plans, preparation, both manifests and loaded events bind the same **456 bytes**, SHA-256 **0A3AD00AB82D289CC226B3B3FE16C71B51F128426816B1317C53781BE7A08ADB**. The single enabled `ignore-unresolved-links` rule names TaskDialog_Unresolved_References / overrideResult / 1002. This is the original enabled rule shipped with .23, not the differently named .22.1 restoration payload.
- ParallelRules=true binds preparation, root/parallel plans, both manifests and `parallel-rules.probe.json`. Operation is batch-rules, with RuleRemovalSource=null. Both dialogRulesLoaded events precede ready and report the expected hash/ID.
- Exact Windows/Revit guards precede input and REST. Three anonymous/direct HTTP-200 pairs read serverProperties, Test/contents and Test%7CAR/contents in **38/31/29 ms**. Both model-found rows and sizes agree with the containing-folder responses. No missing/retry/auth/proxy variant is exercised.
- Local/Audit=false/OpenAllWorksets=false agree throughout plans, preparation and native options events. Existing **C:\revittest** is reused by Enter (empty rawInput, usedPreviousPath=true). Confirmation 1 precedes installation recheck, atomic directory allocation, complete plan commitment and first process start. Proposed/actual output folders agree; no path race/limit is tested.

The folder **C:\revittest\Revit_Batch_2026.10.24.02.17.58** uses the fixed local start 24 October 02:17:58.123793 +05:00, corresponding to 23 October 21:17:58 UTC. Export is at 21:18:47 UTC; the date difference is expected. Preparation's revitStarted=false/resultDirectoryCreated=false describe its prelaunch snapshot; subsequent launcher/native events prove the later execution. The TXT records --probe-parallel-rules, not an independent capture of the initiating CMD process or its later exit status.

## Two pending callbacks and accepted native responses

All times below are **23 October 2026 UTC**. Each session has one Accepted ExternalEvent callback, one model and one action pair.

| Event | Session 1 / PID 15084 | Session 2 / PID 8852 |
| --- | --- | --- |
| OpenAndActivateDocument starts | 21:18:20.0306054 | 21:18:37.6832681 |
| ruleParallelDialogReady, sequence 14 | 21:18:27.5110545 | 21:18:44.9690625 |
| ruleParallelReleased, sequence 15 | 21:18:45.1459381 | 21:18:45.1807943 |
| dialogActionRequested, sequence 16 | 21:18:45.1481299 | 21:18:45.1831071 |
| dialogActionResult, sequence 17 | 21:18:45.1510094 | 21:18:45.1860625 |
| OpenAndActivateDocument returns | 21:18:45.1584846 | 21:18:45.1937662 |

The parent primary release event is at **21:18:45.1094775**, sequence 6, with releaseId **bf84cfc830f6498595934c981e2024f4**. Its payload matches the standalone release, including both indexed PID/start/arrivalSequence=14 tuples. Both arrivals precede release creation/parent intent, and each child's release precedes its own action. Canonical bytes reconstructed according to the committed typed JSON schema hash to **0D66C6535D5033E6CB97B51F9A901AE2CD44217BEB7AACF8EBE99774884684CE**, matching both child records. The TXT prettifies JSON, so this is canonical reconstruction, not a claim that the original release file's raw bytes were returned.

Both callbacks are pending together for **140.415 ms before the parent intent** and **176.876 ms before the first child records its release**. Their monotonic logged waits are **17,635/211 ms**, within 90 seconds. There is no awaitingUser, wait/release failure, failed observer or manual TaskDialogResult. These measurements show that holding the first native callback did not prevent the peer from reaching its callback in this run. They do not establish behavior for arbitrary holds, cancellation or unavailable peers.

Each request/result pair binds its own actionId, rule hash/ID, session/model/source/actual-user output, TaskDialogShowingEventArgs and code 1002, inside its own pending OpenAndActivateDocument interval. Both results report accepted=true/exception=null. Action IDs differ. Logged request-to-result intervals are **2.880/2.955 ms**, with results **35.053 ms apart**; this is coordinated handling of two pending callbacks, not coincident OverrideResult invocations or a general latency guarantee.

Each full native journal separately contains exactly one matching TaskDialog block and:

```text
Id : TaskDialog_Unresolved_References
1002 : Игнорировать и продолжить открытие проекта
TaskDialog API event result : 1002
```

There is no manual answer marker. These independent native markers corroborate both accepted responses beyond the application verdict. The first journal inserts resource lines during its diagnostic wait; they do not change the dialog/action identity.

## Both saved local models

| Session / PID | Source | Output filename | Recorded bytes | CreateNewLocal / Open / Save, ms |
| --- | --- | --- | --- | --- |
| 1 / 15084 | Test/Test_S2_R25 | Test_S2_R25_k.malikina.rvt | 51,929,088 | 1212 / 25127 / 1917 |
| 2 / 8852 | Test/AR/Test_S2_AR_R25 | Test_S2_AR_R25_k.malikina.rvt | 51,961,856 | 1155 / 7510 / 1926 |

Two output reservations and all six ordered API start/return pairs bind the correct session/model/source/path. Each process starts with zero main documents. afterOpen/afterSave show a workshared, not detached, unmodified, API-writable local with the matching original RSN central. Both user worksets in each model are closed, ownerless and noneditable. Final inventories contain exactly one retained main document per process and zero linked documents, with no missing successful model. Both rows are savedVerified, both sessions sequenceVerified and the independent parallelRules check passes with the shared releaseId.

Save intervals overlap by **1,881.970 ms**, **21:18:45.2164411–21:18:47.0984118 UTC**. Native Save Document phases have preceding stamps **21:18:47.092/21:18:47.137**, inside the respective logged Save intervals. The parent observes both processes alive after the second start and again at **21:18:47.1773508**, after both terminal results. Leaving these models and applications open is intended. Saving local files is not synchronization with original RSN models.

## Full journals and limits

| Session | Native journal | Full raw bytes | SHA-256 |
| --- | --- | --- | --- |
| 1 | journal.0219.txt | 384,623 | 7876064BEE1579A684F47C8CC23DF1FC9B12DBF267F9DBB23C3BD0087166B36F |
| 2 | journal.0220.txt | 387,120 | 1FCD60574D1398C0ABA841CE7ADF8A357A7AB8977303CFAE4BE4EA87BF407F12 |

All **771,743 raw journal bytes**, starting at offset zero, are recovered by strict Base64 and match declared sizes/hashes. Distinct journal paths match each ready record. CP1251 decoding recovers the local targets, server-relative SLOG centrals and full RSN CentralModelPath metadata. Each callback has one DialogBoxShowing registration/unregistration pair. No native Audit phase or loaded linked file appears, consistent with the recipe. Each journal again has 33 API_ERROR entries, including MethodAccessException and TypeLoadException explicitly attributed to Collaborate; own operations then succeed, so these entries do not identify a RevitBatch failure.

The bounded .23 native gate passes. No executable fix, rebuild, new package, add-in reinstall, test-suite/API rerun or repetition of this successful recipe is indicated. Keep the published binaries unchanged; this review updates documentation only. Requirements remain ТЗ v1.3.

RVT bytes/independent content/hashes, runtime API files, output-claim file bytes, subsequent reopen/defaults and actual post-exit CMD status are absent. Other warning families/repetitions, foreign/manual processes, post-queue dialogs, native logging/override rejection, timeout/cancellation/skip, same-file operator editing and other variant/content/default/path/closure/fault/load gates remain open. Visible simultaneous windows and full П13/П14 are not accepted. The earlier .17 slot-1 minimized observation remains incomplete. No additional owner run is requested by this review.

Ignored reproducible evidence: artifacts/field-15575a5e/audit.py, validation.json, extracted JSON/events and both raw/decoded journals. Raw diagnostics and private DLLs are not committed. Four unrelated primary preservation-guide/DOCX files are excluded and preserved.
