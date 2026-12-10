# Diagnostic .9 delivery (18 October 2026)

The package adds the next bounded Stage 1 gate: real first-model Save under temporary ReadOnly, attribute/hash/exception evidence, retained-document checking and second-model continuation. Diagnostic acceptance is separate from queue success: the queue remains incomplete and Launcher returns 1. Field protocol and limits: `save-failure-probe.md` and `ПРОВЕРКА отказ сохранения.txt`.

- Executable commit: `5446db82d09da74c0de54e7d48b109b5e6a49279`.
- BuildId: `0.1.0+5446db82d09d.5446db82d09da74c0de54e7d48b109b5e6a49279`.
- Built in a clean managed checkout with SDK 8.0.426 and the owner's private 25.1.0.44 API DLLs. The pre-existing primary-checkout edit to `ПРОВЕРКА сохранности.txt` is preserved/excluded.
- ZIP: `RevitBatch-0.1.0-diagnostic-5446db82d09d.zip`, 33,512,647 bytes.
- SHA-256: `B860FCCA6D1ECF7728D2AB57F2FC2370529653FF0C15852E6FEB084AE802EF44`.
- 212 ZIP files, all 211 inventory entries and own module hashes verified; CRC passes, every CMD uses CRLF without BOM. Launcher/add-in Core binaries match. New command, Russian guide and marker strings are present; no persistent fault flag is shipped in settings. Autodesk API DLLs and RVTs are absent.
- Clean-build 51/51 independent groups pass; Launcher/add-in compile without warnings/errors. New tests exercise Linux filesystem flags and fake Save delegates, not Revit or Windows denial. Native .9 Save failure/type/UI, cleanup/hash and document-retention/continuation behavior remain unverified until the owner's TXT returns. The .8 happy-path evidence does not establish this new operation.

Release: https://github.com/levtmn/revit-batch-script/releases/tag/v0.1.0-diagnostic.9

Ignored local evidence is retained in `artifacts/diagnostic9-handoff/` (package-validation.json, exact build-info/inventory, ZIP/checksum and release notes). GitHub publication is confirmed: draft=false, prerelease=true, exact executable target, both asset states uploaded, sizes and digests matching local ZIP/checksum files. The API response is retained as github-release.json. No edited-element recovery, full П15 (three models/both modes), stored UI defaults, linked/background/parallel proof or full acceptance is claimed.
