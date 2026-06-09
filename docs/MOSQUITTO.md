# Mosquitto MQTT (Windows)

## Instalação rápida

No PowerShell, na pasta do projeto:

```powershell
cd "D:\Jogos\Unity\Gêmeo Digital Grua\Scripts"
Set-ExecutionPolicy -Scope Process Bypass
.\instalar_mosquitto.ps1
```

O script tenta `winget install EclipseFoundation.Mosquitto` e inicia o broker na porta **1883**.

## Instalação manual

1. Baixe o instalador: https://mosquitto.org/download/
2. Instale (marque “Service” se quiser iniciar com o Windows).
3. Abra terminal como administrador (opcional) e rode:

```powershell
cd "D:\Jogos\Unity\Gêmeo Digital Grua\Mqtt"
& "C:\Program Files\mosquitto\mosquitto.exe" -c mosquitto.conf -v
```

## Testar se está funcionando

**Terminal 1** – broker (se o script não tiver aberto janela):

```powershell
& "C:\Program Files\mosquitto\mosquitto.exe" -c "D:\Jogos\Unity\Gêmeo Digital Grua\Mqtt\mosquitto.conf" -v
```

**Terminal 2** – simulação Python:

```powershell
cd "D:\Jogos\Unity\Gêmeo Digital Grua\SimulacaoPython"
python run_simulacao.py --demo
```

**Unity** – Play. O HUD deve mostrar **MQTT: conectado**.

## Ferramenta visual (opcional)

- **MQTTX**: https://mqttx.app/  
  Conecte em `mqtt://localhost:1883` e assine `fabrica/quimica/#`.

## Problemas comuns

| Problema | Solução |
|----------|---------|
| Porta 1883 em uso | Feche outro Mosquitto ou altere `listener` no `.conf` |
| Unity não conecta | Confirme Python sem `--sem-mqtt` e firewall liberando localhost |
| `mosquitto` não reconhecido | Use caminho completo em `C:\Program Files\mosquitto\` |
