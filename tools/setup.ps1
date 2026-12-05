# One-time setup: downloads the tools build.ps1 needs into %LOCALAPPDATA%\sts2-modding
# (nothing is installed system-wide) and copies the Spine plugin into dev/spine.
#   - Godot 4.5.1 .NET (the engine version the game uses; a newer Godot makes a .pck the game can't load)
#   - the Spine 4.2 plugin for that Godot version
#   - the .NET 9 SDK, only if `dotnet` doesn't already have SDK 9 or newer
# Re-running it skips anything already there.
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$repo = Split-Path $PSScriptRoot -Parent
$tools = "$env:LOCALAPPDATA\sts2-modding"
New-Item -ItemType Directory -Force "$tools\downloads" | Out-Null

function Get-Download($name, $url, $sha512) {
    $file = "$tools\downloads\$name"
    if (-not (Test-Path $file)) {
        Write-Host "Downloading $name"
        Invoke-WebRequest $url -OutFile "$file.part" -UseBasicParsing
        Move-Item "$file.part" $file
    }
    if ($sha512) {
        $actual = (Get-FileHash $file -Algorithm SHA512).Hash
        if ($actual -ne $sha512.ToUpper()) {
            Remove-Item $file
            throw "$name failed its checksum check, so it was deleted. Run setup again."
        }
    }
    return $file
}

# Godot 4.5.1 .NET
$godotDir = "$tools\godot\Godot_v4.5.1-stable_mono_win64"
if (-not (Test-Path "$godotDir\Godot_v4.5.1-stable_mono_win64_console.exe")) {
    $base = 'https://github.com/godotengine/godot/releases/download/4.5.1-stable'
    $sums = (Invoke-WebRequest "$base/SHA512-SUMS.txt" -UseBasicParsing).Content -split "`n"
    $sha = (($sums | Where-Object { $_ -match 'Godot_v4.5.1-stable_mono_win64.zip$' }) -split '\s+')[0]
    $zip = Get-Download 'godot.zip' "$base/Godot_v4.5.1-stable_mono_win64.zip" $sha
    Expand-Archive $zip "$tools\godot" -Force
}

# Spine 4.2 plugin for Godot 4.5.1 (Esoteric Software publishes no checksum for it)
$spineDir = "$tools\spine"
if (-not (Test-Path "$spineDir\bin\windows")) {
    $zip = Get-Download 'spine.zip' 'https://spine-godot.s3.eu-central-1.amazonaws.com/4.2/4.5.1-stable/spine-godot-extension-4.2-4.5.1-stable.zip' $null
    Expand-Archive $zip $spineDir -Force
}
New-Item -ItemType Directory -Force "$repo\dev\spine\windows" | Out-Null
Copy-Item "$spineDir\bin\windows\libspine_godot.windows.editor.x86_64.dll", "$spineDir\bin\windows\libspine_godot.windows.template_debug.x86_64.dll" "$repo\dev\spine\windows\"

# .NET 9 SDK, if needed
$haveSdk = $false
if (Get-Command dotnet -ErrorAction SilentlyContinue) {
    $haveSdk = [bool](dotnet --list-sdks | Where-Object { [int]($_.Split('.')[0]) -ge 9 })
}
if (-not $haveSdk -and -not (Test-Path "$tools\dotnet\dotnet.exe")) {
    $release = (Invoke-RestMethod 'https://builds.dotnet.microsoft.com/dotnet/release-metadata/9.0/releases.json').releases[0].sdk
    $pkg = $release.files | Where-Object { $_.rid -eq 'win-x64' -and $_.name -like '*.zip' }
    $zip = Get-Download "dotnet-sdk-$($release.version).zip" $pkg.url $pkg.hash
    Expand-Archive $zip "$tools\dotnet" -Force
}

# Python with Pillow builds the animation rig
$python = Get-Command python -ErrorAction SilentlyContinue
if (-not $python) {
    Write-Warning 'Python 3.11+ was not found. Install it from python.org, then run: python -m pip install pillow'
} else {
    python -c "import PIL" 2>$null
    if ($LASTEXITCODE -ne 0) { Write-Warning 'Pillow is missing. Run: python -m pip install pillow' }
}

Write-Host "Tools are ready in $tools. Build with: powershell -ExecutionPolicy Bypass -File build.ps1" -ForegroundColor Green
