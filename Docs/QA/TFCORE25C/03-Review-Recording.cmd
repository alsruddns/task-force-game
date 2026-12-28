@echo off
setlocal
set "TF_QA_REVIEW_SCRIPT=%~dp0Show-Map01QaRecording.ps1"
powershell.exe -NoProfile -Command "[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false); & $env:TF_QA_REVIEW_SCRIPT"
echo.
pause
