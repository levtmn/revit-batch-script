# Diagnostic .26: native coordination acknowledgement and dimension fallback pass

Run **5747b8749ca8415b8d490d142d7b5139** verifies the fixed **Probe-Coordination.cmd** gate on **RSN://revit/Test/Test_ALL_R25.rvt**. Both actual failures are handled during one owned Open without a manual warning response: the permitted dimension fallback deletes **2557354**, the exact coordination Warning is acknowledged, and linked instance **2557099** remains after Open. The model stays temporarily detached, modified and unsaved. This completes this bounded native .26 recipe; no executable fix, new package/install, repeated run or extra export is indicated. Requirements remain **v1.4**. List integration, saved persistence and full acceptance remain separate.

## Identity and integrity

Returned TXT: `/home/jinger/RevitBatch_Diagnostic_5747b8749ca8415b8d490d142d7b5139.txt`, **806,616 bytes**, SHA-256 **2532364D1CBAB544BC7023A231C3CD07592A1F806AA3E01FAAA2CEE6E239BC73**. All **52 events**, streams **15/32/5** (launcher/session-1/session-launcher), are contiguous from 1 with correct schema/run/build/source/PID/index, nondecreasing UTC/elapsed time and null primary-log errors. Canonical root plan, manifest, both rule snapshots, PID/start, claim, result and stored/inline review agree. The secret token is deliberately excluded; actual token bytes are not independently recoverable from TXT.

Launcher PID **6260**, owned Revit PID **2128**, start **2026-10-31T19:54:23.3948429Z**, exact **25.1.0.44**, Russian UI, one Accepted ExternalEvent. Workstation **EMU**, Windows user **e.svyatkina**, Revit user **EkaterinaII**. These differing usernames are valid. Installed four-file hashes match published .26. Returned build-info equals both package copies; ZIP CRC and all **262 inventory hashes / 263 files** pass. Executable/source commit **2f18b758835160d6a9a86a9073d906773c73e477**, BuildId **0.1.0+2f18b7588351.2f18b758835160d6a9a86a9073d906773c73e477**, ZIP **33,894,820 bytes**, SHA-256 **E7C4496F02E73A57A46A20E2DBC5BE93694E8FBC96F087521E77D309A46F3AD5**. Reference metadata agrees with the exact private 25.1.0.44 build; runtime Autodesk DLL bytes are not returned for independent hashing.

Four matched HTTP-200 REST pairs and the actual Test contents body confirm Test_ALL_R25.rvt, ModelSize **54,803,497**. Output root **C:\revittest** is explicitly typed, rawInput=C:\revittest/usedPreviousPath=false; there is no outputFolderDefault event. This run does not retest remembered-root Enter reuse. Final confirmation precedes process creation. Folder **Revit_Batch_2026.11.01.00.54.23** uses local **+05:00**, while UTC remains 31 October; the date change is correct.

## Frozen rules and actual actions

Both root/manifest/file/loaded snapshots contain the exact published payloads, loaded after bootstrap and before ready:

| Rule | Bytes | SHA-256 |
| --- | ---: | --- |
| dimension-detach-or-delete-approved-20261026 | 270 | 99E319B382AACF7FB0B4F169FC8DABEEC63AAA088BB7790734D89F22AC1D820B |
| coordination-warning-acknowledgement-20261026 | 215 | 083BE1B221147C1071EF2C0E5936854FAFEDD5FF89D95D4766B58E7C0CFC0580 |

The first still specifies preferred DetachElements/fallback DeleteElements/maxAttempts=1. The second specifies only the exact LinkInstanceNeedsReconcile GUID/action deleteWarning/maxAttempts=2. Both are enabled. Operation probe-coordination, temporary DetachAndPreserveWorksets, Audit=false, all user worksets open, automaticFailureActions=true, automaticCoordinationActions=true, automaticDialogActions=false and saveAllowed=false agree. No list TaskDialog rule or unrelated operation is borrowed.

| Own sequence | Evidence |
| --- | --- |
| 9 | One OpenAndActivateDocument starts for model 1/fixed source, output=null. |
| 10–21 | Twelve valid linked-document callbacks are explicitly classified inside the own Open and left untouched. Normal Test/AR/Test_S1_AR_R25 linked loading is present in the native journal. |
| 22 | Cycle 5 DimensionReferencesInvalid, Error, GUID b44c8ba0-7a86-44c1-bbf1-2de8e2017266, failing ID 2557354. DetachElements is unavailable/not permitted; DeleteElements is available/permitted, with no metadata error. |
| 23–24 | One bound own DeleteElements intent/result, accepted=true, ProceedWithCommit, exception=null. |
| 25 | Cycle 5 LinkInstanceNeedsReconcile, Warning, GUID 3d983f31-9ee3-4c3a-bed8-663b32cecec5, failing linked ID 2557099, no resolutions/default, no prior native attempts. |
| 26–27 | One bound deleteWarning intent/result, attempt 1, accepted=true, pending warning absent, exception=null. Before/After are both ProceedWithCommit. |
| 28–32 | Open returns; dimension 2557354 is absent, linked instance 2557099 exists, coordination-warning subset of Document.GetWarnings() is empty, detached document is open/writable/modified, completion saved=false. |

Both observations have unique IDs, own claim/active/executing/in-flight/new-main commit scope and no prior native attempts. Request/result IDs, snapshot hashes, source/model/GUID/failure keys and ordering agree. The dimension action spans **19:54:44.9739973–19:54:44.9832273 UTC**, **9.2300 ms**; coordination **19:54:44.9918724–19:54:44.9958711 UTC**, **3.9987 ms**. These are logged intervals around the own calls/readback, not independent native API timing measurements. Accepted means the compiled action returned with the required postconditions; it is not an API boolean or save proof.

The coordination handler preserves the dimension handler's ProceedWithCommit instead of resetting it to Continue. Only **one** coordination observation/attempt in cycle 5 is needed. Unlike .25, the warning is not observed again in cycle 6; this does not test the second-attempt path, warning-only Continue or reversed message order. Native preferred available DetachElements remains untested by this fixture.

## Full native journal

The complete **journal.0108.txt** is recovered from strict Base64, offset zero, **420,205 bytes**, SHA-256 **EBC8FA9ACFB9D5481D2719B8D2E49EE66E108E9BFF149841BD85B6A65BBC176C**. The human-readable report tail is limited to 1,000 lines; the audit uses all raw bytes. Ready path, RSN source, linked loading, actual texts/IDs, final detached name and one registration/unregistration of each own handler agree.

At local **1 November 00:54:44.981** / UTC **31 October 19:54:44.981**, inside the own dimension intent/result, native Undo tracing records **missing Delete element 2557354**, immediately followed by deletion of its failure message. This is the internal deletion trace also seen in earlier successful tests, not an application exception. The coordination text is posted before the own actions; the model then finishes opening without DocWarnDialog, Error dialog, IDRETRY, Jrn.PushButton or manual TaskDialogResult. There is also no awaitingUser event, generic-dialog override or TaskDialog API-answer marker. Earlier Internal profile/model-browser commands precede the owned Open; no Jrn.Command executes inside it.

There is **no explicit native DeleteWarning marker** for coordination in this journal. Its precise action proof is the bound primary intent/result and fresh pending-message readback, corroborated by the full journal's uninterrupted opening/no manual warning answer and the post-open retained link/empty coordination-warning subset. Do not invent a native coordination deletion marker or confuse removal of this warning with deletion of the link or actual Coordination Review. Other installed add-ins are visible in the journal; this is not an add-in-free isolation test or a claim about arbitrary third-party handlers.

Open returns in **11,872 ms**, with no manual-warning delay. One main document and both user worksets remain open/editable, owned by EkaterinaII. That is expected temporary unsaved detached state, not a failed release of a saved central. Result **coordinationProbeCompleted/output=null/error=null**, completion saved=false and independent **passed=true/openSucceeded=true/failureMessages=2/issues=[]** agree. Two records are one error plus one warning, not a catalog-only result.

There is no CreateNewLocal/Save/SaveAs/sync/ownership-release call or native save phase/save command. Historical Document save history entries are not a current save. Revit is alive at export; automatic closure is intentionally absent. RVT/runtime API bytes, later user choices and actual post-exit CMD status are absent. No saved-content or persistence claim follows.

## Follow-up

This .26 first native coordination-and-dimension recipe is complete. No repeat/install/export or new native task is requested. The temporary test document can be closed with «Не сохранять». Keep the package; the next implementation can connect the verified exact failure handlers to list-driven queues with save-time ownership/scope/unknown-dialog safeguards, then validate that distinct behavior separately. Warning-only Continue, regenerated second-cycle handling, preferred available DetachElements, other fixtures, foreign/sibling/post-queue/log-fault behavior, saved persistence and full acceptance remain open. The partial .17 slot-1 minimized gate is unchanged.

Reproducible audit and extracted evidence remain ignored locally in `artifacts/field-5747b874/`; raw user diagnostics/journals are not added to Git or release assets. This review changes documentation/handoff state only. No runtime/configuration rebuild or repeated managed suite is warranted. Four unrelated user files are preserved.
