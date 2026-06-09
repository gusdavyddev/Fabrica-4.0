from __future__ import annotations

import json
import logging
import queue
from typing import Any, Generator

from gemeo_digital.config import MqttConfig
from gemeo_digital.mqtt_topics import (
    topico_reator,
    TOPICO_GRUA_TELEMETRIA,
    TOPICO_GRUA_COMANDO,
)
from gemeo_digital.models.grua import ComandoGrua
from gemeo_digital.models.planta import PlantaQuimica

logger = logging.getLogger(__name__)


class MqttPublisher:
    """Publica telemetria simulada e escuta comandos externos."""

    def __init__(self, config: MqttConfig) -> None:
        self._config = config
        self._client = None
        self._conectado = False
        self._fila_comandos: queue.Queue[ComandoGrua] = queue.Queue()

    @property
    def conectado(self) -> bool:
        return self._conectado

    def obter_comandos(self) -> Generator[ComandoGrua, None, None]:
        """Consome todos os comandos da fila."""
        while not self._fila_comandos.empty():
            try:
                yield self._fila_comandos.get_nowait()
            except queue.Empty:
                break

    def conectar(self) -> bool:
        if not self._config.enabled:
            logger.info("MQTT desabilitado; telemetria apenas local.")
            return False

        try:
            import paho.mqtt.client as mqtt
        except ImportError:
            logger.warning("paho-mqtt não instalado. Execute: pip install -r requirements.txt")
            return False

        self._client = mqtt.Client(
            mqtt.CallbackAPIVersion.VERSION2,
            client_id=self._config.client_id,
        )

        def on_connect(client, userdata, flags, reason_code, properties=None):
            if reason_code == 0:
                self._conectado = True
                client.subscribe(TOPICO_GRUA_COMANDO, qos=1)
                logger.info("MQTT conectado em %s:%s (escutando %s)", self._config.host, self._config.port, TOPICO_GRUA_COMANDO)
            else:
                logger.error("Falha MQTT: %s", reason_code)

        def on_message(client, userdata, msg):
            try:
                payload = json.loads(msg.payload.decode("utf-8"))
                cmd = ComandoGrua(
                    acao=payload.get("acao", ""),
                    destino_reator=payload.get("destino_reator", 0),
                    quantidade_solicitada_kg=payload.get("quantidade_solicitada_kg", 0.0),
                )
                self._fila_comandos.put(cmd)
                logger.debug("Comando recebido via MQTT: %s", cmd)
            except Exception as e:
                logger.error("Erro ao decodificar comando: %s", e)

        self._client.on_connect = on_connect
        self._client.on_message = on_message

        try:
            self._client.connect(self._config.host, self._config.port, self._config.keepalive)
            self._client.loop_start()
            import time
            for _ in range(20):
                if self._conectado:
                    return True
                time.sleep(0.1)
            logger.warning("MQTT: timeout aguardando conexão.")
            return self._conectado
        except OSError as exc:
            logger.warning("Broker MQTT indisponível (%s). Simulação continua sem publicar.", exc)
            self._client = None
            return False

    def desconectar(self) -> None:
        if self._client is not None:
            self._client.loop_stop()
            self._client.disconnect()
            self._client = None
        self._conectado = False

    def publicar_planta(self, planta: PlantaQuimica) -> None:
        for reator in planta.lista_reatores():
            self._publicar(topico_reator(reator.reator_id), reator.to_telemetria())
        self._publicar(
            TOPICO_GRUA_TELEMETRIA,
            planta.grua.to_telemetria(planta.lista_reatores(), planta.pilhas_abastecimento),
        )

    def publicar_comando_grua(self, comando: ComandoGrua) -> None:
        self._publicar(
            TOPICO_GRUA_COMANDO,
            {
                "acao": comando.acao,
                "destino_reator": comando.destino_reator,
                "quantidade_solicitada_kg": comando.quantidade_solicitada_kg,
            },
        )

    def _publicar(self, topico: str, payload: dict[str, Any]) -> None:
        if self._client is None or not self._conectado:
            return
        self._client.publish(topico, json.dumps(payload), qos=1)
