from __future__ import annotations

import math
from dataclasses import dataclass, field
from enum import Enum
from typing import Any, TYPE_CHECKING

from gemeo_digital.layout_relogio import escolher_ponto_abastecimento

if TYPE_CHECKING:
    from .reator import Reator


class StatusGrua(str, Enum):
    DISPONIVEL = "disponivel"
    MOVENDO = "movendo"
    CARREGANDO = "carregando"
    DESCARREGANDO = "descarregando"


class DestinoMovimento(str, Enum):
    REPOUSO = "repouso"
    ABASTECIMENTO = "abastecimento"
    REATOR = "reator"


@dataclass
class ComandoGrua:
    acao: str
    destino_reator: int
    quantidade_solicitada_kg: float


def _normalizar_delta_angular(graus: float) -> float:
    while graus > 180.0:
        graus -= 360.0
    while graus < -180.0:
        graus += 360.0
    return graus


@dataclass
class Grua:
    """Grua torre: base fixa no centro; lança gira e estende em direção ao alvo."""

    posicao_x: float = 0.0
    posicao_y: float = 0.0
    angulo_repouso_graus: float = -90.0
    angulo_atual_graus: float = -90.0
    extensao_atual: float = 0.0
    distancia_canto_abastecimento_m: float = 15.0
    velocidade_angular_graus_s: float = 3.5
    velocidade_extensao_por_s: float = 0.04
    tempo_carga_s: float = 10.0
    tempo_descarga_s: float = 8.0
    peso_carga_alvo_kg: float = 1500.0
    raio_lanca_m: float = 22.0
    status: StatusGrua = StatusGrua.DISPONIVEL
    peso_na_balanca_kg: float = 0.0
    reator_destino_id: int | None = None
    ponto_abastecimento_id: int | None = None
    _timer_estado_s: float = 0.0
    _angulo_alvo_graus: float = field(default=-90.0, init=False)
    _extensao_alvo: float = field(default=0.0, init=False)
    _destino_movimento: DestinoMovimento = field(default=DestinoMovimento.REPOUSO, init=False)
    _ponto_abastecimento_xy: tuple[float, float] | None = field(default=None, init=False)
    _comando_ativo: ComandoGrua | None = field(default=None, repr=False)

    def __post_init__(self) -> None:
        self.angulo_atual_graus = self.angulo_repouso_graus
        self._angulo_alvo_graus = self.angulo_repouso_graus
        self._sincronizar_posicao_gancho()

    def reator_mais_proximo(self, reatores: list[Reator]) -> int | None:
        if not reatores:
            return None
        melhor = min(
            reatores,
            key=lambda r: math.hypot(r.posicao_x - self.posicao_x, r.posicao_y - self.posicao_y),
        )
        return melhor.reator_id

    def disponivel(self) -> bool:
        return self.status == StatusGrua.DISPONIVEL and self._comando_ativo is None

    def enfileirar_comando(self, comando: ComandoGrua, reatores: dict[int, Reator]) -> bool:
        if not self.disponivel():
            return False

        reator = reatores.get(comando.destino_reator)
        if reator is None:
            return False

        pid, px, py = escolher_ponto_abastecimento(
            reator.posicao_x,
            reator.posicao_y,
            self.distancia_canto_abastecimento_m,
        )

        self._comando_ativo = comando
        self.reator_destino_id = comando.destino_reator
        self.ponto_abastecimento_id = pid
        self._ponto_abastecimento_xy = (px, py)
        self._destino_movimento = DestinoMovimento.ABASTECIMENTO
        self._definir_alvo_polar(px, py)
        self.status = StatusGrua.MOVENDO
        return True

    def tick(self, delta_s: float, reatores: dict[int, Reator], pilhas_abastecimento: dict[int, float] | None = None) -> None:
        if self._comando_ativo is None:
            self._retornar_ao_repouso(delta_s)
            return

        if self.status == StatusGrua.MOVENDO:
            self._atualizar_movimento_lento(delta_s)
            if self._chegou_no_alvo_polar():
                if self._destino_movimento == DestinoMovimento.ABASTECIMENTO:
                    self.status = StatusGrua.CARREGANDO
                    self._timer_estado_s = 0.0
                elif self._destino_movimento == DestinoMovimento.REATOR:
                    self.status = StatusGrua.DESCARREGANDO
                    self._timer_estado_s = 0.0
            return

        if self.status == StatusGrua.CARREGANDO:
            self._timer_estado_s += delta_s
            progresso = min(1.0, self._timer_estado_s / self.tempo_carga_s)
            alvo = min(
                self._comando_ativo.quantidade_solicitada_kg,
                self.peso_carga_alvo_kg,
            )
            self.peso_na_balanca_kg = alvo * progresso
            if progresso >= 1.0:
                if pilhas_abastecimento is not None and self.ponto_abastecimento_id in pilhas_abastecimento:
                    pilhas_abastecimento[self.ponto_abastecimento_id] = max(0.0, pilhas_abastecimento[self.ponto_abastecimento_id] - alvo)
                
                reator = reatores.get(self._comando_ativo.destino_reator)
                if reator:
                    self._destino_movimento = DestinoMovimento.REATOR
                    self._definir_alvo_polar(reator.posicao_x, reator.posicao_y)
                    self.status = StatusGrua.MOVENDO
            return

        if self.status == StatusGrua.DESCARREGANDO:
            self._timer_estado_s += delta_s
            progresso = min(1.0, self._timer_estado_s / self.tempo_descarga_s)
            reator = reatores.get(self._comando_ativo.destino_reator)
            if reator and progresso >= 1.0:
                reator.adicionar_metal_kg(self.peso_na_balanca_kg)
                self.peso_na_balanca_kg = 0.0
                self._finalizar_comando()
            return

    def _finalizar_comando(self) -> None:
        self._comando_ativo = None
        self.reator_destino_id = None
        self.ponto_abastecimento_id = None
        self._ponto_abastecimento_xy = None
        self.status = StatusGrua.DISPONIVEL
        self._timer_estado_s = 0.0
        self._destino_movimento = DestinoMovimento.REPOUSO
        self._definir_alvo_polar_repouso()

    def _retornar_ao_repouso(self, delta_s: float) -> None:
        if (
            abs(_normalizar_delta_angular(self._angulo_alvo_graus - self.angulo_atual_graus)) < 0.2
            and abs(self._extensao_alvo - self.extensao_atual) < 0.01
        ):
            return
        self._definir_alvo_polar_repouso()
        self._atualizar_movimento_lento(delta_s)

    def _definir_alvo_polar_repouso(self) -> None:
        self._angulo_alvo_graus = self.angulo_repouso_graus
        self._extensao_alvo = 0.0
        self._sincronizar_posicao_gancho_alvo()

    def _definir_alvo_polar(self, x: float, y: float) -> None:
        dist = math.hypot(x, y)
        if dist > 0.05:
            self._angulo_alvo_graus = math.degrees(math.atan2(x, y))
        self._extensao_alvo = min(1.0, dist / self.raio_lanca_m) if self.raio_lanca_m > 0 else 0.0

    def _atualizar_movimento_lento(self, delta_s: float) -> None:
        delta_ang = _normalizar_delta_angular(self._angulo_alvo_graus - self.angulo_atual_graus)
        passo_ang = self.velocidade_angular_graus_s * delta_s
        if abs(delta_ang) <= passo_ang:
            self.angulo_atual_graus = self._angulo_alvo_graus
        else:
            self.angulo_atual_graus += math.copysign(passo_ang, delta_ang)

        delta_ext = self._extensao_alvo - self.extensao_atual
        passo_ext = self.velocidade_extensao_por_s * delta_s
        if abs(delta_ext) <= passo_ext:
            self.extensao_atual = self._extensao_alvo
        else:
            self.extensao_atual += math.copysign(passo_ext, delta_ext)

        self._sincronizar_posicao_gancho()

    def _sincronizar_posicao_gancho(self) -> None:
        rad = math.radians(self.angulo_atual_graus)
        dist = self.extensao_atual * self.raio_lanca_m
        self.posicao_x = math.sin(rad) * dist
        self.posicao_y = math.cos(rad) * dist

    def _sincronizar_posicao_gancho_alvo(self) -> None:
        """Mantido para compatibilidade; posição segue o estado atual."""
        self._sincronizar_posicao_gancho()

    def _chegou_no_alvo_polar(self, tolerancia_graus: float = 0.4, tolerancia_ext: float = 0.015) -> bool:
        ang_ok = abs(_normalizar_delta_angular(self._angulo_alvo_graus - self.angulo_atual_graus)) <= tolerancia_graus
        ext_ok = abs(self._extensao_alvo - self.extensao_atual) <= tolerancia_ext
        return ang_ok and ext_ok

    def _altura_gancho_norm(self) -> float:
        if self.status == StatusGrua.CARREGANDO:
            progresso = min(1.0, self._timer_estado_s / self.tempo_carga_s)
            if progresso < 0.35:
                return 1.0 - (progresso / 0.35) * 0.75
            return 0.25 + ((progresso - 0.35) / 0.65) * 0.55

        if self.status == StatusGrua.DESCARREGANDO:
            progresso = min(1.0, self._timer_estado_s / self.tempo_descarga_s)
            return 0.8 * (1.0 - progresso) + 0.08 * progresso

        if self.status == StatusGrua.MOVENDO:
            return 0.82

        return 0.55

    def to_telemetria(self, reatores: list[Reator], pilhas_abastecimento: dict[int, float] | None = None) -> dict[str, Any]:
        return {
            "grua_status": self.status.value,
            "posicao_atual_x_y": [round(self.posicao_x, 2), round(self.posicao_y, 2)],
            "angulo_lanca_graus": round(self.angulo_atual_graus, 2),
            "extensao_gancho": round(self.extensao_atual, 3),
            "altura_gancho_normalizada": round(self._altura_gancho_norm(), 3),
            "destino_movimento": self._destino_movimento.value,
            "ponto_abastecimento_id": self.ponto_abastecimento_id,
            "reator_mais_proximo": self.reator_mais_proximo(reatores),
            "reator_destino": self.reator_destino_id,
            "peso_na_balanca_kg": round(self.peso_na_balanca_kg, 1),
            "pilhas_abastecimento_kg": {str(k): round(v, 1) for k, v in (pilhas_abastecimento or {}).items()}
        }
