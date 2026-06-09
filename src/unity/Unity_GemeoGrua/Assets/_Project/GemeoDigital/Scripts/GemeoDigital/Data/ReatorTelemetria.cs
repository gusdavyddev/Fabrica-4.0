using Newtonsoft.Json;

namespace GemeoDigital.Data
{
  /// <summary>Payload MQTT do reator (espelha o JSON da simulação Python).</summary>
    public class ReatorTelemetria
    {
        [JsonProperty("reator_id")]
        public int ReatorId;

        [JsonProperty("nivel_percentual")]
        public float NivelPercentual;

        [JsonProperty("status_alerta")]
        public string StatusAlerta;

        [JsonProperty("peso_material_restante_kg")]
        public float PesoMaterialRestanteKg;

        [JsonProperty("posicao_x_y")]
        public float[] PosicaoXY;

        [JsonProperty("taxa_consumo_pct_por_h")]
        public float TaxaConsumoPctPorH;

        [JsonProperty("capacidade_kg")]
        public float CapacidadeKg = 5000f;
    }
}
