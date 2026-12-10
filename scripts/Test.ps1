[CmdletBinding()]
param(
    [string]$GodotPath = $env:GODOT_PATH
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$godot = & (Join-Path $PSScriptRoot 'Find-Godot.ps1') -GodotPath $GodotPath

& $godot --headless --path $projectRoot --editor --import
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

& $godot --headless --path $projectRoot 'res://tests/PrototypeBaseline.tscn'
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

& $godot --headless --path $projectRoot 'res://tests/J2SynergyScenario.tscn'
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

& $godot --headless --path $projectRoot 'res://tests/FireballVfxScenario.tscn'
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

& $godot --headless --path $projectRoot 'res://tests/FxScenario.tscn'
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
