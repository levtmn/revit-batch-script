# Diagnostic .17 background scheduling handoff (20 October 2026)

Post-delivery field update 7180cb6d: native scheduling/resources pass (six saved locals, twenty heartbeats/600+ seconds per slot, 422 consistent events, 463 valid metric samples and matching full journal hashes). Combined passed=false is correct because slot 1 has no minimized sample inside its pause; slots 2/3 do. A long initial manual dialog separates the pauses. Delivered console wording mistakenly treats historical pause starts as simultaneous; source-only correction with a late-slot regression passes 183/183 groups and will ship in a later package. The .17 ZIP/target/hash below remain unchanged; no reinstall/native rerun requested. See field-test-2026-10-20-background19.md. Remaining initial-pending statements below are delivery history, not current conclusions.

After native .16/d3a0a09e passes, this increment adds the deliberately delayed background recipe and owned-process resource sampling. Scope: background-probe.md. Requirements remain ТЗ v1.3. Native ten-minute/minimized operation is pending; local/simulated clocks cannot establish it.

- Executable commit: `33b2ce48f97be2f68bee73a06e35f32534845914`.
- BuildId: `0.1.0+33b2ce48f97b.33b2ce48f97be2f68bee73a06e35f32534845914`.
- ZIP: `RevitBatch-0.1.0-diagnostic-33b2ce48f97b.zip`, 33,683,638 bytes.
- SHA-256: `B5B622EBE254C076F773363763B51DC2B17D52EFDF02A091484DA8C58058E38C`.
- Clean managed checkout, SDK 8.0.426, exact private RevitAPI/RevitAPIUI file version 25.1.0.44 and established hashes. 182/182 independent groups; test/add-in builds have zero warnings/errors. All four unrelated preservation-guide/DOCX baseline hashes remain unchanged and excluded from commits.
- Eleven new groups cover monotonic duration/spacing, operation/slot binding, full synthetic pause/export, rejection of old results/early/missing/misordered/rejected wake evidence, wrong/changed heartbeat documents, metric identity/read/peak/window gaps, partial/cancelled monitoring and failed-wake continuation. NativeProcess reader checks actual Linux memory. Existing two-/three-child OS harnesses pass. Added ordering exposed separate test-fixture start clocks; they now use one shared identity instead of weakening production checks. Synthetic long waits are explicit historical timestamps/injected clocks, not ten-minute sleeps or Revit execution. Helpers are not shipped.
- Clean managed Linux CLI smokes for --probe-background and menu 16 (UTF-16LE input) each exit 1 at Windows guard, write one TXT and no REST/PID/manifest/parallel-plan/process-start evidence. This verifies routing/guard/export only.
- ZIP CRC, all 232 inventory hashes/233 files, module/build hashes, identical root/add-in Core, 18 CRLF CMDs and new guide/settings/fixture bytes match. Autodesk DLL/RVT/DOCX/session manifests/test helpers are excluded.

Release: https://github.com/levtmn/revit-batch-script/releases/tag/v0.1.0-diagnostic.17

Publication confirmed: draft=false/prerelease=true, exact executable target commit and both uploaded assets with sizes/SHA-256 equal to local files. Draft PR #2 updated for the background recipe; clean build worktree archived after validation.

Local evidence: artifacts/diagnostic17-handoff/package-validation.json, diagnostic17-build.log, diagnostic17-tests.log, diagnostic17-api-build.log, diagnostic17-cli-smoke/validation.json.

Owner protocol: ПРОВЕРКА фон.txt. Fresh extraction, save work/close Revit, install add-in, manual Revit 2025 trust/start/close if asked, run only Probe-Background.cmd once (menu 16). Reuse output root on Enter, confirmation 1; cancel with 2 if REST unverified. All six sources/three exact containing folders were native-verified in .16 but remain prechecked per run. Handle initial missing links manually. At the all-three-pause line use Win+D, leave computer awake and avoid task interaction for eleven minutes, then return/answer remaining link dialogs. Unknown dialog/no report after return/answers -> Ctrl+C and one partial TXT. All Revit/models remain open. No repeated .16/earlier passed recipe.

Each session saves model one, waits at least 600 monotonic seconds with 30-second API heartbeat target, then separately opens/saves model two. Timer signals Raise only, documents remain on API thread; no ten-minute main-thread sleep or permanent hot Idling during pause. Launcher records working/private/OS peak working set and PID-checked optional IsIconic every ten seconds, plus final completion. Review requires existing six-model/all-three-live proof, ordered pause/callback/doc state evidence and valid bound resources with a minimized observation during each wait. Samplings do not establish continuous minimization/no input or a simultaneous aggregate memory peak. Window callbacks/resource errors remain explicit rather than success.

Native sustained/minimized scheduling, true load/П19, Windows closure/fault variants, loaded links/defaults, automated warning rules, arbitrary list-to-REST-to-session integration and full П01–П19 remain open. Older commands retain their original short recipes without this background pause.
