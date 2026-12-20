@echo off
setlocal
cd /d "%~dp0"
echo ============================================================================
echo   Immune Vector — One-Click Android APK Builder (dist\ImmuneVector_v*.apk)
echo   (Pass --release to also upload automatically to Google Drive)
echo ============================================================================
if /I "%~1"=="--release" (
    powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build_all_releases.ps1" -SkipWindows -SkipWeb --release %2 %3 %4
) else (
    powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0setup_and_build_apk.ps1" -SideloadRelease %*
)
pause
