# Diagnostic .36: owned dialog PNG delivery passes; visible workset proposal remains incomplete

Run **abfbd8f78c954f6c8af00db578ea2bff** verifies the new .36 **native owned-dialog rendering, PNG-to-TXT handoff and exact current selected-file/control binding**. Both PNGs decode and are readable. They show the expected selected Test_ALL and the complete custom Open dialog, including a small downward arrow immediately to the right of Open; **no visible workset selector or workset choice is shown**. The menu behind that arrow is not captured. Its contents/behavior must not be inferred from this image.

The owner followed the requested cancel-only recipe. Native cancellation/no-opening/unchanged source hash and full completion agree. The overall proposal gate correctly remains **passed=false** with exactly two missing-selector issues. This review changes documentation only: no new executable, rule, ZIP, installation, repeat or additional export. Requirements v1.4/full acceptance remain open.

## Identity and integrity

TXT **1,535,689 bytes**, SHA-256 **BA1EF0E4E106E498A5791DCE66542464C41B928CB8BB0CAA1D37C28E94E04584**, exported **2026-11-01T21:25:41.8407829Z**. All **50 events**, streams **13/33/4**, are contiguous, bound, monotonic and without primary-log write errors. Correct --inspect-workset-choice/operation/root/manifest/claim/PID/start/build/result agree. Owned Revit **PID9168**, start **2026-11-01T21:24:55.0760559Z**, exact **25.1.0.44**, Russian, EMU/e.svyatkina, Revit user **EkaterinaII**. Root **C:\revittest\Revit_Batch_2026.11.02.02.24.55** correctly uses UTC+05:00 across midnight. Enter reuses C:\revittest. Three environment serverProperties requests return200 in27/5/4ms; no source-model REST recheck is claimed.

BuildId **0.1.0+3ac5aa6c911c.3ac5aa6c911c1a86bb7d8dd74261f97104a0ecd4**. Returned build/launcher/installed module/exact API hashes match published .36. Preserved ZIP **34,088,615 bytes**, SHA-256 **E60D17575E45D4BA84BB176C42D5D97B64A356C2472764A986A7F52FED3D552F**, CRC/all274 inventory hashes/275 files agree. All12 frozen .27 provenance payloads match the original separately returned JSON/events and prior target. Raw RVT/runtime DLL bytes and unredacted session tokens remain absent. Source tag/release assets are unchanged.

## Current file and alias evidence

Twenty samples bind **PID9168/Open HWND1966872**. Ten complete exact full-filename/folder observations **seq19–28** span **7000ms**, with original provenance revitFilename13006.edit1001+folder13001. Scoped UIA delivers **9 pending/11 complete/0 truncated** trees and **597 typed ContentExcluded=false nodes**. Selected-file status is **3 unbound/2 noSingleSelection/6 complete**, without container errors. The six complete samples **seq20/22/23/24/25/27** span **5998ms**.

All six anchoredAlias proofs bind **SysListView32/id1 HWND1508948 → SHELLDLL_DefView329352 → Open1966872**. Own list/zero-HWND container/from-HWND reference share RuntimeId **[42,1508948]**, with distinct owned root **[42,1966872]**. Both beforeRowName/afterRowRead phases, native frames and comparisons agree in each sample. The selected full-name DataItem is visible/selected, its context is unchanged and its candidate scan completes with one expected RVT. **SelectedFileSamples=6/StableSelectedFileObserved=true/AnchoredAliasSamples=6** agree with replay. The .rvt extension is present in metadata and pixels, so hidden-extension recovery remains unexercised.

## Two delivered PNGs and visual finding

| Field | Native observation |
| --- | --- |
| Sample sequences / separation | **20/22**, **999ms** |
| Method/status | PrintWindow /complete, error=null |
| Dimensions/format | **1178×632**, RGB PNG |
| Bytes per image | **49,638** |
| SHA-256, both images | **11D15016A28540F95703DDB2DFA3114AD657DB55A6345601F12D38FCF15C5A68** |
| Native bounds | left222/top250/right1400/bottom882 |
| DPI/checked descendants | **96 /30**, ContentAllowed=true |
| Open control | HWND3735614, Button/id1, visible/enabled, style1342376971/state0 |
| Hidden workset control | HWND1836306, ComboBox/id2389, invisible/current-empty/unselected |

Before/after native frames and full filename/folder contexts agree. Image anchors match the row-proof anchors; exact native parent/list/Open/workset controls match the current sample. Independent Python extraction verifies both Base64 payloads, lengths, hashes and Pillow decoding. Exact .36 Core replay independently validates **all20 inventories,6 selected-file proofs and2 bound PNGs**, including PNG CRC/envelope and current-sample binding. **BoundDialogImages=2** and the new plain-language TXT count agree. No third attempt/image/error record is delivered.

The two PNG byte sequences are identical. They are two bound observations, not two different views or proof of a continuously unchanged interval. Visual inspection of the decoded rendering shows the full Open/Cancel controls, expected selected **Test_ALL_R25_отсоединено.rvt**, its filename field, folder, file type and checked Create new local checkbox. There are **zero magenta placeholder pixels**; the relevant UI is readable rather than blank. This establishes useful rendering for these frames, not every renderer/OS/DPI or an atomic record of physical input. The model thumbnail is not a geometry/content acceptance test.

There is a **small separate downward arrow at the right edge beside Open**. The screenshot does not show its expanded content. It supports targeting a future bounded observation of that menu/presentation, not assuming its choices, clicking the main Open button, claiming a selected workset default or adding an automatic popup action. The apparent compound presentation must not be confused with a native split-button style: the recorded Button remains owner drawn.

All **280 native Button observations** carry style/state. All33 non-null expansion observations are Collapsed states of the ordinary filename/type/folder ComboBoxes; Open's UIA expansion state stays null. Native2389 remains hidden/unselected/current-empty despite its four-item catalog. There are **zero proposed-All samples**, and **ProposedAllObserved=false/DefaultValueVerified=false** remain correct. Pixels do not replace the existing two native selected/current All requirements.

## Cancellation and final source integrity

Full own **journal.0123.txt**, offset0, **338,468 bytes**, SHA-256 **747F43852688F3E52A034FAF89057A9E58A108B6D8D2AF28F3C1FE1599E4584C**, matches raw Base64 bytes. Within the posted OpenProject interval, one native **File Name/IDCANCEL** occurs at local **2026-11-02 02:25:39.787**, with no IDOK, collision/TaskDialog, createNewLocal, Content.Open, WorksetConfig, save/sync/close or automatic-answer marker. OpenAsLocalCheckBox=True is UI state, not actual local creation. Startup unsigned-add-in handling is outside this interval.

Two Accepted callbacks, seq29 cancellation, seq31 after-hash, seq32 full two-model revalidation and seq33 completion agree. **documentsAfter=0/defaultValueVerified=false/localFileOperation=false**, terminal **uiSelectionInspected** with null output/error and matching parent result are present. No opening/state/change, observer-failure or probeFailed event occurs. Process remains alive at export (reported working set929,202,176 bytes); post-exit/wrapper status is absent. The empty test Revit may close.

Original Test_ALL reports unchanged **51,924,992 bytes/SHA-2567355DCFFC9E534BAB114E4C9CAE7951743775DAAE128EA5232256B78C9A6CF31**. Both .27 results revalidate. **SourceHashCompared/SourceHashUnchanged/AfterHashPhaseValid/CollectionCompleted=true**, SourceModelsValidated=2. This verifies recorded values, phase binding and source revalidation; raw RVT bytes are absent, so no independent local RVT rehash/full geometry/server-content certification is claimed.

The full journal separately contains31 startup assembly conflicts and one foreign Collaborate MethodAccessException. They are not a demonstrated RevitBatch rendering failure or an established explanation for the absent workset field.

## Owner disposition and next boundary

**No repeat, reinstall, new export, cleanup or file replacement is needed.** Close empty test Revit if desired; preserve .27, current TXT and _logs. The .36 rendering increment has native delivery evidence. General workset proposal/default acceptance remains incomplete for its explicit requirements.

Next bounded implementation can observe the menu/presentation attached to the visible small arrow, while preserving selected-file/root/PID/native-popup identity, cancel/no-open/hash guards. The current image does not authorize assuming menu content, changing worksets, invoking Open/overwrite or automating input. Any future owner action must be part of a concrete new observation route and precise cancel-only guide; no new native recipe is prescribed by this review. Hidden-extension recovery, actual visible proposal/default loading, AllEditable/IsModified cause/full geometry and full acceptance remain open.

Ignored reproducible **artifacts/field-abfbd8f7/audit.py**, **validation.json**, **core-replay.json** and private **dialog-20.png/dialog-22.png** preserve extraction/provenance/package/API/event/anchor/image/hash/cancel/result/journal evidence. Images and raw customer data remain ignored and unpublished. No executable test suite is rerun for this documentation-only review.
