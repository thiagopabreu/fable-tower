#requires -Version 5.1
$ErrorActionPreference = 'Stop'

$directory = Join-Path ([IO.Path]::GetTempPath()) ('FableTower-observe-' + [guid]::NewGuid().ToString('N'))
$fixture = Join-Path $directory 'worker.ps1'
[void][IO.Directory]::CreateDirectory($directory)
$observed = @{}

try {
    @'
param([string]$Directory, [ValidateSet('root','child','grandchild','unrelated')][string]$Role)
$ErrorActionPreference = 'Stop'
$next = @{root='child';child='grandchild'}[$Role]
if ($next) {
    Start-Process -FilePath (Join-Path $PSHOME 'powershell.exe') -ArgumentList @(
        '-NoProfile','-NonInteractive','-ExecutionPolicy','Bypass','-File',('"{0}"' -f $PSCommandPath),
        '-Directory',('"{0}"' -f $Directory),'-Role',$next
    ) -WindowStyle Hidden
}
$process = [Diagnostics.Process]::GetCurrentProcess()
try {
    $record = @{ id=$PID; startTicks=$process.StartTime.ToUniversalTime().Ticks } | ConvertTo-Json -Compress
    [IO.File]::WriteAllText((Join-Path $Directory "$Role.tmp"),$record)
    [IO.File]::Move((Join-Path $Directory "$Role.tmp"),(Join-Path $Directory "$Role.ready"))
    $deadline = [Diagnostics.Stopwatch]::StartNew()
    while (![IO.File]::Exists((Join-Path $Directory "$Role.release")) -and $deadline.Elapsed.TotalSeconds -lt 30) {
        Start-Sleep -Milliseconds 30
    }
} finally { $process.Dispose() }
'@ | Set-Content -LiteralPath $fixture -Encoding UTF8

    foreach ($role in 'root','unrelated') {
        $startup = [Diagnostics.ProcessStartInfo]::new((Join-Path $PSHOME 'powershell.exe'))
        $startup.Arguments = '-NoProfile -NonInteractive -ExecutionPolicy Bypass -File "{0}" -Directory "{1}" -Role {2}' -f $fixture,$directory,$role
        $startup.UseShellExecute = $false
        $startup.CreateNoWindow = $true
        $startup.WorkingDirectory = $directory
        $startup.EnvironmentVariables.Clear()
        $startup.EnvironmentVariables['SystemRoot'] = $env:SystemRoot
        $startup.EnvironmentVariables['SystemDrive'] = $env:SystemDrive
        $startup.EnvironmentVariables['WINDIR'] = $env:WINDIR
        foreach ($name in 'ProgramData','ALLUSERSPROFILE','APPDATA','LOCALAPPDATA','USERPROFILE') {
            $startup.EnvironmentVariables[$name] = $directory
        }
        $startup.EnvironmentVariables['TEMP'] = $directory
        $startup.EnvironmentVariables['TMP'] = $directory
        $observed[$role] = [Diagnostics.Process]::Start($startup)
    }
    foreach ($role in 'root','child','grandchild','unrelated') {
        $recordPath = Join-Path $directory "$role.ready"
        $deadline = [Diagnostics.Stopwatch]::StartNew()
        while (![IO.File]::Exists($recordPath)) {
            if ($deadline.Elapsed.TotalSeconds -gt 12) { throw "No process record for $role" }
            Start-Sleep -Milliseconds 30
        }
        $record = [IO.File]::ReadAllText($recordPath) | ConvertFrom-Json
        if (!$observed.ContainsKey($role)) { $observed[$role] = [Diagnostics.Process]::GetProcessById($record.id) }
        $process = $observed[$role]
        if ($process.Id -ne $record.id -or $process.StartTime.ToUniversalTime().Ticks -ne $record.startTicks) {
            throw "Process identity changed for $role"
        }
        [void]$process.Handle
    }

    foreach ($pair in @{child='root';grandchild='child'}.GetEnumerator()) {
        $child = $observed[$pair.Key]
        $info = Get-CimInstance -ClassName Win32_Process -Filter "ProcessId = $($child.Id)"
        if ($info.ParentProcessId -ne $observed[$pair.Value].Id) { throw "Unexpected ancestry for $($pair.Key)" }
    }

    'OBSERVED: correlated root, child and grandchild by PID, creation time and ancestry.'
    [IO.File]::WriteAllText((Join-Path $directory 'root.release'),'simulated stop request')
    'SIMULATED: stop requested and turn completed. No Orca receipt was generated.'
    if (!$observed.root.WaitForExit(8000) -or $observed.child.HasExited -or $observed.grandchild.HasExited) {
        throw 'Fixture did not expose surviving descendants after worker exit.'
    }
    'OBSERVED: root exited while child and grandchild remained alive. Quiescence rejected.'
    foreach ($role in 'grandchild','child') {
        [IO.File]::WriteAllText((Join-Path $directory "$role.release"),'fixture cleanup')
        if (!$observed[$role].WaitForExit(8000)) { throw "Process did not exit: $role" }
    }
    if ($observed.unrelated.HasExited) { throw 'Unrelated control process exited unexpectedly.' }
    'OBSERVED: descendants exited after their own release; unrelated control remained alive.'
    'PASS: independent process observation. Native Orca containment remains untested.'
} finally {
    foreach ($role in 'root','child','grandchild','unrelated') {
        [IO.File]::WriteAllText((Join-Path $directory "$role.release"),'fixture cleanup')
    }
    foreach ($process in $observed.Values) {
        try {
            if (!$process.WaitForExit(8000)) { throw 'A disposable test process did not exit.' }
        } finally { $process.Dispose() }
    }
    $resolved = (Resolve-Path -LiteralPath $directory).Path
    $tempRoot = (Resolve-Path -LiteralPath ([IO.Path]::GetTempPath())).Path.TrimEnd('\')
    if ([IO.Path]::GetDirectoryName($resolved) -ine $tempRoot -or
        [IO.Path]::GetFileName($resolved) -cnotmatch '^FableTower-observe-[0-9a-f]{32}$') {
        throw "Unexpected fixture directory: $resolved"
    }
    Remove-Item -LiteralPath $resolved -Recurse -Force
}
