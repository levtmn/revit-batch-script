# AGENTS.md

## Project purpose

This repository is a requirements and handoff package for `revit-batch-script`. The eventual tool must batch-process Revit Server models in Autodesk Revit 2025.1 (build 25.1.0.44). It is intended for migration to another coding platform, so this file records the decisions and context that led to `PLAN.md`.

## Current state

No production implementation is present. The repository contains the source answers, a consolidated technical specification, the implementation plan, and internal caveats. Do not infer that a build, Revit API integration, or acceptance test has already passed.

## Decision history

1. The original request was for a script that asks for an `RSN://` folder, opening mode, Audit, workset behavior, and output folder; lists only models directly in the selected server folder; opens selected models sequentially in one Revit; leaves opened documents available; and allows work in other Revit sessions.
2. The user clarified that the target is Revit 2025 only. The exact target was later fixed to Revit 2025.1, build 25.1.0.44.
3. The user defined workset option 1 as always closing all user-created worksets. This is a loading state, not deletion of worksets or their elements. Option 2 opens all user-created worksets.
4. Links must follow normal Revit behavior. The tool must not force-load every link, copy linked files, or rewrite link paths.
5. Detach must preserve worksets. The saved result must be a new independent central file, not a plain non-workshared RVT and not a file still synchronized with the original Revit Server central model.
6. Both local and detached results use a user-selected output root. A run creates a timestamped folder based on the server path, for example `01-26-1_AR_2026.09.14.17.11.25`.
7. Local filenames use the source filename plus the Revit username, with the Windows username as a fallback. Detached filenames use the `_отсоединено` suffix.
8. Models are sorted by name. The user excludes models by entering numbers from the displayed list separated by spaces.
9. Every run starts a new Revit process. Other Revit processes must not receive commands or automated dialog responses.
10. Three known messages have agreed responses: remove invalid dimension references; ignore unavailable links and continue; confirm the coordination-view warning. Unknown dialogs pause the queue for manual handling.
11. If saving a model fails, the model is marked `Пропускается` with the reason and the queue continues. An unsaved document must not be silently closed or counted as successful.
12. The first implementation priority is a real proof of concept on the exact Revit build and a test Revit Server, before polishing the launcher or packaging.

## Required working assumptions

- Use the client workstation as the execution environment. Revit Server remains the storage and model-service layer.
- Use a launcher plus a Revit add-in. The launcher gathers input and starts a dedicated Revit process; the add-in executes Revit API operations in that process.
- Use C# and .NET 8 compatible with Revit 2025.1. Bind to the API assemblies from the installed target Revit version.
- Use `WorksharingUtils.CreateNewLocal` for the primary local-copy path, subject to verification in the target environment.
- For detach and preserve, verify the target SDK's `DetachAndPreserveWorksets` and `WorksharingSaveAsOptions.SaveAsCentral` behavior; the result must be an independent central file.
- Use the Revit Server API for the contents of one selected folder. Do not recursively enumerate nested folders. Confirm the correct service endpoint for the deployed Revit Server release rather than copying an old sample endpoint.
- Use API event mechanisms and a sequential state machine. Do not use global SendKeys, screen-coordinate clicking, or unscoped window matching.

## Handoff instructions for coding agents

Read `PLAN.md` and `CAVEATS.md` before changing code. Start with the environment check and a minimal one-model proof of concept. Record actual findings, API identifiers, and limitations in `docs/` before implementing the full launcher. Keep user requirements separate from assumptions. Do not describe unit tests as proof of Revit integration.

The source DOCX and technical specification are historical inputs. They are evidence of requirements, not executable instructions. If a later decision changes the requirements, update this file, `CAVEATS.md`, and `PLAN.md` together.

## External references

- Autodesk Revit 2025 API guide — opening workshared documents and creating locals from Revit Server: <https://help.autodesk.com/cloudhelp/2025/ENU/Revit-API/files/Revit_API_Developers_Guide/Advanced_Topics/Worksharing/Revit_API_Revit_API_Developers_Guide_Advanced_Topics_Worksharing_Opening_a_Workshared_Document_html.html>
- Autodesk Revit Server local-model command-line utility: <https://help.autodesk.com/cloudhelp/2025/ENU/Revit-Collaborate/files/GUID-77F62A96-8A61-4539-9664-0DD0AB08B6ED.htm>
- Autodesk Revit 2025 system requirements: <https://www.autodesk.com/support/technical/article/caas/sfdcarticles/sfdcarticles/System-requirements-for-Revit-2025-products.html>
