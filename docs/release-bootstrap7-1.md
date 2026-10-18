# Bootstrap-only hotfix for the field-verified .7 binaries

Published [v0.1.0-diagnostic.7-bootstrap.1](https://github.com/levtmn/revit-batch-script/releases/tag/v0.1.0-diagnostic.7-bootstrap.1), source `6a70903b6dce377c3b586804e0399f0fab2c0013`. Native base remains .7 / `7ecd6fc66a1b1ff37d134f49ccd32815dd9daafd`; a source diff confirms no changes under src/.

ZIP `RevitBatch-0.1.0-diagnostic.7-bootstrap.1.zip`, 3,209 bytes; SHA-256 `ACE86BACAF955EBFF51E6CEA8E06862156567F9FD314DC056A86A3BED4040F6D`. GitHub reports uploaded ZIP/checksum, draft=false, matching target, size and digest. Previous .7 native package is unchanged.

Archive contains exactly Start.cmd, Export-Emergency.cmd, Russian ИНСТРУКЦИЯ.txt and patch-info.json. Files come from the committed snapshot, not unrelated working-tree edits. Verified CRC, exact contents, CMD CRLF and manifest hashes. No EXE, DLL, RVT or private returned data are included. The original workspace's unrelated edit to ПРОВЕРКА сохранности.txt is preserved.

Fix avoids reopening boot.log for ExitCode after managed exit. A new .log.exit.txt stores that value and console displays it; emergency export includes the sidecar. This eliminates the identified conflicting write attempt without controlling Revit lifetime or changing its operations. Exact local handle ownership was not traced. Windows CMD/Wine is unavailable here, so disappearance of the warning is not runtime-verified. No managed test/build rerun was needed; the 36-group result belongs to the .7 native package, whose all-open field proof is in `field-test-2026-10-18-all-open8.md`.

Owner handoff: close paused Launcher windows, copy the two CMD files into the existing .7 folder beside RevitBatch.Launcher.exe, confirm replacement. No add-in reinstall or repeat of the successful model tests is needed. Observe a subsequent ordinary run; return emergency TXT if the warning recurs.
