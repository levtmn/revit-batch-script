# Revit API pilot findings

Status: four successful owner-run model probes on 16 October 2026 UTC, plus compilation and independent regression tests. This is partial Stage 1 evidence, not П01–П19 acceptance.

The add-in references the owner's 25.1.0.44 RevitAPI.dll/RevitAPIUI.dll with CopyLocal=false. Windows desktop framework references resolve the Microsoft.VisualBasic, System.Drawing and WindowsBase identities used by those DLLs. None of the Autodesk binaries are in Git or the packaged product.

The candidate calls compile: IExternalApplication startup, ApplicationInitialized, ExternalEvent.Create/Raise/Execute, temporary Idling wake-up, CreateNewLocal, OpenAndActivateDocument, OpenOptions/Audit/workset configuration, Save, SaveAsCentral, OpenWorksetsDefault, central-path inspection, user-workset state/ownership, DialogBoxShowing and FailuresProcessing observation, failure-definition resolution captions, and RecordingJournalFilename.

Compilation alone does not confirm runtime behavior. The field runs confirm scheduling and basic opening/saving, while detached element preservation, AllEditable defaults and failure handling remain unverified. The pilot leaves all dialogs manual and never synchronizes to the source central. Round-two ownership evidence triggers decision 34's guarded relinquish implementation; its runtime effect remains unverified.

## Confirmed on the target

Run 58c3fe87f1de41fc9236522659558fba, PID 14624, source `RSN://revit/Test/Test_S1_R25.rvt`, local mode, Audit=false, OpenAllWorksets=false:

- ApplicationInitialized and ExternalEvent.Execute run after a fresh Revit start. Ready arrives about 13.76 s after process start. The records do not establish whether mouse/keyboard input occurred.
- WorksharingUtils.CreateNewLocal returns in 1304 ms; OpenAndActivateDocument in 7516 ms; Document.Save in 1254 ms.
- afterOpen and afterSave show IsWorkshared=true, IsDetached=false, the original RSN central path, and both user worksets closed. IDs 0 and 183 have empty owners and IsEditable=false.
- modelVerified, probeCompleted and result savedVerified agree. The archived RVT is 51,949,568 bytes. Its BasicFileInfo independently identifies a local workshared model, user Talan, original RSN central, Revit 2025 and the reported save path.
- The journal shows removal of the pilot's temporary event handlers after completion. All dialogs remained manual. No SynchronizeWithCentral call is implemented or evidenced. BasicFileInfo's "All Local Changes Saved To Central" field does not demonstrate a synchronization by this tool.

## Not established

Ownership release after detached save, detached closed worksets, all-open local copies, default workset behavior on reopening, preservation of elements in unloaded worksets, warning identifiers/resolutions, sequential queues, parallel processes and peak memory. A single save cannot validate these.

## Second field review

`field-test-2026-10-16-round2.md` records detach/Audit=false/all-open, detach/Audit=true/all-open and local/Audit=true/all-closed on matched build 415b88ee4d97. Both detached results become independent file centrals, but user-workset owners remain Talan after SaveAs. Local ownership remains empty. Audit sections appear in both audited journals. New RVTs were not included in the second archive, so no independent file metadata/geometry check is available.

The next build attempts RelinquishOwnership only after confirming a saved, unmodified, transaction-free detached result with central path and Document.PathName equal to the new local output. It records afterSave/afterRelinquish, and remaining owners fail the probe. This does not synchronize to the original model. The target API accepts the call at compile time; only owner-run evidence can confirm its effect.

Next: corrected detach/Audit=false/closed worksets; local/Audit=true/all worksets; then explicit reopen, ownership and element checks. Only after these outcomes should implementation expand to queues and parallel sessions.
