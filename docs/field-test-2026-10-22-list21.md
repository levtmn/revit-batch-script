# Diagnostic .19 native list-driven local execution review

## Verdict and identity

The bounded `Run-List-Local.cmd` happy path passes in run `e2a19203646c4de69d27df184faa3ef9`: fresh input/REST/confirmation drives three owned Revit processes with file-defined queues of **1/3/2** models. All six models are `savedVerified`; all three session outcomes are `sequenceVerified`, and the independent combined result is `passed=true`, Batch=true, Queued=true, Background=false. Slot 2 executes its third callback successfully. This closes the first native .19 handoff, without closing every mode or acceptance branch.

Returned archive `/home/jinger/RevitBatch_Diagnostic_e2a19203646c4de69d27df184faa3ef9.zip`: 538,379 bytes, SHA-256 `D5B2316B008C8EBD06BCAB4AE9D1BD62C4649411D1A7A18C56FF2F070266BC3B`. CRC passes and its only entry is the diagnostic TXT: 2,716,475 bytes, SHA-256 `6583EF7D5210B062AB2DA0E23F005CDE6CBC0AA72FDBAB2EBC3472BFF979D381`.

Launcher PID 3060; Windows 10.0.19045.6456; profile `d.zheltova.VERTIKAL`, Windows username `d.zheltova`, actual Revit username **`Желтова Дарья`**. This proves the Cyrillic/space username substitution on this profile, rather than a Windows-name fallback. The report alone does not establish that the hardware differs from an earlier workstation.

BuildId `0.1.0+f4176bf6a4ac.f4176bf6a4ac4c9af2c3659a694bdb65153537a4` and complete build-info equal the published .19 package. The unchanged ZIP hash is `5DF4C9773AF8FAD4EEBC73CCB835176BB92E688DB3FDB57DB01148B96A8B593A`. All five module hashes in build-info and all four installed add-in inventory hashes match independently hashed release entries. Bootstrap and ready record Revit 25.1.0.44 in each process. The API reference hashes agree with release metadata; runtime RevitAPI/RevitAPIUI bytes/hashes and a general environment inventory were not returned, so no independent runtime API rehash is claimed.

The six scoped streams contain **3/10/26/23/51/37** events (batch-launcher/parallel-monitor/run-preparation/session-1/2/3), **150 total**, each contiguous from 1, matching schema/run/build/source/session/PID, with monotonic timestamps/elapsed values and null logWriteError. Checkpoints, final results and the inline/stored combined checks agree. No native model failure appears in these streams.

## Input and launch

- One accepted UTF-8 snapshot: **348 bytes**, SHA-256 `5DAE65F3AA59C512BD1A3FA35A3C73C08850E2A57689793A3A57EE09991A7BB8`. OriginalBytesBase64 recovers the exact bytes, equal to the shipped and repository `examples/Revit_Batch_run-local.txt`. Physical lines [2]/[4,5,6]/[8,9] retain their group and source order. No production input is selected.
- The valid Windows/Revit.exe guard precedes input and is repeated before REST. Four paired anonymous/direct requests return HTTP 200: serverProperties and one contents listing each for Test, Test/AR and Test/AR/AR1. Every one of the six found rows matches its containing-folder Models name/size. No recursive listing, retry, bypass or Missing/Unverified branch is exercised.
- Fixed options remain local/Audit=false/OpenAllWorksets=false, automaticDialogActions=false. The output root `C:\revittest` is typed explicitly, usedPreviousPath=false; this run does **not** test Enter reuse on this profile. The previously verified preference gate is unaffected.
- Initial local time `2026-10-22T22:03:38.4011345+05:00` correctly supplies `C:\revittest\Revit_Batch_2026.10.22.22.03.38`. The proposed and allocated directories agree; no suffix race occurs. The stored plans retain all six short-path Windows-name estimates and frozen names; actual output names use the Revit username.
- Final confirmation 1 at 17:04:13.3350975 UTC precedes installation recheck/directory reservation and `batchPlanCommitted` at 17:04:13.3895118, before the first process start at 17:04:13.4123682. All three returned manifests match root/parallel plans and indexed source arrays; tokens are excluded. Individual manifest write timestamps are not returned. The source writes all manifests before that commitment event.
- `run-preparation.json` is the immutable prelaunch snapshot: outcome=launchConfirmed, diagnosticOnly=true, revitStarted=false, resultDirectoryCreated=false. These fields describe preparation, not a claim that the subsequent native job did not run. Actual process/API/result evidence establishes execution; no prepared-plan is imported or resumed.

## Native queues and saved documents

| Session / PID / journal | Sources in order, under RSN://revit/ | Callbacks | Completion UTC |
| --- | --- | --- | --- |
| 1 / 8836 / journal.0036.txt | Test/Test_S2_R25.rvt | 1 Accepted | 17:19:48.6163305 |
| 2 / 13636 / journal.0037.txt | Test/AR/Test_S2_AR_R25.rvt; Test/Test_S1_R25.rvt; Test/AR/Test_S1_AR_R25.rvt | 3 Accepted | 17:20:17.0832511 |
| 3 / 12108 / journal.0038.txt | Test/AR/AR1/Test_S2_AR1_R25.rvt; Test/AR/AR1/Test_S1_AR1_R25.rvt | 2 Accepted | 17:20:14.5501009 |

Each manifest/atomic session claim/PID/start time agrees with bootstrap, ready and monitor. Each group starts with no documents and remains confined to its own source array. Successive starts are 17.264 and 14.249 seconds apart, after the preceding ready marker and above the three-second minimum. Readiness takes 17.054/14.077/16.473 seconds. The two-PID intermediate marker correctly says allAlive=false for the required three-session set; allStarted and completed correctly identify all three alive. The completed observation follows the last session result.

Each model has a separate Accepted ExternalEvent, start, `batchOutputReserved`, options, three ordered native start/return pairs (`CreateNewLocal`, `OpenAndActivateDocument`, `Save`), after-save snapshot, file metadata and matching checkpoint/finish. There are **18 API pairs and six distinct output-reservation events**. Each reservation is between its model start and options/API, with the exact run/session/model/path/actual user; the queue's filename, reservation and write target agree. Output-claim files themselves are not embedded in this TXT, so their disk contents/exclusive-creation race are not independently reread here.

| Session/model | Output stem (all end in _Желтова Дарья.rvt) | Recorded RVT bytes | CreateNewLocal / Open / Save, ms |
| --- | --- | --- | --- |
| 1/1 | Test_S2_R25 | 51,929,088 | 900 / 915856 / 1032 |
| 2/1 | Test_S2_AR_R25 | 51,961,856 | 870 / 918034 / 1033 |
| 2/2 | Test_S1_R25 | 51,949,568 | 566 / 3558 / 1110 |
| 2/3 | Test_S1_AR_R25 | 51,949,568 | 529 / 3285 / 994 |
| 3/1 | Test_S2_AR1_R25 | 51,929,088 | 755 / 903722 / 1219 |
| 3/2 | Test_S1_AR1_R25 | 51,949,568 | 587 / 3698 / 1046 |

Every saved document is workshared/local, not detached/read-only/modified, with its exact original RSN central. Both user worksets are closed, ownerless and noneditable after saving. Final inventories contain exactly 1/3/2 main documents, zero linked documents and no missing successful model. AllSavesVerified/isComplete and retained open documents agree with each terminal result. This is API/basic save/file-metadata proof; RVT bytes, independent content hashes/geometry/parameters and later reopen are not returned or retested.

## Long pauses and journals

All three first models show the same manual `TaskDialog_Unresolved_References`: two links cannot be found/read. The full journals record **«Игнорировать и продолжить открытие проекта», result 1002** once per session. The recorded wait to the answer is **908.092 / 911.823 / 898.000 seconds**; the Open API returns milliseconds after each answer. Thus the roughly 15-minute pauses are evidenced dialog waits, not a failed save or the background recipe's ten-minute timer. Automatic responses remain disabled. This run does not demonstrate loaded-link behavior: the unavailable links were ignored and final linked-document counts are zero.

All raw Base64 journal snapshots decode completely at offset zero; recovered bytes and SHA-256 match their headers:

| Session | Raw bytes | SHA-256 |
| --- | --- | --- |
| 1 | 450,577 | 6EED82CC5CCD5321024A51716F9421B435DAF7734A7A59B5F554F41FAF606BFB |
| 2 | 592,464 | FCE554E860421FD2B405485DD7325FD654A9C60BF0DC55D597C1A10E6E2EE3A5 |
| 3 | 526,402 | C9E27B53EAC50B69769804BEFFC49B372832EF5BFDD3C260C7E807F68B4304DC |

They contain the corresponding installed RevitBatch module and all actual output paths. Recurrent journal noise remains: 33/35/34 API_ERROR entries, one Collaborate MethodAccessException each and 1/3/2 A360ExternalResources TypeLoadExceptions. These entries identify Autodesk/other installed components; the model opens/saves return successfully afterward. They do not supply evidence of a RevitBatch exception or a reason to modify unrelated add-ins. No general guarantee about those components is implied.

The boot log identifies the matching launcher and Windows build, but no post-exit sidecar/console ExitCode is returned. Resource sampling is absent by design (Background=false/Resources=[]); no memory/load or minimized-window gate is closed.

## Decision and next boundary

Keep .19 binaries and the existing installation. No executable fix, new ZIP, rebuild, API/unit rerun or repetition of the successful recipe is indicated by this evidence-only review. Requirements remain ТЗ v1.3. Record the native list-to-local happy path and actual Cyrillic/space username composition as passed.

The next implementation increment can connect the existing mode/Audit/workset choices to list execution, including detached output planning and mode-aware verification, before warning automation. The .19 command must retain its explicit fixed options. Full variant UI, Windows cancellation/closure/unsaved/fault cases, duplicate output/runtime alias/path/race behavior, loaded links/defaults, warning rules, resource/load acceptance, the .17 slot-1 minimized observation and full П01–П19 remain open. One 1/3/2 run does not prove every possible group length or those branches. No new code is included in this review.

Reproducible ignored audit: `artifacts/field-e2a19203/audit.py`, `validation.json`, decoded raw/text journals and extracted JSON/events. Four unrelated preservation-guide/DOCX hashes remain unchanged and excluded. Raw diagnostic and journal files are not committed.
