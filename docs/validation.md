# Diagnostic pilot validation

Local checks on Linux, 16 October 2026:

- 22 independent test groups pass: previous RSN/manifest/event/REST/journal/export checks, plus output-folder persistence across launches, Enter reuse, accepted-history migration, corrupted preferences recovery, deleted-folder revalidation, rejected-value exclusion and non-fatal preference-write failure. HTTP tests use loopback synthetic responses only.
- Launcher and x64/net8.0-windows add-in compile with zero warnings/errors against the owner's 25.1.0.44 references. Add-in calls were not run in Revit.
- CLI environment collection and report export smoke-tested with an empty server host list on Linux. Environment-only reports now state that no model was requested; they do not incorrectly demand add-in readiness.
- A self-contained win-x64 preflight ZIP was built, its package inventory hashes checked, CMD CRLF verified, and Autodesk binaries confirmed absent. The final release is built from the committed source and carries its own BuildId/hashes.

First-round evidence confirms one successful local-copy probe on f476b1db42e3 and a separate prelaunch folder rejection. Second-round build 415b88ee4d97 confirms two all-open detached central saves with Audit off/on and an audited closed-workset local save. The corrected journal bytes/hash/Windows-1251 export works on the target. Both detached results retain Talan as workset owner; this is a known incomplete requirement, not full acceptance. See both field review files.

Pending: Windows runtime validation of remembered folders and the new guarded RelinquishOwnership step, detached closed worksets, all-open local copies, warning identifiers/actions, reopen semantics, closed-workset element preservation, sequential/parallel operations and unattended readiness. П01–П19 are not executed. Unit tests and compilation do not establish these outcomes.

GitHub refused creation of `.github/workflows/ci.yml` because the available PAT lacks `workflow` scope. The unpushed change was revised to keep `docs/ci-example.yml` inactive. Windows CI has not run; no permission boundary was bypassed.
