namespace GemeoDigital.Mqtt
{
    public static class MqttTopics
    {
        public const string ReatorTelemetriaPrefix = "fabrica/quimica/reator/";
        public const string ReatorTelemetriaSuffix = "/telemetria";
        public const string ReatorTelemetriaWildcard = "fabrica/quimica/reator/+/telemetria";
        public const string GruaTelemetria = "fabrica/quimica/grua/telemetria";
        public const string GruaComando = "fabrica/quimica/grua/comando";

        public static string ReatorTelemetria(int reatorId) =>
            $"{ReatorTelemetriaPrefix}{reatorId:D2}{ReatorTelemetriaSuffix}";
    }
}
