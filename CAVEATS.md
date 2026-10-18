# Caveats and internal usage notes

This document is for maintainers, coding agents, and migration work. It is deliberately more explicit than the user-facing technical specification (ТЗ v1.3).

## Diagnostic pilot status (18 October 2026)

The .9 controlled read-only Save fault injection for the first new local output is now native-verified by b3292cb7. It calls the real API and restores attributes on managed unwind; native termination can skip finally. No source/RSN attributes are touched. Save UI/cancellation, unexpected success, file mutation, setup/cleanup errors or a missing retained document reject the diagnostic check; cleanup uncertainty stops the next callback. Diagnostic pass never changes the incomplete queue into sequenceVerified; ExitCode 1 is intentional. File ReadOnly and API Document.IsReadOnly are distinct, and no artificial edit/IsModified=true is promised. The returned .9 TXT confirms InvalidOperationException from actual Save, no Save UI, restored attributes/equal recorded hashes, retained first document and successful second Save. It does not establish recovery of edited elements, other exception types, detached failure or actual post-exit status. See `docs/field-test-2026-10-18-save-failure10.md` and `docs/save-failure-probe.md`.

The .8 two-local-model sequential Probe now has one successful native field run (5df03941). Its independent queue tests do not prove Revit scheduling or safe recovery from actual save/open failures. A failed native call may leave Revit in a failure state; the next model is attempted only through the next API callback and any further error is recorded, with no automatic document close or application restart. Per-model `savedVerified` is distinct from whole-session `sequenceVerified`; `sequence-progress.json` records `allSavesVerified`, while the final event/result also checks that saved documents remain open. A crash between calls leaves the remaining plan entries unconfirmed. The current callback is protected against reentry; observers are removed between steps and after completion. The happy path and manual missing-link pause/resume are confirmed; six API pairs, both saved/open/unmodified documents and exact build hashes agree. Controlled native save failure/recovery is still pending. See `docs/field-test-2026-10-18-sequence9.md` and `docs/sequential-probe.md`.

The 0.1.0 pilot is not the full implementation below. It compiles against private 25.1.0.44 API DLLs, which must never be committed or redistributed. Eight successful Probes include two closed-workset detached centrals with guarded ownership release, and an all-open audited local save on build 03ef85eec652. The actual central/backup are independently consistent; round six confirms a fresh-session direct central reopen, both named worksets set Open=Yes and access to existing views. Main storage-stream size/count match the source, but native stream counts are not per-workset API element counts or content hashes. The subsequent .6 verification now records exact empty owners, explicit closed/all-open loading and identical 248+1 user-workset UniqueIds with unchanged RVT hash. Stored UI defaults remain unverified. Do not repeat completed manual/content smoke tests; see `docs/field-test-2026-10-17-verification7.md`. Every dialog is manual; no automatic failure resolution, parallel queue or production fixture opening is implemented. Do not map the raw BasicFileInfo Open Workset Default number directly to the public API enum without establishing the serialization mapping. See `docs/field-test-2026-10-17-round6.md` and earlier reviews.

Output-root preference is per Windows user, outside the ZIP, and survives package updates. Enter selects a remembered/migrated accepted path but never skips folder validation or final confirmation. Missing/corrupt preferences fall back to accepted own launcher history; preferences I/O failure must not turn a valid model operation into a failed job.

The v0.1.0-diagnostic.6 inspector implements the remaining content/ownership snapshot method. The .5 field attempt failed before Revit launch during history selection; .6 catches semantic InvalidDataException rejections in history discovery and interactive retry. Native inspector success is now confirmed for one Audit=false/closed-workset result; round eight now also confirms the all-open Audit=false detached branch and combined .7 export. Full acceptance and remaining branches remain unverified. All three temporary documents close, while the Revit application remains running by design. Process liveness after completion must not be mistaken for an unfinished document close. See `docs/field-test-2026-10-17-diagnostic5-startup.md`. It uses temporary background documents opened by this command only, source detach-in-memory, and Close(false); no Save/SaveAs/Relinquish/Synchronize call is made. Count/UniqueId equality does not prove equal geometry/parameters. The source is current, so edits since the original Probe can legitimately cause mismatches. API loading is explicit and cannot validate the stored UI default; do not infer that default from omitted API configuration. Full inventories can make TXT large, intentionally within the owner's unrestricted-size handoff. See `docs/detached-verification.md`.

Candidate .7 changes export only: verification TXT adds the matching original Probe metadata/events and a PROBE-prefixed bounded journal snapshot. That source may use an older BuildId; its status is separate from the verification result. A missing source section is an evidence gap, not a failed native comparison. The all-open field protocol requires no manual release at close, which its original journal can confirm. See `docs/next-field-all-worksets.md`. The combined exporter is now Windows field-verified by run 122bd8d5. The separate post-completion CMD warning is likely boot-log handle inheritance, not an RVT failure; bootstrap-only fix uses an exit-status sidecar; the subsequent .8 sequence console reports ExitCode 0 without the former warning on one Windows run, while wider coverage and exact handle ownership remain unverified. See `docs/field-test-2026-10-18-all-open8.md`.

Round three directly demonstrates history migration followed by preferences reuse with empty input in both runs. A 241.45-second startup journal gap occurs adjacent to an unsigned-add-in trust dialog before our bootstrap. Do not classify this as an API hang or add automatic trust clicks/termination. The journal does not identify the add-in or button selected.

Launcher closure leaves the child process independent. Export can run separately with absent result files, partial JSONL and fallback events. Process liveness is checked by PID plus start time; no timer kills Revit. Hard/native crashes cannot be caught reliably; the report uses durable pre-call events and at most 2 MiB/1000 trailing lines of the session's journal. The pilot does not collect Windows Event Log or dumps. Install/uninstall CMD and actual Windows console behaviour require the owner's workstation. CI remains an inactive example because the available PAT cannot create workflows. See `ИНСТРУКЦИЯ диагностика.txt`.

## What is known

The repository captures a requirements conversation, not a completed implementation. The plan assumes client-side interactive Revit processes. The workflow needs:

- UI-visible documents;
- manual handling of unknown dialogs;
- local output paths;
- the current Revit user identity;
- isolation from other Revit sessions.

Since v1.1 the tool also needs isolation between the parallel sessions of the same run.

The official Revit 2025 API guide demonstrates creating a local from a Revit Server source with `WorksharingUtils.CreateNewLocal`, and configuring user worksets with `WorksetConfiguration`. The official Revit Server command-line utility is a possible fallback for local creation, but it should not be added as an automatic second path until the direct API path has been tested.

## Important semantic distinctions

- Closing all user worksets controls what is loaded during opening. It does not remove worksets from the model.
- The workset option labelled «Редактируемые» means "close all user worksets" (`CloseAllWorksets`). It is not Revit's own "Editable" option, which would open worksets the user owns. The customer chose this label because none of their user worksets are editable. The tool must close all of them even when some are editable (acceptance П08).
- Detach with preserved worksets produces a new independent central model when saved with the appropriate worksharing save options. It is not equivalent to an ordinary non-workshared file.
- A file existing on disk does not prove that SaveAs completed successfully.
- A model skipped after a save error may still be open and unsaved. Leave it available for manual recovery unless the user explicitly closes it.
- “Normal link loading” means the tool follows Revit's normal behavior under the chosen workset state. It does not mean force-loading every link.
- The run timestamp is generated once per run, using local client time, and the run folder name must be collision-safe.
- The list file decides grouping and order. The tool never re-sorts, re-groups or balances models between sessions.
- Duplicate detection is textual (case-insensitive, normalised separators). The same model reached through a different server alias, e.g. `RSN://revit/…` and `RSN://revit.company.local/…`, is not detected as a duplicate. Opening the same central in two sessions under one Revit username goes against Autodesk guidance (item 17), so the user guide documents the server-alias limitation (ТЗ section 8).
- The REST pre-check is a snapshot. A model can be deleted, renamed or locked between the pre-check and its turn in a session (acceptance П16).
- In local mode, collision suffixes are decided on model names only. That is valid because every file in a run gets the same user suffix. The add-in must still refuse to overwrite an existing file.

## Known implementation risks

1. The three screenshots do not provide reliable Revit API `DialogId` or `FailureDefinitionId` values. Desk research gives the candidates `DimensionReferencesInvalid`, `TaskDialog_Unresolved_References`/`1002` and `LinkInstanceNeedsReconcile` (see `PLAN.md`), but they are unconfirmed. Obtain actual identifiers on Revit 2025.1 with test models and the Russian UI. The customer's screenshot shows the dimension-references message under «Ошибка - необходимо исправить», so expect error severity: resolve it with `ResolveFailure` and `ProceedWithCommit`, not `DeleteWarning`, and verify this in Stage 1. A message may be exposed through `DialogBoxShowing`, `FailuresProcessing`, or neither. Never answer `Dialog_Revit_DocWarnDialog` automatically: it reportedly cancels the open.
2. `OpenAndActivateDocument` and related calls have API-context restrictions. Validate the event strategy on build 25.1.0.44. The intended pattern is a sequential `ExternalEvent` state machine with no open transaction or transaction group during document activation.
3. REST examples for Revit Server found in older documentation contain obsolete service versions and recursive traversal. Examples: the ADN RevitServerViewer sample uses the unversioned 2012 URL, hard-coded header values and recursion from `|`, and community clients copied it. Implement only the endpoint and per-folder behavior confirmed on the deployed server. The REST service runs in IIS on the Revit Server Host over HTTP (port 80). Model traffic uses net.tcp (port 808) and may go through an Accelerator. REST can therefore be unreachable, use different authentication, or be blocked even when `RSN://` works. This is why the "continue without the check" option exists.
4. Revit 2025 uses .NET 8. Do not load assemblies built for an incompatible Revit version or copy Autodesk API DLLs into the product as if they were redistributable dependencies.
5. Revit, linked models, and multiple open documents can consume substantial memory. Autodesk's rule of thumb is about 20 times the compacted central size per model, with 16 GB recommended. With parallel sessions the total is roughly the sum over sessions of every model kept open, and it is much higher with «Все» worksets, since closing worksets releases memory (no figure is published). The default warning threshold of 4 sessions is a guess to revisit after measuring in Stage 1 and П19. A size-based estimate from REST `ModelSize` is a possible later improvement. The plan does not promise a fixed duration or unchanged performance.
6. Other Revit sessions can remain usable, but shared CPU, memory, disk, network, licensing, and server capacity can still affect them, now multiplied by the number of parallel sessions.
7. A centralized Windows service or headless server job is outside the current scope. The workflow is interactive and must be tested on a client or dedicated interactive workstation.
8. Parallel Revit processes share per-user state.
   - `Revit.ini` is per Windows user. Community reports say it is rewritten on exit, so the last process to close probably overwrites recent files and options. The impact is cosmetic. Never edit `Revit.ini` to drive a job.
   - Journals are per process, in a shared folder. Each session logs its own `Application.RecordingJournalFilename`.
   - `CollaborationCache` and `PacCache` are for cloud models and should not be touched by RSN jobs. Confirm this.
   - No report was found of conflicts between processes creating locals from different centrals at the same time. Verify with two or three processes in Stage 1. If problems appear, record them and keep the staggered start.
9. Licensing: Autodesk support says a named user may run several Revit sessions on one device without using more licences. Confidence is medium, from a search snippet. Running at the same time on a second device under the same Autodesk ID is not allowed, so all sessions must run on one workstation. Network licences usually take one seat per machine, but this depends on the licence file's `DUP_GROUP`; check with `lmstat`. Starting several processes at the same instant may contend on sign-in or licence checks, so the plan defaults to a staggered start.
10. Sessions write into one shared run folder. Names are precomputed to be unique, so no two sessions target the same file. Logs are per session to avoid concurrent writes to one file.
11. The Revit username is unknown before launch. The summary shows a placeholder and the add-in resolves the name. If Revit returns an empty name, the Windows username is used, but only in the filename.
12. Closing the Launcher window (or Ctrl+C after confirmation) does not stop running sessions (ТЗ section 8, П18). Sessions not yet started are never started; their models are not processed with the reason «сеанс не запущен: окно Launcher закрыто», which is visible only through the run plan (`run-plan.json`) written to `_logs` before the first start, together with the missing `session-<N>.pid` records. Per-session result files are therefore the source of truth, and the combined summary exists only if the Launcher stays open until the end. A session that crashes while the Launcher is closed leaves no result file; its models without «Готово» count as not processed (interruption).
13. Paths longer than about 260 characters may not be supported by Revit's save routines (`MAX_PATH` allows 259 visible characters; `CreateDirectory` allows 248 for folders). The Launcher checks result paths at step 5 against the configurable `maxResultPathLength` (default 250), including Revit's `<file>_backup` folder and the files Revit writes inside it; local mode estimates with the Windows username (ТЗ 6.4). Confirm the real limit and the backup file names in Stage 1. A path that still overflows at run time (a longer Revit username) gives «Пропускается».
14. An unsigned add-in triggers Revit's modal security prompt before the add-in loads, so the add-in cannot handle it. In a parallel launch every process would block on it. There is no code-signing certificate (decision 27), so the user answers «Всегда загружать» once in an interactive start. A changed install path or `AddInId` brings the prompt back, so keep both stable.
15. A new `.addin` manifest is loaded automatically into Revit sessions that are already running unless `AllowLoadIntoExistingSession` is false. The spelling and value need confirming on 25.1. Install and uninstall only while no Revit 2025 is running, because loaded DLLs are locked.
16. REST pitfalls:
    - 404 is overloaded: it covers a wrong service year, an unknown endpoint and IIS request-filtering rejections, as well as a missing folder.
    - Non-ASCII header values make .NET `HttpClient` throw, and the customer's Windows username is Cyrillic.
    - `|` may be sent as `%7C`.
    - http.sys limits a URL segment to 260 characters by default.
    - Responses may begin with a BOM.
    - IIS rejects `+` and an escaped `%` with 404.11 (double escaping), and `&`, `:`, `*`, `<`, `>`, `\` (ASP.NET `requestPathInvalidCharacters`) with HTTP 400. Such a path is unverified, not missing; only an ancestor listing can confirm a missing folder (ТЗ 5.1).
    The plan's pre-check algorithm addresses each point; Stage 0 must confirm them.
17. Revit 2025 help: two active locals of the same central must never be edited under the same username. The duplicate check prevents this within a run, but not against a Revit session the user opened manually. The user guide must warn about it. Per-user link overrides such as "Unload For Me" in the central apply to the BIM manager's locals; that is normal Revit behaviour.
18. Revit can show a dialog when memory approaches the operating-system limit. In a batch session the queue treats it as an unknown dialog and pauses that session.
19. `OpenOptions.IgnoreExtensibleStorageSchemaConflict = true` erases extensible-storage data and must never be set. `DetachFromCentralOption.ClearTransmittedSaveAsNewCentral` resaves in place and must never be used. `WorksharingSaveAsOptions.ClearTransmitted = true` throws on a non-transmitted model.
20. It is undocumented which string `Application.VersionBuild` returns on 25.1.0.44. Do not hard-code a comparison before Stage 1. The Launcher checks the `Revit.exe` file version before the first prompt (AGENTS decision 28), and the add-in checks the file version of its own `Revit.exe` and logs `VersionNumber`, `SubVersionNumber` and `VersionBuild`.
21. `CentralModelContentionException` can occur when parallel sessions or other users access the same server. The plan uses a bounded retry; an unbounded retry would hang a session.
22. In local mode `Document.Save` fails with `CentralModelException` if the Revit username changes between creating the local and saving it. Signing in or out of the Autodesk account during a run can cause this.
23. Every job process also loads the user's other Revit 2025 add-ins. Revit 2025 has no per-add-in load-context isolation, so all add-ins share one .NET load context, and another add-in's version of a common dependency (for example Newtonsoft.Json) can break ours or the other way round. Keep the add-in free of third-party NuGet dependencies and use `System.Text.Json` from the .NET 8 shared framework. Other add-ins may also handle `DialogBoxShowing`/`FailuresProcessing` before ours, or show start-up dialogs that delay readiness. Run the Stage 1 parallel proof of concept with the customer's add-ins installed, and list in the user guide any add-in that must be disabled.
24. Round-two detached SaveAs retains Talan as workset owner. Rounds three and five confirm `WorksharingUtils.RelinquishOwnership` after the guarded detached save clears both user-workset owners in 204/199 ms while leaving the worksets closed. These are two runtime successes of decision 34. Verification7 now confirms controlled persisted ownership and exact user-workset identities for the round-five closed-workset result; round eight also verifies all-open relinquishing in 199 ms and the resulting ownerless/identity-preserving central. Stored UI defaults remain unverified. No synchronization is added. Stage 1/full П07 acceptance still require the remaining variants.
25. A raised `ExternalEvent` is processed only when Revit's idle loop runs, and with no UI activity it may not run, so an unattended session can stall (source of the concern: <https://jeremytammik.github.io/tbc/a/1074_roomedit_extern_event.htm>). While a session's queue has pending work, keep an `Idling` subscription that calls `SetRaiseWithoutDelay`, and remove it when the queue ends; do not leave `SetRaiseWithoutDelay` permanently on. Stage 1 verifies that a session progresses with no mouse or keyboard input.
26. A Russian Windows console defaults to OEM code page 866, which garbles Cyrillic paths, «», and —. At start the Launcher sets `Console.OutputEncoding` to UTF-8 and `Console.InputEncoding` to Unicode (UTF-16); verify display and input of Cyrillic paths in Stage 3. Windows-1251 needs `Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)` on .NET 8, and strict UTF-8 detection needs `new UTF8Encoding(false, throwOnInvalidBytes: true)`.
27. The list file names arbitrary hosts, and the pre-check contacts them. Sending Windows credentials (`UseDefaultCredentials`) to any such host would leak NTLM/Kerberos authentication to whoever controls the name. Use default credentials only for hosts in the workstation's `RSN.ini` or a configured allow-list, validate the host token before building a URI, and make proxy use configurable. Stage 0 records how the workstation's proxy treats the REST host.

## Internal usage rules

Before implementing the full system, build a small diagnostic add-in and test:

- one local copy and one detach-and-preserve copy;
- two sequentially opened models;
- all user worksets closed and all open;
- Audit;
- the three known warnings;
- two Revit processes started by a throwaway launcher, each with its own manifest.

Keep the actual logs and conclusions in `docs/revit-api-findings.md`.

Never use broad automated clicks or keystrokes that could affect another Revit process. Every session needs a unique run identifier and session index, and must be bound to its child Revit process by PID and version. Unknown dialogs wait for the user; they are not auto-dismissed. The add-in must stay dormant in Revit processes that were not started for a session.

If implementation findings contradict this history, do not silently rewrite the requirement. Record the observation, impact, and proposed decision in the plan and update `AGENTS.md` after the decision is confirmed.

## Historical inputs

| Layer | File | Status |
| --- | --- | --- |
| Customer answers and screenshots | `Скрипт для открытия файлов.docx` | Historical input |
| Customer change request (list file, parallel sessions, new folder name) | `Скрипт для открытия файлов_Изменение выбора файлов.docx` | Historical input |
| First consolidated specification | `Техническое задание — пакетное открытие моделей Revit 2025.docx` (v1.0) | Superseded |
| Current specification | `Техническое задание — пакетное открытие моделей Revit 2025 v1.1.txt` | Current |
| Implementation sequence | `PLAN.md` | Current |

Keep these layers distinguishable during migration.
