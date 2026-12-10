# Diagnostic .28: saved-result reopening passes

Run **1b723dfca9a444079f544c368bc4fbc9** completes the bounded **Verify-Saved-Failures.cmd** native gate. One new owned Revit reopens the two independent centrals saved by .27/0483b37d, reads the expected elements and released/all-open worksets, and closes both temporary background documents without saving. Selected/before/after hashes agree. No dimension/coordination warning, missing-link dialog, automatic response or manual job action occurs. This is persistence of the selected ID/type/workset facts, not complete geometry/parameters, stored default loading or full acceptance. Requirements stay **v1.4**. No executable fix/rebuild/install/repeat/additional export is indicated.

## Identity and provenance

Returned TXT `/home/jinger/RevitBatch_Diagnostic_1b723dfca9a444079f544c368bc4fbc9.txt`: **1,198,411 bytes**, SHA-256 **7D1EA14EEA1EB55240C2948A3ADDE48DA1532B89B5F9F76594103A10180A3B43**. All **37 events**, streams **13/20/4** (launcher/session-1/session-launcher), start at sequence 1 and bind schema/run/build/source/PID/index, nondecreasing UTC/elapsed and null primary-log errors. Root/manifest/target, PID/start/claim, final result and independent exported review agree; result is **savedFailuresVerified**, null output/error, and the inline review is passed=true/modelsChecked=2. Manifest token bytes are excluded and cannot be independently reconstructed from TXT.

Launcher PID **13104**, Revit PID **12448**, start **2026-10-31T21:58:04.6943447Z**, exact **25.1.0.44**, Russian, Revit username **EkaterinaII**. Environment now identifies **EMU / VERTIKAL / e.svyatkina**, X64, **34,188,017,664 physical-memory bytes**, 12 logical processors; boot records Windows **10.0.19045.6456**. Reported RevitAPI/RevitAPIUI installation hashes match the private exact-build compilation references. Three launcher module hashes and four installed add-in file hashes match the .28 package; this is returned hash evidence, not returned raw runtime DLL bytes.

Executable/source **69f3f016806877eff503ab5e0108dd95682f5697**, BuildId **0.1.0+69f3f0168068.69f3f016806877eff503ab5e0108dd95682f5697**. Returned build-info equals both package copies. ZIP **33,956,881 bytes**, SHA-256 **D4E530B8232BD438BEA2691D6952B0C950E2E701BC27BD33C794496AC180C82E**; CRC/all **267 inventory entries / 268 files** agree. No new build is needed.

The frozen target names original run **0483b37d5afc421ebf9facb0b380028e**, pinned .27 BuildId, same Revit username and completion time. All **12 redactedBase64** provenance files decode with matching redactedSha256 and compare as JSON/events to the independently reviewed original .27 TXT (SHA-256 **F67A7623A15C661FA5BD42CDEAD7C5AB6DD2799D0D319306D9119B09E483BDCF**). Their original-file hashes remain distinct from the redacted/reformatted content hashes; original unredacted manifest/token bytes are not supplied. Expected deletion/link IDs come from the .27 after-save postconditions, rather than newly invented expectations.

Original results stay at **C:\revittest\Revit_Batch_2026.11.01.02.02.52**. New diagnostic root is **C:\revittest\Revit_Batch_2026.11.01.02.58.04**; local **1 November +05:00** correctly corresponds to **31 October UTC**. Enter reuses remembered **C:\revittest** (empty raw input/usedPreviousPath=true). Parent confirmed/process-start/identity/result agree; the exact input digit is not separately recorded.

The ordinary environment collector makes **three anonymous/direct HTTP-200 serverProperties requests**, through revit, revit.vertikal.local and 192.168.0.99 (27/4/3 ms). DNS resolves all three to **192.168.0.99**, RSN.ini contains revit. There is no source-model REST enumeration/recheck and no source RSN main-document open. The design sentence claiming no REST at all has been corrected: environment metadata requests remain, and Revit itself loads linked RSN documents.

## Reopening and persistence

One Accepted ExternalEvent executes with an initially empty process. The primary options explicitly record all worksets, Audit=false, no save/sync/automatic responses and storedUiDefaultTested=false. The manifest's diagnostic `mode=detach` describes its inherited contract category; both actual native opens explicitly use **DoNotDetach** and snapshots are **IsDetached=false**.

| Saved result | Open / Close(false) | Persisted facts |
| --- | --- | --- |
| Test_ALL_R25_отсоединено.rvt | 6,222 / 278 ms; events 7–11 | Dimension **2557354** absent. Link **2557099** present as **RevitLinkInstance**. |
| Test_S2_R25_отсоединено.rvt | 5,684 / 246 ms; events 14–18 | Link **2557099** present as **RevitLinkInstance**; no dimension-deletion expectation for this model. |

Both link observations return UniqueId **63b831df-3a49-4665-bbd5-05f45e2c1604-002704ab**. This ID is scoped to each document; equal values across these fixtures do not prove cross-document identity. Historical .27 link UniqueIds were not captured, so continuity is established by the expected numeric ID/type, not an original UniqueId comparison.

Both documents are workshared, not detached, unmodified and writable; each central/path is its own independent local result. Both retain exactly user-worksets **0 / «Рабочий набор 1»** and **183 / «Общие уровни и сетки»**, open/ownerless/noneditable. The known dimension/coordination warning subset is empty; no claim is made that every unrelated warning was queried.

Each RVT is **51,924,992 bytes**. Selected target, savedFileBefore and savedFileAfter all report the same hash for its own file:

- Test_ALL: **7355DCFFC9E534BAB114E4C9CAE7951743775DAAE128EA5232256B78C9A6CF31**
- Test_S2: **5D752A46D355CA50FC995152089B2A3F673FE3FB4BDC7506583F526F9AD94D46**

These distinct hashes also show that equal file sizes do not mean identical contents. This proves reported byte stability during this verification; .27 did not record original RVT hashes, so unchanged bytes since the original save cannot be asserted. Raw RVT bytes are not returned for an independent local rehash.

All **four API pairs** (two OpenDocumentFile, two CloseWithoutSaving), per-file before/snapshot/after order, model/source/output binding and sequential boundaries agree. Final **documentsAfter=0**, and full journal records two CloseDocumentFile/closed SLOG sessions. The Revit application itself remains alive at export (PID12448, observed working set **1,230,815,232 bytes**); it is not supposed to close automatically. No post-exit status or wrapper ExitCode sidecar is present.

## Independent native journal and environment findings

Own **journal.0112.txt**, full **473,324 bytes**, offset0, SHA-256 **4E12EC3C94BDBE31506E50C81CF73225F837844429BC9568CB7CA58664827BAE**. Raw Base64 hash/length/path agree with the report. Both source-specific SLOG sessions begin inside their own Open API intervals and end inside their own Close(false) intervals. BasicFileInfo identifies file-based centrals. Each main opening loads **RSN://revit/Test/AR/Test_S1_AR_R25.rvt** as a link. This is narrower than validating all missing/external links or copying a link package.

One registration/unregistration pair of each job warning/dialog handler bounds the work. No save/SaveAs, dimension deletion, automatic answer marker, TaskDialog result, warning window or UI command occurs in that job interval. Two Internal Profile/ModelBrowser startup commands appear before the job handlers; they are not manual job warning answers. Post-queue recent-model path construction is not evidence of additional job model opens.

The journal is not globally error-free: **34 API_ERROR entries** comprise **31 startup assembly-reference version conflicts**, one **Collaborate** ApplicationInitialized **MethodAccessException** before the job, and two **Views** DocumentOpened **ArgumentExceptions** («The requested dockable pane has not been created yet»), one during each opening. Native handler registration identifies Collaborate **14f73f04-900e-4e24-8d85-44c71092b6e9** and Views **32fc052f-8c85-4121-ae46-7bb1aea6b424**; none identifies RevitBatch. The .27 ViewActivated TypeLoadExceptions are not present in this background-opening journal. These findings are recorded separately from the passed persistence gate; no healthy-installation/root-cause or globally harmless-error claim is made. No add-in is disabled, updated or removed.

## Outcome and next boundary

This closes the selected native .28 saved-result ID/type/workset/hash/owned-background-closure gate. It does not repeat or broaden .27 automatic warning tests. Keep existing binaries/installations; no new run/TXT/export is needed for this completed recipe. The owner may close the now-empty Revit window.

Stored default loading without explicit OpenAllWorksets is a possible next bounded implementation/field gate. Full geometry/parameter content, closed-workset variants, preferred available DetachElements, repeated cycles within one document, foreign/gap/post-queue automatic-action rejection, concurrent failure variants and remaining acceptance boundaries stay open. Requirements remain v1.4.

Ignored reproducible audit: `artifacts/field-1b723dfc/audit.py` and `validation.json`; extracted redacted provenance, event streams and raw/native journal stay ignored. No raw customer evidence is published.
