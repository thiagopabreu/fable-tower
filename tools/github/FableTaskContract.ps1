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

function Get-IssueContract([string] $Source) {
    $reasons = [Collections.Generic.List[string]]::new()
    # Match comments and code fences in source order so neither can consume the other.
    $ignoredMarkdown = '(?ms)<!--.*?(?:-->|\z)|^ {0,3}(?<fence>(?<marker>[`~])\k<marker>{2,})[^\r\n]*\r?\n.*?(?:^ {0,3}\k<fence>\k<marker>*[ \t]*\r?$|\z)'
    $body = [regex]::Replace($Source, $ignoredMarkdown, {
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
    $blockers = Get-ContractSection $body 'Bloqueios'
    $approval = Get-ContractSection $body 'Aprovação humana'
    if (-not (Test-ContractSectionContent $blockers 'Nenhum')) { $reasons.Add('blocker_present_or_unknown') }
    if (-not (Test-ContractSectionContent $approval 'Nenhuma')) { $reasons.Add('human_approval_required_or_unknown') }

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

    return @{
        reasons = $reasons.ToArray()
        hasBlocker = $blockers -cne 'Nenhum'
        requiresApproval = $approval -cne 'Nenhuma'
        criteriaComplete = $criteriaLines.Count -gt 0 -and
            @($criteriaLines | Where-Object { $_ -cnotmatch '^- \[[xX]\][ \t]+\S' }).Count -eq 0
        dependencies = @($numbers | Sort-Object)
    }
}

function Assert-IssueContract($Contract) {
    if ($Contract.reasons.Count) {
        Stop-ProjectOperation 'invalid_task_contract' 'The issue body does not satisfy the task contract.' @{
            reasons = $Contract.reasons
        }
    }
}

$script:ReadyMetadata = @('Priority', 'Agent', 'Department', 'Complexity', 'Autonomy', 'Risk')

function Get-MissingMetadataReasons($Fields, [string[]] $Names) {
    foreach ($name in $Names) {
        if ($Fields[$name] -cnotin $script:Config.Fields[$name].Options) {
            "$($name.ToLowerInvariant())_missing_or_invalid"
        }
    }
}

function Test-IntegrationUnconfirmed($ClosingPullRequests) {
    return $ClosingPullRequests.Count -gt 0 -and -not ($ClosingPullRequests | Where-Object {
        $_.state -ceq 'MERGED' -and $_.merged -eq $true
    })
}

function Assert-StatusContract([string] $Status, $Contract, $Fields, $Task) {
    Assert-IssueContract $Contract
    $reasons = [Collections.Generic.List[string]]::new()
    if ($Contract.hasBlocker) { $reasons.Add('blocker_present_or_unknown') }
    if ($Task -and $Task.number -in $Contract.dependencies) { $reasons.Add('self_dependency') }
    if ($Status -ceq 'Ready') {
        if ($Task -and $Task.state -cne 'OPEN') { $reasons.Add('issue_not_open') }
        foreach ($reason in (Get-MissingMetadataReasons $Fields $script:ReadyMetadata)) {
            $reasons.Add($reason)
        }
    }
    if ($Status -ceq 'Done') {
        if (-not $Contract.criteriaComplete) { $reasons.Add('acceptance_criteria_incomplete') }
        if ($Task -and $Task.state -ceq 'CLOSED' -and $Task.stateReason -cne 'COMPLETED') {
            $reasons.Add('issue_not_closed_as_completed')
        }
        if ($Task -and (Test-IntegrationUnconfirmed $Task.linkedPullRequests)) {
            $reasons.Add('integration_unconfirmed')
        }
    }
    if ($reasons.Count) {
        Stop-ProjectOperation 'task_status_contract_failed' "The task does not satisfy the deterministic checks for $Status." @{
            status = $Status; reasons = $reasons.ToArray()
        }
    }
}
