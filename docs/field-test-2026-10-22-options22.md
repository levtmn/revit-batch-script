# Diagnostic .20 native selectable-options review

## Verdict and integrity

Run `8844ae7c859d40c195b28efda1b17972` passes the first native `Run-List.cmd` handoff: one group/two Test_S1/Test_S2 models, **detach/Audit=true/all user worksets open**. Both results are savedVerified, the queue is sequenceVerified and the combined Batch=true/BatchOptions=true check passes. This proves the selected branch, not every combination or full П01–П19.

Returned archive `/home/jinger/RevitBatch_Diagnostic_8844ae7c859d40c195b28efda1b17972.zip`: 198,229 bytes, SHA-256 `E1E1832609AA667B710A56FFFDEE041A60050EAC0245E43B78388F7CFA3E485D`. CRC passes; the sole TXT is 988,015 bytes, SHA-256 `06474DEF7D3AFD47F20A15578BF4F504A00BFF9EFDC3D1418CDD3760D4E2B162`.

BuildId `0.1.0+635d7f56ae8c.635d7f56ae8c2c86d5cc2e41e37c4749a73deddd` and complete build-info equal the published .20 ZIP. Its independent local SHA-256 remains `5026412BB3D6963A3F544111D67E9A00E95581F7BAF22EA406D0CCE0E94B727C`. All five own-module metadata hashes and all four recorded installed add-in hashes match independently hashed release entries. Bootstrap/ready record Revit 25.1.0.44, PID 5160, exact process start and own installed module path. API reference metadata matches; runtime RevitAPI/RevitAPIUI bytes/hashes are not returned.

Launcher PID 17168, profile `d.zheltova.VERTIKAL`, actual Revit user `Желтова Дарья`, Windows 10.0.19045.6456. Initial local time **23 October 01:30:48.008139 +05:00** correctly corresponds to **22 October 20:30:48 UTC**; the result folder uses the local date. The date difference is expected, not a naming defect. Folder: `C:\revittest\Revit_Batch_2026.10.23.01.30.48`.

All **68 events**, in streams **3/5/19/41** (batch-launcher/parallel-monitor/run-preparation/session-1), are contiguous from 1 with matching schema/run/build/source/session/PID, nondecreasing UTC/elapsed values and null logWriteError. Inline/stored check, manifest/claim/PID, checkpoint, terminal result and final documents agree. Tokens are excluded. No executable exception or failed model is recorded in these streams.

## Preparation and binding

- One UTF-8 snapshot, **190 bytes**, SHA-256 `B7D02CA90494AE5F5214668A5F1F3719EE5D637CBC680DF536A14A2D55A653FE`. OriginalBytesBase64 recovers the complete input, equal to the repository and shipped `examples/Revit_Batch_run-options.txt`: one group at physical lines 2/3, Test_S1 then Test_S2. No production model is scheduled.
- Exact-build/Windows guard precedes input and is repeated before REST. Two paired anonymous/direct HTTP-200 requests read serverProperties and Test/contents once. Both found rows match Models entries and ModelSize. No recursive traversal, retry, bypass or missing-model branch is exercised.
- Preparation, rebased output plan, manifest and both native options events agree on detach/Audit/all-open. BatchOptions=true derives the distinct batch-options operation. The two concrete filenames have no username/collision suffix and match the globally planned names.
- Preferences provide `C:\revittest`; rawInput=""/usedPreviousPath=true confirms Enter reuse on this profile. One accepted candidate has no path issues (RVT/backup-directory/backup-child estimates 72/75/108). This is short-path evidence, not a native maximum-path test.
- Confirmation 1 at 20:31:10.5997589 precedes batchLaunchConfirmed, installation recheck, allocation, plan commitment at 20:31:10.6452689 and process start at 20:31:10.6653558. Proposed/actual folders agree; no allocation race occurs. Stored root/parallel plan and indexed manifest bind exact build/run/root/operation/source/options. The preparation file remains the immutable launchConfirmed snapshot, not a resumable job.

## Two successful independent-central saves

The new process starts with zero main documents. Two Accepted ExternalEvents execute one model each; the second callback follows the first finish. Each has its own output-reservation event before options/API, matching the frozen queue filename, run/session/model/actual user and target. Output-claim files themselves are not embedded in this TXT, so their disk contents/exclusive-create behavior are not independently reread.

| Model | Output filename | Recorded bytes | Open / SaveAs / RelinquishOwnership, ms |
| --- | --- | --- | --- |
| Test_S1_R25 | Test_S1_R25_отсоединено.rvt | 51,949,568 | 10577 / 13280 / 217 |
| Test_S2_R25 | Test_S2_R25_отсоединено.rvt | 51,924,992 | 16100 / 12927 / 252 |

All **six API start/return pairs** are ordered and bound to their model/target: two OpenAndActivateDocument, two SaveAs, two RelinquishOwnership. There is no CreateNewLocal or Document.Save pair. Both saveAsOptions events record SaveAsCentral=true, OverwriteExistingFile=false, DetachAndPreserveWorksets and OpenWorksetsDefault=AllWorksets.

For each model, afterOpen shows workshared/detached/modified/writable, relative filename and no central path. Both user worksets (Рабочий набор 1, Общие уровни и сетки) are open and owned/editable by the actual user. After SaveAs, PathName and centralPath equal the new local result, IsDetached=false/IsModified=false/IsReadOnly=false, with owners still present. Guarded ownership release then returns in 217/252 ms; afterRelinquish retains open worksets but reports empty owners and IsEditable=false. Document state remains saved/writable/workshared at the new independent central. Verification and the model finish follow that snapshot. This is the actual ownership transition, not just a planned flag.

The final inventory retains exactly **two main documents and one linked document**, with no missing successful result. Both main documents are unmodified/writable/workshared, no longer detached, and have their own local central paths. The session result follows sequenceCompleted at 20:32:20.2380736; the terminal result is 20:32:20.2406734. Monitor observes PID 5160 alive at start and after the result (20:32:20.2657298), then reports parallelVerified. `ProcessOverlapObserved=true` refers here to the generic allStarted observation of this **single** process; it is not evidence of multiple simultaneous Revit processes. Prior .19 supplies the separate native parallel proof.

## Native Audit, links and full journal

The complete 556,117-byte journal.0040.txt is recovered at offset zero. SHA-256 `A8EC3B0CB3BDFA5205D8B70C5AB8D506796EDCA831A019DE5AD54773B8D56978` agrees with the raw Base64 header and declared source size. It contains both output paths, own-central SLOG entries and File-Based Central metadata.

Two native `BEGIN/END Dump Content Doc Tree (audit)` phases occur at approximately **20:31:34.548** and **20:32:00.492 UTC**, inside the corresponding first/second OpenAndActivateDocument intervals. Combined with the exact installed code and audit=true in both API-option events, this corroborates execution of the audited-opening branch beyond the preparation selection alone. The prior .19/no-Audit journals have no such markers. This is bounded phase/option evidence, not a per-element repair/content report or full П09 matrix.

Ordinary loading also opens **RSN://revit/Test/AR/Test_S1_AR_R25.rvt**: the native journal records `Load linked file` and final API inventory counts one linked document. It is not a third queue entry. Two main documents remain correctly separated from linked documents. This is positive evidence of normal link loading in this all-open branch; no comprehensive link inventory, copy/path-rewrite comparison or loaded-link acceptance is claimed. The journal also contains unrelated cached/reference lookups of other RSN paths; they do not add production sources to the queue.

Test_S2 shows one manual TaskDialog_Unresolved_References for two unavailable links. Journal answer **1002, «Игнорировать и продолжить открытие проекта»**, at 20:32:07.026 UTC, precedes the API return by milliseconds. The recorded wait is **5.369 seconds**. Automatic dialog actions remain disabled. No ten-minute timer/minimization recipe is involved.

Recurrent external-component noise remains: 34 API_ERROR entries, one Collaborate MethodAccessException and two A360ExternalResources TypeLoadExceptions. Subsequent own native calls succeed; those entries do not establish a RevitBatch failure or justify modifying unrelated installations. The boot identifies the matching launcher and Windows build, but no actual post-exit CMD sidecar/console code is returned. No resource sampling is requested by this command.

## Decision and next scope

Keep .20 binaries and the current installation. No executable fix, new ZIP, rebuild, test/API rerun or repetition of this successful recipe is indicated. The selected list-driven detach/Audit/all-open two-model branch, both ownership releases, Enter root reuse and one ordinary loaded link are now field-observed. Requirements remain ТЗ v1.3.

RVT bytes/independent hashes/content/geometry and later reopen/default behavior are absent and are not retested. Remaining native choices, global-name/path races, Windows closure/unsaved/fault cases, full linked-model behavior, .17 slot-1 minimized observation, resource/load and П01–П19 remain separate gates. Neither all eight choices nor the entire application is accepted by one run.

The next planned increment can begin the data-file dialog rules with the already observed TaskDialog_Unresolved_References/1002 in the owned active session. Other identifiers/actions must remain manual until evidenced; unrelated/sibling processes and post-queue user work must remain untouched. No dialog automation or other executable change is included in this review.

Ignored reproducible evidence: artifacts/field-8844ae7c/audit.py, validation.json, extracted JSON/events and full raw/decoded journal. Raw diagnostics/journals are not committed. Four unrelated preservation-guide/DOCX hashes remain unchanged and excluded.
