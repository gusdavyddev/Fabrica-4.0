using System;
using System.Collections.Concurrent;

namespace GemeoDigital.Mqtt
{
    public readonly struct MqttIncomingMessage
    {
        public string Topic { get; }
        public string Payload { get; }

        public MqttIncomingMessage(string topic, string payload)
        {
            Topic = topic;
            Payload = payload;
        }
    }

    /// <summary>Fila thread-safe: callbacks MQTT → Update() na main thread.</summary>
    public class MqttMessageQueue
    {
        readonly ConcurrentQueue<MqttIncomingMessage> _queue = new();

        public void Enqueue(string topic, string payload) =>
            _queue.Enqueue(new MqttIncomingMessage(topic, payload));

        public bool TryDequeue(out MqttIncomingMessage message) => _queue.TryDequeue(out message);

        public void Clear() => _queue.Clear();
    }
}
