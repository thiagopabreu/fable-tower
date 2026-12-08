#requires -Version 5.1

Import-Module (Join-Path $PSScriptRoot 'FableDispatcherGuard.psm1') -ErrorAction Stop

function Assert-PhysicalDispatcherPath([string]$Path) {
    $current = Get-Item -LiteralPath $Path -Force -ErrorAction Stop
    while ($null -ne $current) {
        if ($current.Attributes -band [IO.FileAttributes]::ReparsePoint) {
            throw "Manual entry cannot traverse a reparse point: $($current.FullName)"
        }
        $current = if ($current -is [IO.FileInfo]) { $current.Directory } else { $current.Parent }
    }
}

function Assert-DispatcherWorktree([string]$Path) {
    Assert-PhysicalDispatcherPath $Path
    $pointer = Join-Path $Path '.git'
    if (!(Test-Path -LiteralPath $pointer -PathType Leaf)) {
        throw 'Manual entry requires a linked worktree.'
    }
    Assert-PhysicalDispatcherPath $pointer

    if ($env:GIT_DIR -or $env:GIT_WORK_TREE -or $env:GIT_COMMON_DIR) {
        throw 'Manual entry cannot override Git worktree discovery.'
    }
    $root = & git -C $Path rev-parse --show-toplevel
    if ($LASTEXITCODE -ne 0 -or !$root -or [IO.Path]::GetFullPath($root) -ine $Path) {
        throw 'Git did not resolve the requested root as the current worktree.'
    }
    $commonDir = & git -C $Path rev-parse --path-format=absolute --git-common-dir
    if ($LASTEXITCODE -ne 0 -or !$commonDir) { throw 'Git did not resolve the common directory.' }
    Assert-PhysicalDispatcherPath $commonDir
    $gitDir = & git -C $Path rev-parse --absolute-git-dir
    if ($LASTEXITCODE -ne 0 -or !$gitDir) { throw 'Git did not resolve the linked worktree directory.' }
    Assert-PhysicalDispatcherPath $gitDir
    $gitDir = [IO.Path]::GetFullPath($gitDir)
    $commonDir = [IO.Path]::GetFullPath($commonDir)

    $origin = & git -C $Path config --local --get remote.origin.url
    if ($LASTEXITCODE -ne 0 -or $origin -inotmatch '^(?:https://github\.com/|git@github\.com:)thiagopabreu/fable-tower(?:\.git)?$') {
        throw 'Manual entry requires the Fable Tower repository.'
    }
    $listing = & git -C $Path worktree list --porcelain -z
    if ($LASTEXITCODE -ne 0 -or !$listing) { throw 'Git could not list registered worktrees.' }
    $separator = [string][char]0
    $records = ($listing -join [Environment]::NewLine) -split ($separator + $separator)
    $registered = foreach ($record in $records) {
        $lines = $record -split $separator
        if ($lines[0].StartsWith('worktree ')) {
            $listedPath = [IO.Path]::GetFullPath($lines[0].Substring('worktree '.Length))
            if ($listedPath -ieq $Path) { $lines }
        }
    }
    $branches = @($registered | Where-Object { $_ -clike 'branch refs/heads/*' })
    if ($branches.Count -ne 1 -or $registered -clike 'prunable*') {
        throw 'Manual entry requires a registered worktree with an attached branch.'
    }
    $ref = & git -C $Path symbolic-ref --quiet HEAD
    $matchedRef = $LASTEXITCODE -eq 0 -and $branches[0] -ceq "branch $ref"
    $backlink = Join-Path $gitDir 'gitdir'
    Assert-PhysicalDispatcherPath $backlink
    $registeredPointer = [IO.File]::ReadAllText($backlink).TrimEnd([char]10, [char]13)
    if (!$matchedRef -or [IO.Path]::GetDirectoryName($gitDir) -ine (Join-Path $commonDir 'worktrees') -or
        ![IO.Path]::IsPathRooted($registeredPointer) -or [IO.Path]::GetFullPath($registeredPointer) -ine $pointer) {
        throw 'The registered worktree does not match the linked Git metadata.'
    }
    $mainWorktree = [IO.Path]::GetDirectoryName($commonDir)
    $historicalPath = Join-Path (Split-Path $mainWorktree -Parent) 'fable-tower-i3-4-loop-stop'
    if ($Path -ieq $historicalPath -or $branches[0] -ieq 'branch refs/heads/codex/i3-4-loop-stop' -or
        $registered -like 'locked *69635101-c147-460a-a8ad-5ab7e0b7f16e*') {
        throw 'The historical worktree and branch of issue #23 are isolated.'
    }
}

function Invoke-FableSequentialCycle {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][guid]$ExecutionId,
        [Parameter(Mandatory)][scriptblock]$Project,
        [Parameter(Mandatory)][scriptblock]$PrepareReady,
        [Parameter(Mandatory, ParameterSetName='Orca')][scriptblock]$RunWorker,
        [Parameter(Mandatory, ParameterSetName='Orca')][scriptblock]$RequestStop,
        [Parameter(Mandatory, ParameterSetName='Codex')][ValidateRange(1, 2147483647)][int]$CodexIssueNumber,
        [ValidateRange(1, 2147483647)][int]$AdapterTimeoutMilliseconds = 30000,
        [Parameter(Mandatory)][datetimeoffset]$WindowStart,
        [Parameter(Mandatory)][datetimeoffset]$WindowEnd,
        [Parameter(Mandatory)][ValidateRange(1, 2147483647)][int]$RunTimeoutMilliseconds,
        [Parameter(Mandatory)][ValidateRange(0, 1)][int]$AvailableUnits,
        [Threading.CancellationToken]$CancellationToken = [Threading.CancellationToken]::None
    )

    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = [Security.Principal.WindowsPrincipal]::new($identity)
    if ($identity.Name -ine 'THIAGO\thpab' -or
        $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
        throw 'Manual entry requires the provisioned non-elevated dispatcher identity.'
    }
    $moduleWorktree = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
    if ((Get-Location).ProviderPath -ine $moduleWorktree) {
        throw 'Manual entry must run from the linked worktree that contains this module.'
    }
    Assert-PhysicalDispatcherPath $PSCommandPath
    Assert-DispatcherWorktree $moduleWorktree
    Invoke-FableSequentialCycleCore @PSBoundParameters -Source Manual
}

function Invoke-FableSequentialCycleCore {
    [CmdletBinding()]
    param(
        [string]$StateDirectory,
        [Parameter(Mandatory)][ValidateSet('Manual','Scheduled')][string]$Source,
        [Parameter(Mandatory)][guid]$ExecutionId,
        [Parameter(Mandatory)][scriptblock]$Project,
        [Parameter(Mandatory)][scriptblock]$PrepareReady,
        [scriptblock]$RunWorker,
        [scriptblock]$RequestStop,
        [int]$CodexIssueNumber,
        [scriptblock]$StopReason,
        [ValidateRange(1, 2147483647)][int]$AdapterTimeoutMilliseconds = 30000,
        [datetimeoffset]$WindowStart,
        [datetimeoffset]$WindowEnd,
        [ValidateRange(1, 2147483647)][int]$RunTimeoutMilliseconds,
        [ValidateRange(0, 1)][int]$AvailableUnits,
        [Threading.CancellationToken]$CancellationToken = [Threading.CancellationToken]::None
    )

    $ErrorActionPreference = 'Stop'
    $workingDirectory = (Get-Location).ProviderPath
    $commonData = [Environment]::GetFolderPath('CommonApplicationData')
    if ([string]::IsNullOrWhiteSpace($commonData)) { throw 'Dispatcher guard requires Windows CommonApplicationData.' }
    $provisionedDirectory = Join-Path $commonData 'FableTower\Dispatcher'
    if ($StateDirectory) {
        $StateDirectory = [IO.Path]::GetFullPath($StateDirectory)
        $tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\') + '\'
        if (!$StateDirectory.StartsWith($tempRoot, [StringComparison]::OrdinalIgnoreCase)) {
            throw 'An explicit state directory is only supported for temporary fixtures.'
        }
    }
    $useManualLimits = !$StateDirectory -or $PSBoundParameters.ContainsKey('WindowStart') -or
        $PSBoundParameters.ContainsKey('WindowEnd') -or $PSBoundParameters.ContainsKey('RunTimeoutMilliseconds') -or
        $PSBoundParameters.ContainsKey('AvailableUnits') -or $PSBoundParameters.ContainsKey('CancellationToken')
    if ($useManualLimits) {
        if ($Source -cne 'Manual' -or $StopReason -or !$RunTimeoutMilliseconds -or
            !$PSBoundParameters.ContainsKey('AvailableUnits') -or
            !$PSBoundParameters.ContainsKey('WindowStart') -or !$PSBoundParameters.ContainsKey('WindowEnd') -or
            $WindowEnd -le $WindowStart) {
            throw 'Manual entry requires a valid window, a run timeout and an explicit budget of zero or one work unit.'
        }
        if ($ExecutionId -eq [guid]'69635101-c147-460a-a8ad-5ab7e0b7f16e') {
            throw 'The historical execution of issue #23 is isolated.'
        }
    } elseif (!$StopReason) {
        throw 'The explicit fixture state directory requires a stop adapter or manual limits.'
    }
    $policy = Import-PowerShellDataFile (Join-Path $PSScriptRoot '../project-management/PlanningPolicy.psd1')
    $projectFields = (Import-PowerShellDataFile (Join-Path $PSScriptRoot '../github/FableProject.psd1')).Fields.Keys
    # Pilot limits are tighter than the general Kanban policy.
    $executionLimit = [Math]::Min(1, $policy.InProgressWipLimit)
    $reviewLimit = [Math]::Min(1, $policy.InReviewWipLimit)
    $refillLimit = [Math]::Min($policy.ReadyCapacity, $policy.ReadyRefillBatchMax)

    $entry = {
        $runClock = [Diagnostics.Stopwatch]::StartNew()
        $id = $ExecutionId.ToString('D')
        $trail = Join-Path $StateDirectory "cycle-$id.jsonl"
        $issueNumber = $null
        $dispatchId = $null

        function Write-CycleEvent([string]$Stage, $Evidence) {
            $event = [ordered]@{
                utc = [datetime]::UtcNow.ToString('o'); executionId = $id; issue = $issueNumber
                dispatch = $dispatchId; stage = $Stage; evidence = $Evidence
            }
            $line = ($event | ConvertTo-Json -Depth 8 -Compress) + [Environment]::NewLine
            $bytes = [Text.Encoding]::UTF8.GetBytes($line)
            $stream.Write($bytes, 0, $bytes.Length)
            $stream.Flush($true)
        }

        function Stop-Cycle([string]$Reason) {
            Write-CycleEvent 'suspended' $Reason
            return [pscustomobject]@{ outcome = $Reason; executionId = $id; trail = $trail }
        }

        function Assert-TaskResponse($Task) {
            if ($Task.number -isnot [int] -or $Task.number -le 0 -or
                [string]::IsNullOrWhiteSpace($Task.itemId) -or [string]::IsNullOrWhiteSpace($Task.issueId) -or
                $Task.state -cnotin @('OPEN','CLOSED') -or $Task.archived -isnot [bool] -or
                $Task.body -isnot [string] -or $Task.fields -isnot [Collections.IDictionary] -or
                $Task.blockedBy -isnot [array] -or $Task.linkedPullRequests -isnot [array]) {
                throw 'Incomplete Project task response.'
            }
            foreach ($key in $projectFields) {
                if (!$Task.fields.Contains($key)) { throw "Incomplete Project task response: missing field $key." }
            }
        }

        function Read-Project($Parameters, [switch]$Readback) {
            $result = Invoke-ProjectAdapter $Parameters -Readback:$Readback
            if ($result.ok -cne $true -or $result.ok -isnot [bool] -or $result.data -isnot [Collections.IDictionary]) {
                throw "Project read failed: $($Parameters.Operation)"
            }
            $data = $result.data
            if ($Parameters.Operation -cin @('List','Eligible')) {
                if (!$data.Contains('count') -or $data.count -isnot [int] -or
                    $data.items -isnot [array] -or $data.items.Count -ne $data.count -or
                    ($Parameters.Operation -ceq 'Eligible' -and $data.excluded -isnot [array])) {
                    throw "Incomplete Project snapshot: $($Parameters.Operation)."
                }
                foreach ($item in $data.items) { Assert-TaskResponse $item }
                foreach ($excluded in $data.excluded) {
                    if ($excluded.number -isnot [int] -or $excluded.number -le 0 -or
                        $excluded.reasons -isnot [array] -or !$excluded.reasons.Count) {
                        throw 'Incomplete Project exclusion response.'
                    }
                }
            } elseif ($Parameters.Operation -ceq 'Get') {
                Assert-TaskResponse $data
                if ($data.number -ne $Parameters.IssueNumber) { throw 'Project returned a different issue.' }
            }
            return $data
        }

        function Get-StopSignal {
            if (!$useManualLimits) {
                $signal = & $StopReason
                if ($null -ne $signal -and $signal -cnotin @('cancelled','timeout')) { throw 'Unknown stop signal.' }
                return $signal
            }
            if ($CancellationToken.IsCancellationRequested) { return 'cancelled' }
            if ($runClock.ElapsedMilliseconds -ge $RunTimeoutMilliseconds) { return 'timeout' }
            $now = [datetimeoffset]::UtcNow
            if ($now -lt $WindowStart -or $now -ge $WindowEnd) { return 'outside-window' }
            if ($AvailableUnits -eq 0) { return 'budget-exhausted' }
        }

        function Assert-NotStopped {
            $signal = Get-StopSignal
            if ($null -ne $signal) { throw $signal }
        }

        function Invoke-BoundedAdapter([scriptblock]$Adapter, [array]$Arguments, [string]$Phase,
            [switch]$ObserveStop, [switch]$AllowMultiple) {
            # A separate pipeline lets the coordinator poll cancellation without waiting on the adapter.
            $pipeline = [PowerShell]::Create()
            $pending = $null
            $stopping = $null
            try {
                [void]$pipeline.AddScript('$ErrorActionPreference = ''Stop''').AddStatement()
                [void]$pipeline.AddCommand('Set-Location').AddParameter('LiteralPath', $workingDirectory).AddStatement()
                [void]$pipeline.AddScript($Adapter.ToString())
                foreach ($argument in $Arguments) { [void]$pipeline.AddArgument($argument) }
                $clock = [Diagnostics.Stopwatch]::StartNew()
                if ($useManualLimits -and $ObserveStop) { Assert-NotStopped }
                $pending = $pipeline.BeginInvoke()
                while (!$pending.IsCompleted) {
                    if ($ObserveStop) { Assert-NotStopped }
                    $remaining = $AdapterTimeoutMilliseconds - $clock.ElapsedMilliseconds
                    if ($remaining -le 0) { throw 'timeout' }
                    [void]$pending.AsyncWaitHandle.WaitOne([int][Math]::Min(50, $remaining))
                }
                $output = $pipeline.EndInvoke($pending)
                if ($AllowMultiple) { return $output }
                if ($output.Count -ne 1) { throw "Invalid $Phase adapter response." }
                return ,$output[0]
            } finally {
                if ($pending -and !$pending.IsCompleted) {
                    # Cancellation of the local pipeline still leaves remote effects unconfirmed.
                    $stopping = $pipeline.BeginStop($null, $null)
                    [void]$pending.AsyncWaitHandle.WaitOne(1000)
                    Write-CycleEvent 'adapter-interrupted' @{ phase = $Phase; pipelineStopped = $pending.IsCompleted }
                }
                if ((!$pending -or $pending.IsCompleted) -and (!$stopping -or $stopping.IsCompleted)) {
                    $pipeline.Dispose()
                }
            }
        }

        function Invoke-ProjectAdapter($Parameters, [switch]$Readback) {
            if (!$useManualLimits) { return & $Project $Parameters }
            return Invoke-BoundedAdapter $Project @($Parameters) ('project-' + $Parameters.Operation) -ObserveStop:(!$Readback)
        }

        function Get-NativeDependencySnapshot($Task) {
            $dependencies = $Task.blockedBy | ForEach-Object {
                '{0}#{1}:{2}:{3}' -f $_.repository.nameWithOwner, $_.number, $_.state, $_.stateReason
            } | Sort-Object -CaseSensitive
            return ($dependencies -join ',')
        }

        function Test-TaskSnapshot($Observed, $Baseline, $Fields) {
            if ($Observed.state -cne 'OPEN' -or $Observed.archived -ne $false -or
                $Observed.number -ne $Baseline.number -or $Observed.itemId -cne $Baseline.itemId -or
                $Observed.issueId -cne $Baseline.issueId -or
                $Observed.body -cne $Baseline.body -or
                (Get-NativeDependencySnapshot $Observed) -cne (Get-NativeDependencySnapshot $Baseline)) { return $false }
            foreach ($key in $Fields.Keys) {
                if ($Observed.fields[$key] -cne $Fields[$key]) { return $false }
            }
            return $true
        }

        function Set-ConfirmedField($Task, [string]$Name, $Value, $Expected) {
            Assert-NotStopped
            $change = @{}
            $change[$Name] = $Value
            $Expected[$Name] = $Value
            Write-CycleEvent 'write-intent' @{ issue = $Task.number; field = $Name; expected = $Value }
            $updateError = $null
            try { $result = Invoke-ProjectAdapter @{Operation='Update';IssueNumber=$Task.number;Fields=$change;Apply=$true} }
            catch { $result = $null; $updateError = $_.Exception.Message }
            # Read back an attempted write even when a run limit has been reached.
            $read = Read-Project @{Operation='Get';IssueNumber=$Task.number} -Readback
            $confirmed = (Test-TaskSnapshot $read $Task $Expected)
            Write-CycleEvent 'read-back' @{
                issue = $Task.number; field = $Name; observed = $read.fields[$Name]
                state = $read.state; updateAcknowledged = ($result.ok -is [bool] -and $result.ok)
                updateError = $updateError; matched = $confirmed
            }
            if ($result.ok -isnot [bool] -or !$result.ok -or !$confirmed) {
                throw "Unconfirmed Project mutation: issue $($Task.number), $Name"
            }
        }

        $stream = [IO.File]::Open($trail, 'CreateNew', 'Write', 'Read')
        try {
            Write-CycleEvent 'entered' @{
                source = $Source; worktree = $workingDirectory; availableUnits = $AvailableUnits
                windowStart = $WindowStart; windowEnd = $WindowEnd; runTimeoutMilliseconds = $RunTimeoutMilliseconds
            }
            Assert-NotStopped
            $null = Read-Project @{Operation='Validate'}
            $snapshot = Read-Project @{Operation='List'}
            if (@($snapshot.items | Where-Object {$_.fields.Status -ceq 'In Progress'}).Count -ge $executionLimit -or
                @($snapshot.items | Where-Object {$_.fields.Status -ceq 'In Review'}).Count -ge $reviewLimit) {
                return (Stop-Cycle 'capacity')
            }

            if (!@($snapshot.items | Where-Object {$_.fields.Status -ceq 'Ready'}).Count) {
                if ($CodexIssueNumber) { return (Stop-Cycle 'authorized-candidate-unavailable') }
                Assert-NotStopped
                $prepared = @(if ($useManualLimits) {
                    Invoke-BoundedAdapter $PrepareReady @($snapshot, $refillLimit) 'prepare-ready' -ObserveStop -AllowMultiple
                } else { & $PrepareReady $snapshot $refillLimit })
                if ($prepared.Count -gt $refillLimit -or
                    @($prepared | Select-Object -Unique).Count -ne $prepared.Count -or
                    @($prepared | Where-Object {($_ -isnot [int] -and $_ -isnot [long]) -or $_ -le 0}).Count) {
                    return (Stop-Cycle 'invalid-refill')
                }
                foreach ($number in $prepared) {
                    $fresh = Read-Project @{Operation='List'}
                    if (@($fresh.items | Where-Object {$_.fields.Status -ceq 'In Progress'}).Count -ge $executionLimit -or
                        @($fresh.items | Where-Object {$_.fields.Status -ceq 'In Review'}).Count -ge $reviewLimit -or
                        @($fresh.items | Where-Object {$_.fields.Status -ceq 'Ready'}).Count -ge $policy.ReadyCapacity) {
                        return (Stop-Cycle 'capacity')
                    }
                    $card = Read-Project @{Operation='Get';IssueNumber=$number}
                    if ($card.state -cne 'OPEN' -or $card.archived -ne $false -or $card.fields.Status -cne 'Backlog' -or
                        $card.fields.'Execution ID') { return (Stop-Cycle 'invalid-refill') }
                    $expectedCard = @{}
                    foreach ($key in $card.fields.Keys) { $expectedCard[$key] = $card.fields[$key] }
                    Set-ConfirmedField $card 'Status' 'Ready' $expectedCard
                }
            }

            Assert-NotStopped
            $eligible = Read-Project @{Operation='Eligible'}
            if (!$eligible.count) { return (Stop-Cycle 'no-candidate') }
            if ($CodexIssueNumber) {
                $baseline = @($eligible.items | Where-Object number -eq $CodexIssueNumber)
                if ($baseline.Count -ne 1) { return (Stop-Cycle 'authorized-candidate-unavailable') }
                $baseline = $baseline[0]
            } else {
                $baseline = $eligible.items[0]
            }
            $issueNumber = $baseline.number
            $current = Read-Project @{Operation='Get';IssueNumber=$issueNumber}
            if (!(Test-TaskSnapshot $current $baseline $baseline.fields) -or
                $current.fields.Status -cne 'Ready' -or $current.fields.'Execution ID') {
                return (Stop-Cycle 'candidate-changed')
            }
            $attempts = $current.fields.Attempts
            if ($null -ne $attempts -and ([string]$attempts -notmatch '^(0|[1-9][0-9]*)$')) {
                return (Stop-Cycle 'invalid-attempts')
            }
            if ([long]$attempts -ge 2) { return (Stop-Cycle 'attempt-limit') }
            $snapshot = Read-Project @{Operation='List'}
            if (@($snapshot.items | Where-Object {$_.fields.Status -ceq 'In Progress'}).Count -ge $executionLimit -or
                @($snapshot.items | Where-Object {$_.fields.Status -ceq 'In Review'}).Count -ge $reviewLimit) {
                return (Stop-Cycle 'capacity')
            }

            $expected = @{}
            foreach ($key in $current.fields.Keys) { $expected[$key] = $current.fields[$key] }
            Set-ConfirmedField $current 'Execution ID' $id $expected
            Set-ConfirmedField $current 'Attempts' ([int]$attempts + 1) $expected
            if (!$current.fields.'Start Date') {
                Set-ConfirmedField $current 'Start Date' ([datetime]::UtcNow.ToString('yyyy-MM-dd')) $expected
            }
            Set-ConfirmedField $current 'Status' 'In Progress' $expected
            $selection = Read-Project @{Operation='Eligible'}
            $snapshot = Read-Project @{Operation='List'}
            $last = Read-Project @{Operation='Get';IssueNumber=$issueNumber}
            $reasons = @(($selection.excluded | Where-Object number -eq $issueNumber).reasons | Sort-Object)
            $active = @($snapshot.items | Where-Object {$_.fields.Status -ceq 'In Progress'})
            if (($reasons -join ',') -cne 'execution_id_present,status_not_ready' -or
                !(Test-TaskSnapshot $last $current $expected) -or $active.Count -ne 1 -or
                !(Test-TaskSnapshot $active[0] $current $expected) -or
                @($snapshot.items | Where-Object {$_.fields.Status -ceq 'In Review'}).Count -ge $reviewLimit) {
                return (Stop-Cycle 'admission-unconfirmed')
            }

            Assert-NotStopped
            if ($CodexIssueNumber) {
                $unit = "#${issueNumber}/attempt-$($expected.Attempts)"
                $reservation = @{
                    executor = 'Codex'; unit = $unit; worktree = $workingDirectory
                    attempt = $expected.Attempts; agentRole = $current.fields.Agent
                    admissionEndsAt = $WindowEnd.ToUniversalTime().ToString('o')
                }
                Write-CycleEvent 'codex-admitted' $reservation
                return [pscustomobject]@{
                    outcome = 'codex-admitted'; executionId = $id; issue = $issueNumber
                    reservation = $reservation; trail = $trail
                }
            }
            Write-CycleEvent 'launch-intent' @{ worktree = (Get-Location).ProviderPath }
            # A thrown, timed out or missing receipt leaves launch and worker effects ambiguous.
            $worker = Invoke-BoundedAdapter $RunWorker @($last, $id) 'worker' -ObserveStop
            if ($worker.executionId -isnot [string] -or $worker.executionId -cne $id -or
                $worker.runId -isnot [string] -or [string]::IsNullOrWhiteSpace($worker.runId) -or
                $worker.taskId -isnot [string] -or [string]::IsNullOrWhiteSpace($worker.taskId) -or
                $worker.dispatchId -isnot [string] -or [string]::IsNullOrWhiteSpace($worker.dispatchId)) {
                return (Stop-Cycle 'launch-unconfirmed')
            }
            $dispatchId = $worker.dispatchId
            Write-CycleEvent 'worker-observed' @{
                runId = $worker.runId; taskId = $worker.taskId
                outcome = $worker.outcome; workerExited = $worker.workerExited
                descendantsExited = $worker.descendantsExited; identityVerified = $worker.identityVerified
                observation = $worker.observation
            }
            $signal = Get-StopSignal
            if ($worker.outcome -in 'cancelled','timeout' -or $null -ne $signal) {
                Write-CycleEvent 'stop-intent' @{ dispatchId = $dispatchId; signal = $signal; workerOutcome = $worker.outcome }
                $receipt = Invoke-BoundedAdapter $RequestStop @($dispatchId, $id) 'stop'
                Write-CycleEvent 'stop-observed' @{ outcome = $receipt.outcome; processAction = $receipt.processAction }
                return (Stop-Cycle 'worker-stop-requested')
            }
            if ($null -ne $signal -or $worker.outcome -cne 'completed' -or
                $worker.workerExited -isnot [bool] -or !$worker.workerExited -or
                $worker.descendantsExited -isnot [bool] -or !$worker.descendantsExited -or
                $worker.identityVerified -isnot [bool] -or !$worker.identityVerified -or
                $worker.observation -isnot [string] -or [string]::IsNullOrWhiteSpace($worker.observation)) {
                return (Stop-Cycle 'worker-unconfirmed')
            }

            $snapshot = Read-Project @{Operation='List'}
            if (@($snapshot.items | Where-Object {$_.fields.Status -ceq 'In Review'}).Count -ge $reviewLimit) {
                return (Stop-Cycle 'review-capacity')
            }
            $last = Read-Project @{Operation='Get';IssueNumber=$issueNumber}
            if (!(Test-TaskSnapshot $last $current $expected)) { return (Stop-Cycle 'handoff-unconfirmed') }
            Set-ConfirmedField $last 'Status' 'In Review' $expected
            Write-CycleEvent 'handoff-confirmed' 'In Review'
            return [pscustomobject]@{ outcome = 'handoff-confirmed'; executionId = $id; trail = $trail }
        } catch {
            Write-CycleEvent 'failure' $_.Exception.Message
            $reason = if ($_.Exception.Message -cin @('cancelled','timeout','outside-window','budget-exhausted')) {
                $_.Exception.Message
            } else { 'interrupted' }
            return (Stop-Cycle $reason)
        } finally {
            $stream.Dispose()
        }
    }

    if ($StateDirectory) {
        Invoke-FableDispatcherGuard -StateDirectory $StateDirectory -Source $Source -ExecutionId $ExecutionId -Entry $entry -CodexReservation:($CodexIssueNumber -gt 0)
    } else {
        $StateDirectory = $provisionedDirectory
        & (Join-Path $PSScriptRoot 'Invoke-FableDispatcherGuard.ps1') -Source $Source -ExecutionId $ExecutionId -Entry $entry -CodexReservation:($CodexIssueNumber -gt 0)
    }
}

Export-ModuleMember -Function Invoke-FableSequentialCycle
