# Evidencias de funcionamento

Este documento reune o material de demonstracao exigido pela entrega do desafio.

## O que demonstrar

1. Ambiente 3D industrial navegavel em primeira pessoa.
2. Reatores com indicadores visuais de nivel.
3. Grua animada entre pontos de abastecimento e reatores.
4. Simulacao Python publicando telemetria via MQTT.
5. Painel de controle do player para ajustar velocidade da grua e forcar abastecimento.

## Fluxo de teste recomendado

### Passo 1 — Unity

1. Abra `src/unity/Unity_GemeoGrua` no Unity `6000.4.7f1`.
2. Carregue `Assets/_Project/GemeoDigital/Scenes/Cena_Grua.unity`.
3. Clique em **Play**.
4. Use `WASD` + mouse para caminhar pela planta.

### Passo 2 — Simulacao MQTT

Em outro terminal:

```bash
cd src/simulation
pip install -r requirements.txt
python run_simulacao.py --demo
```

### Passo 3 — Integracao completa

No Windows, com Mosquitto instalado:

```powershell
cd scripts
.\rodar_integracao.ps1
```

## Capturas e videos

Coloque nesta pasta ou em `assets/screenshots/`:

- Print da planta em Play Mode.
- Print do painel de controle da grua.
- Print da simulacao Python no terminal.
- Video curto (30–90 s) mostrando navegacao + grua em movimento.

Arquivo sugerido para video: `assets/demo.mp4`

## Screenshots incluidas

- `assets/screenshots/planta_industrial_01.png` — vista da planta com reatores, grua e pontos de abastecimento.

## Build funcional

A build pode ser gerada no Unity via **File > Build Profiles**. A versao funcional principal e executada diretamente no Editor, conforme descrito no `README.md`.
