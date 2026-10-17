# Diagnostic pilot validation

Local checks on Linux, 16 October 2026:

- 22 independent test groups pass: previous RSN/manifest/event/REST/journal/export checks, plus output-folder persistence across launches, Enter reuse, accepted-history migration, corrupted preferences recovery, deleted-folder revalidation, rejected-value exclusion and non-fatal preference-write failure. HTTP tests use loopback synthetic responses only.
- Launcher and x64/net8.0-windows add-in compile with zero warnings/errors against the owner's 25.1.0.44 references. Local build/unit checks run on Linux; Revit runtime evidence comes separately from owner-returned field archives.
- CLI environment collection and report export smoke-tested with an empty server host list on Linux. Environment-only reports now state that no model was requested; they do not incorrectly demand add-in readiness.
- A self-contained win-x64 preflight ZIP was built, its package inventory hashes checked, CMD CRLF verified, and Autodesk binaries confirmed absent. The final release is built from the committed source and carries its own BuildId/hashes.

First-round evidence confirms one successful local-copy probe on f476b1db42e3 and a separate prelaunch folder rejection. Second-round build 415b88ee4d97 confirms two all-open detached central saves with Audit off/on and an audited closed-workset local save. The corrected journal bytes/hash/Windows-1251 export works on the target. Both detached results retain Talan as workset owner; this is a known incomplete requirement, not full acceptance. See both field review files.

Third-round field archives, 17 October 2026, confirm build 03ef85eec652: a detached closed-workset save clears both owners via RelinquishOwnership, and an audited all-open local copy saves correctly. Both folder-history migration and preferences reuse accept Enter on the workstation. Recovered journal hashes, module/API hashes, event sequences and PID/build identities were checked. An unsigned-add-in trust dialog precedes the long first bootstrap; unattended readiness is not proven. No executable changes or repeated unit/build checks were needed for this evidence-only review.

Manual-reopen archive revit_reopen4.zip confirms a fresh local is created/opened from the round-three detached central; BasicFileInfo identifies the saved result as File-Based Central. A screenshot shows empty owners and both sets closed. The same session changes MakeEditable/MakeNoneditable and never opens the worksets, so this is partial reopen evidence, not an untouched persisted-ownership/defaults or geometry check. No RVT is included. Closing returns No Save Project and Keep Ownership as instructed. See `field-test-2026-10-17-reopen4.md`; only documentation/protocol is changed.

Fifth archives confirm another guarded closed-workset release (199 ms), actual independent central metadata, all 13 RVT/backup stream matches, package/API identity and contiguous evidence. The full journal extends the TXT's verified raw prefix and records manual PartitionsLoad/OK followed by successful 3D creation/activation in the Probe session; there is no document reopen or visual/count comparison. A separate attempt is cancelled at confirmation before launch. Seven successful Probes are now evidenced; see `field-test-2026-10-17-round5.md`. No executable fix or unit/build rerun is indicated.

Pending: controlled persisted ownership/default worksets after direct reopening, element preservation per workset, all-open detached ownership release on the new code, warning identifiers/actions, sequential/parallel operations and unattended readiness. П01–П19 are not executed. Unit tests and compilation do not establish these outcomes.

GitHub refused creation of `.github/workflows/ci.yml` because the available PAT lacks `workflow` scope. The unpushed change was revised to keep `docs/ci-example.yml` inactive. Windows CI has not run; no permission boundary was bypassed.
