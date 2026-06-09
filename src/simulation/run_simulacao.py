#!/usr/bin/env python3
"""
Executa a modelagem genérica: 12 reatores + grua + telemetria MQTT + cérebro.

Uso:
  cd SimulacaoPython
  pip install -r requirements.txt
  python run_simulacao.py

Sem broker MQTT a simulação roda igual; só não publica na rede.
Opcional: python run_simulacao.py --sem-mqtt --ticks 120
"""

from __future__ import annotations

import argparse
import logging
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent
if str(ROOT) not in sys.path:
    sys.path.insert(0, str(ROOT))

from gemeo_digital.config import MqttConfig, SimulacaoConfig
from gemeo_digital.simulacao.motor import MotorSimulacao


def main() -> None:
    parser = argparse.ArgumentParser(description="Gêmeo digital — simulação genérica da planta")
    parser.add_argument("--host", default="localhost", help="Broker MQTT")
    parser.add_argument("--port", type=int, default=1883, help="Porta MQTT")
    parser.add_argument("--sem-mqtt", action="store_true", help="Desliga publicação MQTT")
    parser.add_argument("--ticks", type=int, default=None, help="Número máximo de passos")
    parser.add_argument("--duracao", type=float, default=None, help="Duração em segundos")
    parser.add_argument("-v", "--verbose", action="store_true", help="Log detalhado")
    parser.add_argument(
        "--demo",
        action="store_true",
        help="Inicia reatores 3 e 7 em nível crítico para testar a grua",
    )
    args = parser.parse_args()

    logging.basicConfig(
        level=logging.DEBUG if args.verbose else logging.INFO,
        format="%(asctime)s [%(levelname)s] %(message)s",
        datefmt="%H:%M:%S",
    )

    mqtt = MqttConfig(host=args.host, port=args.port, enabled=not args.sem_mqtt)
    config = SimulacaoConfig(mqtt=mqtt)
    motor = MotorSimulacao(config=config)
    if args.demo:
        motor.planta.definir_niveis_demo([3, 7], nivel_pct=15.0)

    logging.info("Iniciando planta com %d reatores (simulação genérica).", config.num_reatores)
    motor.executar(duracao_s=args.duracao, max_ticks=args.ticks)


if __name__ == "__main__":
    main()
