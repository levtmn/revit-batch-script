# Native message inspection without saving (.24)

Native follow-up [e51885ce](field-test-2026-10-26-dimension27.md) confirms the detach/no-save pipeline, catalog and both actual candidate failures in Test_ALL. Complete observation remains partial (12 unclassified skips), and automatic dimension deletion awaits the owner decision. A source-only summary correction retains validated opening/failure facts alongside incomplete issues; the existing .24 package is unchanged and no rerun for these IDs is needed.

The passed .23/15575a5e gate establishes two coordinated missing-link callbacks. The remaining dimension-reference and coordination-review candidates use a different failure mechanism and have no native failure/resolution capture yet. Their fixture paths are now supplied by the [26 October BIM-manager clarification](warning-fixtures-2026-10-26.md). Inspect-Messages.cmd / --inspect-messages / menu 23 adds a bounded read-only metadata capture, not new automatic rules. Requirements remain ТЗ v1.3.

## Scope and operation

One new exact Revit 25.1.0.44 process opens one selected RSN source with DetachAndPreserveWorksets, Audit=false and all user worksets open. No CreateNewLocal, Save, SaveAs, synchronization, transaction, deletion, resolution or OverrideResult is called by this operation. The document stays open and unsaved, including any manual opening-time changes. Other commands retain their behavior. The installed add-in/current build and Windows guard run before input/environment REST; the selected RSN model is opened directly, without a selected-model REST existence claim.

The single-session manifest operation inspect-messages forbids local mode, Audit, closed-workset loading, rules, removal/parallel flags, verification data, fault injection and queues. Existing run/token/build/claim/version checks apply. The normal initialization/ExternalEvent and per-process primary logging are reused; handlers attach only during Execute and unsubscribe in finally. A non-job Revit remains dormant.

The default RSN://revit/Test/Test_S2_R25.rvt is a control for the new inspection pipeline. It is not a dimension/coordination fixture. The owner can instead supply an agreed full RSN path, via the prompt or command argument. No production source is opened by default. Native behavior of .24 is pending one owner TXT.

## Evidence collected

messageInspectionCatalog reads the two named built-in candidate definitions (DimensionReferencesInvalid and LinkInstanceNeedsReconcile) on the target runtime: GUID, localized severity/text, default resolution and applicable resolution captions. Each error is retained. Catalog presence is explicitly not an observed failure or accepted action.

For FailuresProcessing, GetDocument must be a valid new nonlinked main document outside the before-open Document.Equals snapshot. The context additionally requires this operation, own claim, active Execute, in-flight OpenAndActivateDocument and unfinished state. Foreign/linked/out-of-call cases are skipped and cannot pass the independent inspection review. No accessor or Revit object is retained beyond its callback.

Each messageInspectionFailure stores cycle number, scope, model/source, exact FailureDefinitionId GUID, severity/text, failing/additional element IDs, available/default resolution information and per-type IsFailureResolutionPermitted results. Permission/metadata exceptions remain diagnostic errors, never permission to resolve. All actions are manual. The old observation path remains unchanged for earlier operations; the new collector is reached only for inspect-messages.

After Open returns, the operation records actual detach/worksharing/loading state and main-document count, and emits messageInspectionCompleted with saved=false and the observed message count. Null outputPath and messagesInspected distinguish this from a saved model. Unknown/known dialogs remain manual with their actual ID/type/text. If an unknown dialog blocks Open, a partial TXT can be exported while the model remains pending.

## Independent review and limits

MessageInspection.Review rereads the canonical manifest, root plan, PID/start/claim, strict primary event stream and final result. It requires matching build/source/options, contiguous scope/time records, a complete two-definition catalog, exactly one own Open start/return pair, no save/automatic-rule/error evidence, scoped manual failure records only during that call, detached/open-workset postconditions and the non-save result. A partial/error/borrowed/late record cannot pass. The source-only e51885ce correction preserves independently validated opening/failure facts when completeness is unsuccessful; it does not remove skipped callbacks from the failed completeness verdict. TXT export recomputes this review and includes the manifest/claim and bound native journal; it does not trust a stored pass flag.

The returned check separately lists observed candidate keys. A successful control open with zero FailuresProcessing records has no observed candidates and cannot establish either rule. Native interpretation still needs the returned full journal and actual failure/resolution metadata. No complete П13/П14, foreign/post-queue behavior, native timeout/fault or failure-resolution success is claimed. Existing passed .23/.22.1 recipes must not be repeated.

Nine local groups exercise manifest restrictions, wrong-document/callback scope, catalog-only versus observed-candidate classification, export completeness and forged auto/save/observer/identity/plan/claim/result/late/permission-error cases. These use synthetic metadata, not Autodesk failures. Exact private 25.1.0.44 compilation checks the available API signatures; native catalog and FailuresProcessing delivery remain field gates.

## References and handoff

The official [failure handling guide](https://help.autodesk.com/cloudhelp/2024/ENU/Revit-API/files/Revit_API_Developers_Guide/Advanced_Topics/Failure_Posting_and_Handling/Revit_API_Revit_API_Developers_Guide_Advanced_Topics_Failure_Posting_and_Handling_Handling_Failures_html.html) describes callback-scoped access to failure information and its document. The [FailureDefinitionAccessor reference](https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/2abf9897-5ebf-a3bc-d40f-46632b0159fc.htm) lists definition/resolution inspection. These older/current references do not prove delivery for this opening path in 25.1; native evidence is required. No automatic rule is derived from a caption or unobserved candidate alone.

Updated 26 October handoff: use existing .24, install only if not already installed, run Inspect-Messages.cmd once and explicitly paste RSN://revit/Test/Test_ALL_R25.rvt instead of Enter for the old control. Use remembered root Enter/confirmation 1, agreed manual actions and one TXT before any AR inspection. No file-list/1/1/1 prompt, geometry assessment, save or reopen is required. An unknown window/error -> Ctrl+C, Export-Diagnostics.cmd if needed, and one partial TXT without retry. Updated exact Russian steps: ПРОВЕРКА размеров.txt; general command behavior remains in ПРОВЕРКА сообщений.txt. Fixture paths are now reported, but only native observations can validate the warning identifiers/actions.
