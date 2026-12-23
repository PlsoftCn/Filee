@echo off
rem Filee 2.7.0 - rebuilt from v2.7.0 source, portable data in .\data
cd /d "%~dp0build-out\win-x64"
if not exist "Filee.exe" (
  echo [ERROR] build-out\win-x64\Filee.exe not found.
  pause
  exit /b 1
)
start "" "Filee.exe"