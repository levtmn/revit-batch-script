# Build and verify the diagnostic pilot

Prerequisites: .NET SDK 8.0.426 (global.json), Python 3 standard library, Git, and private target Revit 2025.1 reference DLLs. Never put Autodesk binaries in Git, CI artefacts or releases.

```sh
dotnet build tests/RevitBatch.Tests -c Release
dotnet tests/RevitBatch.Tests/bin/Release/net8.0/RevitBatch.Tests.dll
dotnet build src/RevitBatch.Addin -c Release -p:RevitApiDir=/private/path/to/2025-api
python3 scripts/build.py --api-dir /private/path/to/2025-api
```

`build.py` verifies API file versions through FileVersionInfo, runs independent tests, compiles the add-in, publishes a self-contained win-x64 folder and ZIP, converts CMD files to CRLF, adds module/reference hashes and rejects Autodesk-named binaries in the package. Use `--dotnet` for a non-PATH SDK and `--output` for a fresh output parent. Build a clean committed tree for a distributable BuildId; dirty builds are explicitly marked with a timestamp. Embedded symbols preserve source-line information without shipping private APIs.

`docs/ci-example.yml` is an inactive GitHub Actions example for independent tests on Windows and Linux. The available GitHub PAT lacks `workflow` scope, and GitHub rejected the initial workflow push. No workflow was installed or run; the owner can enable it later using a credential with the required permission. Add-in compilation uses private local references and is not claimed as CI integration. Neither CI nor a successful package proves live Revit/Server behaviour. Target instructions are in `ИНСТРУКЦИЯ диагностика.txt` (Russian).

Run the independent tests through `dotnet <path>/RevitBatch.Tests.dll` (as `scripts/build.py` does), not `dotnet run`: under `dotnet run` the synthetic-child tests (`ThreeQueueProbeTests`, `ParallelQueueProbeTests`, `ParallelRuleTests`, `BatchLocalTests`) receive the DLL path as `args[0]` instead of `--synthetic-parallel-child`, keep forking and exhaust memory (observed in the .56 build, 13 December 2026, and earlier on Linux).
