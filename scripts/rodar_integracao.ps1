# Inicia simulação Python com MQTT (broker Mosquitto deve estar ativo em localhost:1883)
$pythonDir = Join-Path $PSScriptRoot "..\SimulacaoPython"
Set-Location $pythonDir
Write-Host "Iniciando simulacao Python (--demo)..." -ForegroundColor Cyan
python run_simulacao.py --demo
