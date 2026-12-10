# Diagnostic .14 two-process handoff (20 October 2026)

Native field follow-up 85795ec8 now passes the bounded two-process happy path: separate PIDs 9812/15184, both locals saved and their processes observed alive after results, matching claims/events/package fingerprints and both raw journal hashes. No executable change or repeated test is needed. API calls did not overlap; multi-model/three-process/background/closure and other Stage 1 gates remain open. See field-test-2026-10-20-parallel16.md. Initial delivery/past field-review statements below are retained as history.

Post-delivery field review: 2d902390 runs the old probe-sequence command successfully in one Revit, with matching .14 package/installed/API hashes and two saved locals. It is not the new two-process test and does not establish a failed second launch. No rebuild or reinstallation is indicated; owner should run the existing Probe-Two-Processes.cmd/menu 13 once. See field-test-2026-10-20-sequence15.md. Two-process native evidence remains pending; initial delivery facts follow.

The .13 Windows preview passed; the next missing Stage 1 gate is process isolation. This increment starts two dedicated Revit processes with one fixed test model per process, using local/Audit=false/closed user worksets. It does not integrate the list parser/production launch flow or complete Stage 1. Architecture and limitations: `two-process-probe.md`. Requirements remain ТЗ v1.3.

- Executable commit: `48f94157fbea7fb863e7b06e67bfa348aaca9815`.
- BuildId: `0.1.0+48f94157fbea.48f94157fbea7fb863e7b06e67bfa348aaca9815`.
- ZIP: `RevitBatch-0.1.0-diagnostic-48f94157fbea.zip`, 33,637,295 bytes.
- SHA-256: `7C4E12D0D4D18F29A0B5BB426B12D5E2892FDB3110E4234809821E4F922CC084`.
- Clean managed checkout, SDK 8.0.426, exact private 25.1.0.44 API references. Test/add-in builds: zero warnings/errors, 145/145 independent test groups. Primary checkout's existing preservation-guide edit and unrelated DOCX files retain their baseline hashes and are excluded from the commit.
- The real OS harness launches two synthetic dotnet child processes, passes separate environment tokens/manifests, observes own claims/PIDs and both alive after results, disposes secondary handles without killing and releases children cooperatively with exit 0. This is controller/IPC evidence only: no Revit/model API or RVT is used; helpers are not shipped.
- Two managed Linux negative CLI smokes (direct flag and menu 13, UTF-16LE input) exit 1 at the Windows guard, each export one TXT and create no session manifest/PID/REST/process-start evidence. They do not establish Windows CMD behavior.
- ZIP CRC and all 226 inventory hashes/227 files agree, including own module/build hashes, identical root/add-in Core, 15 CRLF CMDs and the new guide/settings/fixture bytes. No Autodesk DLL, RVT, DOCX, add-in installation manifest or session manifest is shipped.

Release: https://github.com/levtmn/revit-batch-script/releases/tag/v0.1.0-diagnostic.14

Publication confirmed: draft=false/prerelease=true, exact target commit and both uploaded assets with matching sizes/SHA-256 digests. Local evidence: `artifacts/diagnostic14-handoff/`, `artifacts/diagnostic14-build.log`, `artifacts/diagnostic14-tests.log`, `artifacts/diagnostic14-api-build.log`, `artifacts/diagnostic14-cli-smoke/validation.json`.

Owner protocol: `ПРОВЕРКА два процесса.txt`. Extract to a fresh folder; save existing work and close all Revit for Install-Addin.cmd. Manually start Revit 2025 once to permit the unsigned add-in if asked, then close that empty window. Run Probe-Two-Processes.cmd once, reuse an accepted output root on Enter, confirm 1 and keep both newly launched windows open until the report. Missing-link messages: ignore/open as-is; other unclear dialogs: leave open and Ctrl+C in Launcher for partial TXT. Return one TXT, including failures; do not repeat successful previous native/parser/REST/preview tests.

Field evidence for this increment is pending. Successful synthetic logs are not a native result. Remaining gates include three processes, multiple sequential models per concurrent process, background/linked/default/resource/licensing/cache interactions, explicit sibling/other-session isolation and Windows closure/Ctrl+C variants, full list-to-REST-to-plan-to-session wiring, warning automation and П01–П19. Both Revit processes/models intentionally remain open.
