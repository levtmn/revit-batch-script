# Diagnostic pilot validation

Local checks on Linux, 16 October 2026:

- 18 independent test groups pass: previous RSN/manifest/event/REST checks, plus rejected-folder retry and evidence, Windows-1251 journal export with exact Base64 recovery, Unicode BOMs and damaged Unicode, UTF-8 multibyte tail boundaries, environment-only/prelaunch outcome reporting and matching/foreign/missing relocation targets. HTTP tests use loopback synthetic responses only.
- Launcher and x64/net8.0-windows add-in compile with zero warnings/errors against the owner's 25.1.0.44 references. Add-in calls were not run in Revit.
- CLI environment collection and report export smoke-tested with an empty server host list on Linux. Environment-only reports now state that no model was requested; they do not incorrectly demand add-in readiness.
- A self-contained win-x64 preflight ZIP was built, its package inventory hashes checked, CMD CRLF verified, and Autodesk binaries confirmed absent. The final release is built from the committed source and carries its own BuildId/hashes.

Returned field evidence confirms two environment-only checks and one successful local-copy probe on the original f476b1db42e3 build. Target build/API hashes, LAN REST, bootstrap, ExternalEvent, CreateNewLocal, opening with both user worksets closed and Save are demonstrated. A fourth logged run failed before Revit launch at output-folder validation. See `field-test-2026-10-16.md`.

Pending: Windows runtime validation of the corrected package, detach, Audit, all worksets, warning identifiers/actions, default workset semantics, closed-workset element preservation, sequential/parallel operations and unattended readiness. П01–П19 are not executed. Unit tests and successful compilation do not establish these outcomes.

GitHub refused creation of `.github/workflows/ci.yml` because the available PAT lacks `workflow` scope. The unpushed change was revised to keep `docs/ci-example.yml` inactive. Windows CI has not run; no permission boundary was bypassed.
