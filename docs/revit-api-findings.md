# Revit API pilot findings

Status: one successful owner-run local-copy probe on 16 October 2026, plus compilation and independent regression tests. This is partial Stage 1 evidence, not П01–П19 acceptance.

The add-in references the owner's 25.1.0.44 RevitAPI.dll/RevitAPIUI.dll with CopyLocal=false. Windows desktop framework references resolve the Microsoft.VisualBasic, System.Drawing and WindowsBase identities used by those DLLs. None of the Autodesk binaries are in Git or the packaged product.

The candidate calls compile: IExternalApplication startup, ApplicationInitialized, ExternalEvent.Create/Raise/Execute, temporary Idling wake-up, CreateNewLocal, OpenAndActivateDocument, OpenOptions/Audit/workset configuration, Save, SaveAsCentral, OpenWorksetsDefault, central-path inspection, user-workset state/ownership, DialogBoxShowing and FailuresProcessing observation, failure-definition resolution captions, and RecordingJournalFilename.

Compilation alone does not confirm runtime behavior. The field run below confirms startup scheduling once, while detached element preservation, AllEditable defaults and failures exposed at open time remain unverified. The pilot leaves all dialogs manual and never synchronizes to the source central. No automatic relinquishing is implemented before ownership evidence is reviewed.

## Confirmed on the target

Run 58c3fe87f1de41fc9236522659558fba, PID 14624, source `RSN://revit/Test/Test_S1_R25.rvt`, local mode, Audit=false, OpenAllWorksets=false:

- ApplicationInitialized and ExternalEvent.Execute run after a fresh Revit start. Ready arrives about 13.76 s after process start. The records do not establish whether mouse/keyboard input occurred.
- WorksharingUtils.CreateNewLocal returns in 1304 ms; OpenAndActivateDocument in 7516 ms; Document.Save in 1254 ms.
- afterOpen and afterSave show IsWorkshared=true, IsDetached=false, the original RSN central path, and both user worksets closed. IDs 0 and 183 have empty owners and IsEditable=false.
- modelVerified, probeCompleted and result savedVerified agree. The archived RVT is 51,949,568 bytes. Its BasicFileInfo independently identifies a local workshared model, user Talan, original RSN central, Revit 2025 and the reported save path.
- The journal shows removal of the pilot's temporary event handlers after completion. All dialogs remained manual. No SynchronizeWithCentral call is implemented or evidenced. BasicFileInfo's "All Local Changes Saved To Central" field does not demonstrate a synchronization by this tool.

## Not established

DetachAndPreserveWorksets, SaveAsCentral, ownership after detached save, default workset behavior on reopening, preservation of elements in unloaded worksets, Audit=true, all worksets open, warning identifiers/resolutions, sequential queues, parallel processes and peak memory. A single local save cannot validate these.

Next owner tests: detach/Audit=false/closed worksets; inspect independent central path and ownership, then reopen the saved result for default-workset and element checks; separately local/Audit=true/all worksets. Only after these outcomes should implementation expand to queues and parallel sessions. See `field-test-2026-10-16.md` for Collaborate exceptions and diagnostic fixes.
