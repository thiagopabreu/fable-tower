#requires -Version 5.1
[CmdletBinding(DefaultParameterSetName = 'Status')]
param(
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
    [string]$TaskEvidence,
    [Parameter(Mandatory, ParameterSetName = 'Reconcile')]
    [string]$WorkerEvidence
)

$ErrorActionPreference = 'Stop'
$commonData = [Environment]::GetFolderPath('CommonApplicationData')
if ([string]::IsNullOrWhiteSpace($commonData)) {
    throw 'Dispatcher guard requires a provisioned Windows CommonApplicationData directory.'
}
$stateDirectory = Join-Path $commonData 'FableTower\Dispatcher'
Import-Module (Join-Path $PSScriptRoot 'FableDispatcherGuard.psm1') -ErrorAction Stop
Invoke-FableDispatcherGuard -StateDirectory $stateDirectory @PSBoundParameters
