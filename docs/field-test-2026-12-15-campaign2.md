# Field campaign 2 on .56 (15 December 2026)

The owner returned four TXT reports for `handoffs/campaign2/ПРОВЕРКА испытания 2.txt`. Raw files are kept in `field-reports/2026-12-15-campaign2/`. The owner committed them under `tests/RevitBatch.Tests/`; they were moved so that they sit outside the test project.

All four reports were exported by `0.1.0+6373d438e099.6373d438e099c11c5a7039601a6d7f5e201b874a`, which is diagnostic .56.

## Environment

This is a new workstation that has not appeared in earlier field reports.

| Item | Value |
| --- | --- |
| Machine | `RAT` |
| Windows user | `user` |
| Revit user | `user` |
| OS | Windows 10.0.19045 |
| Memory and CPU | 34 GB, 24 logical CPUs |
| Revit installations | Revit 2025 `Revit.exe` 25.1.0.44; Revit 2021 21.1.21.45 also installed |
| Journals | Start at `journal.0001` |
| Output root | `C:\test`, typed by the owner rather than taken from the remembered folder |

This is the first successful install and run of the package on a third computer. It is partial portability evidence only. It is not the campaign-3 portability or acceptance gate.

## Report 1 — `Run-Parallel-Failures.cmd`, run 95283c52

Options were detach, Audit off and all worksets. The run used two owned Revit processes: PID 11372 ran Test_ALL_R25 then Test_S1_R25, and PID 9392 ran Test_S2_R25. The independent review reports passed, with process overlap and completion liveness observed. All three planned models are confirmed savedVerified as independent `_отсоединено` centrals.

Every automatic action was accepted:

| Time (UTC) | Model | Action |
| --- | --- | --- |
| 11:25:57.872 | Test_ALL | Dimension fallback |
| 11:25:57.880 | Test_ALL | Coordination acknowledgement |
| 11:26:02.678 | Test_S2 | Coordination acknowledgement |
| 11:26:05.524 | Test_S2 | Missing-link `TaskDialog_Unresolved_References` with result 1002 |

There are no `awaitingUser` events and no manual answers. The failure-rules review reports passed: 3 failure records, 1 dimension action and 2 coordination actions.

The Open intervals of the two sessions overlap (session 1 model 1: 11:25:52–11:26:02; session 2: 11:25:57–11:26:05). Session 1's actions fall inside session 2's in-flight Open. This is the first native run in which the three agreed message rules are all handled automatically across two parallel batch sessions without operator input. Wall-clock intervals still do not prove simultaneous callback execution or simultaneously visible windows.

Resources: elapsed time from process start to the last result was 371 s. Per-process peak working sets were 1.73 GB and 1.47 GB.

## Report 2 — `Verify-Batch-Reopen.cmd` campaign envelope b96d5f71

The envelope contains two reports. Both decode with matching byte lengths and SHA-256.

- **Embedded report 1** (95283c52, SHA-256 `B09954FE…5487D`) is byte-identical to report 1.
- **Embedded verification report** (136adf7a, 655,149 bytes) is from PID 8692. Its review is `{"passed":true,"modelsChecked":3,"storedDefaultVerified":false}`.

For each of the three results the verification found:
- workshared central path equals the file, not detached;
- `isModified=false`, writable, one main document;
- worksets 0 «Рабочий набор 1» and 183 «Общие уровни и сетки» open, ownerless and noneditable;
- the before and after SHA-256 and length of each RVT are identical.

| Result file | SHA-256 |
| --- | --- |
| Test_ALL | `1A90D708…7F89` |
| Test_S1 | `683F4907…5F4E` |
| Test_S2 | `9E324C8D…6EE3` |

The background documents closed without saving.

The stored UI default and geometry remain unverified. The hash was first recorded after the batch save.

## Reports 3 and 4 — `Probe-Batch-Save-Fault.cmd`

Both runs used one session with Test_S1, Test_S2 (the faulted model) and Test/AR/Test_S1_AR, with Audit off and closed worksets.

### Report 3 — local, run e4f501c9, PID 8028

| Model | Outcome |
| --- | --- |
| 1 | savedVerified |
| 2 | `Document.Save` throws `InvalidOperationException` ("The file is read-only, can not be saved") |
| 3 | Starts 0.12 s after model 2 finishes; savedVerified |

Save-failure evidence for model 2:
- `phase=completed`;
- no save dialog;
- original attributes restored;
- before and after hash `181024A9…7890` are equal;
- no setup or cleanup error.

The missing-link dialog on model 2 was auto-accepted with result 1002. At the end, all three local documents are open and unmodified with their RSN centrals, including the unsaved model 2.

### Report 4 — detach, run e648ee71

| Model | Outcome |
| --- | --- |
| 1 | savedVerified |
| 2 | `Document.SaveAs` throws `FileAccessException` (COleException 0x80030005) at the owned staging collision |
| 3 | savedVerified |

SaveAs-failure evidence for model 2:
- `phase=completed`;
- no SaveAs dialog;
- the collision was removed and the target is absent afterwards;
- no unexpected entries;
- no setup or cleanup error.

The missing-link dialog was auto-accepted with result 1002. At the end, model 2 is retained by document identity (`isFaultDocument=true`) and is detached, modified and unsaved. Models 1 and 3 are independent centrals.

### Verdicts and flags

For both runs the reviewer verdict is `sequenceIncomplete` / passed=false with the fixed issue «Тестовый отказ не является подтверждённым обычным пакетным заданием». This is by design (`docs/batch-save-fault-test.md`), as are the incomplete resource and failure-rule summaries. The evidence above is the separate review.

`isFaultDocument` is false in the local run. This is expected. The add-in sets the flag only for the retained SaveAs document (`DiagnosticApplication.cs` around line 314). The local failed document is identified by its output path.

## Conclusion

No defect is found and no rebuild or repeat is needed. This TXT evidence passes all of the following:
- the native list-based three-model save-fault route in both modes;
- the actual later-model save after the fault;
- retention of the unsaved document;
- the parallel batch with all three agreed message rules handled automatically;
- background reopening.

The following remain open:
- full ТЗ П15 wording, which uses list-line fault injection in an ordinary batch;
- proof of simultaneous dialogs or callbacks;
- the stored UI default and geometry;
- post-exit Windows wrapper status;
- other models and П19 load;
- campaign 3 (acceptance, portability and load).
