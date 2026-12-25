$ErrorActionPreference = "Stop"
Set-Location (Split-Path $PSScriptRoot)
$admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $admin) { throw "Right click start-windows.bat and choose 'Run as administrator'." }

docker compose -f docker-compose.windows.yml up -d --build
if ($LASTEXITCODE -ne 0) { throw "Docker failed. Is Docker Desktop running?" }

$ver = "nginx-1.28.0"
if (-not (Test-Path "tools\$ver\nginx.exe")) {
    New-Item -ItemType Directory -Force tools | Out-Null
    [Net.ServicePointManager]::SecurityProtocol = "Tls12"
    Invoke-WebRequest "https://nginx.org/download/$ver.zip" -OutFile tools\nginx.zip -UseBasicParsing
    Expand-Archive tools\nginx.zip tools -Force
}

$ip = (Get-NetIPConfiguration | Where-Object { $_.IPv4DefaultGateway -and $_.NetAdapter.Status -eq "Up" } | Select-Object -First 1).IPv4Address.IPAddress
if (-not $ip) { throw "No network connection found." }
$subnet = ($ip -replace '\.\d+$', '.0') + "/24"

$conf = (Get-Content nginx\nginx.conf -Raw -Encoding UTF8).Replace("192.168.4.0/24", $subnet)
[IO.File]::WriteAllText("$PWD\tools\$ver\conf\loyalty.conf", $conf)
[IO.File]::WriteAllText("$PWD\tools\$ver\conf\nginx.conf", "events {}`nhttp { include loyalty.conf; }`n")

Get-Process nginx -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Process "$PWD\tools\$ver\nginx.exe" -WorkingDirectory "$PWD\tools\$ver" -WindowStyle Hidden
Start-Sleep 2
if (-not (Get-Process nginx -ErrorAction SilentlyContinue)) { throw "nginx did not start. Port 80 busy? See tools\$ver\logs\error.log" }

if (-not (Get-NetFirewallRule -DisplayName "Loyalty HTTP" -ErrorAction SilentlyContinue)) {
    New-NetFirewallRule -DisplayName "Loyalty HTTP" -Direction Inbound -Protocol TCP -LocalPort 80 -Action Allow | Out-Null
}
Write-Host "`nAdmin panel (this PC): http://127.0.0.1"
Write-Host "Phone (same Wi-Fi):    http://$ip"
Start-Sleep 5
Start-Process "http://127.0.0.1"
