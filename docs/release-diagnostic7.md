# Diagnostic .7 handoff

Release: `v0.1.0-diagnostic.7`; executable source `7ecd6fc66a1b1ff37d134f49ccd32815dd9daafd`. BuildId: `0.1.0+7ecd6fc66a1b.7ecd6fc66a1b1ff37d134f49ccd32815dd9daafd`.

ZIP: `RevitBatch-0.1.0-diagnostic-7ecd6fc66a1b.zip`, 33,474,959 bytes. SHA-256: `9B3370A56CE39C40D97D696CC12FAA9DC6DC0BFCC32E395A0570AABB4398014D`.

The [prerelease](https://github.com/levtmn/revit-batch-script/releases/tag/v0.1.0-diagnostic.7) is published (draft=false), points to the executable source commit and contains uploaded ZIP/checksum assets. GitHub ZIP size/digest agree with the local archive. Previous releases remain unchanged.

Built from a clean managed checkout to avoid including an unrelated existing local edit in the original workspace. That edit is preserved. SDK 8.0.426, private Revit API references 25.1.0.44; 36/36 independent groups and Launcher/add-in builds pass with zero warnings/errors. Checked all 207 inventory hashes (208 ZIP entries with inventory), own-module hashes, identical root/add-in build-info, dirty=false, CRC, CMD CRLF, Windows launcher header, new Russian guide/main-instruction inclusion and absence of Autodesk binaries. The clean build checkout was queued for archive after its outputs had been copied to the original workspace's ignored artifacts directory.

Change is limited to export and handoff: separate provenance-matched original Probe metadata/events and journal enter the verification TXT, with redaction and explicit missing/foreign/partial evidence. Original models/reports are not rewritten, and original status does not replace the current comparison outcome. No native save/open/relinquish/closure sequence changes. New operator guide is `ПРОВЕРКА все наборы.txt`; scope/tests/gates are in `next-field-all-worksets.md`.

The owner should install .7, run a new Probe on the dedicated test model with choices 2/1/2 (detach, Audit off, all worksets), close that Revit without further save or manual release, run Verify-Detached against that exact new folder, and return its final combined TXT. A failed first Probe returns its own TXT and stops the sequence. Native all-open release/combined Windows export remain pending. The .6 closed-workset verification must not be repeated or mistaken for this new branch. Stored UI defaults, geometry/parameters, full queues and parallel sessions remain unverified.
