"""Layout em círculo: grua no centro, reatores nas posições das horas (1–12)."""

from __future__ import annotations

import math


def posicao_reator_relogio(reator_id: int, num_reatores: int = 12, raio_m: float = 22.0) -> tuple[float, float]:
    """
    Reator N fica na posição da hora N no relógio (visto de cima).
    12h = topo (+Y no plano Python / +Z no Unity).
    """
    hora = reator_id % num_reatores
    if hora == 0:
        hora = num_reatores
    theta_rad = hora * (2.0 * math.pi / num_reatores)
    x = raio_m * math.sin(theta_rad)
    y = raio_m * math.cos(theta_rad)
    return x, y


def posicao_centro_grua() -> tuple[float, float]:
    return 0.0, 0.0


def posicoes_abastecimento_cantos(distancia_eixo_m: float = 15.0) -> list[tuple[int, float, float]]:
    """
    Quatro pilhas de material nos cantos do pátio (NE, NO, SO, SE).
    distancia_eixo_m: distância em X e Y a partir do centro (~21 m na diagonal, dentro do alcance da lança).
    """
    d = distancia_eixo_m
    return [
        (1, d, d),
        (2, -d, d),
        (3, -d, -d),
        (4, d, -d),
    ]


def escolher_ponto_abastecimento(
    reator_x: float,
    reator_y: float,
    distancia_eixo_m: float = 15.0,
) -> tuple[int, float, float]:
    """Escolhe o canto mais próximo do reator alvo (menor deslocamento após carga)."""
    pontos = posicoes_abastecimento_cantos(distancia_eixo_m)
    return min(
        pontos,
        key=lambda p: math.hypot(p[1] - reator_x, p[2] - reator_y),
    )
