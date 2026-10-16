# Environment evidence

Updated 16 October 2026. Statements below distinguish owner reports from local verification.

## Owner-reported target

- Windows build 19045.6456; clients have 32 GB RAM.
- Russian Revit 2021, 21.1.21.45, and Revit 2025, reported as 25.1.044. Only 2025.1/25.1.0.44 is supported by this pilot.
- `revit`, `revit.vertikal.local`, `192.168.0.99`; the owner also supplied UNC `\\revit`. It is not an RSN model path. Host/Accelerator role assignment is unconfirmed.
- The owner alone can access the target network. Internet egress and manual ZIP-in/TXT-out transfer are available.
- Local admin accounts, user-confirmed UAC. No known credential requirement; REST authentication remains untested.
- Dedicated test models are available. The change-request DOCX lists production paths. Dedicated `RSN://revit/Test/...` paths are in the consolidated specification; the pilot defaults to `RSN://revit/Test/Test_S1_R25.rvt`.

## Verified in development

- Supplied `/home/jinger/Revit 2025 API DLLs.zip` contains RevitAPI.dll and RevitAPIUI.dll, both with file version 25.1.0.44 and product version 20240516_1515(x64).
- Reference DLLs were extracted to a private cache outside Git and are not release contents. Build metadata records SHA-256 of both.
- Development host is Linux. .NET SDK 8.0.426 compiles independent code and the net8.0-windows/x64 add-in against those exact references.
- Independent tests use local synthetic HTTP responses and temporary files, never production paths.

## Still to obtain from returned TXT

Actual Revit.exe version/path, API hashes on each target, runtime/language and username, installed add-ins, unsigned-load trust, RSN.ini contents, endpoint/path encoding, DNS, REST status/authentication/proxy, available memory, and the bootstrap/ExternalEvent behaviour on the real workstation. No server configuration has been changed and no target-network access has been inferred from local results.
