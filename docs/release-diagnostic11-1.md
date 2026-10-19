# Diagnostic .11.1 bootstrap-export correction (19 October 2026)

The .11 field result 8996a555 passes Windows list rejection/retry/acceptance on an alternate user PC. It separately exposes missing boot text despite a recorded path: ReportExporter only recognizes launcherStarting. One line now accepts listValidationStarting too. Parser and Revit operation behavior are unchanged. The guide clarifies that the post-error Enter occurs in the same open command window. No successful parser/model test needs repeating or add-in installation solely for this patch. Field evidence and limits: `field-test-2026-10-19-list12.md`.

- Executable commit: `535d46386d9ac8eb7e1e31009817ab8612539126`.
- BuildId: `0.1.0+535d46386d9a.535d46386d9ac8eb7e1e31009817ab8612539126`.
- ZIP: `RevitBatch-0.1.0-diagnostic-535d46386d9a.zip`, 33,549,038 bytes.
- SHA-256: `500B902DFC25CD66920B29B6CCB91B315CF53633BA84763DFF4A733A9EE9A37F`.
- Clean managed build with SDK 8.0.426 and private exact 25.1.0.44 API references; zero warnings/errors. Preserved primary-checkout guide edit and unrelated DOCX work are excluded.
- Added regression reproduces omission before fix (77/78), then clean build passes 78/78 groups. It verifies boot inclusion for list/ordinary starts and nonfatal missing-file fallback. Linux CLI also includes a synthetic bootstrap marker. Its initially nonexistent XDG test directory produced relative appdata output; the actual output was inspected and the owned smoke folder moved into ignored evidence. No product/platform change is inferred from that harness setup.
- CRC, all 218 inventory entries/219 ZIP files, own module/build hashes, identical Core DLLs and 12 CMD CRLF verify. Three parser fixtures are byte-identical. No Autodesk DLL, RVT, manifests or DOCX ship. Native bootstrap inclusion after this fix is not yet field-tested; no repeat is requested because the successful parser gate remains valid and the fix only changes evidence lookup.

Release: https://github.com/levtmn/revit-batch-script/releases/tag/v0.1.0-diagnostic.11.1

Publication is confirmed: draft=false/prerelease=true, exact target, both assets uploaded, matching sizes/digests. Evidence remains in `artifacts/diagnostic11-1-handoff/` and `artifacts/field-8996a555/`; clean build log is `artifacts/diagnostic11-1-build.log`. The subsequent delivery-doc commit changes no executable bytes. Full Windows encoding matrix, REST/model access, native target-PC setup, remaining Stage 1 gates and full batch/acceptance remain separate.
