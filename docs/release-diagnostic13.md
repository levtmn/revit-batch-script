# Diagnostic .13 output-plan handoff (19 October 2026)

Post-delivery field review: 73e5ff1e passes the Windows local/Audit=true/all-workset preview with root retry, groups 2/2, names/path lengths, original timestamp and nine consistent events. No executable change/repackaging/repeated run is needed. See field-test-2026-10-20-plan14.md. Initial handoff descriptions below are retained as publication history.

The next bounded Stage 2 increment adds independent names, timestamp/folder occupation, path estimates and summary rendering after the .12 REST field pass. Method and limits: `output-plan.md`. Requirements remain ТЗ v1.3; no REST/native/parallel acceptance is added by this preview.

- Executable commit: `46b98bba1a1b3a2002f6f4a439cf62b52025138b`.
- BuildId: `0.1.0+46b98bba1a1b.46b98bba1a1b3a2002f6f4a439cf62b52025138b`.
- ZIP: `RevitBatch-0.1.0-diagnostic-46b98bba1a1b.zip`, 33,596,350 bytes.
- SHA-256: `84557C2CC84FD2504594E898F3E4B7704BFC503ED835FDF549FAA3062817993F`.
- Clean managed checkout, SDK 8.0.426, exact private 25.1.0.44 API hashes. Both clean test/add-in builds have zero warnings/errors; 117/117 independent groups pass. Primary checkout's existing preservation-guide edit and unrelated DOCX files retain their baseline hashes and are excluded.
- Two Linux CLI smoke runs (direct flag and menu 12, UTF-16LE stdin) produce local/detached 2-group/4-model previews, both exit 0, include summary/TXT, reuse the remembered output root on Enter and leave that root empty. No environment/session manifest/PID, REST or Revit-start event is produced. These are managed local harness results, not Windows CMD or Revit integration.
- ZIP CRC, all 224 inventory entries/225 files, own module/build hashes, identical Core copies, 14 CMD CRLF, default fixture/guide/settings and private API reference versions/hashes match. No Autodesk DLL, RVT, DOCX or add-in/session manifest is shipped. The diagnostic's 250-character estimate does not replace native probes' existing 220-character guard or certify all backup variants/unknown actual usernames.

Release: https://github.com/levtmn/revit-batch-script/releases/tag/v0.1.0-diagnostic.13

Publication confirmed: draft=false/prerelease=true, exact target commit and both assets uploaded with matching sizes/SHA-256 digests. Local evidence: `artifacts/diagnostic13-handoff/`, `artifacts/diagnostic13-build.log`, `artifacts/diagnostic13-tests.log`, `artifacts/diagnostic13-api-build.log`, `artifacts/diagnostic13-cli-smoke-v2/validation.json`.

Owner action: extract the ZIP into a fresh folder, run only Preview-Plan.cmd once, Enter for the offline fixture, choose 1/1/1, choose an existing local output root (Enter reuses a shown valid root) and return the TXT named by «Отчёт:». Exact instructions: `ПРОВЕРКА плана.txt`. No add-in installation, result-folder/model creation or repeated successful parser/REST/native test is needed.

The bounded Windows preview/console handoff now passes by 73e5ff1e; other branches remain separate gates. Real REST negative/deployment variants, remaining Stage 1 defaults/background/linked/two-process gates, actual username/backup/path bounds, atomic folder creation/replanning, full input/confirmation/session wiring, warning rules, parallel processing and П01–П19 remain open.
