using System.Collections.Generic;
using GemeoDigital.Data;
using GemeoDigital.Mqtt;
using GemeoDigital.Views;
using Newtonsoft.Json;
using UnityEngine;

namespace GemeoDigital
{
    /// <summary>Processa fila MQTT na main thread e atualiza reatores + grua.</summary>
    public class DigitalTwinController : MonoBehaviour
    {
        [SerializeField] MqttTwinClient mqttClient;
        [SerializeField] GruaView gruaView;
        [SerializeField] ReatorView[] reatores;

        readonly Dictionary<int, ReatorView> _mapaReatores = new();

        // ── Acesso público para o HUD ──────────────────────────────
        public MqttTwinClient MqttClient => mqttClient;
        public GruaView Grua => gruaView;
        public ReatorView[] Reatores => reatores;

        /// <summary>Último status da grua recebido via MQTT.</summary>
        public GruaTelemetria UltimaGruaTelemetria { get; private set; }

        /// <summary>Status do último comando de enchimento do player.</summary>
        public string StatusComandoPlayer { get; private set; } = "";

        public void Configurar(MqttTwinClient mqtt, GruaView grua, ReatorView[] listaReatores)
        {
            mqttClient = mqtt;
            gruaView = grua;
            reatores = listaReatores;
            IndexarReatores();
        }

        void Awake()
        {
            if (mqttClient == null)
                mqttClient = FindFirstObjectByType<MqttTwinClient>();
            IndexarReatores();
        }

        void IndexarReatores()
        {
            _mapaReatores.Clear();
            if (reatores == null || reatores.Length == 0)
                reatores = FindObjectsByType<ReatorView>(FindObjectsSortMode.None);

            foreach (var r in reatores)
            {
                if (r != null)
                    _mapaReatores[r.ReatorId] = r;
            }
        }

        void Update()
        {
            if (mqttClient == null) return;

            var fila = mqttClient.Fila;
            while (fila.TryDequeue(out var msg))
                ProcessarMensagem(msg.Topic, msg.Payload);
        }

        void ProcessarMensagem(string topic, string payload)
        {
            try
            {
                if (topic.StartsWith(MqttTopics.ReatorTelemetriaPrefix) &&
                    topic.EndsWith(MqttTopics.ReatorTelemetriaSuffix))
                {
                    var dados = JsonConvert.DeserializeObject<ReatorTelemetria>(payload);
                    if (dados != null && _mapaReatores.TryGetValue(dados.ReatorId, out var view))
                        view.AplicarTelemetria(dados);
                    return;
                }

                if (topic == MqttTopics.GruaTelemetria)
                {
                    var dados = JsonConvert.DeserializeObject<GruaTelemetria>(payload);
                    if (dados != null && gruaView != null)
                    {
                        UltimaGruaTelemetria = dados;
                        gruaView.AplicarTelemetria(dados);
                    }
                }
            }
            catch (JsonException ex)
            {
                Debug.LogWarning($"[Gêmeo] JSON inválido em {topic}: {ex.Message}");
            }
        }

        // ── Comandos do player ─────────────────────────────────────

        /// <summary>Envia comando de enchimento forçado via MQTT.</summary>
        public void ForcarEnchimentoReator(int reatorId, float quantidadeKg = 1200f)
        {
            if (mqttClient == null || !mqttClient.Conectado)
            {
                StatusComandoPlayer = "MQTT desconectado";
                Debug.LogWarning("[Gêmeo] MQTT não conectado — comando não enviado.");
                return;
            }

            var comando = new ComandoPlayerGrua
            {
                Acao = "alimentar_reator",
                DestinoReator = reatorId,
                QuantidadeSolicitadaKg = quantidadeKg
            };

            string json = JsonConvert.SerializeObject(comando);
            _ = mqttClient.PublicarAsync(MqttTopics.GruaComando, json);
            StatusComandoPlayer = $"Enviado → R{reatorId:D2} ({quantidadeKg:F0} kg)";
            Debug.Log($"[Gêmeo] Comando player: enchimento R{reatorId:D2}, {quantidadeKg:F0} kg");
        }
    }
}
