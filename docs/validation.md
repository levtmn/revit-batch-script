# Diagnostic pilot validation

Local checks on Linux, 16 October 2026:

- 13 independent test groups pass: RSN validation/naming, manifest validation, durable event recovery, corrupted/truncated JSONL, fallback logging, missing-result export, token exclusion, malformed schema/plan, UTF-8 and large UTF-16 journal tails, atomic result publication, REST response classification and allowed-host checks. HTTP tests use loopback synthetic responses only.
- Launcher and x64/net8.0-windows add-in compile with zero warnings/errors against the owner's 25.1.0.44 references. Add-in calls were not run in Revit.
- CLI environment collection and report export smoke-tested with an empty server host list on Linux. It correctly reports absence of Revit readiness; this is not a target-machine check.
- A self-contained win-x64 preflight ZIP was built, its package inventory hashes checked, CMD CRLF verified, and Autodesk binaries confirmed absent. The final release is built from the committed source and carries its own BuildId/hashes.

Pending: Windows console/installation/bootstrap behaviour, actual Revit/Server access, model opening/saving, warnings, default workset semantics and closed-workset element preservation. П01–П19 are not executed. Owner-run Diagnose and probe TXT are the next evidence required.

GitHub refused creation of `.github/workflows/ci.yml` because the available PAT lacks `workflow` scope. The unpushed change was revised to keep `docs/ci-example.yml` inactive. Windows CI has not run; no permission boundary was bypassed.
