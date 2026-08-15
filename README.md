# Fabrica 4.0 - Gemeo Digital VR

Projeto desenvolvido para o desafio ExpoVerse: uma experiencia 3D navegavel de uma planta industrial a ceu aberto, com foco em gemeo digital, simulacao de reatores e operacao de uma grua de abastecimento.

## Proposta

A solucao representa uma fabrica quimica em Unity, permitindo navegar pelo ambiente em primeira pessoa, visualizar reatores, pontos de abastecimento, grua e elementos de contexto industrial. O projeto tambem possui uma simulacao Python que publica dados via MQTT para alimentar o gemeo digital.

## Experiencia criada

- Ambiente 3D industrial navegavel.
- Movimento em desktop com camera em primeira pessoa.
- Preparacao para XR/VR com Oculus/OpenXR.
- Reatores com labels e estados visuais.
- Grua com simulacao de movimento entre pontos de abastecimento e reatores.
- Pontos de abastecimento com colisao e objetos de cena.
- Limites de mapa e painel visual de fundo para dar sensacao de continuidade.
- Simulador Python publicando telemetria MQTT.

## Tecnologias utilizadas

- Unity 6000.4.7f1
- C#
- Unity Input System
- Unity XR Management
- Oculus XR Plugin
- OpenXR
- Python 3
- MQTT / Mosquitto
- MQTTnet
- glTFast

## Estrutura do repositorio

```text
assets/                 Assets gerais do template.
docs/                   Documentacao complementar.
models/                 Pasta reservada para modelos externos avulsos.
mqtt/                   Configuracao do broker MQTT.
public/                 Pasta publica do template.
scenes/                 Pasta reservada para cenas externas ao Unity.
scripts/                Scripts auxiliares de automacao.
src/
  main.js               Arquivo original do template.
  simulation/           Simulacao Python da fabrica.
  unity/
    Unity_GemeoGrua/    Projeto Unity completo.
textures/               Pasta reservada para texturas avulsas.
```

## Como abrir a experiencia no Unity

1. Instale o Unity `6000.4.7f1`.
2. Abra o Unity Hub.
3. Clique em `Add project from disk`.
4. Selecione:

```text
src/unity/Unity_GemeoGrua
```

5. Aguarde o Package Manager restaurar os pacotes.
6. Abra a cena:

```text
Assets/_Project/GemeoDigital/Scenes/Cena_Grua.unity
```

7. Clique em `Play`.

## Como navegar

No modo desktop:

- `W`, `A`, `S`, `D`: mover o personagem.
- Mouse: olhar ao redor.
- `Shift`: correr.
- `Esc`: liberar o cursor.
- Clique na Game View para capturar o cursor novamente.
- `Tab`: Menu

## Como rodar a simulacao MQTT

Instale as dependencias Python:

```bash
cd src/simulation
pip install -r requirements.txt
```

Execute a simulacao:

```bash
python run_simulacao.py
```

Para usar Mosquitto local, consulte:

```text
docs/MOSQUITTO.md
```

## Build funcional

O projeto Unity esta versionado com os arquivos necessarios para gerar uma build desktop, VR ou WebGL a partir da cena principal. Para gerar uma build:

1. Abra `src/unity/Unity_GemeoGrua` no Unity.
2. Acesse `File > Build Profiles`.
3. Selecione a plataforma desejada.
4. Adicione a cena `Cena_Grua.unity`.
5. Clique em `Build`.

Observacao: builds binarios nao foram incluidos no repositorio para evitar arquivos pesados. A versao funcional pode ser executada diretamente pelo Editor Unity.

## Demonstracao navegavel

Fluxo recomendado para avaliacao:

1. Abrir a cena `Cena_Grua.unity`.
2. Entrar em Play Mode.
3. Caminhar pelo ambiente industrial.
4. Observar reatores, pontos de abastecimento e grua.
5. Executar a simulacao Python para alimentar dados via MQTT.
6. Verificar os labels e indicadores visuais da planta.

## Evidencias de funcionamento

As evidencias e instrucoes complementares estao em:

```text
docs/EVIDENCIAS.md
docs/INTEGRACAO_UNITY.md
docs/MOSQUITTO.md
docs/MODELOS_3D.md
docs/CREDITOS_3D.md
```

## Equipe

- Gustavo Davyd

## Licenca

Este repositorio mantem a licenca original do template em `LICENSE`.
