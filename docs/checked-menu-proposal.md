# Diagnostic .38: separate checked-menu proposal projection

After native .37/a24e03bc passes menu collection, .38 adds a pure managed review of those same samples. It changes no launcher flag, operation, manifest, native reader, worker, menu action, document operation or automatic rule. Existing Inspect-Open-Menu.cmd/--inspect-open-menu/menu31/inspect-open-menu and terminal uiOpenMenuInspected remain unchanged. **No new owner run, installation or export is requested for this increment.**

## Evidence and scope

`UiMenuProposal.CheckedAll` first requires `UiOpenMenu.Bound`: exact owned popup/root/thread/owner/flags/HMENU/geometry/privacy/current file/selected row/context/native controls and unchanged before/after frames/items plus validated PNG. Only then does it evaluate the exact Russian25.1.0.44 five-item catalog observed in a24e03bc:

| Index | ID | Text after ASCII-space trim | Raw type/state/submenu |
| --- | --- | --- | --- |
|0|3271|Рабочий набор:|0/2/0|
|1|3193|Все|0/8/0|
|2|3179|Редактируемые|0/0/0|
|3|3180|Последний просмотренный|0/0/0|
|4|3181|Задать...|0/0/0|

Missing/extra/reordered/duplicate entries, different IDs/text, multiple/no checks, disabled/highlighted choices, separators, unknown types, submenus and changed frames reject. No translation/accelerator/Unicode-whitespace guessing or hidden2389 fallback is used. The disabled heading is accepted only in its observed raw state2. Raw state8 means the All entry is checked; it does not mean the entry was invoked.

The sample projection requires exactly two matching complete bound observations with increasing sequence/nondecreasing elapsed time, separated by at least300ms. Its identity includes the whole menu frame/items, dialog frame, current filename/folder and row runtime ID. Any projection error survives later samples. None/one/three samples, repeated/reversed sequence, different handles/state/geometry or insufficient separation reject.

## Receipt gate and output

Only `UiSelection.Review(menu:true)` supplies the final inspection verdict after its unchanged source/plan/manifest/command/version/user/PID/start/event/phase/callback/cancel/hash/two-model/zero-document/result checks. It feeds the projection only after the existing current-sample inventory and menu binding guards. `Finish(false)` always returns VisibleAllObserved=false, even with two valid matching samples. The projection helper is not an independent receipt validator; callers must not supply an unverified true verdict.

New nested `UiSelectionReview.MenuProposal` reports VisibleAllObserved, Issues, MatchingSamples, StableChoiceObserved, InspectionPassed and DefaultValueVerified=false. Export adds **ПРОВЕРКА ОТМЕТКИ ВСЕ В МЕНЮ** with a plain-language result. Failed inspection/catalog cannot become a positive checked-choice verdict. Partial sample facts remain separate. Old routes have no MenuProposal and retain their selector/rule/IsModified gates; they still reject menu payloads. The menu inspection result itself keeps ProposedAllObserved=false and DefaultValueVerified=false; no old receipt is retroactively rewritten.

This is proof of a checked visible choice in the captured popup for this selected file/session. It is **not** proof of a stored RVT default, loading behavior, persistence after reopening, generality to other builds/locales/users, geometry, or full requirementsv1.4 acceptance. A hover flag or a changed catalog intentionally requires analysis rather than a relaxed condition.

## Verification and next boundary

45 new groups test the exact catalog, privacy/file/native binding, time/sequence/stability/count boundaries, failed-inspection blocking and DTO roundtrip. Existing route/export tests additionally check isolation, failure gating, new TXT section and token exclusion. The native a24e03bc samples are replayed through the new projection and binding; the separate audited .37 receipt supplies the successful inspection verdict for that replay. That is reuse of already captured native evidence, **not a new .38 Windows/native export test**. Partial synthetic receipt export exercises the actual new TXT section and false verdict.

Build/package results and byte identities are recorded in release-diagnostic38.md after clean-source verification. No API/owner files/customer logs/images are included in Git/package. No unchanged .37 recipe repeat. The next native step should address a new unanswered opening/persistence/dirty-state boundary with a concrete separate plan, rather than recollecting the same menu.
