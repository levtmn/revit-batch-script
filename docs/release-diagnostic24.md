# Diagnostic .24 message-inspection handoff (23 October 2026)

Native follow-up [e51885ce](field-test-2026-10-26-dimension27.md): detach/no-save opening, catalog and two failure observations now verified; full observation stays partial due to unclassified skips. A source-only summary correction is tested at 281/281, without changing this release/ZIP or enabling a new action. No repeated run for these IDs is requested; automatic deletion policy awaits the owner. Publication-time pending statements below are historical.

Fixture follow-up, 26 October: the [BIM-manager mapping](warning-fixtures-2026-10-26.md) supplies the missing paths. Next inspect Test_ALL by explicitly pasting its RSN into the existing .24 command; the former control-Enter recipe is superseded. Install only if .24 is not already installed, and return one TXT before the separate AR run. No binary/ZIP changes. The publication-time fixture statements below are historical.

Scope: [message-inspection.md](message-inspection.md). Native .23/15575a5e passed; .24 is the next bounded metadata-capture increment. It adds no automatic failure resolution. Native .24 and full acceptance remain pending; requirements stay ТЗ v1.3.

- Executable/source commit: **2f532445ce39703fa36eeb06776c702f6b25793e**.
- BuildId: **0.1.0+2f532445ce39.2f532445ce39703fa36eeb06776c702f6b25793e**.
- ZIP: **RevitBatch-0.1.0-diagnostic-2f532445ce39.zip**, **33,820,288 bytes**.
- SHA-256: **C8D9CD3AADA8D98E68DB9C8C633791FA98594E1EE0C73347DEB409DEF2B9F522**.
- [Published prerelease](https://github.com/levtmn/revit-batch-script/releases/tag/v0.1.0-diagnostic.24) and [ZIP download](https://github.com/levtmn/revit-batch-script/releases/download/v0.1.0-diagnostic.24/RevitBatch-0.1.0-diagnostic-2f532445ce39.zip).

## Validation and delivery

A clean managed checkout at the source commit used SDK **8.0.426**. All **280/280 independent groups** passed; the add-in compiled against exact private API **25.1.0.44** with zero warnings/errors, and the self-contained win-x64 publish completed. Eight new groups cover observation scope, catalog-versus-observed classification, export and negative save/auto/error/identity/binding/late/permission/incomplete cases. Synthetic records do not establish Autodesk callback delivery.

ZIP CRC, all **254 inventory entries**, **255 files**, **25 CRLF CMDs**, source guide/settings/rules bytes, module/reference hashes and identical root/add-in Core pass. No Autodesk API, RVT, DOCX, test helper or runtime session manifest is included. The canonical committed preservation guide is packaged; the four unrelated primary user files remain untouched and excluded from changes.

Five CLI checks use the clean framework build on Linux: direct --inspect-messages and UTF-16LE menu 23 stop at the explicit Windows guard with launcherStarting/launcherFailed and one TXT each. Existing rules/options/local routes retain their four preparation-guard events and one TXT each. No input, REST, child process, PID or manifest is created. These are route/guard checks, not Windows CMD or native Revit proof.

Both uploaded asset sizes and GitHub SHA-256 digests match local ZIP/sidecar bytes; release body and source target were verified before publishing. The published prerelease retains those asset digests, and its lightweight source tag resolves to the exact executable commit. The temporary managed build worktree is archived after copying framework smoke inputs and preserving package/build/CLI evidence in primary ignored artifacts.

## Owner handoff and open boundaries

Install the new add-in once with Revit 2025 closed; run Inspect-Messages.cmd once. Enter selects control Test_S2_R25; an agreed other RSN may be pasted instead. Enter reuses a suitable remembered root; confirmation 1 launches. No file-list or 1/1/1 options. Missing links require manual ignore; other/unknown messages follow ПРОВЕРКА сообщений.txt. Return one TXT, including partial evidence after an error without retry. The document remains open without saving.

The control tests the new detach/no-save/catalog pipeline. Zero native failure messages cannot verify either new rule. Real dimension/coordination fixture paths were requested but have not been received. No new automatic rule, native scope/permission/metadata success, failure resolution, timeout/cancellation, foreign/post-queue behavior or full П13/П14 is accepted. Previously passed .23 and earlier recipes are not repeated.

Ignored evidence: artifacts/diagnostic24-build.log, diagnostic24-focused.log, diagnostic24-regression.log, diagnostic24-api-build.log, validate-diagnostic24.py, diagnostic24-cli-smoke.py and its validation/logs; diagnostic24-handoff contains ZIP/sidecar, inventory/build metadata, package validation and draft/published server-asset records. Raw field diagnostics and private DLLs remain outside Git/releases.
