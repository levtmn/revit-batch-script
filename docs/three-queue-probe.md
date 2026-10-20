# Bounded three-process queues (.16)

Native update: d3a0a09e passes all six models in three processes with consistent 140 events, three checkpoints/claims/results, matching package/API fingerprints and all three full journal hashes. All three processes remain alive after results. Session 3 completes CreateNewLocal while session 2's manual missing-link dialog remains open (answer time confirmed by raw journal); this closes the narrow active-peer progress observation, not full П14/rule automation/simultaneous-dialog acceptance. No rebuild/reinstall/repeat. See field-test-2026-10-20-three18.md.

After .15/c5036717 passes the two-process/two-model native recipe, .16 adds one third fixed queue. Requirements remain ТЗ v1.3. Probe-Three-Queues.cmd / --probe-three-queues / menu 15 is a Stage 1 diagnostic, not the general text-list launcher.

## Fixed input and ownership

Local mode, Audit=false and closed user worksets apply to all six models. Sessions 1/2 retain the .15 ordered arrays (Test_S2 then Test_S1; AR/Test_S1_AR then AR/Test_S2_AR). Session 3 uses RSN://revit/Test/AR/AR1/Test_S1_AR1_R25.rvt then Test_S2_AR1_R25.rvt, from ТЗ §12.1. These are distinct from the separately prepared basename-collision fixture Test_S1_AR_R25.rvt in AR1. All six exact paths are prechecked before any Revit starts; AR1 availability/opening now passes by d3a0a09e. Missing paths stop the attempt with TXT. For this first handoff, cancel if REST cannot verify them.

ParallelProbePlan.ThreeProcesses selects its own operation, exactly three ordered slots/source arrays, and Queued=true. Root plan, manifest location, token/build, source/order/index and exclusive claim must agree. The existing .14/.15 operations remain strictly two-slot and cannot acquire session 3. All six basenames are distinct; arbitrary list/global collision allocation is later work.

The add-in reuses the existing per-process ProbeQueue and Idling/ExternalEvent scheduler: two separate Accepted callbacks, one model per callback, session-N.sequence-progress.json with RunId/SessionIndex, individual model results and a final inventory of the two main documents. Linked documents are counted separately, with normal Revit loading and no path changes. No new Revit API, automatic dialog response, process kill/restart or forced close is introduced. Unsaved documents stay available.

## Controller and independent review

The controller iterates the exact planned slot count. Each next start waits on the immediately preceding session's ready/terminal/exit or readiness timeout (default 180 seconds), with a minimum three-second gap after a process is created. A failed start with no process can release the next slot immediately; rejection/exit still respects the minimum gap. A failed middle session does not suppress session 3. Ctrl+C stops monitoring and unstarted slots, preserving created Revit processes; native queues do not wait for Launcher acknowledgments. Windows console-close behavior remains a separate native gate.

Two-slot jobs retain their secondStarted/completed bothAlive observations. Three-slot jobs emit allAlive/sessionCount=3 and the full ordered PID array; thirdStarted and completed observations are required. The latter must follow all three terminal results. Pairwise observations cannot certify the three-slot recipe. Review also requires distinct claim-bound PID and journal identities, one actual Revit user, all six exact successful model rows, six Accepted callbacks, eighteen ordered API pairs, matching per-model afterSave/output/central/workset state and both expected open writable/unmodified main documents in each session. Each failed/missing slot keeps its own issues and cannot inherit a peer's successful queue.

One TXT includes all three redacted manifests, PID/claims/results/checkpoints, scoped events and bound journal text/raw bytes/SHA-256. Process lifetime overlap does not prove active API overlap, active peer progress during a manual dialog, model content, or sustained background operation. Those require returned field evidence and separate exercises.

## Local validation and owner handoff

171 independent groups pass, including the previous 159. New cases cover exact six-fixture/operation/slot binding, legacy two-slot rejection, all-three export/token redaction, missing/foreign third identity/result/checkpoint/events/journal, pairwise/false/count/PID/phase observation rejection, completion timing, previous-slot readiness timeout, failed/rejected/exited middle slot, cancellation after one/two starts and invalid manifest arrays. Three real synthetic dotnet children publish six model records and stay alive through review; they release cooperatively and exit 0. They execute no Revit/model API work and are not shipped. Exact private 25.1.0.44 add-in compilation verifies API identifiers only.

See ПРОВЕРКА три очереди.txt: update add-in with Revit closed, one manual Revit 2025 start/trust/close if asked, one command, one returned TXT including failure. No ten-minute wait or manual view/workset/content inspection is required. The bounded native three-process recipe now passes by d3a0a09e. Do not repeat the passed .15/.14 or earlier content, save-failure, parser, REST or preview gates. Ten-minute background/resource/licensing/cache, active-dialog/fault/closure variants, loaded links/defaults, general list integration and П01–П19 remain open.
