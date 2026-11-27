@echo off
setlocal
set "IIS_CHECK_POWERSHELL=%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe"
if exist "%SystemRoot%\Sysnative\WindowsPowerShell\v1.0\powershell.exe" set "IIS_CHECK_POWERSHELL=%SystemRoot%\Sysnative\WindowsPowerShell\v1.0\powershell.exe"
"%IIS_CHECK_POWERSHELL%" -NoProfile -ExecutionPolicy Bypass -File "%~dp0Check-IIS.ps1"
set "IIS_CHECK_EXIT=%ERRORLEVEL%"
echo(
pause
exit /b %IIS_CHECK_EXIT%
