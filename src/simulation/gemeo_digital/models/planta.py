from __future__ import annotations

import random
from dataclasses import dataclass, field

from gemeo_digital.config import SimulacaoConfig, DEFAULT_CONFIG
from gemeo_digital.layout_relogio import posicao_reator_relogio, posicao_centro_grua
from .reator import Reator
from .grua import Grua, ComandoGrua


@dataclass
class PlantaQuimica:
    reatores: dict[int, Reator] = field(default_factory=dict)
    pilhas_abastecimento: dict[int, float] = field(default_factory=dict)
    grua: Grua = field(default_factory=Grua)
    tempo_simulado_s: float = 0.0
    config: SimulacaoConfig = field(default_factory=lambda: DEFAULT_CONFIG)

    @classmethod
    def criar_padrao(cls, config: SimulacaoConfig | None = None) -> PlantaQuimica:
        cfg = config or DEFAULT_CONFIG
        reatores: dict[int, Reator] = {}
        pilhas = {1: 50000.0, 2: 50000.0, 3: 50000.0, 4: 50000.0}

        for i in range(1, cfg.num_reatores + 1):
            x, y = posicao_reator_relogio(i, cfg.num_reatores, cfg.raio_reatores_m)
            nivel_inicial = random.uniform(45.0, 95.0)
            taxa = cfg.taxa_consumo_base_pct_por_h * random.uniform(0.7, 1.3)
            reatores[i] = Reator(
                reator_id=i,
                posicao_x=x,
                posicao_y=y,
                capacidade_kg=cfg.capacidade_reator_kg,
                nivel_percentual=nivel_inicial,
                taxa_consumo_pct_por_h=taxa,
                nivel_critico_pct=cfg.nivel_critico_pct,
                nivel_atencao_pct=cfg.nivel_atencao_pct,
            )

        cx, cy = posicao_centro_grua()
        grua = Grua(
            posicao_x=cx,
            posicao_y=cy,
            angulo_repouso_graus=cfg.grua_angulo_repouso_graus,
            distancia_canto_abastecimento_m=cfg.distancia_canto_abastecimento_m,
            velocidade_angular_graus_s=cfg.grua_velocidade_angular_graus_s,
            velocidade_extensao_por_s=cfg.grua_velocidade_extensao_por_s,
            raio_lanca_m=cfg.raio_reatores_m,
            tempo_carga_s=cfg.tempo_carga_s,
            tempo_descarga_s=cfg.tempo_descarga_s,
            peso_carga_alvo_kg=cfg.peso_carga_alvo_kg,
        )

        return cls(reatores=reatores, pilhas_abastecimento=pilhas, grua=grua, config=cfg)

    def definir_niveis_demo(self, reator_ids: list[int], nivel_pct: float = 15.0) -> None:
        """Coloca reatores em nível crítico para validar o fluxo grua + cérebro."""
        for rid in reator_ids:
            if rid in self.reatores:
                self.reatores[rid].nivel_percentual = nivel_pct

    def tick(self) -> None:
        dt = self.config.intervalo_tick_s
        self.tempo_simulado_s += dt

        for reator in self.reatores.values():
            reator.tick(dt)

        self.grua.tick(dt, self.reatores, self.pilhas_abastecimento)

    def lista_reatores(self) -> list[Reator]:
        return sorted(self.reatores.values(), key=lambda r: r.reator_id)

    def aplicar_comando_grua(self, comando: ComandoGrua) -> bool:
        return self.grua.enfileirar_comando(comando, self.reatores)
