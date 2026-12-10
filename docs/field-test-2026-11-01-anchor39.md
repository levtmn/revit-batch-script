# Diagnostic .35: native anchored selected-file proof delivered; proposal incomplete

Run **87eb5643ef984b3b8447e664aace9519** verifies the new .35 **anchoredAlias selected-file identity, both observation phases, completed candidate scan and control-presentation metadata delivery**. The owner completed the requested cancel-only flow. The overall proposal gate correctly remains **passed=false** because no visible selected/current native All value is observed. This review changes documentation only: no executable, rule, release asset, installation, repeat or additional export is requested. Requirements v1.4/full acceptance remain open.

## Identity and evidence integrity

TXT **1,281,144 bytes**, SHA-256 **E14E5B96F293EF2D01CD1B1485DD306574718C2F1BABE59539CA06F4D6E1E64A**, exported **2026-11-01T20:01:41.4868122Z**. All **45 events**, streams **13/28/4**, are contiguous, bound and monotonic without primary-log write errors. Exact --inspect-workset-choice/operation/root/manifest/claim/PID/start/build/result agree. Owned Revit **PID1032**, start **2026-11-01T20:00:54.8098746Z**, exact **25.1.0.44**, Russian, EMU/e.svyatkina, Revit username **EkaterinaII**. Root **C:\revittest\Revit_Batch_2026.11.02.01.00.54** correctly uses UTC+05:00 across midnight. Enter reuses C:\revittest. Three environment serverProperties requests return200; no source-model REST recheck is claimed.

BuildId **0.1.0+1dfa65579575.1dfa6557957587da7b66c2403a6b2a15139ac0c3**. Returned build/launcher/installed modules/exact API hashes match published .35. The preserved ZIP is **34,071,353 bytes**, SHA-256 **5852FEC062A38DDA4FDADC39227E81D938CAD7235BC36E25B965B3D6AF8515FB**; CRC/all274 inventory hashes/275 files agree. All12 frozen .27 provenance payloads match the original separately returned JSON/events and prior selected target. Raw RVT/runtime DLL bytes and unredacted session tokens remain absent. The tag and downloadable assets are unchanged.

## Positive native alias and selected row

Fifteen own custom Open-window samples bind **PID1032/window656890**. Five complete exact full-filename/folder observations **seq19–23** span **2000ms**, retaining provenance **revitFilename13006.edit1001+folder13001**. Scoped UIA delivers **7 pending/8 complete/0 truncated** trees and **435 typed ContentExcluded=false nodes**. FileSelection status is **3 unbound/3 noSingleSelection/2 complete**, with no container error.

The two complete selected-file samples **seq21/23**, **999ms** apart, record:

| Evidence | Observed value |
| --- | --- |
| Method/dialog | anchoredAlias /656890 |
| Native chain | SysListView32/id1 **1443412** → SHELLDLL_DefView **263816** → Open **656890** |
| List/from-HWND reference | own DataGrid, HWND1443412, class SysListView32, id1 |
| Selection container | own DataGrid, HWND0, empty class/id |
| List/container/reference RuntimeId | **[42,1443412]** |
| Root | own Window/#32770, HWND656890, distinct RuntimeId **[42,656890]** |
| Comparisons | SameElement/SameAsList/SameAsContainer all true |
| Phases | complete beforeRowName and afterRowRead in each sample |
| Frames | native before/after and across-phase identities agree; visible/enabled |
| Selected row | Test_ALL_R25_отсоединено.rvt, DataItem, selected=true/offscreen=false |
| Context/scan | filename/folder before=after; completed scan; one same-name candidate |

The independent audit also binds each anchor to the current native parent/list controls and current UIA DataGrid. Four complete phase records contain identity only, without Name/Value on identity objects. Runtime IDs are bounded current-desktop opaque comparisons, not permanent identities. This proves delivery of the positive adapter for the observed zero-HWND alias; it does not convert SameElement/HWND0 alone into permission. Foreign/protected/changed-frame branches remain managed-test evidence only.

**SelectedFileSamples=2, StableSelectedFileObserved=true, AnchoredAliasSamples=2** agree with the independently checked rows. In this run the filename already includes **.rvt**, so **hidden-extension recovery is not exercised**. No unchanged repeat is requested just to obtain that variant.

## Actual control presentation and remaining gap

All **210 native Button observations** include raw style/state, with ownership retained. Visible Open/id1/HWND460414 reports **style1342376971/BM_GETSTATE0** throughout; its low style value is0x0B. The captured UIA Button has **ExpandCollapseState=null**. The read-only Button/ComboBox property delivery succeeds, but **null is absence of delivered pattern state, not proof that a custom popup cannot exist**. The **24 non-null UIA expansion observations** are Collapsed states of the three ordinary filename/type/folder ComboBoxes.

Microsoft documents [owner-drawn buttons and split buttons](https://learn.microsoft.com/en-us/windows/win32/controls/button-styles) as distinct styles. The recorded Open style is consistent with owner-drawn presentation; neither its caption/style/state nor a missing UIA expansion state identifies the displayed workset choice. No screenshot/popup drawing is present. Inferring the actual visible workset representation from these data alone would exceed the evidence.

Native2389 remains **hidden, selectedIndex=-1, empty currentText** even when its four-item All/Editable/Last viewed/Specify catalog is populated. There are **zero native proposed-All observations**. The overall review has exactly the two expected selector issues. Successful selected-file proof cannot replace visible selector proof; **ProposedAllObserved=false/DefaultValueVerified=false** remain correct. No automatic popup action, selector exception or replacement rule is authorized by this result.

## Cancellation, unchanged source and completion

Full own **journal.0122.txt**, offset0, **338,279 bytes**, SHA-256 **2B26DFC612DEEB18D7F5B5A998578C9A84393DC6EA81FD964C51D400460324C0**, matches raw Base64 bytes. Within the posted OpenProject interval the native journal records one **File Name/IDCANCEL**, local **2026-11-02 01:01:39.303**, and no IDOK, collision/TaskDialog, createNewLocal, Content.Open, WorksetConfig, save/sync/close or automatic-answer marker. OpenAsLocalCheckBox=True is a UI flag, not local-file creation. Startup unsigned-add-in handling is outside this interval.

Two Accepted callbacks, seq24 cancellation, seq26 after-hash, seq27 full two-model revalidation and seq28 completion agree. **documentsAfter=0/defaultValueVerified=false/localFileOperation=false**, terminal **uiSelectionInspected** with null output/error and matching parent result are present. No model-open/state/change, observer-failure or probeFailed event occurs. The process is alive at export (reported working set925,396,992 bytes); post-exit/wrapper exit status is absent.

Original Test_ALL reports unchanged **51,924,992 bytes/SHA-2567355DCFFC9E534BAB114E4C9CAE7951743775DAAE128EA5232256B78C9A6CF31**. Both .27 results revalidate. **SourceHashCompared/SourceHashUnchanged/AfterHashPhaseValid/CollectionCompleted=true** and SourceModelsValidated=2 correctly separate equality, ordering and completion. Raw RVT bytes are absent: this verifies recorded value/phase binding, not an independent local RVT rehash or full geometry/server contents.

The full journal separately contains31 startup assembly conflicts and one foreign Collaborate MethodAccessException. They are not a RevitBatch observer failure or an established cause of the missing workset representation.

## Owner disposition and next development boundary

The new .35 file-identity increment has native evidence. **Do not repeat, reinstall, export again or remove existing files.** The empty test Revit may close; preserve the original .27 directory, current TXT and _logs. No new ZIP is produced by this review.

Next bounded development should target the actual workset-option presentation around the captured custom Open control, reusing existing native/UIA evidence. It must maintain independent file identity, cancel/no-open/source-hash guards and distinguish a presented option from a stored default. The current data do not justify clicking Open, expanding a popup, accepting hidden catalogs or assuming All. Any future owner action needs a concrete new observation route and clear cancel-only recipe. Hidden-extension recovery, visible proposal/default loading, AllEditable, post-open IsModified cause, full geometry and full acceptance remain open.

Ignored reproducible **artifacts/field-87eb5643/audit.py** and **validation.json** verify package/API/source payloads/events/current selection/anchor phases/presentation metadata/cancel/hash/result and full journal. Raw customer data remains ignored. No executable tests are rerun for this documentation-only review.
