TOPICO_REATOR_TELEMETRIA = "fabrica/quimica/reator/{reator_id:02d}/telemetria"
TOPICO_GRUA_TELEMETRIA = "fabrica/quimica/grua/telemetria"
TOPICO_GRUA_COMANDO = "fabrica/quimica/grua/comando"
TOPICO_REATOR_TELEMETRIA_WILDCARD = "fabrica/quimica/reator/+/telemetria"


def topico_reator(reator_id: int) -> str:
    return TOPICO_REATOR_TELEMETRIA.format(reator_id=reator_id)
