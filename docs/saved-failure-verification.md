# Reopen saved failure-handling results (.28)

After native .27/0483b37d, `Verify-Saved-Failures.cmd` / `--verify-saved-failures` / menu 27 adds a separate read-only persistence gate. It does not rerun the list or broaden any automatic rule. Requirements remain v1.4.

## Source and compatibility

Only the pinned .27 BuildId `0.1.0+984b55ff58f9.984b55ff58f9fd0ed8cfec6156eba563fdfc087b` is accepted, with one group ordered Test_ALL then Test_S2, detach/no-Audit/all-open. The existing plan, queue, failure and parent-monitor reviewers recompute the source proof. Its manifest additionally binds schema, root, source array, options, rules and operation. Public plan/event/execution entry points still require the current BuildId; internal build-aware readers are used only by this explicitly pinned archive reader. No old manifest can execute under the new add-in.

Expectations come from accepted after-save dimension/link postconditions and final released worksets. Actual output paths and lengths must agree with source model verification. Source evidence and both RVT files must still exist in their original folder. A first selection SHA-256 captures each local RVT. Source hashes and redacted source evidence are frozen in the new manifest/root plan and recomputed before launch, on add-in validation, before opening, after closing, at final completion and on export. Evidence carries original file hashes plus separately hashed `redactedBase64`; its decoded content excludes credentials/session tokens and is not represented as byte-identical raw source evidence. The historical .27 report did not contain RVT hashes: this cannot prove unchanged bytes since its original save.

A matching AppData history RunId/run-location pointer supplies the latest eligible folder on Enter; otherwise the owner pastes the original results path. Windows/exact Revit build/current-installation checks precede input and REST. The existing environment collector still makes three anonymous serverProperties REST reads. This route skips source-model REST enumeration/rechecking and does not open the source RSN main documents; Revit itself may resolve linked models over the network.

## Native work

One owned new Revit process with the same Revit username starts empty. Each result opens sequentially with `OpenDocumentFile`, DoNotDetach, Audit=false and explicitly OpenAllWorksets. Only document API on the ExternalEvent callback is used. No transaction, automatic response/resolution, Save/SaveAs or synchronization is called. Existing list/probe routes retain their behavior.

The snapshot requires an independent central at the output path, workshared/not detached/unmodified/writable; matching user-workset IDs/names, all open, ownerless/noneditable; absent deleted dimensions; retained dimensions and links of the expected native types with present UniqueIds; and no remaining dimension/coordination warnings in the main document. IDs originate in .27, but historical element UniqueIds were not captured, so exact identity continuity beyond ID/type is not claimed. Only these warning definitions are enumerated for the final warning check.

An observer records open-time failure messages without modifying them. Failures of newly loaded linked documents remain untouched and are explicitly classified. A main/foreign/gap failure invalidates success. Only the expected missing-link TaskDialog is allowed as a manual opening interruption; native journal review must corroborate the owner's Ignore answer. Any dimension/coordination/unknown dialog requires a partial TXT without answering or retrying.

In `finally`, only the exact returned new background main document is closed with `Close(false)`. An active/foreign/linked document or a canceled close prevents success and is preserved. A thrown Open without a returned document never causes a global cleanup. The next model requires an empty document inventory, and completion also requires zero documents. The Revit application stays running. Other processes are never controlled.

## Independent evidence

Export recomputes the review rather than trusting a claimed summary. It binds canonical source/target manifests, current claim/PID/exact start/version/user/journal, strict contiguous monotonic primary events, initial empty/options, one Open and one Close(false) pair per output, snapshots between the pairs, and unchanged length/hash before and after each model. Extra save/API/action/error/foreign/late evidence, missing models, changed source evidence/files, or incomplete result cannot pass. A completion event is not used by the Launcher to race ahead of its result file. The TXT includes current manifest/claim, frozen redacted source provenance, all events and its own native journal.

Synthetic tests and exact API compilation alone do not prove native reopening. The selected native recipe now passes by [1b723dfc](field-test-2026-10-31-saved-reopen31.md); `ПРОВЕРКА повторного открытия.txt` is completed history and must not be repeated. No .27 rerun, manual save/reopen, view selection or 3D inspection is requested. Full geometry/parameter content, saved default loading, closed-workset variants, independent link files, multi-process variants and full acceptance remain separate gates.
