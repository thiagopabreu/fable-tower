# GitHub transport and fixed-target queries.
$script:Config = Import-PowerShellDataFile (Join-Path $PSScriptRoot 'FableProject.psd1')
$script:RepositoryName = "$($script:Config.Owner)/$($script:Config.Repository)"

function Stop-ProjectOperation($Code, $Message, $Details = $null) {
    $failure = [InvalidOperationException]::new($Message)
    $failure.Data['code'] = $Code
    if ($null -ne $Details) { $failure.Data['details'] = $Details }
    throw $failure
}

function Invoke-GhCommand([string[]] $Arguments, [string] $Stage, $Payload = $null) {
    $gh = Get-Command gh -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $gh) { Stop-ProjectOperation 'gh_unavailable' 'GitHub CLI (gh) was not found on PATH.' }
    $encodingBefore = [Console]::OutputEncoding
    try {
        $ErrorActionPreference = 'Continue'
        $PSNativeCommandUseErrorActionPreference = $false
        $OutputEncoding = [Text.UTF8Encoding]::new($false)
        [Console]::OutputEncoding = $OutputEncoding
        if ($null -ne $Payload) {
            $json = $Payload | ConvertTo-Json -Compress -Depth 20 -ErrorAction Stop
            $output = @($json | & $gh.Source @Arguments --input - 2>$null)
        } else {
            $output = @(& $gh.Source @Arguments 2>$null)
        }
        $code = $LASTEXITCODE
        $output = $output -join "`n"
        if ($code -ne 0) {
            $details = @{ stage = $Stage; exitCode = $code }
            if ($Arguments[0] -eq 'api' -and $Arguments[1] -eq 'graphql' -and $output.StartsWith('{')) {
                try {
                    $decoded = ConvertFrom-Json -InputObject $output -ErrorAction Stop
                    $details.graphQLErrorTypes = @($decoded.errors | ForEach-Object {
                        if ($_.type -cmatch '^[A-Z_]+$') { $_.type }
                    })
                    $details.graphQLErrorPaths = @($decoded.errors | ForEach-Object {
                        $_.path -join '.'
                    })
                } catch { }
            }
            Stop-ProjectOperation 'gh_failed' "GitHub CLI failed during $Stage." $details
        }
        return $output
    } finally {
        [Console]::OutputEncoding = $encodingBefore
    }
}

function Invoke-ProjectGraphQL([string] $Query, [hashtable] $Variables, [string] $Stage) {
    $raw = Invoke-GhCommand -Arguments @('api', 'graphql', '--hostname', $script:Config.Host) `
        -Stage $Stage -Payload @{ query = $Query; variables = $Variables }
    try { $response = ConvertFrom-Json -InputObject $raw -ErrorAction Stop }
    catch { Stop-ProjectOperation 'invalid_response' "GitHub returned invalid JSON during $Stage." }
    if ($response.errors -or -not $response.data) {
        Stop-ProjectOperation 'invalid_response' "GitHub returned incomplete data during $Stage."
    }
    return $response.data
}

function Get-ProjectVariables {
    return @{
        owner = $script:Config.Owner
        repo = $script:Config.Repository
        number = $script:Config.ProjectNumber
    }
}

function Get-NextCursor($Connection, [Collections.Generic.HashSet[string]] $Seen, [string] $Stage) {
    if ($null -eq $Connection.pageInfo.hasNextPage) {
        Stop-ProjectOperation 'invalid_response' "GitHub did not return pagination data during $Stage."
    }
    if (-not $Connection.pageInfo.hasNextPage) { return $null }
    $next = $Connection.pageInfo.endCursor
    if ($next -isnot [string] -or [string]::IsNullOrWhiteSpace($next) -or -not $Seen.Add($next)) {
        Stop-ProjectOperation 'invalid_response' "GitHub returned an invalid cursor during $Stage."
    }
    return $next
}

function Get-ProjectContext([switch] $IncludeFields) {
    $query = @'
query ProjectContext($owner:String!,$repo:String!,$number:Int!,$includeFields:Boolean!) {
  repository(owner:$owner,name:$repo) {
    id nameWithOwner hasIssuesEnabled isArchived viewerPermission
    projectV2(number:$number) { id }
  }
  user(login:$owner) {
    login projectV2(number:$number) {
      id number title url closed viewerCanUpdate
      fields(first:100) @include(if:$includeFields) {
        pageInfo { hasNextPage endCursor }
        nodes { ...ProjectField }
      }
    }
  }
}
fragment ProjectField on ProjectV2FieldConfiguration {
  ... on ProjectV2FieldCommon { id name dataType }
  ... on ProjectV2SingleSelectField { options { id name } }
}
'@
    $vars = Get-ProjectVariables
    $vars.includeFields = [bool]$IncludeFields
    $result = Invoke-ProjectGraphQL $query $vars 'project context'
    $repo = $result.repository
    $project = $result.user.projectV2
    if ($repo.nameWithOwner -cne $script:RepositoryName -or -not $repo.id -or
        $repo.projectV2.id -cne $script:Config.ProjectId -or
        $result.user.login -cne $script:Config.Owner -or $project.id -cne $script:Config.ProjectId -or
        $project.number -ne $script:Config.ProjectNumber -or $project.url -cne $script:Config.ProjectUrl -or
        $project.title -cne $script:Config.ProjectName -or $project.closed -ne $false -or
        $repo.hasIssuesEnabled -ne $true -or $repo.isArchived -ne $false) {
        Stop-ProjectOperation 'target_mismatch' 'The repository or linked project differs from FableProject.psd1, is closed/archived, or has issues disabled.'
    }
    $fields = @{}
    if ($IncludeFields) {
        $page = $project.fields
        $cursor = $null
        $seenCursors = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
        $fieldQuery = @'
query MoreProjectFields($id:ID!,$cursor:String!) {
  node(id:$id) {
    ... on ProjectV2 { fields(first:100,after:$cursor) { pageInfo { hasNextPage endCursor } nodes { ...ProjectField } } }
  }
}
'@
        $fieldQuery += "`n" + $query.Substring($query.IndexOf('fragment ProjectField'))
        do {
            foreach ($field in $page.nodes) {
                if (-not $field.name -or -not $field.id -or $fields.ContainsKey($field.name)) {
                    Stop-ProjectOperation 'field_mismatch' 'Project fields contain missing or ambiguous names or identifiers.'
                }
                $fields[$field.name] = $field
            }
            $cursor = Get-NextCursor $page $seenCursors 'project fields'
            if ($cursor) {
                $page = (Invoke-ProjectGraphQL $fieldQuery @{ id = $project.id; cursor = $cursor } 'project fields').node.fields
            }
        } while ($cursor)
        foreach ($name in $script:Config.Fields.Keys) {
            $expected = $script:Config.Fields[$name]
            $actual = $fields[$name]
            if (-not $actual -or $actual.name -cne $name -or $actual.dataType -cne $expected.Type) {
                Stop-ProjectOperation 'field_mismatch' "Project field '$name' is missing or has an unexpected type."
            }
            foreach ($option in $expected.Options) {
                $matching = @($actual.options | Where-Object { $_.name -ceq $option -and $_.id })
                if ($matching.Count -ne 1) {
                    Stop-ProjectOperation 'field_mismatch' "Option '$option' of project field '$name' is missing or ambiguous."
                }
            }
        }
        foreach ($name in $script:Config.NativeFields.Keys) {
            if ($fields[$name].name -cne $name -or $fields[$name].dataType -cne $script:Config.NativeFields[$name]) {
                Stop-ProjectOperation 'field_mismatch' "Native project field '$name' is missing or has an unexpected type."
            }
        }
    }
    return @{ repository = $repo; project = $project; fields = $fields }
}

$script:FieldValuesFragment = @'
fragment ItemField on ProjectV2ItemFieldValue {
  ... on ProjectV2ItemFieldSingleSelectValue { name field { ... on ProjectV2FieldCommon { name } } }
  ... on ProjectV2ItemFieldTextValue { text field { ... on ProjectV2FieldCommon { name } } }
  ... on ProjectV2ItemFieldNumberValue { number field { ... on ProjectV2FieldCommon { name } } }
  ... on ProjectV2ItemFieldDateValue { date field { ... on ProjectV2FieldCommon { name } } }
}
'@

$script:ItemFragment = @'
fragment TaskItem on ProjectV2Item {
  id isArchived
  fieldValues(first:50) {
    pageInfo { hasNextPage endCursor }
    nodes { ...ItemField }
  }
}
'@ + "`n" + $script:FieldValuesFragment

$script:IssueFragment = @'
fragment TaskIssue on Issue {
  id number url title body state stateReason
  repository { nameWithOwner }
  parent { number url title repository { nameWithOwner } }
  milestone { number title url state }
  labels(first:25) {
    pageInfo { hasNextPage endCursor }
    nodes { name }
  }
  closedByPullRequestsReferences(first:25,includeClosedPrs:true) {
    totalCount
    pageInfo { hasNextPage endCursor }
    nodes { number url title state merged repository { nameWithOwner } }
  }
  blockedBy(first:25) {
    totalCount
    pageInfo { hasNextPage endCursor }
    nodes { number url state stateReason repository { nameWithOwner } }
  }
}
'@

function Get-RemainingNodes($Connection, [string] $Id, [string] $ConnectionName) {
    $page = $Connection
    $cursor = $null
    $seenCursors = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $definitions = @{
        fieldValues = @{ type = 'ProjectV2Item'; args = ''; fields = '...ItemField' }
        labels = @{ type = 'Issue'; args = ''; fields = 'name' }
        closedByPullRequestsReferences = @{
            type = 'Issue'; args = ',includeClosedPrs:true'
            fields = 'number url title state merged repository { nameWithOwner }'
        }
        blockedBy = @{ type = 'Issue'; args = ''; fields = 'number url state stateReason repository { nameWithOwner }' }
    }
    $definition = $definitions[$ConnectionName]
    $query = @'
query MoreNodes($id:ID!,$cursor:String!) {
  node(id:$id) {
    ... on TYPE {
      CONNECTION(first:50,after:$cursorARGS) {
        pageInfo { hasNextPage endCursor }
        nodes { FIELDS }
      }
    }
  }
}
'@
    $query = $query.Replace('TYPE', $definition.type).Replace('CONNECTION', $ConnectionName).
        Replace('ARGS', $definition.args).Replace('FIELDS', $definition.fields)
    if ($ConnectionName -eq 'fieldValues') { $query += "`n" + $script:FieldValuesFragment }
    do {
        $page.nodes | Where-Object { $null -ne $_ }
        $cursor = Get-NextCursor $page $seenCursors $ConnectionName
        if ($cursor) {
            $page = (Invoke-ProjectGraphQL $query @{ id = $Id; cursor = $cursor } $ConnectionName).node.$ConnectionName
        }
    } while ($cursor)
}

function Get-ClosingPullRequests($Issue) {
    $pullRequests = @(Get-RemainingNodes $Issue.closedByPullRequestsReferences $Issue.id 'closedByPullRequestsReferences')
    if ($null -eq $Issue.closedByPullRequestsReferences.totalCount -or
        $pullRequests.Count -ne $Issue.closedByPullRequestsReferences.totalCount) {
        Stop-ProjectOperation 'invalid_response' 'GitHub did not return all closing pull request references.'
    }
    return $pullRequests
}

function ConvertTo-Task($Item, $Issue) {
    if (-not $Item.id -or -not $Issue.id -or $Issue.repository.nameWithOwner -cne $script:RepositoryName -or
        $Issue.url -cne "https://$($script:Config.Host)/$script:RepositoryName/issues/$($Issue.number)" -or
        $null -eq $Item.isArchived) {
        Stop-ProjectOperation 'invalid_response' 'The project item or repository issue could not be identified.'
    }
    $values = Get-TaskFieldValues $Item
    $labels = @(Get-RemainingNodes $Issue.labels $Issue.id 'labels')
    $pullRequests = @(Get-ClosingPullRequests $Issue)
    $blockedBy = @(Get-RemainingNodes $Issue.blockedBy $Issue.id 'blockedBy')
    if ($null -eq $Issue.blockedBy.totalCount -or $blockedBy.Count -ne $Issue.blockedBy.totalCount) {
        Stop-ProjectOperation 'invalid_response' 'GitHub did not return all native dependency records.'
    }
    return [ordered]@{
        itemId = $Item.id
        issueId = $Issue.id
        number = $Issue.number
        url = $Issue.url
        title = $Issue.title
        body = ([string]$Issue.body -replace '(?m)^<!-- fable-tower-request:[0-9a-f-]+:[0-9a-f]+ -->\r?$','').TrimEnd()
        state = $Issue.state
        stateReason = $Issue.stateReason
        archived = $Item.isArchived
        fields = $values
        labels = @($labels | ForEach-Object { $_.name })
        milestone = $Issue.milestone
        parentIssue = $Issue.parent
        linkedPullRequests = $pullRequests
        blockedBy = $blockedBy
    }
}

function Get-TaskFieldValues($Item) {
    $values = [ordered]@{}
    foreach ($name in @($script:Config.Fields.Keys | Sort-Object)) { $values[$name] = $null }
    foreach ($entry in @(Get-RemainingNodes $Item.fieldValues $Item.id 'fieldValues')) {
        $name = $entry.field.name
        if (-not $name -or -not $values.Contains($name)) { continue }
        $values[$name] = switch ($script:Config.Fields[$name].Type) {
            'SINGLE_SELECT' { $entry.name }
            'NUMBER' { $entry.number }
            'TEXT' { $entry.text }
            'DATE' { $entry.date }
        }
    }
    return $values
}

function Get-ProjectTasks {
    $query = @'
query ProjectTasks($id:ID!,$cursor:String) {
  node(id:$id) {
    ... on ProjectV2 {
      items(first:25,after:$cursor,archivedStates:[ARCHIVED,NOT_ARCHIVED]) {
        pageInfo { hasNextPage endCursor }
        nodes { ...TaskItem content { ...TaskIssue } }
      }
    }
  }
}
'@ + "`n" + $script:ItemFragment + "`n" + $script:IssueFragment
    $cursor = $null
    $seenCursors = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    do {
        $page = (Invoke-ProjectGraphQL $query @{ id = $script:Config.ProjectId; cursor = $cursor } 'project items').node.items
        foreach ($item in $page.nodes) {
            if ($item.content.repository.nameWithOwner -ceq $script:RepositoryName) {
                ConvertTo-Task $item $item.content
            }
        }
        $cursor = Get-NextCursor $page $seenCursors 'project items'
    } while ($cursor)
}

function Get-RepositoryIssueItem([int] $IssueNumber) {
    $query = @'
query IssueItem($owner:String!,$repo:String!,$issue:Int!,$cursor:String) {
  repository(owner:$owner,name:$repo) {
    issue(number:$issue) {
      ...TaskIssue
      projectItems(first:25,after:$cursor,includeArchived:true) {
        pageInfo { hasNextPage endCursor }
        nodes { project { id } ...TaskItem }
      }
    }
  }
}
'@ + "`n" + $script:ItemFragment + "`n" + $script:IssueFragment
    $vars = @{
        owner = $script:Config.Owner
        repo = $script:Config.Repository
        issue = $IssueNumber
        cursor = $null
    }
    $seenCursors = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    do {
        try { $issue = (Invoke-ProjectGraphQL $query $vars 'repository issue').repository.issue }
        catch {
            $details = $_.Exception.Data['details']
            if ($details.graphQLErrorTypes.Count -eq 1 -and $details.graphQLErrorTypes[0] -ceq 'NOT_FOUND' -and
                $details.graphQLErrorPaths.Count -eq 1 -and $details.graphQLErrorPaths[0] -ceq 'repository.issue') {
                return $null
            }
            throw
        }
        if (-not $issue) { return $null }
        foreach ($item in $issue.projectItems.nodes) {
            if ($item.project.id -ceq $script:Config.ProjectId) {
                return @{ item = $item; issue = $issue }
            }
        }
        $vars.cursor = Get-NextCursor $issue.projectItems $seenCursors 'issue project items'
    } while ($vars.cursor)
    return @{ item = $null; issue = $issue }
}
