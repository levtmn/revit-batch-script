# Environment evidence

Updated 16 October 2026 after reviewing the owner's RevitBatch.zip and revittest.zip. Raw archives and model binaries remain outside Git. See `field-test-2026-10-16.md` for evidence boundaries.

## Owner-reported target

- Windows build 19045.6456; clients have 32 GB RAM.
- Russian Revit 2021, 21.1.21.45, and Revit 2025, reported as 25.1.044. Only 2025.1/25.1.0.44 is supported by this pilot.
- `revit`, `revit.vertikal.local`, `192.168.0.99`; the owner also supplied UNC `\\revit`. It is not an RSN model path. Host/Accelerator role assignment is unconfirmed.
- The owner alone can access the target network. Internet egress and manual ZIP-in/TXT-out transfer are available.
- Local admin accounts, user-confirmed UAC. Per-user installation does not normally elevate.
- Dedicated test models are available. The change-request DOCX lists production paths. Dedicated `RSN://revit/Test/...` paths are in the consolidated specification; the pilot defaults to `RSN://revit/Test/Test_S1_R25.rvt`.

## Verified in development

- Supplied `/home/jinger/Revit 2025 API DLLs.zip` contains RevitAPI.dll and RevitAPIUI.dll, both with file version 25.1.0.44 and product version 20240516_1515(x64).
- Reference DLLs were extracted to a private cache outside Git and are not release contents. Build metadata records SHA-256 of both.
- Development host is Linux. .NET SDK 8.0.426 compiles independent code and the net8.0-windows/x64 add-in against those exact references.
- Independent tests use local synthetic HTTP responses and temporary files, never production paths.

## Verified by returned target evidence

- Workstation JAY, domain VERTIKAL, Windows account p.talan, Revit user Talan; Russian UI. Windows reports 10.0.19045 (revision .6456 is owner-reported).
- Revit.exe 25.1.0.44; API VersionNumber=2025, SubVersionNumber=2025.1, VersionBuild=25.1.0.44. Target API SHA-256 hashes match the compile references. Launcher runtime .NET 8.0.32.
- Physical memory total 34,226,757,632 bytes; about 24–25 GB available in startup snapshots. Twelve logical processors. These are snapshots, not peak-load measurements.
- All three server aliases resolve to 192.168.0.99. RSN.ini contains `revit`.
- Anonymous GET to `http://<alias>/RevitServerAdminRESTService2025/AdminRESTService.svc/serverProperties` repeatedly returns HTTP 200 for all three aliases, without proxy or Windows credentials. Raw ServerRoles=[0,1,2], Servers=["revit"], MachineName=REVIT. Role enum mapping and actual Accelerator routing are not inferred.
- `/Test/contents` returns HTTP 200 and lists Test_ALL_R25.rvt, Test_S1_R25.rvt and Test_S2_R25.rvt. An actual RSN download/open/local save of Test_S1_R25 succeeds.
- Installed RevitBatch modules and launcher match the f476b1db42e3 package. Bootstrap, ApplicationInitialized and ExternalEvent.Execute run successfully.
- Autodesk Collaborate throws MethodAccessException at startup and TypeLoadException during view activation. Cloud configuration endpoint config.uda.autodesk.com/config.json returns HTTP 403; OAuth token requests fail. These are separate from the working LAN REST service. Exact component mismatch or repair is not proven. New diagnostics record manifest assembly versions/hashes and loaded collaboration module paths/versions/hashes.
- Other add-ins include FutureBIM and ModPlus. Presence alone does not establish interference. None are disabled automatically.

No server configuration has been changed. Remaining checks: other clients, corrected-package installation and Russian path input, cloud component versions, repeated unattended readiness, peak memory with all worksets and parallel sessions. One client's success does not establish fleet-wide reachability or capacity.
