param(
    [Parameter(Mandatory = $true)][object[]] $Messages,
    [string] $Model = 'qwen3:8b',
    [string] $BaseUri = 'http://127.0.0.1:11434',
    [switch] $JsonMode,
    [ValidateRange(1, 600)][int] $TimeoutSeconds = 120
)

$ErrorActionPreference = 'Stop'

try {
    $uri = [Uri] $BaseUri
    if ($uri.Scheme -ne 'http' -or -not $uri.IsLoopback -or
        $uri.AbsolutePath -ne '/' -or $uri.Query -or $uri.Fragment -or
        $uri.UserInfo) {
        throw 'BaseUri must be an HTTP loopback origin without a path or credentials.'
    }
    if ([string]::IsNullOrWhiteSpace($Model)) { throw 'Model is required.' }
    foreach ($message in $Messages) {
        if ($null -eq $message -or $message.role -notin @('system', 'user', 'assistant') -or
            $message.content -isnot [string]) {
            throw 'Each message needs a valid role and string content.'
        }
    }
} catch {
    throw "Invalid Ollama request: $($_.Exception.Message)"
}

$payload = @{
    model = $Model
    messages = $Messages
    stream = $false
    think = $false
    options = @{ temperature = 0.1; num_ctx = 8192 }
}
if ($JsonMode) { $payload.format = 'json' }
$body = $payload | ConvertTo-Json -Depth 20 -Compress

$watch = [Diagnostics.Stopwatch]::StartNew()
try {
    $response = Invoke-RestMethod -Uri "$($uri.GetLeftPart([UriPartial]::Authority))/api/chat" `
        -Method Post -ContentType 'application/json; charset=utf-8' `
        -Body ([Text.Encoding]::UTF8.GetBytes($body)) -TimeoutSec $TimeoutSeconds
} catch {
    $watch.Stop()
    $detail = $_.Exception.Message
    if ($_.Exception.Response) {
        $status = [int]$_.Exception.Response.StatusCode
        $detail = "HTTP $status`: $detail"
    }
    throw "Ollama request failed after $($watch.ElapsedMilliseconds) ms: $detail"
}
$watch.Stop()

if ($null -eq $response -or $null -eq $response.message -or
    $response.message.content -isnot [string] -or
    [string]::IsNullOrWhiteSpace($response.message.content) -or
    $null -eq $response.prompt_eval_count -or $null -eq $response.eval_count -or
    $response.prompt_eval_count -lt 0 -or $response.eval_count -lt 0) {
    throw 'Ollama returned an invalid chat response.'
}
if (-not [string]::IsNullOrEmpty([string]$response.message.thinking)) {
    throw 'Ollama returned thinking content despite think=false.'
}

[pscustomobject]@{
    content = $response.message.content
    model = [string]$response.model
    execution_time_ms = [long]$watch.ElapsedMilliseconds
    prompt_tokens = [long]$response.prompt_eval_count
    completion_tokens = [long]$response.eval_count
}
