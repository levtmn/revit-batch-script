# .17 background execution verified; first minimized-window gate missing

Owner returned RevitBatch_Diagnostic_7180cb6d183a4af1b4cdf50a07b46b06.zip (593,526 bytes, SHA-256 `C2108B609F89AEE258D561C9B24C2286B7499AE5DEFD79D7808EC74CDFAE7F05`). ZIP CRC passes; its sole TXT is 3,140,819 bytes, SHA-256 `F0FB71B35B45628541A3891704B15CBFC558F45A97ED6AF51EE40DE42D279380`. Independent extraction/audit/raw journals remain outside Git in artifacts/field-7180cb6d/.

## Exact conclusion

All three native queue checks pass: six locals savedVerified and retained as two writable/unmodified workshared/non-detached main documents per process, correct original RSN centrals, closed ownerless/noneditable user worksets in afterSave snapshots. Each process successfully waits over ten minutes, executes twenty accepted background callbacks inspecting its unchanged first document, then opens/saves model two. All three processes remain alive after all results.

The combined diagnostic correctly remains passed=false / parallelIncomplete: session 1 has no minimized-window observation inside its own pause. Sessions 2/3 do have minimized observations during their successful callbacks; their minimized scheduling is field-evidenced. Do not turn all six successful files or window minimization outside the pause into a fully passed .17 recipe. There is no save/API failure or missing resource reading behind this result.

Executable commit 33b2ce48f97be2f68bee73a06e35f32534845914, Revit 2025.1/file build 25.1.0.44, Windows g.oganesyan/COD, API user grachya. Launcher PID 16192; owned Revit PIDs 7200/13648/13168. Root/parallel plans, exact source arrays/operation/index/build, redacted manifests, claims/PID/start times/bootstrap/ready, indexed checkpoints/results and inline/stored checks agree. Raw token bytes are excluded and cannot be independently rechecked. Reported package/installed/API fingerprints match published .17. All 24 preflight / 167 monitor / 77+77+77 native events (422 total) are scoped/contiguous without logWriteError. REST finds all six sources with one listing each of Test, Test/AR and Test/AR/AR1; Enter reuses C:\revittest.

Results: C:\revittest\Revit_Batch_2026.10.20.19.56.02. All six exact _grachya.rvt outputs/file sizes, six normal Accepted model callbacks, eighteen API pairs, checkpoint rows/timestamps and final two-main-document inventories agree. Reported RVT sizes match the earlier recipe; no RVT bytes were returned, so independent content/hash/geometry comparison is not claimed. Linked-document inventory is zero in each process.

## Background callbacks and timing

| Session | Wall-clock pause, seconds | Accepted document heartbeats | Minimized samples / samples inside pause |
| --- | --- | --- | --- |
| 1 | 606.026 | 20 | 0 / 59 |
| 2 | 617.042 | 20 | 60 / 61 |
| 3 | 610.039 | 20 | 55 / 59 |

Monotonic elapsed endpoints are 606015 / 617016 / 610016 ms. Each series has twenty ordered Accepted background requests/Execute snapshots, intervals 30–31 seconds, correct unchanged first local/central, and a separate second-model callback after wait completion. Maximum request-to-callback latency is 27.042 / 25.667 / 23.650 ms. Independent writer/pause monotonic clocks differ by at most 6 / 9 / 16 ms. No backgroundWakeFailed, sequenceFailed, cancellation or process-start failure is present. This verifies the implemented timer/API continuation on the target build; samples do not prove continuously idle UI or absence of every user action.

Pause windows (UTC): session 2 14:56:44.9767757–15:07:02.0192643; session 3 14:56:59.4266855–15:07:09.4659424; session 1 15:12:07.7736366–15:22:13.7992819. There is no common overlap of all three pauses. Session 1's first missing-link dialog precedes its first save and lasts 936.712 seconds until journal answer 1002. The other two queues continue their model/API/heartbeat work during this manual wait, then reach their own second-model missing-link dialogs. Those waits last 297.049 and 286.692 seconds. All three manual missing-link dialogs overlap for 286.692 seconds and receive separate manual «Игнорировать и продолжить открытие проекта» / 1002 answers. This is narrow concurrent manual-dialog evidence, not automated rules or full П13/П14/foreign-session acceptance.

By the time session 1 starts its pause, sessions 2/3 have already completed at 15:12:05.4273614 / 15:12:02.5504547 UTC. Total first-process-to-final-observation duration is 1571.062 seconds; long manual waits account for much of it. An outstanding modal dialog is not evidence that the timer or server has hung.

## Resource/window evidence

156 resource observations contain 463 owned-process samples (156/154/153 by slot). Every numeric reading is valid, error=null, PID/start bound, and each slot has a sample after its result. Startup yields one unknown window sample for session 1; that is not a failed memory read. During session 1's pause all 59 window samples are false. Its sole true/minimized sample at 14:56:28.8926921 UTC precedes the 14:56:29.8171375 dialog and its much later pause. It cannot satisfy the pause-specific gate. Sessions 2/3 have 60/55 true samples within their waits, with a few false samples; this is not continuous minimization proof. The data cannot reconstruct every keyboard action or establish why a window was restored.

| Session | Samples | Max observed Working Set, MiB | Max observed private, MiB | OS peak Working Set, MiB |
| --- | --- | --- | --- | --- |
| 1 | 156 | 1479.76 | 1138.31 | 1533.05 |
| 2 | 154 | 1507.43 | 1167.39 | 1556.42 |
| 3 | 153 | 1509.61 | 1167.23 | 1557.92 |

These are individual process-lifetime OS peaks and sampled maxima, not simultaneous aggregate peaks or Revit Server load/П19 acceptance. Original Resources=[] results from the strict combined checker throwing on slot 1 before returning the summary; the complete numeric data remains in parallelResourcesObserved and is recovered above. The source checker is not relaxed by this review.

## Prompt defect and source correction

The published Launcher sets historical pauseStarted flags and prints «Все три сеанса в фоновой паузе» when all three have ever started a pause. For this field timeline that criterion does not mean all three are still waiting. Console output itself is not included in this TXT; the misleading rendering follows from the delivered source and recorded sequence. This wording could mislead the operator and must not be attributed to operator error.

The source now tracks active start/end state, computes the prompt after polling all slots, excludes terminal slots, and says «Первые модели всех трёх сеансов сохранены. Сейчас в паузе: <номера>…». A backgroundPausePrompt event records the actual waiting indices. A regression reproduces a late slot-1 pause after slots 2/3 finish and requires only [1] in the prompt. This changes instructions/observation only, with no native model/timer/resource/checker change. The correction is prepared for the next package; the published .17 ZIP remains unchanged. No repeat/reinstall is requested for this review. All 183 independent groups pass; this is local validation of the prompt fix, not new native minimized evidence.

## Raw journals and boundaries

| Session | Journal | Full snapshot bytes / offset | SHA-256 |
| --- | --- | --- | --- |
| 1 | journal.0351.txt | 548,514 / 0 | 00FE57BA09044B2190E1D61B9D0A4ED9782678132086733BDE8F5AA69912B4CC |
| 2 | journal.0352.txt | 568,833 / 0 | A347FDAA48B0CA5BC3AEC3CAEBF6981C69E37AB286A7FEEE4301925F9BF480F5 |
| 3 | journal.0353.txt | 566,320 / 0 | 14ED3DD6B1535DFE6FF43390AEE976A6D5481D7618FF97940021E974FB41C626 |

Strict Base64 decode, sizes/zero offsets, output paths and SHA-256 all agree. Each full running-process snapshot includes the same 32 API_ERROR entries (one Collaborate MethodAccessException, two TypeLoadException records/reference conflicts) seen earlier; they do not establish a RevitBatch save failure or require modifying other components. Boot log is included; RVT bytes and actual later exit sidecar are absent.

Native background scheduling/continuation and valid resource collection now pass for all three; minimized observations pass only for slots 2/3. The combined .17 minimized recipe remains incomplete for slot 1. No completed save/timer/parser/REST/content/fault gate needs repeating. Do not ask the owner to repeat all six models immediately; keep the exact missing window-state boundary for the next bounded acceptance plan. General list integration, automated rules, broader closure/fault/loaded-link/default/real-load and full П01–П19 remain open.
