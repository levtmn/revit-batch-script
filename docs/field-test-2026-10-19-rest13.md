# Diagnostic .12 list-to-REST field review

## Evidence and identity

Returned file: `/home/jinger/RevitBatch_Diagnostic_69eaef2c3ee9495eaed1ac4b1070dc8f.txt`, 15,402 bytes; SHA-256 `AA03AFDFF7402D5EC62D46B4CE91F5F122E3052BEB83F58566EBD5E83077C371`. Run `69eaef2c3ee9495eaed1ac4b1070dc8f`, 19 October 2026, 19:43 UTC. Launcher PID 9484 on the alternate `g.oganesyan.VERTIKAL` profile; bootstrap reports Windows 10.0.19045.6456.

BuildId is `0.1.0+080503730a74.080503730a74f7c7e6aed0315c9f901fc7c5fcf8`, executable commit `080503730a74f7c7e6aed0315c9f901fc7c5fcf8`. Returned build-info equals the delivered .12 metadata, including private 25.1.0.44 API reference hashes and all five own-module hashes. Those hashes were independently checked against local package files; the workstation's actual module files/runtime hashes were not returned. Compilation metadata does not establish an installed Revit version, and this command intentionally never starts Revit.

## Findings

- Enter-default input is the packaged `examples/Revit_Batch_server-check.txt`: UTF-8, 165 bytes, one group, physical lines 2 and 3, no issues. Reported SHA-256 `98CF86DC01725E1BE9A4F66CF5EB8EB27B86334E2B619A7CBFE3519FF15B0306` matches the repository fixture. Raw workstation input snapshots are not embedded in this TXT, so their bytes cannot be independently rehashed.
- Exactly two request/return pairs occur under `http://revit/RevitServerAdminRESTService2025/AdminRESTService.svc`:

| Resource | HTTP | Recorded request duration |
| --- | --- | --- |
| `serverProperties` | 200 | 36 ms |
| `Test/contents` | 200 | 37 ms |

- Distinct valid Operation-GUIDs pair correctly with their returns. Events record anonymous authentication and direct/no-proxy policy; `restCredentialHosts` is empty. This proves the configured anonymous/direct route succeeds on this workstation, not an authenticated/proxied variant.
- Properties identify `MachineName=REVIT`. The folder response has `Path=Test`, folder `AR` and three models. Both requested models are found in `Models`, with exact returned `ModelSize` values: `Test_S1_R25.rvt` = 54,826,794; `Test_S2_R25.rvt` = 54,802,551. `Test_ALL_R25.rvt` is also listed by the server but is not an input/result model. These are raw REST size values, not memory estimates or RVT-content verification.
- One shared-folder listing serves both input rows. No ancestor request, descendant traversal, retry, bypass or cancellation occurs. Seeing `AR` in a containing-folder response does not imply it was traversed.
- All 12 events form one contiguous stream (1–12), with consistent run/build/source/PID/sessionIndex=0, monotonic timestamps/elapsed times and null logWriteError. Parsed-input metadata, settings, per-model events, attempt JSON and terminal completion agree exactly. Outcome is `verified`; both missing/unverified flags are false; summary is «Наличие моделей на сервере: проверено».
- `run-plan.json` declares diagnosticOnly=true/revitStarted=false. No Revit start event, session PID/result or bound journal is present, as expected. PID 9484 identifies Launcher, not Revit. Environment collection and model opening/saving are outside this command.
- Boot log is now embedded and identifies the matching executable path. The wrapper's post-exit sidecar is absent; no observed process exit-code claim is made from this pre-exit report.

## Decision and remaining work

The bounded .12 happy-path gate passes: Windows default input → parser → real server properties/shared-folder listing → both found → durable JSONL/JSON/TXT. No executable defect, rebuild, reinstall or repeated successful test is indicated. Requirements remain ТЗ v1.3. This is not full П03 or native model/parallel acceptance.

Remaining real-service cases include absent model/folder and ancestor discrimination, IIS path filtering/encoding, other hosts, retry/settings reload, mixed outcomes, bypass/cancel and authenticated/proxied routes. Synthetic tests cover logic, not those deployment variants. Remaining native Stage 1 gates, stored UI defaults, two-process isolation proof and warning handling also stay open.

The next independent implementation increment can prepare output naming, collision/path-length checks and a reviewable prelaunch summary from the accepted list. It must not silently integrate full parallel launching; the dedicated two-process proof precedes that integration. Full input/options/confirmation/session wiring and П01–П19 remain pending. Do not repeat completed parser, REST happy-path, model/content or save-failure gates.

Ignored local audit: `artifacts/field-69eaef2c/validation.json`, extracted events and list-server-check JSON. No executable or runtime settings changed; no unit tests or API rebuild were needed for this evidence-only review.
