# Builds Editor Controls for Unreal.
#   ./build.ps1                 Logi plugin, Debug: points Logi Plugin Service at bin/Debug and reloads the plugin
#   ./build.ps1 -Pack           Logi plugin, Release + dist/UnrealEditorControls_<version>.lplug4 (verified)
#   ./build.ps1 -Unreal         Unreal bridge plugin, packaged with RunUAT BuildPlugin into dist/EditorControlsBridge
#                               (-Engine "C:\Program Files\Epic Games\UE_5.8" by default)
param([switch]$Pack, [switch]$Unreal, [string]$Engine = "C:\Program Files\Epic Games\UE_5.8")
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

if ($Unreal) {
    # BuildPlugin's intermediate paths are long: keep the output close to the drive root of the project.
    $out = Join-Path $PSScriptRoot "build\ue"
    if (Test-Path $out) { Remove-Item -Recurse -Force $out }
    & "$Engine\Engine\Build\BatchFiles\RunUAT.bat" BuildPlugin `
        -Plugin="$PSScriptRoot\unreal\EditorControlsBridge\EditorControlsBridge.uplugin" -Package="$out" -TargetPlatforms=Win64
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    $dist = Join-Path $PSScriptRoot "dist\EditorControlsBridge"
    if (Test-Path $dist) { Remove-Item -Recurse -Force $dist }
    New-Item -ItemType Directory -Force $dist | Out-Null
    Copy-Item -Recurse "$out\Binaries", "$out\Source", "$out\EditorControlsBridge.uplugin" $dist
    Write-Host "Unreal plugin: $dist (copy it to <Project>\Plugins\)"
    exit 0
}

if (-not (Test-Path .venv)) {
    python -m venv .venv
    .venv/Scripts/python -m pip install -q -r requirements.txt
}
.venv/Scripts/python tools/build_icons.py
.venv/Scripts/python tools/build_profiles.py --sheet
$env:PYTHONIOENCODING = 'utf-8'
.venv/Scripts/python tools/build_xliff.py
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

if (-not $Pack) {
    dotnet build src -c Debug -nologo
    exit $LASTEXITCODE
}

if (Test-Path bin/Release) { Remove-Item -Recurse -Force bin/Release }
dotnet build src -c Release -nologo
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$version = (Select-String -Path src/package/metadata/LoupedeckPackage.yaml -Pattern '^version:\s*(\S+)').Matches[0].Groups[1].Value
$package = "dist/UnrealEditorControls_$version.lplug4"
New-Item -ItemType Directory -Force dist | Out-Null
$env:DOTNET_ROLL_FORWARD = 'Major'  # logiplugintool targets an older .NET
logiplugintool pack bin/Release/ $package
logiplugintool verify $package
Write-Host "Package: $package"
