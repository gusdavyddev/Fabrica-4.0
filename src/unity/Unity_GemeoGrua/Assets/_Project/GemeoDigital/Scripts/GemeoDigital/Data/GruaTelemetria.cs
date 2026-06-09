using Newtonsoft.Json;

namespace GemeoDigital.Data
{
    public class GruaTelemetria
    {
        [JsonProperty("grua_status")]
        public string GruaStatus;

        [JsonProperty("posicao_atual_x_y")]
        public float[] PosicaoAtualXY;

        [JsonProperty("angulo_lanca_graus")]
        public float? AnguloLancaGraus;

        [JsonProperty("extensao_gancho")]
        public float? ExtensaoGancho;

        [JsonProperty("altura_gancho_normalizada")]
        public float? AlturaGanchoNormalizada;

        [JsonProperty("destino_movimento")]
        public string DestinoMovimento;

        [JsonProperty("ponto_abastecimento_id")]
        public int? PontoAbastecimentoId;

        [JsonProperty("reator_mais_proximo")]
        public int? ReatorMaisProximo;

        [JsonProperty("reator_destino")]
        public int? ReatorDestino;

        [JsonProperty("peso_na_balanca_kg")]
        public float PesoNaBalancaKg;

        [JsonProperty("pilhas_abastecimento_kg")]
        public System.Collections.Generic.Dictionary<string, float> PilhasAbastecimentoKg;
    }
}
