# Aplica pilha de metal (GLTF) nos pontos de abastecimento via Unity batch.
# Feche o Unity Editor antes de executar.

$Unity = "D:\Jogos\Unity\Editor\6000.4.7f1\Editor\Unity.exe"
$Project = Join-Path $PSScriptRoot "..\Unity_GemeoGrua"
$LogDir = Join-Path $Project "Logs"
New-Item -ItemType Directory -Force -Path $LogDir | Out-Null

& $Unity `
    -batchmode `
    -nographics `
    -projectPath $Project `
    -executeMethod GemeoDigital.Editor.GemeoDigitalPrefabSetup.AplicarPilhaMetalAbastecimentoBatch `
    -logFile (Join-Path $LogDir "pilha_metal.log") `
    -quit

if ($LASTEXITCODE -ne 0) {
    Write-Host "Falha (codigo $LASTEXITCODE). Verifique se o Unity Editor esta fechado."
    Write-Host "Log: $(Join-Path $LogDir 'pilha_metal.log')"
    exit $LASTEXITCODE
}

Write-Host "Pilha de metal aplicada. Abra a cena Cena_Grua.unity no Unity."
