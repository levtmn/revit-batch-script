@echo off
chcp 65001 >nul
setlocal
set "RB_REPORT=%TEMP%\RevitBatch_Emergency_%RANDOM%-%RANDOM%.txt"
echo Revit Batch emergency report >"%RB_REPORT%"
ver >>"%RB_REPORT%"
echo Date: %DATE% %TIME% >>"%RB_REPORT%"
echo === Boot logs === >>"%RB_REPORT%"
for %%F in ("%LOCALAPPDATA%\RevitBatch\boot\boot-*.log" "%LOCALAPPDATA%\RevitBatch\boot\boot-*.log.exit.txt" "%TEMP%\boot-*.log" "%TEMP%\boot-*.log.exit.txt") do if exist "%%~fF" type "%%~fF" >>"%RB_REPORT%"
echo Перетащите папку задания сюда. Enter — только сведения запуска.
set /p "RB_FOLDER=Папка: "
set "RB_FOLDER=%RB_FOLDER:"=%"
if not defined RB_FOLDER goto done
if exist "%RB_FOLDER%\_logs" set "RB_FOLDER=%RB_FOLDER%\_logs"
for %%N in (run-plan.json environment.json settings.snapshot.json build-info.json session-1.pid.json session-1.result.json verification-summary.json verification-controlled.json verification-source.json verification-output.json) do if exist "%RB_FOLDER%\%%N" (
  echo === %%N === >>"%RB_REPORT%"
  type "%RB_FOLDER%\%%N" >>"%RB_REPORT%"
  echo. >>"%RB_REPORT%"
)
for %%F in ("%RB_FOLDER%\*.events.jsonl") do if exist "%%~fF" (
  echo === %%~nxF === >>"%RB_REPORT%"
  type "%%~fF" >>"%RB_REPORT%"
  echo. >>"%RB_REPORT%"
)
:done
echo Отчёт: "%RB_REPORT%"
echo Передайте этот TXT разработчику. Manifest с токеном не включается.
pause
