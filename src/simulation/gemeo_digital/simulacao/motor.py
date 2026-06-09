from __future__ import annotations

import logging
import time
from dataclasses import dataclass, field

from gemeo_digital.cerebro import CerebroDigitalTwin
from gemeo_digital.config import SimulacaoConfig, DEFAULT_CONFIG
from gemeo_digital.models.planta import PlantaQuimica
from gemeo_digital.mqtt.publisher import MqttPublisher

logger = logging.getLogger(__name__)


@dataclass
class MotorSimulacao:
    """Loop principal: física genérica + telemetria MQTT + cérebro."""

    config: SimulacaoConfig = field(default_factory=lambda: DEFAULT_CONFIG)
    planta: PlantaQuimica | None = None
    publisher: MqttPublisher = field(init=False)
    cerebro: CerebroDigitalTwin = field(init=False)
    _tick: int = 0

    def __post_init__(self) -> None:
        if self.planta is None:
            self.planta = PlantaQuimica.criar_padrao(self.config)
        self.publisher = MqttPublisher(self.config.mqtt)
        self.cerebro = CerebroDigitalTwin(self.config)

    def iniciar(self) -> None:
        self.publisher.conectar()
        if self.publisher.conectado:
            self.cerebro.vincular_publisher(self.publisher)

    def parar(self) -> None:
        self.publisher.desconectar()

    def passo(self) -> None:
        self.planta.tick()
        
        # Processa comandos externos recebidos via MQTT
        if self.publisher.conectado:
            for cmd in self.publisher.obter_comandos():
                if cmd.acao == "alimentar_reator":
                    sucesso = self.planta.aplicar_comando_grua(cmd)
                    if sucesso:
                        logger.info("Comando externo aceito: %s", cmd)
                    else:
                        # Se for um echo do nosso próprio comando, ignoramos sem warning
                        ativo = self.planta.grua._comando_ativo
                        if ativo is not None and ativo.destino_reator == cmd.destino_reator and ativo.quantidade_solicitada_kg == cmd.quantidade_solicitada_kg:
                            pass
                        else:
                            logger.warning("Comando externo recusado (grua ocupada/inválido): %s", cmd)
                        
        self.cerebro.tick(self.planta)
        self.publisher.publicar_planta(self.planta)
        self._tick += 1

    def executar(
        self,
        duracao_s: float | None = None,
        max_ticks: int | None = None,
        log_intervalo_ticks: int = 10,
    ) -> None:
        self.iniciar()
        inicio = time.monotonic()
        ticks = 0

        try:
            while True:
                self.passo()

                if self._tick % log_intervalo_ticks == 0:
                    self._log_resumo()

                ticks += 1
                if max_ticks is not None and ticks >= max_ticks:
                    break
                if duracao_s is not None and (time.monotonic() - inicio) >= duracao_s:
                    break

                time.sleep(self.config.intervalo_tick_s)
        except KeyboardInterrupt:
            logger.info("Simulação interrompida pelo usuário.")
        finally:
            self.parar()

    def _log_resumo(self) -> None:
        criticos = sum(1 for r in self.planta.lista_reatores() if r.precisa_abastecimento())
        g = self.planta.grua
        logger.info(
            "t=%.0fs | grua=%s | críticos=%d/12 | pos=(%.1f, %.1f)",
            self.planta.tempo_simulado_s,
            g.status.value,
            criticos,
            g.posicao_x,
            g.posicao_y,
        )
