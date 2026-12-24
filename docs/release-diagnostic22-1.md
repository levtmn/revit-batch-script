# Data-only diagnostic .22.1 restoration package (23 October 2026)

Native update, d911dad0: the bounded restoration recipe passes on unchanged .22 binaries. Both sessions load the new rule hash/ID, Test_S2 receives one accepted action and native API result 1002 without manual waiting, and both locals save. All 81 events and 802,302 full journal bytes/hashes agree. See [the field review](field-test-2026-10-23-rule-restoration25.md). No executable fix/rebuild/reinstall/repeat is indicated; the original handoff below is complete. Same-file operator editing, simultaneous automatic sibling handling and full П13/П14 remain open.

This is the prepared next gate after native .22/d5ca7801, not an application rebuild. See [the handoff design](rule-restoration-handoff.md) and handoffs/rule-restoration/ПРОВЕРКА возврата правила.txt. Native restoration now passes by d911dad0; a separate CMD transcript/post-exit status and full П13/П14 remain unverified. Requirements stay ТЗ v1.3.

- Data/packager source commit: **d14ccb4047cb40803ac6e3bada23169a83c257fd**.
- Executable commit stays **c7f9b6b1c2f5d05b2222765ffca180d302ff93b5**.
- Application BuildId stays **0.1.0+c7f9b6b1c2f5.c7f9b6b1c2f5d05b2222765ffca180d302ff93b5**.
- ZIP: **RevitBatch-0.1.0-diagnostic.22.1-restoration.zip**, **33,778,432 bytes**.
- SHA-256: **F3A771FA9841AAE4B5525BF0AA7C98AE08047CBAC5C19FA2B200E454F30B9DBF**.
- Release: https://github.com/levtmn/revit-batch-script/releases/tag/v0.1.0-diagnostic.22.1.

The package takes the verified .22 archive (SHA-256 1A42C79ABC963C6B24A6868944D0AF15F2C678E298DDBDAC03C6FBFA32F26850) and changes only root dialog-rules.json plus the regenerated package-sha256.json. Four entries are added: Run-Rule-Restoration.cmd, examples/Revit_Batch_rule-restoration.txt, ПРОВЕРКА возврата правила.txt and handoff-info.json. All **248 other original files** are byte-identical, including every Launcher/Core/add-in/runtime/build-info/settings/bootstrap/previous guide. No installation is required on the previously tested .22 profile. The distinct package version is recorded separately from the unchanged application BuildId.

Validation:

- ZIP CRC, all **253 inventory entries / 254 files**, all own-module hashes, identical root/add-in Core, **24 CRLF CMD** files, exact committed payload and exclusion of Autodesk API/RVT/DOCX/validation helpers pass. Every original file was independently compared, allowing only the two declared replacements. All four unrelated primary preservation-guide/DOCX files remain byte-identical and excluded.
- Repackaging the same committed source in a fresh directory produces an identical full ZIP. The packager rejects a wrong base before creating output and uses exclusive archive creation.
- An ignored helper referencing the exact released .22 Core DLL parses the new JSON/list, validates two local/no-Audit/closed one-model groups and both ordinary batch-rules manifest bindings. The old empty rule remains manual. The restored dispatcher writes intent with the new rule ID/hash/code before a synthetic delegate accepts 1002, then records its accepted result. Native API is not invoked. The helper compiles without warnings/errors; Core/Launcher/add-in are not compiled or published.
- New rules SHA-256: B508AB13421B2C36A1549F6F639C84320A17506B581D0F7936EE8E46F5034E41. List SHA-256: E6EB76060DDE93F5B377A56ECE8B61B00731FEAF16F1A163BDB4D07058EF2BD4. Rule ID: ignore-unresolved-links-restored-d5ca7801. The source data identifies the retained prior manual report and the confirmed TaskDialog_Unresolved_References / 1002 pair.
- Existing .22 259/259 groups and exact API compilation are prior validation, not a new .22.1 test run. No new Windows/native claim is inferred from the data/helper/package checks. The unchanged exporter does not contain a dedicated handoff-info section; ordinary new input/rules snapshots carry the required distinguishing bytes/hash/ID in TXT.

Original owner handoff (completed by d911dad0; do not repeat): extract into a **new folder** on the same profile with installed .22. Run **Run-Rule-Restoration.cmd once**, with no file prompt; choose **1/1/1**, an existing output root (Enter for the remembered suitable C:\revittest), then confirmation **1**. Do not run the old removal command or wait for its peer-confirmed manual-answer notice. Expect automatic missing-link handling for Test_S2 and both local saves in two Revit processes. On a remaining/unexpected dialog or failure, Ctrl+C and one partial TXT without retry. No manual JSON editing, reinstall, geometry/reopen/minimization/ten-minute steps. Documents/processes remain open.

The completed native review requires the unchanged .22 build/modules, new bound rule/list/ID, two distinct claims/PIDs/full journals, no removal marker, one accepted Test_S2 action pair during its owned Open, native API event result 1002 with no manual wait/answer, both saved/unmodified/writable/correct-central/closed-free-workset locals and final liveness. The default saved-result checker alone is insufficient to certify restoration. No operator editing/same-source-file full cycle, simultaneous automatic sibling handling or other warning/foreign/post-queue acceptance is claimed.

Ignored evidence: artifacts/diagnostic22-1-package.json; artifacts/diagnostic22-1-handoff/package-validation.json; artifacts/restoration22-1-validation/helper-build.log, data-check.json and reproduction/; publication metadata under the same validation directory. Runtime/private DLLs and raw diagnostics remain uncommitted.
