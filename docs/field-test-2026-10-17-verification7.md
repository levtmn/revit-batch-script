# First native detached-content verification, 17 October 2026 UTC

Input: owner-returned `RevitBatch_Diagnostic_eec609ef80ea46cab7b3c09bc118f0e9.txt`, 787,541 bytes, SHA-256 `4F8A1D657870574E5AB4F0CCB31B4BB7DA388732B50323577D3DE653E6C91402`. Raw returned data and decoded journal stay outside Git. Workstation timestamps/folder use UTC+5 (18 October locally); JSONL timestamps use UTC.

## Identity and completeness

Verification RunId `eec609ef80ea46cab7b3c09bc118f0e9`, PID 11784, user Talan, Revit 25.1.0.44. Build `0.1.0+7b76a3bae2ee.7b76a3bae2eeacc9c8d43a5bd619a405293676fc` matches release .6; installed add-in hash and API input hashes agree with that package. All 15 launcher, 28 session and four session-launcher events are contiguous, use the same RunId/build and have no log-write error. All six API starts have corresponding returns. `verificationCompleted`, `session-1.result.json` outcome `contentVerified`, and Launcher `sessionFinished` agree.

The selected reference is the existing round-five detached Probe `3b0aad4e5afc4e80b3415553274fcabb`, saved on .4 at `C:\revittest\Revit_Batch_2026.10.17.19.19.04\Test_S1_R25_отсоединено.rvt`. Source is `RSN://revit/Test/Test_S1_R25.rvt`; original Audit=false and closed-workset choice are retained. Remembered output root `C:\revittest` is accepted with empty input. REST confirms the source. The .5 history-selection failure does not recur.

## Independently checked result

| User workset | ID | Source count | Result count | Result Owner / IsEditable |
| --- | --- | --- | --- | --- |
| Рабочий набор 1 | 0 | 248 | 248 | empty / false |
| Общие уровни и сетки | 183 | 1 | 1 | empty / false |

Full UniqueId arrays are identical, not just their counts. Independently recomputed sorted length-prefixed UTF-8 fingerprints match the reported values: ID 0 `5B1B0FAE232BBC1951934851CE750202D82BAA96E6AEC928450A42474A00CCB9`; ID 183 `E9844FC67D9992218F50DCBB6F57DBA61B93E57EB6EA7C34D9CAEBCE16E6A431`. Each contains no duplicate UniqueIds. Reconstructed compact JSON bytes of all three inventories match their recorded lengths/hashes.

The controlled disk-open has both sets closed, with exact empty Owner and IsEditable=false. The all-open disk-open has both loaded and still ownerless/noneditable. Both snapshots are unmodified workshared independent centrals, with Document.PathName and central path pointing to the saved local RVT. Source snapshot is detached only in memory, all-open and modified; Talan owns its temporary worksets. That temporary ownership is not evidence of changing ownership on the RSN central; no source Save/Relinquish/Sync is invoked.

Initial and final saved-RVT SHA-256 are identical: `118DA0E6EDFD425F7788812425D2548F540279EBDC255A320BE0FABE83D3A44D`. Inspection from ready to result takes 9.716 seconds. Source Open/Close returns in 4135/149 ms; controlled result Open/Close 2481/133 ms; all-open result Open/Close 2448/129 ms. The comparison has no issues, missing IDs or added IDs.

## Revit remains open

The owner's observation is correct and matches current behavior: temporary documents close with Close(false), but neither add-in nor Launcher requests application exit. The last CloseWithoutSaving returns before verification completion. At report export, PID 11784 still exists (about 1.06 GB resident process memory). The code unsubscribes its processing handlers and returns; it does not kill Revit or post an exit command. The remaining empty Revit window can be closed manually. A process-liveness line or the report's last-started-call label must not be mistaken for an unfinished document close. Ordinary Probe still leaves user documents available as required. No application-exit feature is introduced by this review.

## Journal and boundaries

Recovered all 382,395 journal bytes from TXT; SHA-256 `D1D1D7E9E56FD2CA0F5E230F780923E29DABFB40B904972FC10C13F7F173453D` matches. Windows-1251 decoding preserves the Russian text. Process start to ready is 624.129 seconds. A 586.665-second journal gap immediately follows an unsigned-add-in trust dialog before our bootstrap; the selected add-in/button is not identified. This is not evidence of a model API hang, and unattended startup is not established.

The journal also retains environment/add-in problems: Collaborate MethodAccessException and reference conflicts, plus three Views/FutureBIM DocumentOpened handler failures because a dockable pane was not created. Revit discards that handler's changes and our calls/comparison complete. Do not describe the whole workstation as error-free or disable/repair third-party add-ins from this result alone.

This closes the instrumented owner/explicit-loading/per-workset identity check for this one closed-workset, Audit=false result. It does not prove geometry/parameter equality, system-workset contents, stored UI defaults, the all-open relinquish branch, audited verification, sequential/parallel processing or full П07/П01–П19 acceptance. The 249 user-workset elements and previous native-storage count 282,926 measure different populations. Keep release .6; no executable fix or rebuild is indicated. Next gates remain all-open detached ownership release and its verification, stored-default verification, then sequential and two-process proof. Do not repeat this manual or automated closed-workset smoke test without a new reason.
