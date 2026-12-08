#requires -Version 5.1

Import-Module (Join-Path $PSScriptRoot 'FableDispatcherGuard.psm1') -ErrorAction Stop

function Invoke-FableSequentialCycle {
    [CmdletBinding()]
    param(
        [string]$StateDirectory,
        [Parameter(Mandatory)][ValidateSet('Manual','Scheduled')][string]$Source,
        [Parameter(Mandatory)][guid]$ExecutionId,
        [Parameter(Mandatory)][scriptblock]$Project,
        [Parameter(Mandatory)][scriptblock]$PrepareReady,
        [Parameter(Mandatory)][scriptblock]$RunWorker,
        [Parameter(Mandatory)][scriptblock]$RequestStop,
        [Parameter(Mandatory)][scriptblock]$StopReason,
        # This timeout applies to RunWorker and RequestStop. The synchronous Project,
        # PrepareReady and StopReason adapters must enforce their own deadlines (#24).
        [ValidateRange(1, 2147483647)][int]$AdapterTimeoutMilliseconds = 30000
    )

    $ErrorActionPreference = 'Stop'
    $policy = Import-PowerShellDataFile (Join-Path $PSScriptRoot '../project-management/PlanningPolicy.psd1')
    $projectFields = (Import-PowerShellDataFile (Join-Path $PSScriptRoot '../github/FableProject.psd1')).Fields.Keys
    # Pilot limits are tighter than the general Kanban policy.
    $executionLimit = [Math]::Min(1, $policy.InProgressWipLimit)
    $reviewLimit = [Math]::Min(1, $policy.InReviewWipLimit)
    $refillLimit = [Math]::Min($policy.ReadyCapacity, $policy.ReadyRefillBatchMax)

    $entry = {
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

        function Read-Project($Parameters) {
            $result = & $Project $Parameters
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

        function Assert-NotStopped {
            $signal = & $StopReason
            if ($null -ne $signal) {
                if ($signal -cnotin @('cancelled','timeout')) { throw 'Unknown stop signal.' }
                throw $signal
            }
        }

        function Invoke-WorkerAdapter([scriptblock]$Adapter, [array]$Arguments, [string]$Phase, [switch]$ObserveStop) {
            # A separate pipeline lets the coordinator poll cancellation without waiting on the adapter.
            $pipeline = [PowerShell]::Create()
            $pending = $null
            $stopping = $null
            try {
                [void]$pipeline.AddScript('$ErrorActionPreference = ''Stop''').AddStatement()
                [void]$pipeline.AddScript($Adapter.ToString())
                foreach ($argument in $Arguments) { [void]$pipeline.AddArgument($argument) }
                $clock = [Diagnostics.Stopwatch]::StartNew()
                $pending = $pipeline.BeginInvoke()
                while (!$pending.IsCompleted) {
                    if ($ObserveStop) { Assert-NotStopped }
                    $remaining = $AdapterTimeoutMilliseconds - $clock.ElapsedMilliseconds
                    if ($remaining -le 0) { throw 'timeout' }
                    [void]$pending.AsyncWaitHandle.WaitOne([int][Math]::Min(50, $remaining))
                }
                $output = $pipeline.EndInvoke($pending)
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
            try { $result = & $Project @{Operation='Update';IssueNumber=$Task.number;Fields=$change;Apply=$true} }
            catch { $result = $null }
            $read = Read-Project @{Operation='Get';IssueNumber=$Task.number}
            $confirmed = (Test-TaskSnapshot $read $Task $Expected)
            Write-CycleEvent 'read-back' @{
                issue = $Task.number; field = $Name; observed = $read.fields[$Name]
                state = $read.state; updateAcknowledged = ($result.ok -is [bool] -and $result.ok); matched = $confirmed
            }
            if ($result.ok -isnot [bool] -or !$result.ok -or !$confirmed) {
                throw "Unconfirmed Project mutation: issue $($Task.number), $Name"
            }
        }

        $stream = [IO.File]::Open($trail, 'CreateNew', 'Write', 'Read')
        try {
            Write-CycleEvent 'entered' $Source
            Assert-NotStopped
            $null = Read-Project @{Operation='Validate'}
            $snapshot = Read-Project @{Operation='List'}
            if (@($snapshot.items | Where-Object {$_.fields.Status -ceq 'In Progress'}).Count -ge $executionLimit -or
                @($snapshot.items | Where-Object {$_.fields.Status -ceq 'In Review'}).Count -ge $reviewLimit) {
                return (Stop-Cycle 'capacity')
            }

            if (!@($snapshot.items | Where-Object {$_.fields.Status -ceq 'Ready'}).Count) {
                Assert-NotStopped
                $prepared = @(& $PrepareReady $snapshot $refillLimit)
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
            $baseline = $eligible.items[0]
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
            Write-CycleEvent 'launch-intent' @{ worktree = (Get-Location).ProviderPath }
            # A thrown, timed out or missing receipt leaves launch and worker effects ambiguous.
            $worker = Invoke-WorkerAdapter $RunWorker @($last, $id) 'worker' -ObserveStop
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
            $signal = & $StopReason
            if ($worker.outcome -in 'cancelled','timeout' -or $signal -in 'cancelled','timeout') {
                Write-CycleEvent 'stop-intent' @{ dispatchId = $dispatchId; signal = $signal; workerOutcome = $worker.outcome }
                $receipt = Invoke-WorkerAdapter $RequestStop @($dispatchId, $id) 'stop'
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
            $reason = if ($_.Exception.Message -cin @('cancelled','timeout')) { $_.Exception.Message } else { 'interrupted' }
            return (Stop-Cycle $reason)
        } finally {
            $stream.Dispose()
        }
    }

    if ($StateDirectory) {
        Invoke-FableDispatcherGuard -StateDirectory $StateDirectory -Source $Source -ExecutionId $ExecutionId -Entry $entry
    } else {
        $commonData = [Environment]::GetFolderPath('CommonApplicationData')
        if ([string]::IsNullOrWhiteSpace($commonData)) { throw 'Dispatcher guard requires Windows CommonApplicationData.' }
        $StateDirectory = Join-Path $commonData 'FableTower\Dispatcher'
        & (Join-Path $PSScriptRoot 'Invoke-FableDispatcherGuard.ps1') -Source $Source -ExecutionId $ExecutionId -Entry $entry
    }
}

Export-ModuleMember -Function Invoke-FableSequentialCycle
