using GemeoDigital.Data;
using GemeoDigital.UI;
using UnityEngine;

namespace GemeoDigital.Views
{
    public class ReatorView : MonoBehaviour
    {
        Transform _indicadorNivel;
        Renderer[] _corpoRenderers;
        PlantaLabel3D _label;
        float _alturaMaximaIndicador = 5f;

        static readonly Color CorNormal = new(0.2f, 0.55f, 0.85f);
        static readonly Color CorAtencao = new(0.95f, 0.75f, 0.1f);
        static readonly Color CorCritico = new(0.9f, 0.15f, 0.1f);

        [field: SerializeField]
        public int ReatorId { get; private set; }
        public float NivelPercentual { get; private set; }
        public float PesoMaterialKg { get; private set; }
        public string StatusAlerta { get; private set; } = "normal";
        public float CapacidadeKg { get; private set; } = 5000f;
        public float TaxaConsumoPctPorH { get; private set; }

        /// <summary>Último pacote de telemetria recebido (para consulta do HUD).</summary>
        public ReatorTelemetria UltimaTelemetria { get; private set; }

        void Awake()
        {
            if (ReatorId == 0 && name.StartsWith("Reator_"))
            {
                if (int.TryParse(name.Substring(7, 2), out int parsedId))
                    ReatorId = parsedId;
            }
        }

        void Start()
        {
            // Valores placeholder para visualização no painel quando a simulação Python não está rodando
            if (UltimaTelemetria == null)
            {
                NivelPercentual = 50f;
                PesoMaterialKg = 2500f;
                StatusAlerta = "normal";
                CapacidadeKg = 5000f;
                TaxaConsumoPctPorH = 15f;
            }
        }

        public void Configurar(int reatorId, Transform indicadorNivel, Renderer[] corpoRenderers, PlantaLabel3D label)
        {
            ReatorId = reatorId;
            _indicadorNivel = indicadorNivel;
            _corpoRenderers = corpoRenderers;
            _label = label;
            _label?.DefinirTextoPadrao($"R{reatorId:D2}");
            _label?.DefinirTexto($"R{reatorId:D2}");
        }

        public void AplicarTelemetria(ReatorTelemetria dados)
        {
            UltimaTelemetria = dados;
            NivelPercentual = dados.NivelPercentual;
            PesoMaterialKg = dados.PesoMaterialRestanteKg;
            StatusAlerta = dados.StatusAlerta ?? "normal";
            TaxaConsumoPctPorH = dados.TaxaConsumoPctPorH;
            if (dados.CapacidadeKg > 0f)
                CapacidadeKg = dados.CapacidadeKg;

            AtualizarIndicadorNivel(dados.NivelPercentual);
            AtualizarCor(dados.StatusAlerta);

            _label?.DefinirTexto(
                $"R{ReatorId:D2}\n{dados.NivelPercentual:F1}%\n{dados.PesoMaterialRestanteKg:F0} kg");
        }

        void AtualizarIndicadorNivel(float percentual)
        {
            if (_indicadorNivel == null) return;
            float escalaY = Mathf.Max(0.02f, Mathf.Clamp01(percentual / 100f) * _alturaMaximaIndicador);
            var s = _indicadorNivel.localScale;
            _indicadorNivel.localScale = new Vector3(s.x, escalaY, s.z);
            _indicadorNivel.localPosition = new Vector3(0f, escalaY * 0.5f, 0f);
        }

        void AtualizarCor(string statusAlerta)
        {
            if (_corpoRenderers == null) return;
            Color c = statusAlerta switch
            {
                "critico" => CorCritico,
                "atencao" => CorAtencao,
                _ => CorNormal
            };

            foreach (var r in _corpoRenderers)
            {
                if (r == null) continue;
                r.material.color = c;
            }
        }
    }
}
