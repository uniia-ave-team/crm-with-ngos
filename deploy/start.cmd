@echo off
rem Starts Yavir CRM and opens it in the browser.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0yavir.ps1" start
if errorlevel 1 pause
