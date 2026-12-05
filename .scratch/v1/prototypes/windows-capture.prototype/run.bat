@echo off
rem PROTOTYPE, throwaway: Windows capture test (ticket 08). Double-click to start; quit from the tray icon.
cd /d "%~dp0"
start "" .venv\Scripts\pythonw.exe capture_test.py
