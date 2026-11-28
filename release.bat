@echo off
rem Double-click to make the distribution zip (see tools\release.ps1).
chcp 65001 > nul
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\release.ps1" %*
echo.
pause
