#requires -Version 5.1
$ErrorActionPreference = 'Stop'
$module = Join-Path (Split-Path $PSScriptRoot -Parent) 'FableDispatcherGuard.psm1'
$repository = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$fixtureRoot = Join-Path ([IO.Path]::GetTempPath()) ('FableTower-guard-' + [guid]::NewGuid().ToString('N'))
$state = Join-Path $fixtureRoot 'state'
$manualWorktree = Join-Path $fixtureRoot 'manual'
$scheduledWorktree = Join-Path $fixtureRoot 'scheduled'
$fixtureScript = Join-Path $fixtureRoot 'entry.ps1'
$processes = [Collections.Generic.List[Diagnostics.Process]]::new()
$worktrees = [Collections.Generic.List[string]]::new()

function Start-FixtureEntry {
    param(
        [string]$Worktree,
        [string]$Source,
        [guid]$ExecutionId,
        [string]$Name
    )

    $marker = Join-Path $fixtureRoot "$Name.started"
    $continue = Join-Path $fixtureRoot "$Name.continue"
    $output = Join-Path $fixtureRoot "$Name.out"
    $errors = Join-Path $fixtureRoot "$Name.err"
    $parameters = @(
        '-NoProfile', '-NonInteractive', '-ExecutionPolicy', 'Bypass',
        '-File', ('"{0}"' -f $fixtureScript),
        '-State', ('"{0}"' -f $state),
        '-Source', $Source, '-ExecutionId', $ExecutionId.ToString('D'),
        '-Marker', ('"{0}"' -f $marker), '-Continue', ('"{0}"' -f $continue)
    )
    $process = Start-Process -FilePath (Join-Path $PSHOME 'powershell.exe') -ArgumentList $parameters `
        -WorkingDirectory $Worktree -WindowStyle Hidden -PassThru -RedirectStandardOutput $output -RedirectStandardError $errors
    [void]$process.Handle
    $processes.Add($process)
    return [pscustomobject]@{ process = $process; marker = $marker; continue = $continue; errors = $errors }
}

function Wait-ForEntry {
    param($Fixture)

    $limit = [Diagnostics.Stopwatch]::StartNew()
    while (-not [IO.File]::Exists($Fixture.marker)) {
        if ($Fixture.process.HasExited -or $limit.Elapsed.TotalSeconds -gt 15) {
            throw "Fixture did not enter: $(Get-Content -LiteralPath $Fixture.errors -Raw)"
        }
        Start-Sleep -Milliseconds 40
    }
}

function Assert-Refused {
    param($Fixture, [string]$Reason)

    if (-not $Fixture.process.WaitForExit(15000)) { throw 'Refused entry did not exit.' }
    if ($Fixture.process.ExitCode -ne 1 -or [IO.File]::Exists($Fixture.marker) -or
        (Get-Content -LiteralPath $Fixture.errors -Raw) -notmatch $Reason) {
        throw "Expected a refusal before the entry script ran: $(Get-Content -LiteralPath $Fixture.errors -Raw)"
    }
}

function Confirm-FixtureReconciliation {
    param([guid]$ExecutionId)

    $receipt = Invoke-FableDispatcherGuard -StateDirectory $state -ExecutionId $ExecutionId `
        -TaskEvidence 'Fixture workspace checked; no Git or GitHub task was modified.' `
        -WorkerEvidence 'Fixture coordinator exited; the fixture runs no workers.'
    if ($receipt.status -cne 'reconciled' -or -not [IO.File]::Exists($receipt.receiptPath)) {
        throw 'Reconciliation evidence was not persisted.'
    }
}

try {
    [void][IO.Directory]::CreateDirectory($state)
    foreach ($worktree in @($manualWorktree, $scheduledWorktree)) {
        git -C $repository worktree add --detach --quiet $worktree HEAD
        if ($LASTEXITCODE -ne 0) { throw 'Cannot create disposable worktree.' }
        $worktrees.Add($worktree)
        Copy-Item -LiteralPath $module -Destination (Join-Path $worktree 'FableDispatcherGuard.psm1')
    }
    @'
param([string]$State, [string]$Source, [guid]$ExecutionId, [string]$Marker, [string]$Continue)
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path (Get-Location).Path 'FableDispatcherGuard.psm1')
Invoke-FableDispatcherGuard -StateDirectory $State -Source $Source -ExecutionId $ExecutionId -Entry {
    [IO.File]::WriteAllText($Marker, $Source)
    $deadline = [Diagnostics.Stopwatch]::StartNew()
    while (-not [IO.File]::Exists($Continue)) {
        if ($deadline.Elapsed.TotalSeconds -gt 30) { throw 'Fixture wait expired.' }
        Start-Sleep -Milliseconds 40
    }
}
'@ | Set-Content -LiteralPath $fixtureScript -Encoding UTF8

    Import-Module $module
    $scheduledId = [guid]::NewGuid()
    $scheduled = Start-FixtureEntry $scheduledWorktree 'Scheduled' $scheduledId 'scheduled'
    Wait-ForEntry $scheduled
    $manualId = [guid]::NewGuid()
    Assert-Refused (Start-FixtureEntry $manualWorktree 'Manual' $manualId 'manual-during-scheduled') 'Dispatcher is active'

    $scheduled.process.Kill()
    if (-not $scheduled.process.WaitForExit(15000)) { throw 'Killed coordinator did not exit.' }
    $unresolved = Invoke-FableDispatcherGuard -StateDirectory $state
    if ($unresolved.status -cne 'reconciliation-required' -or $unresolved.execution.executionId -cne $scheduledId.ToString('D')) {
        throw 'Unresolved record did not survive coordinator termination.'
    }
    Assert-Refused (Start-FixtureEntry $manualWorktree 'Manual' $manualId 'manual-after-kill') 'requires reconciliation'
    try {
        Confirm-FixtureReconciliation $manualId
        throw 'Wrong execution ID unexpectedly reconciled the prior entry.'
    } catch {
        if ($_.Exception.Message -notmatch 'must identify the unresolved execution') { throw }
    }
    Confirm-FixtureReconciliation $scheduledId
    Assert-Refused (Start-FixtureEntry $scheduledWorktree 'Scheduled' $scheduledId 'replay') 'has already been reconciled'

    $manual = Start-FixtureEntry $manualWorktree 'Manual' $manualId 'manual'
    Wait-ForEntry $manual
    Assert-Refused (Start-FixtureEntry $scheduledWorktree 'Scheduled' ([guid]::NewGuid()) 'scheduled-during-manual') 'Dispatcher is active'
    [IO.File]::WriteAllText($manual.continue, '')
    if (-not $manual.process.WaitForExit(15000) -or $manual.process.ExitCode -ne 0) {
        throw "Manual fixture failed: $(Get-Content -LiteralPath $manual.errors -Raw)"
    }
    Assert-Refused (Start-FixtureEntry $scheduledWorktree 'Scheduled' ([guid]::NewGuid()) 'scheduled-after-exit') 'requires reconciliation'
    # Recreate the exact on-disk state left after receipt publication and before active removal.
    $activePath = Join-Path $state 'active.json'
    $activeBytes = [IO.File]::ReadAllBytes($activePath)
    Confirm-FixtureReconciliation $manualId
    $receiptPath = Join-Path $state "reconciled-$($manualId.ToString('D')).json"
    $originalReceipt = [IO.File]::ReadAllText($receiptPath)
    [IO.File]::WriteAllBytes($activePath, $activeBytes)
    if ((Invoke-FableDispatcherGuard -StateDirectory $state).status -cne 'reconciliation-required') {
        throw 'A published receipt must not release a still-pending execution.'
    }
    Assert-Refused (Start-FixtureEntry $scheduledWorktree 'Scheduled' ([guid]::NewGuid()) 'scheduled-after-partial-reconciliation') 'requires reconciliation'
    try {
        Invoke-FableDispatcherGuard -StateDirectory $state -ExecutionId $manualId `
            -TaskEvidence 'Different evidence.' -WorkerEvidence 'Different evidence.'
        throw 'Conflicting evidence unexpectedly reconciled the pending execution.'
    } catch {
        if ($_.Exception.Message -notmatch 'different reconciliation receipt') { throw }
    }
    if (-not [IO.File]::Exists($activePath) -or [IO.File]::ReadAllText($receiptPath) -cne $originalReceipt) {
        throw 'Conflicting evidence changed the interrupted reconciliation.'
    }
    Confirm-FixtureReconciliation $manualId
    if ([IO.File]::ReadAllText($receiptPath) -cne $originalReceipt) {
        throw 'Resuming reconciliation rewrote the receipt.'
    }
    Assert-Refused (Start-FixtureEntry $manualWorktree 'Manual' $manualId 'replay-after-partial-reconciliation') 'has already been reconciled'
    if ((Invoke-FableDispatcherGuard -StateDirectory $state).status -cne 'available') {
        throw 'Guard still occupied after reconciliation.'
    }
    'PASS: separate worktrees, both entry orders, forced and normal exit, wrong execution ID, replay and interrupted reconciliation.'
} finally {
    foreach ($process in $processes) {
        if (-not $process.HasExited) {
            $process.Kill()
            [void]$process.WaitForExit(15000)
        }
        $process.Dispose()
    }
    if (Test-Path -LiteralPath $fixtureRoot -PathType Container) {
        $resolvedFixture = (Resolve-Path -LiteralPath $fixtureRoot).Path.TrimEnd('\')
        $resolvedTemp = (Resolve-Path -LiteralPath ([IO.Path]::GetTempPath())).Path.TrimEnd('\')
        if ([IO.Path]::GetDirectoryName($resolvedFixture) -ine $resolvedTemp -or
            (Split-Path -Leaf $resolvedFixture) -notmatch '^FableTower-guard-[0-9a-f]{32}$') {
            throw "Unexpected fixture path: $resolvedFixture"
        }
        foreach ($worktree in $worktrees) {
            $resolvedWorktree = (Resolve-Path -LiteralPath $worktree).Path
            if ([IO.Path]::GetDirectoryName($resolvedWorktree) -ine $resolvedFixture) {
                throw "Unexpected worktree path: $resolvedWorktree"
            }
            git -C $repository worktree remove --force $resolvedWorktree
            if ($LASTEXITCODE -ne 0) { throw "Unable to clean disposable worktree: $resolvedWorktree" }
        }
        Remove-Item -LiteralPath $resolvedFixture -Recurse -Force
    }
}
