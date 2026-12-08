#requires -Version 5.1
# This fixture runs with the in-memory GitHub transport from Test-FableProject.ps1.
$cycleModule = Import-Module (Join-Path $PSScriptRoot '../../orchestration/FableSequentialCycle.psm1') -PassThru
$guardModule = Import-Module (Join-Path $PSScriptRoot '../../orchestration/FableDispatcherGuard.psm1') -PassThru
try {
    foreach ($case in 'Handoff','Refill','NoCandidate','ExecutorFull','ReviewerFull','Timeout','Cancelled','Unknown',
        'LaunchFailure','RemoteAmbiguous','ThirdAttempt','ReviewerFilled','OversizedRefill',
        'MissingList','IncompleteHandoff','MissingDependencies','NativeDependencyAdded','StalledWorker','CancelledWhileWaiting','StalledStop') {
        & $module {
            param($Case, $Body)
            $script:Fixture.issues.Clear()
            $script:Fixture.items.Clear()
            $fields = @{Status='Ready'; Agent='Developer'; Priority='P0'; Department='Engineering'; Complexity='S'; Risk='Low'; Autonomy='Autonomous'; Attempts=1}
            if ($Case -in 'Refill','NoCandidate','OversizedRefill') { $fields.Status = 'Backlog' }
            if ($Case -ceq 'ThirdAttempt') { $fields.Attempts = 2 }
            foreach ($number in 2..5) {
                if ($number -eq 2 -or $Case -in 'Refill','OversizedRefill') { [void](Add-FixtureIssue $number $Body $fields) }
            }
            if ($Case -ceq 'ExecutorFull') { [void](Add-FixtureIssue 10 $Body @{Status='In Progress'}) }
            if ($Case -ceq 'ReviewerFull') { [void](Add-FixtureIssue 10 $Body @{Status='In Review'}) }
        } $case $body

        $state = Join-Path ([IO.Path]::GetTempPath()) ('FableTower-stop-' + [guid]::NewGuid().ToString('N'))
        [void][IO.Directory]::CreateDirectory($state)
        $id = [guid]::NewGuid()
        $seen = @{pm=0;inProgressLists=0;readAfterAmbiguous=$false;nativeDependencyAdded=$false}
        $writesBefore = & $module { $script:Fixture.writeCalls }
        $adapterMarker = Join-Path $state 'adapter-entered'
        $runAdapter = {
            param($Task,$RunId)
            @{
                executionId=$RunId;runId='fixture-run';taskId='fixture-task';dispatchId='fixture-dispatch';outcome='completed'
                workerExited=$true;descendantsExited=$true;identityVerified=$true;observation='Synthetic worker observation'
            }
        }
        $stopAdapter = {
            param($Dispatch,$RunId)
            if ($Dispatch -cne 'fixture-dispatch' -or !$RunId) { throw 'Wrong stop correlation.' }
            @{outcome='stop_unknown';processAction='closed_agent_terminal'}
        }
        if ($case -cin @('Timeout','StalledStop','Unknown')) {
            $workerText = $runAdapter.ToString()
            if ($case -cin @('Timeout','StalledStop')) { $workerText = $workerText.Replace("outcome='completed'", "outcome='timeout'") }
            $runAdapter = [scriptblock]::Create($workerText.Replace('descendantsExited=$true','descendantsExited=$false'))
        }
        if ($case -ceq 'LaunchFailure') { $runAdapter = { throw 'Simulated lost dispatch receipt.' } }
        if ($case -cin @('StalledWorker','CancelledWhileWaiting','StalledStop')) {
            $sleepingAdapter = [scriptblock]::Create(
                "[IO.File]::WriteAllText('" + $adapterMarker.Replace("'", "''") + "','entered'); Start-Sleep -Seconds 30"
            )
            if ($case -ceq 'StalledStop') { $stopAdapter = $sleepingAdapter }
            else { $runAdapter = $sleepingAdapter }
        }
        $parameters = @{
            StateDirectory=$state; Source='Manual'; ExecutionId=$id
            StopReason={
                if ($case -ceq 'Cancelled' -or ($case -ceq 'CancelledWhileWaiting' -and [IO.File]::Exists($adapterMarker))) {
                    'cancelled'
                }
            }
            Project={
                param($Request)
                if ($case -ceq 'NativeDependencyAdded' -and $Request.Operation -ceq 'Get' -and
                    $seen.inProgressLists -eq 1 -and !$seen.nativeDependencyAdded) {
                    & $module {
                        param($Body)
                        $blocker = Add-FixtureIssue 10 $Body @{Status='Backlog'}
                        $script:Fixture.issues[2].blockedBy = New-FixturePage @($blocker)
                    } $body
                    $seen.nativeDependencyAdded = $true
                }
                $response = Invoke-Fixture $Request
                if ($case -ceq 'RemoteAmbiguous' -and $Request.Operation -ceq 'Update') {
                    throw 'Simulated lost reply after mutation.'
                }
                if ($case -ceq 'RemoteAmbiguous' -and $Request.Operation -ceq 'Get' -and $response.data.fields.'Execution ID') {
                    $seen.readAfterAmbiguous = $true
                }
                if ($Request.Operation -ceq 'List') {
                    if ($case -ceq 'MissingList') { $response.data.Remove('items') }
                    if (@($response.data.items | Where-Object {$_.fields.Status -ceq 'In Progress'}).Count) {
                        $seen.inProgressLists++
                        if ($seen.inProgressLists -eq 2) {
                            if ($case -ceq 'IncompleteHandoff') { $response.data.count++ }
                            if ($case -ceq 'ReviewerFilled') {
                                & $module { param($Body) [void](Add-FixtureIssue 10 $Body @{Status='In Review'}) } $body
                                $response = Invoke-Fixture $Request
                            }
                        }
                    }
                }
                if ($case -ceq 'MissingDependencies' -and $Request.Operation -ceq 'Get') {
                    $response.data.Remove('blockedBy')
                }
                $response
            }
            PrepareReady={
                param($Snapshot,$Limit)
                $seen.pm++
                if ($Limit -ne 3 -or @($Snapshot.items | Where-Object {$_.fields.Status -ceq 'Ready'}).Count) {
                    throw 'Invalid PM invocation.'
                }
                if ($case -ceq 'Refill') { 2; 3; 4 }
                if ($case -ceq 'OversizedRefill') { 2; 3; 4; 5 }
            }
            RunWorker=$runAdapter; RequestStop=$stopAdapter
        }
        if ($case -cin @('StalledWorker','CancelledWhileWaiting','StalledStop')) { $parameters.AdapterTimeoutMilliseconds = 1500 }
        try {
            $clock = [Diagnostics.Stopwatch]::StartNew()
            $result = Invoke-FableSequentialCycle @parameters
            $expectation = @{
                Handoff='handoff-confirmed';Refill='handoff-confirmed';NoCandidate='no-candidate';ExecutorFull='capacity'
                ReviewerFull='capacity';Timeout='worker-stop-requested';Cancelled='cancelled';Unknown='worker-unconfirmed'
                LaunchFailure='interrupted';RemoteAmbiguous='interrupted';ThirdAttempt='attempt-limit'
                ReviewerFilled='review-capacity';OversizedRefill='invalid-refill'
                MissingList='interrupted';IncompleteHandoff='interrupted';MissingDependencies='interrupted'
                NativeDependencyAdded='admission-unconfirmed'
                StalledWorker='timeout';CancelledWhileWaiting='cancelled';StalledStop='timeout'
            }
            Assert-Check ($result.outcome -ceq $expectation[$case]) "Loop stop: outcome for $case (actual: $($result.outcome), trail: $(Get-Content -LiteralPath $result.trail -Raw))"
            $status = Invoke-FableDispatcherGuard -StateDirectory $state
            Assert-Check ($status.status -ceq 'reconciliation-required' -and $status.execution.executionId -ceq $id.ToString('D')) "Loop stop: durable guard retained for $case"
            $events = @(Get-Content -LiteralPath $result.trail | ForEach-Object { $_ | ConvertFrom-Json })
            Assert-Check ($events[0].stage -ceq 'entered' -and @($events | Where-Object {$_.executionId -cne $id.ToString('D')}).Count -eq 0) "Loop stop: correlated trail for $case"

            $requiresLaunch = $case -in 'Handoff','Refill','Timeout','Unknown','LaunchFailure','ReviewerFilled',
                'IncompleteHandoff','StalledWorker','CancelledWhileWaiting','StalledStop'
            Assert-Check (@($events | Where-Object {$_.stage -ceq 'launch-intent'}).Count -eq [int]$requiresLaunch -and
                @($events | Where-Object {$_.stage -ceq 'stop-intent'}).Count -eq [int]($case -cin @('Timeout','StalledStop'))) "Loop stop: worker and stop intents for $case"
            if ($case -in 'NoCandidate','ExecutorFull','ReviewerFull','Cancelled','ThirdAttempt','OversizedRefill','MissingList','MissingDependencies') {
                Assert-Check ((& $module {$script:Fixture.writeCalls}) -eq $writesBefore) "Loop stop: zero mutations in $case"
            }
            if ($case -cin @('StalledWorker','CancelledWhileWaiting','StalledStop')) {
                $interrupted = @($events | Where-Object {$_.stage -ceq 'adapter-interrupted'})
                $phase = if ($case -ceq 'StalledStop') { 'stop' } else { 'worker' }
                Assert-Check ($clock.Elapsed.TotalSeconds -lt 10 -and [IO.File]::Exists($adapterMarker) -and
                    $interrupted.Count -eq 1 -and $interrupted[0].evidence.phase -ceq $phase -and
                    $interrupted[0].evidence.pipelineStopped) "Loop stop: stalled $phase pipeline entered and was interrupted within a bounded wait (elapsed=$($clock.Elapsed.TotalSeconds), marker=$([IO.File]::Exists($adapterMarker)), event=$($interrupted.evidence | ConvertTo-Json -Compress))"
            }
            if ($case -ceq 'RemoteAmbiguous') {
                Assert-Check ($seen.readAfterAmbiguous -and @($events | Where-Object {$_.stage -ceq 'read-back'}).Count -eq 1) 'Loop stop: lost write reply triggers read-back and blocks launch'
            }
            if ($case -ceq 'NativeDependencyAdded') {
                $task = (Invoke-Fixture @{Operation='Get';IssueNumber=2}).data
                Assert-Check ($seen.nativeDependencyAdded -and $task.blockedBy.Count -eq 1 -and
                    $task.blockedBy[0].number -eq 10 -and $task.blockedBy[0].state -ceq 'OPEN' -and
                    $task.fields.Status -ceq 'In Progress' -and $task.fields.'Execution ID' -ceq $id.ToString('D') -and
                    @($events | Where-Object {$_.stage -ceq 'launch-intent'}).Count -eq 0) 'Loop stop: final Get sees new native blocker and preserves admission without launching'
            }
            if ($case -ceq 'CancelledWhileWaiting') {
                $beforeRetry = & $module { $script:Fixture.writeCalls }
                $retryId = [guid]::NewGuid()
                $parameters.ExecutionId = $retryId
                try { Invoke-FableSequentialCycle @parameters; throw 'A new attempt entered despite uncertain termination.' }
                catch { if ($_.Exception.Message -notmatch 'requires reconciliation') { throw } }
                Assert-Check ((& $module { $script:Fixture.writeCalls }) -eq $beforeRetry -and
                    !(Test-Path -LiteralPath (Join-Path $state "cycle-$retryId.jsonl")) -and
                    (Invoke-FableDispatcherGuard -StateDirectory $state).execution.executionId -ceq $id.ToString('D')) 'Loop stop: a different execution ID cannot reassign an unreconciled worker'
            }
            if ($requiresLaunch -or $case -ceq 'ThirdAttempt') {
                $task = (Invoke-Fixture @{Operation='Get';IssueNumber=2}).data
                Assert-Check ($task.fields.Attempts -eq 2) "Loop stop: preserves exactly two attempts in $case"
                $expected = if ($case -in 'Handoff','Refill') { 'In Review' } elseif($case -ceq 'ThirdAttempt') { 'Ready' } else { 'In Progress' }
                Assert-Check ($task.fields.Status -ceq $expected) "Loop stop: preserves task status in $case"
            }
            if ($case -ceq 'Refill') {
                $writes = @($events | Where-Object {$_.stage -ceq 'read-back' -and $_.evidence.field -ceq 'Status' -and $_.evidence.observed -ceq 'Ready'})
                Assert-Check ($seen.pm -eq 1 -and $writes.Count -eq 3 -and
                    (Invoke-Fixture @{Operation='Get';IssueNumber=5}).data.fields.Status -ceq 'Backlog') 'Loop stop: three read-back promotions within guard'
            }
            if ($case -ceq 'Handoff') {
                $beforeReplay = & $module {$script:Fixture.writeCalls}
                try { Invoke-FableSequentialCycle @parameters; throw 'Replay was admitted.' }
                catch { if ($_.Exception.Message -notmatch 'requires reconciliation') {throw} }
                Invoke-FableDispatcherGuard -StateDirectory $state -ExecutionId $id -TaskEvidence 'Fixture handoff confirmed' -WorkerEvidence 'Synthetic worker complete' | Out-Null
                try { Invoke-FableSequentialCycle @parameters; throw 'Reconciled replay was admitted.' }
                catch { if ($_.Exception.Message -notmatch 'already been reconciled') {throw} }
                Assert-Check ((& $module {$script:Fixture.writeCalls}) -eq $beforeReplay -and
                    @(Get-Content -LiteralPath $result.trail | Where-Object {$_ -match '"stage":"launch-intent"'}).Count -eq 1) 'Loop stop: same pending or reconciled ID cannot add a launch or attempt'
            }
        } finally {
            foreach ($file in [IO.Directory]::GetFiles($state)) { [IO.File]::Delete($file) }
            [IO.Directory]::Delete($state)
        }
    }
} finally {
    Remove-Module $cycleModule
    Remove-Module $guardModule
}
