using GemeoDigital.Mqtt;
using UnityEngine;

namespace GemeoDigital.UI
{
    /// <summary>HUD simples de status da conexão MQTT (debug).</summary>
    public class MqttStatusHud : MonoBehaviour
    {
        [SerializeField] MqttTwinClient client;

        void Awake()
        {
            if (client == null)
                client = FindFirstObjectByType<MqttTwinClient>();
        }

        void OnGUI()
        {
            if (client == null) return;

            var estilo = new GUIStyle(GUI.skin.box) { fontSize = 14 };
            string texto = client.Conectado
                ? "MQTT: conectado (localhost)"
                : "MQTT: aguardando broker…";
            GUI.Box(new Rect(10, 10, 280, 32), texto, estilo);
        }
    }
}
