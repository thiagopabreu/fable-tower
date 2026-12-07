#requires -Version 5.1
# Invoked only within the GitHub suite after its in-memory transport is installed.
$guard = Import-Module (Join-Path $PSScriptRoot '../../orchestration/FableDispatcherGuard.psm1') -PassThru
try {
    foreach ($case in 'Success','NoCandidate','Occupied','Diverged','LateDivergence','DependencyChanged','PendingGuard','ReviewFilled',
        'ReviewFullAtAdmission','ThreeTasks','Refill','NoRefill','BlockedQueue','AttemptsExhausted') {
        & $module {
            param($Case, $Body)
            $fields = @{Status='Ready'; Agent='Developer'; Priority='P0'; Department='Engineering'; Complexity='S'; Risk='Low'; Autonomy='Autonomous'}
            if ($Case -cin @('NoCandidate','Refill','NoRefill')) { $fields.Status = 'Backlog' }
            $script:Fixture.issues.Clear()
            $script:Fixture.items.Clear()
            [void](Add-FixtureIssue 1 $Body @{Status='Done'} -Closed)
            $candidate = $Body -replace '(?m)(## Depend.ncias\r?\n\r?\n)Nenhuma', '${1}- #1'
            [void](Add-FixtureIssue 2 $candidate $fields)
            if ($Case -ceq 'Occupied') { [void](Add-FixtureIssue 3 $Body @{Status='In Progress'}) }
            if ($Case -ceq 'ThreeTasks') {
                [void](Add-FixtureIssue 3 $Body $fields)
                [void](Add-FixtureIssue 4 $Body $fields)
            }
            if ($Case -ceq 'Refill') {
                foreach ($number in 3..6) { [void](Add-FixtureIssue $number $Body $fields) }
            }
            if ($Case -ceq 'BlockedQueue') {
                $script:Fixture.issues[1].state = 'OPEN'
                [void](Add-FixtureIssue 3 ($Body.Replace('Nenhum','Bloqueado')) $fields)
            }
            if ($Case -ceq 'AttemptsExhausted') {
                $fields.Attempts = 2
                [void](Add-FixtureIssue 2 $candidate $fields)
            }
        } $case $body

        $state = Join-Path ([IO.Path]::GetTempPath()) ('FableTower-loop-' + [guid]::NewGuid().ToString('N'))
        [void][IO.Directory]::CreateDirectory($state)
        $id = [guid]::NewGuid()
        $events = [Collections.Generic.List[string]]::new()
        $writesBefore = & $module { $script:Fixture.writeCalls }
        try {
            if ($case -ceq 'ReviewFullAtAdmission') {
                & $module {
                    param($Body,$Limit)
                    for ($index = 0; $index -lt $Limit; $index++) {
                        [void](Add-FixtureIssue (30 + $index) $Body @{Status='In Review'})
                    }
                } $body $policy.InReviewWipLimit
            }
            if ($case -ceq 'PendingGuard') {
                Invoke-FableDispatcherGuard -StateDirectory $state -Source Manual -ExecutionId ([guid]::NewGuid()) -Entry {}
                try {
                    Invoke-FableDispatcherGuard -StateDirectory $state -Source Scheduled -ExecutionId $id -Entry { $events.Add('launch') }
                    throw 'Pending guard unexpectedly admitted the entry.'
                } catch {
                    if ($_.Exception.Message -notmatch 'requires reconciliation') { throw }
                }
            } else {
                $source = if ($case -ceq 'Success') { 'Scheduled' } else { 'Manual' }
                $runOnce = {
                    $valid = Invoke-Fixture @{Operation='Validate'}
                    $eligible = Invoke-Fixture @{Operation='Eligible'}
                    $list = Invoke-Fixture @{Operation='List'}
                    if (!$valid.ok -or !$eligible.ok -or !$list.ok) { throw 'Fixture read failed.' }
                    $events.Add('selection')
                    if (@($list.data.items | Where-Object {$_.fields.Status -ceq 'In Progress'}).Count -or
                        @($list.data.items | Where-Object {$_.fields.Status -ceq 'In Review'}).Count -ge $policy.InReviewWipLimit) { return }
                    if ($case -cin @('Refill','NoRefill')) {
                        $snapshot = Invoke-Fixture @{Operation='List'}
                        Assert-Check ($snapshot.ok -and !@($snapshot.data.items | Where-Object {$_.fields.Status -ceq 'Ready'}).Count) 'Simulated PM: refill starts with Ready empty'
                        # An injected PM response supplies already-prepared candidates. This fixture does not implement triage.
                        $proposed = if ($case -ceq 'Refill') { @(2,3,4,5,6) } else { @() }
                        $limit = [Math]::Min($policy.ReadyCapacity, $policy.ReadyRefillBatchMax)
                        foreach ($number in ($proposed | Select-Object -First $limit)) {
                            $write = Invoke-Fixture @{Operation='Update';IssueNumber=$number;Fields=@{Status='Ready'};Apply=$true}
                            $read = Invoke-Fixture @{Operation='Get';IssueNumber=$number}
                            Assert-Check ($write.ok -and $read.ok -and $read.data.fields.Status -ceq 'Ready') 'Simulated PM: promotion confirmed'
                        }
                        $refilled = Invoke-Fixture @{Operation='List'}
                        $readyCount = @($refilled.data.items | Where-Object {$_.fields.Status -ceq 'Ready'}).Count
                        Assert-Check ($refilled.ok -and $readyCount -eq [Math]::Min(@($proposed).Count,$limit)) 'Simulated PM: Ready honors batch and capacity limits'
                    }
                    if ($case -cin @('Refill','NoRefill')) {
                        $eligible = Invoke-Fixture @{Operation='Eligible'}
                        if (!$eligible.ok) { throw 'Fixture selection after refill failed.' }
                    }
                    if (@($eligible.data.items).Count -eq 0) { return }
                    $candidate = $eligible.data.items[0]
                    $current = Invoke-Fixture @{Operation='Get';IssueNumber=$candidate.number}
                    if (!$current.ok -or $current.data.fields.Status -cne 'Ready' -or $current.data.fields.'Execution ID' -or $current.data.body -cne $candidate.body) { return }

                    # This ceiling is injected solely to exercise the boundary. Production policy is pending.
                    $attempts = [int]$current.data.fields.Attempts
                    if ($attempts -ge 2) { return }
                    $updates = [ordered]@{'Execution ID'=$id.ToString('D'); Attempts=($attempts + 1); 'Start Date'='2026-12-07'; Status='In Progress'}
                    $expected = @{}
                    foreach ($key in $candidate.fields.Keys) { $expected[$key] = $candidate.fields[$key] }
                    foreach ($field in $updates.Keys) {
                        $fields = @{}; $fields[$field] = $updates[$field]
                        $write = Invoke-Fixture @{Operation='Update';IssueNumber=$candidate.number;Fields=$fields;Apply=$true}
                        if ($case -ceq 'Diverged') { & $module { $script:Fixture.issues[2].state = 'CLOSED' } }
                        $read = Invoke-Fixture @{Operation='Get';IssueNumber=$candidate.number}
                        $expected[$field] = $updates[$field]
                        if (!$write.ok -or !$read.ok -or $read.data.state -cne 'OPEN' -or
                            $read.data.itemId -cne $candidate.itemId -or $read.data.body -cne $candidate.body -or
                            @($expected.Keys | Where-Object {$read.data.fields[$_] -cne $expected[$_]}).Count) { return }
                        $events.Add("read-back:$field")
                    }
                    if ($case -ceq 'DependencyChanged') { & $module { $script:Fixture.issues[1].stateReason = 'NOT_PLANNED' } }
                    $eligible = Invoke-Fixture @{Operation='Eligible'}
                    $list = Invoke-Fixture @{Operation='List'}
                    if ($case -ceq 'LateDivergence') { & $module { $script:Fixture.issues[2].state = 'CLOSED' } }
                    $current = Invoke-Fixture @{Operation='Get';IssueNumber=$candidate.number}
                    if (!$eligible.ok -or !$list.ok -or !$current.ok) { return }
                    $reasons = @(($eligible.data.excluded | Where-Object number -eq $candidate.number).reasons | Sort-Object)
                    $active = @($list.data.items | Where-Object {$_.fields.Status -ceq 'In Progress'})
                    if (($reasons -join ',') -cne 'execution_id_present,status_not_ready' -or
                        $current.data.state -cne 'OPEN' -or $current.data.itemId -cne $candidate.itemId -or
                        $current.data.body -cne $candidate.body -or
                        @($expected.Keys | Where-Object {$current.data.fields[$_] -cne $expected[$_]}).Count -or
                        $active.Count -ne 1 -or $active[0].number -ne $candidate.number) { return }

                    $events.Add('launch')
                    $events.Add("task:$($candidate.number)")
                    $events.Add('simulated-worker-quiescent')
                    if ($case -ceq 'ReviewFilled') {
                        & $module {
                            param($Body, $Limit)
                            for ($index = 0; $index -lt $Limit; $index++) {
                                [void](Add-FixtureIssue (30 + $index) $Body @{Status='In Review'})
                            }
                        } $body $policy.InReviewWipLimit
                    }
                    $list = Invoke-Fixture @{Operation='List'}
                    if (!$list.ok -or @($list.data.items | Where-Object {$_.fields.Status -ceq 'In Review'}).Count -ge $policy.InReviewWipLimit) { return }
                    $write = Invoke-Fixture @{Operation='Update';IssueNumber=$candidate.number;Fields=@{Status='In Review'};Apply=$true}
                    $read = Invoke-Fixture @{Operation='Get';IssueNumber=$candidate.number}
                    if (!$write.ok -or !$read.ok -or $read.data.state -cne 'OPEN' -or $read.data.fields.Status -cne 'In Review') { throw 'Handoff not confirmed.' }
                    $events.Add('read-back:In Review')
                }
                if ($case -ceq 'ThreeTasks') {
                    foreach ($number in 2..4) {
                        $id = [guid]::NewGuid()
                        Invoke-FableDispatcherGuard -StateDirectory $state -Source $source -ExecutionId $id -Entry $runOnce
                        $last = Invoke-Fixture @{Operation='Get';IssueNumber=$number}
                        Assert-Check ($last.ok -and $last.data.fields.Status -ceq 'In Review' -and (Invoke-FableDispatcherGuard -StateDirectory $state).status -ceq 'reconciliation-required') 'Sequential fixture: this task reaches review before reconciliation'
                        $receipt = Invoke-FableDispatcherGuard -StateDirectory $state -ExecutionId $id -TaskEvidence 'Confirmed handoff' -WorkerEvidence 'Simulated worker returned'
                        Assert-Check ($receipt.status -ceq 'reconciled') 'Sequential fixture: reconcile before next task'
                        if ($number -eq 2) {
                            $write = Invoke-Fixture @{Operation='Update';IssueNumber=2;Fields=@{Status='Awaiting Approval'};Apply=$true}
                            $read = Invoke-Fixture @{Operation='Get';IssueNumber=2}
                            Assert-Check ($write.ok -and $read.ok -and $read.data.fields.Status -ceq 'Awaiting Approval') 'Sequential fixture: approval stays pending'
                        }
                    }
                } else {
                    Invoke-FableDispatcherGuard -StateDirectory $state -Source $source -ExecutionId $id -Entry $runOnce
                }
            }
            $launches = @($events | Where-Object {$_ -ceq 'launch'}).Count
            if ($case -ceq 'ThreeTasks') {
                $waiting = Invoke-Fixture @{Operation='Get';IssueNumber=2}
                Assert-Check (($events.Where({$_ -like 'task:*'}) -join ',') -ceq 'task:2,task:3,task:4' -and
                    $launches -eq 3 -and $waiting.ok -and $waiting.data.fields.Status -ceq 'Awaiting Approval') 'Sequential fixture: three independent tasks, human approval undisturbed'
            } elseif ($case -cin @('Success','Refill')) {
                Assert-Check ($launches -eq 1 -and @($events | Where-Object {$_ -like 'read-back:*'}).Count -eq 5 -and $events.Contains('read-back:In Review')) 'Sequential loop: one simulated launch and five read-backs, ending in review'
                $receipt = Invoke-FableDispatcherGuard -StateDirectory $state -ExecutionId $id -TaskEvidence 'Fixture read-back confirmed In Review' -WorkerEvidence 'Simulated synchronous worker returned'
                Assert-Check ($receipt.status -ceq 'reconciled') 'Sequential loop: guard released only after confirmed handoff and simulated worker return'
            } elseif ($case -ceq 'ReviewFilled') {
                $current = Invoke-Fixture @{Operation='Get';IssueNumber=2}
                Assert-Check ($launches -eq 1 -and $current.ok -and $current.data.fields.Status -ceq 'In Progress' -and
                    !$events.Contains('read-back:In Review') -and
                    (Invoke-FableDispatcherGuard -StateDirectory $state).status -ceq 'reconciliation-required') 'Sequential loop: full review lane preserves In Progress and the guard'
            } else {
                Assert-Check ($launches -eq 0) "Sequential loop: no launch in $case"
                Assert-Check ((Invoke-FableDispatcherGuard -StateDirectory $state).status -ceq 'reconciliation-required') "Sequential loop: guard requires explicit reconciliation in $case"
                if ($case -cin @('NoCandidate','Occupied','PendingGuard','ReviewFullAtAdmission','NoRefill','BlockedQueue','AttemptsExhausted')) {
                    Assert-Check ((& $module {$script:Fixture.writeCalls}) -eq $writesBefore) "Sequential loop: zero simulated writes in $case"
                }
                if ($case -cin @('NoRefill','BlockedQueue')) {
                    Assert-Check (@($events | Where-Object {$_ -ceq 'selection'}).Count -eq 1) "Sequential loop: one selection pass before stopping in $case"
                }
            }
        } finally {
            foreach ($file in [IO.Directory]::GetFiles($state)) { [IO.File]::Delete($file) }
            [IO.Directory]::Delete($state)
        }
    }

    # Exercise the existing eligibility contract through the predecessor lifecycle.
    & $module {
        param($Body)
        $script:Fixture.issues.Clear()
        $script:Fixture.items.Clear()
        $ready = @{Status='Ready'; Agent='Developer'; Priority='P0'; Department='Engineering'; Complexity='S'; Risk='Low'; Autonomy='Autonomous'}
        $dependent = $Body -replace '(?m)(## Depend.ncias\r?\n\r?\n)Nenhuma', '${1}- #1'
        [void](Add-FixtureIssue 2 $dependent $ready)
    } $body
    foreach ($phase in 'In Review','Awaiting Approval','DoneOpen','DoneUnmerged','Completed') {
        & $module {
            param($Body,$Phase)
            $status = if ($Phase -in 'In Review','Awaiting Approval') { $Phase } else { 'Done' }
            $predecessor = Add-FixtureIssue 1 $Body @{Status=$status} -Closed:($Phase -in 'DoneUnmerged','Completed')
            if ($Phase -in 'DoneUnmerged','Completed') {
                $merged = $Phase -ceq 'Completed'
                $prState = if ($merged) { 'MERGED' } else { 'OPEN' }
                $predecessor.closedByPullRequestsReferences = New-FixturePage @(@{number=30;state=$prState;merged=$merged})
            }
        } $body $phase
        $result = Invoke-Fixture @{Operation='Eligible'}
        Assert-Check ($result.ok -and ((2 -in $result.data.items.number) -eq ($phase -ceq 'Completed'))) "Dependency eligibility: $phase"
    }
} finally {
    Remove-Module $guard
}
