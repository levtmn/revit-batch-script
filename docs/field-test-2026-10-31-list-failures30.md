# Diagnostic .27: native list failure handling and saving pass

Run **0483b37d5afc421ebf9facb0b380028e** verifies the selected **Run-List-Failures.cmd** recipe: one owned Revit opens **Test_ALL_R25**, automatically handles its dimension error and coordination Warning, saves/releases the independent central, then opens **Test_S2_R25**, automatically acknowledges its coordination Warning and missing-link TaskDialog, and saves/releases its result. Both remain open/unmodified/writable. The same coordination key in two documents receives separate attempt-1 actions; model one preserves **ProceedWithCommit**, model two preserves **Continue**. This completes the bounded detach/no-Audit/all-open .27 gate, not saved reopening, every option, concurrent failure handling or full acceptance. Requirements remain **v1.4**. No executable fix, rebuild, install, repeat or extra export is indicated.

## Identity, preparation and package

Returned TXT: `/home/jinger/RevitBatch_Diagnostic_0483b37d5afc421ebf9facb0b380028e.txt`, **1,028,217 bytes**, SHA-256 **F67A7623A15C661FA5BD42CDEAD7C5AB6DD2799D0D319306D9119B09E483BDCF**. All **105 events**, streams **3/5/25/72** (batch-launcher/parallel-monitor/run-preparation/session-1), are contiguous from 1 with correct schema/run/build/source/PID/index, nondecreasing UTC/elapsed time and null primary-log errors. Root/parallel/preparation plans, manifest, snapshots, PID/start/claim, checkpoint/result, stored/inline independent reviews agree. The secret manifest token is deliberately excluded from TXT; its actual bytes cannot be independently recovered.

Launcher PID **9552**, Revit PID **7212**, start **2026-10-31T21:03:04.7018793Z**, exact **25.1.0.44**, Russian UI, Revit user **EkaterinaII**, Windows planning user **e.svyatkina**, profile path e.svyatkina.VERTIKAL. Boot records Windows **10.0.19045.6456**. This list route returns the build/install guard and four installed-file hashes, not a full environment.json inventory; that absent section is expected and does not supply a machine name or runtime Autodesk DLL bytes.

Executable/source **984b55ff58f9fd0ed8cfec6156eba563fdfc087b**, BuildId **0.1.0+984b55ff58f9.984b55ff58f9fd0ed8cfec6156eba563fdfc087b**. Returned build-info equals both .27 package copies; installed four-file hashes match, ZIP CRC and all **265 inventory hashes / 266 files** pass. ZIP **33,921,440 bytes**, SHA-256 **1C81252271B8E1695DEF8AC59B2C253537172B98B20984018E49DB6667BCDD3E**. Exact compile-reference metadata agrees; no actual runtime Autodesk API-byte rehash is inferred.

The recovered **189-byte UTF-8** input is byte-identical to the shipped `examples/Revit_Batch_run-failures.txt`, SHA-256 **F0CCC67B9AC78B5C9C9B8EF40ED865AC0DCB1BE2094DCD95713FC491444D3366**, one ordered group/lines **2,3**. Two matched anonymous/no-proxy HTTP-200 pairs (serverProperties, Test contents) and two found rows agree with root/preparation REST results. There is one accepted input/server/path attempt. Preparation options are detach/Audit=false/all-open. **Enter** accepts remembered **C:\revittest**, rawInput empty/usedPreviousPath=true. Confirmation 1 precedes allocation/plan commit/first process. Folder **Revit_Batch_2026.11.01.02.02.52** correctly uses local **+05:00**, while UTC remains 31 October. Preparation's persisted prelaunch flags do not negate the later process/queue evidence.

All three exact payloads bind root/parallel plan/manifest/preparation/copied snapshot/loaded evidence. The two guard reads retain equal dialog snapshots and four dimension/coordination read-attempt snapshots before confirmation. Original source files are not returned for an independent post-run reread.

| Payload | Bytes | SHA-256 |
| --- | ---: | --- |
| dialog-rules.json | 456 | 0A3AD00AB82D289CC226B3B3FE16C71B51F128426816B1317C53781BE7A08ADB |
| dimension-rule.json | 270 | 99E319B382AACF7FB0B4F169FC8DABEEC63AAA088BB7790734D89F22AC1D820B |
| coordination-rule.json | 215 | 083BE1B221147C1071EF2C0E5936854FAFEDD5FF89D95D4766B58E7C0CFC0580 |

## Actual per-model actions and saving

| Model | Evidence |
| --- | --- |
| Test_ALL_R25 | Catalog starts with no previous main documents. Open pair 14/33 surrounds twelve explicitly classified/untouched linked callbacks and two actual failure records. Cycle-5 dimension Error 27 has DetachElements unavailable/not permitted, DeleteElements available/permitted; accepted own action 28/29 deletes 2557354 and requests ProceedWithCommit. Coordination Warning 30, exact GUID 3d983f31-9ee3-4c3a-bed8-663b32cecec5/key :2557099, has no resolutions/native attempts; action 31/32 accepts deleteWarning, pending message absent, ProceedWithCommit unchanged. |
| Test_S2_R25 | Catalog 50 snapshots the already saved Test_ALL document. Open pair 51/57 surrounds a new cycle-5 coordination observation 52 for the same GUID/ID/key. Its distinct action 53/54 is **attempt 1**, accepts warning absence and preserves **Continue**. Typed TaskDialog_Unresolved_References action 55/56 accepts **1002** for two missing links, bound only to model 2/source/output. There is no dimension error/action in this model. |

All observations bind owned claim/active/executing/in-flight Open, a new nonlinked document outside the pre-open snapshot, actual model/source/output, commit and no prior native attempts. Action/observation IDs are unique; exact rule/hash/GUID/failure key, selected resolution, processing result and sequence ordering agree. There are **one dimension action, two coordination actions and one missing-link action**, not three dimension/coordination types inferred from catalog entries. Repeated coordination IDs here belong to different documents, not a second attempt/cycle in one model. No awaitingUser, manual warning answer, blocked attempt, unclassified skip or primary/observer error appears in RevitBatch's streams.

Dimension intent/result span **21:03:26.6050532–21:03:26.6110242 UTC**, **5.9710 ms**. Coordination spans **3.9265 ms** in model one and **1.6428 ms** in model two. The typed missing-link action spans **3.0983 ms**. These are logged own-call/readback intervals, not independent native API duration measurements. Accepted means the compiled action returned with required postconditions; coordination has no native boolean return.

Each post-open and post-save/release check confirms the exact affected elements: dimension **2557354 absent** in Test_ALL, linked instance **2557099 present** in both models. All four `remainingWarnings` arrays are empty **coordination-warning subsets**, not an inventory of every warning. The handler acknowledges the warning; it does not perform Coordination Review. Post-save element checks inspect the current Document in memory, not an independently reopened RVT.

| Model/result | Open | SaveAsCentral | RelinquishOwnership | Reported bytes |
| --- | ---: | ---: | ---: | ---: |
| Test_ALL_R25_отсоединено.rvt | 9,760 ms | 6,760 ms | 237 ms | 51,924,992 |
| Test_S2_R25_отсоединено.rvt | 4,164 ms | 6,592 ms | 235 ms | 51,924,992 |

Two Accepted callbacks, two output-reservation events and six API pairs agree with both checkpoint rows/results. Opened models are detached/workshared/modified/writable with two open user worksets owned/editable by EkaterinaII. Both SaveAs calls specify SaveAsCentral=true, OverwriteExistingFile=false, DetachAndPreserveWorksets and AllWorksets defaults. After save, PathName and centralPath are each their own independent local result; IsDetached/IsModified/IsReadOnly are false. Guarded release follows only on that new central; both worksets then have empty owners/isEditable=false and remain open. The second callback follows completion of model one. Equal reported file sizes do not supply independent content hashes.

Final inventory contains two successful main documents and one linked document; both main documents are present/unmodified/writable/workshared at their correct local centrals. Parent allStarted/completed observations record the single owned PID alive, including after its result. `processOverlapObserved=true` with sessionCount=1 is a liveness observation, **not a new multi-process overlap proof**. Result sequenceVerified/error=null/output=null, checkpoint/allSavesVerified, stored/inline queue reviews and recomputed failure summary passed=true/3 records/1 dimension/2 coordination agree.

## Full journal and actual environment exceptions

Complete **journal.0110.txt**, strict Base64, offset zero, **552,816 bytes**, SHA-256 **3C796902664B93954FBFD4996874DA00163F9F8CC6B0FB2749E1AC24629EA834**. The audit uses all raw bytes rather than the limited readable tail. Ready path, both RSN sources, linked Test/AR/Test_S1_AR_R25 load, detached names, both SaveAs/local central paths/save phases, release traces and two registrations/unregistrations of each own handler agree.

At local **1 November 02:03:26.609** / UTC **31 October 21:03:26.609**, inside the dimension intent/result pair, native Undo tracing records **missing Delete element 2557354**, followed by deletion of its failure message. This internal deletion trace is not an application exception. The second opening contains exactly one **TaskDialog API event result : 1002** after the typed unresolved-links dialog. Its journal marker has no dedicated timestamp; the prior native stamp is only a bound on the dialog block, not proof of the marker falling inside the 3-ms primary interval. The bound own pair plus journal ordering provide the corroboration.

No DocWarnDialog/Error dialog/IDRETRY/Jrn.PushButton/manual TaskDialogResult appears; no Jrn.Command runs inside either own callback scope. Earlier Internal profile/model-browser commands precede the owned work. Both native Save Document/Content.SaveAs phases and RelinquishAllMine traces fall in their own API intervals and refer to the new local centrals. Synchronization **event registrations** elsewhere in the journal are not source synchronization calls; the six own calls are only Open, SaveAs and release for each result.

There is **no explicit native DeleteWarning marker** for coordination. Exact primary intent/result/fresh pending-message readback, preserved processing state, no manual warning window and retained post-open/post-save links corroborate the two acknowledgements. This does not establish saved reopening or actual coordination review.

The journal is **not error-free overall**: it contains **31 startup assembly-reference version-conflict entries**, one **Collaborate MethodAccessException** during ApplicationInitialized before the own opening handlers register, and **two Collaborate TypeLoadExceptions** from ViewActivated, one during each opening. The three exceptions explicitly name registered application **Collaborate (14f73f04-900e-4e24-8d85-44c71092b6e9)**. The method references GetExtendedApiService/ICloudConfigurationProvider; the type error references A360ExternalResources.A360ResourceServer. None names RevitBatch as the failing handler. The observed own actions, saves, release and final invariants still complete. These concrete environment exceptions are retained separately; the run does not certify a healthy Revit/Cloud installation or establish their root cause.

Full environment inventory, actual output-claim-file bytes, RVT/runtime API bytes, subsequent user actions and actual post-exit CMD status are absent. Revit is alive at export and is intentionally not closed automatically. There is no independent file-content/persistence/default-loading-on-reopen or full acceptance claim.

## Follow-up

The selected .27 native list failure/save recipe is complete. No new package, install, repeat, extra Export or manual Revit exercise is requested. The saved test results can be closed; if prompted, choose «Не сохранять». The next bounded implementation can automate reopening and checking these saved results without asking the tester to inspect plans/3D manually. Local mode/other choices, native available preferred DetachElements, second-cycle handling within one model, concurrent failure scopes, unknown/foreign/post-queue/native fault/log-failure/default/load and full acceptance remain open; the .17 slot-1 minimized boundary is unchanged.

Reproducible audit/extracted evidence stay ignored locally in `artifacts/field-0483b37d/`. Raw client diagnostics/journals/RVT/API bytes are not added to Git/release assets. This review updates documentation/handoff state only; no runtime/configuration rebuild or repeated managed suite is warranted. Four unrelated user files are preserved.
