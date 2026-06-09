from __future__ import annotations

import logging
from dataclasses import dataclass, field
from typing import TYPE_CHECKING

from gemeo_digital.config import SimulacaoConfig, DEFAULT_CONFIG
from gemeo_digital.models.grua import ComandoGrua

if TYPE_CHECKING:
    from gemeo_digital.mqtt.publisher import MqttPublisher
from gemeo_digital.models.planta import PlantaQuimica
from gemeo_digital.models.reator import Reator

logger = logging.getLogger(__name__)


@dataclass
class CerebroDigitalTwin:
    """Lógica de decisão: escolhe reator crítico e ordena abastecimento pela grua."""

    config: SimulacaoConfig = field(default_factory=lambda: DEFAULT_CONFIG)
    _publisher: MqttPublisher | None = field(default=None, repr=False)

    def vincular_publisher(self, publisher: MqttPublisher | None) -> None:
        self._publisher = publisher

    def tick(self, planta: PlantaQuimica) -> ComandoGrua | None:
        if not planta.grua.disponivel():
            return None

        candidato = self._selecionar_reator_prioritario(planta.lista_reatores())
        if candidato is None:
            return None

        kg_necessario = candidato.kg_para_nivel_alvo(self.config.nivel_alvo_abastecimento)
        if kg_necessario < 1.0:
            return None

        quantidade = min(kg_necessario, self.config.quantidade_padrao_abastecimento_kg)
        comando = ComandoGrua(
            acao="alimentar_reator",
            destino_reator=candidato.reator_id,
            quantidade_solicitada_kg=round(quantidade, 1),
        )

        if planta.aplicar_comando_grua(comando):
            if self._publisher is not None:
                self._publisher.publicar_comando_grua(comando)
            logger.info(
                "Comando grua: reator %02d, %.0f kg",
                comando.destino_reator,
                comando.quantidade_solicitada_kg,
            )
            return comando

        return None

    def _selecionar_reator_prioritario(self, reatores: list[Reator]) -> Reator | None:
        criticos = [r for r in reatores if r.precisa_abastecimento()]
        if not criticos:
            return None
        return min(criticos, key=lambda r: r.nivel_percentual)
