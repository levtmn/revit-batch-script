# Direct disk-reopen review, 17 October 2026 UTC

Input: owner-supplied `/home/jinger/Journals6.zip`, 78,625 bytes, SHA-256 `bb060d4c30a84d881fab28096f2dd2e9e78d67f0cfc92a7344cb2a46032c886e`. Two entries: journal.0001.txt (548,593 bytes) and journal.0001.worker1.log (33,216 bytes). Raw input remains unchanged; extraction, strict Windows-1251 decode and the source/result stream comparison are under ignored `artifacts/field-20261017-round6/`. Decoded journal has 5194 lines with no U+FFFD; raw SHA-256 `17259a7a78e304a602331f2f9a672ba0c9204345fe8ed7461218edf6b88b6d12`. Worker SHA-256 `903b9bdd079845c7b53a8e8ea64cad5e090d18e383460d23ae6e923baf1983af`.

This is a fresh manual Revit session reopening the already supplied round-five central. It adds no new Probe, executable build or RVT binary. Seven successful Probes remain seven. Journal line references are to the decoded text; times below are the workstation's journal wall clock, with timebias=-300 recorded in the worksharing log (UTC+5).

## Direct reopening is now established

The journal starts at 23:29:18.891, identifies RELEASE_2025.1 / Release 2025.1, and records shell FileDDE dispatch at 23:29:53.265 (1937–1939), followed by ID_REVIT_FILE_OPEN and the exact result filename (1941–1944). This is an actual direct open, although it is shell-dispatched rather than evidence of navigating the File > Open dialog manually.

The worksharing session user is Talan, central is `C:\revittest\Revit_Batch_2026.10.17.19.19.04\Test_S1_R25_отсоединено.rvt`, and BasicFileInfo identifies File-Based Central with matching CentralModelPath and LastSavePath (1958–1982). Open:Central completes at 23:29:55.715 (2128); the initial sheet activates at 23:29:59.238 (2231). There is no CreateNewLocal operation or corresponding prompt, no `_Talan` local path and no opening of the original RSN source. Thus the earlier missing direct disk-reopen smoke test has succeeded. It is not necessary to repeat this manual sequence again.

RevitBatch Diagnostics appears once as an ordinary startup application (1836). No job manifest/results are supplied for this manual session and no new pilot work is evidenced. Do not count normal add-in startup as a new Probe execution or assign it the PID/build binding from round five.

## Both named worksets and model views survive reopening

Before changing loading state, the active-workset dropdown names both «Общие уровни и сетки» and «Рабочий набор 1» as «не подлежит редактированию» (2838–2854). The first Worksets dialog changes display-category checkboxes and active selection, then cancels. No MakeEditable/MakeNoneditable or executed relinquish command is present in the session. This is useful persisted noneditable-state evidence for the same Revit user; the dropdown does not expose exact Owner/Borrowers strings, so do not equate it with a full empty-owner table snapshot.

The second Worksets dialog has explicit Grid PartialEdit operations setting «Открыт» to «Да» for each named row (2998–2999 and 3019–3020), followed by OK at 23:31:59.845 (3025–3026). Both row identities are now present, unlike the partial selection evidence in round five. No initial complete grid snapshot or Open-dialog workset-default selection is recorded, so exact AllEditable default loading remains an instrumented check rather than a demonstrated UI default.

ID_VIEW_DEFAULT_3DVIEW is invoked at 23:32:20.108 (3113); «Стандартный 3D вид» transaction succeeds (3119), and `{3D - Talan}` activates (3142). The owner also activates existing «Генплан», «Этаж 01», `{3D}` and a door schedule (3704, 3834, 3967, 4077); later activations repeat these views. This establishes successful view access in the reopened result. No screenshot or semantic geometry review is included; activating a view does not prove that every expected object is visible or preserved. ProjectBrowser Rename is invoked at 3675 without an evidenced committed rename; do not infer an intentional model edit or saved name change from that command alone.

At 23:42:21.712 the save prompt returns No/IDNO (4776–4779), followed by document close (4785) and normal shutdown. There is no successful Save/SaveAs command in this manual journal. Tooltip references to Relinquish and Reload Latest are not executed commands. The archive therefore does not demonstrate a manual release or save masking the original pilot result.

## Aggregate stored-stream evidence agrees with the source

The round-five journal opens the RSN source before detaching/saving; its main loaded element stream and this reopened result report:

| Evidence | Decoded line | Internal stream number | Uncompressed bytes | Compressed bytes | Internal count |
| --- | ---: | ---: | ---: | ---: | ---: |
| journal.0033, RSN source | 2169 | 6 | 287,085,703 | 47,726,445 | 282,926 |
| journal.0001, result reopened | 1995 | 8 | 287,085,703 | 47,468,242 | 282,926 |

The source additionally loads an empty stream #7 (count=0, uncompressed bytes=0, line 2154). The main stream's uncompressed size and internal count match exactly across the source and result; compressed size and stream number differ. These are native journal/storage metrics, not FilteredElementCollector counts, per-workset totals, element identities or geometry hashes. Treat the match as positive aggregate preservation evidence without calling П07 complete or claiming byte-identical content. Round five already independently checked the result's central metadata and all 13 RVT/backup stream matches.

## Environment and disposition

Known Collaborate MethodAccessException (1935) and TypeLoadException on view activation (2287 and later) recur. The session nevertheless completes direct opening, explicit workset loading, view access and normal exit. No RevitBatch executable defect, new repair or new failure-resolution rule is established. Keep v0.1.0-diagnostic.4; this review changes documentation only, with no unit/build rerun.

Mark the direct-reopen/loading/view-access manual smoke test complete. Do not send the novice operator through another similar manual loop or ask them to judge model geometry. The next diagnostic implementation should collect exact workset Owner/IsEditable/IsOpen snapshots and source/output counts/identities per user workset with all worksets loaded, plus the stored/default opening behavior. All-open guarded relinquishing and subsequent sequential/two-process proof remain outstanding. The full batch workflow, Stage 1 and П01–П19 are not accepted by this evidence alone.
