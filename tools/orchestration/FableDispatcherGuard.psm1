Set-StrictMode -Version Latest

function Assert-GuardDirectory {
    param([string]$Path)

    $directory = [IO.DirectoryInfo]::new($Path)
    $root = [IO.DriveInfo]::new($directory.Root.FullName)
    if ($root.DriveType -ne [IO.DriveType]::Fixed -or $root.DriveFormat -ne 'NTFS') {
        throw 'Dispatcher guard requires a local fixed NTFS volume.'
    }

    while ($null -ne $directory) {
        $attributes = [IO.File]::GetAttributes($directory.FullName)
        if ($attributes -band [IO.FileAttributes]::ReparsePoint) {
            throw "Dispatcher guard directory cannot traverse a reparse point: $($directory.FullName)"
        }
        if (-not ($attributes -band [IO.FileAttributes]::Directory)) {
            throw "Dispatcher guard directory must be provisioned: $($directory.FullName)"
        }
        $directory = $directory.Parent
    }
}

function Write-GuardRecord {
    param([string]$Path, [System.Collections.IDictionary]$Record)

    $stagingPath = "$Path.$([guid]::NewGuid().ToString('N')).tmp"
    $bytes = [Text.Encoding]::UTF8.GetBytes(($Record | ConvertTo-Json -Compress -Depth 4))
    try {
        $output = [IO.File]::Open($stagingPath, 'CreateNew', 'Write', 'None')
        try {
            $output.Write($bytes, 0, $bytes.Length)
            $output.Flush($true)
        } finally {
            $output.Dispose()
        }
        [IO.File]::Move($stagingPath, $Path)
    } finally {
        [IO.File]::Delete($stagingPath)
    }
}

function Test-GuardFile {
    param([string]$Path)

    try {
        $attributes = [IO.File]::GetAttributes($Path)
    } catch {
        if ($_.Exception.InnerException -is [IO.FileNotFoundException]) { return $false }
        throw
    }

    if ($attributes -band ([IO.FileAttributes]::Directory -bor [IO.FileAttributes]::ReparsePoint)) {
        throw "Dispatcher guard requires a regular file: $Path"
    }
    return $true
}

function Get-GuardRecord {
    param([string]$Path)

    if (-not (Test-GuardFile $Path)) { return }
    $record = [IO.File]::ReadAllText($Path) | ConvertFrom-Json -ErrorAction Stop
    $recordId = [guid]::Empty
    if ($null -eq $record -or
        $null -eq $record.PSObject.Properties['version'] -or
        $null -eq $record.PSObject.Properties['executionId'] -or
        $record.version -ne 1 -or
        -not [guid]::TryParseExact($record.executionId, 'D', [ref]$recordId) -or
        $recordId -eq [guid]::Empty) {
        throw "Invalid dispatcher guard record: $Path"
    }
    return $record
}

function Invoke-FableDispatcherGuard {
    [CmdletBinding(DefaultParameterSetName = 'Status')]
    param(
        [Parameter(Mandatory)]
        [string]$StateDirectory,
        [Parameter(Mandatory, ParameterSetName = 'Enter')]
        [ValidateSet('Manual', 'Scheduled')]
        [string]$Source,
        [Parameter(Mandatory, ParameterSetName = 'Enter')]
        [scriptblock]$Entry,
        [Parameter(Mandatory, ParameterSetName = 'Enter')]
        [Parameter(Mandatory, ParameterSetName = 'Reconcile')]
        [Parameter(Mandatory, ParameterSetName = 'CodexEvent')]
        [guid]$ExecutionId,
        [Parameter(ParameterSetName = 'Enter')]
        [switch]$CodexReservation,
        [Parameter(Mandatory, ParameterSetName = 'CodexEvent')]
        [ValidateSet('intent','started','completed','no-dispatch')]
        [string]$CodexStage,
        [Parameter(ParameterSetName = 'CodexEvent')]
        [string]$AgentInstance,
        [Parameter(ParameterSetName = 'CodexEvent')]
        [string]$Observation,
        [Parameter(Mandatory, ParameterSetName = 'Reconcile')]
        [ValidateNotNullOrEmpty()]
        [string]$TaskEvidence,
        [Parameter(Mandatory, ParameterSetName = 'Reconcile')]
        [ValidateNotNullOrEmpty()]
        [string]$WorkerEvidence
    )

    $ErrorActionPreference = 'Stop'
    if ($PSCmdlet.ParameterSetName -ne 'Status' -and $ExecutionId -eq [guid]::Empty) {
        throw 'Dispatcher guard requires a nonempty execution ID.'
    }
    Assert-GuardDirectory $StateDirectory
    $lockPath = Join-Path $StateDirectory 'dispatcher.lock'
    try {
        [void](Test-GuardFile $lockPath)
        $gate = [IO.File]::Open($lockPath, 'OpenOrCreate', 'ReadWrite', 'None')
    } catch {
        if ($_.Exception.InnerException -is [IO.IOException] -and
            ($_.Exception.InnerException.HResult -band 0xFFFF) -eq 32) {
            throw 'Dispatcher is active. No new entry or reconciliation was granted.'
        }
        throw
    }

    try {
        $activePath = Join-Path $StateDirectory 'active.json'
        $active = Get-GuardRecord $activePath
        if ($PSCmdlet.ParameterSetName -eq 'Status') {
            $status = if ($null -eq $active) { 'available' } else { 'reconciliation-required' }
            return [pscustomobject]@{ status = $status; execution = $active }
        }

        $id = $ExecutionId.ToString('D')
        $isCodex = $null -ne $active -and $active.PSObject.Properties['executor'] -and $active.executor -ceq 'Codex'
        if ($PSCmdlet.ParameterSetName -eq 'CodexEvent' -or
            ($PSCmdlet.ParameterSetName -eq 'Reconcile' -and $isCodex)) {
            if (!$isCodex -or $active.executionId -cne $id) { throw 'No matching Codex reservation.' }
            $trail = Join-Path $StateDirectory "cycle-$id.jsonl"
            $events = @(if (Test-GuardFile $trail) {
                [IO.File]::ReadAllLines($trail) | ForEach-Object { $_ | ConvertFrom-Json -ErrorAction Stop }
            })
            $last = $events | Where-Object { $_.stage -clike 'codex-*' } | Select-Object -Last 1
            $phase = if ($last) { $last.stage } else { '' }
            if ($PSCmdlet.ParameterSetName -eq 'Reconcile') {
                if ($phase -cnotin @('codex-completed','codex-no-dispatch') -or
                    $last.executionId -cne $id -or [string]::IsNullOrWhiteSpace($last.evidence.observation)) {
                    throw 'Codex reconciliation requires a recorded terminal observation.'
                }
            } else {
                $valid = switch ($CodexStage) {
                    'intent' { $phase -ceq 'codex-admitted' }
                    'started' { $phase -ceq 'codex-intent' -and ![string]::IsNullOrWhiteSpace($AgentInstance) }
                    'completed' {
                        $phase -ceq 'codex-started' -and $last.evidence.agentInstance -ceq $AgentInstance -and
                            ![string]::IsNullOrWhiteSpace($Observation)
                    }
                    'no-dispatch' {
                        $phase -cin @('','codex-admitted') -and ![string]::IsNullOrWhiteSpace($Observation)
                    }
                }
                if (!$valid) { throw 'Invalid Codex execution transition. Reservation remains active.' }
                $admitted = $events | Where-Object stage -CEQ 'codex-admitted' | Select-Object -First 1
                if ($CodexStage -ceq 'intent' -and
                    [datetimeoffset]::UtcNow -ge [datetimeoffset]::Parse($admitted.evidence.admissionEndsAt)) {
                    throw 'Codex admission window has ended.'
                }
                $event = [ordered]@{
                    utc = [datetime]::UtcNow.ToString('o'); executionId = $id
                    issue = $(if ($admitted) { $admitted.issue })
                    stage = "codex-$CodexStage"
                    evidence = @{
                        agentInstance = $AgentInstance; observation = $Observation
                        unit = $(if ($admitted) { $admitted.evidence.unit })
                        worktree = $active.workingDirectory
                    }
                }
                $bytes = [Text.Encoding]::UTF8.GetBytes(($event | ConvertTo-Json -Compress -Depth 5) + [Environment]::NewLine)
                $stream = [IO.File]::Open($trail, 'Append', 'Write', 'Read')
                try { $stream.Write($bytes, 0, $bytes.Length); $stream.Flush($true) }
                finally { $stream.Dispose() }
                return [pscustomobject]$event
            }
        }
        if ($PSCmdlet.ParameterSetName -eq 'Reconcile') {
            if ([string]::IsNullOrWhiteSpace($TaskEvidence) -or [string]::IsNullOrWhiteSpace($WorkerEvidence)) {
                throw 'Reconciliation requires evidence for the preceding task and worker.'
            }
            if ($null -eq $active -or $active.executionId -cne $id) {
                throw 'Reconciliation must identify the unresolved execution.'
            }
            $receiptPath = Join-Path $StateDirectory "reconciled-$id.json"
            $receipt = Get-GuardRecord $receiptPath
            if ($null -eq $receipt) {
                Write-GuardRecord $receiptPath ([ordered]@{
                    version = 1
                    executionId = $id
                    admission = $active
                    reconciledAt = [datetime]::UtcNow.ToString('o')
                    taskEvidence = $TaskEvidence
                    workerEvidence = $WorkerEvidence
                })
            } elseif ($receipt.executionId -cne $id -or
                $receipt.taskEvidence -cne $TaskEvidence -or $receipt.workerEvidence -cne $WorkerEvidence) {
                throw 'A different reconciliation receipt already exists for this execution.'
            }
            [IO.File]::Delete($activePath)
            return [pscustomobject]@{ status = 'reconciled'; executionId = $id; receiptPath = $receiptPath }
        }

        if ($null -ne $active) {
            throw "Execution $($active.executionId) requires reconciliation before a new dispatcher can enter."
        }
        if ($null -ne (Get-GuardRecord (Join-Path $StateDirectory "reconciled-$id.json"))) {
            throw 'The execution ID has already been reconciled. A new entry requires a new execution ID.'
        }
        Write-GuardRecord $activePath ([ordered]@{
            version = 1
            executionId = $id
            source = $Source
            executor = $(if ($CodexReservation) { 'Codex' } else { 'Orca' })
            recordedAt = [datetime]::UtcNow.ToString('o')
            processId = $PID
            workingDirectory = (Get-Location).ProviderPath
        })
        & $Entry
    } finally {
        $gate.Dispose()
    }
}

Export-ModuleMember -Function Invoke-FableDispatcherGuard
