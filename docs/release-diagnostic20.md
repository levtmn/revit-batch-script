# Diagnostic .20 selectable list execution handoff (22 October 2026)

Scope: docs/list-options-execution.md; requirements remain ТЗ v1.3. The prior .19 native 1/3/2 happy path passes by e2a19203. This increment wires mode/Audit/workset choices to actual execution and mode-aware review; the selected native .20 detach/Audit/all-open recipe now passes by 8844ae7c; other combinations/acceptance remain open. See field-test-2026-10-22-options22.md. Published binaries/ZIP are unchanged.

- Executable commit: `635d7f56ae8c2c86d5cc2e41e37c4749a73deddd`.
- BuildId: `0.1.0+635d7f56ae8c.635d7f56ae8c2c86d5cc2e41e37c4749a73deddd`.
- ZIP: `RevitBatch-0.1.0-diagnostic-635d7f56ae8c.zip`, 33,727,403 bytes.
- SHA-256: `5026412BB3D6963A3F544111D67E9A00E95581F7BAF22EA406D0CCE0E94B727C`.
- Clean managed checkout, SDK 8.0.426. **234/234 independent groups** and exact private API 25.1.0.44 compilation, both zero warnings/errors. Thirteen new groups cover all eight choice combinations, binding to manifests/frozen names, optional/required release, seventeen falsified mode/central/default/ownership/API cases, fixed-probe isolation, full confirmation/commit flow and refusal/EOF without result allocation. Synthetic evidence is not Revit execution.
- ZIP CRC, all 241 inventory entries/242 files, identical root/add-in Core, module/build/API-reference hashes, 21 CRLF CMDs and selected guide/fixture/settings bytes pass. The committed preservation guide matches the ZIP; four unrelated primary-checkout preservation-guide/DOCX hashes remain unchanged and excluded. Autodesk DLL/RVT/DOCX/helpers/session manifests are excluded.
- Clean managed --batch, menu 19 with UTF-16LE input and legacy --batch-local each stop at the Windows guard with exit 1, one TXT and four scoped events, without input/REST/PID/manifest/start. This verifies command routing and diagnostic failure, not Windows UI/native integration.

Release: https://github.com/levtmn/revit-batch-script/releases/tag/v0.1.0-diagnostic.20

Owner handoff: ПРОВЕРКА режимов списка.txt. One add-in installation with Revit 2025 closed, one Run-List.cmd and one TXT. Enter selects one group/two known Test_S1/Test_S2 models; choose 2/2/2 (detach/Audit/all-open), an existing root and confirmation 1. Manually ignore missing links; unexpected dialog/failure -> partial TXT without retry. No ten-minute wait, minimization, geometry inspection or manual reopen. Saved models and Revit remain open.

No warning automation, synchronization with the original RSN, foreign-window control, process termination/restart or resumable prepared-plan is added. Full native choice matrix, stored UI defaults/content, loaded links, path/naming races, Windows closure/unsaved/fault/load acceptance, .17 slot-1 minimized observation and full П01–П19 remain open.

Ignored evidence: artifacts/diagnostic20-build.log, diagnostic20-options-tests.log, diagnostic20-options-api-build.log, diagnostic20-handoff/package-validation.json and diagnostic20-cli-smoke/validation.json. The clean managed build worktree is archived after copy-out and validation.

Field update, 8844ae7c: both independent-central saves, open/ownerless/noneditable worksets after release, two audit phases, one ordinary loaded link and retained final documents pass. All 68 events, six API pairs, installed hashes and full journal hash agree. No new ZIP/rebuild/reinstall/repeat is indicated; no source or test/API rerun accompanies this evidence-only review.
