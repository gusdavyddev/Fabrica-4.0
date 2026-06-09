# Instala e inicia o Mosquitto MQTT no Windows (broker local para o gêmeo digital).
# Execute no PowerShell:  Set-ExecutionPolicy -Scope Process Bypass; .\instalar_mosquitto.ps1

$ErrorActionPreference = "Stop"

Write-Host "=== Mosquitto MQTT - instalacao ===" -ForegroundColor Cyan

function Test-Mosquitto {
    $exe = Get-Command mosquitto -ErrorAction SilentlyContinue
    if ($exe) { return $exe.Source }
    $padrao = "C:\Program Files\mosquitto\mosquitto.exe"
    if (Test-Path $padrao) { return $padrao }
    return $null
}

$mosquitto = Test-Mosquitto
if (-not $mosquitto) {
    Write-Host "Mosquitto nao encontrado. Tentando instalar via winget..." -ForegroundColor Yellow
    $winget = Get-Command winget -ErrorAction SilentlyContinue
    if ($winget) {
        winget install --id EclipseFoundation.Mosquitto -e --accept-package-agreements --accept-source-agreements
        $mosquitto = Test-Mosquitto
    }
}

if (-not $mosquitto) {
    Write-Host ""
    Write-Host "Instalacao automatica falhou. Opcoes manuais:" -ForegroundColor Red
    Write-Host "  1) winget install EclipseFoundation.Mosquitto"
    Write-Host "  2) https://mosquitto.org/download/  (instalador Windows x64)"
    Write-Host "  3) choco install mosquitto   (se tiver Chocolatey)"
    Write-Host ""
    Write-Host "Depois de instalar, rode este script novamente." -ForegroundColor Yellow
    exit 1
}

Write-Host "Mosquitto: $mosquitto" -ForegroundColor Green

$configDir = Join-Path $PSScriptRoot "..\Mqtt"
$configFile = Join-Path $configDir "mosquitto.conf"
if (-not (Test-Path $configDir)) { New-Item -ItemType Directory -Path $configDir | Out-Null }

if (-not (Test-Path $configFile)) {
    @"
# Broker local - gêmeo digital (sem autenticacao, apenas desenvolvimento)
listener 1883
allow_anonymous true
persistence false
log_dest stdout
"@ | Set-Content -Path $configFile -Encoding UTF8
    Write-Host "Config criado: $configFile"
}

$proc = Get-Process mosquitto -ErrorAction SilentlyContinue
if ($proc) {
    Write-Host "Mosquitto ja esta em execucao (PID $($proc.Id))." -ForegroundColor Green
} else {
    Write-Host "Iniciando broker na porta 1883..." -ForegroundColor Cyan
    Start-Process -FilePath $mosquitto -ArgumentList "-c `"$configFile`" -v" -WindowStyle Normal
    Start-Sleep -Seconds 2
}

Write-Host ""
Write-Host "Pronto. Teste com:" -ForegroundColor Green
Write-Host "  cd SimulacaoPython"
Write-Host "  python run_simulacao.py --demo"
Write-Host ""
Write-Host "Depois pressione Play no Unity." -ForegroundColor Green
