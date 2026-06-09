from __future__ import annotations

import random
from dataclasses import dataclass, field
from enum import Enum
from typing import Any


class StatusAlerta(str, Enum):
    NORMAL = "normal"
    ATENCAO = "atencao"
    CRITICO = "critico"


@dataclass
class Reator:
    """Reator químico com consumo simulado de metal (nível em %)."""

    reator_id: int
    posicao_x: float
    posicao_y: float
    capacidade_kg: float = 5000.0
    nivel_percentual: float = 70.0
    taxa_consumo_pct_por_h: float = 4.0
    nivel_critico_pct: float = 20.0
    nivel_atencao_pct: float = 35.0
    _variacao_consumo: float = field(default_factory=lambda: random.uniform(0.85, 1.15))

    def peso_restante_kg(self) -> float:
        return self.capacidade_kg * (self.nivel_percentual / 100.0)

    def status_alerta(self) -> StatusAlerta:
        if self.nivel_percentual < self.nivel_critico_pct:
            return StatusAlerta.CRITICO
        if self.nivel_percentual < self.nivel_atencao_pct:
            return StatusAlerta.ATENCAO
        return StatusAlerta.NORMAL

    def precisa_abastecimento(self) -> bool:
        return self.status_alerta() == StatusAlerta.CRITICO

    def kg_para_nivel_alvo(self, nivel_alvo_pct: float) -> float:
        atual_kg = self.peso_restante_kg()
        alvo_kg = self.capacidade_kg * (nivel_alvo_pct / 100.0)
        return max(0.0, alvo_kg - atual_kg)

    def tick(self, delta_s: float) -> None:
        """Simula consumo químico contínuo (decaimento do nível)."""
        taxa_por_s = (self.taxa_consumo_pct_por_h / 3600.0) * self._variacao_consumo
        self.nivel_percentual = max(0.0, self.nivel_percentual - taxa_por_s * delta_s)

    def adicionar_metal_kg(self, massa_kg: float) -> float:
        """Descarrega metal no reator; retorna massa efetivamente aceita."""
        espaco_kg = self.capacidade_kg - self.peso_restante_kg()
        aceito = min(massa_kg, max(0.0, espaco_kg))
        if aceito <= 0:
            return 0.0
        self.nivel_percentual = min(
            100.0,
            ((self.peso_restante_kg() + aceito) / self.capacidade_kg) * 100.0,
        )
        return aceito

    def to_telemetria(self) -> dict[str, Any]:
        return {
            "reator_id": self.reator_id,
            "nivel_percentual": round(self.nivel_percentual, 2),
            "status_alerta": self.status_alerta().value,
            "peso_material_restante_kg": round(self.peso_restante_kg(), 1),
            "posicao_x_y": [self.posicao_x, self.posicao_y],
        }
