@echo off
rem Makes a backup of Yavir CRM now.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0yavir.ps1" backup
pause
