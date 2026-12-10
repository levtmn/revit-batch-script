# Diagnostic .13 Windows output-plan review

## Identity and integrity

Returned `/home/jinger/RevitBatch_Diagnostic_73e5ff1e7bf94728a07bc1560dc73de4.txt`: 24,376 bytes, SHA-256 `A32CB495AABAA853378AFF86AAEEB83853D58FA45BB4B49570B2AC504AA995DE`. Run `73e5ff1e7bf94728a07bc1560dc73de4`, Launcher PID 7136, profile `g.oganesyan.VERTIKAL`, Windows 10.0.19045.6456. Local start is 20 October 2026 02:50:36.3452526 +05:00, corresponding to 19 October 21:50:36 UTC. The folder keeps that initial timestamp even though input/retry continues until 02:51:26. No clock or date defect is indicated.

BuildId `0.1.0+46b98bba1a1b.46b98bba1a1b3a2002f6f4a439cf62b52025138b` and complete returned build-info equal the .13 package metadata. All five reported own-module hashes were compared with actual local package files; API reference hashes/versions also agree through build-info equality. Runtime module files/hashes and raw workstation input snapshots were not returned. This is metadata consistency, not an independent rehash of workstation binaries.

All nine events form one contiguous stream (1–9), same schema/build/run/source/PID/sessionIndex=0, monotonic UTC/elapsed times and null logWriteError. Parsed input, candidate, attempt JSON, final plan, terminal event and human summary agree. Boot log is included. The pasted console reports ExitCode 0, providing owner-returned wrapper evidence; the TXT itself predates the exit sidecar and does not contain an independently inspected post-exit status file.

## Observed behavior

- Default fixture is UTF-8, 298 bytes, reported SHA-256 `08AA73D0001EF9C26BEFAF5E936CF6740B8F344C1C87ED1B0EECA9AA9CEAC94D`, matching repository/package bytes. One accepted input, two groups of two models, original lines [2,3]/[5,6], no issues. The fixture is offline-only; these path names are not evidence of server model availability.
- User selected local/Audit=true/all worksets rather than the handoff's 1/1/1. These are valid preview choices and are stored consistently; they do not demonstrate an Audit or actual workset opening in Revit. No repetition with 1/1/1 is required.
- First root `C:\revittest` is rejected with reason directoryMissing / DirectoryNotFoundException. That branch intentionally covers absent or inaccessible directories. The same path is available on the second entry, after a roughly 15-second interval, and passes writability/plan validation. This is normal recovery, not a fatal calculation error; how the directory became available is not recorded.
- There is one calculated candidate (the missing-root attempt stops before calculation), valid=true/issues=[], then outputFolderAccepted and planPreviewCompleted/outcome=previewed. No preference error is recorded. usedPreviousPath=false; this run does not demonstrate Enter reuse or independently return preferences.json. No extra run is requested just for those previously covered mechanisms.
- Output root is `C:\revittest`; prospective directory is `Revit_Batch_2026.10.20.02.50.36`. The planned Windows username is `g.oganesyan`, which need not equal the profile-directory name. No Revit username is obtained.
- Both model pairs retain their source/physical/group order. Each pair gets suffixes empty/_02. Display names use `<пользователь Revit>`; estimates use `g.oganesyan`. Four concrete estimated names are distinct case-insensitively.

| Original lines | RVT path length | Backup directory length | Estimated backup child path length |
| --- | --- | --- | --- |
| 2, 5 | 72 | 75 | 108 |
| 3, 6 | 75 | 78 | 111 |

Lengths were recomputed independently from the returned paths; child-name allowance is 32. All fit maxResultPathLength=250 and the candidate directory bound 247. This tests valid short paths, not rejection at the effective Revit limit or real backup creation. Session count 2 is below threshold 4, so no warning is expected.

run-plan.json and completion explicitly declare no REST check/Revit launch/result-directory creation. No REST/native-start events, Revit PID/result or bound journal appear, as expected. The evidence does not enumerate the workstation's filesystem or other independently running Revit processes. This command's source and evidence remain a preview; nothing opens/saves the four listed models.

## Decision and next step

The bounded Windows preview gate passes, including local options, default input, global suffixes, short-path estimates, missing-root recovery, fixed local timestamp and durable summary/TXT. No executable correction, new ZIP, add-in installation or repeated successful test is indicated. Requirements remain ТЗ v1.3. No tests/API rebuild were needed for this evidence-only review.

Next implementation target is the dedicated two-process Stage 1 proof: one known test model per new Revit process, separate session/PID/manifest/log ownership and a combined diagnostic TXT. It must stay a bounded probe before general parallel launching. Remaining native defaults/background/linked gates, real REST negative/deployment variants, actual username/collision/backup/path limits, naming occupation/races, confirmation/atomic folder creation/full session wiring, warning automation and П01–П19 remain open. Native behavior is not proved by storing Audit/workset flags here.

Local ignored audit: `artifacts/field-73e5ff1e/validation.json`, extracted events and preview-plan JSON. Existing unrelated preservation-guide/DOCX changes are excluded.
