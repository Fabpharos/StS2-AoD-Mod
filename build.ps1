# Builds the rig, the code and the assets, then installs the mod into the game's mods folder.
# Close the game first. Use -RigOnly to rebuild just the animations for the previewer.
param([switch]$RigOnly)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$tools = "$env:LOCALAPPDATA\sts2-modding"
$godot = "$tools\godot\Godot_v4.5.1-stable_mono_win64\Godot_v4.5.1-stable_mono_win64_console.exe"
if (-not (Test-Path $godot) -or -not (Test-Path 'dev/spine/windows')) {
    throw 'Godot or the Spine plugin is missing. Run tools/setup.ps1 first.'
}
# Use the .NET SDK that tools/setup.ps1 downloaded, if it had to download one.
if (Test-Path "$tools\dotnet\dotnet.exe") {
    $env:DOTNET_ROOT = "$tools\dotnet"
    $env:PATH = "$tools\dotnet;$env:PATH"
}
$env:DOTNET_CLI_TELEMETRY_OPTOUT = 1
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:MSBuildSDKsPath = $null  # an old global setting here would point the build at the wrong SDK

function Invoke-Step($name, [scriptblock]$command) {
    Write-Host "== $name" -ForegroundColor Cyan
    & $command
    if ($LASTEXITCODE -ne 0) { throw "$name failed" }
}

# One rig folder per animated character: rig/ front Angel, rig_middle/ second, rig_back/ third.
foreach ($rig in 'rig', 'rig_middle', 'rig_back') {
    Invoke-Step "Rig $rig" { python rig/build_rig.py $rig }
}
if (-not (Test-Path '.godot/extension_list.cfg')) {
    # The first import only registers the Spine plugin.
    & $godot --headless --path . --import | Out-Null
}
Invoke-Step 'Import' { & $godot --headless --path . --import | Out-Null }
if ($RigOnly) { return }
Invoke-Step 'Build and install' { dotnet publish AngelsOfDelusion.csproj -c Release -v minimal -nologo }
Write-Host 'Installed. Close and restart Slay the Spire 2 to try it.' -ForegroundColor Green
