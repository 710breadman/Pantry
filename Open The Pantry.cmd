@echo off
setlocal
set "pantryExe=%~dp0release\ThePantry\ThePantry.exe"
if not exist "%pantryExe%" (
    echo The Pantry release is missing. Build it with build-release.ps1, then open this launcher again.
    pause
    exit /b 1
)
start "" "%pantryExe%"
