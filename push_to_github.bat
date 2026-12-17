@echo off
setlocal
cd /d "%~dp0"
set "PATH=C:\Program Files\Git\cmd;%PATH%"

echo ============================================================================
echo   Immune Vector — GitHub Repository Setup ^& Push (github.com/gaonmaor/ImmuneVector)
echo ============================================================================
echo.
echo Step 1: Opening GitHub with "ImmuneVector" pre-filled...
echo         Click the green "Create repository" button on the page that opens!
echo         (Leave "Add a README file" unchecked since we already have one.)
echo.
start "" "https://github.com/new?name=ImmuneVector&description=Immune+Vector+-+Bioluminescent+Microscopic+Volfied+by+Wonky+Wolf+Games+(Godot+4.7+.NET)"

echo Press any key AFTER you click "Create repository" on GitHub...
pause >nul

echo.
echo Step 2: Pushing main branch to https://github.com/gaonmaor/ImmuneVector.git ...
git remote set-url origin https://github.com/gaonmaor/ImmuneVector.git 2>nul || git remote add origin https://github.com/gaonmaor/ImmuneVector.git
git branch -M main
git push -u origin main

echo.
if %ERRORLEVEL% EQU 0 (
    echo ============================================================================
    echo   SUCCESS! Immune Vector is now live at:
    echo   https://github.com/gaonmaor/ImmuneVector
    echo ============================================================================
    start "" "https://github.com/gaonmaor/ImmuneVector"
) else (
    echo Push did not complete. Make sure you clicked "Create repository" at:
    echo   https://github.com/new?name=ImmuneVector
    echo and try running push_to_github.bat again!
)
pause
