# AGENTS.md

## Project purpose

This repository is a requirements and handoff package for `revit-batch-script`. The eventual tool reads a text file that lists Revit Server models, starts one dedicated Autodesk Revit 2025.1 process (build 25.1.0.44) per group of models, opens each group's models sequentially in its own process, and saves the results to a user-selected folder. It is intended for migration to another coding platform, so this file records the decisions and context behind `PLAN.md`.

## Current state

The .10 detached SaveAs-failure gate is now native-verified by 6f252a37fcfd40f1b10a2f76ff922a86, PID 10944. Real SaveAs throws Autodesk.Revit.Exceptions.FileAccessException (COleException 0x80030005) at the owned directory collision, without SaveAs UI. Completed ownership-checked cleanup reports no unexpected output/errors. The first detached document stays open/modified/API-writable with relative PathName; retained Document identity is confirmed. The next callback saves model two in 6,072 ms, then guarded RelinquishOwnership returns in 203 ms and leaves its closed user sets ownerless/noneditable. Separate diagnostic passed=true and queue sequenceIncomplete agree across evidence/events/result. Exact package/API/installed hashes, 15/34/5 contiguous streams and all 468,331 raw journal bytes/hash match. RVT bytes/post-exit sidecar are absent; no independent content/hash or observed exit-code claim. Both bounded local/detach failure gates now pass; do not repeat them. Full П15, stored defaults and remaining linked/background/parallel/acceptance gates stay open. No executable fix/rebuild is indicated. See `docs/field-test-2026-10-18-saveas-failure11.md` and `АНАЛИЗ испытаний 2026-10-18_11.txt`.

The .9 local Save-failure gate is now native-verified by b3292cb7584344b5b9e92965390e86f0, PID 12264. Real Document.Save throws Autodesk.Revit.Exceptions.InvalidOperationException (read-only file), without Save UI; original attributes restore and recorded before/after RVT hashes agree. The first document stays open/API-writable, the next callback saves model two in 996 ms, and both remain open/unmodified with their correct RSN centrals. Diagnostic passed=true stays separate from sequenceIncomplete; 15/34/5 contiguous streams, exact build/API/installed-module hashes and full raw journal hash agree. This TXT does not contain the later actual exit sidecar; ExitCode 1 is prescribed, not separately observed here. No model edit was injected, and RVT bytes were not returned for independent rehash. Do not repeat the successful local-failure gate. The subsequent .10 field run now also verifies detached SaveAs failure via the planned output-directory collision. Full П15, edited-document recovery, stored defaults and later linked/background/parallel gates remain open. See `docs/field-test-2026-10-18-save-failure10.md`. No executable fix/rebuild is warranted by this evidence-only review.

The .8 two-model sequential local Probe is now field-verified by run 5df0394149d44c9ca8b69b0b24bd98b1, PID 11520. Two Accepted ExternalEvent callbacks save Test_S1/Test_S2 in order with Audit=false and closed user worksets; both documents remain open/unmodified with correct RSN centrals. Test_S2's TaskDialog_Unresolved_References pauses for a manual 1002 answer, then resumes successfully. Contiguous 15/33/4 streams, all six API pairs, final checkpoint/result/documents, exact package/API/module hashes and full journal raw SHA-256 agree. This is one successful two-model job, in addition to eight earlier one-model Probes. The reported ExitCode 0 without the previous sharing warning gives positive wrapper evidence for this launch. Do not repeat the happy path. The subsequent .9 run now confirms controlled local Save failure and continuation; the subsequent .10 run also confirms detached SaveAs failure; other gates remain pending. Stored defaults, remaining variants and later parallel/full stages remain pending. See `docs/field-test-2026-10-18-sequence9.md` and `docs/sequential-probe.md`.

A diagnostic pilot (0.1.0) implements environment collection, one-model Probe, independent TXT export, remembered output roots and detached-result verification. Requirements are v1.3. Eight Probes now succeed. Both Audit=false detached branches have native evidence: .6 verifies the earlier closed-workset result; .7 Probe 7bdee1a0 and verification 122bd8d5 confirm all-open SaveAs, guarded ownership release in 199 ms, exact empty owners/noneditable state, independent central paths and all 248+1 UniqueIds. The actual returned RVT hash matches the verification's initial/final hash. Do not repeat those completed manual/content tests. Stored UI defaults, audited verification, other models and later sequential/parallel stages remain separate gates. See `docs/field-test-2026-10-18-all-open8.md`.

Sequential happy-path evidence uses .8 / 7dd9ef91d4d6; controlled local-failure evidence uses .9 / 5446db82d09d (51 independent groups at package build). Detached-content evidence remains on .6/.7, not a detached-content test of .9. The combined Windows TXT includes original Probe metadata/events and its closing journal plus the verification journal. Background inspection closes its own documents; an empty Revit application remains open normally. Terminal result can arrive before the console prints all events, so use stored completion/close events and result rather than the last displayed line. Ordinary Probe still leaves its document available. Geometry/parameters and stored UI defaults are outside the inspection scope.

Round eight exposes a post-completion CMD sharing warning. Likely cause: Start.cmd reopens boot.log to append ExitCode while Revit/a descendant retains inherited stderr (descendant DevTools output is present in that boot log). The precise holder was not traced. Bootstrap-only fix writes status to boot.log.exit.txt and console; emergency collection includes it. This is delivered separately to preserve verified .7 EXE/add-in; no native reinstallation or successful model rerun is needed. CMD/Wine is unavailable here, so initial validation was review/packaging only. The subsequent .8 sequence console now reports ExitCode 0 without that warning; precise handle ownership and wider wrapper coverage remain unverified. Full batch processing and П01–П19 remain incomplete.

Operator handoff: the owner explicitly reports no working knowledge of Revit. Use exact Russian window/control names and identify the object of each instruction (for example, name both workset rows rather than saying "open both"). Do not ask the owner to assess geometry or perform expert model comparisons. Prefer a diagnostic command producing TXT; manual screenshots/steps should be short and necessary, with unfamiliar terms explained. The round-six manual reopen/loading/view-access sequence is complete and needs no repeat.

## Document map

| File | Role | Language |
| --- | --- | --- |
| `Техническое задание — пакетное открытие моделей Revit 2025 v1.3.txt` | Current requirements: diagnostic milestone and remembered output root. Authoritative. | Russian |
| `Техническое задание — пакетное открытие моделей Revit 2025 v1.2.txt` | Previous requirements, preserved as history. | Russian |
| `Техническое задание — пакетное открытие моделей Revit 2025 v1.1.txt` | Previous requirements, preserved as history. | Russian |
| `Пересмотр решений v1.2.txt` | Diagnostic milestone and owner answers of 16 October 2026. | Russian |
| `Пересмотр решений v1.3.txt` | Remembered-folder request and second field review. | Russian |
| `ИНСТРУКЦИЯ диагностика.txt` | Installation, tests, TXT return and limitations of the pilot. | Russian |
| `Пересмотр решений v1.1.txt` | Review of v1.0 decisions and the v1.1 changes for the repository owner | Russian |
| `README.md` | Repository index for people | Russian |
| `PLAN.md` | Architecture and work sequence for coding agents | English |
| `AGENTS.md` (this file) | Context, decision history, handoff rules | English |
| `CAVEATS.md` | Internal caveats and technical risks | English |
| `docs/desk-research-v1.1.md` | Desk research (REST API, parallel processes, Revit API identifiers) with sources and confidence. Unverified candidates, not findings | English |
| `docs/` (other files) | Findings recorded during implementation (`environment.md`, `revit-api-findings.md`, …) | English |
| `examples/Revit_Batch_customer-example.txt` | The customer's example from ТЗ section 4.1 (production paths; parser fixture for the 3/4/2 grouping; not opened in tests unless the customer allows it for П19, local mode only) | Data |
| `examples/Revit_Batch_acceptance-test.txt` | Input of test example 12.2 | Data (comments in Russian) |
| `examples/Revit_Batch_parser-edge-cases.txt` | Parser fixture for П01 (grouping, comments, quotes, `\`, case); the expected result is in its header comments | Data (comments in Russian) |
| `examples/Revit_Batch_parser-errors.txt` | Parser fixture for П02 (line errors and duplicates); the expected errors are in its header comments | Data (comments in Russian) |
| `Скрипт для открытия файлов.docx` | Customer answers and screenshots (historical input) | Russian |
| `Скрипт для открытия файлов_Изменение выбора файлов.docx` | Customer change request of October 2026 (historical input) | Russian |
| `Техническое задание — пакетное открытие моделей Revit 2025.docx` | ТЗ v1.0, superseded by v1.1 (historical) | Russian |

### Language rule (decided by the repository owner, 3 October 2026)

- Anything the customer or the repository owner reads is written in Russian. That covers the specification, the decision review, the README and the future user guide.
- In those Russian documents, keep the English names of programs, APIs, components and identifiers untranslated, for example Revit, Revit Server, REST API, Audit, Launcher, add-in, RSN, `CloseAllWorksets`.
- Documentation for agent-driven development is written in English. That covers this file, `PLAN.md`, `CAVEATS.md` and `docs/`.
- User-facing strings in the tool (prompts, statuses, messages) are Russian. Strings that the ТЗ gives are used verbatim (`<...>` marks substituted values). Messages whose text the ТЗ does not give are written by the implementer in Russian in the same style, always with a reason, and listed in the user guide (ТЗ preamble). English documents quote Russian strings verbatim.
- The ТЗ is kept as a plain-text `.txt` file without Markdown syntax (repository owner, 3 October 2026, for ТЗ v1.1). Issue later ТЗ versions as new `.txt` files too, unless the owner decides otherwise.

## Decision history

### v1.0 decisions (18 September 2026) and their current status

1. **Partly superseded by 13 and 15.** The original request was for a script that asks for an `RSN://` folder, opening mode, Audit, workset behavior, and output folder; lists only models directly in the selected server folder; opens selected models sequentially in one Revit; leaves opened documents available; and allows work in other Revit sessions. Still valid: the mode/Audit/worksets/output prompts, sequential opening inside a Revit process, opened documents stay available, other Revit sessions stay usable. Replaced: the folder prompt and folder listing (13) and the single Revit process per run (15).
2. **Unchanged.** Target is Revit 2025 only; exactly Revit 2025.1, build 25.1.0.44.
3. **Unchanged; labels changed by 22.** Workset option 1 always closes all user-created worksets. This is a loading state, not deletion of worksets or their elements. Option 2 opens all user-created worksets.
4. **Unchanged.** Links follow normal Revit behavior. The tool must not force-load every link, copy linked files, or rewrite link paths.
5. **Unchanged.** Detach must preserve worksets. The saved result must be a new independent central file, not a plain non-workshared RVT and not a file still synchronized with the original Revit Server central model.
6. **Superseded by 16.** A user-selected output root still applies to both modes, but the run-folder name is no longer derived from the server path.
7. **Unchanged; extended by 18.** Local filenames use the source filename plus the Revit username, with the Windows username as a fallback. Detached filenames use the `_отсоединено` suffix.
8. **Superseded by 13 and 14.** Models are no longer sorted by name, and there is no exclusion-by-number step.
9. **Amended by 15.** Every run starts new Revit processes, one per group. No previously running Revit is used. Other Revit processes must not receive commands or automated dialog responses, and this now also applies between sibling sessions of the same run.
10. **Unchanged; scope refined by 24.** Three known messages have agreed responses: remove invalid dimension references; ignore unavailable links and continue; confirm the coordination-review warning («Для экземпляра связи требуется просмотр координаций»). Unknown dialogs pause processing for manual handling.
11. **Unchanged.** If saving a model fails, the model is marked `Пропускается` with the reason and that session's queue continues. An unsaved document must not be silently closed or counted as successful.
12. **Unchanged; extended.** The first implementation priority is a real proof of concept on the exact Revit build and a test Revit Server, before polishing the launcher or packaging. The proof of concept now includes two parallel Revit processes.

### v1.1 decisions (3 October 2026)

Source tags: **[CR]** the customer change request DOCX; **[Owner]** an explicit answer from the repository owner; **[Default]** a default the agent proposed to the owner without objection.

13. **[CR]** Input is a text file of full `RSN://<server>/…/<model>.rvt` paths, which may come from different folders. Paths on different servers in one file are also accepted; that is an agent inference from the full-path format, not stated in the CR (decision 36). The prompt is «Выберите файл со списком файлов:». The folder-browse mode is removed **[Owner]**.
14. **[CR]** Blank lines separate groups; consecutive blank lines collapse **[Default]**. The order within a group is exactly the file order, with no sorting **[Default]**. Full-line `#` comments are allowed and do not affect grouping **[Owner]**. Encodings: UTF-8 with or without BOM, UTF-16 with BOM, with a Windows-1251 fallback **[Default]**. Surrounding double quotes are stripped **[Default]**.
15. **[CR]** Each group runs in its own new Revit process. Processes run in parallel; models within a process are handled sequentially.
16. **[CR]** The run folder is `Revit_Batch_<yyyy.MM.dd.HH.mm.ss>` under the output root, and results from all sessions go flat into its root. The `_02` suffix applies if the folder exists (carried over from ТЗ v1.0, not from the CR). Logs go into a `_logs` subfolder **[Default]**.
17. **[Owner]** A duplicate RSN path anywhere in the file is an input error: line numbers are shown and the file prompt repeats.
18. **[Owner]** When different source paths produce the same output filename, later ones get `_02`, `_03`, … before `.rvt`, in file order. The suffixes are assigned before launch.
19. **[Owner]** Before launching Revit, the Launcher pre-checks every listed model's existence through the Revit Server Admin REST API, listing each folder that contains listed models once and never descending into subfolders. Ancestor folders are listed upwards (one request per level, up to the server root) only to confirm a folder that returns not-found; see decision 31.
    - Missing models: the file is rejected and the prompt repeats **[Owner]**.
    - REST service unreachable: the user chooses `[1]` retry, `[2]` continue without the check, or `[3]` cancel **[Owner]**.
20. **[Owner]** When the session count exceeds a configurable threshold (default 4), the summary shows a warning. There is no hard limit.
21. **[Owner]** Before launch, the tool shows a summary of sessions, models and output names and asks «Начать обработку?» with `[1] - Да` / `[2] - Нет`. The answer `[2]` launches nothing and creates no folder.
22. **[CR]**/**[Owner]** The workset prompt uses the customer's labels again: `[1] - Редактируемые` (behaviour = close all user worksets, decision 3) and `[2] - Все`. ТЗ v1.0 had renamed them.
23. **[Owner]** The documentation language rule is the one under "Document map" above, including the rule that the ТЗ is a plain `.txt` file.
24. **[Default]** An unknown dialog pauses only the session it appears in; other sessions continue. The Launcher shows that session as «Ожидает ответа пользователя». Console progress lines are prefixed `[Сеанс N]`.
25. **[Default]** The message rules live in a data file and unknown messages are logged with their identifiers, so new rules can be added without code changes. This serves the customer's note that new warnings will appear and must be added later.
26. **[Owner]** In detach mode the new central's default open-worksets setting (`WorksharingSaveAsOptions.OpenWorksetsDefault`) follows the run's choice: `[1] «Редактируемые»` → `AllEditable`, `[2] «Все»` → `AllWorksets`. The API default `AskUserToSpecify` is not used.
27. **[Owner]** The organisation has no code-signing certificate. The add-in ships unsigned. The installation instructions include one manual Revit 2025 start, in which the user answers «Всегда загружать». The install path and `AddInId` must stay stable across versions (a technical consequence added by the agent, not part of the owner's answer; ТЗ section 11 now states it).
28. **[Default]** Follows decision 2. Before the first prompt the Launcher checks the `Revit.exe` file version. If it is not 25.1.0.44 or Revit 2025 is not found, it prints «Требуется Revit 2025.1 (сборка 25.1.0.44); найдено: <версия или «не установлен»>.» and exits without starting Revit (ТЗ section 2, П17).
29. **[Default]** Closing the Launcher window or Ctrl+C after confirmation (ТЗ sections 8 and 10.3, П18). The run plan (`run-plan.json`) is written to `_logs` before the first process starts. Running sessions continue. Sessions not yet started are never started, and their models are not processed with the reason «сеанс не запущен: окно Launcher закрыто». The combined summary exists only if the Launcher stays open; otherwise the per-session result files are authoritative. A session that crashes while the Launcher is closed has no result file, and its models without «Готово» count as not processed (interruption).
30. **[Default]** Staggered start (ТЗ section 8). The next session starts after the previous one reports ready, or after a configurable readiness timeout (`sessionReadinessTimeoutSeconds`, suggested default 180), with a minimum gap of a few seconds. For each start the Launcher prints «[Сеанс N] Revit запущен, PID <номер>».
31. **[Default]** Refines decision 19. A not-found response for a folder that contains listed models is overloaded (wrong service year, IIS request filtering), so only to confirm that the folder is really missing the Launcher lists its ancestors upwards, one request per level up to the server root; it never descends (ТЗ 5.1, П03). Folder and model names are compared case-insensitively. When results are mixed, `[2]` skips only the models that could not be verified, and the summary line is «Наличие моделей на сервере: проверено», «Наличие моделей на сервере: не проверено (пропущено пользователем)» or «Наличие моделей на сервере: проверено частично (<сервер> — проверено; <сервер> — пропущено пользователем)» (ТЗ 5.2). `[1]` re-reads the settings file (ТЗ 5.1).
32. **[Default]** Status vocabulary and message policy. Model statuses: «Ожидает», «Открывается», «Сохраняется», «Готово», «Пропускается», «Ожидает ответа пользователя», «Не обработана: <причина>». Session statuses: «Запускается», «Готов к работе», «Завершён», «Прерван: <причина>», «Не запущен: <причина>» (ТЗ 10.2). The save-error console line is «[Сеанс N] i/n Пропускается: <имя модели> — ошибка сохранения: <причина>» (ТЗ 9.2). Message texts not given in the ТЗ follow the language rule above.
33. **[Default]** Result path length is checked at step 5 against a configurable limit (`maxResultPathLength`, default 250, fixed after Stage 1), including Revit's `<file>_backup` folder; local mode estimates with the Windows username; a runtime overflow gives «Пропускается» (ТЗ 6.4, П11).
34. **[Default]** Serves decision 26. The new central is expected (not verified) to have no user worksets owned by anyone. Stage 1 checks the owners after `SaveAs` with `SaveAsCentral = true`. If they turn out owned by the saving user, the add-in relinquishes them right after `SaveAs` (candidate API: `WorksharingUtils.RelinquishOwnership` with `RelinquishOptions` and `TransactWithCentralOptions`; verify in Stage 1) (ТЗ section 7, П07).
35. **[Default]** A test-only fault injection setting (`testFaultInjection.saveFailureLine`, a list-file line number) makes the save of one listed model fail for П15. It is unset by default and logged prominently when active (ТЗ П15).
36. **[Default]** Several Revit Servers may appear in one list file, and each is pre-checked separately with its own REST endpoint (ТЗ 4.2, 5.1, 11). This came from the agent, not from the CR (see decision 13).

Plan-level design choices (not user requirements, revisable after Stage 1 findings): file-based handoff (manifest + JSONL events); per-session result file format; staggered start as such (ТЗ section 8 allows it but does not require it; if it is kept, decision 30 applies). The Launcher being closable without stopping sessions, with per-session logs and result files in `_logs`, is a ТЗ v1.1 requirement (section 8, tested by П18), so changing it requires a new ТЗ version.

## Required working assumptions

### Owner answers of 16 October 2026

37. [Owner] First handoff is a diagnostic ZIP, followed by owner-run tests and TXT return before the full batch workflow.
38. [Owner] The workstation is in a different network accessible only to the owner; it has internet egress. This is not an air-gapped deployment. Manual ZIP/TXT transfer is the initial workflow; no upload service is needed.
39. [Owner] Windows build 19045.6456; Russian Revit 2021 (21.1.21.45) and 2025 (reported 25.1.044); 32 GB RAM. Revit 2021 remains out of implementation scope. Supplied 2025 RevitAPI/RevitAPIUI file versions are verified as 25.1.0.44.
40. [Owner] Server names: `revit`, `revit.vertikal.local`, `192.168.0.99`. Host vs Accelerator roles, REST endpoint/authentication, and runtime reachability remain unverified. A UNC name is not an RSN model path.
41. [Owner] Users have local admin rights and can answer UAC prompts; normal per-user installation should not elevate. Source DLL archives are private compile inputs outside Git and release ZIPs.
42. [Owner] Full paths, names and journal information may be returned in diagnostic TXT with no size restriction; credentials and session tokens are still excluded. GitHub delivery uses a `codex/` branch, draft PR and downloadable ZIP.
43. [Owner] Test models are available. The change-request DOCX contains the production example; dedicated `RSN://revit/Test/...` fixture paths are listed in the consolidated specification. The pilot defaults to a dedicated test path and never automatically opens the production example.

44. [Owner] Remember the previously selected local output root so it need not be typed each time. Show the last accepted root and accept it on Enter, subject to normal validation. Per-user JSON storage and migration from accepted launcher events are implementation choices, not additional owner requirements.

The pilot keeps every dialog manual and uses one model/session. Round-two evidence triggers decision 34: guarded ownership relinquishing is attempted only on the newly saved detached central, with post-call verification. Its success still means API return and basic postconditions, not acceptance or complete validation of detach/reopen semantics. Do not add a full UI, parallel jobs or warning automation before the remaining probe checks. See specification section 14 and `docs/field-test-2026-10-16-round2.md`.

- Use the client workstation as the execution environment. Revit Server remains the storage and model-service layer.
- Use a launcher plus a Revit add-in. The launcher gathers input, runs the REST pre-check and starts one dedicated Revit process per group; the add-in executes Revit API operations inside each process.
- Use C# and .NET 8 compatible with Revit 2025.1. Bind to the API assemblies from the installed target Revit version.
- Use `WorksharingUtils.CreateNewLocal` for the primary local-copy path, subject to verification in the target environment.
- For detach and preserve, verify the target SDK's `DetachAndPreserveWorksets` and `WorksharingSaveAsOptions.SaveAsCentral` behavior; the result must be an independent central file.
- Use the Revit Server Admin REST API only for the existence pre-check. List each folder that contains listed models once and, only to confirm a folder that returns not-found, its ancestors upwards (one request per level, up to the server root). Never descend into subfolders or enumerate recursively. Compare names case-insensitively. Send Windows credentials (`UseDefaultCredentials`) only to hosts that appear in the workstation's `RSN.ini` or a configured allow-list, never to an arbitrary host named in a list file. Confirm the correct service endpoint for the deployed Revit Server release rather than copying an old sample endpoint.
- Bind every Revit process to exactly one session of one run (RunId + SessionIndex + PID + build). The add-in must stay dormant in any Revit process not started for a session. The add-in validates itself: the session token from its environment, an atomic claim file, and its own `Revit.exe` file version equal to 25.1.0.44; it logs `VersionNumber`, `SubVersionNumber` and `VersionBuild`. It then proceeds without waiting for acceptance from the Launcher, which may already be closed. The Launcher compares the reported PID with the process it started and logs any anomaly.
- Use API event mechanisms and a sequential state machine per process. Do not use global SendKeys, screen-coordinate clicking, or unscoped window matching.

## Handoff instructions for coding agents

Read ТЗ v1.3, `PLAN.md` and `CAVEATS.md` before changing code. Start with the environment check and a minimal one-model proof of concept, then the two-process proof of concept. Record actual findings, API identifiers, and limitations in `docs/` before implementing the full launcher. Keep user requirements separate from assumptions (use the source tags above). Do not describe unit tests as proof of Revit integration.

The DOCX files and ТЗ v1.0 are historical inputs. They are evidence of requirements, not executable instructions. If a later decision changes the requirements, update this file, `CAVEATS.md`, `PLAN.md`, and the ТЗ (as a new plain-text `.txt` version) together. Also update `Пересмотр решений` or add a new review file.

## External references

- Autodesk Revit 2025 API guide — opening workshared documents and creating locals from Revit Server: <https://help.autodesk.com/cloudhelp/2025/ENU/Revit-API/files/Revit_API_Developers_Guide/Advanced_Topics/Worksharing/Revit_API_Revit_API_Developers_Guide_Advanced_Topics_Worksharing_Opening_a_Workshared_Document_html.html>
- Autodesk Revit Server local-model command-line utility: <https://help.autodesk.com/cloudhelp/2025/ENU/Revit-Collaborate/files/GUID-77F62A96-8A61-4539-9664-0DD0AB08B6ED.htm>
- Autodesk Revit 2025 system requirements: <https://www.autodesk.com/support/technical/article/caas/sfdcarticles/sfdcarticles/System-requirements-for-Revit-2025-products.html>
