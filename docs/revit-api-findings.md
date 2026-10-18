# Revit API pilot findings

Status: seven successful owner-run model probes through 17 October 2026 UTC, plus compilation and independent regression tests. This is partial Stage 1 evidence, not П01–П19 acceptance.

The add-in references the owner's 25.1.0.44 RevitAPI.dll/RevitAPIUI.dll with CopyLocal=false. Windows desktop framework references resolve the Microsoft.VisualBasic, System.Drawing and WindowsBase identities used by those DLLs. None of the Autodesk binaries are in Git or the packaged product.

The candidate calls compile: IExternalApplication startup, ApplicationInitialized, ExternalEvent.Create/Raise/Execute, temporary Idling wake-up, CreateNewLocal, OpenAndActivateDocument, OpenOptions/Audit/workset configuration, Save, SaveAsCentral, OpenWorksetsDefault, central-path inspection, user-workset state/ownership, DialogBoxShowing and FailuresProcessing observation, failure-definition resolution captions, and RecordingJournalFilename.

Compilation alone does not confirm runtime behavior. Field runs confirm scheduling, basic opening/saving and guarded closed-workset relinquishing twice, while per-workset detached element preservation, AllEditable reopen defaults and failure handling remain unverified. The pilot leaves all dialogs manual and never synchronizes to the source central.

## Confirmed on the target

Run 58c3fe87f1de41fc9236522659558fba, PID 14624, source `RSN://revit/Test/Test_S1_R25.rvt`, local mode, Audit=false, OpenAllWorksets=false:

- ApplicationInitialized and ExternalEvent.Execute run after a fresh Revit start. Ready arrives about 13.76 s after process start. The records do not establish whether mouse/keyboard input occurred.
- WorksharingUtils.CreateNewLocal returns in 1304 ms; OpenAndActivateDocument in 7516 ms; Document.Save in 1254 ms.
- afterOpen and afterSave show IsWorkshared=true, IsDetached=false, the original RSN central path, and both user worksets closed. IDs 0 and 183 have empty owners and IsEditable=false.
- modelVerified, probeCompleted and result savedVerified agree. The archived RVT is 51,949,568 bytes. Its BasicFileInfo independently identifies a local workshared model, user Talan, original RSN central, Revit 2025 and the reported save path.
- The journal shows removal of the pilot's temporary event handlers after completion. All dialogs remained manual. No SynchronizeWithCentral call is implemented or evidenced. BasicFileInfo's "All Local Changes Saved To Central" field does not demonstrate a synchronization by this tool.

## Not established

Exact Owner/default-state snapshots after reopen, ownership release with all worksets open under the new implementation, per-workset preservation of elements/identities in unloaded worksets, warning identifiers/resolutions, sequential queues, parallel processes and peak memory. Direct central reopening/loading/view access is now demonstrated separately in round six; a single save or native aggregate stream count cannot validate the remaining criteria.

## Second field review

`field-test-2026-10-16-round2.md` records detach/Audit=false/all-open, detach/Audit=true/all-open and local/Audit=true/all-closed on matched build 415b88ee4d97. Both detached results become independent file centrals, but user-workset owners remain Talan after SaveAs. Local ownership remains empty. Audit sections appear in both audited journals. New RVTs were not included in the second archive, so no independent file metadata/geometry check is available.

The next build attempts RelinquishOwnership only after confirming a saved, unmodified, transaction-free detached result with central path and Document.PathName equal to the new local output. It records afterSave/afterRelinquish, and remaining owners fail the probe. This does not synchronize to the original model. The target API accepts the call at compile time; only owner-run evidence can confirm its effect.

Next: corrected detach/Audit=false/closed worksets; local/Audit=true/all worksets; then explicit reopen, ownership and element checks. Only after these outcomes should implementation expand to queues and parallel sessions.

## Third field review, 17 October 2026

Both next combinations above are now confirmed on build 03ef85eec652. Run a7fa7c30ca8d4408b3867f15f2758de1 saves a new closed-workset central; afterSave owners are Talan, RelinquishOwnership returns in 204 ms, and afterRelinquish owners are empty and IsEditable=false. Both worksets remain closed; the central remains the new output path. Run 4a5e79ddd3494733af4a4762b764bbcc confirms audited local opening/saving with both worksets open and the original RSN central path.

Runtime folder preference migration followed by persistent Enter reuse is also confirmed. Event streams, PID/build binding, module/API hashes and recovered journal hashes agree. No RVT binaries were returned, so persisted ownership and element contents were not independently checked. The long first launch precedes our bootstrap and has a 241.45-second journal gap adjacent to an unsigned-add-in trust dialog; this is not an API-call hang. See `field-test-2026-10-17-round3.md`.

Next gate is explicit reopening of detached output, default-workset checks and per-workset element comparison against the all-open source; also repeat the all-open relinquish variant. The current executable release remains suitable for the existing probes; no code fix is indicated by this review.

## Manual fresh-local reopen, 17 October 2026

`field-test-2026-10-17-reopen4.md` reviews journal.0032 and three screenshots. Opening the round-three result through Recent files accepts Create New Local and opens a fresh `_Talan` local. BasicFileInfo identifies the result as File-Based Central, and the worksharing log central is the new output path. Both user worksets are ownerless/noneditable/closed in the screenshot. This is new independent-central/fresh-local evidence; it is not direct-central opening. The session also presses MakeEditable/MakeNoneditable, so the screenshot cannot establish an untouched ownership state. No workset Open command, geometry verification or RVT binary is present. No Save Project and Keep Ownership are both recorded at closing. No executable change is warranted; controlled defaults/ownership, per-workset element preservation and all-open relinquish remain the gate.

## Fifth archive review, 17 October 2026

Run 3b0aad4e5afc4e80b3415553274fcabb repeats closed-workset detach on 03ef85eec652: Open 6849 ms, SaveAs 6563 ms, RelinquishOwnership 199 ms; afterRelinquish owners empty, IsEditable=false, sets closed and saved new central unmodified. The actual RVT now independently identifies Central/new output path in BasicFileInfo; all 13 OLE streams match the returned backup. The raw Open Workset Default field is 2, without an established mapping to the public API enum; do not interpret this as validation or failure of AllEditable. journal.0033 records manual PartitionsLoad twice/OK and successful 3D creation/activation after the Probe, with no intervening document reopen. Correct loading commands are now evidenced; screenshots, controlled reopen state and source/output element comparison are still absent. The verified TXT raw journal is an exact earlier prefix of that full journal. One separate run is cancelled before launch. No executable fix is indicated; use the existing result for the remaining reopen control. See `field-test-2026-10-17-round5.md`.

## Direct disk-reopen review, 17 October 2026

Journals6.zip/journal.0001 starts a fresh Revit 2025.1 session and directly opens the saved 19.19.04 result as central, without CreateNewLocal. Both named worksets initially appear noneditable in the active dropdown; later explicit Grid PartialEdit operations set Open=Yes for each and OK is accepted. Standard 3D creation succeeds; existing plans, 3D and a schedule also activate. The save prompt returns No and the session closes normally, with no executed manual ownership release. Main native stream metrics match the RSN source (uncompressed bytes 287,085,703; internal count 282,926); these are not per-workset API counts or content identity proof. Direct-reopen/loading/view-access smoke test is now complete; exact Owner/defaults and source/output per-workset comparison should be collected by the next diagnostic implementation rather than another novice manual loop. Seven successful Probes remain seven. No executable fix/build change is indicated by this review. See `field-test-2026-10-17-round6.md`.

## Automated content/ownership inspector implemented

The next command opens the source temporarily detached with all user worksets, closes it without saving, inspects the existing result with its original explicit workset setting, and reads the all-open result for ElementWorksetFilter/UniqueId inventories. Exact Owner/IsEditable/IsOpen, structure/counts/identity fingerprints, complete UID lists, bounded missing/added samples and original/final RVT hashes are retained in TXT. It invokes neither save/sync nor ownership release. These identifiers compile against 25.1.0.44 and independent comparisons pass; target runtime is pending. API explicit loading does not exercise stored UI defaults. See `detached-verification.md`; no additional П07 or field success is claimed yet.

## First native inspector result, 17 October 2026 UTC

Release .6 / 7b76a3bae2ee now completes verification eec609ef on the owner's station against the round-five .4 result. Exact Owner strings are empty and IsEditable=false for both sets, first with explicit closed loading, then with both open. Central/document paths identify the independent local central. Full inventories contain exactly the same 248 and 1 UniqueIds as the temporarily detached all-open source; independently recomputed fingerprints and reconstructed inventory-file hashes match. Original/final saved-RVT SHA-256 agree. All three OpenDocumentFile and Close(false) calls return; contentVerified and Launcher sessionFinished agree. This establishes this result's persisted ownership and user-workset identity preservation, not just compilation or equal aggregate counts.

The remaining Revit window is expected: this diagnostic closes temporary documents, unsubscribes processing and returns without an application-exit command. Inspection takes 9.716 seconds after ready; a 624.129-second startup includes a long pre-bootstrap gap after unsigned-add-in trust UI. Third-party Views DocumentOpened dockable-pane errors recur three times, and the previously known Collaborate MethodAccessException remains; our comparison succeeds without repairing those components. Stored UI defaults, geometry/parameters, system-workset contents, other verification/release branches and sequential/parallel processing remain outside this result. Keep .6; no executable fix or new package is indicated. See `field-test-2026-10-17-verification7.md` and the Russian analysis file.

## All-open detached branch confirmed, 18 October 2026

Probe 7bdee1a0 on .7 saves the new all-open detached central, then guarded RelinquishOwnership clears both Talan owners in 199 ms while preserving loading and unmodified/new-central state. Verification 122bd8d5 confirms exact empty owners/noneditable all-open sets and all 248+1 UniqueIds against the temporary source. The actual returned RVT bytes match initial/final verification SHA-256. Both temporary opens/closes return, contentVerified and Launcher sessionFinished agree, and the combined TXT contains the complete original closing journal. This is a third guarded release success and the first verified all-open release on the guarded implementation. Eight saved Probes and two independent inspections are now evidenced. See `field-test-2026-10-18-all-open8.md`.

The English sharing-violation line occurs after TXT creation, outside managed error events. Start.cmd's next operation reopens its boot log for ExitCode; inherited stderr from a still-live descendant is the likely conflict, supported by descendant DevTools output in the boot stream. A two-CMD bootstrap fix records exit status separately without changing the verified binaries. Exact handle ownership and the wrapper fix's Windows runtime behavior remain unverified here. Stored UI defaults/audited verification and later sequential/parallel stages remain distinct gates.

## Two-model sequential candidate, 18 October 2026

The next Stage 1 step is implemented as `--probe-sequence` / `Probe-Two-Models.cmd`: two distinct local test models, Audit=false, explicit closed user worksets, one new process, one model per ExternalEvent. Each result is checkpointed before Idling schedules the next callback; an operation exception does not erase the first result or close the failed document. Final session success additionally checks that both saved paths remain open. Shared single-model API operations were extracted into RunProbe without changing their call order. Independent queue/provenance/partial-report/shared-folder REST checks bring the suite to 42 passing groups, and exact 25.1.0.44 reference compilation has zero warnings/errors. Revit runtime, callback chaining, actual failure recovery and two-model availability remain unverified. The new package includes the existing bootstrap exit-status sidecar fix. Field protocol and evidence criteria: `sequential-probe.md`; Russian steps: `ПРОВЕРКА две модели.txt`. Stored UI defaults, remaining variants and subsequent stages are not marked complete.

## Native two-model sequence confirmed, 18 October 2026

Run 5df03941 on .8/7dd9ef91d4d6 confirms one new PID 11520, two Accepted external callbacks, all six API pairs and first model completion before second start. Both local outputs remain open/unmodified, with respective original RSN centrals and closed/ownerless/noneditable user worksets. Test_S2 pauses on TaskDialog_Unresolved_References; journal records manual Ignore/1002, followed by successful open/save and sequenceVerified. Independent checks cover contiguous 15/33/4 streams, final checkpoint/result/document agreement, exact published package/API/installed-module hashes and strict raw-journal Base64/SHA-256 (473,914 bytes). Console ExitCode 0 and no former sharing warning provide positive Windows wrapper evidence for one launch. The two Save times are 1,148/1,002 ms; omitted final console events are present in TXT. No executable defect, rebuild or additional unit rerun is indicated. Next discriminator is controlled native save failure/continuation; other Stage 1 gates remain open. See `field-test-2026-10-18-sequence9.md`.

## Controlled Save-failure instrumentation (.9 candidate)

A new separate test operation implements the PLAN/ТЗ candidate mechanism: toggle ReadOnly on the first newly created local file immediately before real Document.Save, restore original attributes on managed unwind and retain the actual exception plus before/after SHA-256. Final snapshots add Document.IsReadOnly separately from the filesystem flag. No new transaction/model edit is introduced, so IsModified may stay false; this is Save failure/retention evidence rather than edited-element recovery. Expected diagnostic success cannot change sequenceIncomplete/ExitCode 1. Native behavior remains unverified: read-only enforcement by Revit, exception type, Save UI, hash stability, document state and continuation require the owner's TXT. Independent 51-group checks do not close this gate. Full П15 and remaining variants remain pending. See `save-failure-probe.md`.

## Native controlled local Save failure confirmed

The .9 TXT b3292cb7 (18 October UTC / 19 October workstation local date) confirms actual Autodesk.Revit.Exceptions.InvalidOperationException: read-only file cannot be saved. Save has one start/no normal return, no Save UI/cancellation; original attributes restore and recorded RVT hashes agree. The first document remains open/not API-read-only; second CreateNewLocal/Open/Save succeeds (977/13,007/996 ms), including the known manual missing-link Ignore/1002. Both documents end unmodified with correct centrals/closed ownerless sets; diagnostic passed=true and session sequenceIncomplete remain separate. Independent checks cover 15/34/5 contiguous streams, final evidence/checkpoint/result agreement, exact published package/API/installed-file hashes and all 456,327 raw journal bytes/SHA-256. RVT bytes and post-exit sidecar were not returned, so no independent RVT rehash or observed exit-code claim is made. This evidence-only review needs no executable change/build/test rerun. Next missing fault branch is detached SaveAs refusal; full П15/edited-document recovery and other Stage 1 gates stay pending. See `field-test-2026-10-18-save-failure10.md`.


## Candidate .10: detached SaveAs collision (18 October 2026)

Implementation and exact 25.1.0.44 compile only: the dedicated first-model branch retains the actual detached Document, calls SaveAs against a temporary nonce-owned directory at the intended RVT path, and safely cleans that directory before ordinary error/queue continuation. Final snapshots use Document.Equals/IsValidObject, not potentially empty PathName, to prove first-document retention. The second model retains existing SaveAsCentral/independent-central/guarded-release checks. 63 independent groups pass with synthetic filesystem delegates/evidence. Native directory-collision exception, SaveAs UI absence, retention and second detached-save continuation remain unverified; require the owner TXT. This is no change to prior native findings or full П15 status. See `saveas-failure-probe.md`.
