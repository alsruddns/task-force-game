@echo off
setlocal
set "TF_QA_REVIEW_SCRIPT=%~dp0Show-Map01QaRecording.ps1"
powershell.exe -NoProfile -Command "[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false); $root = Join-Path ([Environment]::GetFolderPath('UserProfile')) 'AppData\LocalLow\Task Force\Task Force Game QA 41A\QA-Performance'; & $env:TF_QA_REVIEW_SCRIPT -RecordingRoot $root"
echo.
pause