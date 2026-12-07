#requires -Version 5.1
[CmdletBinding()]
param(
    [string] $Operation,
    [object] $IssueNumber,
    [string] $Title,
    [string] $BodyFile,
    [string] $RequestId,
    [object] $Fields,
    [string] $FieldsJson,
    [string[]] $Labels,
    [object] $MilestoneNumber,
    [object] $ParentIssueNumber,
    [switch] $DryRun,
    [switch] $Apply
)

$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'FableProject.psm1') -ErrorAction Stop
$response = Invoke-FableProjectOperation -InputParameters $PSBoundParameters
$response | ConvertTo-Json -Depth 30
if (-not $response.ok) { exit 1 }
