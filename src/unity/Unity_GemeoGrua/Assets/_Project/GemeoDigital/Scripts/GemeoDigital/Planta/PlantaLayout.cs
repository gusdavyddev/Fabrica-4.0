using UnityEngine;

namespace GemeoDigital.Planta
{
    /// <summary>
    /// Grua no centro; reatores em círculo (posição da hora 1–12 no relógio).
    /// Espelha gemeo_digital/layout_relogio.py.
    /// </summary>
    public static class PlantaLayout
    {
        public const int NumReatores = 12;
        public const float RaioReatores = 22f;
        public const float DistanciaCantoAbastecimento = 15f;
        public const int NumPontosAbastecimento = 4;
        public static readonly Vector3 CentroPlanta = Vector3.zero;

        public static Vector3 PosicaoReator(int reatorId)
        {
            int hora = reatorId % NumReatores;
            if (hora == 0)
                hora = NumReatores;

            float theta = hora * (Mathf.PI * 2f / NumReatores);
            float x = RaioReatores * Mathf.Sin(theta);
            float z = RaioReatores * Mathf.Cos(theta);
            return new Vector3(x, 0f, z);
        }

        /// <summary>Pontos de carga nos cantos NE, NO, SO, SE.</summary>
        public static Vector3 PosicaoPontoAbastecimento(int pontoId)
        {
            float d = DistanciaCantoAbastecimento;
            return pontoId switch
            {
                1 => new Vector3(d, 0f, d),
                2 => new Vector3(-d, 0f, d),
                3 => new Vector3(-d, 0f, -d),
                4 => new Vector3(d, 0f, -d),
                _ => CentroPlanta
            };
        }

        public static Vector3 PosicaoPatioGrua() => CentroPlanta;

        public static Bounds BoundsPlanta()
        {
            float d = RaioReatores * 2f + 10f;
            return new Bounds(CentroPlanta, new Vector3(d, 8f, d));
        }
    }
}
