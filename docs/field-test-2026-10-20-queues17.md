# .15 two-process/two-model native queues verified

Owner returned `RevitBatch_Diagnostic_c5036717c3e24676b2cf176f6686d64a.zip` (378,838 bytes, SHA-256 `DEBA696CB7402681F846DE19EF731517A8AFC595F78E276B77FEF47082F251DB`). ZIP CRC passes; its sole entry is `RevitBatch_Diagnostic_c5036717c3e24676b2cf176f6686d64a.txt` (1,849,765 bytes, SHA-256 `80758A59C8259695D4D403299B7DC3F95CEEB2E52B7FBE14678D2D3BF841BD1C`). No RVT, extra raw file or post-exit status is present. Extracted JSON/JSONL/journal bytes and the reproducible audit stay outside Git in `artifacts/field-c5036717/`.

## Bound native result

This passes the bounded .15 recipe, local/Audit=false/closed user worksets, two sequential models in each of two dedicated Revit processes. Executable commit 543ff085c5b279a692c585f665124ec61aedb440, Revit 2025.1/file version 25.1.0.44, Windows g.oganesyan, API user grachya, Launcher 6044. Session 1/PID 16648 opens Test_S2 then Test_S1; session 2/PID 10024 opens AR Test_S1_AR then Test_S2_AR, each from its exact planned RSN source.

Both manifests, exclusive-claim records, PID/start-time records, bootstrap/ready, checkpoint RunId/SessionIndex, source/name order and terminal results agree. Tokens are correctly excluded, so their raw inequality cannot be independently rechecked from TXT. All 20 preflight / 8 monitor / 35 session-1 / 35 session-2 events (98 total) are contiguous and scoped without logWriteError. Build-info equals the published .15 package; three reported Launcher/Core module hashes and all four installed add-in/deps/Core/build-info hashes match its inventory. Installed API versions/hashes equal the exact compile references.

Enter reuses C:\revittest. Three alias serverProperties calls return 200, followed by one Test/contents and one Test%7CAR/contents, both 200. The latter response uses a backslash-separated Path; its model names and the four found records confirm the exact containing-folder check and AR sources. No descendant folders are traversed. This is not full REST negative/auth/deployment acceptance.

## Models and callbacks

All four models produce savedVerified. Each queue's indexed checkpoint contains exactly two correct rows, complete/allSavesVerified=true; its result is sequenceVerified. Each process receives two Accepted raises, with the second after model one's result and before model two. All twelve ordered CreateNewLocal/OpenAndActivateDocument/Save start/return pairs agree with expected source/output/model index. Results, event rows, timestamps, final documents and both computed checks agree.

Results are under C:\revittest\Revit_Batch_2026.10.20.16.34.50, with _grachya.rvt suffixes:

| Session/model | Source filename | Reported RVT bytes | CreateNewLocal / Open / Save, ms |
| --- | --- | --- | --- |
| 1/1 | Test_S2_R25.rvt | 51,929,088 | 776 / 9,072 / 983 |
| 1/2 | Test_S1_R25.rvt | 51,949,568 | 556 / 5,110 / 993 |
| 2/1 | Test_S1_AR_R25.rvt | 51,949,568 | 912 / 6,062 / 1,037 |
| 2/2 | Test_S2_AR_R25.rvt | 51,961,856 | 660 / 8,071 / 928 |

AfterSave snapshots and each final two-document inventory are workshared, not detached, writable/unmodified and bound to their own original RSN central. Both user worksets are closed, ownerless and noneditable in each model snapshot. Each process starts with zero main documents, ends with exactly two expected main documents and reports zero linked documents. All four remain open; document enumeration order need not equal queue order.

First process starts at 11:34:58.9138013 UTC, second at 11:35:14.5966611: gap 15.683 s, after first ready. Ready latencies are 15.431/15.163 s. Both-alive observations at 11:35:14.6136726 and 11:35:49.2789977 bind [16648,10024]; the latter follows both native result timestamps. Both processes remain alive at completion.

## Overlap and dialogs

Unlike the .14 job, wall-clock model API intervals overlap across processes: session-1 model-2 Open overlaps session-2 model-1 CreateNewLocal (0.913 s), then its Open (1.223 s); session-1 Save also overlaps that Open (0.993 s). Neither overlap is inside the recorded missing-link waits. This evidences concurrently active queues/pending API calls; it does not measure internal server work, simultaneous CreateNewLocal, peak load or contention rates. No error or contention is recorded for these twelve successful calls.

Two missing-link dialogs record action=manual: session-1 model-1 Test_S2 waits approximately 2.819 s; session-2 model-2 Test_S2_AR waits 4.774 s. Each raw journal records manual result 1002, «Игнорировать и продолжить открытие проекта», followed by normal API return/save. During the first pause the second process has not reached model callbacks; during the second the first queue has finished. Therefore progress of another active model queue while a sibling dialog remains open is still not evidenced. Do not turn overlapping calls elsewhere into acceptance of that separate gate.

## Raw journal integrity and limits

| Session | Journal | Full snapshot bytes / offset | SHA-256 |
| --- | --- | --- | --- |
| 1 | journal.0344.txt | 537,957 / 0 | CEB849DA298D6CEDB603E41111FB41D4FDAEB0C24024B334A1B55072691D60CC |
| 2 | journal.0345.txt | 521,563 / 0 | 09AC61FDD623E53F9DFFD9FEE9AF3430AFE47F9020A4171E9357D3034DA8BBC2 |

Strict Base64 decode, file lengths and SHA-256 all match. These are complete snapshots at export while Revit is running, not eventual post-exit journals. Each includes 32 API_ERROR entries, with one Collaborate MethodAccessException, two TypeLoadException records and reference-version conflicts. These environmental entries coexist with successful queues and do not establish a RevitBatch save failure; no other component is changed/disabled or certified healthy. The boot log includes DevTools output but no actual later exit sidecar. Renaming the extracted package folder is not a version mismatch when module/build hashes agree.

No RVT bytes were returned, so file sizes/basic native postconditions are not independent hash/content comparison. Three processes, 10-minute minimized/background chaining, other-session/active-dialog isolation, Windows Ctrl+C/console-close survival, loaded links, stored defaults, larger-model resource/licensing/cache/contention behavior and full list-to-REST-to-session/П01–П19 remain separate gates.

No executable correction, rebuild, reinstall or repeat of this successful recipe is indicated. Next scheduled development can extend the bounded proof to three processes and prepare the background/scheduler variants with dedicated inputs and explicit evidence. Do not repeat the earlier successful .14/parser/REST/preview/content/save-failure protocols.
