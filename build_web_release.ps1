$ErrorActionPreference = "Stop"
$ProjectDir = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $ProjectDir

$AppVersion = "0.3.0"
if (Test-Path "$ProjectDir\project.godot") {
    $projTxt = Get-Content "$ProjectDir\project.godot" -Raw
    if ($projTxt -match 'config/version="([^"]+)"') { $AppVersion = $Matches[1].Trim() }
}
$VerSuffix = if ($AppVersion -match '^v') { $AppVersion } else { "v$AppVersion" }

$RealSdk    = "$env:LOCALAPPDATA\dotnet-sdk-10"
$ShortSdk   = "$env:USERPROFILE\d10"
$ShortCache = "$env:USERPROFILE\ec"
$ShortTmp   = "$env:USERPROFILE\t"

if (-not (Test-Path "$RealSdk\dotnet.exe")) {
    throw ".NET 10 SDK not found at $RealSdk. Install .NET 10 + 'dotnet workload install wasm-tools'."
}
if (-not (Test-Path $ShortSdk)) {
    New-Item -ItemType Junction -Path $ShortSdk -Target $RealSdk | Out-Null
}
New-Item -ItemType Directory -Force -Path $ShortCache, $ShortTmp, "$ProjectDir\dist", "$ProjectDir\ImmuneVector.web\wwwroot" | Out-Null

# Seed EM_CACHE from prebuilt SDK cache (avoids Windows MAX_PATH errors inside AppData\Local)
$prebuiltCache = Get-ChildItem "$ShortSdk\packs\Microsoft.NET.Runtime.Emscripten.*.Cache.win-x64\*\tools\emscripten\cache" -ErrorAction SilentlyContinue | Select-Object -First 1
if ($prebuiltCache -and -not (Test-Path "$ShortCache\sysroot")) {
    Copy-Item "$($prebuiltCache.FullName)\*" $ShortCache -Recurse -Force
}

$env:DOTNET_ROOT = $ShortSdk
$env:PATH        = "$ShortSdk;$env:PATH"
$env:EM_CACHE    = $ShortCache
$env:TEMP        = $ShortTmp
$env:TMP         = $ShortTmp

Write-Host "============================================================================" -ForegroundColor Cyan
Write-Host "  Immune Vector $VerSuffix — WebAssembly (HTML5 / itch.io) Build Pipeline" -ForegroundColor Cyan
Write-Host "============================================================================" -ForegroundColor Cyan

# Sync splash & favicon assets
Copy-Item "$ProjectDir\Assets\Sprites\ui\wonky_wolf_logo.png" "$ProjectDir\ImmuneVector.web\wwwroot\wonky_wolf_splash.png" -Force
Copy-Item "$ProjectDir\icon.png" "$ProjectDir\ImmuneVector.web\wwwroot\favicon.png" -Force

Write-Host "[1/2] Publishing ImmuneVector.web (Release AOT, single-threaded browser-wasm)..." -ForegroundColor Yellow
# Preserve ImmuneVector.csproj (2dog's embedded Godot import rewrites net8.0 -> net10.0 on disk)
$csprojPath = "$ProjectDir\ImmuneVector.csproj"
$csprojOriginal = Get-Content $csprojPath -Raw
try {
    & "$ShortSdk\dotnet.exe" publish "$ProjectDir\ImmuneVector.web\ImmuneVector.web.csproj" -c Release -p:TwoDogWeb=true
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish ImmuneVector.web failed (exit $LASTEXITCODE)" }
} finally {
    Set-Content -Path $csprojPath -Value $csprojOriginal -NoNewline
    Remove-Item "$ProjectDir\ImmuneVector.csproj.old" -Force -ErrorAction SilentlyContinue
}

Write-Host "[2/2] Staging clean HTML5 bundle & packing POSIX-slash itch.io ZIP..." -ForegroundColor Yellow
$appBundle = "$ProjectDir\ImmuneVector.web\AppBundle"
$stageDir  = "$ProjectDir\dist\web_stage"
$outZip    = "$ProjectDir\dist\ImmuneVector_${VerSuffix}_Web_HTML5.zip"
$latestZip = "$ProjectDir\dist\ImmuneVector_Web_HTML5.zip"

if (Test-Path $stageDir) { Remove-Item $stageDir -Recurse -Force }
New-Item -ItemType Directory -Force -Path $stageDir | Out-Null

foreach ($f in (Get-ChildItem $appBundle -Recurse -File)) {
    if ($f.Name -eq ".stamp") { continue }
    if ($f.Extension -in ".gz", ".br") {
        $orig = $f.FullName.Substring(0, $f.FullName.Length - $f.Extension.Length)
        if (Test-Path $orig) { continue }
    }
    $rel = $f.FullName.Substring($appBundle.Length).TrimStart('\')
    $dst = Join-Path $stageDir $rel
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $dst) | Out-Null
    Copy-Item $f.FullName $dst -Force
}

$py = (Get-ChildItem "$ShortSdk\packs\Microsoft.NET.Runtime.Emscripten.*.Python.win-x64\*\tools\python.exe" -ErrorAction SilentlyContinue | Select-Object -First 1).FullName
if (-not $py) { $py = "python" }

$pyScript = @"
import os, zipfile, shutil
stage = r'$stageDir'
out_zip = r'$outZip'
latest_zip = r'$latestZip'
with zipfile.ZipFile(out_zip, 'w', compression=zipfile.ZIP_DEFLATED, compresslevel=6) as zf:
    for root, dirs, files in os.walk(stage):
        for fn in sorted(files):
            full = os.path.join(root, fn)
            rel = os.path.relpath(full, stage).replace(os.sep, '/')
            zf.write(full, arcname=rel)
shutil.copy2(out_zip, latest_zip)
with zipfile.ZipFile(out_zip, 'r') as zf:
    names = zf.namelist()
    assert not any('\\' in n for n in names), 'Backslashes found in ZIP!'
    assert 'index.html' in names and '_framework/dotnet.js' in names and 'godot.pck' in names
    print(f'Verified POSIX ZIP: {len(names)} files, {os.path.getsize(out_zip)/(1024*1024):.2f} MB')
"@
& $py -c $pyScript
if ($LASTEXITCODE -ne 0) { throw "POSIX ZIP packaging failed!" }

Write-Host "============================================================================" -ForegroundColor Green
Write-Host "  SUCCESS! itch.io HTML5 ZIP ready at: $outZip" -ForegroundColor Green
Write-Host "============================================================================" -ForegroundColor Green
