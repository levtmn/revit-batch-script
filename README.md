# Revit Batch Script

Planning and requirements archive for a Revit 2025.1 tool that opens and saves multiple Revit Server models in one dedicated Revit session.

This repository currently contains requirements and architecture material. It does not contain the implementation yet.

## Contents

- [PLAN.md](PLAN.md) — implementation plan for a future Codex or other coding agent.
- [AGENTS.md](AGENTS.md) — project context, decisions, and handoff notes.
- [CAVEATS.md](CAVEATS.md) — internal-use caveats and known technical risks.
- `Скрипт для открытия файлов.docx` — the user's answers to the clarification questions.
- `Техническое задание — пакетное открытие моделей Revit 2025.docx` — the consolidated technical specification.

The target environment is Autodesk Revit 2025.1, build 25.1.0.44, connected to Revit Server. The recommended deployment is on a client workstation: a launcher starts a separate Revit process, and a Revit add-in performs API operations inside that process.
