# Third field review, 17 October 2026 UTC

Inputs: owner-supplied revitbatch_logs3.zip and revittest3.zip, preserved unchanged. Text evidence extracted under ignored `artifacts/field-20261017-round3/`. Two unique RunIds, with early AppData and final output snapshots of each. No RVT binaries or standalone preferences.json are included. Runtime state is established by the returned events/results; persistent RVT content is not independently inspected.

Both runs use RSN://revit/Test/Test_S1_R25.rvt, Revit.exe 25.1.0.44, Russian UI, user Talan, matched launcher/add-in build 03ef85eec652 (release v0.1.0-diagnostic.4).

| RunId | Mode / Audit / user worksets | PID | API durations | Result |
| --- | --- | --- | --- | --- |
| a7fa7c30ca8d4408b3867f15f2758de1 | detach / false / all closed | 9236 | Open 8510 ms; SaveAs 6668 ms; RelinquishOwnership 204 ms | savedVerified, 11:55:31.071Z |
| 4a5e79ddd3494733af4a4762b764bbcc | local / true / all open | 18188 | CreateNewLocal 1397 ms; Open 11160 ms; Save 6303 ms | savedVerified, 11:58:55.370Z |

## Ownership release is demonstrated once

Detached afterOpen: IsWorkshared=true, IsDetached=true, both user worksets closed, owners Talan. afterSave: IsDetached=false, IsModified=false, Document.PathName and central path equal the new local `_отсоединено.rvt` result; owners remain Talan.

RelinquishOwnership has distinct durable start and return events. afterRelinquish: both workset IDs 0 and 183 still exist and remain closed, owners are empty and IsEditable=false. The document remains workshared, non-detached and unmodified, with the new result central path. This confirms the guarded API path on the target for one closed-workset detached save; ownership on disk after reopening and the all-open variant remain untested under this build. No SynchronizeWithCentral call is implemented or logged.

Local afterOpen/afterSave: workshared, non-detached, unmodified; central path remains the original RSN source; both user worksets open, empty owners and IsEditable=false. No ownership-release call occurs in local mode. Both results report 51,949,568 bytes.

## Output-folder preference works on the target

Detached launcher selects C:\\revittest from source=history; rawInput="", usedPreviousPath=true. The later local launcher selects the same root from source=preferences and again accepts an empty input. Neither run reports preference read/write failures, rejected paths or launcher failures. This demonstrates migration, persistence between launches and Enter reuse, even though preferences.json itself was not included in the archive.

## Long first startup and trust dialog

Detached process starts 11:50:39.650Z; bootstrapValidated is not until 11:55:14.107Z, ready at 11:55:15.636Z. Model work then finishes in approximately 15.4 seconds. The long startup is before our OnStartup validation/API work.

The restored journal.0030.txt contains TaskDialog_Security_Unsigned_File_Loading (around lines 244–250), with options 1001=«Всегда загружать», 1002=«Загрузить один раз», 1003=«Не загружать». Timestamped journal activity pauses from local 16:50:57.400 to 16:54:58.850 (241.45 s) adjacent to this dialog. Waiting at the trust prompt explains the gap plausibly; the excerpt does not name the add-in or record which button the user selected, so do not attribute it conclusively to RevitBatch. It is not evidence of an Open/Save/Relinquish hang. Local startup to ready is approximately 13.8 s. No automatic dismissal or time-based termination was added.

## Evidence integrity and outstanding environment issues

- Session event sequences are contiguous: 1–16 and 1–15. All RunIds, PIDs and BuildIds match the respective plan/process identity, and both terminal results agree with probeCompleted. Own launcher/add-in DLL/executable hashes and installed API hashes match the packaged build/reference inventory.
- Base64 journal payloads recover 408,252 and 395,030 bytes, starting at offset zero. SHA-256 matches both embedded digests. Windows-1251 gives no U+FFFD and restores 3001/2853 lines; the readable TXT excerpt remains limited to 1000 lines.
- Both initial folders contain matching run-location.json pointers. Pointer-following export itself is not demonstrated by these artifacts.
- Collaborate MethodAccessException/TypeLoadException, cloud config HTTP 403 and OAuth failures recur in both journals. Loaded Collaborate/CollaborateDB remain 25.0.2.419 while DocumentManagement/core are 25.1.0.44. These remain separate environment findings; no repair or installation change is made.
- Report working-set snapshots are 1,253,310,464 and 2,183,913,472 bytes. These are not peak measurements or a parallel-capacity benchmark.

## Conclusion and next gate

No executable defect is identified in this round; the current release remains the test package. Six single-model probes are now evidenced across all three reviews. Folder persistence and the new ownership release have direct workstation evidence.

Next gate: reopen detached output and confirm persisted empty owners, default AllEditable behavior, and per-workset element preservation against the source reopened with all user worksets. Also repeat relinquishing with all worksets open. Only then proceed to sequential queues and two-process proof, followed by warning handling and the full batch workflow. These artifacts do not establish unattended startup, reopen semantics, element preservation or П01–П19 acceptance.
