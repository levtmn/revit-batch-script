# Codex task: build and publish diagnostic .56 — build only

Written 11 December 2026 by the Claude session that implemented ТЗ v1.5 (decisions 45–46). Development continues in that session afterwards. **Your task is only to build, validate and publish.** Do not develop, refactor, fix or extend anything.

## Source

- Repository: `levtmn/revit-batch-script`
- Branch: `claude/stoic-maxwell-zbe8ru` (draft PR #4 into `codex/diagnostic-prototype`). It already contains everything from `codex/diagnostic-prototype` up to .55 / `482a166`, plus:
  - `Техническое задание — пакетное открытие моделей Revit 2025 v1.5.txt` and `Пересмотр решений v1.5.txt`;
  - `src/RevitBatch.Core/PathInput.cs` (one input line = one whole path; leading/trailing quotes removed even if unpaired; inner quote → «Укажите один путь: строка содержит несколько путей или лишние кавычки.»);
  - `src/RevitBatch.Launcher/ListFilePrompt.cs` (remembered list file: «Выберите файл со списком файлов (Enter — <путь>):»), wired into validate-list / check-list-server / preview-plan / prepare-run and every `--batch*` command that goes through `PrepareRunCommand`;
  - `OutputFolderPrompt` uses `PathInput` and preserves `listFile` in the per-user `preferences.json`;
  - `tests/RevitBatch.Tests/PathInputTests.cs` (6 groups).
- No add-in (`src/RevitBatch.Addin`) source change and no rule/settings change since .55.

## Rules

1. Build from a **clean checkout of the exact head commit** of `claude/stoic-maxwell-zbe8ru`. Record its full SHA. Use a separate clean worktree as in earlier releases; keep the owner's files untouched.
2. **Do not edit any tracked file** to make the build pass: no source, test, CMD, rule, settings, ТЗ or guide. If something fails, stop and report (see "If something fails").
3. Do not merge, rebase, force-push or delete anything. Do not push to `codex/diagnostic-prototype` or `main`. Do not merge or close PR #4.
4. The only repository write allowed: one commit on `claude/stoic-maxwell-zbe8ru` that adds `docs/release-diagnostic56.md` (template below), pushed normally (no force), plus the tag and the GitHub pre-release described below.
5. Never put Autodesk DLLs into Git, the ZIP, release assets or logs, as in all earlier releases.

## Steps

```sh
git fetch origin
git worktree add ../rb-diagnostic56 origin/claude/stoic-maxwell-zbe8ru   # clean checkout
cd ../rb-diagnostic56
git rev-parse HEAD                                                       # record SOURCE_SHA
dotnet --list-sdks                                                       # expect 8.0.426 (global.json)
dotnet run --project tests/RevitBatch.Tests -c Release                   # full independent suite
python scripts/build.py --api-dir "<private Revit 2025.1 API folder (RevitAPI.dll/RevitAPIUI.dll 25.1.0.44)>" --output "<fresh output parent>"
```

Then apply your usual package validation from earlier releases (ZIP CRC, inventory hashes, CRLF CMD, module/reference/rule/settings hashes, exclusions, Linux CLI flag/menu guards) and record the counts.

Additionally confirm, without Revit:

- the full suite reports all groups passed and includes the six `PathInputTests` groups (their names start with "Typed, dropped…", "List prompt offers…", "A missing remembered…", "List and output preferences…", "Output folder rejects several…", "List validation remembers…");
- in the packaged `RevitBatch.Launcher`, `--validate-list` run against a bundled example with input `"<example path>` (one quote deleted) is accepted, and a line with two quoted paths prints the multiple-paths message and re-prompts. Use a temporary profile or check that the real profile `preferences.json` is not polluted by test runs.

## Publish

- Tag `v0.1.0-diagnostic.56` on `SOURCE_SHA` (annotated, like earlier tags), push the tag.
- GitHub **pre-release** `v0.1.0-diagnostic.56` with the ZIP and its `.sha256` sidecar, named as usual (`RevitBatch-0.1.0-diagnostic-<sha12>.zip`).
- Release notes in Russian, short, in the style of .55:

```
Диагностическая версия .56 реализует ТЗ v1.5 (раздел 5.3, решения 45–46): файл списка запоминается так же, как папка результатов (Enter выбирает его, файл читается и проверяется заново); путь, введённый вручную или перетащенный в окно, считается одним путём целиком — кавычки по краям снимаются, даже если одна удалена, пробелы внутри сохраняются; несколько путей в одной строке отклоняются. Add-in не изменён.

Проверено: <N>/<N> групп тестов, сборка против Revit API 25.1.0.44, комплект и целостность ZIP. Испытание П20 на рабочем месте ещё не выполнялось; инструкция — handoffs/build-diagnostic56/ПРОВЕРКА ввода путей.txt.

Commit: <SOURCE_SHA>
SHA-256 ZIP: <SHA256>
```

## `docs/release-diagnostic56.md` (commit on `claude/stoic-maxwell-zbe8ru`)

Use the same layout as the latest existing release note (`docs/release-diagnostic38.md`; later releases were documented in `docs/batch-*.md` and release notes): source SHA, BuildId, ZIP name, bytes, SHA-256, test-group counts (total and new), exact API build result, package validation counts, publication status (tag/asset digests match), and what remains unverified (native П20, full v1.5 acceptance). State that the add-in is unchanged from .55 apart from the BuildId. Do **not** edit `AGENTS.md`, `PLAN.md`, `README.md` or other docs; the Claude session updates them after your report.

## If something fails

Stop at the first failure. Do not fix code, tests or scripts and do not publish. Report:

- the failing step and command;
- the full names of failing test groups with their exception text, or the build error;
- whether the same failure occurs on `origin/codex/diagnostic-prototype` (`482a166`, .55), using the same commands in a separate clean worktree.

Note: on a Linux container two tests that start real synthetic child processes ("Three real synthetic children publish six records and stay alive through review", "Two real synthetic child processes hold callbacks until their owned parent releases both") timed out and the full suite exhausted 16 GB memory because those children did not exit. This was not reproduced on Windows and the cause is unknown. If you see it, report it as above instead of working around it.

## Report back (paste to the owner)

```
.56 build report
SOURCE_SHA: …
BuildId: …
ZIP: … (bytes …), SHA-256 …
Tests: …/… groups passed (PathInputTests 6/6: yes/no)
API 25.1.0.44 build: warnings … errors …
Package validation: …
Tag/pre-release: published yes/no, URL …
docs/release-diagnostic56.md commit: …
Deviations or failures: none / …
```
