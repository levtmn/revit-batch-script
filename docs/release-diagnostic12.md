# Diagnostic .12 list-to-REST handoff (19 October 2026)

Adds a bounded diagnostic bridge from the field-verified list parser to REST availability checks. No Revit launch, add-in installation, model open/save, full §5 workflow or native acceptance is implied. Method and boundaries: `list-server-check.md`; owner protocol: `ПРОВЕРКА сервера.txt`.

- Executable commit: `080503730a74f7c7e6aed0315c9f901fc7c5fcf8`.
- BuildId: `0.1.0+080503730a74.080503730a74f7c7e6aed0315c9f901fc7c5fcf8`.
- ZIP: `RevitBatch-0.1.0-diagnostic-080503730a74.zip`, 33,570,067 bytes.
- SHA-256: `803C59B77343A612AA5C0A2628C8629088A3C6B2828C9C722B5F4DACF7632132`.
- Built from clean managed checkout with SDK 8.0.426 and exact private 25.1.0.44 API references. Zero warnings/errors. The primary checkout's pre-existing preservation-guide edit and unrelated DOCX work are excluded and retain their baseline hashes.
- 98/98 independent groups pass in the clean package build. Logic tests cover folders/ancestors/cache/order, multi-host outcomes, invalid schema/status, retry/settings/snapshots, missing-before-bypass, partial/cancel/incomplete evidence. Real loopback HTTP tests cover the complete new command plus transport status, redirects, credential policy and bounds. Two separate Linux CLI smoke runs exercise the direct flag and menu 11 + Enter: each issues exactly serverProperties + one shared-folder listing, produces a verified TXT and creates no Revit PID/RVT. Neither harness verifies Windows CMD or the deployed service.
- CRC, all 221 inventory entries/222 ZIP files, own module/build hashes, identical Core DLLs, 13 CMD CRLF, safe two-model default fixture, guide and settings match. No Autodesk binary, RVT, DOCX, add-in/session manifest is shipped. Package inventory and build-info accompany ignored local handoff evidence.

Release: https://github.com/levtmn/revit-batch-script/releases/tag/v0.1.0-diagnostic.12

Publication confirmed: draft=false/prerelease=true, exact target commit and both assets uploaded with matching sizes/SHA-256 digests. Local evidence: `artifacts/diagnostic12-handoff/`, `artifacts/diagnostic12-build.log`, `artifacts/diagnostic12-tests.log`, `artifacts/diagnostic12-api-build.log` and `artifacts/diagnostic12-cli-smoke/`. A later delivery-doc commit does not change the executable package.

Owner action is one Check-List-Server.cmd run, Enter for the known Test_S1/Test_S2 list and one returned TXT. No successful parser/native gate is repeated. Real Windows REST liveness/contents behavior for this command remains pending, as do real missing-folder/IIS filtering, authenticated/proxied variants, remaining Stage 1 native gates, naming/confirmation/session wiring, parallel processing, warning automation and full П01–П19 acceptance.
