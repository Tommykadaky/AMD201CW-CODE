# TreeO - start the whole system for local development.
#
# Run from the repository root:
#   powershell -ExecutionPolicy Bypass -File .\start-all.ps1            (all 7 services + app)
#   powershell -ExecutionPolicy Bypass -File .\start-all.ps1 -Minimal   (only what the sensor needs)
#
# Each service opens in its own window (the window title is the service name).
# Close a window to stop that service. Stop the database with:  docker compose -f infra\docker-compose.yml stop

param(
    [switch]$Minimal,     # Identity + Sensor + Garden + Notification only (lighter on RAM)
    [switch]$NoApp        # do not start the Expo app
)

$root = $PSScriptRoot
Set-Location $root

function Ok($text)   { Write-Host "  OK  $text" -ForegroundColor Green }
function Fail($text) { Write-Host "  XX  $text" -ForegroundColor Red; exit 1 }

# ----- 1. Docker -----
Write-Host "== Database and message queue (Docker) ==" -ForegroundColor Cyan
docker info *> $null
if ($LASTEXITCODE -ne 0) { Fail "Docker Desktop is not running. Open it, wait for 'Engine running', then run this script again." }
if (-not (Test-Path (Join-Path $root "infra\.env"))) { Fail "infra/.env is missing. Run dev-setup.ps1 first." }

docker compose -f "$root\infra\docker-compose.yml" up -d
if ($LASTEXITCODE -ne 0) { Fail "docker compose up failed - see the message above" }

# Wait until Postgres accepts connections (services crash at start if it is not ready)
$ready = $false
for ($i = 0; $i -lt 30; $i++) {
    docker exec treeo-postgres pg_isready -q *> $null
    if ($LASTEXITCODE -eq 0) { $ready = $true; break }
    Start-Sleep 1
}
if (-not $ready) { Fail "Postgres did not become ready in 30 s (docker logs treeo-postgres)" }
Ok "Postgres and RabbitMQ are running"

# ----- 2. Build once (services start with --no-build so they do not fight over the same files) -----
Write-Host "== Building ==" -ForegroundColor Cyan
dotnet build "$root\TreeO.slnx" --nologo -v quiet
if ($LASTEXITCODE -ne 0) { Fail "build failed - see the errors above" }
Ok "build succeeded"

# ----- 3. Services -----
Write-Host "== Starting services ==" -ForegroundColor Cyan
$services = [ordered]@{
    "identity\Identity.Api"         = 5101
    "sensor\Sensor.Api"             = 5182
    "garden\Garden.Api"             = 5103
    "notification\Notification.Api" = 5105
}
if (-not $Minimal) {
    $services["forum\Forum.Api"]               = 5107
    $services["reminder\Reminder.Api"]         = 5104
    $services["ai-assistant\AiAssistant.Api"]  = 5106
}

foreach ($name in $services.Keys) {
    $dir = Join-Path $root "services\$name"
    $command = "`$host.UI.RawUI.WindowTitle = '$name'; Set-Location '$dir'; dotnet run --no-build"
    Start-Process powershell -ArgumentList "-NoExit", "-Command", $command
    Start-Sleep 2
}

if (-not $NoApp) {
    $appDir = Join-Path $root "frontend\mobile"
    Start-Process powershell -ArgumentList "-NoExit", "-Command", "`$host.UI.RawUI.WindowTitle = 'app'; Set-Location '$appDir'; npx.cmd expo start --web"
}

# ----- 4. Health check -----
Write-Host "== Waiting for the services (up to 60 s) ==" -ForegroundColor Cyan
$pending = [System.Collections.ArrayList]@($services.Keys)
for ($i = 0; $i -lt 30 -and $pending.Count -gt 0; $i++) {
    Start-Sleep 2
    foreach ($name in @($pending)) {
        try {
            Invoke-RestMethod "http://127.0.0.1:$($services[$name])/health" -TimeoutSec 2 | Out-Null
            Ok "$name (port $($services[$name]))"
            $pending.Remove($name)
        } catch { }
    }
}
foreach ($name in $pending) {
    Write-Host "  XX  $name (port $($services[$name])) did not start - look at its window for the first red line" -ForegroundColor Red
}

$ip = (Get-NetIPAddress -AddressFamily IPv4 -InterfaceAlias "Wi-Fi" -ErrorAction SilentlyContinue | Select-Object -First 1).IPAddress
Write-Host ""
if ($ip) { Write-Host "This laptop's Wi-Fi IP: $ip  ->  config.h must have SERVER_URL ""http://$($ip):5182""" -ForegroundColor Cyan }
Write-Host "App: http://localhost:8081" -ForegroundColor Cyan
