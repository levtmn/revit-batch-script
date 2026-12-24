# Two-model sequential Probe verified, 18 October 2026

Owner returned `RevitBatch_Diagnostic_5df0394149d44c9ca8b69b0b24bd98b1.txt`: 857,090 bytes, SHA-256 `3319F7B79CCEFD13545492DA6811E80B4E689F4984F310DEBFE5F58D36EE7B65`, plus the console transcript and the immediately preceding missing-link dialog report. Original TXT and recovered raw data remain outside Git under `artifacts/field-20261018-sequence9/`.

## Native outcome and identity

Release .8 / executable commit `7dd9ef91d4d646ffaac77f507bbe7c91e65bff3e`, Revit 25.1.0.44, Windows user p.talan, Revit user Talan, process 11520. All three streams are contiguous (15 launcher / 33 session-1 / 4 session-launcher), with the same RunId/BuildId and no log-write errors. Process identity, bootstrap and ready agree; there is one ready and two Accepted ExternalEvent raises. The embedded build-info exactly matches the clean published package. All own Launcher/Core and installed add-in files, including installed build-info/deps, match package hashes; installed API hashes/versions match compile references.

REST lists `/Test/contents` once, finding both Test_S1_R25 and Test_S2_R25. Preferences accept Enter for C:\revittest. The actual output names correctly use Talan rather than the prelaunch Windows-user estimate p.talan.

Both models complete CreateNewLocal → OpenAndActivateDocument → Save with six matching API start/return pairs. Per-call times in milliseconds:

| Model | CreateNewLocal | OpenAndActivateDocument | Save |
| --- | ---: | ---: | ---: |
| Test_S1_R25 | 1210 | 6044 | 1148 |
| Test_S2_R25 | 1094 | 126239 | 1002 |

The first result finishes at 17:37:12.800 UTC; the next ExternalEvent is raised at 17:37:13.702, then model two starts at 17:37:13.939. This confirms sequential callbacks, with a 1.139-second inter-model gap. The final atomic checkpoint contains both matching savedVerified model results, isComplete=true and allSavesVerified=true. The source code writes that checkpoint before permitting the next callback; this return contains the final snapshot rather than a separate copy of the intermediate checkpoint.

After opening and saving, both documents are workshared/not detached/unmodified, point to their respective original RSN centrals and have both named user worksets closed, ownerless and noneditable. The reported output sizes are 51,949,568 and 51,929,088 bytes. Final sequenceDocumentsChecked lists exactly the two output paths, both unmodified, with no missing successful models. sequenceCompleted, session result and Launcher sessionFinished agree on sequenceVerified. The console reports ExitCode 0. No SaveAs, Sync, Relinquish or document-close call is made in this local-only sequence. This is one successful sequential job with two saves, in addition to the eight previously recorded single-model Probes; it is not two more detached-content inspections.

## Missing links and console truncation

The second model raises `TaskDialog_Unresolved_References` at 17:37:18.251. The full recovered journal records Russian command links: 1001 opens the link manager; 1002 is «Игнорировать и продолжить открытие проекта». The executed TaskDialogResult at local 22:39:21.279 is 1002. OpenAndActivateDocument then returns at 17:39:21.280 UTC and Save completes. About 123.029 seconds between the dialog event and open return reflect the manual pause, not an unexplained API hang. The handler records action=manual; this is not an automatic-warning acceptance test.

The console stops displaying raw events at the second Save/apiStarting, but the TXT contains its apiReturned, afterSave, modelVerified, final document check and completion. The monitor can exit when the result file appears before printing all pending events. There is no second-save failure to repair.

Raw journal reconstruction passes strict Base64 decode and recorded SHA-256: 473,914 bytes, offset 0, hash `0E0C010D133EEB77A49C77DCEA03E53608E91BE74049CE6E8FE23BBD9E950281`. It is the full byte snapshot at export, not necessarily the eventual journal after the still-running Revit closes. Human-readable tail is bounded separately. Existing Collaborate MethodAccessException, two TypeLoadException events and assembly-reference conflict entries remain in the full journal (34 API_ERROR entries total). A trust dialog is also present; unattended startup is not established. File not found entries involving literal RSN paths occur around recent-file UI activity and coexist with successful actual API opens and REST findings; the exact emitting caller is not identified, and these entries do not establish missing source models. No other add-in is repaired/disabled by this review.

The supplied console has ExitCode 0 and no former post-report sharing warning. This is positive Windows evidence for the bundled boot-sidecar wrapper on this run, not a captured handle trace or proof for all descendants/launches. The ordinary report is written before the exit sidecar, so it cannot independently contain that later status.

## Boundaries and next discriminator

The Stage 1 two-model local/Audit=false/closed-workset happy path and manual missing-link pause/resume are now evidenced. Do not repeat this successful protocol or request expert geometry/UI inspection. The next bounded development/test gate is controlled save-failure injection on model one: it must stay available unsaved, model two must still save, and the entire session must remain incomplete. The current independent simulated-exception test is not that native evidence. Linked-model behavior, minimized/background execution, parallel sessions, stored UI defaults, audited detached inspection, other warning actions and full П01–П19 remain pending. No RVT files were returned here; reported sizes/basic native postconditions do not establish content equality or independent file hashes. No executable defect is established, so this review changes documentation only; no new binary, rebuild or unit rerun is warranted.
