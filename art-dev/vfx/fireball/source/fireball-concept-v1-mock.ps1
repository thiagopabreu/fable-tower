# ESTUDO - gera art-dev/vfx/fireball/concept/fireball-concept-v1-board.png
# Uso: powershell -NoProfile -ExecutionPolicy Bypass -File fireball-concept-v1-mock.ps1
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..')).Path
$src = Get-Content -Raw -Encoding UTF8 (Join-Path $PSScriptRoot 'fireball-concept-v1-mock.cs')
Add-Type -TypeDefinition $src -ReferencedAssemblies System.Drawing
$out = Join-Path $root 'art-dev\vfx\fireball\concept\fireball-concept-v1-board.png'
[FireballMock]::Run($root.Replace('\', '/'), $out)
Write-Output $out
