# TreeO - apply the Community profiles + private messages update and test it end to end.
#
# Double-click tools\update-community.cmd (or run this file from the repository root).
# Everything printed is also saved to tools\update-community-log.txt.
#
# Steps:
#   1. make sure the "dotnet ef" tool is installed
#   2. create the Forum migration AddProfilesAndMessages (skipped if it already exists)
#   3. run dev-setup.ps1 (Forum now also gets the RabbitMQ password) - builds the solution
#   4. stop TreeO services that are already running, then start everything with start-all.ps1 -NoApp
#   5. smoke test: two new users, profile, posts by author, send message, inbox, unread badge, bell notification

$root = Split-Path $PSScriptRoot -Parent
Set-Location $root
$log = Join-Path $PSScriptRoot "update-community-log.txt"
Start-Transcript -Path $log -Force | Out-Null

function Step($text) { Write-Host "`n== $text ==" -ForegroundColor Cyan }
function Pass($text) { Write-Host "  PASS  $text" -ForegroundColor Green }
function Bad($text)  { Write-Host "  FAIL  $text" -ForegroundColor Red; $script:failures++ }
function Stop-Here($text) {
    Write-Host "`n  XX  $text" -ForegroundColor Red
    Stop-Transcript | Out-Null
    Read-Host "`nPress Enter to close"
    exit 1
}
$failures = 0

# ----- 1. dotnet ef -----
Step "dotnet ef tool"
$env:PATH = "$env:PATH;$env:USERPROFILE\.dotnet\tools"
dotnet ef --version *> $null
if ($LASTEXITCODE -ne 0) {
    dotnet tool install --global dotnet-ef --version "10.*"
    if ($LASTEXITCODE -ne 0) { Stop-Here "could not install dotnet-ef" }
}
Pass "dotnet ef $((dotnet ef --version 2>$null) | Select-Object -Last 1)"

# ----- 2. Stop running TreeO services (their files are locked while running) -----
Step "Stopping TreeO services that are already running"
$running = Get-Process -ErrorAction SilentlyContinue | Where-Object { $_.ProcessName -match '^(Identity|Garden|Notification|Sensor|Forum|Reminder|AiAssistant|PlantCatalog|Gateway)\.Api$|^ApiGateway$' }
if ($running) {
    $running | ForEach-Object { Write-Host "  stopping $($_.ProcessName)"; Stop-Process -Id $_.Id -Force }
    Start-Sleep 2
} else { Write-Host "  none running" }

# ----- 3. Migration -----
Step "Forum migration AddProfilesAndMessages"
$migrations = Join-Path $root "services\forum\Forum.Api\Data\Migrations"
if (Get-ChildItem $migrations -Filter "*_AddProfilesAndMessages.cs" -ErrorAction SilentlyContinue) {
    Pass "already exists"
} else {
    dotnet ef migrations add AddProfilesAndMessages -o Data/Migrations --project "services\forum\Forum.Api"
    if ($LASTEXITCODE -ne 0) { Stop-Here "migration failed - see the errors above" }
    Pass "created"
}

# ----- 4. dev-setup -----
Step "dev-setup.ps1"
# Pipe through Out-Host so the child script's output is also saved in the log
& powershell -ExecutionPolicy Bypass -File (Join-Path $root "dev-setup.ps1") *>&1 | Out-Host
if ($LASTEXITCODE -ne 0) { Stop-Here "dev-setup.ps1 failed - see the errors above" }

# ----- 5. Start everything -----
Step "Docker"
docker info *> $null
if ($LASTEXITCODE -ne 0) {
    $dockerApp = Join-Path $env:LOCALAPPDATA "Programs\DockerDesktop\Docker Desktop.exe"
    if (-not (Test-Path $dockerApp)) { $dockerApp = Join-Path $env:ProgramFiles "Docker\Docker\Docker Desktop.exe" }
    if (Test-Path $dockerApp) { Write-Host "  starting Docker Desktop..."; Start-Process $dockerApp }
    for ($i = 0; $i -lt 60; $i++) {
        Start-Sleep 3
        docker info *> $null
        if ($LASTEXITCODE -eq 0) { break }
    }
}
docker info *> $null
if ($LASTEXITCODE -ne 0) { Stop-Here "Docker engine is not running. Open Docker Desktop, wait for 'Engine running', then run this again." }
Pass "Docker engine running"

Step "start-all.ps1 -NoApp"
& powershell -ExecutionPolicy Bypass -File (Join-Path $root "start-all.ps1") -NoApp *>&1 | Out-Host
if ($LASTEXITCODE -ne 0) { Stop-Here "start-all.ps1 failed - see the errors above" }

# ----- 6. Smoke test -----
Step "Smoke test"
$identity = "http://127.0.0.1:5101"
$forum = "http://127.0.0.1:5107"
$notify = "http://127.0.0.1:5105"

function Call($method, $url, $token, $body) {
    $req = @{ Method = $method; Uri = $url; Headers = @{ Authorization = "Bearer $token" }; ContentType = "application/json"; TimeoutSec = 15 }
    if ($body) { $req.Body = ($body | ConvertTo-Json) }
    Invoke-RestMethod @req
}
function Status($method, $url, $token, $body) {
    try { Call $method $url $token $body | Out-Null; return 200 }
    catch { return [int]$_.Exception.Response.StatusCode }
}

try {
    $stamp = Get-Date -Format "MMddHHmmss"
    $a = Invoke-RestMethod -Method Post -Uri "$identity/api/auth/register" -ContentType "application/json" `
        -Body (@{ displayName = "Test Grower $stamp"; email = "grower$stamp@test.com"; password = "Password123" } | ConvertTo-Json)
    $b = Invoke-RestMethod -Method Post -Uri "$identity/api/auth/register" -ContentType "application/json" `
        -Body (@{ displayName = "Test Asker $stamp"; email = "asker$stamp@test.com"; password = "Password123" } | ConvertTo-Json)
    Pass "registered two test users"

    $linh = "11111111-1111-1111-1111-111111111111"
    $p = Call Get "$forum/api/forum/users/$linh" $b.accessToken
    if ($p.displayName) { Pass "profile of sample expert: $($p.displayName), expert=$($p.isExpert), followers=$($p.followerCount), posts=$($p.postCount), likes=$($p.likesReceived)" } else { Bad "profile has no name" }

    $posts = Call Get "$forum/api/forum/posts?authorId=$linh" $b.accessToken
    $others = @($posts | Where-Object { $_.authorId -ne $linh }).Count
    if ($others -eq 0 -and @($posts).Count -gt 0) { Pass "posts?authorId returns only that author ($(@($posts).Count) posts)" } else { Bad "posts?authorId returned other authors or nothing" }

    # User A opens their own profile so Forum knows them, then B messages A
    $me = Call Get "$forum/api/forum/users/$($a.user.id)" $a.accessToken
    if ($me.isMe) { Pass "own profile has isMe = true" } else { Bad "own profile isMe is false" }

    $sent = Call Post "$forum/api/forum/messages/$($a.user.id)" $b.accessToken @{ content = "Hi! How often should I water a snake plant?" }
    if ($sent.fromMe) { Pass "message sent" } else { Bad "send did not return fromMe" }

    $unread = Call Get "$forum/api/forum/messages/unread-count" $a.accessToken
    if ($unread.count -eq 1) { Pass "recipient unread badge = 1" } else { Bad "unread count is $($unread.count), expected 1" }

    $inbox = Call Get "$forum/api/forum/messages" $a.accessToken
    if ($inbox[0].otherName -eq "Test Asker $stamp") { Pass "recipient inbox shows the sender's name" } else { Bad "inbox name is '$($inbox[0].otherName)'" }

    $thread = Call Get "$forum/api/forum/messages/$($b.user.id)" $a.accessToken
    $unread = Call Get "$forum/api/forum/messages/unread-count" $a.accessToken
    if (@($thread).Count -eq 1 -and $unread.count -eq 0) { Pass "opening the chat marks it read" } else { Bad "thread=$(@($thread).Count) unread=$($unread.count)" }

    $code = Status Post "$forum/api/forum/messages/$($b.user.id)" $b.accessToken @{ content = "hi me" }
    if ($code -eq 400) { Pass "messaging yourself -> 400" } else { Bad "messaging yourself -> $code" }

    $code = Status Post "$forum/api/forum/messages/99999999-9999-9999-9999-999999999999" $b.accessToken @{ content = "hello?" }
    if ($code -eq 404) { Pass "unknown user -> 404" } else { Bad "unknown user -> $code" }

    # Bell notification travels Forum -> RabbitMQ -> Notification service
    $found = $false
    for ($i = 0; $i -lt 10 -and -not $found; $i++) {
        Start-Sleep 1
        $list = Call Get "$notify/api/notifications?take=20" $a.accessToken
        $found = [bool](@($list.items) | Where-Object { $_.type -eq "message" })
    }
    if ($found) { Pass "bell notification arrived through RabbitMQ" } else { Bad "no 'message' notification after 10 s (check the Forum window for a RabbitMQ warning)" }
} catch {
    Bad "smoke test stopped: $($_.Exception.Message)"
}

Write-Host ""
if ($failures -eq 0) { Write-Host "ALL CHECKS PASSED. Services are still running in their own windows." -ForegroundColor Green }
else { Write-Host "$failures check(s) failed - see above." -ForegroundColor Red }
Stop-Transcript | Out-Null
Read-Host "`nPress Enter to close"
