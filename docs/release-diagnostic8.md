# Diagnostic .8 delivery (18 October 2026)

The next PLAN Stage 1 increment is a two-model sequential local-copy proof, with per-model checkpoints and final open-document evidence. It does not close the remaining Stage 1 gates or implement the full grouped launcher. Field protocol: `sequential-probe.md` and the Russian `ПРОВЕРКА две модели.txt`.

- Executable commit: `7dd9ef91d4d646ffaac77f507bbe7c91e65bff3e`.
- BuildId: `0.1.0+7dd9ef91d4d6.7dd9ef91d4d646ffaac77f507bbe7c91e65bff3e`.
- Built from a clean managed checkout using SDK 8.0.426 and the owner's private RevitAPI/RevitAPIUI 25.1.0.44 references. The primary checkout's pre-existing edit to `ПРОВЕРКА сохранности.txt` is excluded and preserved.
- Archive: `RevitBatch-0.1.0-diagnostic-7dd9ef91d4d6.zip`, 33,494,816 bytes.
- SHA-256: `5E83717F91557040DA39FB8CB226150CE9A30C515CF500F5583F4D98FFEF1387`.
- 210 ZIP files; all 209 inventory entries and module/build-info hashes checked, CRC passed, every CMD uses CRLF without BOM. Both new command and Russian handoff are present; the boot-log sidecar fix is included. No Autodesk API binary or RVT is packaged.
- Clean-build tests: 42/42 independent groups; Launcher/add-in build with zero warnings/errors. Tests use fake operation delegates and synthetic loopback HTTP, not Revit.
- Native two-model callback chaining, actual open/save/recovery and final UI availability are unverified until the owner's TXT returns. Stored UI defaults, remaining variants, linked models, minimized/background runs, parallel proof, full batch and П01–П19 remain pending. Existing .7 native evidence applies to that earlier build/operation, not runtime proof of this refactor. Windows runtime confirmation of the inherited-log wrapper fix is also pending.

Release: https://github.com/levtmn/revit-batch-script/releases/tag/v0.1.0-diagnostic.8

Local packaging evidence is retained under ignored `artifacts/diagnostic8-handoff/`, including `package-validation.json`, build-info, ZIP checksum and release notes. After upload, the GitHub release API confirms published prerelease (draft=false), the exact executable target, both assets uploaded and ZIP size/digest equal to local evidence. The response is retained as `github-release.json`. No model rerun is claimed by publication.
