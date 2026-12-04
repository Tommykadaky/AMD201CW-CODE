# TreeO - open the app in the browser for a quick try.
#
# Double-click tools\start-app.cmd.
#   1. points frontend/mobile/.env at this computer (localhost; -Phone uses the Wi-Fi IP)
#   2. starts the services if they are not running (Docker, all services)
#   3. (re)starts the Expo web app with a clean cache so it picks up the new .env

param([switch]$Phone)

$root = Split-Path $PSScriptRoot -Parent
Set-Location $root

function Healthy($port) {
    try { Invoke-RestMethod "http://127.0.0.1:$port/health" -TimeoutSec 2 | Out-Null; return $true } catch { return $false }
}

# ----- 1. Point .env at this computer -----
# The services only listen on localhost (only Sensor listens on the network for the ESP32),
# so the web app on this computer must use localhost. Pass -Phone to use the Wi-Fi IP instead
# (the services must then be started with --urls http://0.0.0.0:<port> to accept the phone).
$ip = "localhost"
if ($Phone) {
    foreach ($alias in "Wi-Fi", "Ethernet") {
        $found = (Get-NetIPAddress -AddressFamily IPv4 -InterfaceAlias $alias -ErrorAction SilentlyContinue |
            Where-Object { $_.IPAddress -notlike "169.254.*" } | Select-Object -First 1).IPAddress
        if ($found) { $ip = $found; break }
    }
}
$envFile = Join-Path $root "frontend\mobile\.env"
if (Test-Path $envFile) {
    $lines = Get-Content $envFile | ForEach-Object {
        if ($_ -match '^(EXPO_PUBLIC_[A-Z_]+_URL)=http://[^:/]+(:\d+.*)$') { "$($Matches[1])=http://$ip$($Matches[2])" } else { $_ }
    }
    Set-Content -Path $envFile -Value $lines
    Write-Host "App now uses http://$($ip):<port> for the services" -ForegroundColor Cyan
}

# ----- 2. Services -----
if (-not ((Healthy 5101) -and (Healthy 5106) -and (Healthy 5103))) {
    docker info *> $null
    if ($LASTEXITCODE -ne 0) {
        $dockerApp = Join-Path $env:LOCALAPPDATA "Programs\DockerDesktop\Docker Desktop.exe"
        if (-not (Test-Path $dockerApp)) { $dockerApp = Join-Path $env:ProgramFiles "Docker\Docker\Docker Desktop.exe" }
        if (Test-Path $dockerApp) { Write-Host "Starting Docker Desktop..."; Start-Process $dockerApp }
        for ($i = 0; $i -lt 60; $i++) { Start-Sleep 3; docker info *> $null; if ($LASTEXITCODE -eq 0) { break } }
    }
    & powershell -ExecutionPolicy Bypass -File (Join-Path $root "start-all.ps1") -NoApp
}

# ----- 3. Expo web app (restart it so the new .env is used) -----
Get-CimInstance Win32_Process -Filter "Name='node.exe'" -ErrorAction SilentlyContinue |
    Where-Object { $_.CommandLine -match 'expo' -and $_.CommandLine -match 'start' } |
    ForEach-Object { Write-Host "  stopping the old Expo process"; Stop-Process -Id $_.ProcessId -Force }
$appDir = Join-Path $root "frontend\mobile"
Start-Process powershell -ArgumentList "-NoExit", "-Command", "`$host.UI.RawUI.WindowTitle = 'app'; Set-Location '$appDir'; npx.cmd expo start --web -c"

Write-Host "`nThe app opens at http://localhost:8081 (give Metro about a minute)." -ForegroundColor Green
Start-Sleep 5
