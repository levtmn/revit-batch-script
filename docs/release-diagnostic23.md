# Diagnostic .23 two-callback handoff (23 October 2026)

Scope: [parallel-rule-probe.md](parallel-rule-probe.md). Prior .22.1/d911dad0 restoration passed on unchanged .22 binaries. This new increment adds only the bound two-pending-callback diagnostic; native .23 and full П13/П14 remain pending. Requirements stay ТЗ v1.3.

- Executable/source commit: **1aefd1c65ff94be819287c7804b2c4390b03f974**.
- BuildId: **0.1.0+1aefd1c65ff9.1aefd1c65ff94be819287c7804b2c4390b03f974**.
- ZIP: **RevitBatch-0.1.0-diagnostic-1aefd1c65ff9.zip**, **33,796,534 bytes**.
- SHA-256: **FD18F571A69E8A8574B7B4DA91EE691327A23EE8F29BFB45773363EAD2242FA9**.
- Release: https://github.com/levtmn/revit-batch-script/releases/tag/v0.1.0-diagnostic.23.

A clean managed checkout at that commit, SDK 8.0.426, passes **272/272 independent groups**, exact private API **25.1.0.44** compilation with zero warnings/errors, and self-contained Windows x64 publishing. The thirteen new groups cover flags/fixed sources/options/rule/marker/manifest binding, one-arrival refusal, successful joint proof/export, live incomplete append versus strict final reading, eleven invalid callback/release cases, ten incomplete/rejected/borrowed/late proof cases, actual own-process wait, monotonic timeout, unknown/unflagged/foreign/save/post-queue exclusion, changed release/parent bytes, primary-log failures, frozen preparation/commit and two real managed synthetic child processes. Synthetic dispatch delegates and journals are explicitly test-only; no native Revit call is made by these tests.

ZIP CRC and all **252 inventory entries / 253 files**, module/private-reference hashes, identical root/add-in Core, **24 CRLF CMD** files, exact committed fixture/settings/rules/guides and canonical committed preservation guide pass. Autodesk API/RVT/DOCX/test-helper/session-manifest files are excluded. Four unrelated primary preservation-guide/DOCX hashes remain unchanged and excluded from source/staging/package input. No dirty build is shipped.

Framework-dependent copies from the clean build exercise --probe-parallel-rules, menu 22 with UTF-16LE input, and prior --batch-rules/--batch/--batch-local routing on Linux. Each stops at the expected Windows guard with exit 1, one TXT and four correctly bound events, without input/REST/child PID/manifest. This verifies routing and prelaunch diagnostics, not Windows CMD/native execution.

Probe-Parallel-Rules.cmd supplies the fixed two-group file automatically: Test_S2_R25 and Test/AR/Test_S2_AR_R25. The selected local/no-Audit/closed options are fixed; no file or 1/1/1 prompt is needed. Both previously observed missing-link/1002 events are expected. Only the new ParallelRules-marked job holds these two owned typed callbacks, with a monotonic 90-second limit and 100-ms file polling on the original callback stack. No Revit document/save/close API, UI message pump, global input or background use of event args is added. Ordinary rules never wait.

The parent releases only two live bound pending arrivals after primary intent flush. Child validation binds exact canonical release bytes to both PID/start/arrival sequences and the parent intent before recording its own release and entering the existing durable-intent/OverrideResult dispatcher. Errors/timeouts stay manual. Final review requires both ordinary saves, both pending callbacks, both accepted actions and strict streams/release binding. Native review must additionally confirm two full journal API-result markers. This tests deliberately coordinated pending callbacks; it does not claim simultaneously visible modal windows or coincident API calls.

Owner handoff: **ПРОВЕРКА два автоответа.txt**. With Revit 2025 closed, install the .23 add-in once (unlike data-only .22.1, the add-in changed). Run **Probe-Parallel-Rules.cmd once**, accept an existing output root (Enter for the suitable remembered C:\revittest), confirm **1**, and wait. A window may temporarily stop accepting input while the diagnostic waits for its peer. Expect the parent's two-message release notice, two accepted auto responses and both saves. No old manual hold/release or 1/1/1 selection is requested. Remaining/unexpected messages or failure -> Ctrl+C and one partial TXT without retry. Both models/processes remain open; no JSON editing, geometry/reopen/minimization/ten-minute steps.

Passed .21/.22/.22.1 recipes are not repeated. Other warning families, repeated messages, foreign/post-queue dialogs, manual same-file rule editing, logging/override rejection, mode/content/default/path/closure/fault/load acceptance and the prior .17 slot-1 minimized observation remain open. No complete application or П13/П14 acceptance is implied.

Ignored evidence: artifacts/diagnostic23-build.log, diagnostic23-focused.log, diagnostic23-api-build.log, diagnostic23-handoff/package-validation.json and diagnostic23-cli-smoke/validation.json. The clean build worktree is archived after package/CLI artifacts are copied and validated.
