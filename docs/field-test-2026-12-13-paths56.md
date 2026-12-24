# Field .56 — П20 path input and remembered values (13 December 2026)

Owner workstation `o.nepochataya`, exact Revit 25.1.0.44 guard passed, package BuildId `0.1.0+6373d438e099…`, `Prepare-Run.cmd` only (no Revit process, no result folder). Three runs plus one earlier run that used the bundled example.

| Run | Report | Result |
| --- | --- | --- |
| 0 | b9923be2 | Enter selected the bundled example (by design not remembered); output `C:\test` typed. Not a П20 run. |
| 1 | caa401ff | `C:\02_Revit Batch\Revit_Batch.txt` accepted, REST 6/6 found, `listFileRemembered`. Output `C:\01_Revit Резервные копии` accepted (raw input recorded without quotes, so the folder drag cannot be confirmed). Plan saved. |
| 2 | 5964af86 | `listFileDefault` → `listFileDefaultUsed` on Enter; output folder `outputFolderDefault` → accepted with `usedPreviousPath=true`. Both remembered values work. Plan refused with 2. |
| 3 | 228b73c1 | Two dropped files gave raw `"C:\02_Revit Batch\Revit_Batch.txt"C:\Users\o.nepochataya\Documents\plot.log` → `listFileInputRejected` / `multiplePaths`, re-prompt. Then Enter used the remembered file; the window was closed at the options prompt (`cancelled`, expected). |

Verified natively: remembered list file and output folder offered and selected by Enter; paths with spaces and Cyrillic stay whole; several dropped files rejected.

Not exercised natively: a dropped path with one quote deleted (Backspace step skipped; covered by `PathInputTests`), a renamed/missing remembered file, and whether run 1's list path was dropped or typed — the launcher does not log the raw step-1 input when the line is accepted. Note: Windows inserts a second dropped path without a separator and without quotes when it has no spaces; two space-free paths therefore arrive as `C:\a.txt C:\b.txt`, are treated as one path and rejected as «Файл не найден: …» with the whole line shown, which is acceptable.

No defect found; no rebuild or repeat required. Optional: one short run for the deleted-quote case.
