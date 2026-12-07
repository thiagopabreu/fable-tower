[CmdletBinding()]
param(
    [string]$GodotPath = $env:GODOT_PATH
)

$ErrorActionPreference = 'Stop'
$candidates = @()
if ($GodotPath) {
    $candidates += $GodotPath
} else {
    foreach ($name in @('godot-mono', 'godot')) {
        $command = Get-Command $name -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($command) { $candidates += $command.Source }
    }
    if ($env:USERPROFILE) {
        $downloads = Join-Path $env:USERPROFILE 'Downloads'
        if (Test-Path -LiteralPath $downloads) {
            $candidates += Get-ChildItem -LiteralPath $downloads -Filter '*mono*' -Directory -ErrorAction SilentlyContinue |
                Get-ChildItem -Filter '*mono*' -Directory -ErrorAction SilentlyContinue |
                Get-ChildItem -Filter '*console.exe' -File -ErrorAction SilentlyContinue |
                Select-Object -ExpandProperty FullName
        }
    }
}

foreach ($candidate in $candidates) {
    if (-not (Test-Path -LiteralPath $candidate -PathType Leaf)) { continue }
    $version = & $candidate --version 2>&1
    if ($LASTEXITCODE -eq 0 -and ($version -join ' ') -match '\.mono\.') {
        (Resolve-Path -LiteralPath $candidate).Path
        return
    }
}
throw 'Godot .NET not found. Set GODOT_PATH or pass -GodotPath to an existing Godot .NET executable.'
