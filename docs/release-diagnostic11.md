# Diagnostic .11 delivery (18 October 2026)

This increment prepares independent Stage 2 list input while remaining Stage 1 native gates stay open. Validate-List.cmd checks encodings, physical line numbers, groups/order, quotes/comments, path syntax and cross-group duplicates. It reads once, persists exact attempted/accepted bytes and produces one TXT for rejected-then-accepted input. It invokes no environment probe, REST or Revit; format success is separate from model existence/execution. Requirements v1.3 and native model operations are unchanged. Protocol: `list-parser.md` and `ПРОВЕРКА списка.txt`.

- Executable commit: `697a2a5a2b6536ccfcfdc1b8189e4fa2efb8e1ea`.
- BuildId: `0.1.0+697a2a5a2b65.697a2a5a2b6536ccfcfdc1b8189e4fa2efb8e1ea`.
- Clean managed checkout, SDK 8.0.426, private exact 25.1.0.44 API references. The existing primary-checkout edit to `ПРОВЕРКА сохранности.txt` is preserved/excluded; its committed version ships.
- ZIP: `RevitBatch-0.1.0-diagnostic-697a2a5a2b65.zip`, 33,548,680 bytes.
- SHA-256: `509B7F310E94420CC4313C99092FA8F339A14B6CD76AED637B00ABB5EFA40288`.
- CRC and all 218 inventory entries/219 ZIP files verify; module/build-info hashes agree, both Core DLLs match, all 12 CMD files use CRLF without BOM. The new command, compiled Launcher/Core markers, Russian guide and three test fixtures are present with exact source bytes. Autodesk DLLs, RVTs, manifests and the production customer fixture are absent.
- Clean build passes 77/77 independent groups and exact-API Launcher/add-in compilation without warnings/errors. Fourteen new groups exercise actual requirements fixtures, 15 encoding/EOL combinations, error/line order, grouping/quotes, normalized duplicates, Unicode/invalid paths, byte snapshot stability and command retry/Enter/EOF/TXT/error precedence. The framework-dependent CLI also passes a Linux no-Revit/no-REST smoke with exact accepted bytes and no manifest/PID/environment evidence. Windows CMD/console remains pending owner TXT. No full П01/П02, Stage 1 or batch acceptance is inferred.

Release: https://github.com/levtmn/revit-batch-script/releases/tag/v0.1.0-diagnostic.11

GitHub publication is confirmed: draft=false, prerelease=true, exact executable target, both assets uploaded with matching local sizes and SHA-256 digests. Evidence is retained outside Git in `artifacts/diagnostic11-handoff/`: package-validation.json, github-release.json, exact package/inventory/ZIP/checksum and release notes. The clean build log is `artifacts/diagnostic11-build.log`; CLI smoke data is `artifacts/list-cli-profile/`. The later delivery-doc commit changes no executable bytes. No add-in installation is needed for this format command. Previously completed native model/failure/content tests need no repetition; remaining stored defaults, linked/all-open, background/parallel and full execution integration remain separate gates.


19 October field update: report 8996a555 now confirms the Windows UTF-8 errors/retry/acceptance workflow. The separate bootstrap inclusion defect is corrected by patch .11.1; the original .11 package remains unchanged. No successful parser/model test needs repeating. See `field-test-2026-10-19-list12.md`.
