# Diagnostic .56 pre-release: ТЗ v1.5 path input and remembered list file

**Published to GitHub as pre-release [`v0.1.0-diagnostic.56`](https://github.com/levtmn/revit-batch-script/releases/tag/v0.1.0-diagnostic.56).** Annotated tag `v0.1.0-diagnostic.56` points to the exact source commit below. Uploaded ZIP and `.sha256` sidecar sizes and SHA-256 digests match the validated local bytes.

- Source: `6373d438e099c11c5a7039601a6d7f5e201b874a` (`origin/claude/stoic-maxwell-zbe8ru`)
- BuildId: `0.1.0+6373d438e099.6373d438e099c11c5a7039601a6d7f5e201b874a` (`dirty: false`)
- ZIP: `RevitBatch-0.1.0-diagnostic-6373d438e099.zip`
- Bytes: 34,234,638
- SHA-256: `FEC7DA6BA03EE7A1140DF7B03B1C683C2310A4B6AFDC6BDE771D916D33D763D2`
- Sidecar: `RevitBatch-0.1.0-diagnostic-6373d438e099.zip.sha256` (111 bytes, SHA-256 `5C67F4755F9CB8E116BFCF2E6B40B849914FD06CCE083E09CE028207065152C6`)

Clean SDK `8.0.426` (`linux-arm64`) build from a separate clean worktree at `6373d438e099c11c5a7039601a6d7f5e201b874a`: **799/799 test groups passed** (including **6/6 new `PathInputTests` groups**: `Typed, dropped…`, `List prompt offers…`, `A missing remembered…`, `List and output preferences…`, `Output folder rejects several…`, `List validation remembers…`), zero warnings and zero errors. Exact private Revit 2025.1 API (`25.1.0.44`) build of `RevitBatch.Addin`: **0 warnings, 0 errors** (`RevitAPI.dll` SHA-256 `899B8EDC7180BE05A7B57D68B1F811E72337B1A0F80843E797544B5217352A40`, `RevitAPIUI.dll` SHA-256 `9E0ED419006A69E3B4F9816141DB5F0913870238D4A486578314827E7712E4CD`). The add-in source is unchanged from `.55` (`482a1661ae3c08d5c1cd07dd3875c67701935ba3`) apart from the embedded `BuildId`.

Package validation passes: ZIP CRC OK, **299 total files**, **298/298 `package-sha256.json` inventory hashes** verified, `.sha256` sidecar exact match, **41/41 CRLF `.cmd` wrappers**, `build-info.json == addin/build-info.json`, **5/5 own module hashes** (`RevitBatch.Core.dll` and `addin/RevitBatch.Core.dll` `54D1FD76A025B1B6216DC1501D11EAA44EE2E2787C2F47E927FE428AF710B9BE`, `RevitBatch.Launcher.dll` `E0B8D6B7C1EEDD325BA72AA01DF1898C465EA108F631667B88533FE5546890C2`, `RevitBatch.Launcher.exe` `2990CEF468E014243153588131678D792F68EEF7736A7F20D6530E05D0D6DB37`, `addin/RevitBatch.Addin.dll` `667867DA57464F9BB65F5479D481D458F44CF5C70A2816966DF9EDDF8B0AD0D2`), **2/2 exact reference API hashes**, **4/4 rule/settings files**, **17/17 examples**, **44/44 guides**, and exclusions (no Autodesk DLLs, `.docx`, `.rvt`, `.png`, `.pdb`, or `handoffs/`).

Linux CLI validation (isolated temporary `HOME`/`XDG_DATA_HOME`, real profile `preferences.json` untouched) executed the `net8.0` Release `RevitBatch.Launcher.dll` from the exact same `BuildId=0.1.0+6373d438e099.6373d438e099c11c5a7039601a6d7f5e201b874a` build with the exact packaged `examples/`, `settings.json`, `build-info.json`, and rule files extracted from the ZIP (the published `win-x64` `RevitBatch.Launcher.dll` is PE32+ `x86-64` and cannot load directly on an `arm64` Linux runtime):
- `--validate-list` accepted `"<example path>` (one trailing quote deleted);
- `--validate-list` with two quoted paths printed `Укажите один путь: строка содержит несколько путей или лишние кавычки.`, re-prompted, accepted a single half-quoted path with spaces, saved `listFile` into the temporary `preferences.json`, and offered `(Enter — <path>):` on the next run;
- **39/39 Linux CLI flag/menu guards** (21 flags + 18 menu routes) stopped before input/REST/process and produced 1 diagnostic TXT each.

Test-runner observation (no code/test edits made): invoking `dotnet run --project tests/RevitBatch.Tests -c Release` on Linux launched the apphost (`RevitBatch.Tests`) as `Environment.ProcessPath`, causing synthetic child-process tests (`ThreeQueueProbeTests.cs:152`, `ParallelQueueProbeTests.cs:212`, `ParallelRuleTests.cs:166`, `BatchLocalTests.cs:267`) to pass `RevitBatch.Tests.dll` as `args[0]` instead of `--synthetic-parallel-child` and recursively re-run the suite until OOM. Running via `dotnet build tests/RevitBatch.Tests -c Release` followed by `dotnet tests/RevitBatch.Tests/bin/Release/net8.0/RevitBatch.Tests.dll` (the exact invocation used by `scripts/build.py`) runs `dotnet` as `Environment.ProcessPath` and passes all 799/799 groups cleanly.

**Unverified / open scope:** Native Windows execution of the `win-x64` package, owner acceptance test **П20** (`handoffs/build-diagnostic56/ПРОВЕРКА ввода путей.txt`), full ТЗ v1.5 acceptance, production-sized project load (П19), stored UI workset-default behavior, and comprehensive geometry/parameter identity remain unverified. Managed tests, Linux CLI checks, and clean Revit API compilation do not prove native Windows/Revit behavior.

Build, test, and CLI smoke logs stay gitignored under `artifacts/` (`diagnostic56-testbuild.log`, `diagnostic56-tests.log`, `diagnostic56-build.log`, `diagnostic56-cli-smoke.log`, `diagnostic56-out/`).
