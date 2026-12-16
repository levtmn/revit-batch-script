# Campaign 3: compressed acceptance plan (ТЗ v1.6)

Owner request of 16 December 2026: speed up and compress the remaining acceptance. Decisions 47–50 (AGENTS.md, `Пересмотр решений v1.6.txt`). Package: published .56 unchanged (BuildId `0.1.0+6373d438e099…`); no new build.

## Owner handoffs

- `handoffs/campaign3/Подход 1 без Revit.txt`: about 30 minutes, no Revit start.
- `handoffs/campaign3/Подход 2 с Revit.txt`: about 1 hour.
- `handoffs/campaign3/Задание администратору.txt`: fixtures and admin actions for approach 3, which is written after the admin reports paths.
- `handoffs/campaign3/Испытание3-файлы.zip`: built by `make_fixtures.py`, which is deterministic (fixed timestamps). The text fixtures are generated inside the ZIP so that Git EOL handling cannot change their encodings or line endings.

### Pre-delivery check

Each text fixture was run through `--validate-list` of the current-source Launcher on Linux.

- All eight П01 variants are accepted identically: 3 sessions, 3/2/1, lines 9/10/12, 16/17, 21. The variants cover UTF-8, UTF-8 BOM, UTF-16 LE BOM and Windows-1251, each with CRLF and with LF.
- `03 ошибки.txt` reports lines 16–22, 24, 26 and 27; all three duplicates cite line 23.
- After deleting the marked block, the same file is accepted as 2 groups.
- `02 без путей.txt` gives the no-paths message.

Not run here: the 200-character folder cannot be extracted on Linux (ext4 has a 255-byte name limit), and REST and the Windows-only Prepare-Run cannot run on Linux.

## Coverage map

### Approach 1: Validate-List.cmd ×9, Prepare-Run.cmd ×5, 14 TXT

**Validate-List runs (A1–A9)**
- A1–A8: one run per encoding and line-ending variant (П01).
- A2: the closing quote is deleted after the drop (П20 step 3).
- A3: the opening quote is deleted after the drop (П20 step 3).
- A8: the remembered-file hint from A7 should appear.
- A9: the remembered file is renamed; no hint should appear (П20 step 6).

**Settings edit before B1–B4**
- `restEndpointTemplates` gets `192.168.0.99` with the wrong service year 2024; serverProperties then fails, so that host is unverified.
- `sessionWarningThreshold` is set to 1.

**Prepare-Run runs (B1–B5)**

B1 is one session that exercises:
- a nonexistent file, with the whole path in the message (П02, П20 step 7);
- a file without paths;
- the П03 missing models: a typo, and a missing folder with the «(папка не найдена)» note;
- the П02 error list;
- correcting the file in Notepad and dropping it again, which is then accepted;
- the step 2–4 inputs `3`, `да` and an empty line (П05);
- step 5 inputs: a missing folder, `C:\Windows` (write probe fails), the long folder dropped with quotes (П11 length; 14+200+32+21 > 250), and `C:\test` dropped (quoted, accepted);
- the threshold-1 warning for 2 groups;
- answer `[2]`.

B2–B4 use `05 два сервера.txt`: 4 groups, revit plus the IP alias, with different models under the IP name.
- B2: the prompt names only the IP host; `[1]` without a fix repeats the prompt; then `[2]` gives «проверено частично (revit — проверено; 192.168.0.99 — пропущено пользователем)».
- B3: `[3]` cancels.
- B4: settings are restored while the prompt is waiting; `[1]` then passes, the 4 groups show no warning, and Ctrl+C at the confirmation cancels (П05).

B5 sets `revitExePath` to the Revit 2021 exe. The guard rejects it before any input with the required-build message (П17), and the settings are restored.

**Not covered in approach 1**
- П20 for another Windows user (needs a second account).
- П04 `[2]` followed by an opening-time skip (needs a Revit job with a missing model; folded into approach 3 / П16).

### Approach 2: Run-List-Failures.cmd ×3, Export-Diagnostics.cmd ×1

**Job 1: exact 12.2 list.** Local / no Audit / Editable, C:\test. Covers 12.2, П06 (suffix, central path in log) and П18 (normal completion, sessions stay open).

**Job 2: five groups (3/2/1/2/1, all nine standard test models).** Detach / Audit / Editable. Covers:
- П05: five sessions at threshold 4, with a warning; all five start.
- П09: detach+Audit, already passed.
- П10: group 1 has three models.
- П11 folder collision: the owner creates the summary's folder, so `_02` must be chosen and the created folder stays empty.
- П11 overwrite protection: during session 1 model 1, the owner copies campaign 2's `Test_S2_R25_отсоединено.rvt` (detach/All result in `C:\test\Revit_Batch_2026.12.15.14.19.44`) into the `_02` folder. That is exactly session 1 model 3's planned name. `BatchLocal.ReserveOutput`/`RunProbe` must reject it with «Файл результата уже существует». A PowerShell listing of `Test_S2_R25_*.rvt` compares Length/LastWriteTime with the source copy.
- П17: a manual Revit starts during the job; its time is noted and the job journals must not reference it.
- П18: session 2's PID is killed at «2/2 Test_S1_AR_R25.rvt — Открывается». Expected: «Процесс Revit завершился до итогового файла», the other sessions continue, and model 2 is not «Готово».
- П07: the job provides the `[1]` Editable detach result.

**Job 3: three single-model groups.** Local / Audit / All; the Launcher window is closed right after `[Сеанс 1] Revit запущен`. Covers:
- П18: session 1 finishes; sessions 2 and 3 never start; the plan in `_logs` shows them unprocessed; the session 1 result file exists; there is no combined summary.
- П09: local+Audit.
- The report comes from Export-Diagnostics, where Enter selects the latest batch.

**П07 screenshots.** A manual Revit opens the Open dialog; the owner single-clicks `Test_ALL_R25_отсоединено.rvt`, opens the small-arrow menu, takes a screenshot, presses Esc and then Cancel.
- Expected «Редактируемые» checked for job 2.
- Expected «Все» checked for campaign 2's folder `…14.19.44`.
- The menu catalog is as observed natively in .37/a24e03bc: Все 3193, Редактируемые 3179, Последний просмотренный 3180, Задать… 3181.

### Approach 3 (after admin preparation)

- П06: manual sync.
- П08: occupied workset.
- П11: full list with (а) `_02` and folder (з); the completion-order condition.
- П12: links (е).
- П13: (ж) after the queue.
- П16: server rename in both modes; also covers the П04 `[2]` skip at opening.
- П17: (ж) in a manual Revit.
- П19: 9 large models in groups 3/4/2.

## Already accepted, not repeated

- П13 via 95283c52 + .27/0483b37d (decision 48).
- П15 via e4f501c9 / e648ee71 (decision 49).
- П14 via .22/.22.1.
- П20 except the items listed above.
- Detach content and worksets via .6/.7 and campaign 2 reopen.

## Review checklist for returned evidence

**Approach 1**
- 14 distinct RunIds.
- For each Prepare-Run TXT: `revitStarted=false`, `resultDirectoryCreated=false`, and `list-attempt-NNN` copies.
- REST attempts: no requests below the folders containing models (П03), and the IP host is unverified with a serverProperties error.
- `outcome`: `cancelled` for B1–B4, `failed` (build guard) for B5.

**Approach 2**
- Job 2 plan: 5 groups, warning text, and `actualDirectory` ending `_02`.
- Session 1 model 3 has an output-exists error, and the copied file's Length/LastWriteTime are unchanged.
- Session 2 has a process exit before its result.
- No foreign PID appears in the job events.
- Job 3: only session 1 has a PID, and sessions 2/3 are marked not started.
- The П07 PNGs show the expected checks.
