@echo off
rem Stops Yavir CRM; the data stays.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0yavir.ps1" stop
pause
