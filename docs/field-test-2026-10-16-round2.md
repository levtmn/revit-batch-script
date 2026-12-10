# Second field review, 16 October 2026 UTC

Inputs: owner-supplied RevitBatch2.zip and revittest2.zip. Original archives unchanged; text extracted to ignored `artifacts/field-20261016-round2/`. The first archive repeats the four old RunIds and adds five new ones. The second contains three final run folders, logs and TXT, but **no RVT files**. New file existence/size therefore comes from add-in observations, not independent model inspection.

## Actual combinations and outcomes

All three probes use RSN://revit/Test/Test_S1_R25.rvt, Revit 25.1.0.44, Russian UI, user Talan, and matched launcher/add-in build 415b88ee4d97. Times are UTC; target folder names use UTC+5 and therefore say 17 October.

| RunId | Mode / Audit / user worksets | PID | Open ms | Save ms | Result |
| --- | --- | --- | --- | --- | --- |
| ec3c911012e540938804a00d12979f89 | detach / false / all open | 8612 | 6737 | SaveAs 7045 | savedVerified, 21:10:02.557 |
| e0a2d97852d442fea9ae1e6571a0637e | detach / true / all open | 9104 | 11838 | SaveAs 13921 | savedVerified, 21:12:06.393 |
| a9999dbd6714407c972884066542fb50 | local / true / all closed | 10984 | 11154 | Save 6068 | savedVerified, 21:16:22.622 |

Local CreateNewLocal also returns in 1276 ms. All report RVT length 51,949,568 bytes. Sequence numbers are complete (13, 13 and 15 events), terminal events and session results agree; no dialogObserved/failureObserved events occur in the operation windows. Two new Diagnose runs, 2199f102d2bd4d1086bfa90c3dc90483 and e6e36798f17e4b7b8152346fc1d3bcf4, complete. AppData/final-folder duplicates are the same jobs, not extra attempts.

The choices differ from the suggested next combinations: these are two **all-open** detached saves and a **closed-workset** audited local save. Detached closed worksets and an all-open local copy remain untested.

## Central paths and ownership

Both detached documents are initially IsDetached=true and IsWorkshared=true, with no central path; both user worksets (IDs 0,183) are open and owned by Talan. After SaveAs they are IsDetached=false, IsWorkshared=true and IsModified=false, and central path equals their own local `_отсоединено.rvt` output path, not the RSN source. This confirms basic detached-save postconditions.

Crucially, afterSave still shows Owner=Talan and IsEditable=true for both worksets. This disproves the previous expectation of unowned worksets after SaveAs; it is a functional gap under ТЗ §7/AGENTS decision 34, although savedVerified was intentionally limited to basic checks. The journal's internal `STC:Save:Relinquish` lines do not override the actual final ownership snapshot, nor do they demonstrate that RevitBatch called synchronization.

The audited local copy remains non-detached and linked to the RSN source, with both user worksets closed, empty owners and IsEditable=false. Audit is evidenced by manifest/options and journal audit sections. These logs do not establish element counts, default reopen state or file contents.

## Diagnostics and environment

- All three Base64 journal payloads decode and match embedded SHA-256: 379,461 / 479,132 / 398,812 bytes, byte offset zero. Windows-1251 decoding produces no U+FFFD. Raw payloads recover 2702 / 3678 / 2885 journal lines, beyond the 1000-line readable excerpt. The prior exporter fix is confirmed on the target.
- All three AppData folders contain correct RunId-bound final-folder pointers. This confirms pointer creation, not necessarily that the owner exercised export through an initial-folder pointer.
- All three accepted output paths are C:\\revittest. No new outputFolderRejected, launcherFailed, probeFailed or PID mismatch evidence is present.
- Full recovered journals still contain Collaborate MethodAccessException and TypeLoadException, cloud config HTTP 403 and OAuth errors. Loaded Collaborate.dll/CollaborateDB.dll are **25.0.2.419**, whereas loaded Revit CloudWorksharing DocumentManagement/ModelOperations and core API files are **25.1.0.44**. A mixed component installation is established; causation for the exceptions is strongly suggested by this combination but no repair has been tested. Assembly-reference warnings in other add-ins are not by themselves proof those add-ins failed.
- No components were disabled/replaced and no client/server settings changed. A version-compatible cloud component repair must preserve the project's exact Revit target; blindly applying the newest update is outside this work.

## Changes following this review

The owner's new request is recorded in ТЗ v1.3 and decision 44. Remember the last accepted output root under per-user `%LOCALAPPDATA%\\RevitBatch\\preferences.json`, display it and accept Enter with full revalidation. On missing/corrupt preferences, migrate the most recent outputFolderAccepted from own launcher logs. This recovers the owner's existing C:\\revittest without guessing. Rejected paths never replace preferences; preference I/O failure does not abort an otherwise valid choice.

Decision 34 is now implemented as a guarded RelinquishOwnership attempt after detached SaveAs when owners remain. Preconditions: saved document, no open transaction, non-server central path and Document.PathName both equal the newly generated result path. Only this new central is accessed. No SynchronizeWithCentral is added. Capture afterSave and afterRelinquish; fail verification if a user-workset owner remains. If the API fails, preserve the file/open document and report failure rather than savedVerified. **This new call is compilation-verified against 25.1.0.44 but has not run on the workstation.**

API background: [Autodesk RelinquishOwnership reference](https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/09f4e163-cb8f-de87-d641-3ba667adf4e0.htm) documents that only unmodified central items can be relinquished, other owners are ignored, and open transactions are prohibited. The available reference is for 2026; target signatures are confirmed by the supplied 2025.1 binary and runtime semantics still need testing. [Revit 2025 workshared file management](https://help.autodesk.com/cloudhelp/2025/ENU/Revit-API/files/Revit_API_Developers_Guide/Advanced_Topics/Worksharing/Revit_API_Revit_API_Developers_Guide_Advanced_Topics_Worksharing_Workshared_File_Management_html.html) distinguishes synchronization, which would write changes to central, from the intended relinquish-only step.

Next tests: corrected detach with closed user worksets (Audit off) and an all-open audited local copy; then reopen/element-preservation checks and repeated detached ownership checks. Full queues, warnings and parallel proof remain pending.
