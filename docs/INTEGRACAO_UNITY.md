# Integração Unity ↔ Python (MQTT)

## 1. Pré-requisitos

- Unity **6000.4.7f1** (mesma versão dos seus projetos VR)
- Broker **Mosquitto** em `localhost:1883`
- Python: simulação em `SimulacaoPython/`

## 2. Abrir o projeto Unity

1. Unity Hub → **Open** → `D:\Jogos\Unity\Gêmeo Digital Grua\Unity_GemeoGrua`
2. Aguarde importar pacotes (Newtonsoft, MQTTnet.dll)
3. Menu **Gêmeo Digital → Configurar cena de teste**
4. Salve a cena (`Ctrl+S`) em `Assets/Scenes/GemeoGrua.unity`

## 3. Rodar ponta a ponta

**Terminal 1 – Broker** (instalar/iniciar):

```powershell
cd "D:\Jogos\Unity\Gêmeo Digital Grua\Scripts"
.\instalar_mosquitto.ps1
```

Ver também `Docs/MOSQUITTO.md`.

**Terminal 2 – Simulação Python:**

```powershell
cd "D:\Jogos\Unity\Gêmeo Digital Grua\SimulacaoPython"
python run_simulacao.py --demo
```

**Unity:**

1. Pressione **Play**
2. `PlantaSceneBuilder` cria 12 reatores + grua
3. `MqttTwinClient` conecta em `localhost:1883`
4. `DigitalTwinController` atualiza níveis e move a grua

## 4. Arquitetura dos scripts

| Script | Função |
|--------|--------|
| `MqttTwinClient` | Conecta e assina tópicos MQTT |
| `DigitalTwinController` | Fila thread-safe → atualiza views |
| `ReatorView` / `GruaView` | Visual 3D + labels |
| `PlantaSceneBuilder` | Gera cena procedural |
| `PlantaLayout` | Posições iguais ao Python |

## 5. Tópicos MQTT

- `fabrica/quimica/reator/+/telemetria`
- `fabrica/quimica/grua/telemetria`

## 6. Problemas comuns

| Sintoma | Solução |
|---------|---------|
| Unity não conecta | Verifique Mosquitto; host/porta no `MqttTwinClient` |
| Cena estática | Python rodando **sem** `--sem-mqtt` |
| Erro MQTTnet | Reimporte `Assets/Plugins/MQTTnet/MQTTnet.dll` |
| Labels pequenos | Ajuste `characterSize` em `PlantaLabel3D.cs` |

## 7. Próximo passo: VR

Copie XR Origin dos projetos `JardimVR` para esta cena e desative a câmera automática do `PlantaSceneBuilder`.
