# Diagnostic .6 handoff

Release: `v0.1.0-diagnostic.6`; executable source commit `7b76a3bae2eeacc9c8d43a5bd619a405293676fc` (clean). BuildId: `0.1.0+7b76a3bae2ee.7b76a3bae2eeacc9c8d43a5bd619a405293676fc`.

ZIP: `RevitBatch-0.1.0-diagnostic-7b76a3bae2ee.zip`, 33,467,029 bytes. SHA-256: `559B2B90A1CA80CF705238B22777D01A50A151DCB132045F0254E5B791B67FE5`.

Published [prerelease](https://github.com/levtmn/revit-batch-script/releases/tag/v0.1.0-diagnostic.6): draft=false, source target matches the executable commit, both ZIP/checksum assets uploaded. GitHub's ZIP digest and size match the local archive. The .5 release/tag/binaries remain preserved.

The clean-source packaging run passed 32/32 independent groups and compiled Launcher/add-in with zero warnings/errors using SDK 8.0.426 and the owner's private API 25.1.0.44 references. Verified all 206 inventory hashes (207 ZIP entries including inventory), own-module hashes, identical package/add-in build-info, dirty=false, ZIP CRC, CMD CRLF, Windows executable header, version .6 in the packaged guide, required commands/documents and absence of Autodesk API binaries. API input hashes are in build-info. No Windows CI or native Revit inspector success is inferred.

Fix: history discovery and interactive folder retry handle semantic InvalidDataException rejections. A local-mode entry reproduced the exact field exception before the fix. Sixteen direct/relocated history scenarios now cover local, environment, cancelled, current verification startup, failed, verification-only, deleted RVT and missing-ready-username references, alone and alongside an older valid result. Strict direct Load and provenance/hash checks are retained. See `field-test-2026-10-17-diagnostic5-startup.md`.

Operator handoff: close Revit, extract the ZIP, run Install-Addin.cmd then Verify-Detached.cmd. Reuse `C:\revittest\Revit_Batch_2026.10.17.19.19.04`; creating another Probe or repeating manual model inspection is unnecessary. Return the new TXT. The failed .5 attempt never reached model opening; native verification, exact snapshots and UniqueId preservation remain pending.
