@echo off
rem Updates Yavir CRM to the latest version, with a backup first.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0yavir.ps1" update
pause
