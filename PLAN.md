# Implementation plan — Revit Server batch opening tool

Published candidate .26 uses executable/source commit 2f18b758835160d6a9a86a9073d906773c73e477, BuildId 0.1.0+2f18b7588351.2f18b758835160d6a9a86a9073d906773c73e477. ZIP RevitBatch-0.1.0-diagnostic-2f18b7588351.zip is 33,894,820 bytes, SHA-256 E7C4496F02E73A57A46A20E2DBC5BE93694E8FBC96F087521E77D309A46F3AD5. Clean SDK 8.0.426 build passes 302/302 groups and exact API 25.1.0.44 compilation with zero warnings/errors. CRC/262 inventory entries/263 files/27 CRLF CMD, module/reference/rule/guide hashes and exclusions pass. Nine CLI checks cover new flag/menu 25 plus old dimension/inspection flags/menus and rules/options/local, stopping before input/REST/process at the Linux Windows guard with one TXT. Published source tag and uploaded asset digests match validated bytes. Build worktree is archived after package/build/CLI evidence retention. Native coordination suppression remains pending one new install, one Probe-Coordination.cmd, root Enter/confirmation 1 and one TXT; any remaining coordination/dimension/unknown window is left open for partial Export without OK/retry. No old successful probe is repeated. Requirements remain v1.4; batch integration/full acceptance stay open. See docs/release-diagnostic26.md.

Candidate .26 adds Probe-Coordination.cmd / --probe-coordination / menu 25 after native .25/cee8e7fa passes. One fixed Test_ALL_R25 opens in a new owned exact-build process with temporary detach/all-open/no-Audit and no Save/SaveAs/sync. The unchanged dimension data rule and new strict coordination-rule.json snapshots bind preconfirmation/root/manifest/files/primary loads. Only this new operation can DeleteWarning for the observed LinkInstanceNeedsReconcile Warning GUID, inside owned active/executing/in-flight Open on a new nonlinked document. Primary observation/intent precede the API; readback requires that pending warning absent and actual processing result unchanged (Continue or dimension's ProceedWithCommit). A second ascending cycle is permitted, bounded at two own attempts; no warning-only recommit, generic dialog override, element deletion or actual Coordination Review. Post-open linked IDs must still exist; dimension deletion proof remains required. Unknown/manual generic/foreign/gap/post-queue/error evidence cannot pass; a typed own missing-link dialog remains manual. Existing .24/.25/list automatic scopes stay unchanged; menu fixed-probe argument guard also accepts normal menu invocation. Native suppression is pending one new install/Probe-Coordination/root Enter/confirmation 1/TXT, with any remaining coordination/dimension window left open for Export (no manual OK/retry). Requirements remain v1.4; batch integration/full acceptance remain separate. See docs/coordination-resolution.md and ПРОВЕРКА координаций.txt.

Field .25 / cee8e7fa verifies the bounded automatic dimension-deletion fallback in Test_ALL_R25. Owned Revit 25.1.0.44 PID 4960 records the unavailable DetachElements/permitted DeleteElements instance, own commit/no-prior-attempt scope and sequences 22/23 accepted DeleteElements/ProceedWithCommit. The full native journal places deletion of 2557354 inside the 5.9-ms action, before a coordination-only 0-error/1-warning dialog; its sole manual button is later OK, with no IDRETRY. Post-open GetElement reports the dimension absent. Three records are one dimension error and one coordination warning in cycles 5/6; twelve skipped linked callbacks are explicitly classified, with no unclassified skips or observer errors. All 51 events (16/30/5), exact 270-byte rule snapshot/hash, plan/manifest/claim/PID/start/result, installed .25 hashes and all 484,648 raw journal bytes/hash agree. Enter reuses C:\revittest. Open's 1,626,078 ms includes 1,617.103 seconds awaiting manual coordination OK; this is not a timer/save failure. The detached modified writable model and both user worksets stay open without Save/SaveAs/sync. No RVT/runtime API bytes or post-exit status are returned. No executable fix/rebuild/reinstall/repeat is indicated. Requirements stay v1.4; available-preferred DetachElements, coordination automation, batch integration, other scope/fault/persistence and full acceptance remain open. Next bounded development can address the exact coordination Warning; no new owner run is requested by this review. See docs/field-test-2026-10-26-dimension28.md and АНАЛИЗ испытаний 2026-10-26_28.txt.

Published candidate .25 uses executable/source commit 4932c29cd3a95fcf03f5d897ced5822af4ce6baa, BuildId 0.1.0+4932c29cd3a9.4932c29cd3a95fcf03f5d897ced5822af4ce6baa. ZIP RevitBatch-0.1.0-diagnostic-4932c29cd3a9.zip is 33,868,917 bytes, SHA-256 31CCF16A6BDB421C326CE3E82690158794B19708E26900BF7BF5D23A42F588EF. Clean SDK 8.0.426 build passes 290/290 groups and exact API 25.1.0.44 compilation with zero warnings/errors. ZIP CRC/259 inventory entries/260 files/26 CRLF CMD, module/reference/data/guide hashes and exclusions pass. Seven CLI checks cover new flag/menu 24, old inspection flag/menu 23 and list rules/options/local; each stops before input/REST/process at the Linux Windows guard with one TXT. Uploaded asset digests and published source tag are checked separately. Build worktree is archived after retaining final package/build/CLI evidence. The first native automatic fallback recipe now passes by cee8e7fa; no repeat/new install/TXT or full acceptance is claimed. Requirements v1.4 records the owner approval. See docs/release-diagnostic25.md.

Candidate .25 implements the owner-approved dimension fallback from 26 October 2026 ("4. approve to remove - auto ok"). Requirements are now v1.4: prefer permitted/available DetachElements; only explicit unavailable DetachElements plus permitted/available DeleteElements allows deleting the dimension. Probe-Dimension.cmd / --probe-dimension / menu 24 is a separate first native gate: fixed Test_ALL_R25, one new exact-build process, temporary detach/all-open/no-Audit, no Save/SaveAs/sync. A strict data-rule snapshot binds preconfirmation/root/manifest/loaded evidence. Only owned active/executing/in-flight Open on a new nonlinked document can act; committed transaction and no prior native attempts are required. Primary observation and intent must flush before SetCurrentResolutionType/ResolveFailure/ProceedWithCommit. One own attempt per GUID/failing-ID set prevents loops; unavailable/unknown/foreign/gap/failed logging remains manual. Review requires the accepted bound action and post-open absence of deleted elements; classified linked skips are distinct from unclassified gaps. Inspect-Messages and ordinary/list TaskDialog commands retain their previous automatic scope. Coordination/links stay manual in this new probe. Native fallback now passes by cee8e7fa; full acceptance remains pending. The original one-install/run/TXT handoff is complete and must not be repeated; no repeat of .24 ID capture. See docs/dimension-resolution.md and ПРОВЕРКА автоисправления размеров.txt.

Field .24 / e51885ce is partial overall but verifies native detach/no-save opening and two actual main-document failures in Test_ALL. PID 11672, exact 25.1.0.44, catalog/instance metadata, 45 contiguous events (15/25/5), manifest/claim/result, installed hashes and full 487,990-byte journal/hash agree. Dimension Error b44c8ba0-7a86-44c1-bbf1-2de8e2017266 targets 2557354: DeleteElements/«Удалить размер(ы)» is available/permitted; the ТЗ DetachElements/«Удаление опорных объектов» is unavailable/not permitted. Coordination Warning 3d983f31-9ee3-4c3a-bed8-663b32cecec5 targets 2557099, no resolutions. Screenshot shows 1 error/1 warning and native journal records manual IDRETRY dimension deletion; no automatic action, Save/SaveAs or sync. Open returns after 37,313 ms; detached document stays modified/writable, all user sets open. Twelve unclassified skipped callbacks during linked loading keep complete passed=false; their origins cannot be recovered. Published reviewer short-circuits and loses successful opening/failure facts in its zero counters. Source-only correction retains verified facts with separate incomplete issues while keeping every skip/error/auto case unsuccessful; 8/9 focused regression before, 9/9 and 281/281 after. No collector/action/API/package change or new native proof is claimed. Do not repeat to obtain these IDs or launch AR solely for them. At this field review approval was pending under v1.3; the later owner reply now authorizes the bounded fallback recorded in v1.4 and candidate .25 above. Existing .24 ZIP/installation stay unchanged. See docs/field-test-2026-10-26-dimension27.md and АНАЛИЗ испытаний 2026-10-26_27.txt.

Fixture clarification, 26 October 2026: the owner now supplies the BIM-manager mapping missing links -> RSN://revit/Test/Test_S2_R25.rvt; dimension warning (label «Удалить размер») -> RSN://revit/Test/Test_ALL_R25.rvt; coordination review -> RSN://revit/Test/AR/Test_S2_AR_R25.rvt. All paths match the specification/prior REST listings and pass the published .24 parser. Only the missing-link automatic action is verified; dimension/coordination GUID and instance-resolution delivery now pass by e51885ce, with policy/complete-observation limits recorded in the field review. The AR source previously also raised missing links, so its reported coordination role is not an exclusive label. No automatic dimension deletion is authorized from shorthand: retain the agreed ТЗ action and inspect actual metadata first. Next owner run uses existing .24 Inspect-Messages.cmd with Test_ALL explicitly pasted instead of source Enter, root Enter/confirmation 1, manual agreed actions and one TXT before a later AR inspection. No rebuild/new package or repeated Test_S2 control is required; install .24 only if not already installed. Requirements stay v1.3. See docs/warning-fixtures-2026-10-26.md and ПРОВЕРКА размеров.txt.

Published candidate .24 uses executable commit 2f532445ce39703fa36eeb06776c702f6b25793e, BuildId 0.1.0+2f532445ce39.2f532445ce39703fa36eeb06776c702f6b25793e. ZIP RevitBatch-0.1.0-diagnostic-2f532445ce39.zip is 33,820,288 bytes, SHA-256 C8D9CD3AADA8D98E68DB9C8C633791FA98594E1EE0C73347DEB409DEF2B9F522. Clean SDK 8.0.426 build passes 280/280 groups and exact API 25.1.0.44 compilation with zero warnings/errors. ZIP CRC/254 inventory entries/255 files/25 CRLF CMD, module/reference hashes and exclusions pass. New flag/menu 23 stop before input/REST/process at the Linux Windows guard with one TXT; old list routes remain guarded. Uploaded asset digests and published source tag match. Build worktree is archived after preserving package/CLI evidence. Field e51885ce now verifies native .24/catalog/two-failure delivery, with complete observation still partial; actual dimension/coordination paths are now supplied by the 26 October BIM-manager clarification; actual failure capture is now returned by e51885ce; native automatic resolution is unverified. No new automatic rules or full acceptance are claimed. See docs/release-diagnostic24.md.

Candidate .24 adds Inspect-Messages.cmd / --inspect-messages / menu 23 after native .23/15575a5e passes. One new exact-build process opens one RSN source temporarily detached, Audit=false/all user worksets open, without Save/SaveAs/sync, transactions or automatic responses/resolutions. The default Test_S2 is only a control; real dimension/coordination fixture paths are now owner-reported in docs/warning-fixtures-2026-10-26.md; both candidate warnings are now captured in Test_ALL by e51885ce; separate AR delivery is still unverified. The API catalog is separate from actual failure observations. Only an owned active/executing/in-flight Open callback on a new nonlinked document outside the before-open Document.Equals snapshot records GUID/severity/text/element IDs/default and available/permitted resolutions; foreign/gap cases and read errors cannot pass review. Existing handlers/commands retain their behavior. Independent review binds canonical root/manifest/claim/PID/start/exact version, strict primary events, one Open pair, detached/all-open postconditions and messagesInspected/null-output result, rejecting save/auto/error/late evidence. Export recomputes the review and includes manifest/claim/native journal. Eight new groups plus regressions pass (280/280 in development); exact 25.1.0.44 API compilation succeeds, and native e51885ce now captures both candidate failures; full observation remains partial. The updated handoff uses existing .24, Test_ALL explicitly pasted at the source prompt, root Enter/confirmation 1 and one TXT; installation only if .24 is not already installed; no file/1/1/1/save/reopen. Zero failure events cannot verify new rules. Requirements remain v1.3; other warnings/foreign/post-queue/full acceptance gates stay open. See docs/message-inspection.md and ПРОВЕРКА сообщений.txt.

Field .23 / 15575a5e now verifies the bounded two-pending-callback gate: owned Revit 25.1.0.44 PIDs 15084/8852 both reach their exact missing-link callback before the shared parent release. Logged waits are 17,635/211 ms; both callbacks remain pending for 140.415 ms before parent intent. Both own sequence-16/17 action pairs accept 1002, corroborated independently by one native API-result marker in each full journal, without manual waiting. Both locals save/open/unmodified/writable with correct RSN centrals and closed/ownerless/noneditable worksets; Save intervals overlap by 1,881.970 ms. All 90 events (3/8/25/27/27), six API pairs, two Accepted callbacks/reservations, plans/marker/release/manifests/claims/checkpoints/results and 771,743 raw journal bytes/hashes agree; installed hashes match .23. Enter reuses C:\revittest; the local 24 October folder versus 23 October UTC is correct. Canonical release reconstruction matches both child hashes; raw RVT/runtime API/output-claim-file bytes and post-exit status are absent. No executable fix/rebuild/reinstall/repeat is indicated. This proves controlled pending callbacks, not simultaneous visible windows or coincident OverrideResult calls. Other warnings/foreign/post-queue/native fault/timeout/cancellation/same-file editing and full П13/П14/other acceptance gates remain open. Requirements stay v1.3. See docs/field-test-2026-10-23-parallel-rules26.md and АНАЛИЗ испытаний 2026-10-23_26.txt.

Published candidate .23 uses executable commit 1aefd1c65ff94be819287c7804b2c4390b03f974, BuildId 0.1.0+1aefd1c65ff9.1aefd1c65ff94be819287c7804b2c4390b03f974. ZIP RevitBatch-0.1.0-diagnostic-1aefd1c65ff9.zip is 33,796,534 bytes, SHA-256 FD18F571A69E8A8574B7B4DA91EE691327A23EE8F29BFB45773363EAD2242FA9. Clean SDK 8.0.426 build passes 272/272 groups and exact API 25.1.0.44 compilation with zero warnings/errors; ZIP CRC/252 inventory entries/253 files/24 CRLF CMD, module/reference hashes and package exclusions pass. Flag/menu 22 plus old routes stop at the Linux Windows guard with one TXT and no REST/process. Release asset digests and source tag match. The build worktree is archived after preserving package/CLI evidence. Native bounded two-callback coordination now passes by 15575a5e; no additional install/run/TXT or repetition of passed recipes is indicated. See docs/release-diagnostic23.md.

Candidate .23 adds Probe-Parallel-Rules.cmd / --probe-parallel-rules / menu 22 after .22.1/d911dad0 passes. Two fixed one-model groups Test_S2 and Test/AR/Test_S2_AR use local/no-Audit/closed worksets and one known missing-link/1002 rule. ParallelRules binds preparation, root/parallel/all session manifests and a prelaunch marker; stripping/mixed modes/foreign scopes fail. Only this diagnostic holds each owned exact TaskDialog callback on its original stack, with monotonic 90-second/100-ms file polling and no Revit document API/UI pumping. The parent requires two live owned pending arrivals, primary-flushes one PID/start/arrival-sequence release and atomically writes canonical bytes; each child validates it and primary-flushes its release before the unchanged intent/OverrideResult dispatcher. Timeout/invalid or failed primary logging remains manual; Ctrl+C preserves processes. Live readers accept only complete contiguous prefixes and reject primary-log errors; final review stays strict. Ordinary commands never wait. Independent review adds both arrivals before parent release, bounded child releases before accepted own actions, exact release hash/binding and both ordinary save proofs; native review requires two full journal API-result markers, now present in 15575a5e. This proves coordinated pending callbacks, not visible simultaneous windows or coincident API calls. Thirteen focused groups pass, including two real managed synthetic processes; synthetic callbacks are not Revit. The original one-install/fixed-wrapper/root/confirmation-1/TXT handoff now passes by 15575a5e and must not be repeated. Other warning/foreign/post-queue/full П13/П14 gates remain open. Requirements stay v1.3. See docs/parallel-rule-probe.md and ПРОВЕРКА два автоответа.txt.

Field .22.1 / d911dad0 now verifies data-only restoration on the unchanged .22 application: both owned Revit 25.1.0.44 PIDs 12104/13808 load the new 617-byte rule snapshot B508AB13...5034E41 and ignore-unresolved-links-restored-d5ca7801. Test_S2 request/result sequences 14/15 accept 1002; the full native journal independently records TaskDialog API event result : 1002, with no manual wait/answer in either session. Both locals save and remain open/unmodified/writable with correct RSN centrals and closed/ownerless/noneditable user worksets. All 81 events (3/7/23/25/23), six API pairs, two Accepted callbacks/reservations, plans/manifests/claims/checkpoints/results and all 802,302 raw journal bytes/hashes agree; installed hashes match .22. Enter reuses C:\revittest. The prior empty-rule TXT was rehashed and both application BuildIds agree; archive comparison preserves every executable/runtime/add-in byte. Both processes remain alive, but native queue API intervals do not overlap, so simultaneous automatic sibling handling is not proved. RVT/runtime API/output-claim-file bytes and post-exit status are absent. No executable fix/rebuild/reinstall/repeat is indicated. Same-file operator editing, other warnings, simultaneous automatic sibling/foreign/post-queue and full П13/П14/other acceptance gates remain open. Requirements stay v1.3. See docs/field-test-2026-10-23-rule-restoration25.md and АНАЛИЗ испытаний 2026-10-23_25.txt.

Published .22.1 data-only package uses source d14ccb4047cb40803ac6e3bada23169a83c257fd and the unchanged .22 executable commit/BuildId. ZIP RevitBatch-0.1.0-diagnostic.22.1-restoration.zip is 33,778,432 bytes, SHA-256 F3A771FA9841AAE4B5525BF0AA7C98AE08047CBAC5C19FA2B200E454F30B9DBF. CRC/253 inventory entries/254 files/24 CRLF CMD, all 248 other base files, exact original Core helper checks, wrong-base rejection and byte-identical reproduction pass. Release asset digests match locally validated bytes. At publication no Core/Launcher/add-in/API build or native restoration was claimed. The one-run native restoration handoff now passes by d911dad0 and must not be repeated; full acceptance remains open. See docs/release-diagnostic22-1.md.

The .22.1 increment is a data-only restoration handoff after .22/d5ca7801: the pinned .22 ZIP is reused without rebuilding any Launcher/Core/add-in/runtime file. Run-Rule-Restoration.cmd invokes existing --batch-rules with two supplied one-model groups (Test_S2 then Test_S1); it skips the file prompt but retains choices 1/1/1, output root and final confirmation. A new JSON rule ignore-unresolved-links-restored-d5ca7801 uses the native logged TaskDialog_Unresolved_References/1002 pair. Its new hash/ID distinguishes it from both the original .21 data and prior private empty snapshot. No new route/menu/manifest operation or automatic scope is introduced. A committed-payload packager validates the pinned base and preserves all other existing bytes except the regenerated inventory; package metadata explicitly keeps the .22 BuildId and applicationRebuilt=false. Native review must require the new bound snapshot plus accepted action/native API marker/no manual wait and both ordinary local saves; successful queue status alone is insufficient. One new-folder extraction, no reinstall, one wrapper run and one TXT. The selected native restoration recipe now passes by d911dad0; it does not establish operator editing of the same file or full П14, and other gates remain pending. Requirements stay v1.3. See docs/rule-restoration-handoff.md and handoffs/rule-restoration/ПРОВЕРКА возврата правила.txt.

Field .22 / d5ca7801 now verifies the missing-rule/active-peer half: both 25.1.0.44 processes load the bound private empty rules; PID 12676 waits manually on Test_S2 while PID 7436 creates/opens/saves Test_S1 and completes before the native journal manual 1002 answer, by 9.810 seconds. The bound parent notice follows peer completion before the answer. Slot 1 then saves; both locals remain open/unmodified/writable with correct RSN centrals and closed/ownerless/noneditable user sets. All 83 events (3/8/25/24/23), six API pairs, two Accepted callbacks/reservations, original/empty snapshots, plans/manifests/claims/checkpoints/results and all 803,283 raw journal bytes/hashes agree; installed hashes match .22. There are no auto request/result events or native API-answer markers. Enter reuses C:\revittest. Original guard reads match the shipped 456 bytes; no separate post-run source reread, RVT/runtime API/output-claim-file bytes or post-exit status is returned. No executable fix/rebuild/reinstall/repeat is indicated. Restoration without rebuilding is the next separate gate, not requested by this review. Other rules/simultaneous auto sibling/foreign/post-queue/full П13/П14 and prior acceptance gates remain open. Requirements stay v1.3. See docs/field-test-2026-10-23-rule-removal24.md and АНАЛИЗ испытаний 2026-10-23_24.txt.

Candidate .22 adds Probe-Rule-Removal.cmd / --probe-rule-removal / menu 21 after .21/a6106064 passes. It implements only the removal/active-peer half of the next rules gate: one private copy with rules=[], the exact original retained, two fixed one-model groups (Test_S2 then Test_S1), local/no-Audit/closed worksets without option prompts. RuleRemovalSource binds root/parallel/session manifests and source evidence; no original configuration is written. Only this diagnostic waits for the first bound missing-link event before launching its peer, with terminal/readiness-timeout fallback that cannot pass missing overlap. Manual status includes PID; a bound notice is printed only after independently verified peer saving while the first Open remains pending/alive. Independent review requires both ordinary save proofs, exact manual wait/no actions, peer API work inside that opening interval and the matching monitor notice. The native manual-answer ordering and this bounded recipe now pass by d5ca7801; the original one-install/one-run/one-TXT handoff is complete and must not be repeated. Restoration is a subsequent separate gate; full П13/П14 acceptance remains open. Requirements stay v1.3. See docs/rule-removal-probe.md and ПРОВЕРКА удаления правила.txt.

Field .21 / a6106064 now verifies the first native data-rule response: Run-List-Rules.cmd, one owned Revit 25.1.0.44 PID 11164, Test_S2 then Test_S1, local/no-Audit/closed user sets. Request/result sequences 14/15 bind the frozen rule/model/target and accepted=true; full native journal separately records TaskDialog API event result : 1002, with no manual TaskDialogResult or awaitingUser. Both locals save and remain open/unmodified/writable at correct RSN centrals; all 69 events (3/5/22/39), six API pairs, two Accepted callbacks/reservations, manifests/claim/checkpoint/results and 462,717 raw journal bytes/hash agree. Installed hashes match .21. Two equal 456-byte rule snapshots are guard reads, not native retry/removal tests. Root was typed, not Enter reuse. Single-PID liveness is not sibling-rule proof; RVT/runtime API/output-claim-file bytes and post-exit status are absent. No executable fix/rebuild/reinstall/repeat is indicated. Removal/re-addition with active sibling progress, unknown/foreign/post-queue dialogs, other rules and full П13/П14/acceptance remain open. Requirements stay v1.3. See docs/field-test-2026-10-23-rules23.md and АНАЛИЗ испытаний 2026-10-23_23.txt.

Candidate .21 adds the first data-file TaskDialog rule through Run-List-Rules.cmd / --batch-rules / menu 20. Only the repeatedly observed missing-link TaskDialog_Unresolved_References/1002 is enabled by default. Existing commands remain manual. Exact rule bytes/hash are captured before confirmation (including rejected attempts), bound to root/parallel/session manifests and copied before any child; settings retry reloads rules, original-file edits cannot alter a confirmed job. Dispatcher requires an owned active indexed model and an in-flight OpenAndActivateDocument call; no save/startup/callback-gap/post-queue or global/foreign-window automation. Primary intent must flush before the one OverrideResult call; bool/exception is logged and failed/unmatched cases remain manual. Independent review requires loaded snapshot and every scoped accepted request/result pair; synthetic callback/proof checks are not native API behavior. The first local/no-Audit/closed Test_S2 then Test_S1 native recipe now passes by a6106064; do not repeat it. Full native П14/removal/re-addition/sibling/post-queue and other rules/acceptance remain open. Requirements stay v1.3. See docs/dialog-rules.md, ПРОВЕРКА автоответа.txt and ПРАВИЛА сообщений.txt.

Field .20 / 8844ae7c now verifies the selected list-driven detach/Audit=true/all-open branch: PID 5160 executes two Accepted callbacks, both Test_S1/Test_S2 SaveAsCentral results remain open/unmodified/writable at independent local centrals. Both worksets remain open and become ownerless/noneditable after guarded releases in 217/252 ms. All 68 events (3/5/19/41), six API pairs, two output reservations, manifest/claim/checkpoint/result and full 556,117-byte journal/hash agree; installed hashes match .20. Two native audit phases corroborate the options. One normal Test/AR/Test_S1_AR link loads (two main/one linked document); missing-link answer 1002 pauses model two for 5.369 seconds. Enter reuses C:\revittest; local 23 October folder/22 October UTC is correct. Single-PID allStarted/completed markers prove liveness, not new multi-process overlap. No RVT/runtime API/output-claim-file bytes or post-exit code are returned. No executable fix/rebuild/reinstall/repeat is indicated. Other choices/content/default/link/closure/fault/path/load/acceptance gates stay open. Next bounded implementation can start data-file rules for the already observed missing-link ID/action, keeping unknown/unrelated/sibling/post-queue dialogs manual. See docs/field-test-2026-10-22-options22.md and АНАЛИЗ испытаний 2026-10-22_22.txt.

Candidate .20 connects existing opening choices to native list execution: Run-List.cmd / --batch / menu 19, distinct batch-options operation/BatchOptions flag. Local/detach, Audit and selected workset loading bind preparation, rebased global plan and every manifest. Fixed batch-local/old probes stay fixed; Prepare-Run stays nonexecuting. Existing native operations are reused with mode-aware independent central/loading/API/ownership review and saveAsOptions evidence. Detached review requires guarded release plus clear owners/noneditable worksets when needed; partial evidence cannot pass. 234/234 independent groups and exact 25.1.0.44 compilation pass locally; this is not native proof of all eight combinations. First new owner recipe: one group/two known Test_S1/Test_S2 sources, detach/Audit=true/all-open, one install/Run-List.cmd/one TXT. No old passed recipe is repeated; all dialogs remain manual. The selected native .20 recipe now passes by 8844ae7c; full choice/link/default/closure/fault/path/load/acceptance gates remain pending. Requirements stay v1.3. See docs/list-options-execution.md and ПРОВЕРКА режимов списка.txt.

Field .19 / e2a19203 now verifies the bounded list-driven local happy path: fresh 348-byte input, six REST-found rows/four HTTP-200 pairs, real confirmation and three owned Revit processes (8836/13636/12108) with 1/3/2 sequential models. All six saved/open/unmodified locals have correct RSN centrals and closed/ownerless/noneditable user worksets; six Accepted callbacks, eighteen API pairs, six output-reservation events and all-three-alive after results agree. All 150 scoped events (3/10/26/23/51/37), manifests/claims/checkpoints/results and 1,569,443 full journal bytes/hashes pass. Actual Revit username Желтова Дарья composes correctly despite Windows username d.zheltova. The first model in each slot waits for manual missing-link answer 1002 (908.092/911.823/898.000 seconds); this is not a background timer/save failure. Installed add-in hashes match .19; runtime API bytes, output-claim files, RVT bytes and post-exit status are not returned. No executable fix/rebuild/reinstall/repeat is indicated. Keep variant/UI/rules/loaded-link/default/path/race/closure/fault/load/acceptance and .17 slot-1 minimized gates open. See docs/field-test-2026-10-22-list21.md and АНАЛИЗ испытаний 2026-10-22_21.txt.

Current bounded increment (.17): background-probe.md. Three verified fixed queues gain a 600-second pause between models, periodic API callbacks and owned-process memory/window-state samples. Timer signals ExternalEvent without reading Revit objects off-thread; no hot Idling loop during waiting. The source prompt lists currently waiting slots after all first models have saved; the owner minimizes with Win+D, waits 11 minutes, handles remaining manual link messages and returns one TXT. Background/native resource evidence now passes by 7180cb6d; a minimized observation during slot 1's pause remains missing. This is not list integration, warning automation, full П14/П18/П19 or a repetition of passed .16.

Current bounded increment (.16): implement and hand off three fixed parallel queues, two sequential local models each, after .15/c5036717 passes. See docs/three-queue-probe.md. Third-slot AR1 availability and bounded native three-process behavior now pass by d3a0a09e. Exact per-session identity/checkpoint/journal binding and all-three-alive review extend the existing controller; readiness timeout/minimum gap is measured from the preceding slot. Old .14/.15 commands remain two-slot. The returned TXT also demonstrates sibling API progress during a manual dialog; the separate 10-minute background/resource exercise and general list integration remain next. Do not repeat the passed .15 or earlier model/parser/REST/preview/fault gates. Requirements remain ТЗ v1.3.

Version 1.3 addendum, 16 October 2026. Functional stages retain the v1.1 design plus the diagnostic milestone and the owner's remembered-output-root request. The diagnostic milestone comes first.

Authoritative requirements: `Техническое задание — пакетное открытие моделей Revit 2025 v1.4.txt` (Russian). References to v1.1/v1.3 below describe earlier decisions; v1.4 adds the approved dimension deletion fallback in section 9.1. Sources and confidence levels for technical candidates are in `docs/desk-research-v1.1.md`. The ТЗ wins in a conflict; report it under `AGENTS.md`.

## Diagnostic milestone before the full workflow

Field .17 / 7180cb6d is partial overall, with all native model/background work verified: PIDs 7200/13648/13168 save all six locals, each executes twenty accepted heartbeats and resumes model two after 606.026/617.042/610.039 seconds. All 422 events/three checkpoints/results/claims/package/API fingerprints and full journal hashes agree. 156 resource observations/463 samples have valid memory/PID/start values and post-result samples. Only slot 1 lacks a minimized sample during its pause (0/59; slots 2/3 have 60/61 and 55/59); combined passed=false is correct and is not a save/timer failure. Its first dialog waits 936.712 seconds, so the three pauses never share an overlap. Three manual missing-link dialogs do overlap for 286.692 seconds; each is answered 1002. Delivered console wording used historical pause-start flags; a source-only fix now tracks active/terminal state, emits waiting indices after polling all slots and names the actual remaining pauses. One late-slot regression brings local tests to 183/183. No model/timer/resource/checker change and no new ZIP/reinstall/repeat in this review. The exact missing slot-1 minimized boundary remains open. See docs/field-test-2026-10-20-background19.md and АНАЛИЗ испытаний 2026-10-20_19.txt.

Field .16 / d3a0a09e verifies the bounded three-process/two-model native recipe: Revit PIDs 12692/15884/16080, six savedVerified locals retained as two writable/unmodified main documents per process, correct RSN centrals, closed ownerless/noneditable worksets. Six Accepted callbacks/eighteen API pairs, exact manifests/claims/PID/start/checkpoints/results and all 24/11/35/35/35 events agree. Reported package/installed/API hashes and all three full journal hashes (541,836 / 538,262 / 526,994 bytes) match. AR1 REST/open/save now passes. Parent observes all three alive at third start and after all results. During session 2's manual missing-links dialog, session 3 completes CreateNewLocal before the journal's manual 1002 answer: narrow active-peer progress is now evidenced, not full П14/rule automation or simultaneous-dialog acceptance. No rebuild/reinstall/repeat. Ten-minute background/resource/closure/loaded-link/default/fault/warning/general integration gates remain separate. See docs/field-test-2026-10-20-three18.md and АНАЛИЗ испытаний 2026-10-20_18.txt.

Field .15 / c5036717 now passes fixed two-process/two-model native queues: four saved locals, two Accepted callbacks/main documents per process, exact indexed checkpoint/results/claim bindings, both-alive after results, 98 events and both complete journal hashes. AR folder precheck and opening pass. Wall-clock API intervals overlap across queues, but not during the recorded manual dialogs; active sibling/dialog independence and server contention remain separate. Keep .15 binaries and do not repeat the successful recipe. Next scheduled extension is three processes, then 10-minute background/closure/other pending Stage 1 variants before general integration. See docs/field-test-2026-10-20-queues17.md.

Next candidate .15 extends the verified two-process pilot to two models per process using four fixed dedicated ТЗ paths (Test_S2/Test_S1 and AR Test_S1_AR/Test_S2_AR). This remains Stage 1, not general list wiring. Queued operation/source order is bound to both manifests; per-slot checkpoints avoid shared-file writes. ProbeQueue runs one model per ExternalEvent and retains documents/errors. Independent TXT requires all four model results, two callbacks/main documents per process, both scoped checkpoints and the existing both-alive/journal proof. Native fixed queues/AR precheck now pass by c5036717; active sibling/dialog, background/resource/three-process variants remain pending. Owner runs only Probe-Parallel-Queues.cmd once after updating add-in and returns TXT. See docs/parallel-queue-probe.md.

Field .14 / 85795ec8 closes only the bounded two-process, one-known-local-per-process native gate: PIDs 9812/15184, claims/readiness/API/local central/doc inventories, observed lifetime overlap and both alive after results, 14/8/16/17 events and both complete journal hashes agree. Second start follows ready with a 14.836-second gap; actual API intervals do not overlap. Session 2 manual link dialog appears after session 1 completes, so active sibling queue independence is not proved. Keep binaries/installation and do not repeat this happy path. Next planned extension is multiple sequential models per parallel session before three-process/background/failure/dialog/closure/resource variants and general integration. See docs/field-test-2026-10-20-parallel16.md.

Field .14 / 2d902390 executes probe-sequence, with one Revit PID 7808 and two successful locals. This confirms the existing queue under the .14 binaries and remembered root on Enter; it does not execute or fail the new parallel branch. Package/API/installed hashes, 15/33/4 events, six API pairs, final documents and all raw journal bytes agree. Keep the executable/installation; do not repeat the completed sequence. Next owner protocol remains Probe-Two-Processes.cmd/menu 13 once, with distinct session PID lines and combined TXT. Wider Stage 1 and full integration remain open. See docs/field-test-2026-10-20-sequence15.md.

Next native increment .14 implements the bounded two-process proof requested after the .13 field pass, not the entire parallel paragraph below. Two fixed known sources, one local/Audit=false/closed-workset model per process, no custom list. Scope binds shared run/root/build to distinct tokens/manifests/claims/PIDs/indexed streams/results. Before claim, rejection cannot write canonical session evidence; the actual manifest directory anchors failure logging. Installed package equality is checked. Stagger uses ready/terminal/readiness timeout plus 3 seconds, never a live-process kill. Parent closure preserves launched children; per-session evidence stays authoritative. Independent TXT review checks identities/common API user/ordered native pairs/local centrals/open docs, two journals and observed both-alive markers; process overlap does not prove API-call overlap. The bounded Windows happy path now passes by 85795ec8; wider Stage 1 (three processes/two-model queues/background/linked/defaults/resources/licensing/cache/closure variants) remains pending. See docs/two-process-probe.md; owner action is ПРОВЕРКА два процесса.txt.

Field update .13 / 73e5ff1e (20 October local +05:00, 19 October UTC): Windows preview passes with local/Audit=true/all-workset flags, groups 2/2, correct suffixes and short-path estimates, normal recovery from an unavailable output root and the original fixed timestamp. Nine contiguous events agree with final evidence/summary/package metadata. The console reports exit 0; the TXT has no post-exit sidecar. No actual native Audit/workset operation, REST or result creation is implied. No executable correction or repeated test is needed. Next implement the bounded two-process Stage 1 proof (one known model/process, distinct session/PID/manifest/log ownership) before general parallel wiring. Remaining native/default/background/linked, REST negative/deployment and final naming/path/confirmation gates stay open. See docs/field-test-2026-10-20-plan14.md.

Next independent increment, .13: output-plan fields, global file-order suffixes, timestamp/occupied-folder choice, backup-aware path estimates and preview summary. Preview-Plan.cmd / --preview-plan / menu 12 gathers the bounded diagnostic inputs and produces TXT, without REST, environment collection, result-folder creation, confirmation or Revit. The new OutputFolderPrompt validator rejects excessive paths before preference persistence. Numeric username aliases require complete estimated-name collision checks in addition to placeholders. Recheck actual usernames, occupation, final suffix/path bounds at future native integration; remaining Stage 1/two-process gates still precede full parallel work. 117 independent groups and exact-API compilation pass; the bounded Windows console preview now passes by 73e5ff1e. See docs/output-plan.md.

Field update 19 October, .12 / 69eaef2c: the real Windows Enter-default list-to-REST happy path passes on the alternate profile. Two known models share one Test/contents request after serverProperties; both return HTTP 200 anonymously/directly. Twelve contiguous events agree with attempt/result JSON, reported fixture hash/size and package build metadata; boot log is present. No Revit operation or actual post-exit code is evidenced. Keep the executable and do not repeat completed gates. Next independent work can prepare naming, collision/path validation and a prelaunch summary; real REST negative/deployment variants and remaining Stage 1/two-process proof stay open before full integration. See docs/field-test-2026-10-19-rest13.md.

Implementation baseline, .12 implements a standalone list-to-REST diagnostic using the verified parser and known Test_S1/Test_S2 input. Check-List-Server.cmd / --check-list-server / menu 11 performs per-host liveness, cached folder checks and 404-only ancestor confirmation, handles missing/retry/reload/bypass/cancel and produces durable TXT. It never launches Revit, requests an output root or runs environment/API inspection. Existing native Probe behavior remains separate. This prepares §5.1 and summary evidence without claiming the full §5 workflow or П03 acceptance. 98 independent groups, direct/menu CLI loopback checks and exact-API compilation pass. The initial owner TXT now passes; full list-to-session integration and remaining Stage 1/parallel gates stay open. See docs/list-server-check.md.

Field update 19 October, .11 / 8996a555: the Windows format-only errors → retry → acceptance workflow passes on an alternate user PC. Ten exact physical errors/no partial plan precede accepted groups 3/2/1; four contiguous events, matching input hashes/byte counts and .11 build metadata agree. This closes the bounded UTF-8 fixture/console handoff, not full П01/П02 or native integration. A separate bootstrap-export omission is fixed in .11.1 by accepting listValidationStarting as a bootLogPath source; the added regression fails before and passes after the one-line fix (78 groups). No parsing/model logic changes or repeated field test are required. Remaining REST/list-to-session and Stage 1 gates stay open. See `docs/field-test-2026-10-19-list12.md`.

Implementation scheduling, .11: after both bounded native save-failure gates pass, prepare the independent Stage 2 list parser and standalone format-check command. This does not skip/complete remaining Stage 1 native gates or integrate full launching: format validation needs no model execution. The module implements section 4 encodings/physical lines/groups/comments/quotes/duplicates/all-errors, retains a single-read byte snapshot and exposes no partial plan on rejection. Validate-List.cmd produces TXT and original attempt/accepted copies, without environment collection, REST or Revit. The future full section 5 flow still requires exact-build and existence checks. Local validation: 77 independent groups and exact-API compilation pass; Windows CMD/console round-trip remains a separate handoff. Full list-to-queue integration/naming, remaining Stage 1 gates, parallel launches and acceptance stay pending. See `docs/list-parser.md`.

Field update, .10 / 6f252a37: the detached directory-collision SaveAs fault gate now passes on Revit 25.1.0.44. Actual FileAccessException/0x80030005 occurs without SaveAs UI, owned cleanup completes, first detached/modified document survives by identity, second SaveAs (6,072 ms) and guarded ownership release (203 ms) succeed, leaving its closed user sets ownerless/noneditable. Diagnostic pass remains sequenceIncomplete. Integrity checks cover 15/34/5 streams, exact package/API/module hashes and all 468,331 raw journal bytes. Both bounded fault modes now pass; do not repeat them. No executable fix/rebuild is needed for this review. Full П15, stored defaults and remaining linked/background/parallel gates stay open. See `docs/field-test-2026-10-18-saveas-failure11.md`.

Candidate .10 implements the next detached SaveAs failure branch after the verified local .9 gate: separate fixed detach/Audit=false/closed-workset/two-model command, exclusively moved nonce-owned output-directory collision around the real SaveAs, safe non-recursive cleanup, retained Document identity rather than empty PathName, and a second normal detached save. Setup/cleanup uncertainty stops the queue. Evidence and expectation check remain distinct from incomplete queue/ExitCode 1. Local validation: 63 groups and exact-API compilation pass. Native collision behavior, exception, retention and continuation are now confirmed by 6f252a37; do not repeat either completed fault test. Requirements unchanged; full П15/parallel/batch remain open. See `docs/saveas-failure-probe.md`.

Next candidate .9 implements the controlled Save-failure gate following sequence9. It uses a dedicated command/manifest operation, not a persistent global fault setting: first new local file read-only before the real Save, original attributes restored in finally, native exception and unchanged-file evidence retained, second model attempted on the next callback. A separate diagnostic check can pass while the queue stays sequenceIncomplete/ExitCode 1. It makes no synthetic model edits and proves no edited-element recovery. Native local outcome is now confirmed by b3292cb7: actual InvalidOperationException without Save UI, attributes restored/equal recorded hashes, first document retained, second Save succeeds and session stays incomplete. Next missing fault branch is detached SaveAs with the planned directory collision. Full П15's three-model/both-mode/list-line scenario is not implemented. Details: `docs/save-failure-probe.md` and `docs/field-test-2026-10-18-save-failure10.md`.

Next implementation increment, 18 October 2026: after both Audit=false detached content branches passed, implement the next Stage 1 paragraph's two-model sequential proof as a bounded diagnostic command. `--probe-sequence` accepts two distinct RSN paths (default dedicated Test_S1/Test_S2), fixes local/Audit=false/closed worksets, and starts one process. Each ExternalEvent handles one complete model; Idling schedules the next only after a persisted per-model result. Returned exceptions skip that model without closing its document. The final check records the process's open documents; it is not a geometry or saved-UI-default check. This advances scheduling evidence while keeping stored defaults/audited inspection and all later gates open. No full list parser, parallel launcher or warning automation is added. See `docs/sequential-probe.md` for acceptance evidence and boundaries.

Owner-authorized first handoff: a Windows x64 ZIP with a self-contained Launcher, installed add-in, one-model local/detach probe, durable JSONL and a standalone UTF-8 TXT exporter. Logging is part of Stage 0–1, not deferred to Stage 5. The exporter must work after Launcher closure and with missing/corrupt result data. Start/return/verification are separate events; file existence is never proof of saving.

Implementation: `src/RevitBatch.Core`, `src/RevitBatch.Launcher`, `src/RevitBatch.Addin`; independent checks: `tests/RevitBatch.Tests`; packaging: `scripts/build.py`. All messages remain manual until real IDs/resolutions are reviewed. The pilot does not implement full list-file prompts, parallel groups or automatic warnings. Guarded relinquishing on a new closed-workset detached central is confirmed twice on build 03ef85eec652; exact ownership/explicit loading and user-workset identity preservation after reopening are now confirmed by verification7; round-eight .7 evidence now also confirms all-open detached release and identity preservation. Stored UI defaults and remaining variant coverage remain gates. Do not mistake basic `savedVerified` for П01–П19 acceptance. Returned evidence updates `docs/revit-api-findings.md` before the full stages.

Manual direct reopening/loading/view access is confirmed in round six. Verification7 now collects the exact workset snapshots and all-open source/output element counts/identities through diagnostic code. The owner is a novice Revit operator; keep future verification instrumented and avoid repeating expert manual inspection. This changes the verification method, not the acceptance criteria.

Implemented next: `--verify-detach` / `Verify-Detached.cmd` reads a prior successful detached Probe reference, proposes it through validated own-history pointers, and launches an isolated inspector. Source is opened temporarily detached/all-open; the result is reopened with its original explicit loading and then all-open for counts/UniqueIds. Temporary background documents close without saving. Full inventories, mismatch samples, exact workset/model snapshots and file hashes enter the independent TXT. No production-mode close behavior, source save/sync, parallel job or dialog automation changes. The 32-group independent suite and 25.1.0.44 compilation pass; the .5 attempt failed before Revit launch because history discovery did not catch semantic InvalidDataException rejections. Release .6 corrects discovery and interactive retry. First native execution now confirms exact persisted owners/explicit loading, 248+1 matching user-workset UniqueIds, independent central path and unchanged RVT hash; all three temporary document closes return. The Revit application itself remains open, as currently implemented. See `docs/field-test-2026-10-17-verification7.md`; stored UI defaults, all-open release and later stages remain pending. See `docs/detached-verification.md` and `docs/field-test-2026-10-17-diagnostic5-startup.md`. Do not claim stored UI default behavior from explicitly configured API opens.

Release .7 completes the all-open detached field gate on the owner workstation without changing the native operation sequence. Export now includes separate provenance-checked original Probe evidence and its journal, so saving/relinquishing and subsequent inspection can be reviewed from one TXT. Original files are only read; missing/foreign/partial source data is labelled without replacing the current outcome. The returned all-open Probe/verification now succeed, including full source journal and unchanged actual RVT. A separate bootstrap-only fix avoids reopening an inherited boot log after Launcher exit; it has not run on Windows here. See `docs/field-test-2026-10-18-all-open8.md` and `docs/next-field-all-worksets.md`; stored UI defaults/remaining variants and later stages are still outstanding.

Field update, .8 sequence9: the bounded two-local-model happy path now passes on the owner workstation. One process, two Accepted ExternalEvents, all six API start/returns, first result before second start, closed/ownerless/noneditable worksets, respective RSN centrals and two unmodified open documents are confirmed. Test_S2's manual missing-link dialog has real ID TaskDialog_Unresolved_References and executed journal result 1002; automatic handling remains unimplemented. Final checkpoint/result/event and Launcher agree on sequenceVerified. Do not repeat this protocol. Next bounded gate is controlled native save failure and queue continuation; linked/background/parallel proof and other Stage 1 items remain pending. Details: `docs/field-test-2026-10-18-sequence9.md`.

## What changed since plan v1.0

Field update, 16 October 2026: two environment checks and one local-copy probe have been reviewed. REST, startup scheduling, CreateNewLocal/Open/Save and closed user worksets work on the supplied test model. A separate attempt failed before launch during output-folder validation. Correct diagnostic retry/journal encoding/initial-folder linkage before the next handoff; collect detach, Audit/all-workset and reopen evidence before advancing to queues/parallel jobs. See `docs/field-test-2026-10-16.md`; this evidence does not change the requirements or mark Stage 1 complete.

Second field update: two all-open detached saves (Audit off/on) and an audited closed-workset local save succeed on build 415b88ee4d97. Both new centrals retain Talan as user-workset owner, requiring decision 34's next step. Implement guarded RelinquishOwnership plus owner verification; never call it on the source RSN central. Owner request 44 adds per-user accepted-folder persistence, Enter selection and migration from previous accepted launcher events. New defaults always pass normal validation; rejected values never persist. See `docs/field-test-2026-10-16-round2.md`. Reopen/element checks, detached closed-workset behavior and parallel proof are still required.

Third field update, 17 October 2026: detached/Audit=false/closed-workset save and local/Audit=true/all-open save both succeed on 03ef85eec652. RelinquishOwnership clears both owners without changing loading state; folder history migration and persisted Enter reuse are demonstrated. No executable defect was found in these archives. Keep the existing release; next implement/test an explicit reopen/ownership/default-workset and per-workset element comparison, repeat all-open detached ownership release, then proceed to sequential and two-process proof. See `docs/field-test-2026-10-17-round3.md`.

Manual reopen update, 17 October 2026: Revit recognizes the saved detached result as File-Based Central and creates/opens a fresh local from it through Recent files. Both worksets appear ownerless and closed in a screenshot, but MakeEditable/MakeNoneditable commands occur in the same session; there is no workset Open or geometry verification. Preserve this positive fresh-local evidence without marking controlled persisted ownership, AllEditable defaults or element preservation complete. Clarify the manual Open versus ownership controls; keep the same executable. See `docs/field-test-2026-10-17-reopen4.md`.

Fifth archive update, 17 October 2026: another closed-workset detach repeats guarded release in 199 ms, giving seven successful Probes in total. The actual RVT and all 13 matching backup streams are supplied; BasicFileInfo confirms the new central path. The journal now records PartitionsLoad twice and successful 3D activation, but these occur in the original Probe document without a close/reopen. One separate launch is explicitly cancelled before starting Revit. Keep the executable; use the existing saved result for the remaining disk-reopen control, then add source/output per-workset element comparison to diagnostic verification before advancing to queues. See `docs/field-test-2026-10-17-round5.md`.

Sixth archive update, 17 October 2026: journal.0001 now confirms a fresh-session direct Open:Central of the saved 19.19.04 result, both named worksets set Open=Yes, and plan/3D/schedule activation. Both dropdown names initially report noneditable; exact Owner/default-state snapshots are absent. The main loaded storage stream matches the source in uncompressed bytes (287,085,703) and internal count (282,926), without proving per-workset identity preservation. No manual save or ownership release is executed. Close the manual smoke-test loop, keep the current release, and implement the remaining instrumented comparison before later queue/parallel stages. See `docs/field-test-2026-10-17-round6.md`.

| Area | v1.0 | v1.1 |
| --- | --- | --- |
| Input | One `RSN://` folder; list its models; exclude by number | A text file of full `RSN://…/model.rvt` paths from any folders |
| Processes | One new Revit process per run | One new Revit process per group (groups separated by blank lines), running in parallel |
| Order | Sorted by name | Exactly as in the file |
| Revit Server REST | List one folder | Existence pre-check of listed models (non-recursive, per folder) |
| Run folder | `<server path joined by _>_<timestamp>` | `Revit_Batch_<yyyy.MM.dd.HH.mm.ss>`, all results flat in its root |
| New behaviour | — | Duplicate-path error, `_02` name-collision suffix, `#` comments, summary + confirmation, session-count warning |
| Worksets prompt labels | «Все пользовательские наборы закрыты/открыты» | Customer labels restored: «Редактируемые» / «Все» (behaviour on open unchanged) |
| Detach default worksets | Not specified (the API default `AskUserToSpecify` would apply) | The new central's `OpenWorksetsDefault` follows the run's workset choice: `AllEditable` / `AllWorksets` (decision 26) |
| Add-in signing | Not decided | Unsigned add-in; one manual Revit start answering «Всегда загружать» after installation (decision 27) |
| Revit build | Assumed | `Revit.exe` file version checked before the first prompt; exit with the ТЗ section 2 message on a mismatch |
| Message rules | Code module | Data-driven rules file; unknown messages logged with identifiers; an unknown message pauses only its own session |

Unchanged: Revit 2025.1 build 25.1.0.44 only; local vs detach-and-preserve semantics; Audit; workset behaviour on open; normal link loading; output filenames; three agreed automatic responses; save-failure handling; no global UI automation; proof of concept first.

## Direction

The tool runs on the client workstation in the user's interactive Windows session, where Autodesk Revit 2025.1 (build 25.1.0.44) is installed. Revit Server remains the storage and model-transfer layer. No job service is installed on the Revit Server host and no Revit runs there.

Code can be developed on a separate Windows machine. Verifying model operations requires a workstation with the target Revit build and access to a test Revit Server folder. Without that environment, only building and checking Revit-independent logic is possible, and integration must not be claimed as verified.

## Architecture

Stack: C#, .NET 8, Windows x64. Use `net8.0-windows` for projects with Windows dependencies. Reference `RevitAPI.dll` and `RevitAPIUI.dll` from the installed 2025.1 build with copy-local disabled. Never substitute API assemblies from another Revit version and never ship Autodesk DLLs as the tool's own dependencies.

Solution layout:

- `RevitBatch.Core` — no Revit API dependency. List-file parser, RSN path model and normalisation, grouping, duplicate detection, run timestamp and run-folder naming, output name fields and collision suffixes, path-length estimate, statuses and state transitions, contracts (`RunPlan`, `SessionManifest`, `JobEvent`, `SessionResult`, `RunSummary`).
- `RevitBatch.Server` — Revit Server Admin REST client used only for the existence pre-check. Configurable endpoint, timeouts, classification of outcomes. No recursive traversal.
- `RevitBatch.Launcher` — console encoding, `Revit.exe` build check, Russian console prompts and validation, pre-check, summary and confirmation, run-folder creation, session manifests, starting Revit processes, handshake, monitoring all sessions, final summary.
- `RevitBatch.Addin` — loaded into every Revit 2025 process by a normal `.addin` manifest; stays dormant unless the process was started for a session of a run. Per-session queue, model operations, message rules, event writing.
- `RevitBatch.Tests` — tests of independent logic and component contracts. They must not simulate success of real Revit operations.
- `deploy` — `.addin` template, install/uninstall of the tool's own files only, launcher `.bat`, example settings, example rules file, example list file, instructions.

The `.bat` only starts the Launcher; it contains no window, model or process logic. The Launcher starts `Revit.exe` processes directly.

### Configuration

A settings JSON file shipped next to the Launcher. No user names or server names are hard-coded.

- `revitExePath` — optional; otherwise detect the installed Revit 2025 and verify the build. Do not hard-code the install folder.
- `revitArguments` — optional extra switches, for example `/language RUS` (documented in the Revit 2025 help) or `/nosplash` (community-documented; verify on 25.1.0.44). Never `/runhidden` or `/noninteractive`, because documents and paused dialogs must stay visible. Never put job data in custom command-line arguments: unknown arguments can make Revit exit silently.
- `revitServerRestEndpoint` — URL template with a `{server}` placeholder. Default `http://{server}/RevitServerAdminRESTService2025/AdminRESTService.svc`. The year in the service name must match the Revit Server release (2025), with no update suffix. Scheme, port and the full base URL can be overridden per server. Confirm in Stage 0.
- `restTimeoutSeconds`.
- `restCredentialHosts` — allow-list of hosts that may receive the user's Windows credentials (in addition to the hosts in the workstation `RSN.ini`); see the pre-check, step 8.
- `restUseProxy` — whether REST requests use the system proxy; the shipped default follows the Stage 0 finding.
- `sessionWarningThreshold` — default `4`.
- `sessionStart` — stagger mode (staggered by default) and the minimum gap between starts (a few seconds).
- `sessionReadinessTimeoutSeconds` — suggested default `180`; after it elapses the next session is started even if the previous one has not reported `ready` (see "Sessions, handoff and isolation").
- `maxResultPathLength` — default `250`; the effective value is fixed after Stage 1 (see "Run, naming and output").
- `rulesFile` — path of the message-rules file.
- `contentionRetry` — number of retries (default 2) and pause for `CentralModelContentionException` (see "Model operations").
- `fallbackLogFolder` — default `%LOCALAPPDATA%\RevitBatch\logs` (the ТЗ's start-up log folder).
- `testFaultInjection.saveFailureLine` — test-only (ТЗ П15); unset by default; see "Save errors".

The settings file is read at Launcher start and re-read when the user chooses `[1] - Повторить проверку` in the pre-check, so a corrected REST address applies without restarting.

### List file (normative; ТЗ section 4)

Implement exactly; every rule needs a unit test. Required fixtures:

- `examples/Revit_Batch_customer-example.txt` — 3 sessions: 3, 4 and 2 models (ТЗ 4.1, П19);
- `examples/Revit_Batch_acceptance-test.txt` — 2 sessions of 2 models (ТЗ 12.2);
- `examples/Revit_Batch_parser-edge-cases.txt` — the П01 cases (blank lines at the start, end and in a row, comments inside a group, tabs and spaces, a quoted path, `\` separators, `rsn://` and `.RVT` in other case); the expected grouping is written in its header comments;
- `examples/Revit_Batch_parser-errors.txt` — the П02 line errors with the expected line numbers in its header comments.

The repository fixtures are UTF-8. The test project additionally re-encodes the edge-case fixture as UTF-8 with BOM, UTF-16 LE with BOM and Windows-1251, with CRLF and LF line endings, and asserts an identical parse result (П01). File-level errors (missing file, file without paths) are tested with generated files.

Line-processing order (ТЗ 4.2, in exactly this order):

1. Decoding: a BOM selects UTF-8 or UTF-16 LE/BE. Otherwise decode as strict UTF-8 with `new UTF8Encoding(false, throwOnInvalidBytes: true)` and catch `DecoderFallbackException`; the default `Encoding.UTF8` silently replaces invalid bytes, so the fallback would never trigger. If the bytes are not valid UTF-8, decode as Windows-1251. On .NET 8, call `Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)` once at start-up, otherwise `Encoding.GetEncoding(1251)` throws `NotSupportedException`.
2. Split lines on CRLF, LF or CR. Line numbers are 1-based physical lines and are used in every error message.
3. Trim leading and trailing spaces and tabs (ТЗ 4.2). A BOM is consumed by decoding (step 1); any other U+FEFF or U+00A0 is an ordinary character.
4. Empty line → group separator. Consecutive separators collapse; leading/trailing separators are ignored.
5. A line that now starts with `#` is a comment: ignored, neither separates nor creates a group. `#` inside a path is a normal character.
6. If the line starts and ends with `"`, strip exactly one pair and trim spaces and tabs again. An empty result (for example the line `""`) is the error «пустой путь».
7. Replace every `\` with `/` in the whole line, so `RSN:\\revit\…` is also accepted.
8. Validate (ТЗ 4.3): scheme `RSN://` (case-insensitive); a non-empty server that is a valid host name or IP address (`Uri.CheckHostName(server) != UriHostNameType.Unknown`), checked here so that the pre-check never builds an invalid URI; at least a model segment after the server, with optional folder segments between them; the final segment ends in `.rvt` (case-insensitive); no empty segments (double separators); no `.` or `..` segments; no Windows-invalid characters (`<>:"|?*`, control characters) in any segment.
9. Duplicate key: `RSN://` + server + segments joined by `/`, upper-cased with `ToUpperInvariant`. A repeated key anywhere in the file is an error; every repeat refers to the line of the first occurrence (ТЗ 4.4 example: «строка 6: путь повторяется (впервые указан в строке 2): …»).
10. File-level errors use the ТЗ 4.4 texts: «Файл не найден: <путь>.», «Не удалось прочитать файл <путь>: <причина>.», «В файле <путь> нет ни одного пути к модели.»
11. All errors are collected and shown together under «Ошибки в файле <путь>:»; nothing is launched; the path prompt repeats (the same path may be entered again after editing).
12. The file is read once; a byte-for-byte copy of the original file is written to `_logs\list.txt` after the run folder is created.

Session index = 1-based group index. Model order within a group = file order.

### Run, naming and output (ТЗ section 6)

- Run timestamp: taken once at Launcher start, local time, formatted `yyyy.MM.dd.HH.mm.ss` with invariant culture.
- Run folder: `<output root>\Revit_Batch_<timestamp>`; if it exists, `_02`, `_03`, …. The name is computed for the summary and re-checked when the folder is actually created after confirmation. If it has been taken meanwhile, the next free suffix is used and the actual name is printed and logged. If the folder cannot be created, the reason is shown, the output-path prompt (step 5) repeats and the summary is shown again.
- Output names: local `<model>_<Revit user>.rvt`, detach `<model>_отсоединено.rvt`, where `<model>` is the last path segment from the list file without `.rvt`. Windows username replaces the Revit username only when the latter is unavailable, and only in the filename.
- Collisions: allocate case-insensitively across the whole run in file order (top to bottom, all groups). The first keeps its name; later conflicts get `_02`, `_03`, … before `.rvt`. The .13 planner checks complete displayed and Windows-estimated names: numeric usernames can collide with literal numeric model endings even with different base names. Actual Revit usernames still require validation before native execution; base-name grouping alone is insufficient. Suffixes remain computed before processing.
- The manifest carries the output name as structured fields per model, never as a string template with a placeholder (model names may contain braces): `baseName` (last path segment without `.rvt`), `mode`, `needsUserSuffix` (true in local mode), `collisionSuffix` (`""`, `_02`, …). The add-in composes `<baseName>_<user><collisionSuffix>.rvt` (local) or `<baseName>_отсоединено<collisionSuffix>.rvt` (detach) by concatenation; no substitution is performed.
- Invalid filename characters in generated names (e.g. in a username) become `_`; resulting collisions are resolved by the same suffix rule.
- Never overwrite. Before `CreateNewLocal` / `SaveAs`, the add-in checks that the target does not exist; if it does, the model is `Пропускается` with the reason «файл уже существует».
- Path length (ТЗ 6.4). A configurable `maxResultPathLength` (default 250, below the 259 visible characters of `MAX_PATH` = 260, which includes the terminating null; Win32 `CreateDirectory` limits a folder path to 248 characters including the null) is checked at step 5 for every model. The check covers the result `.rvt` path and the `<file>_backup` folder Revit creates next to it, including the longest file name Revit writes inside that folder (verify the names and lengths in Stage 1). In local mode the Revit username is unknown before launch, so the estimate uses the sanitised Windows username. On a violation, list the affected list-file lines with their path lengths and repeat the output-path prompt. At run time the add-in re-checks the real path before `CreateNewLocal` / `SaveAs`; if it is too long (for example, the Revit username is longer than the Windows username), the model is `Пропускается` with the reason.
- Revit creates `<file>_backup` folders next to saved workshared files; this is expected and not the tool's output.

### Revit Server pre-check (ТЗ section 5.1)

The Revit API cannot tell whether an RSN path points to an existing model, so the check belongs in the Launcher. The algorithm below is a desk-research candidate (sources: the Revit Server REST API Reference as quoted by The Building Coder, Autodesk ADN samples, and community clients). Stage 0 must confirm each point on the deployed server and record the results in `docs/environment.md`.

1. Group the listed models by RSN host (case-insensitive). The host in `RSN://<host>/…` is the Revit Server Host. Query the Host itself, never an Accelerator: an Accelerator's REST service reflects its own cache tree.
2. For each host, call `GET {base}/serverProperties` once as a liveness and version probe. A GET on the bare base address returns 404 by design. If the probe fails, every model on that host is `Unverified` with the reason.
3. For each distinct folder that contains listed models, call `GET {base}/{path}/contents` exactly once. `{path}` is the folder segments joined with `|`, and the root is `|` alone. For example, `RSN://revit/01-26-1/AR/x.rvt` gives `{base}/01-26-1|AR/contents`. Escape each segment separately with `Uri.EscapeDataString` (UTF-8; a space becomes `%20`, never `+`). Log the exact request line, and check in Stage 0 whether .NET sends `|` raw or as `%7C` and whether RS 2025 accepts it.
4. With a 200 response, the model is `Found` if some `Models[].Name` (file name including `.rvt`) equals the listed name under `OrdinalIgnoreCase`. If the name appears only in `Folders[]` or not at all, the model is `Missing`. `contents` is single-level, so there is no recursion.
5. A 404 on a folder does not prove it is missing: an unknown endpoint, a wrong service year, or IIS request filtering also produce 404 (a `+` or an escaped `%` in a name is rejected as double escaping, 404.11). Only to confirm such a not-found folder, list its ancestor folders upwards, one call per level, up to and including the server root `|`; never descend, and never list ancestors of a folder that returned 200. Compare `Folders[].Name` with the next segment under `OrdinalIgnoreCase`. If an ancestor's `Folders[]` lacks the next segment, the models are `Missing` (shown with «(папка не найдена)», ТЗ 5.1). If the ancestors show the folder exists but it cannot be listed, the models are `Unverified` with the reason "server rejected the path". If no ancestor up to the root returns 200, the models are `Unverified` with the reason "folder cannot be listed".
6. A 400, 401, 403, 5xx, a timeout or an unparsable body (parsing must tolerate a UTF-8 BOM) makes the model `Unverified`, with a reason such as access denied or server error. Characters in ASP.NET's `requestPathInvalidCharacters` (`&`, `:`, `*`, `<`, `>`, `\`) produce HTTP 400, not 404; `:`, `*`, `<`, `>` and `\` cannot occur after the list-file grammar, but `&` can.
7. Send the headers `User-Name` (Windows username), `User-Machine-Name` (machine name) and `Operation-GUID` (a new GUID per request). They are informational session data, not authentication. Header values must be ASCII, because .NET `HttpClient` throws on non-ASCII values and the customer's Windows username is Cyrillic. Replace non-ASCII characters (for example with `_`) or transliterate.
8. Credentials and proxy. Anonymous access is the documented default. Set `HttpClientHandler.UseDefaultCredentials = true` only for hosts listed in the workstation `RSN.ini` or in `restCredentialHosts`, so a REST node hardened with Windows authentication still works; never send the user's Windows credentials to an arbitrary host named in a list file. Proxy use follows `restUseProxy` (`HttpClientHandler.UseProxy`); log which proxy each request used. Stage 0 records whether the system proxy applies to each Revit Server host, and the shipped default follows that finding. Build each base URI only from a host token that already passed the list-file grammar, and still use `Uri.TryCreate` and treat a failure as `Unverified`.
9. Log `Models[].ModelSize` for every listed model. It is used later to calibrate the memory warning.

Outcome handling:

- Any `Missing` → show them under «Модели не найдены на Revit Server:» with line numbers and repeat the file prompt, even if other models are `Unverified` (ТЗ 5.1).
- Otherwise any `Unverified` → for each host with `Unverified` models (in order of first appearance; other hosts are not prompted), prompt «Не удалось проверить наличие моделей на Revit Server: <причина>.», where the reason names the host, with `[1] - Повторить проверку`, `[2] - Продолжить без проверки`, `[3] - Отмена`.
  - `[1]` re-reads the settings file and repeats the check.
  - `[2]` leaves only the `Unverified` models unchecked; `Found` models stay checked. The choice and the unverified line numbers are logged. A model that turns out to be absent gets «Пропускается» when it is opened.
  - `[3]` exits without launching Revit or creating the run folder.
- The summary line is one of the ТЗ 5.2 variants: «Наличие моделей на сервере: проверено» (every model `Found`), «Наличие моделей на сервере: не проверено (пропущено пользователем)» (no model `Found`), or otherwise «Наличие моделей на сервере: проверено частично (<сервер> — проверено; <сервер> — пропущено пользователем)», where a host is «проверено» only if all its models are `Found`. If a single host is only partly verified, it is listed as «<сервер> — проверено частично»; this per-host wording is implementer-written and listed in the user guide.

REST runs over HTTP (port 80) to the Host, while model traffic uses net.tcp (port 808) and may go through an Accelerator. REST can therefore fail where `RSN://` works; that is why option `[2]` exists. The pre-check is a snapshot: opening can still fail later and is handled as an open error.

Stage 0 may also evaluate whether the Launcher should warn the user when a host is missing from the workstation's `RSN.ini` (`C:\ProgramData\Autodesk\Revit Server 2025\Config\RSN.ini` — confirm the path), because Revit validates hosts against it. Such a warning is not in ТЗ v1.1 and needs an owner decision before it is implemented.

### Prompts and validation (ТЗ sections 2 and 5)

- At start, before anything else is printed or read, set `Console.OutputEncoding = Encoding.UTF8` and `Console.InputEncoding = Encoding.Unicode` (UTF-16). The default OEM code page (866 on a Russian Windows) has no `—`, `«` or `»`, so verbatim ТЗ strings would print as `?` and typed or pasted paths with such characters would be corrupted. Verify in Stage 3.
- Build check before the first prompt (ТЗ 2, decision 28): read the file version of the `Revit.exe` that will be started (`revitExePath` or the detected Revit 2025). If it is not 25.1.0.44 or Revit 2025 is not found, print «Требуется Revit 2025.1 (сборка 25.1.0.44); найдено: <версия или «не установлен»>.» and exit without launching Revit.
- Prompts in ТЗ order and wording: «Выберите файл со списком файлов:», «Выберите вариант открытия файлов:», «Выполнить проверку моделей?», «Выберите способ открытия рабочих наборов:», «Укажите путь для сохранения файлов:», with the option lines exactly as in ТЗ 5.
- Option prompts accept only the listed numbers. Any other value is rejected with an implementer-written Russian message and the prompt repeats; empty input repeats the prompt silently.
- Path prompts accept a path in double quotes (drag and drop) and, for the output path, a trailing `\`. The output path must exist and be writable: create and delete a probe file. Then run the path-length check (see "Run, naming and output"). On any failure, show the reason and repeat the prompt.
- Ctrl+C or closing the window before confirmation exits without launching Revit and without creating the run folder. On every exit without launching Revit, print the path of the start-up log (`fallbackLogFolder`).

### Summary and confirmation (ТЗ section 5.2)

Print the list file, modes, pre-check outcome (one of the three ТЗ 5.2 lines), run folder, session count and every session's models with their output names. In local mode the Revit username is unknown before launch, so the name shows `<пользователь Revit>`. If the session count exceeds `sessionWarningThreshold`, print the ТЗ warning text before the question. Ask «Начать обработку?» `[1] - Да` / `[2] - Нет`. `[2]` exits without launching Revit or creating the run folder. There is no hard session limit.

### Sessions, handoff and isolation (ТЗ sections 8 and 10.1)

- Each run has a `RunId`. Each group becomes a session with a 1-based `SessionIndex`, its own manifest (`_logs/session-<N>.manifest.json`), a one-time token, and its own event file.
- The manifest holds: `RunId`, `SessionIndex`, token, mode, Audit, workset option, run folder, rules snapshot path, `maxResultPathLength`, the test-only fault-injection setting when active, and models (`lineNumber`, `rsnPath` and the output name fields `baseName`, `mode`, `needsUserSuffix`, `collisionSuffix`).
- Before the first process starts, the Launcher writes `_logs/run-plan.json` with every session and model (line number, RSN path, output name fields). It is the record of what was planned even if the Launcher is closed later.
- Start each process with `ProcessStartInfo` (`UseShellExecute = false`, `WorkingDirectory` = the folder of `Revit.exe`, as Revit Batch Processor does), passing the manifest path and token only through that process's environment. Never use `setx` or user/machine environment variables. Do not put the Revit processes in a job object that kills them when the Launcher exits. Right after `Process.Start`, the Launcher writes `_logs/session-<N>.pid` (PID and start time) and prints «[Сеанс N] Revit запущен, PID <номер>». A session counts as started from this moment (ТЗ 8).
- In `OnStartup` the add-in stays dormant when the variables are absent: it registers no document, dialog or failure handlers and creates no UI. That is the case for every Revit the user starts manually. Revit loads every `.addin` in the per-user and all-users folders in every process, and there is no switch to restrict loading, so dormancy is the only isolation. Keep the manifest's assembly a thin bootstrap that loads the job engine only when a session is detected.
- When the variables are present, the add-in validates itself without waiting for the Launcher (which may already be closed): it reads the manifest, checks the token, claims the session atomically (creating a claim file with `FileMode.CreateNew`), removes the variables from its own process environment, and checks that the file version of its own `Revit.exe` (`Process.GetCurrentProcess().MainModule.FileName`) is 25.1.0.44. If any check fails, it writes the reason to its result file and events (`failedToStart`), unregisters all handlers and processes nothing.
- After `ControlledApplication.ApplicationInitialized`, it emits `ready` with `RunId`, `SessionIndex`, PID, `VersionNumber`, `SubVersionNumber`, `VersionBuild` and `Application.RecordingJournalFilename`, and starts its queue. The journal name lets each session's failures be diagnosed in Revit's own journal. Precedent: Revit Batch Processor uses the same per-process environment-variable handoff and dormant add-in pattern on Revit 2025. Confirm it on 25.1.0.44.
- The Launcher does not gate the add-in. It compares the PID reported in `ready` with the process it started and logs any anomaly; it never contradicts what the add-in actually processed. A session is `FailedToStart` only when `Process.Start` throws, the add-in reports a failed self-validation or the process exits before `ready`; its models become `NotProcessed(failedToStart)` with the reason.
- Start sessions staggered by default: start session k+1 after session k reports `ready` or after `sessionReadinessTimeoutSeconds` elapses (suggested default 180), with a minimum gap of a few seconds. The readiness timeout only releases the start of the next session; it never fails a live process. A session that reports `ready` late (for example, after the user answered a start-up dialog) is processed normally. ТЗ 9.2 «не подтвердил готовность» is implemented as: the process exited (or failed self-validation) before `ready`; a live process that has not yet reported `ready` stays «Запускается» (ТЗ 8, П18). Keep the stagger configurable. No Autodesk guidance either way was found. Simultaneous starts can overlap on the licence check and sign-in, first-run `Revit.ini` creation, add-in loading I/O, and startup dialogs. Stage 1 decides whether a simultaneous start is safe.
- Prerequisites, checked or documented by the Launcher and the installer:
  - Revit 2025 has been started interactively at least once for this Windows user.
  - The user has answered «Всегда загружать» to Revit's unsigned add-in prompt once, because the add-in ships unsigned (decision 27). Otherwise every parallel process blocks on that modal dialog before the add-in can run.
- Sessions never communicate with each other. Each writes only its own files. Apart from its own files (`run.log`, `list.txt`, `run-plan.json`, manifests, `.pid` records, `summary.*`), the Launcher only reads the sessions' files, so no sockets, HTTP server or database are needed.
- Revit API events are per process, so isolation between processes mainly means no global UI automation and no shared mutable files.
- Failure isolation: a session that waits for the user, fails or exits never blocks the others. The Launcher detects process exit separately and marks that session's models without «Готово» as `NotProcessed(interrupted)`.
- Closing the Launcher or pressing Ctrl+C after confirmation (ТЗ 8, 10.3, decision 29; both behave the same):
  - sessions already started continue and keep writing their logs and results to `_logs`;
  - sessions not yet started are never started; their models are `NotProcessed(notStarted)` with the reason «сеанс не запущен: окно Launcher закрыто», which can be read from `run-plan.json` and the missing `.pid` records;
  - handle `Console.CancelKeyPress` and `PosixSignalRegistration.Create(PosixSignal.SIGHUP, …)` (on Windows it receives `CTRL_CLOSE_EVENT`, with a few seconds before termination) to log which sessions were not started; this is best effort, the run plan remains the authoritative record;
  - the combined report (`summary.json`, `summary.txt`) is written only if the Launcher stays open until all sessions have finished; otherwise the per-session `session-<N>.result.json` files are authoritative;
  - a session that crashes while the Launcher is closed has no result file; its models without «Готово» in its session log count as not processed because of the interruption.

### Execution inside Revit

Identifiers in this and the next two sections come from desk research against the Revit 2025 API reference (revitapidocs.com/2025 mirrors RevitAPI 25.0.0.0; nothing is published per 2025.1), the Revit 2025 developer guide, The Building Coder and community add-ins. Every identifier must be confirmed by compiling against the 25.1.0.44 assemblies, and every behaviour by the Stage 1 proof of concept.

- **Open, save and next steps.** Run every model step inside `IExternalEventHandler.Execute(UIApplication)`, raised by `ExternalEvent.Create(handler).Raise()`. `OpenAndActivateDocument` "may not be called from inside an event handler". Autodesk (The Building Coder) confirms that External Events do not share that restriction.
- **Startup events.** `ControlledApplication.ApplicationInitialized` and `Idling` may only raise the first `ExternalEvent`, emit `ready` and keep the queue awake (see "Wake-up"); they never run model steps themselves. Do not keep `IdlingEventArgs.SetRaiseWithoutDelay()` permanently: it pins a CPU core, which is costly with several Revit processes. It is used only while the session's queue has pending work.
- **`Raise()` result.** It returns `Accepted`, `Pending`, `Denied` or `TimedOut`; log it and handle each. Revit runs external events only when no command or edit mode is active, so an open modal dialog naturally holds the queue.
- **Next step.** At the end of `Execute`, after the result is recorded, raise the event for the next step.
- **Wake-up (must verify).** Revit processes a raised `ExternalEvent` only when its idle loop runs, and with no UI activity it may not run. The Building Coder (https://jeremytammik.github.io/tbc/a/1074_roomedit_extern_event.htm) observed that Revit "does not actually call the external event Execute method until a cursor movement or some other system event wakes it up". Job processes are expected to run in the background while the user works elsewhere (ТЗ 10.1). Therefore, while a session's queue has pending work, keep a `UIApplication.Idling` subscription that calls `IdlingEventArgs.SetRaiseWithoutDelay()`, so raised events are processed without user input; remove the subscription when the queue ends. Never simulate input or steal focus.
- **Stage 1 must confirm:** that an `ExternalEvent` raised from `ApplicationInitialized` executes on a freshly started Revit sitting on its Home screen without user input, and that every chained step executes with the job windows minimised or behind another application (see the Stage 1 list).
- **No transaction around open or save.** There must be no open transaction or transaction group during `OpenAndActivateDocument` or `SaveAs`/`Save`.
- **Single thread.** No Revit API calls from `Task.Run` or other background threads.
- **One model at a time.** Process exactly one model at a time per process, and guard against re-entrancy.
- **No timeouts.** A long Revit call or an open dialog is not a crash. Process exit is detected separately, and there is no kill-by-timer.

States:

- Run: `Preparing → InputValidated → PreChecked | PreCheckPartial | PreCheckSkipped → Confirmed → Launching → Running → Completed | CompletedWithSkips | Interrupted`, or `Cancelled` before launch.
- Session: `NotStarted | Starting → Ready → Processing ⇄ AwaitingUser → Completed | Interrupted | FailedToStart`.
- Model: `Pending → CreatingLocal (local mode) → Opening → [AwaitingUser] → Saving → Done | Skipped(reason) | NotProcessed(reason)`, where the `NotProcessed` reason is one of `failedToStart`, `notStarted`, `interrupted`.

Displayed statuses (ТЗ 10.2, verbatim):

| Internal state | Shown as |
| --- | --- |
| Model `Pending` | «Ожидает» |
| Model `CreatingLocal`, `Opening` | «Открывается» |
| Model `Saving` | «Сохраняется» |
| Model `Done` | «Готово» |
| Model `Skipped(reason)` | «Пропускается» (with the reason) |
| Model or session `AwaitingUser` | «Ожидает ответа пользователя» (the session line also shows the PID) |
| Model `NotProcessed(reason)` | «Не обработана: <причина>» |
| Session `Starting` | «Запускается» |
| Session `Ready`, `Processing` | «Готов к работе» |
| Session `Completed` | «Завершён» |
| Session `Interrupted` | «Прерван: <причина>» |
| Session `FailedToStart`, `NotStarted` | «Не запущен: <причина>» |

The reason for `notStarted` is «сеанс не запущен: окно Launcher закрыто» (ТЗ 8). Other reasons are implementer-written Russian texts listed in the user guide.

### Model operations

**Paths.** Convert each line with `ModelPathUtils.ConvertUserVisiblePathToModelPath(string)`. The declared return type is `ModelPath`, so check `ServerPath == true` rather than casting. `ModelPathUtils.IsValidUserVisibleFullServerPath(string)` checks syntax only; the Launcher replicates that rule (see the list-file grammar). Log `CentralServerPath` and `ConvertModelPathToUserVisiblePath` for each model.

**OpenOptions common to both modes.**

- `Audit` = the run's Audit choice. Audit "will increase the time and memory required to open the file".
- `SetOpenWorksetsConfiguration(new WorksetConfiguration(WorksetConfigurationOption.CloseAllWorksets))` for `[1] «Редактируемые»`, or `OpenAllWorksets` for `[2] «Все»`. `CloseAllWorksets` closes every user workset regardless of owner or editability, and system worksets are always open. Neither deletes anything.
- Leave `AllowOpeningLocalByWrongUser` and `IgnoreExtensibleStorageSchemaConflict` false. The latter erases extensible-storage data when true.
- Never use `DetachFromCentralOption.ClearTransmittedSaveAsNewCentral`, which resaves in place.
- Open with `UIApplication.OpenAndActivateDocument(ModelPath, OpenOptions, detachAndPrompt: false)` so the document is visible in the UI. The cloud overload is not used.

**Exception mapping.** Map every exception to a `Пропускается` reason, leave Revit running, and continue with the next model.

- `CreateNewLocal` can throw:
  - `FileArgumentAlreadyExistsException` (target exists);
  - `InvalidOperationException` ("File already exists!", "Revit Server does not support local models", Revit LT);
  - `ArgumentException` (not workshared, not saved in the current version, transmitted, invalid path, …);
  - `CentralModelAccessDeniedException`;
  - `CentralModelContentionException` ("locked by another user" / "being accessed by another client");
  - `CentralModelException` ("central model is missing");
  - `RevitServerCommunicationException`;
  - `RevitServerInternalException`.
- `OpenAndActivateDocument` can throw:
  - `OperationCanceledException` (cancelled by the user or by an event callback);
  - `CannotOpenBothCentralAndLocalException`;
  - `CorruptModelException`;
  - `WrongUserException`;
  - `CentralModelException`;
  - `FileArgumentNotFoundException`;
  - `InsufficientResourcesException`;
  - `RevitServerCommunicationException`.
- `CentralModelContentionException` is plausible with parallel sessions on one server. Retry it a bounded, configurable number of times (default 2, with a pause of tens of seconds), log every attempt, and only then skip. Stage 1 measures how often it occurs.

**Local mode** (`[1] - Создать новый локальный`):

1. `WorksharingUtils.CreateNewLocal(sourceServerPath, targetFilePath)`. It copies the central to a new local and does not open it. There is no overwrite parameter, and the target folder must already exist; the Launcher creates the run folder.
2. Open the local with `DetachFromCentralOption.DoNotDetach` and the common options.
3. Check the open document:
   - `IsWorkshared && !IsDetached`;
   - `GetWorksharingCentralModelPath()` is a server path equal to the source RSN path (case-insensitive). Guard the call with `IsWorkshared`, because it throws for non-workshared documents;
   - optionally `BasicFileInfo.Extract(localPath)` shows `IsLocal` and a `CentralPath` equal to the source.
   If a check fails, the model is `Пропускается` ("локальная копия не связана с исходной моделью"). The document stays open.
4. Save with `Document.Save(new SaveOptions())`. Success is the call returning without an exception; file size and timestamp are logged as evidence only. `Save` throws `CentralModelException` if the Revit username changed since the local was created.
5. Stage 1 confirms:
   - whether `Save` writes an unmodified document, and whether Audit marks it as modified;
   - whether `CreateNewLocal` and opening need the host in the workstation `RSN.ini`, as is reported for `Application.CopyModel`.

**Detach mode** (`[2] - Отсоединить от файла хранилища`):

1. Open the RSN `ModelPath` directly with `DetachFromCentralOption.DetachAndPreserveWorksets`, the common options and `detachAndPrompt: false`. Check `IsDetached && IsWorkshared`. `PathName` and `Title` are empty for a detached document, so the add-in builds the `<model>_отсоединено.rvt` path itself.
2. Save with `Document.SaveAs(targetPath, options)`, where:
   - `options = new SaveAsOptions { OverwriteExistingFile = false }`;
   - `options.SetWorksharingOptions(new WorksharingSaveAsOptions { SaveAsCentral = true, OpenWorksetsDefault = <see below>, ClearTransmitted = false })`.
   `SaveAsCentral` "must be true" for a detached model. Setting `ClearTransmitted` on a non-transmitted model throws.
3. `OpenWorksetsDefault` follows the run's choice **[Owner, decision 26]**: `[1] «Редактируемые»` → `SimpleWorksetConfiguration.AllEditable`, `[2] «Все»` → `SimpleWorksetConfiguration.AllWorksets`. The API default `AskUserToSpecify` is not used. Expectation, not yet verified: in the new central no user owns user worksets, so `AllEditable` opens none. Stage 1 verifies it by recording `Workset.Owner` and `Workset.IsEditable` for every user workset (`FilteredWorksetCollector(doc).OfKind(WorksetKind.UserWorkset)`) right after `SaveAs(SaveAsCentral = true)`.
4. If Stage 1 shows that the worksets are owned by the saving user, the add-in relinquishes them right after `SaveAs`, so that decision 26 holds (decision 34; candidate API: `WorksharingUtils.RelinquishOwnership` with `RelinquishOptions` and `TransactWithCentralOptions`; verify in Stage 1). Log the owners before and after.
5. After saving, check that the open document is no longer detached and that its central path is the new file. Revit 2025 help: locals of the old central cannot synchronise with the new one and vice versa, which is the required independence.
6. Elements of worksets closed during the detached open must survive `SaveAs`. Stage 1 verifies this by comparing per-workset element counts (ТЗ П07).
7. If the exact build needs an intermediate local copy, keep that step inside this operation; do not change the user scenario.

**Fallback.** `RevitServerTool.exe` 2025 `createLocalRvt` is a fallback only after a confirmed need. There is no automatic switching after an arbitrary exception. Check the owner of the resulting local and that the Revit user can open it. Never copy Revit Server internal folders.

**Links** load normally: no forced loading, re-pathing or copying.

**Version check.** It is not documented which string `Application.VersionBuild` returns on 25.1.0.44: possibly `25.1.0.44`, `20240516_1515(x64)` or the same as `VersionNumber`.

- The Launcher checks the `Revit.exe` file version (25.1.0.44) before the first prompt and exits with the ТЗ section 2 message on a mismatch (see "Prompts and validation").
- The add-in checks the file version of its own `Revit.exe` (25.1.0.44) during self-validation and reports `VersionNumber`, `SubVersionNumber` and `VersionBuild` in `ready`; these values are logged.
- Stage 1 records the actual API values; whether an additional API-level comparison is useful is decided after Stage 1.
- `RevitProductUtility.GetAllInstalledRevitProducts` was fixed only in 2025.1, so do not rely on it alone.

### Messages and errors (ТЗ section 9)

**Mechanisms.**

- `UIControlledApplication.DialogBoxShowing` (`DialogBoxShowingEventArgs`; subclasses `TaskDialogShowingEventArgs` and `MessageBoxShowingEventArgs` with `Message`) for dialogs. Match on `DialogId`, never on the localised text. `OverrideResult(int)` returns whether the code was accepted; log it. No document may be modified or saved inside this handler.
- `Application.FailuresProcessing` (`FailuresProcessingEventArgs`, `FailuresAccessor`) for model failures and warnings:
  - `GetFailureMessages()`, `FailureMessageAccessor.GetFailureDefinitionId()` and `GetSeverity()`;
  - `DeleteWarning` (warnings only), `SetCurrentResolutionType` + `ResolveFailure`;
  - `SetProcessingResult`: `Continue` after dismissing warnings, `ProceedWithCommit` after resolving errors.
  - `ResolveFailure` throws on a third attempt with the same type; guard against loops.

**Candidate identifiers for the three agreed responses** (desk research; confirm each on 25.1.0.44 with the Russian UI and real test models; screenshots are not identifiers):

1. «Один или несколько опорных элементов размеров сейчас некорректны» → permitted/available «Удаление опорных объектов»; only if explicitly unavailable, permitted/available «Удалить размер(ы)» (owner approval 26 October, ТЗ v1.4 §9.1).
   - Candidate: `BuiltInFailures.DimensionFailures.DimensionReferencesInvalid` ("One or more dimension references are or have become invalid") through `FailuresProcessing`.
   - Resolution: look up the definition with `Application.GetFailureDefinitionRegistry().FindFailureDefinition(id)` and pick the resolution type whose `GetResolutionCaption` is the agreed button (candidates: the default resolution or `DeleteElements`).
   - Severity on open: the customer's screenshot (`Скрипт для открытия файлов.docx`) shows the message under the header «Ошибка - необходимо исправить», so expect an error: resolve it with `SetCurrentResolutionType` + `ResolveFailure` and return `ProceedWithCommit` (`DeleteWarning` would throw for an error). The coordination-review screenshot shows «Предупреждение», which is consistent with a warning. Confirm both in Stage 1.
2. «Необработанные ссылки» → «Игнорировать и продолжить открытие проекта». Candidate: `DialogId` `TaskDialog_Unresolved_References`, answered with `OverrideResult(1002)`. Community journals list `1001` = Manage Links and `1002` = Ignore and continue. Confirm the button order in a 25.1 journal before relying on it.
3. «Для экземпляра связи требуется просмотр координаций» → «ОК». Candidate: `BuiltInFailures.LinkFailures.LinkInstanceNeedsReconcile` ("Instance of linked .rvt file needs Coordination Review"), a warning answered with `DeleteWarning` and `Continue`.

**Pitfalls.**

- Open-time warnings that no `FailuresProcessing` handler deals with reportedly surface as `DialogId` `Dialog_Revit_DocWarnDialog`. Answering that dialog with `OverrideResult` reportedly cancels the open (`OperationCanceledException`). Never answer it automatically: handle known warnings in `FailuresProcessing`, and leave the dialog to the user for anything unknown.
- It is not documented whether open-time failures reach `FailuresProcessing` for documents opened through `OpenAndActivateDocument` inside an `ExternalEvent`. Community tools rely on it. This is a must-verify Stage 1 item. A message delivered by neither mechanism is handled as unknown.
- Act only while this session has an operation in progress, and only on failures of the document being opened or saved. Previously opened documents in the same process are left alone. `PathName` and `Title` are empty for a detached document, so do not identify the document by them. Before each open and each save, snapshot the set of open documents. A failure is in scope only if `FailuresAccessor.GetDocument()` is not in that snapshot (the document being opened) or is the document being saved (kept from `UIDocument.Document` after `OpenAndActivateDocument` returns). Compare with `Document.Equals`, not reference identity; Stage 1 confirms this for a document that is still being opened. Check `FailuresAccessor.IsFailureResolutionPermitted` before `ResolveFailure` and log the result.
- An unknown failure seen in `FailuresProcessing` is only logged; if Revit then shows a dialog for it, that dialog arrives through `DialogBoxShowing` and is handled as an unknown dialog (`AwaitingUser`).

**Rules file.** Rules live in a data file (JSON) loaded at session start. Each rule names:

- a mechanism (`dialog` / `failure`);
- an exact identifier (`DialogId`, or the `FailureDefinitionId` GUID);
- an action: `overrideResult:<code>`, `deleteWarning`, or `resolve:<FailureResolutionType>`;
- whether to log it.

Never delete all warnings unconditionally. Matching on a window title alone is forbidden. A new rule is added from a logged identifier by following the Russian instruction shipped with the tool (Stage 6), without code changes or a rebuild (ТЗ 9.1, 11, П14).

**Unknown messages.** If a mechanism or identifier is ambiguous, treat the message as unknown. For an unknown message the add-in:

- takes no action;
- logs the `DialogId` or `FailureDefinitionId` GUID, the severity, the message text and the context, in a form that can be copied into the rules file;
- emits `AwaitingUser` when an unknown dialog is shown (`DialogBoxShowing`), and the Launcher shows the session as «Ожидает ответа пользователя» with its PID.

Other sessions continue. After the user answers, the current operation continues, or the model is `Пропускается` if the user cancelled the open (`OperationCanceledException`).

**Save errors.** The add-in reports a save error as «Пропускается: <имя модели> — ошибка сохранения: <причина>», leaves the unsaved document open and continues with the session's next model. An unsaved document is never closed automatically. In the Launcher console it is printed as «[Сеанс N] i/n Пропускается: <имя модели> — ошибка сохранения: <причина>» (no second model name).

**Test-only fault injection (ТЗ П15, decision 35).** Setting `testFaultInjection.saveFailureLine` (a list-file line number; unset by default). When active, it is logged prominently in the run log and the session log. It is applied after the never-overwrite check, immediately before `Save` / `SaveAs` of that model: in local mode the add-in sets the read-only attribute on the created local; in detach mode it creates a directory with the target file name. Other models and sessions are not affected. Stage 1 confirms that both variants make `Save` / `SaveAs` throw an exception rather than show a dialog.

**End of queue.** When a session's queue ends, its rule handlers are unregistered.

**Forbidden.** Global `SendKeys`, coordinate clicks, unscoped window enumeration. If a required message cannot be handled through the API, document the limitation and evaluate options before choosing an implementation.

### Logs and progress (ТЗ section 10)

- Before the run folder exists, log to `fallbackLogFolder\<RunId>.log`, then continue in the run folder and record where the early log is.
- On every exit without launching Revit, print the path of the start-up log. If writing a log fails, write the crash information to the start-up log folder and tell the user where it is.
- `_logs` contents: `run.log`, `list.txt` (byte-for-byte copy of the list file in its original encoding), `run-plan.json`, `session-<N>.manifest.json`, `session-<N>.pid`, `session-<N>.events.jsonl`, `session-<N>.log`, `session-<N>.result.json`, `summary.json`, `summary.txt`. All other text files are UTF-8.
- Writers open event and log files with `FileShare.ReadWrite`, append, and flush per line. A completion event is written only after the operation has actually completed. The Launcher opens them with `FileShare.ReadWrite | FileShare.Delete` (never `File.ReadAll*`), keeps a byte offset per file and ignores a last line without a terminating newline until it is complete.
- Each session writes `session-<N>.result.json` when it finishes (and on a failed self-validation) to a temporary name in `_logs`, then moves it into place with `File.Move(temp, target, overwrite: true)`.
- Console encoding is set at Launcher start (see "Prompts and validation").
- Console line format: «[Сеанс N] i/n <модель> — <статус>», for example «[Сеанс 2] 3/4 01-26-1_S3_KR.H_R25.rvt — Сохраняется». Session lines show the session number, the PID and the session status. Statuses are those of ТЗ 10.2 (see the table under "Execution inside Revit").
- Summary counters per session and in total: listed, saved, skipped, not processed (session failed to start, was not started or was interrupted), with reasons. Example total line: «Итого: моделей 9, сохранено 7, пропущено 1, не обработано 1». A file on disk is not proof of a successful save.
- After all sessions finish, the Launcher prints the totals and waits for a key press.

## Traceability

| ТЗ v1.1 | Plan section | Stage | Acceptance |
| --- | --- | --- | --- |
| 2 Environment, build check | Prompts and validation; Version check | 3 | П17 |
| 4 List file | List file | 2, 3 | П01, П02 |
| 5 User scenario (prompts, input validation, output path, cancel) | Prompts and validation | 3 | П05 |
| 5.1 Pre-check | Revit Server pre-check | 0, 3 | П03, П04, П16 |
| 5.2 Summary | Summary and confirmation | 3 | П04, П05 |
| 6 Folders and names | Run, naming and output | 2, 3, 4 | П11, example 12.2 |
| 7 Model rules | Model operations | 1, 4 | П06–П09, П12 |
| 8 Parallel sessions | Sessions, handoff and isolation | 1, 4 | П10, П17, П18, П19 |
| 9 Messages and errors | Messages and errors | 1, 5 | П13–П16 |
| 10 Sessions, progress and logs | Execution inside Revit (states); Logs and progress | 4, 5 | П10, П14, П17, П18 |
| 11 Delivery | Stage 6 | 6 | П14 (rule-adding instruction), П17 (second workstation) |
| 12 Acceptance | Stage 7 | 7 | П01–П19, example 12.2 |

## Work sequence for coding agents

### Stage 0 — Environment check

Read ТЗ v1.1, this plan and `CAVEATS.md`. Record the actual paths to `Revit.exe`, `RevitAPI.dll` and `RevitAPIUI.dll`, the .NET SDK, and that the build is 25.1.0.44. Without changing anything on the server, confirm read access to the test folders through `RSN://` and through the Admin REST API, including the endpoint URL, path encoding, headers and the not-found response for a missing model and for a missing folder. Record the server version, Accelerator use, licence type, installed RAM, and third-party add-ins. Check whether three Revit 2025.1 processes can run at the same time under the user's licence. For a named-user licence, Autodesk support says several sessions on one device use no extra licence (medium confidence; the article was read only through a search snippet). For a network licence, check with `lmstat` whether several processes take one seat or several; this depends on `DUP_GROUP`.

REST checklist, recording request lines and responses:

- `serverProperties` returns 200 on each host;
- the IIS application name and whether anonymous access is allowed;
- the response for a missing model and for a missing folder (`contents`, and optionally `directoryInfo` and `modelInfo`);
- whether `|` is accepted raw and as `%7C`, with and without a leading `|`;
- case-insensitivity of names;
- names containing `+`, `&`, `%`, `#`, and a long Cyrillic path near the 260-character URL-segment limit of http.sys;
- whether the headers are mandatory;
- HTTP reachability of the Host from the workstation when an Accelerator is configured;
- the `RSN.ini` location and the hosts it lists;
- whether the system proxy applies to each Revit Server host (and which proxy), so that the default of `restUseProxy` can be fixed; whether the REST nodes require Windows authentication;
- the status codes for names with `+` or an escaped `%` (expected 404.11) and with `&` (expected 400).

Also obtain `Revit Server REST API Reference.pdf` from the Revit 2025 SDK, if it is still shipped, and record what it says about endpoints and status codes.

Test data (ТЗ section 12). Agree with the customer's administrator and record in `docs/environment.md` the test data that Stage 1 and П01–П19 need: the test folders `RSN://revit/Test`, `…/Test/AR` and `…/Test/AR/AR1` with their models, and the additional models (а)–(з) of ТЗ 12: (а) `RSN://revit/Test/AR/AR1/Test_S1_AR_R25.rvt` created as a separate central for П11; (б) two models that raise «Необработанные ссылки»; (в) two that raise the dimension-reference message; (г) two with the coordination-review message; (д) one model that raises at least two of the three messages in one open; (е) two models linked to each other with links on different worksets; (ж) a model outside the jobs that raises «Необработанные ссылки»; (з) a folder with a dot, a space and Cyrillic in its name with one model whose name contains a space. Also agree a second host name (an IP address) for the multi-server pre-check in П04, and that the tester may take ownership of a user workset for П08. Message work in Stage 1 does not start without (б)–(д).

Result: `docs/environment.md` with verified facts, and a separate list of anything missing. Do not change server configuration based on assumptions.

### Stage 1 — Proof of concept on the target build

Build a minimal diagnostic add-in and verify the following on one model:

- a local copy and a detach-and-preserve copy;
- all user worksets closed and all open;
- Audit;
- the document stays available in the UI.

Then open two models sequentially in one process and leave both open. Capture the identifiers and available actions of the three known messages. Check how the queue interacts with a manual answer to an unknown message and with a failed save of an already open document. Check two models linked to each other with all worksets open.

Must-verify list. Every item gets a recorded answer in `docs/revit-api-findings.md`.

- Every API identifier in "Execution inside Revit", "Model operations" and "Messages and errors" compiles against the 25.1.0.44 assemblies.
- An `ExternalEvent` raised from `ApplicationInitialized` executes on a fresh Revit at the Home screen without user input. Every chained step must also execute, in 2–3 parallel processes, with all job windows minimised or behind another application and no user input for at least 10 minutes. Record what `Raise()` returns, the delay per step, and whether the temporary `Idling` + `SetRaiseWithoutDelay()` wake-up is needed and sufficient (see "Execution inside Revit").
- `CreateNewLocal`:
  - which exception it throws for an existing target;
  - whether it creates a missing folder;
  - whether the local's central path is the RSN model, and that synchronising a test change reaches the test central;
  - whether `RSN.ini` must list the host.
- Whether `Save` on an unmodified local writes, and whether Audit marks the document as modified.
- Detach:
  - the open from RSN works with `detachAndPrompt: false` and no prompt;
  - `CloseAllWorksets` is honoured;
  - after `SaveAs` the open document is the new central;
  - `OpenWorksetsDefault` is stored as `AllEditable` or `AllWorksets`;
  - workset ownership: right after `SaveAs(SaveAsCentral = true)`, record `Workset.Owner` and `Workset.IsEditable` for every user workset in the new central; then close the document and reopen the new central under the same Revit username with the stored default, and record which user worksets load. If the saving user owns worksets, verify that `WorksharingUtils.RelinquishOwnership` (with `RelinquishOptions` and `TransactWithCentralOptions`) releases them in this central, and that the reopen then loads none with `AllEditable`;
  - closed-workset elements survive: a model opened detached from RSN with `CloseAllWorksets` and saved with `SaveAs(SaveAsCentral = true)` still contains every element of the closed worksets. Reopen the result with `OpenAllWorksets` and compare per-workset element counts with the source central opened with all worksets (ТЗ П07). If anything is missing, record it and stop for an owner decision before implementing detach mode.
- Path length: the effective path limit for `CreateNewLocal`, `Save` and `SaveAs`, and the names and lengths of the files Revit writes inside `<file>_backup`; fix `maxResultPathLength` accordingly.
- Fault injection for П15: a read-only local (local mode) and a directory with the target name (detach mode) make `Save` / `SaveAs` throw an exception rather than show a dialog; record the exception types and messages.
- Open-time failures reach `FailuresProcessing` for documents opened inside an `ExternalEvent`. Record `FailuresAccessor.IsFailureResolutionPermitted` for open-time failures, and confirm that `FailuresAccessor.GetDocument()` for a document still being opened compares unequal (`Document.Equals`) to every document in the pre-open snapshot.
- The exact dimension GUID/severity/instance resolution metadata now come from e51885ce; native automatic ResolveFailure/ProceedWithCommit and post-open element state remain the .25 gate. Catalog/default metadata alone is insufficient.
- `TaskDialog_Unresolved_References` and the code `1002` in the Russian UI, checked through a journal of a manual open with a missing link.
- Whether the coordination-review warning arrives only as a failure, and that `DeleteWarning` suppresses it.
- What `Dialog_Revit_DocWarnDialog` does in practice.
- The actual values of `VersionNumber`, `SubVersionNumber` and `VersionBuild`, and what `Application.Username` returns when signed in with an Autodesk ID.

Parallel proof of concept: a throwaway launcher starts two, then three, Revit processes, each with its own manifest and two models. Verify:

- the environment-variable handoff reaches the add-in;
- a manually started Revit stays dormant;
- the handshake carries PID and build, and the add-in's self-validation (token, claim file, own `Revit.exe` file version) works without the Launcher;
- a process started with `WorkingDirectory` = the Revit folder behaves like a normal start;
- staggered and simultaneous starts both behave correctly; record start-to-`ready` times to tune `sessionReadinessTimeoutSeconds`;
- closing the Launcher's console window and pressing Ctrl+C in it do not terminate the started Revit processes;
- each process acts only on its own messages;
- the unsigned add-in prompt and its «Всегда загружать» answer behave correctly across processes;
- the effect of `/nosplash` and `/language RUS`;
- the last-closing process rewriting `Revit.ini` (recent files and options) is noted;
- server and Accelerator load during concurrent `CreateNewLocal` calls, and how often `CentralModelContentionException` occurs;
- peak working set and private bytes per process are measured for an empty Revit, then for the largest test model with all user worksets closed and with all open. Autodesk's rule of thumb is about 20 times the compacted central size, with 16 GB recommended.

Result: a working prototype and `docs/revit-api-findings.md` with real logs, the chosen calls and identifiers, and the stagger decision. An unconfirmed operation does not close a risk. UI or packaging work is no substitute for this stage.

### Stage 2 — Solution structure and independent logic

Create the projects, the contracts, and the interfaces for the server client and the Revit operations. Implement and test:

- the list-file grammar, against all four `examples/` fixtures and their re-encoded variants (UTF-8 with BOM, UTF-16 LE with BOM, Windows-1251; CRLF and LF);
- normalisation and duplicate detection with line numbers;
- the fixed run timestamp, run-folder naming and its `_02` suffix;
- output name fields, collision suffixes and the path-length estimate;
- rendering of the summary text, including the three pre-check lines;
- status transitions and their ТЗ 10.2 display strings.

Tests must not depend on a production Revit Server.

Result: a reproducible build and meaningful automated tests.

### Stage 3 — Launcher input, pre-check and confirmation

Increment .18 now composes the standalone input/REST/options/root/name/summary components into Prepare-Run.cmd. It guards the installed target build before input, records a confirmed diagnostic-only plan and supports cancellation/settings retry. It never launches or reserves output paths; actual «Начать обработку?» and atomic reservation belong to the subsequent execution branch. Windows bf907705 now confirms the preparation happy path, including all six REST rows, exact source bytes, Enter root reuse and diagnostic confirmation. No repeat/add-in update is needed. Negative Windows preparation branches remain open. The later .19/e2a19203 run verifies actual confirmation/allocation and 1/3/2 local queues; directory races and other launch variants are separate. See docs/field-test-2026-10-20-preparation20.md. See docs/run-preparation.md.

Implement "Prompts and validation": the console encoding, the `Revit.exe` build check before the first prompt, the Russian prompts exactly as in ТЗ section 5, option validation with re-prompt on invalid or empty input, quoted paths (including a quoted output path with a trailing `\`), the output-path existence, writability and path-length checks, and Ctrl+C or window closing before confirmation. Then the REST pre-check with the Missing/Unverified handling (`[1]` re-reads the settings file; `[2]` per host; partial outcomes), the summary, the threshold warning and the confirmation. Revit must not start on a build mismatch, any invalid input, any `Missing` result, `[3]`, or `[2] - Нет`.

Verify the console encoding in both cmd.exe and Windows Terminal on a Russian Windows: the status lines print `—`, `«` and `»` correctly, and a typed, pasted or dragged path with Cyrillic and `—` is accepted.

Result: a user can walk through all prompts and gets a correct session plan. Invalid input never launches anything, and cancelling never creates a run folder.

### Stage 4 — Multi-session launch and per-session queue

Increment .19 connects fresh list/REST preparation to actual local/no-Audit/closed-workset execution, with final confirmation, atomic run directory/replanning, global frozen names/actual-user output claims, arbitrary queue/session lengths and indexed durable evidence. The first native 1/3/2 test-only list passes by e2a19203; all six saves and retained documents, eighteen API pairs, actual Cyrillic/space username, scoped evidence and post-result liveness agree. See docs/field-test-2026-10-22-list21.md. Candidate .20 now adds mode/Audit/workset selection with mode-aware planning/review, preserving the fixed .19 command; its selected detach/Audit/all-open native handoff now passes by 8844ae7c (docs/list-options-execution.md). Prepare-Run remains nonexecuting. Other variants/full UI/warning/closure/resource acceptance are not implied. See docs/list-local-execution.md.

Implement the run plan, manifests, process launch with staggering and the readiness timeout, the «[Сеанс N] Revit запущен, PID <номер>» line, the add-in's self-validation and the Launcher's PID consistency log, monitoring of process exit, the behaviour when the Launcher is closed or Ctrl+C is pressed after confirmation, and the `ExternalEvent` queue (with the wake-up chosen in Stage 1) that uses the operations confirmed in Stage 1. Add the never-overwrite check and verification of the central path or independence where the API allows it.

Result: every group is processed strictly sequentially in its own process. Sessions run in parallel. Other Revit processes receive nothing. All successfully processed documents stay open, and a save error shows «Пропускается» and continues with the next model.

### Stage 5 — Rules, logs and summary

The bounded .23 two-pending-callback gate now passes by 15575a5e and must not be repeated. Production handlers do not wait. The next .24 increment captures a runtime candidate catalog and scoped native failure metadata without saving or resolving, through Inspect-Messages.cmd. A default control open is separate from actual dimension/coordination fixtures and rule validation. See docs/message-inspection.md; native .24 and full acceptance remain pending.

Increment .21 implements typed TaskDialog/overrideResult data rules in batch-rules; native .21/a6106064 confirms the first accepted missing-link response. Native .22/d5ca7801 confirms empty-rule manual waiting with the peer working before the journal manual answer. Data-only .22.1 prepares restoration from the logged ID/code on exactly the same application binaries, using a new rule ID/hash and two existing local branches. No new engine is needed. See docs/dialog-rules.md, docs/field-test-2026-10-23-rule-removal24.md and docs/rule-restoration-handoff.md. Native .22.1/d911dad0 now confirms the added data rule with accepted API 1002 and both local saves on unchanged .22 binaries. Same-file operator editing, simultaneous automatic sibling/foreign/post-queue/other-warning gates and full П13/П14 remain open; failure-resolution candidates remain manual. No successful restoration repeat is requested.

Move the verified handlers of the three messages into the rules file and engine. Make unknown messages manual, logged with identifiers, and visible as «Ожидает ответа пользователя». Add the per-session JSONL events, the text logs, per-session results, the combined summary, and interruption marking.

Result: every automatic response is explained by a log entry. Run state does not depend on the Launcher window being open. After a session finishes, no automatic handler interferes with further work in that Revit.

### Stage 6 — Installation and transfer

Prepare a per-user add-in installation for Revit 2025, the launcher `.bat`, example settings, example rules, an example list file, and uninstall that removes only the tool's own files. Other `.addin` files and settings must survive. Verify on a second workstation with the same build, following the instructions without editing source.

- Set `AllowLoadIntoExistingSession` to false in the manifest, so installing does not inject the add-in into Revit sessions that are already running. Confirm the exact tag spelling and value on 25.1: the developer guide and the API remarks spell it differently.
- Install and uninstall only while no Revit 2025 process is running; loaded assemblies are locked.
- Write the Russian instruction for adding a message rule from a logged unknown-message identifier (ТЗ 9.1, 11). Verify it works without code changes or a rebuild: remove one rule, reproduce the message as unknown, re-add the rule from the logged identifier by following the instruction, and confirm the automatic response (ТЗ П14).
- The organisation has no code-signing certificate **[Owner, decision 27]**. The add-in ships unsigned. The installation instructions therefore include one manual Revit 2025 start after installation, in which the user answers «Всегда загружать». The install path and `AddInId` stay stable across versions so that the answer remains valid. The Launcher's prerequisites text repeats this.

Result: a versioned release folder or archive with source, build, installation and user instructions (the user guide in Russian), with dependencies and limitations stated precisely.

### Stage 7 — Acceptance preparation

Map the implementation to П01–П19 and the test example 12.2 of ТЗ v1.1, using the test data agreed in Stage 0. List implemented functions, confirmed integration checks and remaining limitations. Build a reproducible release candidate with a version number, and keep the actual development results for the acceptance protocol.

Result: an acceptance candidate. The formal protocol, its execution and the acceptance verdict are a separate agreed step and are not declared done because a build succeeded.

## Order and limits of parallel development

Stages 0–1 come first. Once the Revit operations are confirmed and the contracts are fixed, Core, Server and Launcher can be developed independently. The Revit queue and the message rules must be integrated together so that nothing competes to control one process. Never open models in parallel inside one Revit process. Parallelism exists only between processes.

When handing a task to an agent, specify the module, the allowed files, the input contracts and the expected result. After each stage, record the changed files, the checks run and the limitations. Never present unit-test results as proof that the Revit API works.

## Official references

- [Revit 2025 and Revit Server 2025 system requirements](https://www.autodesk.com/support/technical/article/caas/sfdcarticles/sfdcarticles/System-requirements-for-Revit-2025-products.html) — client/server separation and RAM guidance.
- [Revit 2025 Developer Guide — Opening a Workshared Document](https://help.autodesk.com/cloudhelp/2025/ENU/Revit-API/files/Revit_API_Developers_Guide/Advanced_Topics/Worksharing/Revit_API_Revit_API_Developers_Guide_Advanced_Topics_Worksharing_Opening_a_Workshared_Document_html.html) — creating a local from Revit Server, workset configuration, REST access. The sample's old service version and recursive traversal must not be copied literally.
- [Revit Server Model Creation Command-Line Utility 2025](https://help.autodesk.com/cloudhelp/2025/ENU/Revit-Collaborate/files/GUID-77F62A96-8A61-4539-9664-0DD0AB08B6ED.htm) — the standard fallback for creating a local.
- [Autodesk — Migrating from .NET 4.8 to .NET Core 8](https://blog.autodesk.io/migrating-from-net-48-to-net-core-8/) — Revit 2025 platform.
- [Autodesk — Idling Enhancements and External Events](https://blog.autodesk.io/idling-enhancements-and-external-events/) — valid context for opening and activating documents. Final confirmation happens on Revit 2025.1 and that build's local documentation.
