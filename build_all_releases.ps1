param(
    [switch]$SkipWindows,
    [switch]$SkipAndroid,
    [switch]$SkipWeb,
    [switch]$Release,
    [string]$DriveFolderId = "111UFsd5RtFqd1iPuLIwhGRlxCVU_JLQH",
    [Parameter(ValueFromRemainingArguments = $true)]
    [string[]]$ExtraArgs
)
# ==============================================================================
# Immune Vector — Unified Release Builder (Windows + Android APK + Web HTML5)
# Pass -Release or --release to automatically upload all built artifacts to
# Google Drive (Games/ImmuneVector) via the gdrive CLI.
# ==============================================================================
$ErrorActionPreference = "Stop"
$ProjectDir = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $ProjectDir

if ($ExtraArgs -and ($ExtraArgs -contains "--release" -or $ExtraArgs -contains "-release")) {
    $Release = $true
}

$AppVersion = "dev"
if (Test-Path "$ProjectDir\project.godot") {
    $projTxt = Get-Content "$ProjectDir\project.godot" -Raw
    if ($projTxt -match 'config/version="([^"]+)"') { $AppVersion = $Matches[1].Trim() }
}
$VerSuffix = if ($AppVersion -match '^v') { $AppVersion } else { "v$AppVersion" }

Write-Host ""
Write-Host "============================================================================" -ForegroundColor Cyan
Write-Host "  Immune Vector — Unified Release Pipeline ($VerSuffix)" -ForegroundColor Cyan
if ($Release) {
    Write-Host "  RELEASE MODE ENABLED: Will upload artifacts to Google Drive ($DriveFolderId)" -ForegroundColor Yellow
}
Write-Host "============================================================================" -ForegroundColor Cyan

$Artifacts = @()

if (-not $SkipWindows) {
    Write-Host ""
    Write-Host ">>> [STAGE 1/3] Building Windows 64-bit Standalone ZIP..." -ForegroundColor Magenta
    & "$ProjectDir\build_windows_release.ps1"
    if ($LASTEXITCODE -ne 0) { throw "Windows build failed with exit code $LASTEXITCODE" }
    $WinVer    = "$ProjectDir\dist\ImmuneVector_${VerSuffix}_Win64.zip"
    $WinLatest = "$ProjectDir\dist\ImmuneVector_Win64.zip"
    if (Test-Path $WinVer)    { $Artifacts += $WinVer }
    if (Test-Path $WinLatest) { $Artifacts += $WinLatest }
}

if (-not $SkipAndroid) {
    Write-Host ""
    Write-Host ">>> [STAGE 2/3] Building Android Sideload Release APK..." -ForegroundColor Magenta
    & "$ProjectDir\setup_and_build_apk.ps1" -SideloadRelease
    if ($LASTEXITCODE -ne 0) { throw "Android APK build failed with exit code $LASTEXITCODE" }
    $ApkVer    = "$ProjectDir\dist\ImmuneVector_${VerSuffix}.apk"
    $ApkLatest = "$ProjectDir\dist\ImmuneVector.apk"
    if (Test-Path $ApkVer)    { $Artifacts += $ApkVer }
    if (Test-Path $ApkLatest) { $Artifacts += $ApkLatest }
}

if (-not $SkipWeb) {
    Write-Host ""
    Write-Host ">>> [STAGE 3/3] Building WebAssembly HTML5 ZIP..." -ForegroundColor Magenta
    & "$ProjectDir\build_web_release.ps1"
    if ($LASTEXITCODE -ne 0) { throw "Web HTML5 build failed with exit code $LASTEXITCODE" }
    $WebVer    = "$ProjectDir\dist\ImmuneVector_${VerSuffix}_Web_HTML5.zip"
    $WebLatest = "$ProjectDir\dist\ImmuneVector_Web_HTML5.zip"
    if (Test-Path $WebVer)    { $Artifacts += $WebVer }
    if (Test-Path $WebLatest) { $Artifacts += $WebLatest }
}

if ($Release) {
    Write-Host ""
    Write-Host ">>> [RELEASE UPLOAD] Syncing artifacts to Google Drive folder $DriveFolderId..." -ForegroundColor Yellow
    $gdriveCmd = Get-Command gdrive -ErrorAction SilentlyContinue
    if (-not $gdriveCmd) {
        throw "gdrive CLI not found in PATH! Cannot upload release artifacts."
    }

    $existingJson = & gdrive readonly ls $DriveFolderId --max 100 --json
    if ($LASTEXITCODE -ne 0) { throw "Failed to list Google Drive folder $DriveFolderId" }
    $existingItems = @()
    if (-not [string]::IsNullOrWhiteSpace($existingJson)) {
        $parsed = $existingJson | ConvertFrom-Json
        if ($parsed -is [array]) { $existingItems = $parsed }
        elseif ($parsed.files)   { $existingItems = $parsed.files }
    }

    foreach ($art in $Artifacts) {
        $fileName = Split-Path -Leaf $art
        $mimeType = if ($fileName -match '\.apk$') { "application/vnd.android.package-archive" } else { "application/zip" }
        $match = $existingItems | Where-Object { $_.name -eq $fileName } | Select-Object -First 1
        if ($match) {
            Write-Host "  Updating existing Drive file: $fileName (ID: $($match.id))..." -ForegroundColor Cyan
            & gdrive mutate update $match.id $art --mime-type $mimeType
        } else {
            Write-Host "  Uploading new Drive file: $fileName..." -ForegroundColor Cyan
            & gdrive mutate upload $art --parent $DriveFolderId --mime-type $mimeType
        }
        if ($LASTEXITCODE -ne 0) { throw "Google Drive upload failed for $fileName" }
    }
    Write-Host "  All release artifacts synced to Google Drive!" -ForegroundColor Green
}

Write-Host ""
Write-Host "============================================================================" -ForegroundColor Green
Write-Host "  UNIFIED RELEASE COMPLETE ($VerSuffix)" -ForegroundColor Green
foreach ($art in $Artifacts) {
    $sz = [Math]::Round((Get-Item $art).Length / 1MB, 2)
    Write-Host "   - $(Split-Path -Leaf $art) ($sz MB)" -ForegroundColor Yellow
}
Write-Host "============================================================================" -ForegroundColor Green
