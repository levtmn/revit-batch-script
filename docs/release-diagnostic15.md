# Diagnostic .15 parallel-queue handoff (20 October 2026)

Post-delivery field review: c5036717 passes the fixed two-process/two-model native recipe, including AR source existence/opening, four saved locals/two callbacks per process, both alive after results, overlapping API intervals, matching 98 events/package fingerprints and both raw journal hashes. No rebuild or repeated test is needed. Active peer progress during a manual dialog, three-process/background and remaining Stage 1 variants remain open. See field-test-2026-10-20-queues17.md. Initial delivery facts and then-pending statements below are publication history.

After the .14 one-model-per-process gate passes by 85795ec8, this increment combines two sequential models per process with the existing process ownership/controller. Scope: parallel-queue-probe.md. Requirements remain ТЗ v1.3; native multi-model parallel queues are not accepted by local tests.

- Executable commit: `543ff085c5b279a692c585f665124ec61aedb440`.
- BuildId: `0.1.0+543ff085c5b2.543ff085c5b279a692c585f665124ec61aedb440`.
- ZIP: `RevitBatch-0.1.0-diagnostic-543ff085c5b2.zip`, 33,654,620 bytes.
- SHA-256: `DB86DE5F8866C26B82B0018D9FCDBD825EFE1385261BCB258BCABFE123AB5F2C`.
- Clean managed checkout, SDK 8.0.426, exact private 25.1.0.44 API references. Test/add-in builds: zero warnings/errors; 159/159 independent groups pass. Existing preservation-guide edit and unrelated DOCX files retain baseline hashes and are excluded from the commit.
- New cases cover fixed ordered arrays/operation binding, own indexed checkpoints, partial/failing/swapped results, second-callback order, API/document/final-inventory/timing errors, RSN normalization, interleaved unfinished/finished queues and failed-peer continuation. Two real synthetic dotnet children each publish two model records/checkpoints, stay alive through review and exit 0 cooperatively after handle disposal. Helpers perform no Revit/model API work and are not shipped.
- Two clean managed Linux negative CLI smokes (direct --probe-parallel-queue and menu 14 with UTF-16LE input) exit 1 on Windows guard; each writes one TXT and no REST/PID/manifest/parallel-plan/process-start evidence. This checks routing/guard/export, not Windows CMD/Revit.
- ZIP CRC and all 228 inventory hashes/229 files agree, including own module/build hashes, identical root/add-in Core, 16 CRLF CMDs, new guide/settings/fixture bytes and exact API reference versions/hashes. No Autodesk DLL, RVT, DOCX, installation/session manifest or test helper is shipped.

Release: https://github.com/levtmn/revit-batch-script/releases/tag/v0.1.0-diagnostic.15

Publication confirmed: draft=false/prerelease=true, exact executable target commit and both uploaded assets with matching sizes/SHA-256 digests. Local evidence: `artifacts/diagnostic15-handoff/`, `artifacts/diagnostic15-build.log`, `artifacts/diagnostic15-tests.log`, `artifacts/diagnostic15-api-build.log`, `artifacts/diagnostic15-cli-smoke/validation.json`.

Owner protocol is ПРОВЕРКА параллельные очереди.txt: fresh extraction, save work/close Revit, Install-Addin.cmd, one manual Revit 2025 trust/start/close if asked, one Probe-Parallel-Queues.cmd (menu 14), accepted output-root Enter and confirmation 1. All four fixed dedicated Test/Test-AR paths are prechecked; AR availability has not yet been field-verified for this operation. If unverified choose cancellation for the initial handoff; confirmed missing paths stop before launch. Keep both new Revit windows open through TXT, ignore missing-link messages/open as-is, unclear other dialog -> leave open and Ctrl+C for partial report. Return one TXT including errors, no repeated successful previous gates.

Native .15 outcome is pending. A green synthetic report is not a native result; overlapping process lifetimes are not necessarily overlapping server work or active sibling progress during a manual dialog. Three processes, 10-minute background chaining, loaded links/defaults/resource/licensing/cache/closure/fault/dialog variants, general list-to-session integration, warning automation and П01–П19 remain open. All saved documents/Revit processes intentionally remain open.
