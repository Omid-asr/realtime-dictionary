@echo off
rem Installs the Realtime Dictionary app for this Windows user, or puts a newer build in place.
rem Double-click it. What it does is in tray\install.ps1; how to set up the browsers, in INSTALL.md.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0tray\install.ps1" %*
echo.
pause
