# Diagnostic .21 native missing-link rule review

## Verdict and integrity

Run `a6106064d82445db858f1ee1e609de73` passes the first native Run-List-Rules.cmd gate: one owned Revit 25.1.0.44, Test_S2 then Test_S1, local/no-Audit/closed user worksets. The missing-link TaskDialog receives the configured API result 1002; both models subsequently save and remain open. This is the first native automatic response, not full П13/П14 or warning acceptance.

Returned TXT `/home/jinger/RevitBatch_Diagnostic_a6106064d82445db858f1ee1e609de73.txt`: **860,848 bytes**, SHA-256 `FC450358F54EACC3D96D0E9E1FB9B847C4DDF20C1715718A99A33FC78E87EA11`. All **69 events**, in streams **3/5/22/39** (batch-launcher/parallel-monitor/run-preparation/session-1), are contiguous from 1 with matching run/build/source/session/PID/schema, nondecreasing UTC/elapsed times and null logWriteError. Stored and inline checks, manifest/claim/PID, checkpoint/result and final document inventory agree. Tokens are excluded.

BuildId is `0.1.0+bdf821479b9d.bdf821479b9d57d464408d1ea00d14a3ef1a4f0f`; full build-info equals the .21 ZIP. Independent ZIP SHA-256 remains `3105ED4D7327BC21B14D09FD213FF244BD18390D8A048EFC1887FA1BAB36F33A`. CRC and all 246 inventory entries pass. All five own-module metadata hashes and all four reported installed add-in hashes equal independently hashed release files. Bootstrap/ready report Revit 25.1.0.44, PID **11164**, exact process start and installed module path. Launcher PID **12056** and Windows/Revit user **k.malikina** agree. Runtime API bytes/hashes are not returned; private compile-reference metadata is not a new runtime DLL measurement.

Folder: `C:\revittest\Revit_Batch_2026.10.23.18.39.57`. Its local start is 18:39:57.4287395 +05:00, corresponding to 13:39:57 UTC. The root was explicitly typed on this profile (rawInput=C:\revittest, usedPreviousPath=false); this run does not establish Enter reuse. That behavior already has separate field evidence.

## Preparation and frozen rule

- The recovered UTF-8 input is **201 bytes**, SHA-256 `6FD8E4282BEB555746F7135BE16C2C3EDCA6E6932F89C53BAC0C84F7C1382591`, byte-identical to the repository/release rules fixture. Physical lines 2/3 schedule only Test_S2/Test_S1 in one group.
- Exact Windows/build guards precede input and REST. Two anonymous/direct HTTP-200 request pairs read serverProperties and Test/contents; both models are found with matching server sizes. No missing/retry/bypass/credential variant is exercised.
- Local/Audit=false/OpenAllWorksets=false agree across preparation, output plans, manifest and both native options events. Confirmation 1 precedes installation recheck, directory reservation, complete plan commitment and child launch. Proposed/actual directories agree; no naming race or path limit is tested.
- The accepted rule is **456 bytes**, SHA-256 `0A3AD00AB82D289CC226B3B3FE16C71B51F128426816B1317C53781BE7A08ADB`, byte-identical to deploy/dialog-rules.json and the release file. It contains one enabled ignore-unresolved-links / TaskDialog_Unresolved_References / overrideResult / 1002 rule.
- Root plan, parallel plan, manifest, preparation snapshot and both ruleAttempts bind the same exact Base64 bytes/hash/path. The standalone copied JSON has the same content. Two successful rule reads belong to the initial and pre-REST guards, before confirmation; they are not two automatic responses or a demonstrated settings retry. No source edit/rejected input/removal/re-addition occurs here.
- The session claims its identity, logs dialogRulesLoaded with exactly one enabled ID at sequence 2, and then records ready at sequence 5. sequencePlanned and both options events explicitly enable automaticDialogActions. Independent source review of the matching shipped binary requires primary-intent flush before the action; this field run has no forced logging failure or independent disk-flush instrumentation.

## Accepted automatic response and continuation

The first model's OpenAndActivateDocument interval is **13:40:46.6202595–13:40:55.4092529 UTC**, sequences 13–16. Inside it:

| Event | Sequence | UTC | Recorded result |
| --- | --- | --- | --- |
| dialogActionRequested | 14 | 13:40:55.3997203 | TaskDialogShowingEventArgs, ignore-unresolved-links, code 1002 |
| dialogActionResult | 15 | 13:40:55.4030994 | accepted=true, exception=null |

Both events share actionId `31d38bb44a8044e7bc6daab2340eb872`, frozen rule hash, modelIndex=1, source Test_S2 and its exact local output path. The message reports two unavailable links. There is exactly one request/result pair and **zero awaitingUser** events. The **3.379 ms** between recorded request/result timestamps is an observed event interval, not the whole opening time or a general latency guarantee.

The recovered full native journal independently contains this sequence:

```text
Id : TaskDialog_Unresolved_References
1002 : Игнорировать и продолжить открытие проекта
TaskDialog API event result : 1002
```

There is no manual `TaskDialogResult` journal record. The explicit API-result marker distinguishes this run from earlier manual 1002 answers; it corroborates the add-in's accepted bool and the resumed Open call. A later save/state check is still needed and is present here. No screenshot or operator judgment about geometry is used.

## Two local results

Two Accepted ExternalEvent callbacks execute one model each, starting from zero main documents. Each target has a matching batchOutputReserved event before options/API. The second callback begins after the first result, without any ten-minute pause.

| Source | Output filename | Recorded bytes | CreateNewLocal / Open / Save, ms |
| --- | --- | --- | --- |
| Test_S2_R25 | Test_S2_R25_k.malikina.rvt | 51,929,088 | 1228 / 8789 / 1447 |
| Test_S1_R25 | Test_S1_R25_k.malikina.rvt | 51,949,568 | 970 / 4492 / 1208 |

All six API start/return pairs are ordered and bound to the correct model/source/target. afterOpen and afterSave show workshared, not detached, unmodified and writable locals with the corresponding original RSN central. Both user worksets (Рабочий набор 1 and Общие уровни и сетки) are closed, ownerless and noneditable. Each modelVerified event records a nonempty saved file; both outcomes are savedVerified, with no failed stage/error.

The final inventory contains exactly two main documents, zero linked documents and no missing successful model. Both remain saved/writable/workshared with correct central paths. sequenceCompleted, checkpoint/results and the combined independent check agree on success. The monitor observes PID 11164 alive after the terminal result, at 13:41:05.5765648 UTC. Generic processOverlapObserved=true is a single-process allStarted/liveness marker here, not evidence of concurrent native rule handling or sibling isolation. No process exit/closure is requested.

## Journal and limits

All **462,717 raw journal bytes**, starting at offset zero, are recovered. SHA-256 `D43F203EE289536CD41FB6614CC8CE350B96CB796AE336F66E2106AEC9D47507` matches the Base64 header and declared full size. CP1251 decoding recovers both local paths, server-relative SLOG central names and full RSN CentralModelPath metadata. Register/unregister pairs show the RevitBatch DialogBoxShowing handler around each callback. No native Audit phase or loaded linked document is recorded, consistent with this selected recipe. This is not a loaded-link/content/default test.

The journal again includes **34 API_ERROR** entries, one Collaborate MethodAccessException, two Collaborate A360ExternalResources TypeLoadExceptions and reference-version notices from other installed add-ins. Their application attribution is explicit. Subsequent own API calls and the automatic response succeed; these entries do not establish a RevitBatch failure or justify changing other installations. The boot log identifies the matching launcher/Windows build, but actual post-exit CMD sidecar/status is absent.

Output-claim file contents, RVT bytes/independent hashes/content, later reopen/defaults, native forced logging/override rejection, rule removal/re-addition, unknown-message handling, simultaneous sibling dialogs, foreign/manual processes and post-queue user dialogs are not exercised. Source/synthetic scope checks remain separate from those native gates. Other warnings/failure resolutions, full choice/path/closure/fault/load acceptance and the prior .17 slot-1 minimized observation remain open.

## Decision

Keep .21 binaries and the current installation. No executable fix, rebuild, new ZIP, test/API rerun, reinstall or repetition of this successful recipe is indicated. Requirements remain ТЗ v1.3. The next bounded rules gate can test removing/restoring the same data rule with active sibling progress; no additional run is requested by this evidence-only review. Full П13/П14 and the application are not accepted by this one run.

Ignored reproducible evidence: artifacts/field-a6106064/audit.py, validation.json, extracted JSON/events and raw/decoded journal. Raw diagnostics/journals are not committed. Four unrelated preservation-guide/DOCX hashes remain unchanged and excluded.
