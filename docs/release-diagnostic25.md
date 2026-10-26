# Diagnostic .25 publication and verification

Date: 26 October 2026. Owner-approved dimension fallback, requirements v1.4. At publication this was the first bounded native failure-resolution test with native behavior pending. Field cee8e7fa now verifies the automatic DeleteElements fallback in the unsaved detached document; no repeat is required. See [native review](field-test-2026-10-26-dimension28.md).

- Executable/source commit: `4932c29cd3a95fcf03f5d897ced5822af4ce6baa`.
- BuildId: `0.1.0+4932c29cd3a9.4932c29cd3a95fcf03f5d897ced5822af4ce6baa`.
- Prerelease: [v0.1.0-diagnostic.25](https://github.com/levtmn/revit-batch-script/releases/tag/v0.1.0-diagnostic.25).
- ZIP: `RevitBatch-0.1.0-diagnostic-4932c29cd3a9.zip`, **33,868,917 bytes**.
- SHA-256: `31CCF16A6BDB421C326CE3E82690158794B19708E26900BF7BF5D23A42F588EF`.
- Sidecar: `RevitBatch-0.1.0-diagnostic-4932c29cd3a9.zip.sha256`.

## Scope

[Probe-Dimension](dimension-resolution.md), `--probe-dimension`, menu 24. Fixed Test_ALL_R25, one owned new exact-build process, detach/all-open/no-Audit, no Save/SaveAs/synchronization. A frozen strict `dimension-rule.json` authorizes only DimensionReferencesInvalid: prefer available/permitted DetachElements, otherwise explicit unavailable preferred plus available/permitted DeleteElements. The owner approved deleting the dimension on 26 October; [v1.4 decision](../Пересмотр%20решений%20v1.4.txt) and requirements record that approval.

Owned main-document commit/Open scope, no previous native attempts, flushed observation/intent and one own attempt per GUID/failing-ID set gate SetCurrentResolutionType/ResolveFailure/ProceedWithCommit. Review binds rule/manifest/claim/PID/start/exact version and one Open pair; accepted result alone cannot pass if a deleted failing ID remains after opening. Classified linked skips are distinct from unknown scopes. Old inspection and list TaskDialog scope are preserved. Coordination/links remain manual in this probe. The source-only .24 partial-summary correction also ships here.

## Local validation

Clean managed checkout, SDK 8.0.426, **290/290 groups**; Core/Launcher/tests and exact private RevitAPI/RevitAPIUI 25.1.0.44 add-in compilation have **zero warnings/errors**. Nine added dimension groups cover policy/permissions, parser/snapshot, own/foreign/gap/post-queue/rollback/native-attempt context, flushed intent/exception/repeat, failed logging, manifest leakage, independent positive/TXT and hostile evidence/post-open/linked cases. Synthetic delegates and evidence are not Revit.

Self-contained win-x64 publish. ZIP CRC, **259 inventory hashes / 260 files / 26 CRLF CMD** pass. Core copies agree; own-module/exact reference hashes match; data rule, wrapper, guides/settings match committed sources. No Autodesk DLL, RVT, DOCX, manifests, test/synthetic helpers or private field report is shipped. The preservation guide comes from the committed clean checkout; four unrelated user files remain unchanged in the primary checkout and excluded from commits.

Seven Linux CLI checks: dimension flag/menu 24, inspection flag/menu 23, old rules/options/local routes. Each stops at its Windows guard before input/REST/process/manifest, emits one TXT and expected failure status. These are guard checks, not native Windows/CMD/UI integration.

Evidence retained locally under `artifacts/diagnostic25-handoff/`, `artifacts/diagnostic25-build.log`, `artifacts/validate-diagnostic25.py`, `artifacts/diagnostic25-cli-smoke/` and `artifacts/diagnostic25-source-validation.json`. Managed build worktree is archived after copying package/build/CLI evidence into the primary workspace. An earlier preflight package built before final guide corrections is retained privately under `artifacts/diagnostic25-preflight-2ab189e/`; only the final `4932c29cd3a9` ZIP is published.

## Publication

Published GitHub prerelease assets report exactly the validated local ZIP/sidecar sizes and SHA-256 digests. The published lightweight tag resolves to the executable/source commit above, the release targets that same commit and its notes match the reviewed local body. Publication checks are retained in `artifacts/diagnostic25-handoff/publication-validation.json`. Subsequent documentation commits do not alter this source tag or executable package.

## Original owner handoff and remaining boundaries

Use only [ПРОВЕРКА автоисправления размеров.txt](../ПРОВЕРКА%20автоисправления%20размеров.txt): new extraction/install, one fixed command, root Enter/confirmation 1, manual ignore for links, OK only if the coordination warning remains, one TXT. Leave a manual dimension/unknown window and export partial evidence; no retries, saving, reopening or geometry inspection. Native review must corroborate the accepted scoped action, absence of manual DeleteDimensions, bound full journal and post-open element state. The selected native automatic fallback now passes by cee8e7fa. The original one-install/run/TXT handoff is complete and must not be repeated. Available-preferred DetachElements, batch integration of this handler, coordination automation, persistence and full acceptance remain open. This field review changes documentation only; published executable/tag/assets and build-test results are unchanged. No old successful fixture run or .24 identifier capture is requested.
