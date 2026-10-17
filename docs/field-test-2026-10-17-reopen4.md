# Manual reopen review, 17 October 2026 UTC

Input: owner-supplied `/home/jinger/revit_reopen4.zip`, 270,873 bytes, SHA-256 `1e8940f91c9a1b64ff88601a6ff118aaa761e580f36c2db62845bde19457c876`. Preserved unchanged. Five entries: journal.0032.txt (462,038 bytes), journal.0032.worker1.log (32,985 bytes), and screen1.PNG through screen3.PNG. No RVT, pilot result or new manifest is included. Extracted evidence and the strict Windows-1251 journal decode are under ignored `artifacts/field-20261017-reopen4/`; decoded text has 3523 lines and no U+FFFD. Raw journal SHA-256: `667fc3e012d73997a2f06389e4f115b9099eb1904fdf56c1b90e09e90bcd9fd2`.

This is a new manual Revit session inspecting round-three output, not a seventh Probe run. RevitBatch is loaded without a job; no new pilot API execution is evidenced. Journal line references below refer to the decoded text. Screenshot ZIP modification times do not reliably locate each capture relative to journal commands; do not use them to infer a pre-edit snapshot.

## New central works as a source for a fresh local

The original round-three result is `C:\revittest\Revit_Batch_2026.10.17.16.50.39\Test_S1_R25_отсоединено.rvt` (RunId a7fa7c30ca8d4408b3867f15f2758de1, executable build 03ef85eec652).

The File > Open dialog is cancelled (2356–2367). A Recent-files ModelBrowserOpenDocumentEvent then selects this exact result (2369). Revit displays TaskDialog_Confirm_Create_New_Local, the owner accepts OK and the verification checkbox (2370–2383), and createNewLocal starts/finishes (2384–2387). screen1.PNG shows this prompt and the Recent-files tile.

The worksharing log pairs this result as central with a new local at `C:\Users\p.talan\Documents\Test_S1_R25_отсоединено_Talan.rvt` (2408–2409); the latter is opened at 2427. BasicFileInfo identifies the result as File-Based Central, with CentralModelPath and LastSavePath equal to the new result, not the original RSN model (2430, repeated later). This is new disk-reopen evidence of an independent central usable to create a local. It does not establish direct-central opening with Create New Local disabled, which was the requested control route.

## Observed ownership/loading state and manual changes

screen2.PNG shows the new `_Talan` document and both user worksets: «Общие уровни и сетки» and «Рабочий набор 1». Owner and Borrowers are blank, Editable is «Нет», Open is «Нет» for both. This is a positive observation after reopening through a fresh local. The exact capture point relative to the manual ownership commands is not established; do not claim an untouched persisted-ownership verification from this screenshot alone.

The journal records MakeEditable, MakeNoneditable, MakeEditable, MakeNoneditable at 18:52:13–18:52:17 (3061–3071), then Cancel (3075–3076). These affect editability/ownership, not workset loading. There is no PartitionsOpen button command, both sets remain closed in the screenshot, and no model plan/3D geometry inspection is demonstrated. The journal does not identify the rows affected; do not assume Cancel undoes ownership operations. The RELINQUISH_ALL_MINE tooltip elsewhere is not an executed command. Element preservation and exact AllEditable stored-default behavior remain unverified.

Autodesk's [2025 Worksets dialog reference](https://help.autodesk.com/cloudhelp/2025/RUS/Revit-Collaborate/files/GUID-61C821EE-970C-46CC-B3BF-D03BE88E4288.htm) distinguishes editability/ownership from the Open column controlling whether workset elements are displayed. Use «Открыть» for the loading check; the pilot prompt label «Редактируемые» is a separate requirement-specific label for closing user worksets, not an instruction to press MakeEditable in this dialog.

## Closing choices are confirmed

TaskDialog_Changes_Not_Saved returns «Не сохранять проект», 1003 (3112–3126). TaskDialog_Close_Project_Without_Saving returns «Сохранить принадлежность всех элементов и рабочих наборов», 1002 (3127–3141), followed by document close. screen3.PNG shows the latter prompt. These match the instructed control-test exit. Keeping ownership is distinct from saving the RVT, and there is no manual release at close that could mask the pilot's release result. Earlier ownership-button changes still prevent treating the whole session as an untouched control.

Known Collaborate MethodAccessException (1921) and TypeLoadException (2740) recur. They are environment findings already recorded in previous reviews. The session reaches opening, inspection and normal closing; this archive does not establish an executable defect in RevitBatch or a repaired installation.

## Disposition

Keep v0.1.0-diagnostic.4. No executable changes or repeated unit/build checks are warranted by this review. Add the distinction between loading and ownership to the manual protocol. The six pilot saves remain six; the new evidence adds successful creation/opening of a fresh local from the saved independent central and a screenshot with empty owners/closed sets.

For an uncontaminated next control, generate a fresh detached closed-workset result using the same Probe, close its session without saving or manually releasing, then open that exact result through File > Open with Create New Local and Detach disabled and Audit off. Record offered workset defaults before changing them and capture both worksets' ownership/loading state before touching any ownership control. Then select both rows, use «Открыть», accept OK, confirm Open=«Да» and inspect a known populated model plan/3D view. Return the new journal, before/after screenshots and the result RVT. A visual check is still not a per-workset element-count comparison against the source. That comparison, the all-open relinquish variant and later sequential/two-process proof remain outstanding. No П01–П19 acceptance is claimed.
