#requires -Version 5.1
param([switch]$SequentialLoop, [switch]$LoopStop, [switch]$ManualEntry)

$ErrorActionPreference = 'Stop'
$modulePath = Join-Path (Split-Path $PSScriptRoot -Parent) 'FableProject.psm1'
$module = Import-Module $modulePath -PassThru -Force
$fixtureParent = & $module {
    Join-Path $script:WorktreeRoot (".agent-validation/github-projects-test-" + [Guid]::NewGuid().ToString('D'))
}
$fixtureReceipts = Join-Path $fixtureParent 'receipts'
$fixtureParentCreated = $false

& $module {
    param($FixtureReceipts)
    $script:ReceiptRoot = $FixtureReceipts
    $script:Fixture = @{
        fields = @{}; issues = @{}; items = @{}; calls = [Collections.Generic.List[string]]::new()
        fail = ''; nextIssue = 100; projectPageSize = 3; writeCalls = 0; version = 'gh version fixture'
    }
    foreach ($name in $script:Config.Fields.Keys) {
        $definition = $script:Config.Fields[$name]
        $script:Fixture.fields[$name] = @{
            id = "field_$name"; name = $name; dataType = $definition.Type
            options = @($definition.Options | Where-Object { $_ } | ForEach-Object { @{ id = "opt_$_"; name = $_ } })
        }
    }
    foreach ($name in $script:Config.NativeFields.Keys) {
        $script:Fixture.fields[$name] = @{ id = "field_$name"; name = $name; dataType = $script:Config.NativeFields[$name] }
    }

    function script:New-FixturePage($Nodes, $Next = $null) {
        return @{ nodes = @($Nodes); totalCount = @($Nodes).Count; pageInfo = @{ hasNextPage = $null -ne $Next; endCursor = $Next } }
    }

    function script:Add-FixtureIssue([int]$Number, [string]$Body, $Fields, [switch]$Closed, [switch]$Unattached, [switch]$Archived) {
        $repo = @{ nameWithOwner = $script:RepositoryName }
        $issue = @{
            id = "issue_$Number"; number = $Number; url = "https://github.com/$script:RepositoryName/issues/$Number"
            title = "Fixture $Number"; body = $Body; repository = $repo; state = 'OPEN'; stateReason = $null
            blockedBy = New-FixturePage @(); labels = New-FixturePage @()
            closedByPullRequestsReferences = New-FixturePage @(); parent = $null; milestone = $null
        }
        if ($Closed) { $issue.state = 'CLOSED'; $issue.stateReason = 'COMPLETED' }
        $script:Fixture.issues[$Number] = $issue
        if (-not $Unattached) {
            $values = @(foreach ($name in $Fields.Keys) {
                $value = $Fields[$name]
                $entry = @{ field = @{name = $name} }
                $key = @{ SINGLE_SELECT = 'name'; NUMBER = 'number'; TEXT = 'text'; DATE = 'date' }[$script:Config.Fields[$name].Type]
                $entry[$key] = $value
                $entry
            })
            $script:Fixture.items[$Number] = @{
                id = "item_$Number"; content = $issue; isArchived = [bool]$Archived
                project = @{ id = $script:Config.ProjectId }; fieldValues = New-FixturePage $values
            }
        }
        return $issue
    }

    function script:Invoke-GhCommand([string[]]$Arguments, [string]$Stage, $Payload = $null) {
        if ($Arguments[0] -eq '--version') { return $script:Fixture.version }
        if ($Arguments[0] -eq 'auth') {
            if ($script:Fixture.fail -eq 'auth') { Stop-ProjectOperation 'gh_failed' 'Fixture authentication failed.' @{ exitCode = 1 } }
            return ''
        }
        $query = $Payload.query
        $vars = $Payload.variables
        if ($query -notmatch '^(query|mutation) ([A-Za-z]+)') { throw "Unexpected fixture query: $query" }
        $kind, $op = $Matches[1], $Matches[2]
        $script:Fixture.calls.Add($op)
        if ($kind -eq 'mutation') { $script:Fixture.writeCalls++ }
        if ($script:Fixture.fail -eq $op) {
            $script:Fixture.fail = ''
            Stop-ProjectOperation 'gh_failed' "Fixture failure during $Stage." @{ exitCode = 1; stage = $Stage }
        }
        $data = switch ($op) {
            'ProjectContext' {
                $id = $script:Config.ProjectId
                $fields = @($script:Fixture.fields.Values | Sort-Object { $_.name })
                $project = @{
                    id = $id; number = $script:Config.ProjectNumber; title = $script:Config.ProjectName
                    url = $script:Config.ProjectUrl; closed = $false; viewerCanUpdate = $true; fields = New-FixturePage $fields
                }
                if ($script:Fixture.fail -eq 'target') { $project.id = 'other_project' }
                @{
                    repository = @{
                        id = 'repository'; nameWithOwner = $script:RepositoryName; hasIssuesEnabled = $true
                        isArchived = $false; viewerPermission = 'ADMIN'; projectV2 = @{ id = $id }
                    }
                    user = @{ login = $script:Config.Owner; projectV2 = $project }
                }
            }
            'ProjectTasks' {
                if ($script:Fixture.fail -eq 'cursor_cycle') {
                    $next = if ($vars.cursor -ceq 'a') { 'b' } else { 'a' }
                    return (@{ data = @{ node = @{ items = New-FixturePage @() $next } } } |
                        ConvertTo-Json -Depth 25 -Compress)
                }
                $items = @($script:Fixture.items.Values | Where-Object {
                    -not $_.isArchived -or $query -cmatch 'archivedStates:\[ARCHIVED,NOT_ARCHIVED\]'
                } | Sort-Object { $_.content.number })
                $offset = [int]$vars.cursor
                $size = $script:Fixture.projectPageSize
                $next = if ($offset + $size -lt $items.Count) { [string]($offset + $size) }
                @{ node = @{ items = New-FixturePage @($items | Select-Object -Skip $offset -First $size) $next } }
            }
            'IssueItem' {
                $issue = $script:Fixture.issues[$vars.issue]
                if ($issue) {
                    $issue = $issue.Clone()
                    $issue.projectItems = New-FixturePage @($script:Fixture.items[$vars.issue] | Where-Object { $_ })
                }
                @{ repository = @{ issue = $issue } }
            }
            'IssueRequests' {
                $issues = @($script:Fixture.issues.Values | Sort-Object { $_.number })
                $offset = [int]$vars.cursor
                $next = if ($offset + 3 -lt $issues.Count) { [string]($offset + 3) }
                @{ repository = @{ issues = New-FixturePage @($issues | Select-Object -Skip $offset -First 3) $next } }
            }
            'MoreNodes' {
                if ($query -notmatch 'labels\(first:50') { throw 'Unexpected nested pagination in fixture.' }
                @{ node = @{ labels = New-FixturePage @(@{ name = 'second-page' }) } }
            }
            'NativeOptions' {
                if ($vars.parent -ne 1 -or $vars.milestone -ne 2 -or $vars.label0 -cne 'planning') {
                    throw 'Native resolution used unexpected variables.'
                }
                @{ repository = @{ parent = @{id = 'issue_1'}; milestone = @{id = 'milestone_2'}; label0 = @{id = 'label_planning'} } }
            }
            'CreateTaskIssue' {
                $number = [int]$script:Fixture.nextIssue
                $script:Fixture.nextIssue++
                $input = $vars.input
                $issue = Add-FixtureIssue $number $input.body @{} -Unattached
                $issue.title = $input.title
                if ($input.parentIssueId) { $issue.parent = @{ number = 1 } }
                if ($input.milestoneId) { $issue.milestone = @{ number = 2 } }
                if ($input.labelIds) { $issue.labels = New-FixturePage @(@{name = 'planning'}) }
                if ($script:Fixture.fail -eq 'create_after_commit') {
                    $script:Fixture.fail = ''
                    Stop-ProjectOperation 'gh_failed' 'Fixture lost the response after creating the issue.'
                }
                @{ createIssue = @{ issue = $issue } }
            }
            'AttachIssue' {
                if ($vars.project -cne $script:Config.ProjectId) { throw 'Attachment escaped the fixture project.' }
                $number = [int]($vars.issue -replace '^issue_', '')
                if (-not $script:Fixture.items[$number]) {
                    $issue = $script:Fixture.issues[$number]
                    $script:Fixture.items[$number] = @{
                        id = "item_$number"; isArchived = $false; content = $issue
                        project = @{ id = $vars.project }; fieldValues = New-FixturePage @()
                    }
                }
                @{ addProjectV2ItemById = @{ item = $script:Fixture.items[$number] } }
            }
            { $_ -in @('UpdateTaskField','ClearTaskField') } {
                if ($vars.project -cne $script:Config.ProjectId) { throw 'The update escaped the fixture project.' }
                $item = $script:Fixture.items[[int]($vars.item -replace '^item_', '')]
                $name = $vars.field -replace '^field_', ''
                $nodes = @($item.fieldValues.nodes | Where-Object { $_.field.name -cne $name })
                if ($op -eq 'UpdateTaskField') {
                    if ($script:Fixture.fail -eq "field_$name") {
                        $script:Fixture.fail = ''
                        Stop-ProjectOperation 'gh_failed' "Fixture field error: $name"
                    }
                    $types = @{'singleSelectOptionId'='name'; text='text'; number='number'; date='date'}
                    $inputKey = @($vars.value.Keys)[0]
                    $value = $vars.value[$inputKey]
                    if ($inputKey -eq 'singleSelectOptionId') { $value = $value -replace '^opt_', '' }
                    $field = @{ field = @{ name = $name } }
                    $field[$types[$inputKey]] = $value
                    $nodes += $field
                    $item.fieldValues = New-FixturePage $nodes
                    @{ updateProjectV2ItemFieldValue = @{ projectV2Item = @{ id = $vars.item } } }
                } else {
                    $item.fieldValues = New-FixturePage $nodes
                    @{ clearProjectV2ItemFieldValue = @{ projectV2Item = @{ id = $vars.item } } }
                }
            }
            default { throw "Unexpected fixture operation: $op" }
        }
        return @{ data = $data } | ConvertTo-Json -Depth 30 -Compress
    }
} $fixtureReceipts

$script:checks = 0
function Assert-Check([bool]$Condition, [string]$Explanation) {
    if (-not $Condition) { throw "Failed: $Explanation" }
    $script:checks++
}
function Invoke-Fixture($Parameters) { Invoke-FableProjectOperation $Parameters }

try {
    $result = Invoke-Fixture @{ Operation = 'Validate' }
    Assert-Check ($result.ok -and $result.data.fields.Count -eq 15) 'Validate configured fields and simulated auth'
    $result = Invoke-Fixture @{ Operation = 'List' }
    Assert-Check ($result.ok -and $result.data.items.Count -eq 0) 'Empty project list'
    $result = Invoke-Fixture @{ Operation = 'Eligible' }
    Assert-Check ($result.ok -and $result.data.items.Count -eq 0 -and $result.data.excluded.Count -eq 0) 'Empty project eligibility'
    $result = Invoke-Fixture @{ Operation = 'Get'; IssueNumber = 999 }
    Assert-Check (-not $result.ok -and $result.error.code -eq 'task_not_found') 'Unknown issue'
    $callsBefore = & $module { $script:Fixture.calls.Count }
    foreach ($invalid in @(
        @{ Operation = 'NotAnOperation' }
        @{ Operation = 'Get'; IssueNumber = 'abc' }
        @{ Operation = 'Update'; IssueNumber = 12; Fields = @{ Priority = 'P9' } }
        @{ Operation = 'Update'; IssueNumber = 12; Fields = @{ Attempts = -1 } }
        @{ Operation = 'Update'; IssueNumber = 12; Fields = @{ 'Start Date' = '2026-02-31' } }
        @{ Operation = 'Update'; IssueNumber = 12; FieldsJson = '[]' }
        @{ Operation = 'Update'; IssueNumber = 12; Fields = @{ Milestone = 'incorrect' } }
        @{ Operation = 'Update'; IssueNumber = 12; Apply = $true; DryRun = $true }
    )) {
        Assert-Check (-not (Invoke-Fixture $invalid).ok) "Reject invalid input $($invalid | ConvertTo-Json -Compress)"
    }
    Assert-Check ((& $module { $script:Fixture.calls.Count }) -eq $callsBefore) 'Invalid input issues no queries'
    & $module { $script:Fixture.fail = 'auth' }
    $result = Invoke-Fixture @{ Operation = 'Validate' }
    Assert-Check (-not $result.ok -and $result.error.details.exitCode -eq 1) 'Explicit CLI exit failure'
    & $module { $script:Fixture.fail = 'target' }
    $result = Invoke-Fixture @{ Operation = 'List' }
    Assert-Check (-not $result.ok -and $result.error.code -eq 'target_mismatch') 'Reject unauthorized project ID'

    $body = @'
## Objetivo

Consultar o estado das tarefas.

## Contexto

O projeto registra as tarefas em Issues.

## Escopo

Implementar uma consulta de leitura para o projeto.

## Fora de escopo

Nenhum

## Entregáveis

Comando de consulta documentado.

## Critérios de aceitação

- [ ] A resposta contém uma lista JSON.

## Dependências

Nenhuma

## Estratégia de validação

Executar a consulta no projeto vazio e conferir o JSON.

## Restrições

Usar somente operações autorizadas de leitura.

## Bloqueios

Nenhum

## Aprovação humana

Nenhuma
'@
    $contractPath = & $module { Join-Path $script:WorktreeRoot 'docs/project-management/task-contract.md' }
    $contractSource = Get-Content -LiteralPath $contractPath -Encoding UTF8 -Raw
    $template = [regex]::Match($contractSource, '(?ms)^```markdown\r?\n(.*?)^```[ \t]*\r?$')
    Assert-Check $template.Success 'Locate the task template in the project contract'
    & $module {
        param($Body, $TemplateBody)
        $script:Fixture.fail = ''
        $open = @{
            Status='Ready'; Autonomy='Autonomous'; Agent='Developer'; Priority='P1'
            Department='Engineering'; Complexity='S'; Risk='Low'
        }
        $done = @{ Status='Done' }
        [void](Add-FixtureIssue 1 $Body $done -Closed -Archived)
        $deps = $Body -replace '(?m)(## Dependências\r?\n\r?\n)Nenhuma', '${1}- #1'
        $ready = Add-FixtureIssue 2 $deps $open
        $ready.labels = New-FixturePage @(@{ name='first-page' }) 'labels-cursor'
        $ready.blockedBy = New-FixturePage @($script:Fixture.issues[1])
        $ready.milestone = @{ number=2; title='Fixture milestone' }
        $ready.parent = @{ number=1; title='Fixture parent' }
        $ready.closedByPullRequestsReferences = New-FixturePage @(@{ number=10; state='MERGED'; merged=$true })
        [void](Add-FixtureIssue 3 ($Body.Replace('Nenhum','Bloqueado')) $open)
        $reserved = $open.Clone(); $reserved['Execution ID'] = 'exec-003'
        [void](Add-FixtureIssue 4 $Body $reserved)
        [void](Add-FixtureIssue 5 ($deps.Replace('#1','#777')) $open)
        [void](Add-FixtureIssue 6 ($Body -replace '## Dependências','## Outro') $open)
        [void](Add-FixtureIssue 7 $Body $open -Archived)
        $urgent = $open.Clone(); $urgent.Priority = 'P0'
        [void](Add-FixtureIssue 8 $Body $urgent)
        $openBlocker = Add-FixtureIssue 9 $Body @{Status='Backlog'}
        $nativeBlocked = Add-FixtureIssue 10 $Body $open
        $nativeBlocked.blockedBy = New-FixturePage @($openBlocker)
        $cancelled = Add-FixtureIssue 11 $Body $done -Closed
        $cancelled.stateReason = 'NOT_PLANNED'
        [void](Add-FixtureIssue 12 ($deps.Replace('#1','#11')) $open)
        $crossRepo = Add-FixtureIssue 13 $Body $open
        $crossRepo.blockedBy = New-FixturePage @(@{state='CLOSED';stateReason='COMPLETED';number=93;repository=@{nameWithOwner='elsewhere/project'}})
        [void](Add-FixtureIssue 14 ($Body -replace '(?s)^## Objetivo.*?(?=## Contexto)', '') $open)
        [void](Add-FixtureIssue 15 ($Body + "`n`n## Contexto`n`nContexto repetido.") $open)
        [void](Add-FixtureIssue 16 ($Body.Replace('Usar somente operações autorizadas de leitura.', '<!-- preencher -->')) $open)
        $noPriority = $open.Clone(); $noPriority.Remove('Priority')
        [void](Add-FixtureIssue 17 $Body $noPriority)
        $invalidDept = $open.Clone(); $invalidDept.Department = 'Unknown'
        [void](Add-FixtureIssue 18 $Body $invalidDept)
        $noSize = $open.Clone(); $noSize.Remove('Complexity')
        [void](Add-FixtureIssue 19 $Body $noSize)
        $invalidRisk = $open.Clone(); $invalidRisk.Risk = 'Unknown'
        [void](Add-FixtureIssue 20 $Body $invalidRisk)
        [void](Add-FixtureIssue 21 ($Body -replace '(?s)^## Objetivo.*?(?=## Critérios de aceitação)', '' -replace
            '(?s)## Estratégia de validação.*?(?=## Bloqueios)', '') $open)
        [void](Add-FixtureIssue 22 ($Body -replace '(?s)(## Aprovação humana\s*)Nenhuma', '${1}Aguardar Game Director') $open)
        [void](Add-FixtureIssue 23 ($Body.Replace('Usar somente operações autorizadas de leitura.', 'Nenhum')) $open)
        [void](Add-FixtureIssue 24 ($Body.Replace('A resposta contém uma lista JSON.', 'Condição verificável, com resultado esperado.')) $open)
        [void](Add-FixtureIssue 25 $TemplateBody $open)
        [void](Add-FixtureIssue 26 ($Body.Replace('## Dependências', " ## Dependências ##`n`n- #777`n`n## Dependências")) $open)
        [void](Add-FixtureIssue 27 ($Body.Replace('## Dependências', "   ## Dependências`n`n- #777`n`n## Dependências")) $open)
        [void](Add-FixtureIssue 28 ($Body.Replace('## Dependências', "## Dependências ###`n`n- #777`n`n## Dependências")) $open)
        $rendered = $Body.Replace('## Dependências', '   ## Dependências ##').Replace('## Estratégia de validação', '  ## Estratégia de validação')
        $rendered = $rendered.Replace('## Aprovação humana', ' ## Aprovação humana #').Replace('## Bloqueios', ' ## Bloqueios ###')
        [void](Add-FixtureIssue 29 $rendered $open)
        $mediumComplexity = $open.Clone(); $mediumComplexity.Complexity = 'M'
        [void](Add-FixtureIssue 30 $Body $mediumComplexity)
        $highRisk = $open.Clone(); $highRisk.Risk = 'High'
        [void](Add-FixtureIssue 31 $Body $highRisk)
        $unmerged = Add-FixtureIssue 32 $Body $done -Closed
        $unmerged.closedByPullRequestsReferences = New-FixturePage @(@{ number=32; state='CLOSED'; merged=$false })
        [void](Add-FixtureIssue 33 ($deps.Replace('#1','#32')) $open)
        $premature = Add-FixtureIssue 34 $Body $done -Closed
        $premature.closedByPullRequestsReferences = New-FixturePage @(@{ number=34; state='OPEN'; merged=$false })
        $nativeDepends = Add-FixtureIssue 35 $Body $open
        $nativeDepends.blockedBy = New-FixturePage @($premature)
        $merged = Add-FixtureIssue 36 $Body $done -Closed
        $merged.closedByPullRequestsReferences = New-FixturePage @(@{ number=36; state='MERGED'; merged=$true })
        [void](Add-FixtureIssue 37 ($deps.Replace('#1','#36')) $open)
        $missingReason = Add-FixtureIssue 38 $Body $done -Closed
        $missingReason.stateReason = $null
        [void](Add-FixtureIssue 39 ($deps.Replace('#1','#38')) $open)
        $sample = "~~~markdown`n## Dependências`n- #777`n<!-- literal`n~~~~`n`n"
        [void](Add-FixtureIssue 40 ($Body -replace '## Dependências', ($sample + '## Dependências')) $open)
    } $body $template.Groups[1].Value
    $result = Invoke-Fixture @{ Operation = 'List' }
    Assert-Check ($result.ok -and $result.data.count -eq 40 -and
        (@($result.data.items | Where-Object { $_.archived }).Count -eq 2)) 'Paginated project list includes archived items'
    $result = Invoke-Fixture @{ Operation = 'Get'; IssueNumber = 2 }
    Assert-Check ($result.ok -and $result.data.labels.Count -eq 2 -and $result.data.milestone.number -eq 2 -and
        $result.data.parentIssue.number -eq 1 -and $result.data.linkedPullRequests[0].merged) 'Task detail and native relations'
    $result = Invoke-Fixture @{ Operation = 'Eligible' }
    Assert-Check ($result.ok -and ($result.data.items.number -join ',') -eq '8,2,29,37,40') "Priority order and required eligibility checks (got $($result.data.items.number -join ','))"
    Assert-Check (($result.data.excluded | Where-Object number -eq 4).reasons -contains 'execution_id_present') 'Execution ID rejects selection'
    Assert-Check (($result.data.excluded | Where-Object number -eq 10).reasons -contains 'native_dependency_incomplete:9') 'Native open dependency rejects selection'
    Assert-Check (($result.data.excluded | Where-Object number -eq 12).reasons -contains 'dependency_incomplete_or_unknown:11') 'Cancelled dependency rejects selection'
    Assert-Check (($result.data.excluded | Where-Object number -eq 13).reasons -contains 'native_dependency_outside_scope') 'Unknown external dependency rejects selection'
    Assert-Check (($result.data.excluded | Where-Object number -eq 7).reasons -contains 'archived') 'Archived candidate is excluded'
    Assert-Check (($result.data.excluded | Where-Object number -eq 30).reasons -contains 'human_approval_required_by_policy') 'M complexity requires human approval before automatic selection'
    Assert-Check (($result.data.excluded | Where-Object number -eq 31).reasons -contains 'human_approval_required_by_policy') 'High risk requires human approval before automatic selection'
    Assert-Check (($result.data.excluded | Where-Object number -eq 33).reasons -contains 'dependency_integration_unconfirmed:32') 'Done dependency with a closed unmerged PR rejects selection'
    Assert-Check (($result.data.excluded | Where-Object number -eq 35).reasons -contains 'dependency_integration_unconfirmed:34') 'Done native dependency with an open PR rejects selection'
    Assert-Check (($result.data.excluded | Where-Object number -eq 39).reasons -contains 'dependency_incomplete_or_unknown:38') 'Done dependency with missing closure reason rejects selection'
    Assert-Check ($result.data.items.number -contains 37) 'A dependency with confirmed merge can satisfy selection'
    Assert-Check ($result.data.items.number -contains 40) 'Ignore literal comment markers and headings inside a code fence with a longer closing fence'
    Assert-Check ($result.data.items.number -contains 2) 'An archived Done dependency can satisfy selection'
    $exclusions = @{
        14 = 'objective_missing_or_invalid'; 15 = 'context_missing_or_invalid'; 16 = 'constraints_missing_or_invalid'
        17 = 'priority_missing_or_invalid'; 18 = 'department_missing_or_invalid'; 19 = 'complexity_missing_or_invalid'
        20 = 'risk_missing_or_invalid'; 21 = 'deliverables_missing_or_invalid'; 22 = 'human_approval_required_or_unknown'
        23 = 'constraints_missing_or_invalid'; 24 = 'acceptance_criteria_missing_or_invalid'; 25 = 'objective_missing_or_invalid'
        26 = 'dependencies_missing_or_invalid'; 27 = 'dependencies_missing_or_invalid'; 28 = 'dependencies_missing_or_invalid'
    }
    foreach ($number in $exclusions.Keys) {
        Assert-Check (($result.data.excluded | Where-Object number -eq $number).reasons -contains $exclusions[$number]) "Issue #$number fails the complete eligibility contract"
    }
    Assert-Check ($result.data.items.number -contains 29) 'Recognize and delimit indented headings with optional closing hashes'
    Assert-Check (($result.data.excluded | Where-Object number -eq 21).reasons.Count -eq 7) 'Partial four-section body cannot be selected'
    $templateReasons = ($result.data.excluded | Where-Object number -eq 25).reasons
    Assert-Check ($templateReasons.Count -eq 7 -and $templateReasons -contains 'acceptance_criteria_missing_or_invalid') 'An unchanged task template cannot be selected'

    & $module { $script:Fixture.fail = 'cursor_cycle' }
    $result = Invoke-Fixture @{ Operation = 'List' }
    Assert-Check (-not $result.ok -and $result.error.code -ceq 'invalid_response') 'Alternating pagination cursors are rejected'
    & $module { $script:Fixture.fail = '' }
    & $module { $script:Fixture.issues[36].closedByPullRequestsReferences.totalCount++ }
    $result = Invoke-Fixture @{ Operation = 'Eligible' }
    Assert-Check (-not $result.ok -and $result.error.code -ceq 'invalid_response') 'Incomplete closing PR visibility rejects eligibility evaluation'
    & $module { $script:Fixture.issues[36].closedByPullRequestsReferences.totalCount-- }

    [void](New-Item -ItemType Directory -Path $fixtureParent)
    $fixtureParentCreated = $true
    $file = Join-Path $fixtureParent 'issue.md'
    try {
        [IO.File]::WriteAllText($file, $body)
        $create = @{
            Operation='Create'; Title='Fixture mutation'; BodyFile=$file; RequestId=[Guid]::NewGuid().ToString('D')
            Labels=@('planning'); MilestoneNumber=2; ParentIssueNumber=1; Fields=@{ Status='Backlog'; Priority='P2' }
        }
        $callsBefore = & $module { $script:Fixture.calls.Count }
        $result = Invoke-Fixture @{ Operation='ValidateContract'; BodyFile=$file }
        Assert-Check ($result.ok -and $result.data.valid -and
            (& $module { $script:Fixture.calls.Count }) -eq $callsBefore) 'Local contract validation never queries GitHub'
        $headings = [regex]::Matches($template.Groups[1].Value, '(?m)^## .+?\r?$') | ForEach-Object { $_.Value.TrimEnd() }
        $templates = Get-ChildItem -LiteralPath (Join-Path (Split-Path $contractPath -Parent) '../../.github/ISSUE_TEMPLATE') -Filter '*.md'
        Assert-Check (@($templates).Count -eq 6) 'Six issue templates are available'
        foreach ($issueTemplate in $templates) {
            $source = Get-Content -LiteralPath $issueTemplate.FullName -Encoding UTF8 -Raw
            $actualHeadings = [regex]::Matches($source, '(?m)^## .+?\r?$') | ForEach-Object { $_.Value.TrimEnd() }
            Assert-Check (($actualHeadings -join '|') -ceq ($headings -join '|')) "$($issueTemplate.Name) follows the documented headings"
            $result = Invoke-Fixture @{ Operation='ValidateContract'; BodyFile=$issueTemplate.FullName }
            Assert-Check ($result.error.code -ceq 'invalid_task_contract' -and
                $result.error.details.reasons -contains 'acceptance_criteria_missing_or_invalid') "$($issueTemplate.Name) must be filled before use"
        }
        $invalidCreate = $create.Clone()
        $invalidCreate.Apply = $true
        [IO.File]::WriteAllText($file, $body.Replace('Consultar o estado das tarefas.', '<!-- preencher -->'))
        $result = Invoke-Fixture $invalidCreate
        Assert-Check ($result.error.code -ceq 'invalid_task_contract' -and
            $result.error.details.reasons -contains 'objective_missing_or_invalid' -and
            (& $module { $script:Fixture.writeCalls }) -eq 0 -and
            -not [IO.Directory]::Exists($fixtureReceipts)) 'Malformed Create neither mutates GitHub nor records a receipt'
        $blockedBody = $body -replace '(?m)(## Bloqueios\r?\n\r?\n)Nenhum', '${1}Aguardar permissão de leitura.' -replace
            '(?m)(## Aprovação humana\r?\n\r?\n)Nenhuma', '${1}Obter aprovação do Product Owner.'
        [IO.File]::WriteAllText($file, $blockedBody)
        $ready = $create.Clone()
        $ready.Fields = @{ Status='Ready'; Priority='P2'; Agent='Developer'; Department='Engineering'; Complexity='S'; Autonomy='Manual'; Risk='Low' }
        $result = Invoke-Fixture $create
        Assert-Check ($result.ok) 'Backlog Create allows a described blocker and an explicit human approval'
        $result = Invoke-Fixture $ready
        Assert-Check ($result.error.code -ceq 'task_status_contract_failed' -and
            $result.error.details.reasons -contains 'blocker_present_or_unknown') 'Ready Create rejects an active blocker'
        [IO.File]::WriteAllText($file, $body)
        $ready.Fields.Remove('Department')
        $result = Invoke-Fixture $ready
        Assert-Check ($result.error.code -ceq 'task_status_contract_failed' -and
            $result.error.details.reasons -contains 'department_missing_or_invalid') 'Ready Create rejects incomplete metadata'
        $ready.Fields.Department = 'Engineering'
        Assert-Check ((Invoke-Fixture $ready).ok) 'Ready Create permits prepared, manually coordinated work'
        $doneCreate = $create.Clone()
        $doneCreate.Fields = @{ Status='Done' }
        $result = Invoke-Fixture $doneCreate
        Assert-Check ($result.error.code -ceq 'task_status_contract_failed' -and
            $result.error.details.reasons -contains 'acceptance_criteria_incomplete') 'Done Create requires checked criteria'

        $result = Invoke-Fixture $create
        Assert-Check ($result.ok -and $result.dryRun -and $result.data.createIssue -and
            $result.data.changes[0].field -eq 'Priority' -and $result.data.changes[1].field -eq 'Status') 'Create defaults to a meaningful dry-run'
        $update = @{ Operation='Update'; IssueNumber=2; FieldsJson='{"Priority":"P0","Execution ID":null}'; DryRun=$true }
        $result = Invoke-Fixture $update
        Assert-Check ($result.ok -and $result.dryRun -and ($result.data.changes.action -join ',') -eq 'skip,set') 'Update dry-run classifies changed and unchanged fields'
        Assert-Check ((& $module { $script:Fixture.writeCalls }) -eq 0) 'Dry-runs never call mutations'
        Assert-Check (-not [IO.Directory]::Exists($fixtureReceipts)) 'Dry-runs never record local creation attempts'
        $create.Apply = $true
        & $module { $script:Fixture.fail = 'create_after_commit' }
        $result = Invoke-Fixture $create
        Assert-Check (-not $result.ok -and $result.error.code -eq 'creation_unconfirmed') 'Lost creation response reported'
        & $module { $script:Fixture.fail = 'AttachIssue' }
        $result = Invoke-Fixture $create
        Assert-Check (-not $result.ok -and $result.error.code -eq 'issue_attach_unconfirmed' -and $result.error.details.issueNumber -eq 100) 'Issue reused and incomplete attachment reported'
        $originalBody = & $module { $script:Fixture.issues[100].body }
        & $module { $script:Fixture.issues[100].body = $script:Fixture.issues[100].body.Replace('## Objetivo', '## Outro') }
        $writeCount = & $module { $script:Fixture.writeCalls }
        $result = Invoke-Fixture $create
        Assert-Check ($result.error.code -ceq 'invalid_task_contract' -and
            (& $module { $script:Fixture.writeCalls }) -eq $writeCount) 'Reconciliation validates an unattached issue as it exists on GitHub'
        & $module { param($OriginalBody) $script:Fixture.issues[100].body = $OriginalBody } $originalBody
        & $module { $script:Fixture.fail = 'field_Status' }
        $result = Invoke-Fixture $create
        Assert-Check (-not $result.ok -and $result.error.code -eq 'partial_field_update' -and
            ($result.error.details.fields.applied -join ',') -eq 'Priority') 'Partial field failure reports completed fields'
        $writeCount = & $module { $script:Fixture.writeCalls }
        $result = Invoke-Fixture $create
        Assert-Check ($result.ok -and -not $result.data.issueCreated -and -not $result.data.membershipAdded -and
            $result.data.currentFields.Priority -eq 'P2' -and $null -eq $result.data.currentFields.Status -and
            $result.data.changes.applied.Count -eq 0 -and (& $module { $script:Fixture.writeCalls }) -eq $writeCount) 'Create replay inspects existing item without changing fields'
        $result = Invoke-Fixture @{ Operation='Update'; IssueNumber=100; Fields=@{ Status='Backlog' }; Apply=$true }
        Assert-Check ($result.ok -and ($result.data.changes.applied -join ',') -eq 'Status') 'Explicit Update can repair missing metadata'
        Assert-Check ((& $module { @($script:Fixture.calls | Where-Object { $_ -eq 'CreateTaskIssue' }).Count }) -eq 1) 'Only one creation attempt for recovered request'
        $changed = $create.Clone(); $changed.Title = 'Changed title'
        Assert-Check ((Invoke-Fixture $changed).error.code -eq 'request_conflict') 'Prevent reusing a request key for a different title'
        $changedFields = $create.Clone(); $changedFields.Fields = @{ Status='Backlog'; Priority='P3' }
        Assert-Check ((Invoke-Fixture $changedFields).error.code -eq 'request_conflict') 'Prevent reusing a request key for different project fields'
        $unknown = $create.Clone(); $unknown.RequestId = [Guid]::NewGuid().ToString('D')
        & $module { $script:Fixture.fail = 'CreateTaskIssue' }
        Assert-Check ((Invoke-Fixture $unknown).error.code -eq 'creation_unconfirmed') 'Report unresolved issue creation'
        $expectedReceipt = Join-Path $fixtureReceipts "$($unknown.RequestId).attempted"
        $receiptTime = [IO.File]::GetLastWriteTimeUtc($expectedReceipt)
        $writeCount = & $module { $script:Fixture.writeCalls }
        $dryRetry = $unknown.Clone()
        [void]$dryRetry.Remove('Apply')
        $dryRetry.DryRun = $true
        $blockedDryRun = Invoke-Fixture $dryRetry
        Assert-Check (-not $blockedDryRun.ok -and $blockedDryRun.dryRun -and
            $blockedDryRun.error.code -eq 'creation_unconfirmed' -and $blockedDryRun.error.details.receipt -eq $expectedReceipt) 'Dry-run reports the unresolved receipt instead of planning creation'
        Assert-Check ((& $module { $script:Fixture.writeCalls }) -eq $writeCount -and
            [IO.File]::Exists($expectedReceipt) -and (Get-Item -LiteralPath $expectedReceipt).Length -eq 0 -and
            [IO.File]::GetLastWriteTimeUtc($expectedReceipt) -eq $receiptTime) 'Blocked dry-run leaves the empty receipt and GitHub untouched'
        $blockedRetry = Invoke-Fixture $unknown
        Assert-Check ($blockedRetry.error.code -eq 'creation_unconfirmed' -and
            $blockedRetry.error.details.receipt -eq $expectedReceipt -and
            [IO.File]::Exists($expectedReceipt) -and (Get-Item -LiteralPath $expectedReceipt).Length -eq 0) 'Empty local receipt blocks unresolved retry'
        Assert-Check ((& $module { @($script:Fixture.calls | Where-Object { $_ -eq 'CreateTaskIssue' }).Count }) -eq 2) 'Unresolved create was not repeated'
        $fresh = $create.Clone(); $fresh.RequestId = [Guid]::NewGuid().ToString('D')
        $result = Invoke-Fixture $fresh
        Assert-Check ($result.ok -and $result.data.issueCreated -and ($result.data.changes.applied -join ',') -eq 'Priority,Status') 'Initial Create applies requested fields'
        $newNumber = $result.data.issueNumber
        $result = Invoke-Fixture @{ Operation='Update'; IssueNumber=$newNumber; Fields=@{
            Status='Ready'; Agent='Developer'; Department='Engineering'; Complexity='S'; Autonomy='Autonomous'; Risk='Low'
        }; Apply=$true }
        Assert-Check ($result.ok -and ($result.data.changes.applied | Select-Object -Last 1) -ceq 'Status') 'Ready update validates the resulting fields and writes Status last'
        $writeCount = & $module { $script:Fixture.writeCalls }
        $fresh.Fields = [ordered]@{ Priority='P2'; Status='Backlog' }
        $result = Invoke-Fixture $fresh
        Assert-Check ($result.ok -and -not $result.data.issueCreated -and $result.data.currentFields.Status -eq 'Ready' -and
            (& $module { $script:Fixture.writeCalls }) -eq $writeCount) 'Create replay preserves newer Status and canonicalizes field order'
        $result = Invoke-Fixture @{Operation='Update';IssueNumber=4;Apply=$true;Fields=@{'Execution ID'=$null;Attempts=0;'Start Date'='2026-12-07'}}
        Assert-Check ($result.ok -and $result.data.changes.applied.Count -eq 3) 'Simulated clear, number and date updates'

        $writeCount = & $module { $script:Fixture.writeCalls }
        $result = Invoke-Fixture @{ Operation='Update'; IssueNumber=2; Fields=@{ Agent=$null }; Apply=$true }
        Assert-Check ($result.error.code -ceq 'task_status_contract_failed' -and
            $result.error.details.reasons -contains 'agent_missing_or_invalid') 'Do not remove required metadata while Ready'
        $result = Invoke-Fixture @{ Operation='Update'; IssueNumber=14; Fields=@{ Status='Ready' }; Apply=$true }
        Assert-Check ($result.error.code -ceq 'invalid_task_contract') 'Ready Update rejects a malformed legacy issue'
        $result = Invoke-Fixture @{ Operation='Update'; IssueNumber=2; Fields=@{ Status='Done' }; Apply=$true }
        Assert-Check ($result.error.code -ceq 'task_status_contract_failed' -and
            $result.error.details.reasons -contains 'acceptance_criteria_incomplete') 'Done Update rejects unchecked criteria even with a merged PR'
        & $module {
            $script:Fixture.issues[2].body = $script:Fixture.issues[2].body.Replace('- [ ]', '- [x]')
            $script:Fixture.issues[11].body = $script:Fixture.issues[2].body
            $script:Fixture.issues[34].body = $script:Fixture.issues[2].body
        }
        $result = Invoke-Fixture @{ Operation='Update'; IssueNumber=11; Fields=@{ Status='Done' }; Apply=$true }
        Assert-Check ($result.error.code -ceq 'task_status_contract_failed' -and
            $result.error.details.reasons -contains 'issue_not_closed_as_completed') 'An issue closed as not planned cannot be marked Done'
        $result = Invoke-Fixture @{ Operation='Update'; IssueNumber=34; Fields=@{ Status='Done' }; Apply=$true }
        Assert-Check ($result.error.code -ceq 'task_status_contract_failed' -and
            $result.error.details.reasons -contains 'integration_unconfirmed') 'An open closing PR prevents Done'
        Assert-Check ((& $module { $script:Fixture.writeCalls }) -eq $writeCount) 'Rejected transitions and metadata edits never mutate GitHub'
        $result = Invoke-Fixture @{ Operation='Update'; IssueNumber=2; Fields=@{ Status='Done' }; Apply=$true }
        Assert-Check ($result.ok -and $result.data.changes.applied -contains 'Status') 'Done Update accepts checked criteria and a confirmed merge'
        $result = Invoke-Fixture @{ Operation='Update'; IssueNumber=14; Fields=@{ Attempts=1 }; Apply=$true }
        Assert-Check ($result.ok) 'Unrelated metadata can still be tracked on legacy Ready issues'
        $result = Invoke-Fixture @{ Operation='Update'; IssueNumber=14; Fields=@{ Status='Cancelled' }; Apply=$true }
        Assert-Check ($result.ok) 'A malformed legacy issue can be cancelled'
    } finally { [IO.File]::Delete($file) }
    if ($SequentialLoop) {
        $policy = Import-PowerShellDataFile (Join-Path $PSScriptRoot '../../project-management/PlanningPolicy.psd1')
        . (Join-Path $PSScriptRoot 'Invoke-SequentialLoopFixture.ps1')
    }
    if ($LoopStop -or $ManualEntry) {
        . (Join-Path $PSScriptRoot 'Invoke-LoopStopFixture.ps1')
    }
} finally {
    if ($fixtureParentCreated) {
        if ([IO.Directory]::Exists($fixtureReceipts)) {
            foreach ($receipt in [IO.Directory]::GetFiles($fixtureReceipts, '*.attempted')) { [IO.File]::Delete($receipt) }
            [IO.Directory]::Delete($fixtureReceipts)
        }
        if (@([IO.Directory]::EnumerateFileSystemEntries($fixtureParent)).Count -eq 0) {
            [IO.Directory]::Delete($fixtureParent)
        }
    }
    Remove-Module $module
}
@{ status = 'PASS'; checks = $script:checks; remoteCalls = 0 } | ConvertTo-Json -Compress
