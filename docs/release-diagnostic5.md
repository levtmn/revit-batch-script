# Diagnostic .5 handoff

Release: `v0.1.0-diagnostic.5`; executable source commit `a90bb48d5cd2fdb5aa5095afc83120ee7af4b69e` (clean). BuildId: `0.1.0+a90bb48d5cd2.a90bb48d5cd2fdb5aa5095afc83120ee7af4b69e`.

ZIP: `RevitBatch-0.1.0-diagnostic-a90bb48d5cd2.zip`, 33,466,890 bytes. SHA-256: `0985B8E56C5F8BA2A9BDDA8F35C67DD56213C3BDD4DFE0F94C720BAF7A521C1C`.

Published [prerelease](https://github.com/levtmn/revit-batch-script/releases/tag/v0.1.0-diagnostic.5): draft=false, source target matches the executable commit, both ZIP/checksum assets uploaded. GitHub's asset digest and size match the local ZIP. No post-publication binary changes were made.

The clean-source packaging run passed 31/31 independent groups and built Launcher/add-in with zero warnings/errors using SDK 8.0.426 and the owner's private Revit API 25.1.0.44 references. Verified all 206 inventory entries plus the inventory file (207 ZIP entries total), module hashes, identical package/add-in build-info, CRC, all eight CMD files' CRLF, the new command/two Russian guide files, dirty=false, and absence of Autodesk API binaries. API input hashes remain those recorded in build-info. Windows/Revit execution of the new inspector is pending, not inferred from these checks.

New command: `Verify-Detached.cmd`; novice handoff: `ПРОВЕРКА сохранности.txt`. It proposes the latest successful detached Probe through own history or accepts its directory, then compares exact user-workset state/counts/UniqueIds against the source without saving/synchronizing. Full inventories and before/after RVT hash enter the returned TXT. Current source edits can cause legitimate mismatches; geometry/parameter equality and stored UI workset defaults are outside the result. See `detached-verification.md` for lifecycle/provenance and field limits.

Previous .4 field results remain valid history. This release needs a per-user add-in update at the stable path, with Revit closed. No workstation/server repair, warning automation, queues or parallel groups are included. .5 is a diagnostic candidate, not production acceptance or a new ТЗ version.
