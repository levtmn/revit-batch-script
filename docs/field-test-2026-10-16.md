# Field evidence, 16 October 2026

Inputs: owner-supplied `/home/jinger/RevitBatch.zip` (AppData Local output) and `/home/jinger/revittest.zip` (C:\\revittest output). Analyzed as read-only ZIPs; text snapshots extracted under ignored `artifacts/field-20261016/`. RVT BasicFileInfo inspected directly from the ZIP as an OLE stream; no Revit model operations ran on the development machine. No raw manifests, archives or RVT files are committed.

## Runs and conclusions

Times below are UTC; successful folder name uses workstation time UTC+5.

| RunId | Start | Outcome |
| --- | --- | --- |
| 4dd101289be54390a85fcab4a4cd33eb | 18:26:50 | --diagnose completed; no model requested |
| b7e3fdb522804ce0ba604bd1886ba3f2 | 18:28:56 | --diagnose completed; no model requested |
| 58c3fe87f1de41fc9236522659558fba | 18:32:40 | --probe, confirmed 18:34:11, savedVerified 18:34:35 |
| 1bbe11676b6b46daa38f91fda86396f9 | 18:38:27 | --probe failed at output directory validation, before launch |

AppData's 58c3... folder contains the early diagnostic snapshot copied into the final folder. Its incomplete state is not another failed model attempt. Five boot logs do not establish five model runs. The successful boot log lacks an ExitCode line, but flushed API events, result and RVT corroborate completion; do not infer a crash from that omission.

Successful artifact: `C:\\revittest\\Revit_Batch_2026.10.16.23.34.11\\Test_S1_R25_Talan.rvt`, 51,949,568 bytes, SHA-256 `3B6E94ACC39703463C1A6CD29A75418087C40DB5B3BC4DEEF5A4222B6FA18FAB`. BasicFileInfo corroborates Worksharing=Local, Username=Talan, original RSN central, Format=2025, Build=20240516_1515(x64), Locale=RUS. Geometry and closed-workset element preservation cannot be validated by this metadata.

Process start 18:34:11.4622904Z; ready 18:34:25.218Z; probeCompleted 18:34:35.3465945Z. CreateNewLocal/Open/Save durations: 1304/7516/1254 ms. Report working set 1,219,366,912 bytes is a single sample, not peak memory or capacity.

## Journal attribution and limits

Line references below are to the journal excerpt in the successful TXT (locally `artifacts/field-20261016/journal-excerpt.txt`), not original journal physical line numbers.

- Around line 99, MethodAccessException in Autodesk.Revit.UI.Collaborate.CollaborateApplication.HandleApplicationInitialized accessing GetExtendedApiService<ICloudConfigurationProvider>. Add-in GUID 14F73F04-900E-4E24-8D85-44C71092B6E9 matches Autodesk.Collaborate.addin, pointing to `C:\\Program Files\\Autodesk\\Cloud Models for Revit 2025\\Collaborate.dll`.
- Around line 671, TypeLoadException for A360ExternalResources.A360ResourceServer from Autodesk.Revit.CloudWorksharing.DocumentManagement, version 25.1.0.0, in a ViewActivated callback registered by Collaborate. Component incompatibility is a hypothesis; on-disk versions and loaded paths were missing. Core API hashes match the compile references, so these errors do not establish an API reference mismatch in RevitBatch.
- OAuth token errors and config.uda.autodesk.com/config.json HTTP 403 concern cloud features. LAN Admin REST returns HTTP 200 and the actual RSN local-copy operation succeeds. Do not diagnose a blocked LAN Revit Server from the cloud 403.
- "File not found" messages with physical `...\\Revit 2025\\RSN:\\revit\\...` paths also refer to other recent models. A recent-file/model-browser filesystem lookup is a plausible interpretation, not proven attribution. These messages do not establish that Test_S1_R25 is missing: REST lists it and CreateNewLocal succeeds.
- Journal says CodeSet : 1251. The old exported journal contains 1471 U+FFFD characters because the exporter assumed UTF-8. Original journal bytes are absent from the supplied archives. Lost Cyrillic cannot be reconstructed from that TXT. JSONL document/workset names remain intact.

## Focused fixes

1. Output validation records original/normalized path, reason and exception, then re-prompts. Existing local directories remain required; nothing is silently created. The old generic exception omitted the path, so its exact cause cannot be recovered.
2. Journal export supports BOM Unicode, strict UTF-8 and labelled Windows-1251 fallback. Raw captured bytes (up to 2 MiB) and SHA-256 are embedded as Base64 in the same TXT; readable text stays limited to 1000 lines. Partial-line handling precedes decoding of a truncated tail.
3. Environment-only completion and prelaunch failure are described accurately; missing ready is flagged only if launch was attempted.
4. RunId-bound run-location.json connects initial AppData and final output folders. Export follows an accessible matching target; foreign/missing targets produce an incomplete-data warning. Old runs do not retroactively acquire pointers.
5. Read-only inventory captures manifest-referenced DLL versions/hashes and loaded collaboration module paths/versions/hashes. No add-ins are disabled and no Revit components updated.

Independent regression checks and builds are not Windows/Revit runtime verification of the corrected package.
