# Diagnostic .22.1 native data-rule restoration review

## Verdict and integrity

Run **d911dad0238f4069a80eb973e077aff0** passes the bounded data-only restoration gate. Both owned Revit processes load the newly added rule snapshot; Test_S2 receives its accepted API response 1002, confirmed independently by the full native journal, without manual waiting. Both local models save and remain open. The application binaries are the same .22 build used in the preceding empty-rule run. This closes the prepared .22.1 recipe, not full П13/П14 or operator editing at the same source path.

Returned TXT `/home/jinger/RevitBatch_Diagnostic_d911dad0238f4069a80eb973e077aff0.txt`: **1,493,721 bytes**, SHA-256 **4B300C6FEE1BD9D54BE800CD1F3B716BD04FD29561585CB102EBE88093E31FAB**. All **81 events**, in streams **3/7/23/25/23** (batch-launcher/parallel-monitor/run-preparation/session-1/session-2), are contiguous from 1, with matching run/build/source/session/PID/schema, nondecreasing UTC/elapsed times and null logWriteError. Inline/stored checks, both manifests/claims/PID records/checkpoints/results and final document inventories agree. Tokens are excluded.

Launcher PID **13016**, owned Revit PIDs **12104/13808**, exact process starts, Revit **25.1.0.44**, Russian language and Windows/Revit user **k.malikina** agree. Application BuildId remains **0.1.0+c7f9b6b1c2f5.c7f9b6b1c2f5d05b2222765ffca180d302ff93b5**, as intended for a data-only handoff. Full returned build-info equals both copies in the .22.1 ZIP. CRC, all **253 inventory entries**, module metadata and all four reported installed add-in hashes match independently hashed package entries.

ZIP SHA-256 remains **F3A771FA9841AAE4B5525BF0AA7C98AE08047CBAC5C19FA2B200E454F30B9DBF**. Comparison to the pinned .22 archive confirms only dialog-rules.json and the package inventory differ among its original files; all 248 other base files, including every application/runtime/build-info/settings/add-in file, remain identical. Four payload/metadata files are added. No application rebuild or new add-in installation is required. Runtime API DLL bytes are not returned; compile-reference metadata is not a fresh runtime measurement.

## New data and preparation

- The recovered UTF-8 list is **188 bytes**, SHA-256 **E6EB76060DDE93F5B377A56ECE8B61B00731FEAF16F1A163BDB4D07058EF2BD4**, byte-identical to the committed/released restoration fixture. Physical lines 2/4 create two one-model groups: Test_S2_R25, then Test_S1_R25.
- New rules are **617 bytes**, SHA-256 **B508AB13421B2C36A1549F6F639C84320A17506B581D0F7936EE8E46F5034E41**, byte-identical to the restoration payload. One enabled **ignore-unresolved-links-restored-d5ca7801** entry names TaskDialog_Unresolved_References / overrideResult / 1002 and the prior native report d5ca7801365a4341a0dc521da1da0e9b.
- Root/parallel plans, preparation, both manifests and the standalone JSON copy bind the same exact new path/hash/Base64 bytes. Both ruleAttempts and both pre-confirmation guard reads agree. Both sessions log dialogRulesLoaded at sequence 2, with one rule and the new enabled ID before ready. RuleRemovalSource and the combined ruleRemoval check are null; no removal preparation/monitor event occurs.
- Exact Windows/build guards precede input/REST. Two anonymous/direct HTTP-200 pairs read serverProperties and Test/contents. Both found model rows and sizes agree with the response. No retry/missing/auth/proxy variant is exercised.
- Choices are local/Audit=false/OpenAllWorksets=false throughout preparation/plans/manifests and actual options events. The existing root **C:\revittest** is accepted by Enter (empty rawInput, usedPreviousPath=true). Confirmation 1 precedes installation recheck, atomic directory allocation, complete plan commitment and the first process start. Proposed/actual directories agree; no path race/limit is tested.

Folder **C:\revittest\Revit_Batch_2026.10.23.23.03.24** uses the fixed local start 23:03:24.4822021 +05:00, corresponding to 18:03:24 UTC. The report export is at 18:04:21 UTC. The new data path under RevitBatch-0.1.0-diagnostic.22.1-restoration and the exact rule/list bytes identify this handoff even though its BuildId intentionally remains .22. The TXT records --batch-rules and the supplied list; it does not independently capture the initiating CMD command line or the later wrapper exit status.

## Accepted native response

Inside slot 1's OpenAndActivateDocument interval **18:03:54.2065637–18:04:01.7528571 UTC**, sequences 13–16:

| Event | Sequence | UTC | Result |
| --- | --- | --- | --- |
| dialogActionRequested | 14 | 18:04:01.7431046 | New rule ID/hash, TaskDialogShowingEventArgs, code 1002 |
| dialogActionResult | 15 | 18:04:01.7465711 | accepted=true, exception=null |

Both events share actionId **dbe520eeb66448bcb682a256f474c060**, new frozen rule hash/ID, modelIndex=1, source Test_S2 and its exact local output. The message reports two unreadable links. The logged request/result interval is **3.467 ms**, not a whole-opening duration or a general latency guarantee. There is exactly one action pair in slot 1 and none in slot 2. Neither session has awaitingUser or a manual TaskDialogResult.

The full native journal.0216.txt independently records:

```text
Id : TaskDialog_Unresolved_References
1002 : Игнорировать и продолжить открытие проекта
TaskDialog API event result : 1002
```

The API-result marker corroborates acceptance and distinguishes this from the preceding manual answer. Slot 2's journal has no TaskDialog/API-answer marker. Both subsequent Save calls and result/state checks succeed; native Save Document phases are present at preceding timestamps **18:04:03.323/18:04:20.852 UTC**, inside the respective logged Save intervals. Primary-intent-before-call is required by the matching unchanged implementation; no forced disk-flush or override-rejection experiment is performed here.

## Both local results

| Session / PID | Source | Output filename | Recorded bytes | CreateNewLocal / Open / Save, ms |
| --- | --- | --- | --- | --- |
| 1 / 12104 | Test_S2_R25 | Test_S2_R25_k.malikina.rvt | 51,929,088 | 1188 / 7546 / 1528 |
| 2 / 13808 | Test_S1_R25 | Test_S1_R25_k.malikina.rvt | 51,949,568 | 1284 / 7475 / 1399 |

Two Accepted ExternalEvent callbacks, two output reservations and all six ordered API start/return pairs bind the correct session/model/source/path. Each process starts with zero main documents. afterOpen/afterSave show a workshared, not detached, unmodified, API-writable local with the matching original RSN central. Both user worksets are closed, ownerless and noneditable. Final inventories contain exactly one retained main document per process, zero linked documents and no missing successful model. Each model is savedVerified and each session sequenceVerified, with no failed stage/error.

The parent observes both processes alive at allStarted and again at completed, **18:04:20.9710056 UTC**, after both terminal results. Slot 1 finishes at 18:04:03.3530453, before slot 2 begins CreateNewLocal at 18:04:10.6732904. Thus process lifetimes overlap, but these native queue API intervals do not; this is not simultaneous automatic-dialog or active-peer-auto proof. The earlier d5ca7801 run separately established active-peer work during manual waiting.

## Journals and cross-run comparison

| Session | Native journal | Full raw bytes | SHA-256 |
| --- | --- | --- | --- |
| 1 | journal.0216.txt | 415,713 | EFC57C75F97BF9EF420158F82221D0CDD995B94816B86A5ABACECE6C78F78CC6 |
| 2 | journal.0217.txt | 386,589 | FE888CE23CF0417912698D199909829D37799B4E4101A6D4B958355B332E50FE |

All **802,302 raw journal bytes**, starting at offset zero, are recovered by strict Base64 and match declared sizes/hashes. Distinct journal paths match the respective ready records. CP1251 decoding recovers the local targets, server-relative SLOG centrals and full RSN CentralModelPath metadata. Each callback has a DialogBoxShowing registration/unregistration pair. No native Audit phase or loaded linked file appears, consistent with this recipe.

Each journal again has 33 API_ERROR entries, including one explicitly attributed Collaborate MethodAccessException and one Collaborate A360ExternalResources TypeLoadException. Own native operations and response then succeed; these entries do not identify a RevitBatch failure or justify changes to other installations.

The prior d5ca7801 TXT was reread and rehashed against **8D3701857A0BFCB8F58FD2443350E81C72581F243E95FD0411724C2F32F89D10**. Its same application BuildId binds empty rules hash **529A8C9941652F7D11C282A9816067F48208D7C7E2709546A6C1E7363550D10B** and the original source hash **0A3AD00AB82D289CC226B3B3FE16C71B51F128426816B1317C53781BE7A08ADB**. The new package metadata references that prior run and the current restored hash. Together the native reviews establish manual waiting with empty job data, followed by an accepted automatic response with added data on the unchanged application. The package's nativeRestorationVerified=false is historical release-time metadata; the ZIP is not rewritten after this field result.

## Decision and limits

The bounded .22.1 restoration gate passes. Keep the current binaries, installation and published ZIP. No executable fix, rebuild, new package, API/test rerun, reinstall or repetition of this successful recipe is indicated. This review changes documentation only; requirements stay ТЗ v1.3.

RVT bytes/independent content/hashes, runtime API files, output-claim file bytes, subsequent reopen/defaults and actual post-exit CMD status are absent. Other warning families, simultaneous automatic sibling dialogs, foreign/manual processes, post-queue user dialogs, native logging/override rejection, cancellation/skip and other variant/content/default/path/closure/fault/load gates remain open. Operator JSON editing and a full remove/edit/re-add cycle at the same source file were not requested or tested; full П13/П14 is not accepted. The earlier .17 slot-1 minimized observation remains incomplete. No additional owner run is requested by this evidence-only review.

Ignored reproducible evidence: artifacts/field-d911dad0/audit.py, validation.json, extracted JSON/events and both raw/decoded journals. Raw diagnostics and private DLLs are not committed. Four unrelated primary preservation-guide/DOCX files remain byte-identical and excluded.
