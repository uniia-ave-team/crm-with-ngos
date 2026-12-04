@echo off
rem Restores Yavir CRM from one of its backups.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0yavir.ps1" restore
pause
