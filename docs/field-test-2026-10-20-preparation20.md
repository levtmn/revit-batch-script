# Diagnostic .18 Windows integrated preparation review

## Identity and integrity

Returned `/home/jinger/RevitBatch_Diagnostic_bf90770564a54122a08bc649a22fffd9.txt`: 56,404 bytes, SHA-256 `D7060DFB41583AC0E261EB01374FD810F0EF99BE8988DE9DA8DAA96241AC3286`. Run `bf90770564a54122a08bc649a22fffd9`, Launcher PID 10060, profile `g.oganesyan.VERTIKAL`, Windows 10.0.19045.6456. The local start is 21 October 2026 02:28:14.3392293 +05:00, corresponding to 20 October 21:28:14 UTC. The candidate folder correctly uses that initial local date/time. Completion is 21:28:28.0350791 UTC, approximately 13.696 seconds after entry; export follows at 21:28:28.0706556. No date defect is indicated.

BuildId `0.1.0+ec569fb99073.ec569fb990735cde07454abf6d5b1cd7b47de908` and complete build-info equal the .18 package metadata. All five recorded own-module hashes match actual local release ZIP entries, including identical root/add-in Core; both API reference versions/hashes agree. The .18 ZIP hash is independently unchanged. This is returned metadata consistency, not an independent runtime rehash of workstation binaries: no environment/module inventory was requested by this preparation-only command.

All 27 events form one contiguous 1–27 stream with matching schema/build/run/source/PID/sessionIndex=0, nondecreasing UTC/elapsed values and null logWriteError. Input, REST rows, candidate, state, confirmed plan, terminal event and human summary agree. Boot log identifies the matching executable and Windows version. No actual post-exit code/sidecar or pasted console was returned, so ExitCode 0 and console rendering are not independently observed.

## Observed preparation

- Windows/Revit.exe guard records `C:\Program Files\Autodesk\Revit 2025\Revit.exe`, file version 25.1.0.44, valid=true, before input. The second guard follows settings reread before any REST request. No guard exception appears.
- One UTF-8 input attempt, 351 bytes, SHA-256 `972ED0015A6615C758F5234A75E3682DB78969CB6A11969666426A7A595BFB6C`. OriginalBytesBase64 recovers the full byte stream from the single TXT. It equals the repository, exact executable commit and shipped fixture, not merely the listed normalized paths. Three groups contain 2/2/2 models at physical lines [2,3]/[5,6]/[8,9]. No parser issues; production inputs are not selected.
- One REST attempt, current settings with no read error. Anonymous/direct HTTP at `http://revit/RevitServerAdminRESTService2025/AdminRESTService.svc`, proxy disabled and no credential hosts. Exactly four paired requests with distinct operation IDs return HTTP 200: serverProperties, Test/contents, Test%7CAR/contents, Test%7CAR%7CAR1/contents. Elapsed fields are 35/32/24/16 ms. Each containing folder is read once; no extra root/ancestor/recursive traversal occurs. Folder children in returned listings do not cause an unsolicited descent.
- Every source matches a Models entry in its containing-folder response, including name and ModelSize. All six rows are found with null reasons: Test_S1/Test_S2 54,826,794/54,802,551 bytes; AR Test_S1_AR/Test_S2_AR 54,826,780/54,848,698; AR1 Test_S1_AR1/Test_S2_AR1 54,831,596/54,802,687. These are REST metadata sizes, not returned RVT bytes/content hashes. There are no Missing/Unverified rows or REST retry/skip/cancel choices in this run.
- Options follow REST acceptance: local/Audit=false/OpenAllWorksets=false (the «Редактируемые» loading choice). This stores intended options, without executing Audit/workset operations or acquiring a Revit username.
- The remembered root is loaded from preferences and accepted by empty raw input: `C:\revittest`, usedPreviousPath=true. The current implementation rechecks existence/writeability/path estimates before accepting it. No root/preference read/write failure appears. The preferences file and probe-file deletion were not returned as independent filesystem evidence.
- One valid candidate, no path issues, six distinct concrete estimated filenames with the Windows suffix `_g.oganesyan.rvt`. No collision suffix is needed. Display uses `<пользователь Revit>` consistently; the actual Revit username remains unknown in this command. Session count 3 is below threshold 4; no warning is expected. Limits remain maxResultPathLength=250 and backup-directory cap 247.

| Source physical lines | Estimated RVT length | Backup directory length | Estimated backup child path length |
| --- | --- | --- | --- |
| 2, 3 | 72 | 75 | 108 |
| 5, 6 | 75 | 78 | 111 |
| 8, 9 | 76 | 79 | 112 |

All lengths were recomputed independently from the six paths, including the 32-character child allowance. These are valid short-path estimates, not measurement of real Revit backup/path limits.

Candidate directory: `C:\revittest\Revit_Batch_2026.10.21.02.28.14`. The summary retains all source/group/line order and the exact «Наличие моделей на сервере: проверено» outcome. Confirmation choice 1 precedes prepared-plan.confirmedUtc, which precedes runPreparationCompleted. Outcome=prepared, diagnosticOnly=true, executable=false. The state, path attempt, candidate event and prepared plan agree structurally; server rows also agree across each model event, REST attempt, acceptedCheck, prepared plan and completion.

## Scope and decision

The bounded Windows integrated-preparation happy path passes: target guard, exact file snapshot, REST availability, options, Enter reuse, short-path planning, diagnostic confirmation and durable TXT. No executable correction, new ZIP, add-in update or repeated successful test is warranted. No app code or test/API build is needed for this evidence-only review. Requirements remain ТЗ v1.3.

This command declares revitStarted=false/resultDirectoryCreated=false and contains no process-start/bootstrap/ready/API events, session PID/result or bound journal. Generic «Файл отсутствует» sections and the no-own-journal notice are expected. This is consistent with its source, which has no native launch/result-folder creator; it is not an inventory proving that no unrelated Revit exists or no directory was independently created on the workstation.

The file does not close cancellation/EOF/refusal, malformed/Missing/Unverified/mixed-host/retry/settings repair, long paths/collisions/threshold, wrong-version rejection, quoted/Cyrillic drag/drop or cmd.exe versus Windows Terminal coverage on Windows. Local tests already cover many branches, but this one successful run is not native branch coverage or full Stage 3/П05 acceptance. Actual «Начать обработку?», atomic folder reservation/replanning, final Revit username/collision checks and arbitrary list-to-native queues remain future integration. Remaining native variants/loaded links/defaults/warning/closure/fault/load/П01–П19 and the .17 slot-1 minimized boundary stay separate.

Next implementation target is to connect the accepted file-derived plan to the already verified owned-process/sequential queue machinery, beginning with the verified local/no-Audit/closed-workset recipe. This requires durable run/session manifests before first start, final launch confirmation, safe directory allocation, global runtime names/path/never-overwrite checks and arbitrary ordered queue lengths; diagnostic plan files must not be treated as resumable executable jobs. No new implementation is included in this review.

Reproducible ignored audit: `artifacts/field-bf907705/audit.py`, `validation.json`, extracted JSON/events and `recovered-list.txt`. Four unrelated preservation-guide/DOCX files remain unchanged and excluded.
