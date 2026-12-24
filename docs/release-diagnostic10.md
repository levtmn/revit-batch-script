# Diagnostic .10 delivery (18 October 2026)

This package implements the next bounded Stage 1 gate after the verified .9 local failure: real first-model detached SaveAs against an owned output-directory collision, safe non-recursive cleanup, identity-bound retained-document checking and second detached-model continuation. Diagnostic expectation stays separate from queue success: sequenceIncomplete and prescribed Launcher ExitCode 1 remain. Field protocol and boundaries: `saveas-failure-probe.md` and `ПРОВЕРКА отказ SaveAs.txt`.

- Executable commit: `1a11e23b6a97d5e0ac4a8fc0d8bacb30e33c0ed7`.
- BuildId: `0.1.0+1a11e23b6a97.1a11e23b6a97d5e0ac4a8fc0d8bacb30e33c0ed7`.
- Built in a clean managed checkout with SDK 8.0.426 and private 25.1.0.44 API DLLs. The pre-existing primary-checkout edit to `ПРОВЕРКА сохранности.txt` is preserved/excluded; ZIP contains its committed version.
- ZIP: `RevitBatch-0.1.0-diagnostic-1a11e23b6a97.zip`, 33,530,153 bytes.
- SHA-256: `F822FB1CDF33AF2C2C88C95786B69B98FCF30F5BC13DF4F234239A34F35D46E1`.
- 214 ZIP files, all 213 inventory entries and own module hashes verified; CRC passes, all eleven CMD files use CRLF without BOM. Launcher/add-in Core binaries match. New command, Russian guide and compiled Launcher/Core/add-in identifiers are present. No persistent fault setting, Autodesk binaries, RVTs or manifests ship.
- Clean-build 63/63 independent groups pass; Launcher/add-in compile with zero warnings/errors. Twelve new groups cover isolated mode/names, actual owned-directory operations around a synthetic SaveAs delegate, path/reparse guards, destination race, foreign content/marker/replacement RVT/backup preservation, checkpoint failure, empty-path retained identity, second independent central and TXT/error precedence. These Linux checks do not execute Revit or establish Windows collision behavior. The actual native exception/UI/cleanup/retention/second-save flow is pending the owner TXT.

Release: https://github.com/levtmn/revit-batch-script/releases/tag/v0.1.0-diagnostic.10

GitHub publication is verified: draft=false, prerelease=true, exact executable target, both assets uploaded, sizes and SHA-256 digests match the local ZIP/checksum. Ignored evidence is retained in `artifacts/diagnostic10-handoff/`: package-validation.json, github-release.json, build-info/inventory, ZIP/checksum and release notes. The later delivery-doc commit does not change these executable bytes. Completed local/happy-path/content/manual gates need no repetition. No edited-element recovery, full П15, stored UI defaults, remaining variants, parallel/full batch or complete acceptance is claimed.


Subsequent field review: .10 / 6f252a37 now confirms the native SaveAs exception, owned cleanup, first retained modified detached Document and second independent-central save/release. No executable defect/new package is indicated. Original delivery-time limits above are preserved; current results and remaining gates are in `field-test-2026-10-18-saveas-failure11.md`.
