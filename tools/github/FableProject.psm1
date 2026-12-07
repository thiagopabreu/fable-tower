. (Join-Path $PSScriptRoot 'FableProjectApi.ps1')
$script:WorktreeRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$script:ReceiptRoot = Join-Path $script:WorktreeRoot ".agent-validation/github-projects/$($script:Config.ProjectId)"

function ConvertTo-IssueNumber($Value, [string] $Name) {
    $number = 0
    if ([string]$Value -notmatch '^[1-9][0-9]*$' -or -not [int]::TryParse([string]$Value, [ref]$number)) {
        Stop-ProjectOperation 'invalid_parameter' "$Name must be a positive integer."
    }
    return $number
}

function ConvertTo-RequestedFields($Parameters) {
    if ($Parameters.ContainsKey('Fields') -and $Parameters.ContainsKey('FieldsJson')) {
        Stop-ProjectOperation 'invalid_parameter' 'Specify Fields or FieldsJson.'
    }
    if ($Parameters.ContainsKey('FieldsJson')) {
        try { $parsed = ConvertFrom-Json -InputObject $Parameters.FieldsJson -ErrorAction Stop }
        catch { Stop-ProjectOperation 'invalid_parameter' 'FieldsJson must be a JSON object.' }
        if ($Parameters.FieldsJson.TrimStart() -notmatch '^\{' -or $parsed -isnot [pscustomobject]) {
            Stop-ProjectOperation 'invalid_parameter' 'FieldsJson must be a JSON object.'
        }
        $requested = @{}
        foreach ($entry in $parsed.PSObject.Properties) { $requested.Add($entry.Name, $entry.Value) }
    } elseif ($Parameters.ContainsKey('Fields')) {
        if ($Parameters.Fields -isnot [System.Collections.IDictionary]) {
            Stop-ProjectOperation 'invalid_parameter' 'Fields must be a dictionary such as a PowerShell hashtable.'
        }
        $requested = $Parameters.Fields
    } else {
        return @{}
    }
    $values = @{}
    foreach ($key in $requested.Keys) {
        if ($key -isnot [string] -or -not $script:Config.Fields.ContainsKey($key)) {
            Stop-ProjectOperation 'unknown_field' "Field '$key' is not a managed project field."
        }
        $name = $script:Config.Fields.Keys | Where-Object { $_ -ieq $key }
        if ($values.ContainsKey($name)) {
            Stop-ProjectOperation 'invalid_parameter' "Field '$name' was supplied more than once."
        }
        $definition = $script:Config.Fields[$name]
        $value = $requested[$key]
        if ($null -eq $value) {
            $values[$name] = $null
            continue
        }
        switch ($definition.Type) {
            'SINGLE_SELECT' {
                if ($value -isnot [string] -or $value -cnotin $definition.Options) {
                    Stop-ProjectOperation 'invalid_option' "Field '$name' requires one of: $($definition.Options -join ', ')."
                }
            }
            'NUMBER' {
                $attempts = 0
                if ([string]$value -notmatch '^(0|[1-9][0-9]*)$' -or
                    -not [int]::TryParse([string]$value, [ref]$attempts)) {
                    Stop-ProjectOperation 'invalid_parameter' 'Attempts must be a non-negative integer.'
                }
                $value = $attempts
            }
            'TEXT' {
                if ($value -isnot [string] -or [string]::IsNullOrWhiteSpace($value) -or
                    $value.Length -gt 1024 -or $value -match '[\p{Cc}]') {
                    Stop-ProjectOperation 'invalid_parameter' 'Execution ID requires a non-blank single line of at most 1024 characters or null.'
                }
            }
            'DATE' {
                $date = [datetime]::MinValue
                if ($value -isnot [string] -or -not [datetime]::TryParseExact(
                        $value, 'yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture,
                        [Globalization.DateTimeStyles]::None, [ref]$date)) {
                    Stop-ProjectOperation 'invalid_parameter' "Field '$name' must be a valid date in YYYY-MM-DD format."
                }
            }
        }
        $values[$name] = $value
    }
    return $values
}

function Get-FieldPlan($Values, $Context, $Current = $null) {
    # Publish a status change after the other project metadata.
    $names = @($Values.Keys | Where-Object { $_ -ne 'Status' } | Sort-Object)
    if ($Values.ContainsKey('Status')) { $names += 'Status' }
    foreach ($name in $names) {
        $field = $Context.fields[$name]
        $value = $Values[$name]
        $argument = switch ($field.dataType) {
            'SINGLE_SELECT' { @{ singleSelectOptionId = ($field.options | Where-Object { $_.name -ceq $value }).id } }
            'NUMBER' { @{ number = $value } }
            'TEXT' { @{ text = $value } }
            'DATE' { @{ date = $value } }
        }
        $action = 'set'
        if ($null -eq $value) { $action = 'clear' }
        if ($null -ne $Current -and $Current[$name] -ceq $value) { $action = 'skip' }
        [pscustomobject]@{ field = $name; fieldId = $field.id; value = $value; action = $action; argument = $argument }
    }
}

function Invoke-FieldPlan($Plan, [string] $ItemId, [int] $IssueNumber) {
    $applied = [Collections.Generic.List[string]]::new()
    $skipped = [Collections.Generic.List[string]]::new()
    foreach ($change in $Plan) {
        if ($change.action -eq 'skip') {
            $skipped.Add($change.field)
            continue
        }
        $vars = @{ project = $script:Config.ProjectId; item = $ItemId; field = $change.fieldId }
        $query = @'
mutation ClearTaskField($project:ID!,$item:ID!,$field:ID!) {
  clearProjectV2ItemFieldValue(input:{projectId:$project,itemId:$item,fieldId:$field}) { projectV2Item { id } }
}
'@
        if ($change.action -eq 'set') {
            $query = @'
mutation UpdateTaskField($project:ID!,$item:ID!,$field:ID!,$value:ProjectV2FieldValue!) {
  updateProjectV2ItemFieldValue(input:{projectId:$project,itemId:$item,fieldId:$field,value:$value}) { projectV2Item { id } }
}
'@
            $vars.value = $change.argument
        }
        try {
            $reply = Invoke-ProjectGraphQL $query $vars "project field '$($change.field)'"
            $changed = if ($change.action -eq 'clear') { $reply.clearProjectV2ItemFieldValue } else { $reply.updateProjectV2ItemFieldValue }
            if ($changed.projectV2Item.id -cne $ItemId) { throw 'GitHub did not identify the changed item.' }
        } catch {
            Stop-ProjectOperation 'partial_field_update' "Field '$($change.field)' was not confirmed. Read the issue again before retrying." @{
                issueNumber = $IssueNumber
                itemId = $ItemId
                applied = $applied.ToArray()
                unconfirmed = $change.field
                stage = $_.Exception.Data['details']
            }
        }
        $applied.Add($change.field)
    }
    return @{ applied = $applied.ToArray(); skipped = $skipped.ToArray() }
}

function Add-ProjectItem([string] $IssueId) {
    $query = @'
mutation AttachIssue($project:ID!,$issue:ID!) {
  addProjectV2ItemById(input:{projectId:$project,contentId:$issue}) { item { ...TaskItem } }
}
'@ + "`n" + $script:ItemFragment
    $item = (Invoke-ProjectGraphQL $query @{
        project = $script:Config.ProjectId; issue = $IssueId
    } 'attach issue to project').addProjectV2ItemById.item
    if (-not $item.id -or $null -eq $item.isArchived) {
        Stop-ProjectOperation 'invalid_response' 'GitHub did not identify the attached item.'
    }
    return $item
}

function Get-NewIssueOptions($Parameters) {
    $labels = [Collections.Generic.List[string]]::new()
    foreach ($label in $Parameters.Labels) {
        if ([string]::IsNullOrWhiteSpace($label) -or $label.Length -gt 50 -or $label -match '[\p{Cc}]') {
            Stop-ProjectOperation 'invalid_parameter' 'Each label must be a non-blank single line of at most 50 characters.'
        }
        if ($label -in $labels) { Stop-ProjectOperation 'invalid_parameter' 'Labels cannot contain duplicates.' }
        $labels.Add($label)
    }
    if ($labels.Count -gt 100) { Stop-ProjectOperation 'invalid_parameter' 'Supply at most 100 labels.' }
    $milestone = $null
    $parent = $null
    if ($Parameters.ContainsKey('MilestoneNumber')) {
        $milestone = ConvertTo-IssueNumber $Parameters.MilestoneNumber 'MilestoneNumber'
    }
    if ($Parameters.ContainsKey('ParentIssueNumber')) {
        $parent = ConvertTo-IssueNumber $Parameters.ParentIssueNumber 'ParentIssueNumber'
    }
    return [ordered]@{ labels = @($labels | Sort-Object); milestone = $milestone; parent = $parent }
}

function Resolve-NewIssueOptions($Options) {
    $definitions = @('$owner:String!', '$repo:String!')
    $selections = @()
    $vars = @{ owner = $script:Config.Owner; repo = $script:Config.Repository }
    if ($Options.milestone) {
        $definitions += '$milestone:Int!'
        $selections += 'milestone(number:$milestone){id}'
        $vars.milestone = $Options.milestone
    }
    if ($Options.parent) {
        $definitions += '$parent:Int!'
        $selections += 'parent:issue(number:$parent){id}'
        $vars.parent = $Options.parent
    }
    for ($i = 0; $i -lt $Options.labels.Count; $i++) {
        $name = "label$i"
        $definitions += '$' + $name + ':String!'
        $selections += $name + ':label(name:$' + $name + '){id}'
        $vars[$name] = $Options.labels[$i]
    }
    $resolved = @{}
    if ($selections.Count -eq 0) { return $resolved }
    $query = 'query NativeOptions(' + ($definitions -join ',') + '){repository(owner:$owner,name:$repo){' +
        ($selections -join ' ') + '}}'
    $repo = (Invoke-ProjectGraphQL $query $vars 'native issue options').repository
    if ($Options.milestone) {
        if (-not $repo.milestone.id) { Stop-ProjectOperation 'invalid_parameter' 'MilestoneNumber was not found in the repository.' }
        $resolved.milestoneId = $repo.milestone.id
    }
    if ($Options.parent) {
        if (-not $repo.parent.id) { Stop-ProjectOperation 'invalid_parameter' 'ParentIssueNumber was not found in the repository.' }
        $resolved.parentIssueId = $repo.parent.id
    }
    if ($Options.labels.Count) {
        $resolved.labelIds = @(for ($i = 0; $i -lt $Options.labels.Count; $i++) {
            $id = $repo."label$i".id
            if (-not $id) { Stop-ProjectOperation 'invalid_parameter' "Label '$($Options.labels[$i])' was not found in the repository." }
            $id
        })
    }
    return $resolved
}

function Find-IssueByRequest([string] $RequestId, [string] $Digest) {
    # Read the repository connection directly. GitHub search indexing may lag after creation.
    $query = @'
query IssueRequests($owner:String!,$repo:String!,$cursor:String) {
  repository(owner:$owner,name:$repo) {
    issues(first:100,after:$cursor,orderBy:{field:CREATED_AT,direction:DESC}) {
      pageInfo { hasNextPage endCursor }
      nodes { id number url body state }
    }
  }
}
'@
    $vars = @{ owner = $script:Config.Owner; repo = $script:Config.Repository; cursor = $null }
    $seenCursors = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $keyPattern = '(?m)^<!-- fable-tower-request:' + [regex]::Escape($RequestId) + ':([0-9a-f]{64}) -->\r?$'
    $found = $null
    do {
        $page = (Invoke-ProjectGraphQL $query $vars 'issue request lookup').repository.issues
        foreach ($issue in $page.nodes) {
            if ($issue.body -cmatch $keyPattern) {
                if ($found) { Stop-ProjectOperation 'request_conflict' 'More than one issue has this RequestId.' }
                if ($Matches[1] -cne $Digest) {
                    Stop-ProjectOperation 'request_conflict' 'RequestId already belongs to a different title, issue body, native metadata or project field plan.'
                }
                if (-not $issue.id -or $issue.url -cne "https://$($script:Config.Host)/$script:RepositoryName/issues/$($issue.number)") {
                    Stop-ProjectOperation 'invalid_response' 'GitHub returned an invalid issue for this RequestId.'
                }
                $found = $issue
            }
        }
        $vars.cursor = Get-NextCursor $page $seenCursors 'issue request lookup'
    } while ($vars.cursor)
    return $found
}

function Get-CreationReceiptPath([string] $RequestId) {
    $folder = [IO.DirectoryInfo]::new($script:ReceiptRoot)
    for ($directory = $folder; $null -ne $directory -and $directory.FullName -ne $script:WorktreeRoot;
         $directory = $directory.Parent) {
        if ($directory.Exists -and ($directory.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            Stop-ProjectOperation 'receipt_unavailable' 'The receipt directory cannot traverse a link or junction.'
        }
    }
    if ($null -eq $directory) { Stop-ProjectOperation 'receipt_unavailable' 'The receipt directory must stay within the worktree.' }
    return Join-Path $folder.FullName "$RequestId.attempted"
}

function Stop-UnresolvedCreation([string] $RequestId, [string] $Path) {
    Stop-ProjectOperation 'creation_unconfirmed' 'This RequestId has a previous local attempt and its issue could not be found. Reconcile the attempt manually before starting a new request.' @{
        requestId = $RequestId
        receipt = $Path
    }
}

function Write-CreationAttempt([string] $RequestId) {
    # A write-ahead receipt survives process failures and prevents repeats in this worktree.
    $path = Get-CreationReceiptPath $RequestId
    [void][IO.Directory]::CreateDirectory((Split-Path $path -Parent))
    try {
        $receipt = [IO.File]::Open($path, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
        $receipt.Dispose()
    } catch [IO.IOException] {
        if (-not [IO.File]::Exists($path)) { throw }
        Stop-UnresolvedCreation $RequestId $path
    }
}

function New-RepositoryIssue($Context, [string] $Title, [string] $Body, $NativeIds, [string] $RequestId) {
    $query = @'
mutation CreateTaskIssue($input:CreateIssueInput!) {
  createIssue(input:$input) { issue { id number url state } }
}
'@
    $inputValue = @{
        repositoryId = $Context.repository.id; title = $Title; body = $Body; clientMutationId = $RequestId
    }
    foreach ($key in $NativeIds.Keys) { $inputValue[$key] = $NativeIds[$key] }
    Write-CreationAttempt $RequestId
    try {
        $issue = (Invoke-ProjectGraphQL $query @{ input = $inputValue } 'create issue').createIssue.issue
        if (-not $issue.id -or $issue.url -cne "https://$($script:Config.Host)/$script:RepositoryName/issues/$($issue.number)") {
            throw 'GitHub did not identify the new issue.'
        }
        return $issue
    } catch {
        Stop-ProjectOperation 'creation_unconfirmed' 'GitHub did not confirm creation. Retry with the same RequestId to look for the issue. A local receipt prevents repeating an unresolved creation.' @{
            requestId = $RequestId
            stage = $_.Exception.Data['details']
        }
    }
}

function Get-ContractSection([string] $Body, [string] $Name) {
    $headingStart = '(?m)^ {0,3}'
    $pattern = $headingStart + '##[ \t]+' + [regex]::Escape($Name) + '(?:[ \t]+#+)?[ \t]*\r?$'
    $headers = [regex]::Matches($Body, $pattern)
    if ($headers.Count -ne 1) { return $null }
    $tail = $Body.Substring($headers[0].Index + $headers[0].Length)
    $nextHeading = $headingStart + '#{1,2}(?:[ \t]+|(?=\r?$))'
    return ($tail -split $nextHeading, 2)[0].Trim()
}

$script:TaskTemplatePlaceholders = @(
    'Resultado observavel que a tarefa deve produzir.'
    'Fatos, decisoes aprovadas e links necessarios para entender a necessidade.'
    'Trabalho autorizado e limites concretos desta tarefa.'
    'Arquivos, artefatos ou resultados que serao apresentados.'
    'Condicao verificavel, com resultado esperado.'
    'Verificacoes e evidencias necessarias para cada criterio.'
    'Permissoes, arquivos, integracoes e limites operacionais.'
)

function Test-ContractSectionContent([string] $Section, [string] $AllowedEmptyValue) {
    if ($AllowedEmptyValue -and $Section -ceq $AllowedEmptyValue) { return $true }
    foreach ($line in ($Section -split '\r?\n')) {
        $plain = $line.Trim() -replace '^(?:[-*+]|[0-9]+[.)])[ \t]+(?:\[[ xX]\][ \t]+)?', ''
        $plain = $plain.Trim(' ', '*', '_', '`')
        $templateText = $plain.Normalize([Text.NormalizationForm]::FormD) -replace '\p{Mn}', ''
        if ($templateText -in $script:TaskTemplatePlaceholders) { continue }
        if ($plain -notmatch '^[#>]' -and $plain -match '[\p{L}\p{N}]' -and
            $plain -notmatch '^(?:nenhum(?:a)?|n/?a|não se aplica|tbd|todo|a definir|preencher|<[^>]+>)[.!]?$') {
            return $true
        }
    }
    return $false
}

function Get-Eligibility($Task, $TasksByNumber) {
    $reasons = [Collections.Generic.List[string]]::new()
    if ($Task.state -cne 'OPEN') { $reasons.Add('issue_not_open') }
    if ($Task.archived -ne $false) { $reasons.Add('archived') }
    if ($Task.fields.Status -cne 'Ready') { $reasons.Add('status_not_ready') }
    if ($Task.fields.Autonomy -cne 'Autonomous') { $reasons.Add('not_autonomous') }
    foreach ($field in @('Priority', 'Agent', 'Department', 'Complexity', 'Risk')) {
        if ($Task.fields[$field] -cnotin $script:Config.Fields[$field].Options) {
            $reasons.Add("$($field.ToLowerInvariant())_missing_or_invalid")
        }
    }
    if ($Task.fields.Complexity -cin @('M', 'L', 'XL') -or $Task.fields.Risk -cin @('Medium', 'High')) {
        $reasons.Add('human_approval_required_by_policy')
    }
    if (-not [string]::IsNullOrEmpty($Task.fields['Execution ID'])) { $reasons.Add('execution_id_present') }

    # Match comments and code fences in source order so neither can consume the other.
    $ignoredMarkdown = '(?ms)<!--.*?(?:-->|\z)|^ {0,3}(?<fence>(?<marker>[`~])\k<marker>{2,})[^\r\n]*\r?\n.*?(?:^ {0,3}\k<fence>\k<marker>*[ \t]*\r?$|\z)'
    $body = [regex]::Replace($Task.body, $ignoredMarkdown, {
        param($match)
        $match.Value -replace '[^\r\n]', ''
    })
    $required = [ordered]@{
        'Objetivo' = 'objective'
        'Contexto' = 'context'
        'Escopo' = 'scope'
        'Fora de escopo' = 'out_of_scope'
        'Entregáveis' = 'deliverables'
        'Estratégia de validação' = 'validation_strategy'
        'Restrições' = 'constraints'
    }
    foreach ($heading in $required.Keys) {
        $content = Get-ContractSection $body $heading
        $allowedEmptyValue = if ($heading -ceq 'Fora de escopo') { 'Nenhum' }
        if (-not (Test-ContractSectionContent $content $allowedEmptyValue)) {
            $reasons.Add("$($required[$heading])_missing_or_invalid")
        }
    }

    $criteria = Get-ContractSection $body 'Critérios de aceitação'
    $criteriaLines = @($criteria -split '\r?\n' | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
    if ($criteriaLines.Count -eq 0 -or
        @($criteriaLines | Where-Object { $_ -cnotmatch '^[-] \[[ xX]\]\s+\S' -or
                -not (Test-ContractSectionContent ($_ -replace '^[-] \[[ xX]\]\s+', ''))
        }).Count -gt 0) {
        $reasons.Add('acceptance_criteria_missing_or_invalid')
    }
    if ((Get-ContractSection $body 'Bloqueios') -cne 'Nenhum') { $reasons.Add('blocker_present_or_unknown') }
    if ((Get-ContractSection $body 'Aprovação humana') -cne 'Nenhuma') { $reasons.Add('human_approval_required_or_unknown') }

    $dependencies = Get-ContractSection $body 'Dependências'
    $numbers = [Collections.Generic.HashSet[int]]::new()
    if ($dependencies -cne 'Nenhuma') {
        $dependencyLines = @($dependencies -split '\r?\n' | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
        if ($dependencyLines.Count -eq 0) { $reasons.Add('dependencies_missing_or_invalid') }
        foreach ($line in $dependencyLines) {
            $number = 0
            if ($line.Trim() -cnotmatch '^[-] #([1-9][0-9]*)$' -or -not [int]::TryParse($Matches[1], [ref]$number)) {
                if (-not $reasons.Contains('dependencies_missing_or_invalid')) { $reasons.Add('dependencies_missing_or_invalid') }
                continue
            }
            [void]$numbers.Add($number)
        }
    }
    foreach ($dependency in $Task.blockedBy) {
        if ($dependency.repository.nameWithOwner -cne $script:RepositoryName -or -not $dependency.number) {
            if (-not $reasons.Contains('native_dependency_outside_scope')) { $reasons.Add('native_dependency_outside_scope') }
            continue
        }
        if ($dependency.state -cne 'CLOSED' -or $dependency.stateReason -cne 'COMPLETED') {
            $reasons.Add("native_dependency_incomplete:$($dependency.number)")
        }
        [void]$numbers.Add([int]$dependency.number)
    }
    foreach ($number in ($numbers | Sort-Object)) {
        $dependency = $TasksByNumber[$number]
        if ($number -eq $Task.number -or -not $dependency -or $dependency.state -cne 'CLOSED' -or
            $dependency.stateReason -cne 'COMPLETED' -or $dependency.fields.Status -cne 'Done') {
            $reasons.Add("dependency_incomplete_or_unknown:$number")
            continue
        }
        $closingPullRequests = @($dependency.linkedPullRequests | Where-Object { $null -ne $_ })
        if ($closingPullRequests.Count -gt 0 -and -not ($closingPullRequests | Where-Object {
            $_.state -ceq 'MERGED' -and $_.merged -eq $true
        })) {
            $reasons.Add("dependency_integration_unconfirmed:$number")
        }
    }
    return ,$reasons.ToArray()
}

function Get-EligibleProjectTasks($Tasks) {
    $byNumber = @{}
    foreach ($task in $Tasks) {
        if ($byNumber.ContainsKey([int]$task.number)) {
            Stop-ProjectOperation 'invalid_response' 'The project changed or returned duplicate issues while it was read.'
        }
        $byNumber[[int]$task.number] = $task
    }
    $eligible = [Collections.Generic.List[object]]::new()
    $excluded = [Collections.Generic.List[object]]::new()
    foreach ($task in $Tasks) {
        $reasons = Get-Eligibility $task $byNumber
        if ($reasons.Count -eq 0) { $eligible.Add($task) }
        else { $excluded.Add(@{ number = $task.number; url = $task.url; reasons = $reasons }) }
    }
    $priorities = @{ P0 = 0; P1 = 1; P2 = 2; P3 = 3 }
    $issueNumber = @{ Expression = { [int]$_.number } }
    $sorted = @($eligible | Sort-Object @{ Expression = {
        if ($_.fields.Priority -and $priorities.ContainsKey($_.fields.Priority)) {
            $priorities[$_.fields.Priority]
        } else { 4 }
    } }, $issueNumber)
    return @{ items = $sorted; excluded = @($excluded | Sort-Object $issueNumber); count = $sorted.Count }
}

function Read-IssueCreation($Parameters, $Fields) {
    $requestId = [Guid]::Empty
    if (-not [Guid]::TryParseExact($Parameters.RequestId, 'D', [ref]$requestId) -or $requestId -eq [Guid]::Empty) {
        Stop-ProjectOperation 'invalid_parameter' 'RequestId must be a nonzero UUID (xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx).'
    }
    $numberedId = $requestId.ToString('D')
    $title = ([string]$Parameters.Title).Trim()
    if (-not $title -or $title.Length -gt 256 -or $title -match '[\p{Cc}]') {
        Stop-ProjectOperation 'invalid_parameter' 'Title must be a non-blank single line of at most 256 characters.'
    }
    if ([string]::IsNullOrWhiteSpace($Parameters.BodyFile)) {
        Stop-ProjectOperation 'invalid_parameter' 'BodyFile is required for Create.'
    }
    try {
        $file = Get-Item -LiteralPath $Parameters.BodyFile -ErrorAction Stop
        if ($file.PSIsContainer -or $file.Length -gt 262144) { throw 'Invalid input file.' }
        $body = [IO.File]::ReadAllText($file.FullName, [Text.UTF8Encoding]::new($false, $true))
    } catch { Stop-ProjectOperation 'invalid_parameter' 'BodyFile must be a readable UTF-8 file of at most 256 KiB.' }
    $body = ($body -replace '\r\n?', "`n").TrimEnd()
    if ([string]::IsNullOrWhiteSpace($body) -or $body -match 'fable-tower-request:' -or $body -match '\x00') {
        Stop-ProjectOperation 'invalid_parameter' 'The issue body cannot be blank or include a reserved request marker.'
    }
    $options = Get-NewIssueOptions $Parameters
    $canonicalFields = [ordered]@{}
    foreach ($name in @($Fields.Keys | Sort-Object)) { $canonicalFields[$name] = $Fields[$name] }
    $fingerprintSource = [ordered]@{ title = $title; body = $body; native = $options; fields = $canonicalFields }
    $sha = [Security.Cryptography.SHA256]::Create()
    try {
        $bytes = [Text.Encoding]::UTF8.GetBytes(($fingerprintSource | ConvertTo-Json -Compress -Depth 8))
        $fingerprint = [BitConverter]::ToString($sha.ComputeHash($bytes)).Replace('-', '').ToLowerInvariant()
    } finally { $sha.Dispose() }
    $payload = $body + "`n`n<!-- fable-tower-request:${numberedId}:${fingerprint} -->"
    if ($payload.Length -gt 65536) {
        Stop-ProjectOperation 'invalid_parameter' 'The issue body and request marker exceed the 65536-character limit.'
    }
    return @{ requestId = $numberedId; fingerprint = $fingerprint; title = $title; payload = $payload; native = $options }
}

function Invoke-NewProjectTask($Request, $Fields, $Context, [bool] $DryRun) {
    $issue = Find-IssueByRequest $Request.requestId $Request.fingerprint
    $item = $null
    $nativeIds = @{}
    if ($issue) {
        $known = Get-RepositoryIssueItem $issue.number
        if (-not $known -or $known.issue.id -cne $issue.id) {
            Stop-ProjectOperation 'request_conflict' 'The existing issue for this RequestId is no longer available.'
        }
        $item = $known.item
        if (-not $item -and $known.issue.state -cne 'OPEN') {
            Stop-ProjectOperation 'request_conflict' 'The existing issue for this RequestId is closed and had no project membership.'
        }
    } else {
        $receipt = Get-CreationReceiptPath $Request.requestId
        if ([IO.File]::Exists($receipt)) { Stop-UnresolvedCreation $Request.requestId $receipt }
        $nativeIds = Resolve-NewIssueOptions $Request.native
    }
    if ($item) {
        $state = @{
            requestId = $Request.requestId; issueNumber = $issue.number; issueUrl = $issue.url
            itemId = $item.id; issueState = $known.issue.state; archived = $item.isArchived
            currentFields = Get-TaskFieldValues $item
        }
        if ($DryRun) {
            $state.createIssue = $false
            $state.addToProject = $false
            $state.changes = @()
        } else {
            $state.issueCreated = $false
            $state.membershipAdded = $false
            $state.changes = @{ applied = @(); skipped = @() }
        }
        return $state
    }
    $plan = @(Get-FieldPlan $Fields $Context)
    if ($DryRun) {
        return @{
            requestId = $Request.requestId; title = $Request.title; native = $Request.native
            createIssue = -not $issue; addToProject = $true; issueNumber = $issue.number
            itemId = $null; changes = @($plan | Select-Object field, value, action)
        }
    }
    $created = -not $issue
    if ($created) {
        $issue = New-RepositoryIssue $Context $Request.title $Request.payload $nativeIds $Request.requestId
    }
    try { $item = Add-ProjectItem $issue.id }
    catch {
        Stop-ProjectOperation 'issue_attach_unconfirmed' 'The issue exists. Retry with the same RequestId to check or complete project membership.' @{
            requestId = $Request.requestId; issueNumber = $issue.number; issueUrl = $issue.url
            stage = $_.Exception.Data['details']
        }
    }
    if ($item.isArchived) { Stop-ProjectOperation 'request_conflict' 'GitHub returned an archived item for the issue.' }
    try {
        if ($Fields.Count) { $plan = @(Get-FieldPlan $Fields $Context (Get-TaskFieldValues $item)) }
        $changes = Invoke-FieldPlan $plan $item.id $issue.number
    } catch {
        Stop-ProjectOperation 'partial_field_update' 'The issue and project membership exist. Inspect existing fields and use Update to complete the changes.' @{
            requestId = $Request.requestId; issueNumber = $issue.number; issueUrl = $issue.url
            itemId = $item.id; fields = $_.Exception.Data['details']
        }
    }
    return @{
        requestId = $Request.requestId; issueNumber = $issue.number; issueUrl = $issue.url; itemId = $item.id
        issueCreated = $created; membershipAdded = $true; changes = $changes
    }
}

function Get-RequiredProjectTask([int] $IssueNumber) {
    $known = Get-RepositoryIssueItem $IssueNumber
    if (-not $known -or -not $known.item) {
        Stop-ProjectOperation 'task_not_found' "Issue #$IssueNumber is not in the authorized repository and project."
    }
    return ConvertTo-Task $known.item $known.issue
}

function Invoke-FableProjectOperation([System.Collections.IDictionary] $InputParameters) {
    $operation = [string]$InputParameters.Operation
    $write = $operation -in @('Create','Update')
    $dryRun = $write -and -not [bool]$InputParameters.Apply
    try {
        $operationFields = @{
            Validate = @()
            List = @()
            Get = @('IssueNumber')
            Eligible = @()
            Create = @('Title','BodyFile','RequestId','Fields','FieldsJson','Labels','ParentIssueNumber','MilestoneNumber','Apply','DryRun')
            Update = @('IssueNumber','Fields','FieldsJson','Apply','DryRun')
        }
        if (-not $operationFields.ContainsKey($operation)) {
            Stop-ProjectOperation 'invalid_operation' 'Operation must be Validate, List, Get, Create, Update, or Eligible.'
        }
        foreach ($key in $InputParameters.Keys) {
            if ($key -notin (@('Operation') + $operationFields[$operation])) {
                Stop-ProjectOperation 'invalid_parameter' "Parameter '$key' is invalid for operation $operation."
            }
        }
        if ($InputParameters.Apply -and $InputParameters.DryRun) {
            Stop-ProjectOperation 'invalid_parameter' 'Apply and DryRun cannot be used together.'
        }
        if ($operation -in @('Get','Update')) { $issueNumber = ConvertTo-IssueNumber $InputParameters.IssueNumber 'IssueNumber' }
        if ($write) { $fields = ConvertTo-RequestedFields $InputParameters }
        if ($operation -eq 'Create') { $request = Read-IssueCreation $InputParameters $fields }
        if ($operation -eq 'Update' -and $fields.Count -eq 0) {
            Stop-ProjectOperation 'invalid_parameter' 'Update requires at least one field value.'
        }
        if ($operation -eq 'Validate') {
            $version = Invoke-GhCommand @('--version') 'CLI version'
            [void](Invoke-GhCommand @('auth','status','--active','--hostname',$script:Config.Host) 'authentication')
        }
        $context = Get-ProjectContext -IncludeFields:($write -or $operation -in @('Validate','Eligible'))
        if ($write -and -not $dryRun -and
            ($context.project.viewerCanUpdate -ne $true -or $context.repository.viewerPermission -notin @('ADMIN','MAINTAIN','WRITE','TRIAGE'))) {
            Stop-ProjectOperation 'write_unavailable' 'The authenticated GitHub viewer does not have the required project and repository access.'
        }
        $data = switch ($operation) {
            'Validate' {
                @{
                    cliVersion = ($version -split '\r?\n')[0]; authenticated = $true
                    repository = $context.repository.nameWithOwner; repositoryPermission = $context.repository.viewerPermission
                    project = $context.project | Select-Object id, title, number, url, viewerCanUpdate
                    fields = @($context.fields.Values | Sort-Object name)
                }
            }
            'List' {
                $items = @(Get-ProjectTasks)
                @{ items = $items; count = $items.Count }
            }
            'Get' { Get-RequiredProjectTask $issueNumber }
            'Eligible' { Get-EligibleProjectTasks @(Get-ProjectTasks) }
            'Create' { Invoke-NewProjectTask $request $fields $context $dryRun }
            'Update' {
                $task = Get-RequiredProjectTask $issueNumber
                if ($task.archived) { Stop-ProjectOperation 'archived_task' 'Archived project items cannot be edited by this command.' }
                $plan = @(Get-FieldPlan $fields $context $task.fields)
                if ($dryRun) {
                    @{ issueNumber = $issueNumber; itemId = $task.itemId; changes = @($plan | Select-Object field, value, action) }
                } else {
                    @{ issueNumber = $issueNumber; itemId = $task.itemId; changes = Invoke-FieldPlan $plan $task.itemId $issueNumber }
                }
            }
        }
        return [ordered]@{ ok = $true; operation = $operation; dryRun = $dryRun; data = $data }
    } catch {
        $exception = $_.Exception
        $code = $exception.Data['code']
        $message = $exception.Message
        if (-not $code) {
            $code = 'operation_failed'
            $message = $exception.Message
        }
        return [ordered]@{
            ok = $false; operation = $operation; dryRun = $dryRun
            error = [ordered]@{ code = $code; message = $message; details = $exception.Data['details'] }
        }
    }
}

Export-ModuleMember -Function Invoke-FableProjectOperation
