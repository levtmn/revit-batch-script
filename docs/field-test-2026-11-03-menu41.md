# Diagnostic .37: native Open-adjacent menu inspection passes

Run **a24e03bc00194b1cbf8a58a1118ffd2a** supplies the first bound native popup-menu evidence. Two readable PNGs and native item states agree: the popup says **Рабочий набор:** and **Все** has a checkmark. This establishes the visible checked choice in these two observations for this selected file/user/session. It does not establish a stored default, a later opening result, persistence after reopening, other models/users, or full v1.4 acceptance.

The dedicated inspection review correctly returns **passed=true**, issues=[], **BoundMenuSamples=2/StableMenuObserved=true/BoundMenuImages=2** and terminal **uiOpenMenuInspected**. **ProposedAllObserved=false/DefaultValueVerified=false** remain deliberate route boundaries, not evidence that the visible checkmark is absent. Old selector/default/IsModified gates have not changed. This review changes documentation only; no new binary, rule, release asset, input or automatic response.

## Identity and independent integrity checks

TXT: **1,454,347 bytes**, SHA-256 **4C96ED45B798BDCE3419718FA447BEB2949C004F131D948C952F756C69E6BE8B**. All **52 primary events (13/35/4)** are contiguous, monotonic, source/run/build-bound and without log-write errors. Manifest/claim/plan/process/start/result agree: owned **PID4996**, start **2026-11-03T16:53:12.0140723Z**, Revit **25.1.0.44**, Russian, **EMU/e.svyatkina**, Revit username **EkaterinaII**. This is the same machine/user identity as the preceding field evidence; it does not test portability to another PC. Result directory **C:\revittest\Revit_Batch_2026.11.03.21.53.11** reflects UTC+05:00. Enter reused C:\revittest; three environment serverProperties requests returned200.

Source/BuildId: **8df2bb7653a9b5479ef8ce49b6414e73b63aa657 /0.1.0+8df2bb7653a9.8df2bb7653a9b5479ef8ce49b6414e73b63aa657**. Returned build/launcher/installed files/API hashes match the preserved published .37 package: **34,113,768 bytes**, SHA-256 **3D650008D2AC635EEDC7119C0B04CC1B96002B196B25BD226F48B948363927F4**. CRC/all276 inventory hashes/277 files agree. All12 frozen .27 provenance payloads equal the original independently returned JSON/events and previous target. No raw RVT/runtime DLL or usable session token is returned.

## Selected file and menu binding

There are **22 samples**, including **11 complete exact current-file/folder samples seq20–30 spanning12980ms**. UIA provides **9 pending/13 complete**,706 typed nodes. Six anchoredAlias selected-file proofs at **seq22/24/25/27/29/30** bind the original Test_ALL, unique candidate scan, stable context and both beforeRowName/afterRowRead phases. Native **SysListView32/id1 HWND1640376 → SHELLDLL_DefView3475438 → Open460406** agrees with current samples. The full .rvt filename is present; hidden-extension recovery is unexercised.

Menu observations are absent twice before opening, then complete at **seq25/27**, **1000ms apart**; no third non-absent attempt. Both bind **popup HWND527364, PID4996, thread15972=dialogThread, owner Open460406, GUI flags20 (0x14), class#32768, HMENU15533541**, visible and ContentAllowed=true, zero popup descendants. Root checked descendants30/DPI96. Root/menu/context/item frames agree before/after and with each current selected-file proof. Bounds **1142,791–1400,907** lie near Open **1172,884–1270,907**. Open HWND1247108 is visible/enabled Button/id1, style1342376971/state8; hidden2389 stays hidden/unselected/current-empty. Root/owner hint matches the same PID/thread/flags and exposes no Name/Value.

| Item | ID | Raw state | Observation |
| --- | --- | --- | --- |
| Рабочий набор: |3271|2|Disabled heading|
| Все |3193|8|Checked; visible checkmark agrees|
| Редактируемые |3179|0|No checkmark|
| Последний просмотренный |3180|0|No checkmark|
| Задать... |3181|0|No checkmark|

All five raw type values and submenu handles are0. Native state8 denotes a checked item; it is not evidence that the owner invoked that item. No submenu traversal or menu selection is recorded. GUI ownership/adjacency binds the observed menu to the dialog; it does not reconstruct physical input. The report does not independently record the Esc key or a continuously exposed10-second interval. It records two stable menu observations and the final native dialog cancellation.

## PNG delivery and exact Core replay

Each PNG is **258×116 RGB,2095 bytes**, identical SHA-256 **120D5E555E5BFCE1515DA21D4537BD4D149EF616788C637CD2656F1D00FAB468**. Both decode in Pillow, contain zero magenta placeholder pixels and visibly show the readable heading/four choices/checkmark at Все. Exact .37 Core independently replays **all22 inventories,6 selected-file proofs and2 bound menu PNGs**, including PNG envelope/CRC/hash/current-file/control/root/menu/context guards. Two identical frames are two observations, not proof of every intermediate state or other renderer/DPI behavior.

## Cancellation and source preservation

Full **journal.0128.txt**, offset0, **339185 bytes**, SHA-256 **5FC03583DE076229EFAAFE8221AF37F2ACFCEADAEA32E0B7B9EFA3F5316C9E0A**, matches the returned Base64 raw bytes. After posted OpenProject, native **File Name/IDCANCEL** appears at local **2026-11-03 21:54:30.207**. No IDOK, collision/TaskDialog, createNewLocal, Content.Open, WorksetConfig, save/sync/close or automatic-answer marker occurs in that interval. OpenAsLocalCheckBox=True is UI state, not local creation. There are no document-open/change/observer-failure events.

Two Accepted callbacks, cancellation31, after-hash33, full two-model revalidation34 and completion35 agree. Terminal uiOpenMenuInspected has null output/error; parent result matches. **documentsAfter=0/localFileOperation=false/defaultValueVerified=false**. Recorded Test_ALL length **51924992** and SHA-256 **7355DCFFC9E534BAB114E4C9CAE7951743775DAAE128EA5232256B78C9A6CF31** agree before/after, and both .27 results revalidate. SourceHashCompared/SourceHashUnchanged/AfterHashPhaseValid/CollectionCompleted=true. Raw RVTs are absent, so this is bound diagnostic integrity rather than an independent local RVT rehash or geometry test.

Thirty-one startup assembly conflicts and one foreign Collaborate MethodAccessException are separately present; they do not invalidate the completed menu capture or establish a dirty-state cause. PID4996 remains alive at export, with reported working set933691392 bytes. Empty test Revit may close; wrapper/post-exit status is not supplied.

## Disposition and next implementation boundary

**No repeat, reinstall, additional export, replacement or cleanup is needed.** Preserve .27 (both RVTs and _logs), this TXT and current logs. No old passed recipe is repeated. Next bounded development can explicitly evaluate the observed checked menu as a visible proposed choice under dedicated exact-file/menu/item/state/phase guards, separately from stored-default/persistence/opening acceptance. Do not silently relax old hidden2389/native-selector gates or turn this evidence into a menu click/automatic-answer rule. No new owner action is requested by this review.

Stored default/direct opening persistence, AllEditable/IsModified cause, hidden-extension recovery/full geometry and full requirementsv1.4 remain open. Ignored artifacts/field-a24e03bc/audit.py, validation.json, core-replay.json, replay/ and private menu-25.png/menu-27.png retain reproducible extraction/provenance/package/API/event/menu/hash/cancel/result evidence. Customer TXT/raw journals/images/RVT/private DLLs remain unpublished. Four owner files remain unchanged and unstaged. No executable suite is rerun for this documentation-only review.
