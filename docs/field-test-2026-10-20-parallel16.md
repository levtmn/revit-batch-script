# Bounded two-process native proof verified, 20 October 2026

Owner returned `RevitBatch_Diagnostic_85795ec8153a430eaaaef76b9b8f0bdd.txt`: 1,593,769 bytes, SHA-256 `493318460BD5B03B9CB67E39E0C0648FD029D2A201AC42AAA44B18908AC49F7E`. The prior 2d902390 report exercised the sequential command; this job explicitly runs --probe-parallel. Recovered evidence, strict journal reconstruction and reproducible independent checks remain outside Git in `artifacts/field-85795ec8/`.

## Scope and identity

This closes the .14 local/Audit=false/closed-user-workset, one-known-model-per-process happy path. It does not close all Stage 1/П01–П19 or establish simultaneous model API calls.

Clean executable commit 48f94157fbea7fb863e7b06e67bfa348aaca9815, Revit 2025.1/file version 25.1.0.44, Windows user g.oganesyan, API user grachya, Launcher PID 1192. Shared RunId 85795ec8153a430eaaaef76b9b8f0bdd and C:\revittest\Revit_Batch_2026.10.20.15.37.24 bind two fixed sources to separate indexed manifests, claims, PID/start times, streams, results and journal paths. Claims agree exactly with Launcher PID records and bootstrap process starts. Both ready records identify their own PID, target build and the same actual API username. Tokens are excluded from TXT: native bootstrap validation is evidenced, but raw token inequality cannot be independently rechecked from redacted values.

All 14 parallel-launcher / 8 parallel-monitor / 16 session-1 / 17 session-2 events are contiguous and consistently scoped, without logWriteError. Build-info equals the published package. All three reported runtime Launcher/Core hashes and four installed add-in/deps/Core/build-info hashes match the package inventory; installed API versions/hashes match the exact compile references. Initial AppData run-location is not expected inside this final result root; its absence here is not a session failure.

REST serverProperties returns 200 for the three configured aliases; Test/contents is listed once with both known models. C:\revittest is accepted on Enter from preferences. This is the bounded native precheck, not full deployment/negative/auth/list acceptance.

## Start and results

| Session | PID | Source | Start UTC | Ready latency | CreateNewLocal / Open / Save, ms | Reported RVT bytes |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | 9812 | Test_S1_R25.rvt | 10:37:28.8752232 | 14.774 s | 809 / 5,966 / 1,108 | 51,949,568 |
| 2 | 15184 | Test_S2_R25.rvt | 10:37:43.7108964 | 14.404 s | 754 / 112,581 / 947 | 51,929,088 |

The 14.836-second start gap exceeds the minimum 3 seconds; session 2 starts after session 1 ready at 10:37:43.6492958, without readiness-timeout release. One Accepted ExternalEvent executes per process. Each of six ordered API start/return pairs refers to its expected output path.

Files are Test_S1_R25_grachya.rvt and Test_S2_R25_grachya.rvt in the shared result root. Both afterSave snapshots are workshared, not detached, writable and unmodified, with their respective original RSN central. Both user worksets are closed, ownerless and noneditable. Each process reports zero main documents before opening and exactly its own main document after save; linkedDocuments=0. Both results are savedVerified with no error. inline check, parallel-check.json and terminal parallelVerified agree.

Launcher records bothAlive=true for [9812,15184] at secondStarted (10:37:43.7227484 UTC), then again at completed (10:39:52.5389605 UTC), after both native result timestamps. Thus overlapping process lifetimes and both alive at completion are evidenced. Handles/documents are not closed by this operation.

Session 2 reports the manual TaskDialog_Unresolved_References for two unavailable links at 10:38:04.6640944 UTC. Its raw journal records answer 1002, «Игнорировать и продолжить открытие проекта», and opening returns at 10:39:51.4695808. The approximately 106.805-second interval includes the manual pause; Save then returns normally. Session 1 had finished before this dialog, so independent progress of another active queue while a sibling waits is not established. The API intervals of the two sessions do not overlap; server contention/concurrent CreateNewLocal is not tested by this job.

## Journal integrity and boundaries

| Session | Journal | Snapshot bytes | Offset | SHA-256 |
| --- | --- | --- | --- | --- |
| 1 | journal.0341.txt | 452,460 | 0 | 4372A51D6115CDD4E0FC8EA1BD79D7E71AC4492194F0BC00966B0B3A3E9E1D36 |
| 2 | journal.0342.txt | 434,352 | 0 | 996F769F5DFD59790DAB009E034EA7C2477B3E85DB4F3904055218C860B73671 |

Strict Base64 decode, byte lengths and SHA-256 match for both distinct journals selected by the bound ready records. These are the complete snapshots at export, not eventual post-exit files. Each contains 31 API_ERROR entries, including a Collaborate MethodAccessException, a TypeLoadException and reference-version conflicts. Native model saves succeed despite those environmental records; no other add-in/component is changed or certified healthy.

RVT bytes were not returned; equal reported sizes to earlier runs are not independent hash/content comparison. No actual post-exit Launcher status, peak-resource trace, exact trust/licensing/cache behavior, untouched-existing-session verification, simultaneous starts, minimized/10-minute background chaining or Ctrl+C/window-close test is provided. No loaded linked documents were verified. These limitations remain separate from this bounded pass.

No executable defect, rebuild, reinstall or repeated successful happy-path test is indicated. Next planned development can extend to multiple sequential models in each parallel session, then three-process/background and failure/dialog independence variants with dedicated test inputs. General list-to-session wiring and warning automation stay later gates; do not repeat the existing parser/REST/preview/content/save-failure successes.
