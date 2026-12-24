# Data-only restoration handoff (.22.1)

Native update, d911dad0: the bounded restoration recipe passes on unchanged .22 binaries. Both sessions load the new rule hash/ID, Test_S2 receives one accepted action and native API result 1002 without manual waiting, and both locals save. All 81 events and 802,302 full journal bytes/hashes agree. See [the field review](field-test-2026-10-23-rule-restoration25.md). No executable fix/rebuild/reinstall/repeat is indicated; the original handoff below is complete. Same-file operator editing, simultaneous automatic sibling handling and full П13/П14 remain open.

The native .22/d5ca7801 review passed the missing-rule/manual-wait/active-peer branch. The next bounded gate adds the confirmed missing-link rule back to job data while preserving every application binary from .22. Requirements remain ТЗ v1.3; the selected native restoration now passes by d911dad0. This handoff is not a new engine, a repeated .21 baseline, or full П13/П14 acceptance.

The published artifact and exact validation are recorded in [release-diagnostic22-1.md](release-diagnostic22-1.md).

## Reused application and changed data

Run-Rule-Restoration.cmd is a two-line wrapper around the existing Start.cmd --batch-rules route, supplying examples/Revit_Batch_rule-restoration.txt as the list argument. There is no new CLI flag/menu item/manifest operation/API call. This route consumes the supplied file without a file prompt. It still asks the existing mode/Audit/workset choices, output root and final confirmation. The owner chooses **1/1/1**, the remembered existing root and confirmation **1**. Sessions are Test_S2_R25 and Test_S1_R25, one model each. Normal ready-based staggering applies; the .22 removal wait/notice is not used.

The UTF-8 rules payload changes only data: one enabled TaskDialog_Unresolved_References / overrideResult / 1002 entry, derived from the native ID and manual answer in report d5ca7801365a4341a0dc521da1da0e9b. Its distinct id is **ignore-unresolved-links-restored-d5ca7801**; its description names that full run. This permits independent discrimination from the .21 original file and the .22 empty snapshot. All existing owned/in-flight typed-dialog, durable-intent, frozen-snapshot and accepted-result checks remain in the unchanged engine. Other messages remain manual.

The prior experiment removed the rule from a private job copy, preserving the original configured file. This handoff adds the rule to a new package's data file. It does not edit the previous frozen evidence, replay its removal marker, demonstrate operator JSON editing, or establish a remove/edit/re-add cycle at the identical source path. Those distinctions remain explicit for full П14. The shipped Russian guide explains that JSON is already prepared and that a successful queue alone is insufficient evidence.

New source files are confined to handoffs/rule-restoration/: the wrapper, JSON, two-group list and ПРОВЕРКА возврата правила.txt. The ordinary deploy/dialog-rules.json and previous field fixtures are preserved.

## Reproducible package

scripts/package_rule_restoration.py takes the pinned .22 ZIP and committed handoff payload files (git show of --source-ref). It verifies the base archive SHA-256, CRC, complete inventory and exact application build before packaging. No dotnet build/publish, API reference access or add-in installation is called. Only root dialog-rules.json is replaced; four entries are added (wrapper, list, guide and handoff-info.json). Existing application/runtime/add-in/build-info/settings/bootstrap/previous-guide bytes are preserved. The complete package inventory is regenerated.

- Base executable commit: c7f9b6b1c2f5d05b2222765ffca180d302ff93b5.
- Application BuildId remains **0.1.0+c7f9b6b1c2f5.c7f9b6b1c2f5d05b2222765ffca180d302ff93b5**.
- Base ZIP SHA-256: 1A42C79ABC963C6B24A6868944D0AF15F2C678E298DDBDAC03C6FBFA32F26850.
- New rules SHA-256: **B508AB13421B2C36A1549F6F639C84320A17506B581D0F7936EE8E46F5034E41**.
- New list SHA-256: **E6EB76060DDE93F5B377A56ECE8B61B00731FEAF16F1A163BDB4D07058EF2BD4**.
- Prior empty job rules SHA-256: 529A8C9941652F7D11C282A9816067F48208D7C7E2709546A6C1E7363550D10B.

handoff-info.json identifies the data package version, committed source, unchanged application build, base archive, prior removal run, original/empty/restored rule hashes and payload hashes. It states applicationRebuilt=false and nativeRestorationVerified=false. The unchanged exporter does not add a dedicated section for this metadata; the returned TXT already captures the new exact rule/list bytes, hash and rule ID through ordinary preparation and session evidence. Final review compares these to this handoff and the retained d5ca7801 evidence.

Reproduction, after committing the payload:

```sh
python3 scripts/package_rule_restoration.py \
  --base artifacts/diagnostic22-handoff/RevitBatch-0.1.0-diagnostic-c7f9b6b1c2f5.zip \
  --source-ref <handoff-source-commit> --output <fresh-output-directory>
```

The ZIP has a flat application root, matching previous releases, and exclusive output creation. It is complete; the owner extracts into a new folder, not over the existing .22 folder. The previously installed .22 add-in matches byte for byte and needs no reinstall. The unchanged BuildId in TXT is expected, not evidence that the wrong data package ran. The new rule/list hash and ID distinguish it.

## Validation and native boundary

Local data validation uses an ignored helper referencing the exact released .22 Core DLL, without project references or rebuilding Core/Launcher/add-in. It parses the new rule/list, validates two one-model groups and the local/no-Audit/closed plan, binds the new snapshot to both ordinary batch-rules manifests, checks that the prior empty data causes no response, and invokes the restored dispatcher with a synthetic delegate. The delegate verifies persisted intent/new hash/ID/code before returning accepted=true; the result pair is then checked. This is not a native OverrideResult call or new integration acceptance.

Package review independently compares every original file: only dialog-rules.json and package-sha256.json may differ. All executable/runtime/installed-module/build-info/settings/bootstrap bytes must equal .22; inventory, all CMD CRLF bytes, new source payload, no private API/RVT/DOCX/helpers and archive reproduction are checked. Wrong-base rejection is required. The existing 259-group suite and exact API compile remain the earlier .22 validation, not a freshly run test count for .22.1. Windows CMD dispatch and native Revit execution are not claimed from Linux checks.

## Original owner run and independent review (completed by d911dad0; do not repeat)

Use ПРОВЕРКА возврата правила.txt from the new ZIP. On the same workstation/profile with installed .22, run Run-Rule-Restoration.cmd once. There is no file selection prompt; answer 1/1/1, select the existing output root and confirm 1 after checking the two groups and one enabled rule. The owner waits for completion, without holding a missing-link dialog for the old peer notice. If a dialog remains/unexpected message/failure occurs, Ctrl+C preserves running children and a partial TXT is returned without retry. Ordinary export remains available. No expert model/3D comparison or manual JSON editing is requested.

Review must require the unchanged .22 build/module hashes; new rule/list bytes and ID bound across preparation/plans/manifests; two distinct owned PIDs/journals/claims; no RuleRemovalSource; exactly one accepted request/result pair for Test_S2 during its owned Open; the full journal's native TaskDialog API event result 1002; no manual TaskDialogResult/awaitingUser; and both local saved/open/unmodified/writable results with correct centrals, closed/ownerless/noneditable user sets and final liveness. Missing automatic evidence remains incomplete even if the ordinary checker reports saved results. One returned TXT is sufficient for the next audit.

Other rule families, simultaneous automatic sibling dialogs, native failure/override rejection, foreign/post-queue dialogs, manual add-rule usability and full П13/П14/other acceptance gates remain open. No source synchronization, process close/kill/restart or foreign-window control is added.
