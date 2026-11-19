# TreeO - one-time developer setup on a new or reset machine.
#
# Run from the repository root (the folder that contains TreeO.slnx):
#   powershell -ExecutionPolicy Bypass -File .\dev-setup.ps1
#
# What it does:
#   1. checks that dotnet, docker, node and git are installed
#   2. creates infra/.env from infra/.env.example (if it does not exist yet)
#   3. stores the database / RabbitMQ passwords from infra/.env as dotnet user-secrets for every service
#   4. stores the Gemini API key for TreeO AI (if you give one)
#   5. opens the Sensor port 5182 in Windows Firewall (only when run as Administrator)
#   6. builds the .NET solution and installs the app's npm packages
#
# Safe to run again: it never overwrites an existing infra/.env.

param(
    [string]$PostgresPassword = "TreeoPg2026",   # only used when infra/.env is created
    [string]$RabbitPassword   = "TreeoMq2026",   # only used when infra/.env is created
    [string]$GeminiApiKey     = ""               # optional: key from aistudio.google.com
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
Set-Location $root

function Step($text) { Write-Host "`n== $text ==" -ForegroundColor Cyan }
function Ok($text)   { Write-Host "  OK  $text" -ForegroundColor Green }
function Warn($text) { Write-Host "  !!  $text" -ForegroundColor Yellow }
function Fail($text) { Write-Host "  XX  $text" -ForegroundColor Red; exit 1 }

if (-not (Test-Path (Join-Path $root "TreeO.slnx"))) { Fail "Run this script from the repository root (TreeO.slnx not found)." }

# ----- 1. Tools -----
Step "Checking tools"
foreach ($tool in "dotnet", "docker", "node", "git") {
    if (Get-Command $tool -ErrorAction SilentlyContinue) { Ok $tool } else { Fail "$tool is not installed (see the setup guide), then open a NEW terminal and run this script again." }
}

# ----- 2. infra/.env -----
Step "infra/.env"
$envFile = Join-Path $root "infra\.env"
if (Test-Path $envFile) {
    Ok "infra/.env already exists - kept as it is"
} else {
    $text = Get-Content (Join-Path $root "infra\.env.example") -Raw
    # "$" has a special meaning in -replace, so escape it in the values
    $text = $text -replace "(?m)^POSTGRES_PASSWORD=[^\r\n]*$", ("POSTGRES_PASSWORD=" + $PostgresPassword.Replace('$', '$$'))
    $text = $text -replace "(?m)^RABBITMQ_PASSWORD=[^\r\n]*$", ("RABBITMQ_PASSWORD=" + $RabbitPassword.Replace('$', '$$'))
    if ($GeminiApiKey) { $text = $text -replace "(?m)^GEMINI_API_KEY=[^\r\n]*$", ("GEMINI_API_KEY=" + $GeminiApiKey.Replace('$', '$$')) }
    Set-Content -Path $envFile -Value $text -NoNewline
    Ok "created infra/.env"
}

# infra/.env is the single source of truth for the passwords
$envValues = @{}
foreach ($line in Get-Content $envFile) {
    if ($line -match '^\s*([A-Z_]+)\s*=\s*(.*)$') { $envValues[$Matches[1]] = $Matches[2].Trim() }
}
$pgUser = if ($envValues["POSTGRES_USER"]) { $envValues["POSTGRES_USER"] } else { "treeo" }
$pgPass = $envValues["POSTGRES_PASSWORD"]
$mqUser = if ($envValues["RABBITMQ_USER"]) { $envValues["RABBITMQ_USER"] } else { "treeo" }
$mqPass = $envValues["RABBITMQ_PASSWORD"]
if (-not $GeminiApiKey) { $GeminiApiKey = $envValues["GEMINI_API_KEY"] }
if (-not $pgPass -or $pgPass -eq "doi_mat_khau_nay") { Fail "Set POSTGRES_PASSWORD in infra/.env first." }
if (-not $mqPass -or $mqPass -eq "doi_mat_khau_nay") { Fail "Set RABBITMQ_PASSWORD in infra/.env first." }

# ----- 3. user-secrets -----
Step "Storing passwords as dotnet user-secrets"
function Set-Secret($project, $key, $value) {
    dotnet user-secrets set $key $value --project "services/$project" | Out-Null
    if ($LASTEXITCODE -ne 0) { Fail "could not set $key for $project" }
    Ok "$project  $key"
}

$databases = [ordered]@{
    "identity/Identity.Api"         = "identity_db"
    "garden/Garden.Api"             = "garden_db"
    "notification/Notification.Api" = "notification_db"
    "sensor/Sensor.Api"             = "sensor_db"
    "forum/Forum.Api"               = "forum_db"
}
foreach ($project in $databases.Keys) {
    Set-Secret $project "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=$($databases[$project]);Username=$pgUser;Password=$pgPass"
}
foreach ($project in "garden/Garden.Api", "notification/Notification.Api", "sensor/Sensor.Api", "reminder/Reminder.Api", "forum/Forum.Api") {
    Set-Secret $project "RabbitMq:User" $mqUser
    Set-Secret $project "RabbitMq:Password" $mqPass
}

# ----- 4. Gemini key -----
Step "TreeO AI key"
if ($GeminiApiKey) {
    Set-Secret "ai-assistant/AiAssistant.Api" "Gemini:ApiKey" $GeminiApiKey
} else {
    Warn "no Gemini key - TreeO AI will answer 'not set up yet'. Run again with -GeminiApiKey <key> to add one."
}

# ----- 5. Firewall -----
Step "Firewall (port 5182 for the ESP32)"
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if ($isAdmin) {
    if (-not (Get-NetFirewallRule -DisplayName "TreeO Sensor 5182" -ErrorAction SilentlyContinue)) {
        New-NetFirewallRule -DisplayName "TreeO Sensor 5182" -Direction Inbound -Protocol TCP -LocalPort 5182 -Action Allow -Profile Any | Out-Null
    }
    Ok "port 5182 allowed on all networks"
} else {
    Warn "not running as Administrator - firewall rule skipped. The ESP32 needs it: run this in an Administrator terminal once:"
    Write-Host '      New-NetFirewallRule -DisplayName "TreeO Sensor 5182" -Direction Inbound -Protocol TCP -LocalPort 5182 -Action Allow -Profile Any'
}

# ----- 6. Build -----
Step "Building the .NET solution"
dotnet build TreeO.slnx --nologo -v quiet
if ($LASTEXITCODE -ne 0) { Fail "build failed - see the errors above" }
Ok "build succeeded"

Step "Installing the app's npm packages (a few minutes the first time)"
Push-Location (Join-Path $root "frontend\mobile")
npm.cmd install --no-audit --no-fund
$npmExit = $LASTEXITCODE
Pop-Location
if ($npmExit -ne 0) { Fail "npm install failed" }
Ok "npm packages installed"

Write-Host "`nSetup finished. Start everything with:" -ForegroundColor Cyan
Write-Host "  powershell -ExecutionPolicy Bypass -File .\start-all.ps1"
