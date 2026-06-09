using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Protocol;
using UnityEngine;

namespace GemeoDigital.Mqtt
{
    /// <summary>Cliente MQTT: assina telemetria da grua e dos 12 reatores.</summary>
    public class MqttTwinClient : MonoBehaviour
    {
        [Header("Broker")]
        [SerializeField] string brokerHost = "localhost";
        [SerializeField] int brokerPort = 1883;
        [SerializeField] string clientId = "unity-gemeo-grua";
        [SerializeField] bool conectarAoIniciar = true;
        [SerializeField] bool reconectarAutomatico = true;
        [SerializeField] float intervaloReconexaoSeg = 5f;

        IMqttClient _client;
        CancellationTokenSource _cts;
        readonly MqttMessageQueue _fila = new();

        public MqttMessageQueue Fila => _fila;
        public bool Conectado { get; private set; }

        public event Action OnConectado;
        public event Action<string> OnErro;

        void Start()
        {
            if (conectarAoIniciar)
                IniciarConexao();
        }

        void OnDestroy() => Desconectar();

        public void IniciarConexao()
        {
            _cts?.Cancel();
            _cts = new CancellationTokenSource();
            _ = ConectarLoopAsync(_cts.Token);
        }

        public void Desconectar()
        {
            _cts?.Cancel();
            _cts = null;
            Conectado = false;
            if (_client != null && _client.IsConnected)
                _ = _client.DisconnectAsync();
            _client?.Dispose();
            _client = null;
        }

        async Task ConectarLoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    await ConectarESubscreverAsync(token);
                    while (!token.IsCancellationRequested && _client != null && _client.IsConnected)
                        await Task.Delay(500, token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Conectado = false;
                    OnErro?.Invoke(ex.Message);
                    Debug.LogWarning($"[MQTT] {ex.Message}");
                }

                if (!reconectarAutomatico || token.IsCancellationRequested)
                    break;

                await Task.Delay(TimeSpan.FromSeconds(intervaloReconexaoSeg), token);
            }
        }

        async Task ConectarESubscreverAsync(CancellationToken token)
        {
            var factory = new MqttFactory();
            _client = factory.CreateMqttClient();

            _client.ApplicationMessageReceivedAsync += e =>
            {
                var topic = e.ApplicationMessage.Topic;
                var bytes = e.ApplicationMessage.Payload;
                var payload = bytes == null || bytes.Length == 0
                    ? string.Empty
                    : Encoding.UTF8.GetString(bytes);
                _fila.Enqueue(topic, payload);
                return Task.CompletedTask;
            };

            _client.DisconnectedAsync += e =>
            {
                Conectado = false;
                return Task.CompletedTask;
            };

            var options = new MqttClientOptionsBuilder()
                .WithTcpServer(brokerHost, brokerPort)
                .WithClientId(clientId)
                .WithCleanSession()
                .Build();

            await _client.ConnectAsync(options, token);

            await _client.SubscribeAsync(
                new MqttTopicFilterBuilder()
                    .WithTopic(MqttTopics.ReatorTelemetriaWildcard)
                    .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                    .Build(),
                token);

            await _client.SubscribeAsync(
                new MqttTopicFilterBuilder()
                    .WithTopic(MqttTopics.GruaTelemetria)
                    .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                    .Build(),
                token);

            Conectado = true;
            Debug.Log($"[MQTT] Conectado a {brokerHost}:{brokerPort}");
            OnConectado?.Invoke();
        }

        /// <summary>Publica mensagem no broker (para comandos do player).</summary>
        public async Task PublicarAsync(string topic, string payload)
        {
            if (_client == null || !_client.IsConnected)
            {
                Debug.LogWarning("[MQTT] Não conectado — comando descartado.");
                return;
            }

            var msg = new MqttApplicationMessageBuilder()
                .WithTopic(topic)
                .WithPayload(Encoding.UTF8.GetBytes(payload))
                .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                .Build();

            await _client.PublishAsync(msg);
            Debug.Log($"[MQTT] Publicado em {topic}: {payload}");
        }
    }
}
