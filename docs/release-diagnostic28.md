# Diagnostic .28 release

New bounded read-only gate: Verify-Saved-Failures.cmd / --verify-saved-failures / menu 27. See [design](saved-failure-verification.md) and `ПРОВЕРКА повторного открытия.txt`. Native .27/0483b37d is complete and is not repeated. The selected native .28 reopening gate now passes by [1b723dfc](field-test-2026-10-31-saved-reopen31.md); no new install/run/TXT/export or repetition is indicated. This is not full acceptance.

Published prerelease: [v0.1.0-diagnostic.28](https://github.com/levtmn/revit-batch-script/releases/tag/v0.1.0-diagnostic.28).

- Executable/source commit: `69f3f016806877eff503ab5e0108dd95682f5697`
- BuildId: `0.1.0+69f3f0168068.69f3f016806877eff503ab5e0108dd95682f5697`
- ZIP: `RevitBatch-0.1.0-diagnostic-69f3f0168068.zip`
- Size: 33,956,881 bytes
- SHA-256: `D4E530B8232BD438BEA2691D6952B0C950E2E701BC27BD33C794496AC180C82E`

The clean SDK 8.0.426 build passes 347/347 groups, including 25 new persistence/source-binding/mutation groups. Exact private Revit API 25.1.0.44 compilation has zero warnings/errors. ZIP CRC, 267 inventory entries/268 files, 29 CRLF CMD, module/reference hashes, unchanged rule payloads, wrapper/guide bytes and exclusions pass. Thirteen CLI flag/menu guard checks (new route/menu 27 plus old routes) each return one TXT before input/REST/process on Linux. Synthetic files/callbacks and these guards are not Windows/Revit execution evidence.

Published source tag and both asset sizes/SHA-256 digests match the validated local bytes; release notes also match. The build checkout is archived after preserving ignored package/build/managed CLI evidence. Four original user-owned TXT/DOCX files remain byte-identical and unstaged. No Autodesk binaries, raw returned field reports/journals/RVT, synthetic fixtures or user DOCX files are published.

Ignored reproducibility evidence:

- `artifacts/diagnostic28-build.log`: clean complete build, regression and API compilation
- `artifacts/diagnostic28-focused.log`: 25 focused development groups
- `artifacts/validate-diagnostic28.py`: portable package audit
- `artifacts/diagnostic28-cli-smoke.py`, `artifacts/diagnostic28-cli-smoke/validation.json`: 13 guard outcomes and preserved managed app
- `artifacts/diagnostic28-handoff/`: ZIP/sidecar, inventory/build metadata, source/package/publication validation, release/tag API metadata and notes

Only documentation metadata follows the executable commit; the release source tag is not moved. Existing passed native gates are not repeated. The selected native .28 content persistence/closure gate now passes; stored defaults/full geometry and full acceptance remain open.
