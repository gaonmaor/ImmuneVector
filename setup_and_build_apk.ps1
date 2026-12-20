param(
    [switch]$SideloadRelease
)
# ==============================================================================
# Immune Vector — Automated Android APK Setup & Builder (Godot 4.7.2 .NET)
# Automatically reuses or installs portable OpenJDK 17, Android SDK,
# debug.keystore, and Godot 4.7.2 .NET Export Templates, then builds
# dist\ImmuneVector_vX.Y.Z.apk (+ dist\ImmuneVector.apk).
# ==============================================================================
$ErrorActionPreference = "Stop"
$ProjectDir = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $ProjectDir

$ToolsRoot    = "$env:LOCALAPPDATA\android-build"
$JdkRoot      = "$ToolsRoot\jdk17"
$AndroidSdk   = "$env:LOCALAPPDATA\Android\Sdk"
$TemplatesDir = "$env:APPDATA\Godot\export_templates\4.7.2.stable.mono"
$EditorCfg    = "$env:APPDATA\Godot\editor_settings-4.7.tres"
$DotnetRoot   = "$env:LOCALAPPDATA\dotnet-sdk-build"
$GodotExe     = if ($env:GODOT_EXE -and (Test-Path $env:GODOT_EXE)) {
    $env:GODOT_EXE
} else {
    "$env:USERPROFILE\Downloads\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe"
}
if (-not (Test-Path $GodotExe)) {
    $GodotExe = "$env:USERPROFILE\Downloads\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe"
}
if (-not (Test-Path $GodotExe)) {
    throw "Godot 4.7.2 .NET executable not found. Set GODOT_EXE to Godot_v4.7.2-stable_mono_win64_console.exe."
}

New-Item -ItemType Directory -Path $ToolsRoot -Force | Out-Null
New-Item -ItemType Directory -Path "$ProjectDir\dist" -Force | Out-Null

# ------------------------------------------------------------------------------
# [1/6] Portable OpenJDK 17
# ------------------------------------------------------------------------------
$JavaHome = $null
$ExistingJdk = Get-ChildItem -Path $JdkRoot -Directory -ErrorAction SilentlyContinue | Select-Object -First 1
if ($ExistingJdk -and (Test-Path "$($ExistingJdk.FullName)\bin\java.exe")) {
    $JavaHome = $ExistingJdk.FullName
}
if (-not $JavaHome) {
    Write-Host "[1/6] Downloading portable Microsoft OpenJDK 17..." -ForegroundColor Cyan
    $JdkZip = "$ToolsRoot\jdk17.zip"
    Invoke-WebRequest -Uri "https://aka.ms/download-jdk/microsoft-jdk-17-windows-x64.zip" -OutFile $JdkZip
    Expand-Archive -Path $JdkZip -DestinationPath $JdkRoot -Force
    Remove-Item $JdkZip -Force
    $JavaHome = (Get-ChildItem -Path $JdkRoot -Directory | Select-Object -First 1).FullName
}
Write-Host "[1/6] OpenJDK 17 ready at: $JavaHome" -ForegroundColor Green
$env:JAVA_HOME = $JavaHome
$env:PATH = "$JavaHome\bin;$DotnetRoot;$env:PATH"

# ------------------------------------------------------------------------------
# [2/6] Android SDK Command-Line Tools & Platform 35
# ------------------------------------------------------------------------------
$SdkManager = "$AndroidSdk\cmdline-tools\latest\bin\sdkmanager.bat"
if (-not (Test-Path $SdkManager)) {
    Write-Host "[2/6] Downloading Android SDK Command-Line Tools..." -ForegroundColor Cyan
    New-Item -ItemType Directory -Path "$AndroidSdk\cmdline-tools" -Force | Out-Null
    $CmdZip = "$ToolsRoot\cmdline-tools.zip"
    Invoke-WebRequest -Uri "https://dl.google.com/android/repository/commandlinetools-win-11076708_latest.zip" -OutFile $CmdZip
    $TmpCmd = "$ToolsRoot\cmdline-extract"
    if (Test-Path $TmpCmd) { Remove-Item $TmpCmd -Recurse -Force }
    Expand-Archive -Path $CmdZip -DestinationPath $TmpCmd -Force
    if (Test-Path "$AndroidSdk\cmdline-tools\latest") { Remove-Item "$AndroidSdk\cmdline-tools\latest" -Recurse -Force }
    Move-Item -Path "$TmpCmd\cmdline-tools" -Destination "$AndroidSdk\cmdline-tools\latest" -Force
    Remove-Item $CmdZip -Force
}

if (-not (Test-Path "$AndroidSdk\platforms\android-35") -and -not (Test-Path "$AndroidSdk\platforms\android-34")) {
    Write-Host "[2/6] Installing Android SDK Platform 35 & Build-Tools 35.0.0..." -ForegroundColor Cyan
    $yes = ("y`n" * 30)
    $yes | & $SdkManager --sdk_root="$AndroidSdk" --licenses | Out-Null
    & $SdkManager --sdk_root="$AndroidSdk" "platform-tools" "platforms;android-35" "build-tools;35.0.0"
}
Write-Host "[2/6] Android SDK ready at: $AndroidSdk" -ForegroundColor Green
$env:ANDROID_HOME = $AndroidSdk

# ------------------------------------------------------------------------------
# [3/6] Android Debug Keystore
# ------------------------------------------------------------------------------
$KeystoreDir  = "$env:USERPROFILE\.android"
$KeystorePath = "$KeystoreDir\debug.keystore"
if (-not (Test-Path $KeystorePath)) {
    Write-Host "[3/6] Generating Android debug.keystore..." -ForegroundColor Cyan
    New-Item -ItemType Directory -Path $KeystoreDir -Force | Out-Null
    & "$JavaHome\bin\keytool.exe" -keyalg RSA -genkeypair -alias androiddebugkey -keypass android -keystore $KeystorePath -storepass android -dname "CN=Android Debug,O=Android,C=US" -validity 9999 -deststoretype pkcs12
}
Write-Host "[3/6] Debug keystore ready at: $KeystorePath" -ForegroundColor Green

# ------------------------------------------------------------------------------
# [4/6] Godot 4.7.2 .NET Export Templates
# ------------------------------------------------------------------------------
if (-not (Test-Path "$TemplatesDir\android_debug.apk")) {
    Write-Host "[4/6] Downloading Godot 4.7.2 .NET Export Templates (~850 MB, one-time download)..." -ForegroundColor Cyan
    New-Item -ItemType Directory -Path $TemplatesDir -Force | Out-Null
    $TpzZip = "$ToolsRoot\Godot_v4.7.2-stable_mono_export_templates.zip"
    $TpzUrl = "https://github.com/godotengine/godot/releases/download/4.7.2-stable/Godot_v4.7.2-stable_mono_export_templates.tpz"
    Invoke-WebRequest -Uri $TpzUrl -OutFile $TpzZip
    $TmpTpz = "$ToolsRoot\tpz-extract"
    if (Test-Path $TmpTpz) { Remove-Item $TmpTpz -Recurse -Force }
    Expand-Archive -Path $TpzZip -DestinationPath $TmpTpz -Force
    Get-ChildItem -Path "$TmpTpz\templates\*" | Move-Item -Destination $TemplatesDir -Force
    Remove-Item $TmpTpz -Recurse -Force
    Remove-Item $TpzZip -Force
}
Write-Host "[4/6] Godot 4.7.2 .NET Export Templates ready!" -ForegroundColor Green

# ------------------------------------------------------------------------------
# [5/6] Configure Godot Editor Settings (Java SDK, Android SDK & Keystore paths)
# ------------------------------------------------------------------------------
$GodotKeystoreDir = "$env:APPDATA\Godot\keystores"
New-Item -ItemType Directory -Path $GodotKeystoreDir -Force | Out-Null
Copy-Item -Path $KeystorePath -Destination "$GodotKeystoreDir\debug.keystore" -Force

if (Test-Path $EditorCfg) {
    Copy-Item -Path $EditorCfg -Destination "$EditorCfg.bak" -Force
    $cfgText   = Get-Content $EditorCfg -Raw
    $javaSlash = $JavaHome -replace "\\", "/"
    $sdkSlash  = $AndroidSdk -replace "\\", "/"
    $ksSlash   = $KeystorePath -replace "\\", "/"

    if ($cfgText -match 'export/android/java_sdk_path\s*=\s*"[^"]*"') {
        $cfgText = $cfgText -replace 'export/android/java_sdk_path\s*=\s*"[^"]*"', "export/android/java_sdk_path = `"$javaSlash`""
    } else {
        $cfgText += "`nexport/android/java_sdk_path = `"$javaSlash`"`n"
    }

    if ($cfgText -match 'export/android/android_sdk_path\s*=\s*"[^"]*"') {
        $cfgText = $cfgText -replace 'export/android/android_sdk_path\s*=\s*"[^"]*"', "export/android/android_sdk_path = `"$sdkSlash`""
    } else {
        $cfgText += "export/android/android_sdk_path = `"$sdkSlash`"`n"
    }

    if ($cfgText -match 'export/android/debug_keystore\s*=\s*"[^"]*"') {
        $cfgText = $cfgText -replace 'export/android/debug_keystore\s*=\s*"[^"]*"', "export/android/debug_keystore = `"$ksSlash`""
    }
    Set-Content -Path $EditorCfg -Value $cfgText -Encoding UTF8
}
Write-Host "[5/6] Configured Godot 4.7 Android SDK & JDK paths." -ForegroundColor Green

# ------------------------------------------------------------------------------
# [6/6] Ensure .NET 9.0 SDK + Build C# Assembly & Export Android APK
# ------------------------------------------------------------------------------
$env:DOTNET_ROOT = $DotnetRoot
$DotnetExe = "$DotnetRoot\dotnet.exe"
$sdks = if (Test-Path $DotnetExe) { (& $DotnetExe --list-sdks) -join "`n" } else { "" }
if ($sdks -notmatch "9\.0\.") {
    Write-Host "[6/6] Installing portable .NET 9.0 SDK required by Godot 4.7.2 Android template..." -ForegroundColor Cyan
    $installScript = "$ToolsRoot\dotnet-install.ps1"
    if (-not (Test-Path $installScript)) {
        Invoke-WebRequest -Uri "https://dot.net/v1/dotnet-install.ps1" -OutFile $installScript
    }
    powershell -NoProfile -ExecutionPolicy Bypass -File $installScript -Channel 9.0 -InstallDir $DotnetRoot -NoPath
}

$HasReleaseKeystore = (
    -not [string]::IsNullOrWhiteSpace($env:GODOT_ANDROID_KEYSTORE_RELEASE_PATH) -and
    (Test-Path $env:GODOT_ANDROID_KEYSTORE_RELEASE_PATH) -and
    -not [string]::IsNullOrWhiteSpace($env:GODOT_ANDROID_KEYSTORE_RELEASE_USER) -and
    -not [string]::IsNullOrWhiteSpace($env:GODOT_ANDROID_KEYSTORE_RELEASE_PASSWORD)
)

# Resolve app version automatically from project.godot (fallback: export_presets.cfg)
$AppVersion = "dev"
if (Test-Path "$ProjectDir\project.godot") {
    $projTxt = Get-Content "$ProjectDir\project.godot" -Raw
    if ($projTxt -match 'config/version="([^"]+)"') { $AppVersion = $Matches[1].Trim() }
}
if ($AppVersion -eq "dev" -and (Test-Path "$ProjectDir\export_presets.cfg")) {
    $presetTxt = Get-Content "$ProjectDir\export_presets.cfg" -Raw
    if ($presetTxt -match 'version/name="([^"]+)"') { $AppVersion = $Matches[1].Trim() }
}
$VerSuffix = if ($AppVersion -match '^v') { $AppVersion } else { "v$AppVersion" }

$OutApk = "$ProjectDir\dist\ImmuneVector_$VerSuffix.apk"
if (Test-Path $OutApk) { Remove-Item $OutApk -Force }

function Invoke-GodotExport {
    param([string]$ModeFlag)
    $prevEap = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    $exportLog = "`n" | & $GodotExe --headless --path $ProjectDir $ModeFlag "Android" $OutApk 2>&1
    $exportExit = $LASTEXITCODE
    $ErrorActionPreference = $prevEap

    $skipNextLine = $false
    foreach ($line in $exportLog) {
        $txt = "$line"
        if ($txt -match 'export/android/shutdown_adb_on_exit') { $skipNextLine = $true; continue }
        if ($skipNextLine -and $txt -match '^\s*at:\s*_EDITOR_GET') { $skipNextLine = $false; continue }
        $skipNextLine = $false
        Write-Host $txt
    }
    return $exportExit
}

$CsprojPath = "$ProjectDir\ImmuneVector.csproj"
$CsprojBackup = Get-Content -Path $CsprojPath -Raw
$CsprojRestored = $false
$exportExit = 1

try {
    # Godot 4.7.2 non-Gradle Android export template requires net9.0 while Desktop stays on net8.0
    $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
    $net9Csproj = $CsprojBackup -replace '<TargetFramework>net8\.0</TargetFramework>', '<TargetFramework>net9.0</TargetFramework>'
    if ($net9Csproj -ne $CsprojBackup) {
        Write-Host "[6/6] Temporarily targeting net9.0 in ImmuneVector.csproj for Godot 4.7.2 Android template..." -ForegroundColor DarkCyan
        [System.IO.File]::WriteAllText($CsprojPath, $net9Csproj, $utf8NoBom)
    }

    if ($HasReleaseKeystore) {
        Write-Host "[6/6] Building Immune Vector ($VerSuffix, Release) and exporting Play-Store-signed Release APK..." -ForegroundColor Cyan
        & $DotnetExe build "$CsprojPath" -c Release --nologo
        if ($LASTEXITCODE -ne 0) { throw "dotnet build (Release) failed with exit code $LASTEXITCODE" }
        $exportExit = Invoke-GodotExport "--export-release"
    } elseif ($SideloadRelease) {
        Write-Host "[6/6] SIDELOAD RELEASE MODE: Building optimized Release APK signed with local debug.keystore." -ForegroundColor Yellow
        Write-Host "      (For Play Store distribution, set GODOT_ANDROID_KEYSTORE_RELEASE_PATH/USER/PASSWORD.)" -ForegroundColor Yellow
        & $DotnetExe build "$CsprojPath" -c Release --nologo
        if ($LASTEXITCODE -ne 0) { throw "dotnet build (Release) failed with exit code $LASTEXITCODE" }
        $env:GODOT_ANDROID_KEYSTORE_RELEASE_PATH     = $KeystorePath
        $env:GODOT_ANDROID_KEYSTORE_RELEASE_USER     = "androiddebugkey"
        $env:GODOT_ANDROID_KEYSTORE_RELEASE_PASSWORD = "android"
        $exportExit = Invoke-GodotExport "--export-release"
    } else {
        Write-Host "[6/6] Release signing env vars not set. Exporting debug-signed APK..." -ForegroundColor Yellow
        & $DotnetExe build "$CsprojPath" -c Debug --nologo
        if ($LASTEXITCODE -ne 0) { throw "dotnet build (Debug) failed with exit code $LASTEXITCODE" }
        $exportExit = Invoke-GodotExport "--export-debug"
    }
} finally {
    if (-not $CsprojRestored) {
        [System.IO.File]::WriteAllText($CsprojPath, $CsprojBackup, (New-Object System.Text.UTF8Encoding($false)))
        $CsprojRestored = $true
        Write-Host "[6/6] Restored ImmuneVector.csproj back to net8.0." -ForegroundColor DarkCyan
    }
}

if ($exportExit -ne 0) {
    throw "Godot Android export failed with exit code $exportExit"
}
if (-not (Test-Path $OutApk)) {
    throw "Expected APK was not generated at $OutApk"
}

$ApkSigner = Get-ChildItem -Path "$AndroidSdk\build-tools" -Filter "apksigner.bat" -Recurse -ErrorAction SilentlyContinue | Sort-Object FullName -Descending | Select-Object -First 1
if ($ApkSigner) {
    Write-Host "Verifying APK signature via $($ApkSigner.FullName)..." -ForegroundColor Cyan
    & $ApkSigner.FullName verify --print-certs $OutApk
    if ($LASTEXITCODE -ne 0) { throw "APK signature verification failed!" }
}

Copy-Item -Path $OutApk -Destination "$ProjectDir\dist\ImmuneVector.apk" -Force
$apkBytes = (Get-Item $OutApk).Length
$apkMiB   = [math]::Round($apkBytes / 1MB, 2)
Write-Host ""
Write-Host "============================================================================" -ForegroundColor Green
Write-Host "  SUCCESS! Android APK generated at:" -ForegroundColor Green
Write-Host "  $OutApk ($apkMiB MiB / $apkBytes bytes)" -ForegroundColor Yellow
Write-Host "  (Also synced to $ProjectDir\dist\ImmuneVector.apk)" -ForegroundColor DarkCyan
Write-Host "============================================================================" -ForegroundColor Green
