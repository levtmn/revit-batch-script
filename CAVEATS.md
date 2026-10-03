# Caveats and internal usage notes

This document is for maintainers, coding agents, and migration work. It is deliberately more explicit than the user-facing technical specification.

## What is known

The repository captures a requirements conversation, not a completed implementation. The current plan assumes a client-side interactive Revit process because the workflow needs UI-visible documents, manual handling of unknown dialogs, local output paths, the current Revit user identity, and isolation from other Revit sessions.

The official Revit 2025 API guide demonstrates creating a local from a Revit Server source with `WorksharingUtils.CreateNewLocal`, and configuring user worksets with `WorksetConfiguration`. The official Revit Server command-line utility is a possible fallback for local creation, but it should not be added as an automatic second path until the direct API path has been tested.

## Important semantic distinctions

- Closing all user worksets controls what is loaded during opening. It does not remove worksets from the model.
- Detach with preserved worksets produces a new independent central model when saved with the appropriate worksharing save options. It is not equivalent to an ordinary non-workshared file.
- A file existing on disk does not prove that SaveAs completed successfully.
- A model skipped after a save error may still be open and unsaved. Leave it available for manual recovery unless the user explicitly closes it.
- “Normal link loading” means the tool follows Revit's normal behavior under the chosen workset state. It does not mean force-loading every link.
- The timestamp folder name is generated once per run, using local client time, and must be collision-safe.

## Known implementation risks

1. The three screenshots do not provide reliable Revit API `DialogId` or `FailureDefinitionId` values. Obtain actual identifiers on Revit 2025.1 with test models. A message may be exposed through `DialogBoxShowing`, `FailuresProcessing`, or neither.
2. `OpenAndActivateDocument` and related calls have API-context restrictions. Validate the event strategy on build 25.1.0.44. The intended pattern is a sequential `ExternalEvent` state machine with no open transaction or transaction group during document activation.
3. REST examples for Revit Server found in older documentation may contain obsolete service versions and recursive traversal. Implement only the endpoint and one-folder behavior confirmed on the deployed server.
4. Revit 2025 uses .NET 8. Do not load assemblies built for an incompatible Revit version or copy Autodesk API DLLs into the product as if they were redistributable dependencies.
5. Revit, linked models, and multiple open documents can consume substantial memory. The plan does not promise a fixed duration or unchanged performance under arbitrary batch size.
6. Other Revit sessions can remain usable, but shared CPU, memory, disk, network, licensing, and server capacity can still affect them.
7. A centralized Windows service or headless server job is outside the current scope. The workflow is interactive and must be tested on a client or dedicated interactive workstation.

## Internal usage rules

Before implementing the full system, produce a small diagnostic add-in and test one local copy, one detach-and-preserve copy, two sequentially opened models, all-user-worksets-closed, all-user-worksets-open, Audit, and the three known warnings. Preserve the actual logs and conclusions in `docs/revit-api-findings.md`.

Never use broad automated clicks or keystrokes that could affect another Revit process. Every job needs a unique run identifier and must be bound to the child Revit process by PID and version. Unknown dialogs wait for the user; they are not auto-dismissed.

If implementation findings contradict this history, do not silently rewrite the requirement. Record the observation, impact, and proposed decision in the plan and update `AGENTS.md` after the decision is confirmed.

## Historical inputs

The source file `Скрипт для открытия файлов.docx` contains the user's answers and screenshots. The consolidated file `Техническое задание — пакетное открытие моделей Revit 2025.docx` converts those answers into requirements and acceptance checks. `PLAN.md` turns the requirements into an implementation sequence. These three layers should remain distinguishable during migration.
