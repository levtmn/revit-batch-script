# .16 three-process/two-model native queues verified

Owner returned RevitBatch_Diagnostic_d3a0a09e8a1e48ebbced0caa8472ff26.zip (565,960 bytes, SHA-256 `3624FAF6F2182BA0F2DF14FAF6212F5A17B8AEBCD2BFE0475680BE1461A0AEC5`). ZIP CRC passes; the only entry is its diagnostic TXT (2,774,597 bytes, SHA-256 `6F96128FFD48C0E21E0AF8AB7B36401A3C2FC371D9EA898C376B12C0A25F0EF6`). Extracted sections/raw journal bytes and the reproducible audit are outside Git in artifacts/field-d3a0a09e/. RVT bytes and post-exit status are absent.

## Bound native result

The bounded .16 recipe passes: three dedicated Revit 2025.1/file build 25.1.0.44 processes, two fixed locals each, Audit=false and closed user worksets. Executable commit ab7ac84ba0f4740e4eece8c3d32927e8cd75a15b; Windows g.oganesyan on COD, API user grachya, Launcher PID 7460. PIDs 12692/15884/16080 own sessions 1/2/3. Sources are Test_S2 → Test_S1; Test/AR/Test_S1_AR → Test_S2_AR; Test/AR/AR1/Test_S1_AR1 → Test_S2_AR1 on RSN://revit.

Root/parallel plans, exact source arrays/operation/index/build, redacted manifests, exclusive claims, PID/start times, bootstrap/ready, three scoped checkpoints and results agree. Raw tokens are excluded, so their bytes/inequality cannot be independently rechecked from TXT. All 24 preflight / 11 monitor / 35+35+35 native events (140 total) are contiguous and correctly scoped without logWriteError. Inline review equals stored parallel-check.json, passed=true/sessionCount=3; individual checks pass without issues. Reported Launcher/Core and installed add-in/deps/Core/build-info hashes match the clean published .16 inventory; installed API versions/hashes equal the private 25.1.0.44 compile references.

Enter reuses C:\revittest. All three alias serverProperties and three exact containing-folder listings return HTTP 200. Test, Test/AR and Test/AR/AR1 are each listed once; all six source-checked rows are found. AR1 existence, native opening and saving now have field evidence. This is not broader REST negative/auth/deployment acceptance or a recursive scan.

## Models, state and lifetimes

All six records are savedVerified; each complete/allSavesVerified checkpoint contains its own two ordered rows and agrees with sequenceVerified/result/events. Each queue has two Accepted callbacks, with the second after model one's result. All eighteen ordered CreateNewLocal/OpenAndActivateDocument/Save start/return pairs match model/source/output. Per-model timestamps, afterSave snapshots, file-size evidence, checkpoint rows and final native inventory agree.

Results are under C:\revittest\Revit_Batch_2026.10.20.18.53.38 with _grachya.rvt suffixes:

| Session/model | Source filename | Reported RVT bytes | CreateNewLocal / Open / Save, ms |
| --- | --- | --- | --- |
| 1/1 | Test_S2_R25.rvt | 51,929,088 | 884 / 8,387 / 979 |
| 1/2 | Test_S1_R25.rvt | 51,949,568 | 519 / 3,429 / 1,212 |
| 2/1 | Test_S1_AR_R25.rvt | 51,949,568 | 923 / 6,083 / 1,124 |
| 2/2 | Test_S2_AR_R25.rvt | 51,961,856 | 660 / 6,657 / 1,059 |
| 3/1 | Test_S1_AR1_R25.rvt | 51,949,568 | 1,022 / 5,970 / 1,061 |
| 3/2 | Test_S2_AR1_R25.rvt | 51,929,088 | 566 / 5,761 / 932 |

Each starts with zero main documents and ends with exactly its own two workshared, non-detached, writable/unmodified documents, with correct original RSN centrals and zero linked documents reported. Both user worksets in every afterSave snapshot are closed, ownerless and noneditable. All six documents remain open. RVT bytes were not returned; reported sizes and native state do not independently prove file content/hash or geometry/parameters.

Start gaps are 15.259 and 15.339 seconds; each next process follows the preceding ready. Ready latencies are 15.193/15.193/15.380 seconds. At secondStarted, allAlive=false with only two PIDs is expected because the third slot has not started. At thirdStarted (13:54:17.6302212 UTC), allAlive=true/sessionCount=3 binds [12692,15884,16080]. The completed observation at 13:54:50.3071547 UTC has the same full live PID array and follows all three native results. Neither timeout nor launcher closure occurs in this run.

## Manual dialog independence and API overlap

Six cross-process wall-clock API interval intersections exist, between sessions 1/2 and 2/3. They include Open/CreateNewLocal, Save/CreateNewLocal, Save/Open and Open/Open; this is evidence of active queues, not measured internal server parallelism or simultaneous CreateNewLocal across processes. All three model queues do not execute APIs at the same instant: session 1 finishes before session 3 reaches ready. The required three process lifetimes nevertheless overlap and all remain alive after results.

There is one manual TaskDialog_Unresolved_References in each process (session/model 1/1, 2/2, 3/2). Each raw journal records «Игнорировать и продолжить открытие проекта», result 1002. Journal answer timestamps use the run's +05:00 local offset; observed waits from awaitingUser to recorded answer are 2.118/3.280/2.506 seconds (API return occurs shortly afterward).

The session-2 dialog is open from 13:54:31.4422995 UTC until the journal answer at 13:54:34.722 UTC. Inside that window, session 3 starts and returns CreateNewLocal for its first AR1 model, 13:54:33.0317655–13:54:34.0541513 UTC (1,022 ms), then starts OpenAndActivateDocument at 13:54:34.0570674. This confirms the narrow native observation that a sibling's manual dialog does not prevent another owned process from progressing with model work. No peer model finishes before that answer; completion is not required to establish this specific API progress. This is not full П14: rule removal/addition, automatic answers, simultaneous dialogs, unrelated-user-session isolation and broader variants remain untested.

## Raw journals and remaining boundaries

| Session | Journal | Full snapshot bytes / offset | SHA-256 |
| --- | --- | --- | --- |
| 1 | journal.0347.txt | 541,836 / 0 | E1906A738AC54923F443A6EC2FB186E3B2ED741D9FDB54174657293E529EDC84 |
| 2 | journal.0348.txt | 538,262 / 0 | BBF52FDE577A5CDF7BFD8D50D0E7AD2A7682705F0D97C8B9BEEDEAACC0F33655 |
| 3 | journal.0349.txt | 526,994 / 0 | 6F2C86C56D4E568F89AC3F804BE7E5A6E21CAE12944D8378101CBA5EA2326502 |

Strict Base64 decode, declared snapshot sizes/zero offsets and all SHA-256 hashes match. All expected output paths also appear in the appropriate native journal. These are full snapshots taken while Revit remains running, not eventual post-exit journals. Each has 32 API_ERROR entries, including one Collaborate MethodAccessException, two TypeLoadException entries and reference-version conflicts. They coexist with the six successful saves and do not establish a RevitBatch model/save failure. No other add-in/component is changed or certified healthy. Boot log is included; no later actual exit sidecar is returned.

No executable correction, rebuild, reinstall or repeat of .16/earlier passed recipes is indicated. The next planned development is the separate 10-minute background/scheduler exercise with durable progress and resource measurements. Sustained/minimized operation, Windows Ctrl+C/console-close survival, peak resources/licensing/cache/contention, loaded links, stored defaults, warning rules, general list-to-REST-to-session integration and full П01–П19 remain open. The current short run is not background or load acceptance.
