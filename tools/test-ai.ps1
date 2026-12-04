# TreeO - check that TreeO AI works end to end.
#
# Double-click tools\test-ai.cmd (or run this file from the repository root).
# Everything printed is also saved to tools\test-ai-log.txt. The API key itself is never printed.
#
# Steps:
#   1. check that a Gemini API key is stored in user-secrets (shows only its length)
#   2. run the AI unit tests
#   3. restart all services so the latest code runs
#   4. call the real AI: care plan, feng shui, and the error cases (bad mode, no token)

$root = Split-Path $PSScriptRoot -Parent
Set-Location $root
Start-Transcript -Path (Join-Path $PSScriptRoot "test-ai-log.txt") -Force | Out-Null

function Step($text) { Write-Host "`n== $text ==" -ForegroundColor Cyan }
function Pass($text) { Write-Host "  PASS  $text" -ForegroundColor Green }
function Bad($text)  { Write-Host "  FAIL  $text" -ForegroundColor Red; $script:failures++ }
function Info($text) { Write-Host "  ..    $text" }
$failures = 0
$aiProject = "services\ai-assistant\AiAssistant.Api"

# ----- 1. API key -----
Step "Gemini API key (user-secrets)"
$secrets = dotnet user-secrets list --project $aiProject 2>$null
$keyLine = $secrets | Where-Object { $_ -match '^\s*Gemini:ApiKey\s*=' } | Select-Object -First 1
if (-not $keyLine) {
    Bad "no Gemini:ApiKey stored - run tools\set-ai-key.ps1 (or dev-setup.ps1 -GeminiApiKey <key>)"
} else {
    $key = ($keyLine -split '=', 2)[1].Trim()
    $looksReal = $key -match '^AIza[0-9A-Za-z_\-]{30,}$'
    if ($looksReal) { Pass "key stored ($($key.Length) characters, starts with AIza)" }
    else { Info "key stored ($($key.Length) characters, not the classic AIza format - the real calls below show whether it works)" }
    $key = $null
}
$providerLine = $secrets | Where-Object { $_ -match '^\s*Ai:Provider\s*=' } | Select-Object -First 1
if ($providerLine) { Info "provider override in user-secrets: $(($providerLine -split '=', 2)[1].Trim())" }

# ----- 2. Stop running services (they lock their files, and must restart to run the latest code) -----
Step "Stopping TreeO services that are already running"
Get-Process -ErrorAction SilentlyContinue |
    Where-Object { $_.ProcessName -match '^(Identity|Garden|Notification|Sensor|Forum|Reminder|AiAssistant|PlantCatalog|Gateway)\.Api$' } |
    ForEach-Object { Info "stopping $($_.ProcessName)"; Stop-Process -Id $_.Id -Force }
Start-Sleep 2

# ----- 3. Unit tests -----
Step "AI unit tests"
dotnet test "services\ai-assistant\AiAssistant.Tests" --nologo -v quiet *>&1 | Out-Host
if ($LASTEXITCODE -eq 0) { Pass "unit tests passed" } else { Bad "unit tests failed - see above" }

# ----- 4. Start services -----
Step "Services"
function Healthy($port) {
    try { Invoke-RestMethod "http://127.0.0.1:$port/health" -TimeoutSec 2 | Out-Null; return $true } catch { return $false }
}
docker info *> $null
if ($LASTEXITCODE -ne 0) {
    $dockerApp = Join-Path $env:LOCALAPPDATA "Programs\DockerDesktop\Docker Desktop.exe"
    if (-not (Test-Path $dockerApp)) { $dockerApp = Join-Path $env:ProgramFiles "Docker\Docker\Docker Desktop.exe" }
    if (Test-Path $dockerApp) { Info "starting Docker Desktop (can take a minute)"; Start-Process $dockerApp }
    for ($i = 0; $i -lt 60; $i++) {
        Start-Sleep 3
        docker info *> $null
        if ($LASTEXITCODE -eq 0) { break }
    }
}
docker info *> $null
if ($LASTEXITCODE -eq 0) { Pass "Docker engine running" } else { Bad "Docker engine is not running - open Docker Desktop, wait for 'Engine running', then run this again" }

& powershell -ExecutionPolicy Bypass -File (Join-Path $root "start-all.ps1") -NoApp *>&1 | Out-Host
if ((Healthy 5101) -and (Healthy 5106)) { Pass "services started with the latest code" }
else {
    Bad "Identity or AI Assistant did not start - look at its window"
    Stop-Transcript | Out-Null; Read-Host "`nPress Enter to close"; exit 1
}

# ----- 5. Real AI calls -----
Step "Asking TreeO AI"
$identity = "http://127.0.0.1:5101"
$ai = "http://127.0.0.1:5106"

function Ask($token, $mode, $text) {
    $req = @{
        Method = "Post"; Uri = "$ai/api/ai/chat"; ContentType = "application/json; charset=utf-8"; TimeoutSec = 90
        Body = [Text.Encoding]::UTF8.GetBytes((@{ mode = $mode; messages = @(@{ role = "user"; content = $text }) } | ConvertTo-Json -Depth 5))
    }
    if ($token) { $req.Headers = @{ Authorization = "Bearer $token" } }
    $watch = [Diagnostics.Stopwatch]::StartNew()
    try {
        $r = Invoke-RestMethod @req
        return @{ Code = 200; Reply = $r.reply; Seconds = [math]::Round($watch.Elapsed.TotalSeconds, 1) }
    } catch {
        $code = [int]$_.Exception.Response.StatusCode
        $msg = $_.ErrorDetails.Message
        return @{ Code = $code; Reply = $msg; Seconds = [math]::Round($watch.Elapsed.TotalSeconds, 1) }
    }
}
function Preview($text) {
    $one = ($text -replace '\s+', ' ').Trim()
    if ($one.Length -gt 600) { $one.Substring(0, 600) + "..." } else { $one }
}

try {
    $stamp = Get-Date -Format "MMddHHmmss"
    $user = Invoke-RestMethod -Method Post -Uri "$identity/api/auth/register" -ContentType "application/json" `
        -Body (@{ displayName = "AI Tester $stamp"; email = "aitester$stamp@test.com"; password = "Password123" } | ConvertTo-Json)
    Pass "test user registered"
    $token = $user.accessToken

    $care = Ask $token "care" "Make a weekly care plan for my Money Tree on my desk."
    if ($care.Code -eq 200 -and $care.Reply) { Pass "care plan answered in $($care.Seconds)s"; Info (Preview $care.Reply) }
    else { Bad "care plan -> $($care.Code): $($care.Reply)" }

    $vi = Ask $token "care" "My snake plant has yellow leaves. What should I do?"
    if ($vi.Code -eq 200 -and $vi.Reply) { Pass "yellow leaves question answered in $($vi.Seconds)s"; Info (Preview $vi.Reply) }
    else { Bad "yellow leaves question -> $($vi.Code): $($vi.Reply)" }

    $fs = Ask $token "fengshui" "Which plant is lucky for a new home?"
    if ($fs.Code -eq 200 -and $fs.Reply) { Pass "feng shui answered in $($fs.Seconds)s"; Info (Preview $fs.Reply) }
    else { Bad "feng shui -> $($fs.Code): $($fs.Reply)" }

    $badMode = Ask $token "abc" "hi"
    if ($badMode.Code -eq 400) { Pass "wrong mode -> 400" } else { Bad "wrong mode -> $($badMode.Code)" }

    $noToken = Ask $null "care" "hi"
    if ($noToken.Code -eq 401) { Pass "no token -> 401" } else { Bad "no token -> $($noToken.Code)" }
} catch {
    Bad "test stopped: $($_.Exception.Message)"
}

Write-Host ""
if ($failures -eq 0) { Write-Host "TREEO AI WORKS. All checks passed." -ForegroundColor Green }
else { Write-Host "$failures check(s) failed - see above." -ForegroundColor Red }
Stop-Transcript | Out-Null
Read-Host "`nPress Enter to close"
