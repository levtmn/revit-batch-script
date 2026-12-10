# Diagnostic .22 native missing-rule and active-peer review

## Verdict and integrity

Run `d5ca7801365a4341a0dc521da1da0e9b` passes the bounded Probe-Rule-Removal.cmd gate. The private job rules contain no rules; slot 1 waits for a manual missing-link answer while slot 2 creates, opens and saves its local model. The full native journal places the manual answer after peer completion. Slot 1 then saves successfully. This verifies the removal/active-peer half of the planned cycle; restoration and full П13/П14 remain open.

Returned TXT `/home/jinger/RevitBatch_Diagnostic_d5ca7801365a4341a0dc521da1da0e9b.txt`: **1,480,512 bytes**, SHA-256 `8D3701857A0BFCB8F58FD2443350E81C72581F243E95FD0411724C2F32F89D10`. All **83 events**, in streams **3/8/25/24/23** (batch-launcher/parallel-monitor/run-preparation/session-1/session-2), are contiguous from 1, with matching run/build/source/session/PID/schema, nondecreasing UTC/elapsed times and null logWriteError. Inline/stored checks, both manifests/claims/PID records/checkpoints/results and final document inventories agree. Tokens are excluded.

BuildId is `0.1.0+c7f9b6b1c2f5.c7f9b6b1c2f5d05b2222765ffca180d302ff93b5`. Full build-info equals both copies in the .22 ZIP. CRC and all **249 inventory entries** pass; ZIP SHA-256 remains `1A42C79ABC963C6B24A6868944D0AF15F2C678E298DDBDAC03C6FBFA32F26850`. Own-module metadata and all four reported installed add-in hashes equal independently hashed release entries. Launcher PID **8700**, owned Revit PIDs **12676/7436**, their process starts, Revit **25.1.0.44**, Russian language and Windows/Revit user **k.malikina** agree. Compile-reference metadata is not a new measurement of runtime API DLL bytes.

Folder `C:\revittest\Revit_Batch_2026.10.23.20.05.40` uses the fixed local start 20:05:40.3097121 +05:00 (15:05:40 UTC). The remembered existing root C:\revittest is accepted by Enter: rawInput is empty, usedPreviousPath=true. Confirmation 1 precedes installation recheck, atomic directory allocation, complete plan commitment and the first process start. No path race/limit or failed confirmation variant is exercised.

## Preparation and rules

The recovered UTF-8 list is **194 bytes**, SHA-256 `9D15012C681436151005A9D99B0CF111579BBED878F655457F5D5D35E3137A46`, byte-identical to repository/release examples/Revit_Batch_rule-removal.txt. Physical lines 2/4 form two one-model groups: Test_S2_R25, then Test_S1_R25. Both Windows/build guards precede REST; exactly two anonymous/direct HTTP-200 pairs read serverProperties and Test/contents. Both found rows and server sizes agree with the response. No retry/auth/proxy/missing path variant occurs.

The original configured rules file has **456 bytes**, SHA-256 `0A3AD00AB82D289CC226B3B3FE16C71B51F128426816B1317C53781BE7A08ADB`. Recovered bytes equal the shipped/repository dialog-rules.json: one enabled ignore-unresolved-links / TaskDialog_Unresolved_References / overrideResult / 1002 rule. The derived private rules file is **30 bytes**, SHA-256 `529A8C9941652F7D11C282A9816067F48208D7C7E2709546A6C1E7363550D10B`, containing only schemaVersion=1 and rules=[]. The paths differ.

Root/parallel plans, preparation and both manifests bind the same original RuleRemovalSource and empty DialogRules snapshots. Standalone rule-removal-source.json and dialog-rules.snapshot.json agree. Four ruleAttempts are original/empty/original/empty; two ruleRemovalPrepared records and two dialogRulesRead records come from the initial and pre-REST guards. They do not demonstrate a settings retry or restoration. The matching implementation writes only the private copy; the TXT retains the two original reads, not a separate post-run reread of the original file.

Both sessions log dialogRulesLoaded at sequence 2 with the empty hash, ruleCount=0 and no enabled IDs, before ready at sequence 5. The batch-rules engine remains enabled in sequencePlanned/options (automaticDialogActions=true); that flag describes the dispatcher, not an accepted action. There are **zero dialogActionRequested/dialogActionResult events** and **zero native TaskDialog API event result markers** in either process.

Local/Audit=false/OpenAllWorksets=false is fixed consistently across preparation, plans, manifests and both actual options events. The two sources are separate sessions, each with modelIndex=1. No UI option selection or other mode is tested.

## Native manual answer and peer progress

The following times are UTC; journal local times are converted from +05:00. Native times below are the immediately preceding timestamp records, with millisecond resolution, not independently instrumented modal show/hide measurements.

| Evidence | UTC | Binding |
| --- | --- | --- |
| Slot 1 OpenAndActivateDocument starts | 15:06:08.7008764 | PID 12676, sequence 13, Test_S2 |
| Native missing-link TaskDialog | 15:06:16.021 | journal.0214, exact ID and 1001/1002 actions |
| Manual awaitingUser | 15:06:16.0458023 | PID 12676, sequence 14, model/source/output/type/stage |
| Slot 2 process starts | 15:06:16.0796588 | PID 7436, own claim/start record |
| Slot 2 CreateNewLocal starts/returns | 15:06:32.8793023–15:06:34.1419044 | sequences 11/12, Test_S1 |
| Slot 2 Open starts/returns | 15:06:34.144383–15:06:41.4341745 | sequences 13/14 |
| Slot 2 Save starts/returns | 15:06:41.4569129–15:06:42.8592992 | sequences 16/17 |
| Slot 2 sequenceCompleted | 15:06:42.8814117 | sequence 23, own verified result |
| Parent ruleRemovalPeerCompleted | 15:06:43.1239055 | waitingPid=12676, peerPid=7436, wait/peer sequences 14/23 |
| Native manual Ignore/1002 | 15:06:52.691 | journal.0214 TaskDialogResult |
| Slot 1 Open returns | 15:06:52.6944537 | sequence 15 |
| Slot 1 Save returns | 15:06:53.9553455 | sequence 18 |

The journal explicitly records TaskDialog_Unresolved_References with the message about two unreadable links and the manual TaskDialogResult «Игнорировать и продолжить открытие проекта», 1002. Slot 2 has neither a TaskDialogResult nor an awaitingUser event. All three peer API pairs and its final result precede the manual answer by a clear interval; peer completion is approximately **9.810 seconds before** that answer. This establishes actual native peer work before the manual dismissal, beyond merely overlapping process lifetimes or an unfinished first Open.

Both native journals also contain one completed Save Document phase. The preceding native timestamps are **15:06:42.854 UTC** for the peer and **15:06:53.950 UTC** for slot 1, inside their respective logged Save intervals. They independently corroborate a peer save before the manual answer and a first-slot save afterward.

The journal show/answer timestamp span is approximately **36.670 seconds**; logged wait-to-Open-return is **36.649 seconds**. These are different observations and not a general performance guarantee. The parent started the peer after the bound wait, not merely after ready, and recorded the matching success-notice event while slot 1 was still alive/pending. The TXT does not independently reproduce the rendered Launcher console, but contains the PID/sequence-bound event from the shipped notice branch. No automatic response, foreign window input or process termination is recorded.

## Two retained local results

| Session / PID | Source | Output filename | Recorded bytes | CreateNewLocal / Open / Save, ms |
| --- | --- | --- | --- | --- |
| 1 / 12676 | Test_S2_R25 | Test_S2_R25_k.malikina.rvt | 51,929,088 | 1305 / 43993 / 1236 |
| 2 / 7436 | Test_S1_R25 | Test_S1_R25_k.malikina.rvt | 51,949,568 | 1262 / 7289 / 1402 |

There are two Accepted ExternalEvent callbacks, two bound output reservations and all six ordered API start/return pairs. Each session starts with zero main documents. afterOpen/afterSave and final inventories show one saved, unmodified, API-writable workshared local per process, with the correct original RSN central. Both user worksets are closed, ownerless and noneditable. Each result is savedVerified; both sessions finish sequenceVerified, with no missing model/error and zero linked documents. Stored/inline RuleRemovalCheck passes with the exact wait, peer completion and Open return times.

The parent observes both distinct processes alive at allStarted and again at completed, **15:06:54.1123993 UTC**, after both terminal results. Both documents/applications remaining open is expected. No later close/exit is observed.

## Full journals and limits

| Session | Native journal | Full raw bytes | SHA-256 |
| --- | --- | --- | --- |
| 1 | journal.0214.txt | 392,233 | 4ACC45809BC79FD6A58B8570EC05BB95E8E2A3BC29E3CCC20FFDD7FF1AEB87EF |
| 2 | journal.0215.txt | 411,050 | 79F20F80ABEE4DBEDEE1668649C11232C94E545B7701548C7641E726997AD7FB |

All **803,283 raw bytes** are recovered by strict Base64 and match the declared sizes/hashes, starting at offset zero, with distinct ready-bound paths. CP1251 decoding recovers the local targets, server-relative SLOG central names and full RSN CentralModelPath metadata. Each callback's DialogBoxShowing registration/unregistration pair is present. No Audit phase or loaded link appears, consistent with this selected branch.

Each journal has 33 API_ERROR entries, including one explicitly attributed Collaborate MethodAccessException and one Collaborate A360ExternalResources TypeLoadException. Own calls then succeed; these entries do not identify a RevitBatch failure or warrant changes to other installed components. The boot log identifies the launcher; RVT bytes/independent content or hashes, runtime API DLL bytes, output-claim file bytes and actual post-exit CMD status are absent.

This run does not verify restoration/re-addition of the data rule, simultaneous automatic sibling dialogs, additional warnings, foreign/manual processes, post-queue user dialogs, forced logging/override rejection or full П13/П14. Unknown-dialog cancellation/skip, other variants/content/default/path/closure/fault/load acceptance and the earlier .17 slot-1 minimized observation remain open.

## Decision

Keep the .22 binaries and installed add-in. No executable fix, rebuild, new ZIP, test/API rerun, reinstall or repetition of this successful removal recipe is indicated. Requirements stay ТЗ v1.3. The next separate rules gate is restoration of this same data rule without rebuilding; this review requests no further owner run. Do not call the whole application or full П14 accepted.

Ignored reproducible evidence: artifacts/field-d5ca7801/audit.py, validation.json, extracted JSON/events and both raw/decoded journals. Raw diagnostics are not committed. Four unrelated preservation-guide/DOCX files remain byte-identical and excluded.
