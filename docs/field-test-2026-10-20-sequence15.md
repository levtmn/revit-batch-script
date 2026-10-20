# .14 package runs the sequential command successfully; two-process gate remains open

Owner supplied `RevitBatch_Diagnostic_2d90239074cc49738bc06af33f657620.txt` (928,213 bytes, SHA-256 `7BC51E75DE61C000F8B94CABF8CB7AA36FD67196EEAF9376685F5DEAC48494A8`). Review compares embedded JSON/JSONL, the published .14 package inventory and strict decoded journal bytes. Recovered evidence and reproducible checks stay outside Git in `artifacts/field-2d902390/`.

## Scope discriminator

Both launcherStarting.command=`--probe-sequence` and run-plan.operation=`probe-sequence` identify the existing two-model queue. This maps to Probe-Two-Models.cmd/menu 7. Only session 1/PID 7808 is started and reported; there is no parallel-plan, session 2, parallel monitor or two-journal review. This is a successful native regression of the sequential path in the new .14 package, not evidence that Probe-Two-Processes.cmd ran or that its second launch failed. The required new command remains Probe-Two-Processes.cmd / --probe-parallel / menu 13.

## Native outcome

Clean executable commit 48f94157fbea7fb863e7b06e67bfa348aaca9815, Revit 2025.1/file version 25.1.0.44, Windows user g.oganesyan, API user grachya, Launcher 5780, Revit 7808. Build metadata equals the published package; all three reported runtime Launcher/Core module hashes and all four installed add-in/deps/Core/build-info hashes agree with its inventory. Installed API versions/hashes equal the exact compile references. PID/start time, bootstrap and ready agree; all 15/33/4 stream events are contiguous, correctly scoped and free of logWriteError.

The existing output root C:\revittest is accepted on Enter from preferences. REST serverProperties succeeds for revit/revit.vertikal.local/192.168.0.99; one Test/contents request finds both models. This is the existing bounded native precheck, not the full list command's negative/auth/deployment acceptance.

Two Accepted ExternalEvent callbacks process local/Audit=false/closed-user-workset models in order. All six CreateNewLocal/OpenAndActivateDocument/Save pairs return. Test_S1_R25_grachya.rvt is reported as 51,949,568 bytes (Save 1023 ms); Test_S2_R25_grachya.rvt is 51,929,088 bytes (Save 919 ms), under C:\revittest\Revit_Batch_2026.10.20.15.17.30. Both afterSave snapshots retain the correct RSN central and are workshared, not detached, unmodified and writable. Both user worksets are closed, ownerless and noneditable. The final document inventory still contains both locals, with no missing successful models. Checkpoint/results/completion agree: savedVerified for both, sequenceVerified for the session.

Test_S2 raises TaskDialog_Unresolved_References for two unavailable links. Events record action=manual; the raw CP1251 journal records answer 1002, «Игнорировать и продолжить открытие проекта». About 267.278 seconds elapse between awaitingUser and API return; opening resumes and Save succeeds. This pause does not establish a hang or require automatic dialog handling.

## Journal and limits

Strict Base64 reconstruction yields all 521,415 bytes at offset 0, SHA-256 `550BB012D3FC181ACCF874ED5E5C2EEF14405F3A7D882BD9FEAA6413EDEE9037`, matching the embedded file length and digest. This is the full journal snapshot at export while Revit remains alive, not its eventual post-exit contents. The bounded readable tail is separate. The journal contains 32 API_ERROR entries, including assembly-reference conflicts and Collaborate's MethodAccessException/ two TypeLoadException records. These are not RevitBatch save failures; their wider impact is not established and no other component is changed/disabled.

RVT bytes and an actual post-exit status sidecar were not returned. Reported file size/basic native state is not independent RVT hashing, content/geometry comparison or a captured exit-code result. No two-process overlap, sibling isolation, both-alive observation or Windows closure behavior can be accepted from this one-session job.

## Next owner action

No EXE change, rebuild, download or add-in reinstallation is indicated: installed hashes already match .14. Do not repeat the successful sequential/model/content/fault tests. From the same extracted package run Probe-Two-Processes.cmd once (menu alternative 13, not 7). It must print separate session-1 and session-2 PID lines. Accept the existing output root on Enter, confirm 1; if REST is unverified choose cancellation per the original protocol. Keep both newly launched Revit windows open through the report, ignore missing-link messages/open as-is, and return one TXT. Original instructions remain `ПРОВЕРКА два процесса.txt`.
