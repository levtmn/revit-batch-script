# Diagnostic .36: bounded rendering of the selected-file Open dialog

Native field update: [abfbd8f7](field-test-2026-11-01-visual40.md) verifies two readable1178×632 RGB PNGs, exact current file/control binding, cancel/no-open/unchanged source and full completion. The small arrow beside Open is visible, but its menu contents/workset value are not captured. No repeat/install/export/new owner action is requested. The one-run recipe below is historical.

Native .35/87eb5643 proves the selected file and anchored alias but not the visible workset representation. Open is owner drawn and exposes no UIA expansion state; hidden2389 is still unselected. Repeating those properties cannot reveal what Revit paints. This increment adds **diagnostic PNG renderings of the exact owned custom Open window to the existing TXT**. It uses the same Inspect-Workset-Choice.cmd/--inspect-workset-choice/menu30. No new command, popup expansion, input, automatic answer, document API open/save/sync/close or file cleanup is added. Requirements stay v1.4/full acceptance open.

## Scope and privacy before pixels

Only the choice route and a completed guarded selected-file proof can request rendering. The existing single non-UI MTA worker attempts at most **two** captures over its lifetime, including failed attempts. UIA nodes with excluded content prevent capture. Before allocating a bitmap, the reader checks:

1. The unique owned visible/enabled SysListView32/id1 → SHELLDLL_DefView → exact #32770 custom project Open dialog, using the existing native anchor guard.
2. Exact direct Open/id1/Button with Open caption and workset2389/ComboBox identities, own PID and bounded geometry. The Open button must be visible/enabled. Hidden2389 geometry is diagnostic and is not treated as visible content.
3. Completed enumeration of at most512 native descendants, all in the owned process and with no password Edit style. Incomplete/foreign/protected enumeration refuses pixels; no arbitrary window/desktop fallback is used.
4. The current filename/full folder equals the proven selected-file context. Existing selected-row/anchored alias/unique disk candidate checks stay unchanged.

The bitmap is at most **2048×1536**, 24-bit RGB, with **1MiB maximum encoded PNG**. Root/control rectangles and DPI are recorded, without changing DPI settings or moving/resizing any window. A second native frame and filename/folder context must agree after rendering. Changed, protected, foreign, late, failed or oversized results discard all pixel bytes and hashes and retain bounded status/error metadata. ContentAllowed is a required typed flag; token/password/authorization redaction remains unchanged. Allowed project filenames and paths may appear inside this exact dialog, under the owner's existing diagnostic-data authorization. No desktop, other application or native unknown warning is captured.

## Rendering and bounded scheduling

Microsoft's [PrintWindow](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-printwindow) asks the window owner to render into an offscreen DC through WM_PRINT. It is synchronous and may block. It runs **only on the existing single MTA task**, never the Revit callback/timer thread and never with a UI-thread join. The existing cooperative1500ms worker budget is checked before/after rendering/encoding/validation, but cannot cancel a blocked native call. A blocked renderer retains at most one background task and its bounded bitmap/DC; no replacement worker, retry loop, desktop screen copy or process kill is introduced. DC/bitmap/stream resources are disposed when the call returns. Owner cancellation/export remains the diagnostic exit route.

PrintWindow success is not proof that owner-drawn content is complete. The offscreen buffer starts magenta, so unpainted pixels remain recognizable. Blank/magenta/clipped content, DPI virtualization, rendering-side effects or a missing popup can limit the result. The image is a rendering, not a screen photograph or an atomic statement about all user input. No selector decision is made from its pixels or styles.

## Independent binding and export

UiAccessibleSnapshot.DialogVisual records status/method/native before/after frames and rectangles/current contexts/dimensions/byte length/SHA-256/PNG Base64/error. Complete images require equal native frames and full contexts, exact dimensions and bounded Base64/decoded bytes. PNG signature, IHDR RGB8/noninterlaced dimensions, chunk bounds/CRCs/IDAT/IEND and SHA-256 are checked. This envelope validation is not an independent image-quality or decompressed-pixel certification; returned frames must be decoded and visually inspected during field review.

Review checks each complete image against the **current sample** native parent/list/Open/workset controls and the independently proven selected file/context. Foreign/incomplete/protected/current-control mismatches reject; prior image metadata cannot bind a later unrelated sample. More than two attempts or image evidence in old default/selection operations rejects. **BoundDialogImages** separately counts current bound image payloads. Images are retained once per completed worker result in primary JSONL and the existing redacted TXT. No extra output image file is required from the owner. Export explains the count and that pixels do not automatically confirm worksets.

Images do not replace two visible selected/current native All observations, set ProposedAllObserved/DefaultValueVerified, or relax hash/cancel/no-open/initial-state/event/rule/IsModified gates. Error metadata is useful partial evidence; zero images and an incomplete proposal must not trigger an unchanged owner retry.

## Validation and new native boundary

Forty-two new adversarial groups cover ownership, window/parent/control identity, required privacy flags, dimensions/size/DPI, changed frames/context, PNG integrity, redaction round-trip, exact current-sample binding, two-attempt limits, partial export and isolation from visible All. Exact API compilation and managed/package checks are not native renderer proof.

One **new .36** install/same wrapper/single file click/10seconds/mouse Cancel/one TXT requests actual renderer delivery. No additional popup/Open/selection action is requested. Earlier .35 file-identity checks are not repeated as acceptance work; this handoff adds the missing visual artifact. On unsupported/unknown results preserve partial TXT and analyze before retry. Native image/geometry/readable rendering/current-sample delivery now passes byabfbd8f7; actual visible workset representation remains pending. Hidden-extension recovery, direct stored-default reading, AllEditable/IsModified cause/full geometry and complete acceptance remain open.
