# Diagnostic .36 release

Native field update: [abfbd8f7](field-test-2026-11-01-visual40.md) verifies two readable bound PNGs, six selected-file proofs and cancel/hash completion. The overall proposal remains incomplete: the arrow beside Open is visible, but its menu/workset value is not observed. No repeat/install/export/new package is needed. Publication details below describe the unchanged release.

[Prerelease](https://github.com/levtmn/revit-batch-script/releases/tag/v0.1.0-diagnostic.36). [Design and limitations](owned-dialog-visual.md); owner guide `ПРОВЕРКА предложения наборов.txt`.

- Executable/source/tag: `3ac5aa6c911c1a86bb7d8dd74261f97104a0ecd4`
- BuildId: `0.1.0+3ac5aa6c911c.3ac5aa6c911c1a86bb7d8dd74261f97104a0ecd4`
- ZIP: `RevitBatch-0.1.0-diagnostic-3ac5aa6c911c.zip`
- Bytes: 34,088,615
- SHA-256: `E60D17575E45D4BA84BB176C42D5D97B64A356C2472764A986A7F52FED3D552F`

Clean SDK8.0.426: **576/576 groups**, 42 new, including229 focused groups verified as a subset of the final full run. Exact private API25.1.0.44 compilation: zero warnings/errors. CRC/all274 inventory hashes/275 files/32 CRLF CMD, module/reference/rule/settings/guide hashes and private-data exclusions pass. Nineteen Linux flag/menu guards stop before input/REST/process with one TXT; these are not native UI tests.

A synthetic RGB PNG survives the actual primary JSONL-to-TXT export byte-exactly, with token exclusion and old-route rejection, and decodes through Pillow at32×32. This independently checks the binary handoff without claiming native Revit rendering. PNG corruption/identity/privacy/size/current-sample/two-attempt/partial-export tests preserve the original workset/default/hash/cancel guards.

Published source tag, both uploaded asset sizes/digests and release notes match validated local bytes. Four original owner TXT/DOCX files remain byte-identical and unstaged. Reused clean primary diagnostic30-build checkout is retained at executable source; build/package/CLI/export evidence stays outside it. Draft PR remains unmerged. No customer TXT/journal/RVT/private API or owner DOCX is shipped. The preserved TXT guide in the package comes from committed source, not the owner's unstaged main-workspace edit.

The same choice route can render the exact owned selected-file Open window into at most two offscreen PNG payloads. Completed selected-file proof and nonexcluded UIA content precede completed native own/nonpassword descendant enumeration, exact dialog/list/parent/Open/2389 bindings and bounded rectangles/DPI. Matching before/after native frames and current filename/folder,2048×1536/RGB8/1MiB encoded bounds and PNG envelope/CRC/hash checks are required. Foreign/changed/protected/late/failed evidence discards pixels. Current sample controls and independent selected-file proof bind the image at review. BoundDialogImages is separate from proposal/default acceptance.

PrintWindow is synchronous and sends rendering messages to the owner; it runs only on the existing single MTA task. The1500ms budget is cooperative and cannot interrupt a stuck native renderer. There is no callback join, replacement worker, desktop/screen-copy fallback, new input/expand/selection/default rule, document API open/save/sync/close or cleanup. Blank/magenta/clipped/unsupported rendering remains possible and must be inspected in returned evidence. An image or hidden2389 catalog cannot replace visible selected/current native All. DefaultValueVerified remains false.

The original one-run .36 handoff is now complete byabfbd8f7 for native image/geometry/readable rendering/current-sample delivery. No menu/popup/Open action is requested. Preserve partial TXT and analyze before retry. This is a new visual-artifact handoff after passed .35 file-identity delivery, not an unchanged repeat. Visible workset proposal/default loading, hidden-extension recovery, AllEditable/post-open IsModified cause/full geometry and complete v1.4 acceptance remain open.

Ignored evidence: artifacts/diagnostic36-build.log, diagnostic36-clean.log, diagnostic36-focused.log, validate-diagnostic36.py, diagnostic36-cli-smoke.py and validation, diagnostic36-export-check/ synthetic fixture/check log/PNG; artifacts/diagnostic36-handoff/ contains final ZIP/sidecar/build/package/source/publication checks. No native field result is synthesized.
