#requires -Version 5.1
# This fixture runs with the in-memory GitHub transport from Test-FableProject.ps1.
$cycleModule = Import-Module (Join-Path $PSScriptRoot '../../orchestration/FableSequentialCycle.psm1') -PassThru
$guardModule = Import-Module (Join-Path $PSScriptRoot '../../orchestration/FableDispatcherGuard.psm1') -PassThru
try {
    if ($ManualEntry) {
        $worktreeFixture = Join-Path ([IO.Path]::GetTempPath()) ('FableTower-worktree-' + [guid]::NewGuid().ToString('N'))
        $repo = Join-Path $worktreeFixture 'repo'
        $independent = Join-Path $worktreeFixture 'independent'
        $historicalPath = Join-Path $worktreeFixture 'fable-tower-i3-4-loop-stop'
        $historicalRef = Join-Path $worktreeFixture 'other-name'
        $mismatched = Join-Path $worktreeFixture 'mismatched'
        $copied = Join-Path $worktreeFixture 'copied'
        $alias = Join-Path $worktreeFixture 'alias'
        try {
            git init --quiet $repo
            if ($LASTEXITCODE -ne 0) { throw 'Cannot create the disposable Git repository.' }
            git -C $repo remote add origin 'https://github.com/thiagopabreu/fable-tower.git'
            if ($LASTEXITCODE -ne 0) { throw 'Cannot configure the fixture origin.' }
            git -C $repo -c user.name=Fixture -c user.email=fixture@example.invalid -c commit.gpgsign=false commit --quiet --allow-empty -m Fixture
            if ($LASTEXITCODE -ne 0) { throw 'Cannot create the initial fixture commit.' }
            foreach ($pair in @(
                @{path = $independent; branch = 'fixture/independent'}
                @{path = $historicalPath; branch = 'fixture/other'}
                @{path = $historicalRef; branch = 'codex/i3-4-loop-stop'}
                @{path = $mismatched; branch = 'fixture/mismatched'}
            )) {
                git -C $repo worktree add --quiet -b $pair.branch $pair.path
                if ($LASTEXITCODE -ne 0) { throw 'Cannot create a linked fixture worktree.' }
            }
            [void][IO.Directory]::CreateDirectory($copied)
            [IO.File]::Copy((Join-Path $independent '.git'), (Join-Path $copied '.git'))
            [IO.File]::Copy((Join-Path $historicalRef '.git'), (Join-Path $mismatched '.git'), $true)
            $null = New-Item -ItemType Junction -Path $alias -Target $independent -ErrorAction Stop
            & $cycleModule { param($path) Assert-DispatcherWorktree $path } $independent
            Assert-Check $true 'Manual entry: independent registered worktree accepted'
            foreach ($refusal in @(
                @{path = $historicalPath; reason = 'historical worktree'; description = 'historical path on another ref'}
                @{path = $historicalRef; reason = 'historical worktree'; description = 'historical ref at another path'}
                @{path = $copied; reason = 'registered worktree'; description = 'copied linked worktree pointer'}
                @{path = $mismatched; reason = 'registered worktree'; description = 'historical Git metadata substituted into a registered worktree'}
                @{path = $alias; reason = 'reparse point'; description = 'worktree junction'}
            )) {
                try {
                    & $cycleModule { param($path) Assert-DispatcherWorktree $path } $refusal.path
                    throw "Unexpected admission: $($refusal.description)"
                } catch {
                    if ($_.Exception.Message -notmatch $refusal.reason) { throw }
                }
                Assert-Check $true "Manual entry: rejected $($refusal.description)"
            }
        } finally {
            if ([IO.Directory]::Exists($alias)) { [IO.Directory]::Delete($alias) }
            $resolvedFixture = (Resolve-Path -LiteralPath $worktreeFixture -ErrorAction SilentlyContinue).ProviderPath
            if ($resolvedFixture -and $resolvedFixture -ieq $worktreeFixture) {
                Remove-Item -LiteralPath $resolvedFixture -Recurse -Force
            }
        }
        foreach ($case in 'ExpiredWindow','NoBudget','Cancelled','ProjectTimeout','PrepareTimeout','CancelledAfterWrite','OneUnit','CodexAdmission','CodexUnavailable') {
            $state = Join-Path ([IO.Path]::GetTempPath()) ('FableTower-manual-' + [guid]::NewGuid().ToString('N'))
            [void][IO.Directory]::CreateDirectory($state)
            $id = [guid]::NewGuid()
            $cancellation = [Threading.CancellationTokenSource]::new()
            $timeoutMilliseconds = 10000
            $adapterTimeoutMilliseconds = 5000
            if ($case -ceq 'ProjectTimeout') { $timeoutMilliseconds = 1000 }
            if ($case -ceq 'PrepareTimeout') { $adapterTimeoutMilliseconds = 1000 }
            $now = [datetimeoffset]::UtcNow
            $parameters = @{
                StateDirectory = $state; Source = 'Manual'; ExecutionId = $id
                WindowStart = $now.AddMinutes(-2); WindowEnd = $now.AddMinutes(2)
                AvailableUnits = 1; RunTimeoutMilliseconds = $timeoutMilliseconds
                AdapterTimeoutMilliseconds = $adapterTimeoutMilliseconds; CancellationToken = $cancellation.Token
                Project = { throw 'An out-of-window, cancelled or out-of-budget entry reached the Project.' }
                PrepareReady = { throw 'Unexpected Project Manager call.' }
                RunWorker = { throw 'Unexpected worker call.' }
                RequestStop = { throw 'Unexpected stop call.' }
            }
            switch ($case) {
                'ExpiredWindow' { $parameters.WindowEnd = $now.AddMinutes(-1) }
                'NoBudget' { $parameters.AvailableUnits = 0 }
                'Cancelled' { $cancellation.Cancel() }
                'ProjectTimeout' { $parameters.Project = { Start-Sleep -Seconds 30 } }
                'PrepareTimeout' {
                    $parameters.Project = {
                        param($Request)
                        if ($Request.Operation -cin 'Validate','List') {
                            @{ ok = $true; data = @{ count = 0; items = @() } }
                        } else { throw 'Unexpected Project operation.' }
                    }
                    $parameters.PrepareReady = { Start-Sleep -Seconds 30 }
                }
                { $_ -cin 'CancelledAfterWrite','OneUnit','CodexAdmission','CodexUnavailable' } {
                    # Shared memory is limited to this fixture. Production adapters use explicit inputs.
                    $projectState = [hashtable]::Synchronized(@{
                        number = 2; workerCalls = 0; writes = 0; reads = 0; next = $false; fixture = $state; id = $id.ToString('D')
                        cancellation = $cancellation; cancelAfterWrite = $case -ceq 'CancelledAfterWrite'
                        fields = [ordered]@{
                            Status = 'Ready'; Priority = 'P0'; Agent = 'Developer'; Department = 'Engineering'
                            Complexity = 'S'; Autonomy = 'Autonomous'; Risk = 'Low'; Attempts = 0
                            'Execution ID' = $null; 'Start Date' = $null; 'Target Date' = $null
                        }
                    })
                    $fixtureKey = 'FableTowerManualEntry' + $id.ToString('N')
                    [AppDomain]::CurrentDomain.SetData($fixtureKey, $projectState)
                    $project = {
                        param($request)
                        $state = [AppDomain]::CurrentDomain.GetData('FIXTURE_KEY')
                        $active = [IO.File]::ReadAllText((Join-Path $state.fixture 'active.json')) | ConvertFrom-Json
                        if ($active.executionId -cne $state.id -or $active.source -cne 'Manual') {
                            throw 'The fixture reached an adapter without the correlated guard.'
                        }
                        if ($request.Operation -ceq 'Update') {
                            foreach ($key in $request.Fields.Keys) { $state.fields[$key] = $request.Fields[$key] }
                            $state.writes++
                            $state.next = $true
                            if ($state.cancelAfterWrite) {
                                $state.cancellation.Cancel()
                                Start-Sleep -Seconds 30
                            }
                            return @{ok = $true}
                        }
                        if ($state.next -and $request.Operation -cne 'Get') {
                            throw 'An attempted write was not followed by read-back.'
                        }
                        $fields = [ordered]@{}
                        foreach ($key in $state.fields.Keys) { $fields[$key] = $state.fields[$key] }
                        $card = @{
                            number = $state.number; issueId = 'fixture-issue'; itemId = 'fixture-item'; archived = $false
                            body = 'fixture body'; state = 'OPEN'; fields = $fields; blockedBy = @(); linkedPullRequests = @()
                        }
                        $data = switch ($request.Operation) {
                            'Validate' { @{} }
                            'Get' {
                                if ($state.next) { $state.reads++; $state.next = $false }
                                $card
                            }
                            'List' { @{count = 1; items = @($card)} }
                            'Eligible' {
                                if ($fields.Status -ceq 'Ready') {
                                    @{count = 1; items = @($card); excluded = @()}
                                } else {
                                    @{count = 0; items = @(); excluded = @(@{
                                        number = $state.number; reasons = @('status_not_ready','execution_id_present')
                                    })}
                                }
                            }
                            default { throw 'Unexpected Project operation.' }
                        }
                        @{ok = $true; data = $data}
                    }
                    $worker = {
                        param($task, $executionId)
                        $state = [AppDomain]::CurrentDomain.GetData('FIXTURE_KEY')
                        $state.workerCalls++
                        if ($executionId -cne $state.id -or $task.number -ne $state.number -or
                            $task.fields.'Execution ID' -cne $state.id -or $task.fields.Status -cne 'In Progress') {
                            throw 'The worker received the wrong work unit.'
                        }
                        @{
                            executionId = $executionId; runId = 'fixture-run'; taskId = 'fixture-task'
                            dispatchId = 'fixture-dispatch'; outcome = 'completed'; workerExited = $true
                            descendantsExited = $true; identityVerified = $true; observation = 'Simulated worker.'
                        }
                    }
                    $parameters.Project = [scriptblock]::Create($project.ToString().Replace('FIXTURE_KEY',$fixtureKey))
                    $parameters.RunWorker = [scriptblock]::Create($worker.ToString().Replace('FIXTURE_KEY',$fixtureKey))
                }
            }
            try {
                if ($case -ceq 'OneUnit') {
                    $parameters.ExecutionId = [guid]'69635101-c147-460a-a8ad-5ab7e0b7f16e'
                    try { & $cycleModule { param($p) Invoke-FableSequentialCycleCore @p } $parameters; throw 'Historical ID was admitted.' }
                    catch { if ($_.Exception.Message -notmatch 'historical execution') { throw } }
                    Assert-Check (@([IO.Directory]::GetFiles($state)).Count -eq 0) 'Manual entry: historical ID rejected before guard mutation'
                    $parameters.ExecutionId = $id
                    $entryCommand = Get-Command Invoke-FableSequentialCycle -Module FableSequentialCycle
                    Assert-Check (!$entryCommand.Parameters.ContainsKey('StateDirectory') -and
                        !$entryCommand.Parameters.ContainsKey('Source') -and
                        !$entryCommand.Parameters.ContainsKey('StopReason')) 'Manual entry: public command exposes no guard override'
                }
                if ($case -cin 'CodexAdmission','CodexUnavailable') {
                    $parameters.CodexIssueNumber = if ($case -ceq 'CodexAdmission') { 2 } else { 3 }
                    $parameters.Remove('RunWorker')
                    $parameters.Remove('RequestStop')
                }
                $clock = [Diagnostics.Stopwatch]::StartNew()
                $result = & $cycleModule { param($p) Invoke-FableSequentialCycleCore @p } $parameters
                $expected = @{
                    ExpiredWindow = 'outside-window'; NoBudget = 'budget-exhausted'; Cancelled = 'cancelled'
                    ProjectTimeout = 'timeout'; PrepareTimeout = 'timeout'
                    CancelledAfterWrite = 'interrupted'; OneUnit = 'handoff-confirmed'; CodexAdmission = 'codex-admitted'; CodexUnavailable = 'authorized-candidate-unavailable'
                }
                $events = @(Get-Content -LiteralPath $result.trail | ForEach-Object { $_ | ConvertFrom-Json })
                Assert-Check ($result.outcome -ceq $expected[$case]) "Manual entry: $case gives $($expected[$case])"
                Assert-Check ((Invoke-FableDispatcherGuard -StateDirectory $state).execution.executionId -ceq $id.ToString('D')) "Manual entry: reserve ID preserved for $case"
                if ($case -cin 'ProjectTimeout','PrepareTimeout') {
                    $interrupted = @($events | Where-Object stage -CEQ 'adapter-interrupted')
                    Assert-Check ($interrupted.Count -eq 1 -and $interrupted[0].evidence.pipelineStopped -and
                        $clock.Elapsed.TotalSeconds -lt 10) "Manual entry: $case interrupts the adapter within a bounded interval"
                }
                $launches = @($events | Where-Object stage -CEQ 'launch-intent').Count
                Assert-Check ($launches -eq [int]($case -ceq 'OneUnit')) "Manual entry: expected launch count for $case"
                if ($case -ceq 'CodexAdmission') {
                    $reconcile = @{ StateDirectory = $state; ExecutionId = $id; TaskEvidence = 'Fixture only'; WorkerEvidence = 'Fixture only' }
                    foreach ($phase in 'admitted','intent') {
                        try { Invoke-FableDispatcherGuard @reconcile; throw 'Premature reconciliation succeeded.' }
                        catch { if ($_.Exception.Message -notmatch 'requires a recorded terminal observation') { throw } }
                        Assert-Check ((Invoke-FableDispatcherGuard -StateDirectory $state).execution.executionId -ceq $id.ToString('D')) "Codex reservation survives premature reconciliation in phase $phase"
                        if ($phase -ceq 'admitted') {
                            $null = Invoke-FableDispatcherGuard -StateDirectory $state -ExecutionId $id -CodexStage intent
                        }
                    }
                    try {
                        Invoke-FableDispatcherGuard -StateDirectory $state -ExecutionId $id -CodexStage no-dispatch -Observation 'Fixture only'
                        throw 'Ambiguous launch was cleared.'
                    } catch { if ($_.Exception.Message -notmatch 'Invalid Codex execution transition') { throw } }
                    $admitted = @($events | Where-Object stage -CEQ 'codex-admitted')
                    Assert-Check ($admitted.Count -eq 1 -and $admitted[0].executionId -ceq $id.ToString('D') -and
                        $admitted[0].issue -eq 2 -and $admitted[0].evidence.unit -ceq '#2/attempt-1' -and
                        $projectState.writes -eq 4 -and $projectState.reads -eq 4 -and
                        $projectState.fields.Status -ceq 'In Progress' -and $projectState.workerCalls -eq 0) 'Codex returns the confirmed reservation before dispatch'
                    $parameters.ExecutionId = [guid]::NewGuid()
                    try { & $cycleModule { param($p) Invoke-FableSequentialCycleCore @p } $parameters; throw 'A second admission succeeded.' }
                    catch { if ($_.Exception.Message -notmatch 'requires reconciliation') { throw } }
                    $null = Invoke-FableDispatcherGuard -StateDirectory $state -ExecutionId $id -CodexStage started -AgentInstance 'fixture-instance'
                    try { Invoke-FableDispatcherGuard @reconcile; throw 'Active instance was reconciled.' }
                    catch { if ($_.Exception.Message -notmatch 'requires a recorded terminal observation') { throw } }
                    try {
                        Invoke-FableDispatcherGuard -StateDirectory $state -ExecutionId $id -CodexStage completed -AgentInstance 'wrong-instance' -Observation 'Fixture only'
                        throw 'A different instance was accepted.'
                    } catch { if ($_.Exception.Message -notmatch 'Invalid Codex execution transition') { throw } }
                    try { & $cycleModule { param($p) Invoke-FableSequentialCycleCore @p } $parameters; throw 'Active instance allowed a second admission.' }
                    catch { if ($_.Exception.Message -notmatch 'requires reconciliation') { throw } }
                    $null = Invoke-FableDispatcherGuard -StateDirectory $state -ExecutionId $id -CodexStage completed -AgentInstance 'fixture-instance' -Observation 'Fixture confirmed termination and effects.'
                    try { & $cycleModule { param($p) Invoke-FableSequentialCycleCore @p } $parameters; throw 'Unreconciled completion allowed a second admission.' }
                    catch { if ($_.Exception.Message -notmatch 'requires reconciliation') { throw } }
                    $null = Invoke-FableDispatcherGuard @reconcile
                    Assert-Check ((Invoke-FableDispatcherGuard -StateDirectory $state).status -ceq 'available') 'Only the matched terminal Codex observation permits reconciliation'
                    Assert-Check ($projectState.writes -eq 4 -and
                        ![IO.File]::Exists((Join-Path $state "cycle-$($parameters.ExecutionId).jsonl"))) 'Codex reservation excludes another admission after return'
                }
                if ($case -ceq 'CodexUnavailable') {
                    Assert-Check ($projectState.writes -eq 0 -and $projectState.workerCalls -eq 0) 'An unavailable authorized issue never admits a different card'
                    $null = Invoke-FableDispatcherGuard -StateDirectory $state -ExecutionId $id -CodexStage no-dispatch -Observation 'Fixture confirmed no launch or Project mutation.'
                    $null = Invoke-FableDispatcherGuard -StateDirectory $state -ExecutionId $id -TaskEvidence 'Fixture confirmed zero writes.' -WorkerEvidence 'Fixture confirmed zero launches.'
                    Assert-Check ((Invoke-FableDispatcherGuard -StateDirectory $state).status -ceq 'available') 'Codex empty admission can be reconciled with no dispatch evidence'
                }
                if ($case -ceq 'CancelledAfterWrite') {
                    $readbacks = @($events | Where-Object stage -CEQ 'read-back')
                    Assert-Check ($projectState.writes -eq 1 -and $projectState.reads -eq 1 -and
                        $readbacks.Count -eq 1 -and $readbacks[0].evidence.updateError -ceq 'cancelled' -and
                        !$readbacks[0].evidence.updateAcknowledged -and $readbacks[0].evidence.matched) 'Manual entry: cancelled update with observed effects is read back and remains pending'
                }
                if ($case -ceq 'OneUnit') {
                    Assert-Check ($projectState.workerCalls -eq 1 -and $projectState.writes -eq 5 -and
                        $projectState.reads -eq 5 -and $projectState.fields.Status -ceq 'In Review') 'Manual entry: one worker with five confirmed writes'
                    $parameters.ExecutionId = [guid]::NewGuid()
                    try { & $cycleModule { param($p) Invoke-FableSequentialCycleCore @p } $parameters; throw 'A second work unit was admitted.' }
                    catch { if ($_.Exception.Message -notmatch 'requires reconciliation') { throw } }
                    Assert-Check ($projectState.workerCalls -eq 1 -and $projectState.writes -eq 5 -and
                        ![IO.File]::Exists((Join-Path $state "cycle-$($parameters.ExecutionId).jsonl"))) 'Manual entry: other ID cannot start an overlapping work unit'
                }
            } finally {
                if ($case -cin 'CancelledAfterWrite','OneUnit','CodexAdmission','CodexUnavailable') { [AppDomain]::CurrentDomain.SetData($fixtureKey, $null) }
                $cancellation.Dispose()
                foreach ($file in [IO.Directory]::GetFiles($state)) { [IO.File]::Delete($file) }
                [IO.Directory]::Delete($state)
            }
        }
    }
    if (!$LoopStop) { return }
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
            $result = & $cycleModule { param($p) Invoke-FableSequentialCycleCore @p } $parameters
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
                try { & $cycleModule { param($p) Invoke-FableSequentialCycleCore @p } $parameters; throw 'A new attempt entered despite uncertain termination.' }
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
                try { & $cycleModule { param($p) Invoke-FableSequentialCycleCore @p } $parameters; throw 'Replay was admitted.' }
                catch { if ($_.Exception.Message -notmatch 'requires reconciliation') {throw} }
                Invoke-FableDispatcherGuard -StateDirectory $state -ExecutionId $id -TaskEvidence 'Fixture handoff confirmed' -WorkerEvidence 'Synthetic worker complete' | Out-Null
                try { & $cycleModule { param($p) Invoke-FableSequentialCycleCore @p } $parameters; throw 'Reconciled replay was admitted.' }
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
