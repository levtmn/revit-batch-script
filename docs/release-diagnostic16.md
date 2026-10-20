# Diagnostic .16 three-queue handoff (20 October 2026)

Post-delivery native update: d3a0a09e passes the fixed three-process/two-model recipe. All six locals remain open, all three processes are alive after results, all 140 events/three checkpoints/package hashes and full journal hashes agree. AR1 precheck/open/save passes; session 3 completes CreateNewLocal during session 2's manual dialog, before its journal-confirmed 1002 answer. No rebuild/reinstall/repeat. See field-test-2026-10-20-three18.md. Initial delivery facts and then-pending statements below are publication history; remaining background/full acceptance variants stay open.

After .15/c5036717 passes two processes/two models, .16 adds a bounded third queue. Scope: three-queue-probe.md. Requirements remain ТЗ v1.3. Native three-process behavior is pending; local tests do not establish it.

- Executable commit: `ab7ac84ba0f4740e4eece8c3d32927e8cd75a15b`.
- BuildId: `0.1.0+ab7ac84ba0f4.ab7ac84ba0f4740e4eece8c3d32927e8cd75a15b`.
- ZIP: `RevitBatch-0.1.0-diagnostic-ab7ac84ba0f4.zip`, 33,661,633 bytes.
- SHA-256: `E9B040BFB78D92DD5A559C9EC49754512B90342082E11A2F277C8BDEB4723804`.
- Clean managed checkout, SDK 8.0.426 and exact private 25.1.0.44 API references. 171/171 independent groups; test/add-in builds have zero warnings/errors. Unrelated preservation-guide/DOCX changes retain all four baseline hashes and are excluded from commits.
- Twelve new groups cover exact third-slot fixture/operation/order/count binding, legacy two-slot rejection, all-three TXT and token redaction, foreign/missing third PID/claim/result/checkpoint/events/journal, pairwise liveness rejection and post-result timing, previous-slot readiness timeout/minimum gap, failed/rejected/exited middle slot, cancellation after one/two starts and invalid manifest arrays. Three real synthetic dotnet children each publish two model records and stay alive through review, then release cooperatively and exit 0. Helpers execute no Revit/model APIs and are not shipped.
- Managed Linux negative CLI smokes for --probe-three-queues and menu 15 (UTF-16LE input) each exit 1 on the Windows guard, write one TXT and no REST/PID/manifest/parallel-plan/process-start evidence. The first smoke harness omitted creation of its XDG data directory, so .NET used a relative fallback; that harness setup was corrected before both isolated checks passed. No executable change was needed. This is routing/guard/export validation, not Windows CMD/Revit proof.
- ZIP CRC and all 230 inventory hashes/231 files agree, including module/build hashes, identical root/add-in Core, 17 CRLF CMDs and new guide/settings/fixture bytes. Both API references are file version 25.1.0.44 with the established private hashes. Autodesk DLL/RVT/DOCX/session manifests/test helpers are excluded.

Release: https://github.com/levtmn/revit-batch-script/releases/tag/v0.1.0-diagnostic.16

Publication confirmed: draft=false/prerelease=true, exact executable target commit, both assets uploaded with sizes and SHA-256 digests equal to local files. Clean build worktree archived after packaging/smokes. Draft PR #2 updated for the three-queue scope.

Local evidence: artifacts/diagnostic16-handoff/package-validation.json, diagnostic16-build.log, diagnostic16-tests.log, diagnostic16-api-build.log and diagnostic16-cli-smoke/validation.json.

Owner protocol: ПРОВЕРКА три очереди.txt. Fresh extraction, save work/close all Revit, Install-Addin.cmd, one manual Revit 2025 start/trust/close if asked, one Probe-Three-Queues.cmd (menu 15), accepted output-root Enter and confirmation 1. All six sources are prechecked; AR1 availability has not yet been field-verified. If unverified choose cancellation for this initial handoff; confirmed missing paths stop automatically. Keep all three new Revit windows open through TXT; ignore missing-link messages/open as-is; an unclear other dialog stays open while Ctrl+C collects partial TXT. Return one TXT including errors. No ten-minute wait and no repeat of passed previous gates.

Success requires six saved rows, six accepted callbacks, eighteen API pairs, three own two-document inventories, three distinct bound PID/journal identities and all-three-alive observations at third start/after all results. It does not by itself prove active peer progress during a dialog, sustained background work or model content. Ten-minute background/resource/licensing/cache, loaded links/defaults, Windows closure/fault/dialog variants, general list integration, warning automation and П01–П19 remain open. All saved documents/Revit processes intentionally stay open.
