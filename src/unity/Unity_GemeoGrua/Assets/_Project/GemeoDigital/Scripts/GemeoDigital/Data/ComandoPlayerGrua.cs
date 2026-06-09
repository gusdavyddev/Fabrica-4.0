using Newtonsoft.Json;

namespace GemeoDigital.Data
{
    /// <summary>Comando enviado pelo player para forçar enchimento de um reator.</summary>
    public class ComandoPlayerGrua
    {
        [JsonProperty("acao")]
        public string Acao = "alimentar_reator";

        [JsonProperty("destino_reator")]
        public int DestinoReator;

        [JsonProperty("quantidade_solicitada_kg")]
        public float QuantidadeSolicitadaKg = 1200f;
    }
}
