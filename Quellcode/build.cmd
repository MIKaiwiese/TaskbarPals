@echo off
rem Baut TaskbarPals.exe per Doppelklick, auch wenn PowerShell-Skripte gesperrt sind.
rem TaskbarPals vorher ueber das Tray-Menue beenden, sonst ist die exe gesperrt.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1" %*
if errorlevel 1 pause
