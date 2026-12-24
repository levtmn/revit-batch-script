@echo off
chcp 65001 >nul
setlocal
set "RB_BOOTDIR=%LOCALAPPDATA%\RevitBatch\boot"
if not exist "%RB_BOOTDIR%" mkdir "%RB_BOOTDIR%" 2>nul
if not exist "%RB_BOOTDIR%" set "RB_BOOTDIR=%TEMP%"
set "REVIT_BATCH_BOOT_LOG=%RB_BOOTDIR%\boot-%RANDOM%-%RANDOM%.log"
echo Revit Batch bootstrap >"%REVIT_BATCH_BOOT_LOG%"
ver >>"%REVIT_BATCH_BOOT_LOG%"
echo Executable: "%~dp0RevitBatch.Launcher.exe" >>"%REVIT_BATCH_BOOT_LOG%"
"%~dp0RevitBatch.Launcher.exe" %* 2>>"%REVIT_BATCH_BOOT_LOG%"
set "RB_EXIT=%ERRORLEVEL%"
rem Revit can retain the inherited stderr handle; never reopen its boot log for writing here.
echo ExitCode: %RB_EXIT% >"%REVIT_BATCH_BOOT_LOG%.exit.txt"
echo ExitCode: %RB_EXIT%
if not "%RB_EXIT%"=="0" type "%REVIT_BATCH_BOOT_LOG%"
echo.
echo Boot log: "%REVIT_BATCH_BOOT_LOG%"
echo Если Launcher не запустился, выполните Export-Emergency.cmd.
pause
exit /b %RB_EXIT%
