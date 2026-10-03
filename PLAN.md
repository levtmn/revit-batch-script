# Implementation plan — Revit Server batch opening tool

Version 1.1, 3 October 2026. Supersedes plan v1.0 of 18 September 2026 (which was written in Russian).

Authoritative requirements: `Техническое задание — пакетное открытие моделей Revit 2025 v1.1.txt` (ТЗ v1.1, Russian). Sources and confidence levels for the technical candidates below are in `docs/desk-research-v1.1.md`. This plan defines architecture and work order; where the two disagree, the ТЗ wins and the conflict must be reported (see `AGENTS.md`). Russian UI strings below are quoted verbatim from the ТЗ and must be used verbatim in code.

## What changed since plan v1.0

| Area | v1.0 | v1.1 |
| --- | --- | --- |
| Input | One `RSN://` folder; list its models; exclude by number | A text file of full `RSN://…/model.rvt` paths from any folders |
| Processes | One new Revit process per run | One new Revit process per group (groups separated by blank lines), running in parallel |
| Order | Sorted by name | Exactly as in the file |
| Revit Server REST | List one folder | Existence pre-check of listed models (non-recursive, per folder) |
| Run folder | `<server path joined by _>_<timestamp>` | `Revit_Batch_<yyyy.MM.dd.HH.mm.ss>`, all results flat in its root |
| New behaviour | — | Duplicate-path error, `_02` name-collision suffix, `#` comments, summary + confirmation, session-count warning |
| Worksets prompt labels | «Все пользовательские наборы закрыты/открыты» | Customer labels restored: «Редактируемые» / «Все» (behaviour unchanged) |
| Message rules | Code module | Data-driven rules file; unknown messages logged with identifiers |

Unchanged: Revit 2025.1 build 25.1.0.44 only; local vs detach-and-preserve semantics; Audit; workset behaviour; normal link loading; output filenames; three agreed automatic responses; save-failure handling; no global UI automation; proof of concept first.

## Direction

The tool runs on the client workstation in the user's interactive Windows session, where Autodesk Revit 2025.1 (build 25.1.0.44) is installed. Revit Server remains the storage and model-transfer layer. No job service is installed on the Revit Server host and no Revit runs there.

Code can be developed on a separate Windows machine. Verifying model operations requires a workstation with the target Revit build and access to a test Revit Server folder. Without that environment, only building and checking Revit-independent logic is possible, and integration must not be claimed as verified.

## Architecture

Stack: C#, .NET 8, Windows x64. Use `net8.0-windows` for projects with Windows dependencies. Reference `RevitAPI.dll` and `RevitAPIUI.dll` from the installed 2025.1 build with copy-local disabled. Never substitute API assemblies from another Revit version and never ship Autodesk DLLs as the tool's own dependencies.

Solution layout:

- `RevitBatch.Core` — no Revit API dependency. List-file parser, RSN path model and normalisation, grouping, duplicate detection, run timestamp and run-folder naming, output filename templates and collision suffixes, statuses and state transitions, contracts (`RunPlan`, `SessionManifest`, `JobEvent`, `SessionResult`, `RunSummary`).
- `RevitBatch.Server` — Revit Server Admin REST client used only for the existence pre-check. Configurable endpoint, timeouts, classification of outcomes. No recursive traversal.
- `RevitBatch.Launcher` — Russian console prompts and validation, pre-check, summary and confirmation, run-folder creation, session manifests, starting Revit processes, handshake, monitoring all sessions, final summary.
- `RevitBatch.Addin` — loaded into every Revit 2025 process by a normal `.addin` manifest; stays dormant unless the process was started for a session of a run. Per-session queue, model operations, message rules, event writing.
- `RevitBatch.Tests` — tests of independent logic and component contracts. They must not simulate success of real Revit operations.
- `deploy` — `.addin` template, install/uninstall of the tool's own files only, launcher `.bat`, example settings, example rules file, example list file, instructions.

The `.bat` only starts the Launcher; it contains no window, model or process logic. The Launcher starts `Revit.exe` processes directly.

### Configuration

A settings JSON file shipped next to the Launcher. No user names or server names are hard-coded.

- `revitExePath` — optional; otherwise detect the installed Revit 2025 and verify the build. Do not hard-code the install folder.
- `revitArguments` — optional extra switches, for example `/language RUS` (documented in the Revit 2025 help) or `/nosplash` (community-documented; verify on 25.1.0.44). Never `/runhidden` or `/noninteractive`, because documents and paused dialogs must stay visible. Never put job data in custom command-line arguments: unknown arguments can make Revit exit silently.
- `revitServerRestEndpoint` — URL template with a `{server}` placeholder. Default `http://{server}/RevitServerAdminRESTService2025/AdminRESTService.svc`. The year in the service name must match the Revit Server release (2025), with no update suffix. Scheme, port and the full base URL can be overridden per server. Confirm in Stage 0.
- `restTimeoutSeconds`.
- `sessionWarningThreshold` — default `4`.
- `sessionStart` — stagger mode and readiness timeout (see below).
- `rulesFile` — path of the message-rules file.
- `contentionRetry` — number of retries (default 2) and pause for `CentralModelContentionException` (see "Model operations").
- `fallbackLogFolder` — default `%LOCALAPPDATA%\RevitBatch\logs`.

### List file (normative; ТЗ section 4)

Implement exactly; every rule needs a unit test. `examples/Revit_Batch_customer-example.txt` (3 sessions: 3, 4 and 2 models) and `examples/Revit_Batch_acceptance-test.txt` (2 sessions of 2 models) are required fixtures.

1. Decoding: BOM-detected UTF-8, UTF-16 LE/BE; otherwise strict UTF-8; if the bytes are not valid UTF-8, Windows-1251.
2. Split lines on CRLF, LF or CR. Line numbers are 1-based physical lines and are used in every error message.
3. Trim leading/trailing whitespace (including U+00A0 and a stray U+FEFF). If the remaining text starts and ends with `"`, strip them once.
4. Empty line → group separator. Consecutive separators collapse; leading/trailing separators are ignored.
5. A line whose first non-whitespace character is `#` is a comment: ignored, neither separates nor creates a group. `#` inside a path is a normal character.
6. Any other line must be a model path: scheme `RSN://` (case-insensitive), non-empty server, optional folder segments, final segment ending in `.rvt` (case-insensitive). `\` is normalised to `/`. Empty segments and Windows-invalid characters (`<>:"|?*`, control characters) are errors.
7. Duplicate key: `RSN://` + server + segments joined by `/`, upper-cased invariantly. A repeated key anywhere in the file is an error reported with both line numbers.
8. Zero model lines → error. Unreadable file → error.
9. All errors are collected and shown together; nothing is launched; the path prompt repeats (the same path may be entered again after editing).
10. The file is read once; the original bytes are copied to `_logs` after the run folder is created.

Session index = 1-based group index. Model order within a group = file order.

### Run, naming and output (ТЗ section 6)

- Run timestamp: taken once at Launcher start, local time, formatted `yyyy.MM.dd.HH.mm.ss` with invariant culture.
- Run folder: `<output root>\Revit_Batch_<timestamp>`; if it exists, `_02`, `_03`, …. The name is computed for the summary and re-checked when the folder is actually created after confirmation.
- Output names: local `<model>_<Revit user>.rvt`, detach `<model>_отсоединено.rvt`, where `<model>` is the last path segment from the list file without `.rvt`. Windows username replaces the Revit username only when the latter is unavailable, and only in the filename.
- Collisions: compare base model names case-insensitively across the whole run in file order (top to bottom, all groups). The first keeps its name; later ones get `_02`, `_03`, … before `.rvt`. Because the user suffix is identical for every file of a run, collisions are decided on model names alone and computed in the Launcher before launch. The manifest carries a filename template such as `Test_S1_AR_R25_{user}_02.rvt` (local) or the final name (detach).
- Invalid filename characters in generated names (e.g. in a username) become `_`; resulting collisions are resolved by the same suffix rule.
- Never overwrite. Before `CreateNewLocal` / `SaveAs`, the add-in checks that the target does not exist; if it does, the model is `Пропускается` with the reason.
- Detect paths that exceed what Revit supports before launch (verify the effective limit in Stage 1; assume 260 characters until then).
- Revit creates `<file>_backup` folders next to saved workshared files; this is expected and not the tool's output.

### Revit Server pre-check (ТЗ section 5.1)

The Revit API cannot tell whether an RSN path points to an existing model, so the check belongs in the Launcher. The algorithm below is a desk-research candidate (sources: the Revit Server REST API Reference as quoted by The Building Coder, Autodesk ADN samples, and community clients). Stage 0 must confirm each point on the deployed server and record the results in `docs/environment.md`.

1. Group the listed models by RSN host (case-insensitive). The host in `RSN://<host>/…` is the Revit Server Host. Query the Host itself, never an Accelerator: an Accelerator's REST service reflects its own cache tree.
2. For each host, call `GET {base}/serverProperties` once as a liveness and version probe. A GET on the bare base address returns 404 by design. If the probe fails, every model on that host is `Unverified` with the reason.
3. For each distinct parent folder, call `GET {base}/{path}/contents` exactly once. `{path}` is the folder segments joined with `|`, and the root is `|` alone. For example, `RSN://revit/01-26-1/AR/x.rvt` gives `{base}/01-26-1|AR/contents`. Escape each segment separately with `Uri.EscapeDataString` (UTF-8; a space becomes `%20`, never `+`). Log the exact request line, and check in Stage 0 whether .NET sends `|` raw or as `%7C` and whether RS 2025 accepts it.
4. With a 200 response, the model is `Found` if some `Models[].Name` (file name including `.rvt`) equals the listed name under `OrdinalIgnoreCase`. If the name appears only in `Folders[]` or not at all, the model is `Missing`. `contents` is single-level, so there is no recursion.
5. A 404 on a folder does not prove it is missing: an unknown endpoint, a wrong service year, or IIS request filtering (for example `+`, `%`, `&` in names) also produce 404. Confirm by listing the ancestor folders upwards, one call per level and bounded by the path depth; never descend. If an ancestor's `Folders[]` lacks the next segment, the models are `Missing`. If the ancestors show the folder exists but it cannot be listed, the models are `Unverified` with the reason "server rejected the path".
6. A 400, 401, 403, 5xx, a timeout or an unparsable body (parsing must tolerate a UTF-8 BOM) makes the model `Unverified`, with a reason such as access denied or server error.
7. Send the headers `User-Name` (Windows username), `User-Machine-Name` (machine name) and `Operation-GUID` (a new GUID per request). They are informational session data, not authentication. Header values must be ASCII, because .NET `HttpClient` throws on non-ASCII values and the customer's Windows username is Cyrillic. Replace non-ASCII characters (for example with `_`) or transliterate.
8. Use `HttpClientHandler.UseDefaultCredentials = true`, so a REST node hardened with Windows authentication still works. Anonymous access is the documented default.
9. Log `Models[].ModelSize` for every listed model. It is used later to calibrate the memory warning.

Outcome handling:

- Any `Missing` → show them with line numbers and repeat the file prompt, even if other models are `Unverified`.
- Otherwise any `Unverified` → prompt «Не удалось проверить наличие моделей на Revit Server: <причина>.» with `[1] - Повторить проверку`, `[2] - Продолжить без проверки`, `[3] - Отмена`. Choosing `[2]` is logged and shown in the summary.

REST runs over HTTP (port 80) to the Host, while model traffic uses net.tcp (port 808) and may go through an Accelerator. REST can therefore fail where `RSN://` works; that is why option `[2]` exists. The pre-check is a snapshot: opening can still fail later and is handled as an open error.

Stage 0 may also evaluate warning when a host is missing from the workstation's `RSN.ini` (`C:\ProgramData\Autodesk\Revit Server 2025\Config\RSN.ini` — confirm the path), because Revit validates hosts against it.

### Summary and confirmation (ТЗ section 5.2)

Print the list file, modes, pre-check outcome (checked or skipped), run folder, session count and every session's models with their output names. In local mode the Revit username is unknown before launch, so the name shows `<пользователь Revit>`. If the session count exceeds `sessionWarningThreshold`, print the ТЗ warning text before the question. Ask «Начать обработку?» `[1] - Да` / `[2] - Нет`. `[2]` exits without launching Revit or creating the run folder. There is no hard session limit.

### Sessions, handoff and isolation (ТЗ sections 8 and 10.1)

- Each run has a `RunId`. Each group becomes a session with a 1-based `SessionIndex`, its own manifest (`_logs/session-<N>.manifest.json`), a one-time token, and its own event file.
- The manifest holds: `RunId`, `SessionIndex`, token, mode, Audit, workset option, run folder, rules snapshot path, and models (`lineNumber`, `rsnPath`, target filename or template).
- Start each process with `ProcessStartInfo` (`UseShellExecute = false`), passing the manifest path and token only through that process's environment. Never use `setx` or user/machine environment variables.
- In `OnStartup` the add-in stays dormant when the variables are absent: it registers no document, dialog or failure handlers and creates no UI. That is the case for every Revit the user starts manually. Revit loads every `.addin` in the per-user and all-users folders in every process, and there is no switch to restrict loading, so dormancy is the only isolation. Keep the manifest's assembly a thin bootstrap that loads the job engine only when a session is detected.
- When the variables are present, the add-in reads the manifest, checks the token, claims the session atomically (for example, creating a claim file with `FileMode.CreateNew`), and removes the variables from its own process environment.
- After `ControlledApplication.ApplicationInitialized`, it emits `ready` with `RunId`, `SessionIndex`, PID, `VersionBuild` and `Application.RecordingJournalFilename`. The journal name lets each session's failures be diagnosed in Revit's own journal. Precedent: Revit Batch Processor uses the same per-process environment-variable handoff and dormant add-in pattern on Revit 2025. Confirm it on 25.1.0.44.
- The Launcher accepts `ready` only if the PID is the process it started, the `Revit.exe` it launched has file version `25.1.0.44`, and the add-in-reported version values match the values fixed in Stage 1 (see "Version check"). Otherwise the session is `FailedToStart` and its models are not processed, with a reason.
- Start sessions staggered by default: start session k+1 after session k is ready or its readiness timeout elapses, with a minimum gap of a few seconds. Keep this configurable. No Autodesk guidance either way was found. Simultaneous starts can overlap on the licence check and sign-in, first-run `Revit.ini` creation, add-in loading I/O, and startup dialogs. Stage 1 decides whether a simultaneous start is safe.
- Prerequisites, checked or documented by the Launcher and the installer:
  - Revit 2025 has been started interactively at least once for this Windows user.
  - The user has answered «Всегда загружать» to Revit's unsigned add-in prompt once, because the add-in ships unsigned (decision 27). Otherwise every parallel process blocks on that modal dialog before the add-in can run.
- Sessions never communicate with each other. Each writes only its own files. The Launcher only reads them, so no sockets, HTTP server or database are needed.
- Revit API events are per process, so isolation between processes mainly means no global UI automation and no shared mutable files.
- Failure isolation: a session that waits for the user, fails or exits never blocks the others. The Launcher detects process exit separately and marks that session's remaining models as not processed because of the interruption.
- Closing the Launcher does not stop sessions. Each session writes `session-<N>.result.json` at the end. The Launcher writes the combined `summary.json` and `summary.txt` when all sessions have finished. If the Launcher was closed, the per-session results are authoritative.

### Execution inside Revit

Identifiers in this and the next two sections come from desk research against the Revit 2025 API reference (revitapidocs.com/2025 mirrors RevitAPI 25.0.0.0; nothing is published per 2025.1), the Revit 2025 developer guide, The Building Coder and community add-ins. Every identifier must be confirmed by compiling against the 25.1.0.44 assemblies, and every behaviour by the Stage 1 proof of concept.

- **Open, save and next steps.** Run every model step inside `IExternalEventHandler.Execute(UIApplication)`, raised by `ExternalEvent.Create(handler).Raise()`. `OpenAndActivateDocument` "may not be called from inside an event handler". Autodesk (The Building Coder) confirms that External Events do not share that restriction.
- **Startup events.** `ControlledApplication.ApplicationInitialized` and `Idling` may only raise the first `ExternalEvent` and emit `ready`. Do not keep `IdlingEventArgs.SetRaiseWithoutDelay()` permanently: it pins a CPU core, which is costly with several Revit processes.
- **`Raise()` result.** It returns `Accepted`, `Pending`, `Denied` or `TimedOut`; log it and handle each. Revit runs external events only when no command or edit mode is active, so an open modal dialog naturally holds the queue.
- **Next step.** At the end of `Execute`, after the result is recorded, raise the event for the next step.
- **Stage 1 must confirm:** that an `ExternalEvent` raised from `ApplicationInitialized` executes on a freshly started Revit sitting on its Home screen without user input.
- **No transaction around open or save.** There must be no open transaction or transaction group during `OpenAndActivateDocument` or `SaveAs`/`Save`.
- **Single thread.** No Revit API calls from `Task.Run` or other background threads.
- **One model at a time.** Process exactly one model at a time per process, and guard against re-entrancy.
- **No timeouts.** A long Revit call or an open dialog is not a crash. Process exit is detected separately, and there is no kill-by-timer.

States:

- Run: `Preparing → InputValidated → PreChecked | PreCheckSkipped → Confirmed → Launching → Running → Completed | CompletedWithSkips | Interrupted`, or `Cancelled` before launch.
- Session: `Starting → Ready → Processing → Completed | Interrupted | FailedToStart`.
- Model: `Pending → CreatingLocal (local mode) → Opening → [AwaitingUser] → Saving → Done | Skipped(reason) | NotProcessed(interrupted)`.

### Model operations

**Paths.** Convert each line with `ModelPathUtils.ConvertUserVisiblePathToModelPath(string)`. The declared return type is `ModelPath`, so check `ServerPath == true` rather than casting. `ModelPathUtils.IsValidUserVisibleFullServerPath(string)` checks syntax only; the Launcher replicates that rule (see the list-file grammar). Log `CentralServerPath` and `ConvertModelPathToUserVisiblePath` for each model.

**OpenOptions common to both modes.**

- `Audit` = the run's Audit choice. Audit "will increase the time and memory required to open the file".
- `SetOpenWorksetsConfiguration(new WorksetConfiguration(WorksetConfigurationOption.CloseAllWorksets))` for `[1] «Редактируемые»`, or `OpenAllWorksets` for `[2] «Все»`. `CloseAllWorksets` closes every user workset regardless of owner or editability, and system worksets are always open. Neither deletes anything.
- Leave `AllowOpeningLocalByWrongUser` and `IgnoreExtensibleStorageSchemaConflict` false. The latter erases extensible-storage data when true.
- Never use `DetachFromCentralOption.ClearTransmittedSaveAsNewCentral`, which resaves in place.
- Open with `UIApplication.OpenAndActivateDocument(ModelPath, OpenOptions, detachAndPrompt: false)` so the document is visible in the UI. The cloud overload is not used.

**Exception mapping.** Map every exception to a `Пропускается` reason, leave Revit running, and continue with the next model.

- `CreateNewLocal` can throw:
  - `FileArgumentAlreadyExistsException` (target exists);
  - `ArgumentException` (not workshared, not saved in the current version, transmitted, invalid path, …);
  - `CentralModelAccessDeniedException`;
  - `CentralModelContentionException` ("locked by another user" / "being accessed by another client");
  - `CentralModelException` ("central model is missing");
  - `RevitServerCommunicationException`;
  - `RevitServerInternalException`.
- `OpenAndActivateDocument` can throw:
  - `OperationCanceledException` (cancelled by the user or by an event callback);
  - `CannotOpenBothCentralAndLocalException`;
  - `CorruptModelException`;
  - `WrongUserException`;
  - `CentralModelException`;
  - `FileArgumentNotFoundException`;
  - `InsufficientResourcesException`;
  - `RevitServerCommunicationException`.
- `CentralModelContentionException` is plausible with parallel sessions on one server. Retry it a bounded, configurable number of times (default 2, with a pause of tens of seconds), log every attempt, and only then skip. Stage 1 measures how often it occurs.

**Local mode** (`[1] - Создать новый локальный`):

1. `WorksharingUtils.CreateNewLocal(sourceServerPath, targetFilePath)`. It copies the central to a new local and does not open it. There is no overwrite parameter, and the target folder must already exist; the Launcher creates the run folder.
2. Open the local with `DetachFromCentralOption.DoNotDetach` and the common options.
3. Check the open document:
   - `IsWorkshared && !IsDetached`;
   - `GetWorksharingCentralModelPath()` is a server path equal to the source RSN path (case-insensitive). Guard the call with `IsWorkshared`, because it throws for non-workshared documents;
   - optionally `BasicFileInfo.Extract(localPath)` shows `IsLocal` and a `CentralPath` equal to the source.
   If a check fails, the model is `Пропускается` ("локальная копия не связана с исходной моделью"). The document stays open.
4. Save with `Document.Save(new SaveOptions())`. Success is the call returning without an exception; file size and timestamp are logged as evidence only. `Save` throws `CentralModelException` if the Revit username changed since the local was created.
5. Stage 1 confirms:
   - whether `Save` writes an unmodified document, and whether Audit marks it as modified;
   - whether `CreateNewLocal` and opening need the host in the workstation `RSN.ini`, as is reported for `Application.CopyModel`.

**Detach mode** (`[2] - Отсоединить от файла хранилища`):

1. Open the RSN `ModelPath` directly with `DetachFromCentralOption.DetachAndPreserveWorksets`, the common options and `detachAndPrompt: false`. Check `IsDetached && IsWorkshared`. `PathName` and `Title` are empty for a detached document, so the add-in builds the `<model>_отсоединено.rvt` path itself.
2. Save with `Document.SaveAs(targetPath, options)`, where:
   - `options = new SaveAsOptions { OverwriteExistingFile = false }`;
   - `options.SetWorksharingOptions(new WorksharingSaveAsOptions { SaveAsCentral = true, OpenWorksetsDefault = <see below>, ClearTransmitted = false })`.
   `SaveAsCentral` "must be true" for a detached model. Setting `ClearTransmitted` on a non-transmitted model throws.
3. `OpenWorksetsDefault` follows the run's choice **[Owner, decision 26]**: `[1] «Редактируемые»` → `SimpleWorksetConfiguration.AllEditable`, `[2] «Все»` → `SimpleWorksetConfiguration.AllWorksets`. The API default `AskUserToSpecify` is not used. In a fresh central nobody owns worksets, so `AllEditable` opens none.
4. After saving, check that the open document is no longer detached and that its central path is the new file. Revit 2025 help: locals of the old central cannot synchronise with the new one and vice versa, which is the required independence.
5. If the exact build needs an intermediate local copy, keep that step inside this operation; do not change the user scenario.

**Fallback.** `RevitServerTool.exe` 2025 `createLocalRvt` is a fallback only after a confirmed need. There is no automatic switching after an arbitrary exception. Check the owner of the resulting local and that the Revit user can open it. Never copy Revit Server internal folders.

**Links** load normally: no forced loading, re-pathing or copying.

**Version check.** It is not documented which string `Application.VersionBuild` returns on 25.1.0.44: possibly `25.1.0.44`, `20240516_1515(x64)` or the same as `VersionNumber`.

- The Launcher checks the `Revit.exe` file version (25.1.0.44) before launch.
- The add-in reports `VersionNumber`, `SubVersionNumber` and `VersionBuild` in `ready`.
- The expected add-in-side value is fixed after Stage 1.
- `RevitProductUtility.GetAllInstalledRevitProducts` was fixed only in 2025.1, so do not rely on it alone.

### Messages and errors (ТЗ section 9)

**Mechanisms.**

- `UIControlledApplication.DialogBoxShowing` (`DialogBoxShowingEventArgs`; subclasses `TaskDialogShowingEventArgs` and `MessageBoxShowingEventArgs` with `Message`) for dialogs. Match on `DialogId`, never on the localised text. `OverrideResult(int)` returns whether the code was accepted; log it. No document may be modified or saved inside this handler.
- `Application.FailuresProcessing` (`FailuresProcessingEventArgs`, `FailuresAccessor`) for model failures and warnings:
  - `GetFailureMessages()`, `FailureMessageAccessor.GetFailureDefinitionId()` and `GetSeverity()`;
  - `DeleteWarning` (warnings only), `SetCurrentResolutionType` + `ResolveFailure`;
  - `SetProcessingResult`: `Continue` after dismissing warnings, `ProceedWithCommit` after resolving errors.
  - `ResolveFailure` throws on a third attempt with the same type; guard against loops.

**Candidate identifiers for the three agreed responses** (desk research; confirm each on 25.1.0.44 with the Russian UI and real test models; screenshots are not identifiers):

1. «Один или несколько опорных элементов размеров сейчас некорректны» → «Удаление опорных объектов».
   - Candidate: `BuiltInFailures.DimensionFailures.DimensionReferencesInvalid` ("One or more dimension references are or have become invalid") through `FailuresProcessing`.
   - Resolution: look up the definition with `Application.GetFailureDefinitionRegistry().FindFailureDefinition(id)` and pick the resolution type whose `GetResolutionCaption` is the agreed button (candidates: the default resolution or `DeleteElements`).
   - Severity on open (error or warning) is unknown.
2. «Необработанные ссылки» → «Игнорировать и продолжить открытие проекта». Candidate: `DialogId` `TaskDialog_Unresolved_References`, answered with `OverrideResult(1002)`. Community journals list `1001` = Manage Links and `1002` = Ignore and continue. Confirm the button order in a 25.1 journal before relying on it.
3. «Для экземпляра связи требуется просмотр координаций» → «ОК». Candidate: `BuiltInFailures.LinkFailures.LinkInstanceNeedsReconcile` ("Instance of linked .rvt file needs Coordination Review"), a warning answered with `DeleteWarning` and `Continue`.

**Pitfalls.**

- Open-time warnings that no `FailuresProcessing` handler deals with reportedly surface as `DialogId` `Dialog_Revit_DocWarnDialog`. Answering that dialog with `OverrideResult` reportedly cancels the open (`OperationCanceledException`). Never answer it automatically: handle known warnings in `FailuresProcessing`, and leave the dialog to the user for anything unknown.
- It is not documented whether open-time failures reach `FailuresProcessing` for documents opened through `OpenAndActivateDocument` inside an `ExternalEvent`. Community tools rely on it. This is a must-verify Stage 1 item. A message delivered by neither mechanism is handled as unknown.
- Act only while this session has an operation in progress, and only on failures of the document being opened or saved. Previously opened documents in the same process are left alone.

**Rules file.** Rules live in a data file (JSON) loaded at session start. Each rule names:

- a mechanism (`dialog` / `failure`);
- an exact identifier (`DialogId`, or the `FailureDefinitionId` GUID);
- an action: `overrideResult:<code>`, `deleteWarning`, or `resolve:<FailureResolutionType>`;
- whether to log it.

Never delete all warnings unconditionally. Matching on a window title alone is forbidden.

**Unknown messages.** If a mechanism or identifier is ambiguous, treat the message as unknown. For an unknown message the add-in:

- takes no action;
- logs the `DialogId` or `FailureDefinitionId` GUID, the severity, the message text and the context, in a form that can be copied into the rules file;
- emits `AwaitingUser`, and the Launcher shows «Ожидает ответа пользователя».

Other sessions continue. After the user answers, the current operation continues, or the model is `Пропускается` if the user cancelled the open (`OperationCanceledException`).

**Save errors.** The add-in reports a save error as «Пропускается: <имя модели> — ошибка сохранения: <причина>», leaves the unsaved document open and continues with the session's next model. An unsaved document is never closed automatically.

**End of queue.** When a session's queue ends, its rule handlers are unregistered.

**Forbidden.** Global `SendKeys`, coordinate clicks, unscoped window enumeration. If a required message cannot be handled through the API, document the limitation and evaluate options before choosing an implementation.

### Logs and progress (ТЗ section 10)

- Before the run folder exists, log to `fallbackLogFolder\<RunId>.log`, then continue in the run folder and record where the early log is.
- `_logs` contents: `run.log`, `list.txt` (original bytes), `run-plan.json`, `session-<N>.manifest.json`, `session-<N>.events.jsonl`, `session-<N>.log`, `session-<N>.result.json`, `summary.json`, `summary.txt`. All text is UTF-8.
- Events are flushed per write. A completion event is written only after the operation has actually completed.
- Console line format: `[Сеанс N] i/n <модель> — <статус>`. Statuses: «Открывается», «Сохраняется», «Готово», «Пропускается», «Ожидает ответа пользователя».
- Summary counters per session and in total: listed, saved, skipped, not processed because of an interruption, with reasons. A file on disk is not proof of a successful save.
- After all sessions finish, the Launcher prints the totals and waits for a key press.

## Traceability

| ТЗ v1.1 | Plan section | Stage | Acceptance |
| --- | --- | --- | --- |
| 4 List file | List file | 2, 3 | П01, П02 |
| 5.1 Pre-check | Revit Server pre-check | 0, 3 | П03, П04, П16 |
| 5.2 Summary | Summary and confirmation | 3 | П05 |
| 6 Folders and names | Run, naming and output | 2, 4 | П11 |
| 7 Model rules | Model operations | 1, 4 | П06–П09, П12 |
| 8 Parallel sessions | Sessions, handoff and isolation | 1, 4 | П10, П17, П18, П19 |
| 9 Messages and errors | Messages and errors | 1, 5 | П13–П16 |
| 10 Logs and progress | Logs and progress | 5 | П18 |
| 11 Delivery | Stage 6 | 6 | — |

## Work sequence for coding agents

### Stage 0 — Environment check

Read ТЗ v1.1, this plan and `CAVEATS.md`. Record the actual paths to `Revit.exe`, `RevitAPI.dll` and `RevitAPIUI.dll`, the .NET SDK, and that the build is 25.1.0.44. Without changing anything on the server, confirm read access to the test folders through `RSN://` and through the Admin REST API, including the endpoint URL, path encoding, headers and the not-found response for a missing model and for a missing folder. Record the server version, Accelerator use, licence type, installed RAM, and third-party add-ins. Check whether three Revit 2025.1 processes can run at the same time under the user's licence. For a named-user licence, Autodesk support says several sessions on one device use no extra licence (medium confidence; the article was read only through a search snippet). For a network licence, check with `lmstat` whether several processes take one seat or several; this depends on `DUP_GROUP`.

REST checklist, recording request lines and responses:

- `serverProperties` returns 200 on each host;
- the IIS application name and whether anonymous access is allowed;
- the response for a missing model and for a missing folder (`contents`, and optionally `directoryInfo` and `modelInfo`);
- whether `|` is accepted raw and as `%7C`, with and without a leading `|`;
- case-insensitivity of names;
- names containing `+`, `&`, `%`, `#`, and a long Cyrillic path near the 260-character URL-segment limit of http.sys;
- whether the headers are mandatory;
- HTTP reachability of the Host from the workstation when an Accelerator is configured;
- the `RSN.ini` location.

Also obtain `Revit Server REST API Reference.pdf` from the Revit 2025 SDK, if it is still shipped, and record what it says about endpoints and status codes.

Result: `docs/environment.md` with verified facts, and a separate list of anything missing. Do not change server configuration based on assumptions.

### Stage 1 — Proof of concept on the target build

Build a minimal diagnostic add-in and verify the following on one model:

- a local copy and a detach-and-preserve copy;
- all user worksets closed and all open;
- Audit;
- the document stays available in the UI.

Then open two models sequentially in one process and leave both open. Capture the identifiers and available actions of the three known messages. Check how the queue interacts with a manual answer to an unknown message and with a failed save of an already open document. Check two models linked to each other with all worksets open.

Must-verify list. Every item gets a recorded answer in `docs/revit-api-findings.md`.

- Every API identifier in "Execution inside Revit", "Model operations" and "Messages and errors" compiles against the 25.1.0.44 assemblies.
- An `ExternalEvent` raised from `ApplicationInitialized` executes on a fresh Revit at the Home screen without user input. Record what `Raise()` returns.
- `CreateNewLocal`:
  - which exception it throws for an existing target;
  - whether it creates a missing folder;
  - whether the local's central path is the RSN model, and that synchronising a test change reaches the test central;
  - whether `RSN.ini` must list the host.
- Whether `Save` on an unmodified local writes, and whether Audit marks the document as modified.
- Detach:
  - the open from RSN works with `detachAndPrompt: false` and no prompt;
  - `CloseAllWorksets` is honoured;
  - after `SaveAs` the open document is the new central;
  - `OpenWorksetsDefault` is stored as `AllEditable` or `AllWorksets`.
- Open-time failures reach `FailuresProcessing` for documents opened inside an `ExternalEvent`.
- The real `FailureDefinitionId`, severity and resolution caption of the dimension-reference message, and the resolution type behind «Удаление опорных объектов».
- `TaskDialog_Unresolved_References` and the code `1002` in the Russian UI, checked through a journal of a manual open with a missing link.
- Whether the coordination-review warning arrives only as a failure, and that `DeleteWarning` suppresses it.
- What `Dialog_Revit_DocWarnDialog` does in practice.
- The actual values of `VersionNumber`, `SubVersionNumber` and `VersionBuild`, and what `Application.Username` returns when signed in with an Autodesk ID.

Parallel proof of concept: a throwaway launcher starts two, then three, Revit processes, each with its own manifest and two models. Verify:

- the environment-variable handoff reaches the add-in;
- a manually started Revit stays dormant;
- the handshake carries PID and build;
- staggered and simultaneous starts both behave correctly;
- each process acts only on its own messages;
- the unsigned add-in prompt and its «Всегда загружать» answer behave correctly across processes;
- the effect of `/nosplash` and `/language RUS`;
- the last-closing process rewriting `Revit.ini` (recent files and options) is noted;
- server and Accelerator load during concurrent `CreateNewLocal` calls, and how often `CentralModelContentionException` occurs;
- peak working set and private bytes per process are measured for an empty Revit, then for the largest test model with all user worksets closed and with all open. Autodesk's rule of thumb is about 20 times the compacted central size, with 16 GB recommended.

Result: a working prototype and `docs/revit-api-findings.md` with real logs, the chosen calls and identifiers, and the stagger decision. An unconfirmed operation does not close a risk. UI or packaging work is no substitute for this stage.

### Stage 2 — Solution structure and independent logic

Create the projects, the contracts, and the interfaces for the server client and the Revit operations. Implement and test:

- the list-file grammar, against both `examples/` files;
- normalisation and duplicate detection with line numbers;
- the fixed run timestamp, run-folder naming and its `_02` suffix;
- output filenames and collision suffixes;
- rendering of the summary text;
- status transitions.

Tests must not depend on a production Revit Server.

Result: a reproducible build and meaningful automated tests.

### Stage 3 — Launcher input, pre-check and confirmation

Implement the Russian prompts exactly as in ТЗ section 5, the output-path writability check, the REST pre-check with the Missing/Unverified handling, the summary, the threshold warning and the confirmation. Revit must not start on any invalid input, any `Missing` result, `[3]`, or `[2] - Нет`.

Result: a user can walk through all prompts and gets a correct session plan. Invalid input never launches anything, and cancelling never creates a run folder.

### Stage 4 — Multi-session launch and per-session queue

Implement manifests, process launch with staggering, handshake and PID/build validation, monitoring of process exit, and the `ExternalEvent` queue that uses the operations confirmed in Stage 1. Add the never-overwrite check and verification of the central path or independence where the API allows it.

Result: every group is processed strictly sequentially in its own process. Sessions run in parallel. Other Revit processes receive nothing. All successfully processed documents stay open, and a save error shows «Пропускается» and continues with the next model.

### Stage 5 — Rules, logs and summary

Move the verified handlers of the three messages into the rules file and engine. Make unknown messages manual, logged with identifiers, and visible as «Ожидает ответа пользователя». Add the per-session JSONL events, the text logs, per-session results, the combined summary, and interruption marking.

Result: every automatic response is explained by a log entry. Run state does not depend on the Launcher window being open. After a session finishes, no automatic handler interferes with further work in that Revit.

### Stage 6 — Installation and transfer

Prepare a per-user add-in installation for Revit 2025, the launcher `.bat`, example settings, example rules, an example list file, and uninstall that removes only the tool's own files. Other `.addin` files and settings must survive. Verify on a second workstation with the same build, following the instructions without editing source.

- Set `AllowLoadIntoExistingSession` to false in the manifest, so installing does not inject the add-in into Revit sessions that are already running. Confirm the exact tag spelling and value on 25.1: the developer guide and the API remarks spell it differently.
- Install and uninstall only while no Revit 2025 process is running; loaded assemblies are locked.
- The organisation has no code-signing certificate **[Owner, decision 27]**. The add-in ships unsigned. The installation instructions therefore include one manual Revit 2025 start after installation, in which the user answers «Всегда загружать». The install path and `AddInId` stay stable across versions so that the answer remains valid. The Launcher's prerequisites text repeats this.

Result: a versioned release folder or archive with source, build, installation and user instructions (the user guide in Russian), with dependencies and limitations stated precisely.

### Stage 7 — Acceptance preparation

Map the implementation to П01–П19 of ТЗ v1.1. List implemented functions, confirmed integration checks and remaining limitations. Build a reproducible release candidate with a version number, and keep the actual development results for the acceptance protocol.

Result: an acceptance candidate. The formal protocol, its execution and the acceptance verdict are a separate agreed step and are not declared done because a build succeeded.

## Order and limits of parallel development

Stages 0–1 come first. Once the Revit operations are confirmed and the contracts are fixed, Core, Server and Launcher can be developed independently. The Revit queue and the message rules must be integrated together so that nothing competes to control one process. Never open models in parallel inside one Revit process. Parallelism exists only between processes.

When handing a task to an agent, specify the module, the allowed files, the input contracts and the expected result. After each stage, record the changed files, the checks run and the limitations. Never present unit-test results as proof that the Revit API works.

## Official references

- [Revit 2025 and Revit Server 2025 system requirements](https://www.autodesk.com/support/technical/article/caas/sfdcarticles/sfdcarticles/System-requirements-for-Revit-2025-products.html) — client/server separation and RAM guidance.
- [Revit 2025 Developer Guide — Opening a Workshared Document](https://help.autodesk.com/cloudhelp/2025/ENU/Revit-API/files/Revit_API_Developers_Guide/Advanced_Topics/Worksharing/Revit_API_Revit_API_Developers_Guide_Advanced_Topics_Worksharing_Opening_a_Workshared_Document_html.html) — creating a local from Revit Server, workset configuration, REST access. The sample's old service version and recursive traversal must not be copied literally.
- [Revit Server Model Creation Command-Line Utility 2025](https://help.autodesk.com/cloudhelp/2025/ENU/Revit-Collaborate/files/GUID-77F62A96-8A61-4539-9664-0DD0AB08B6ED.htm) — the standard fallback for creating a local.
- [Autodesk — Migrating from .NET 4.8 to .NET Core 8](https://blog.autodesk.io/migrating-from-net-48-to-net-core-8/) — Revit 2025 platform.
- [Autodesk — Idling Enhancements and External Events](https://blog.autodesk.io/idling-enhancements-and-external-events/) — valid context for opening and activating documents. Final confirmation happens on Revit 2025.1 and that build's local documentation.
