from dataclasses import dataclass


@dataclass(frozen=True)
class MqttConfig:
    host: str = "localhost"
    port: int = 1883
    client_id: str = "gemeo-simulador"
    keepalive: int = 60
    enabled: bool = True


@dataclass(frozen=True)
class SimulacaoConfig:
    """Parâmetros da modelagem genérica (sem sensores reais)."""

    num_reatores: int = 12
    raio_reatores_m: float = 22.0
    intervalo_tick_s: float = 1.0
    nivel_alvo_abastecimento: float = 85.0
    nivel_critico_pct: float = 20.0
    nivel_atencao_pct: float = 35.0
    capacidade_reator_kg: float = 5000.0
    quantidade_padrao_abastecimento_kg: float = 1200.0
    taxa_consumo_base_pct_por_h: float = 4.0
    distancia_canto_abastecimento_m: float = 15.0
    grua_angulo_repouso_graus: float = -90.0
    grua_velocidade_angular_graus_s: float = 3.5
    grua_velocidade_extensao_por_s: float = 0.04
    tempo_carga_s: float = 10.0
    tempo_descarga_s: float = 8.0
    peso_carga_alvo_kg: float = 1500.0
    mqtt: MqttConfig = MqttConfig()


DEFAULT_CONFIG = SimulacaoConfig()
