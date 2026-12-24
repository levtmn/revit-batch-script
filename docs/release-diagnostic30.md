# Diagnostic .30 release

**Field status:** [c86ce9b5](field-test-2026-11-01-ui-controls33.md) returned incomplete, with new UIA/state/hash delivery confirmed but proposed selector/dirty cause unproved and a manual existing-local overwrite. No repeat/install/export or new package is prescribed by the documentation-only review; assets/source tag remain unchanged.

[Prerelease](https://github.com/levtmn/revit-batch-script/releases/tag/v0.1.0-diagnostic.30), [design and limits](ui-observation-repair.md), owner guide `ПРОВЕРКА окна Revit.txt`.

- Source: `9a9c497f13105d411d51a8e0abc8c0fe27e80391`
- BuildId: `0.1.0+9a9c497f1310.9a9c497f13105d411d51a8e0abc8c0fe27e80391`
- ZIP: `RevitBatch-0.1.0-diagnostic-9a9c497f1310.zip`
- Bytes: 34,011,248
- SHA-256: `F3C2E359E94374CF210FD178C664CEA46170546DACD8C7D1E1CBC7638EE26C23`

Clean SDK8.0.426: **393/393 groups**, including19 new UI/partial-evidence/inventory/order regressions. Exact private API25.1.0.44: zero warnings/errors. All270 inventory hashes/271 files/30 CRLF CMD/CRC, module/reference hashes, unchanged rules, guides and private-data exclusions pass. Fifteen Linux flag/menu guard cases produce one TXT before input/REST/process. These are not native Windows/UIA or DocumentChanged evidence.

Published tag resolves to the exact executable source; both uploaded asset sizes/digests and notes match locally validated bytes. A preliminary 759bbb4 package was superseded before publication by nested-control identification and is not a release asset. The final clean build repeats all checks. Four owner-owned TXT/DOCX files remain byte-identical and unstaged. Managed build worktree is retained: the app rejects archiving it as the current primary checkout. No files were removed; package/build/CLI evidence is preserved separately. Draft PR stays unmerged.

Scope: read-only own-dialog native/accessibility inventory, opening/activation/change metadata, after hashes/source revalidation before rejecting failed document state, and independent review preserving bound partial facts. Existing native selector proof and IsModified checks are not relaxed. UIA values are diagnostic only. A slow provider can retain at most one background worker; no UI callback joins it. No input, save/sync/transaction/automatic action or active-document close is added.

One new .30 install/run/file selection/TXT is required by the guide. Unsupported controls or a dirty document can still yield incomplete/ExitCode1; do not repeat to manufacture success. Original .27/.28 remain complete; .29 data is retained. Native control compatibility, dirty-state cause, stored-default acceptance, AllEditable and full acceptance remain open. Requirements v1.4.

Ignored evidence: `artifacts/diagnostic30-final-build.log`, `diagnostic30-clean.log`, `diagnostic30-focused.log`, `validate-diagnostic30.py`, `diagnostic30-cli-smoke.py` and its app/log/validation; `artifacts/diagnostic30-final-handoff/` contains final ZIP/sidecar/build/inventory/source/package/publication checks. Preliminary build evidence is separately ignored under `diagnostic30-handoff/`. No private Autodesk DLL, customer report/journal/RVT/DOCX or test fixture is published in the package.
