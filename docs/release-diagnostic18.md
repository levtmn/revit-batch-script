# Diagnostic .18 integrated preparation handoff (20 October 2026)

After the .17/7180cb6d review, this bounded Stage 3 increment composes the independently tested list parser, per-model REST precheck, options, remembered root, global output planning and explicit diagnostic-plan confirmation. Requirements remain ТЗ v1.3. Scope/control flow/evidence/limits: run-preparation.md.

- Executable commit: `ec569fb990735cde07454abf6d5b1cd7b47de908`.
- BuildId: `0.1.0+ec569fb99073.ec569fb990735cde07454abf6d5b1cd7b47de908`.
- ZIP: `RevitBatch-0.1.0-diagnostic-ec569fb99073.zip`, 33,698,085 bytes.
- SHA-256: `C82DD71239F209164C8EC947B9CA7188A13586908ECD817E3B95B898BDC44426`.
- Clean managed checkout, SDK 8.0.426; exact private RevitAPI/RevitAPIUI version 25.1.0.44 with established hashes. **202/202 independent groups** pass; test/add-in builds have zero warnings/errors. All four unrelated preservation-guide/DOCX hashes remain unchanged and excluded from commits.
- Nineteen new preparation groups cover guarded composition/order, accepted bytes despite source mutation and independent TXT recovery, global collisions/detach/Audit/worksets/threshold, invalid/missing input, partial/all-unverified bypass, settings retry including damaged JSON/no stale endpoint and changed Revit.exe, every option/EOF/refusal, rejected roots/preference reuse, incompatible REST row handoffs, blocked-input and HTTP cancellation, actual loopback body cancellation, endpoint redaction and interrupted export. The prior late-background-pause regression ships in this ZIP too. Local/synthetic/loopback tests are not native Revit or Windows console evidence.
- Managed Linux CLI flag/menu-17 smokes (UTF-16LE menu input) both exit 1 at Windows guard and export one TXT. Exactly four scoped start/environment/failure events, no list read, REST, PID, manifest, parallel plan or process start. This verifies routing/guard/export, not the Windows success path.
- ZIP CRC and all 235 inventory entries/236 files, package/module/build/API-reference hashes, identical root/add-in Core, 19 CRLF CMDs and new/updated guide/fixture/settings bytes pass. Autodesk DLL/RVT/DOCX/session manifests/test helpers are excluded.

Release: https://github.com/levtmn/revit-batch-script/releases/tag/v0.1.0-diagnostic.18

Local evidence: artifacts/diagnostic18-build.log, diagnostic18-test-build.log, diagnostic18-tests.log, diagnostic18-api-build.log, diagnostic18-handoff/package-validation.json, diagnostic18-cli-smoke/validation.json. The build worktree is archived after artifacts and smoke inputs are copied out.

Owner protocol: ПРОВЕРКА подготовки.txt. Fresh extraction, no add-in update or closure of existing Revit sessions. Run Prepare-Run.cmd exactly once (menu 17), Enter for the six known test sources/three ordered pairs, choices 1/1/1, reuse the existing output root on Enter and choose 1 at «Сохранить подготовленный план?». Missing/unavailable REST: Ctrl+C at file input or 3 at the REST question, then return the TXT without retrying the entire command. Return one TXT in all cases. No old successful parser/REST/model/failure/background run is repeated.

The command never starts Revit or creates the output run folder. Its confirmed prepared-plan.json is diagnosticOnly=true/executable=false; paths are estimates and unreserved. It records the exact attempted/accepted input bytes in JSONL/TXT, per-row availability, all options, path estimates, summary and outcome. Actual «Начать обработку?», atomic folder creation/replanning, actual Revit-username naming and list-to-native queues remain future work. A hard console close may leave incomplete diagnostics for a later export.

The .17 active-pause prompt fix now ships: after polling all slots, it names only active/nonterminal waitingSessions. Native model/timer/resource/checker code is unchanged. The .17 result remains partial: 7180cb6d proves six saved locals, twenty Accepted callbacks and 600+ seconds per slot, matching 422 events/full journals and 463 valid metric samples; only slot 1 lacks minimized evidence during its own wait. No checker weakening or repeat is requested. Native integrated preparation, other variants/stored defaults/loaded links/warning rules/closure/fault/true resource load and full П01–П19 remain open.
