using GemeoDigital.Data;
using GemeoDigital.Planta;
using GemeoDigital.UI;
using UnityEngine;

namespace GemeoDigital.Views
{
    /// <summary>
    /// Base fixa; apenas Cube.001 gira em torno de Cube.
    /// A hierarquia animada fica em escala uniforme para evitar deformacao ao girar.
    /// </summary>
    public class GruaView : MonoBehaviour
    {
        const string NomePivot = "PivotLanca";
        const float EpsilonDistancia = 0.05f;

        [Header("Referencias (auto se vazio)")]
        [SerializeField] Transform modeloRoot;
        [SerializeField] Transform baseFixa;
        [SerializeField] Transform lanca;
        [SerializeField] Transform cabos;
        [SerializeField] Transform gancho;
        [SerializeField] PlantaLabel3D label;
        [SerializeField] Transform pivotLanca;

        [Header("Ajuste")]
        [SerializeField] float anguloRepousoGraus = -90f;
        [SerializeField] float offsetAnguloGraus;
        [SerializeField] float suavizacao = 2.5f;

        bool _rigPronto;

        /// <summary>Multiplicador de velocidade visual da grua (0.25–4.0). Apenas local, não afeta MQTT.</summary>
        public float MultiplicadorVelocidade { get; set; } = 1f;

        float _alvoAnguloY;
        float _anguloAtualY;
        float _alvoAlturaNorm;
        Vector3 _alvoGanchoLocal;

        float _ganchoYInicial;
        float _ganchoYBaixo;
        float _ganchoYAlto;
        float _ganchoDistanciaInicial;
        float _cabosEscalaYInicial;
        Vector3 _cabosPosInicial;
        Vector3 _cabosEscalaInicial;

        public float TempoDescargaS = 5f;
        public float CapacidadeCargaKg = 1200f;

        void Awake()
        {
            // Remover colisores da grua para não arrastar o jogador
            foreach (var col in GetComponentsInChildren<Collider>(true))
            {
                Destroy(col);
            }

            AutoConfigurarRig();
        }

        public void Configurar(Transform corpoGrua, Transform ganchoRef, PlantaLabel3D labelRef)
        {
            if (ganchoRef != null)
                gancho = ganchoRef;
            if (labelRef != null)
                label = labelRef;
            if (modeloRoot == null && corpoGrua != null)
                modeloRoot = corpoGrua;

            AutoConfigurarRig();
        }

        public void AutoConfigurarRig()
        {
            if (_rigPronto)
                return;

            if (modeloRoot == null)
                modeloRoot = transform.Find("kb_403") ?? transform;

            baseFixa ??= BuscarFilho(modeloRoot, "Cube");
            lanca ??= BuscarFilho(modeloRoot, "Cube.001");
            cabos ??= BuscarFilho(modeloRoot, "Cube.003");
            gancho ??= BuscarFilho(transform, "Gancho");
            label ??= GetComponentInChildren<PlantaLabel3D>(true);

            if (lanca == null || baseFixa == null)
            {
                _rigPronto = true;
                Debug.LogWarning("[GruaView] Cube/Cube.001 nao encontrados; animacao limitada.");
                return;
            }

            GarantirEscalaUniformeDaGrua();
            RestaurarLancaNoModelo();
            RestaurarFilhosPresosNoPivotAntigo();
            ConfigurarPivotRotacao();

            CapturarReferenciasIniciais();
            DefinirLabelPadrao();

            _rigPronto = true;
            Debug.Log("[GruaView] Rig OK: lanca rigida e gancho alinhado aos pontos da planta.");
        }

        void GarantirEscalaUniformeDaGrua()
        {
            var s = transform.localScale;
            if (EscalaUniforme(s))
                return;

            float escalaUniforme = Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
            if (escalaUniforme < 0.0001f)
                escalaUniforme = 1f;

            transform.localScale = new Vector3(
                SinalNaoZero(s.x) * escalaUniforme,
                SinalNaoZero(s.y) * escalaUniforme,
                SinalNaoZero(s.z) * escalaUniforme);
        }

        void RestaurarLancaNoModelo()
        {
            if (lanca.parent == modeloRoot)
                return;

            if (lanca.parent != null && lanca.parent.name == NomePivot)
                lanca.SetParent(modeloRoot, true);
        }

        void RestaurarFilhosPresosNoPivotAntigo()
        {
            var pivotAntigo = modeloRoot.Find(NomePivot);
            if (pivotAntigo == null)
                return;

            for (int i = pivotAntigo.childCount - 1; i >= 0; i--)
            {
                var filho = pivotAntigo.GetChild(i);
                if (filho == lanca)
                    continue;

                if (filho.name == "Gancho" || filho.GetComponent<PlantaLabel3D>() != null)
                    filho.SetParent(transform, true);
                else
                    filho.SetParent(modeloRoot, true);
            }
        }

        void ConfigurarPivotRotacao()
        {
            var pivotExistente = modeloRoot.Find(NomePivot);
            if (pivotExistente != null)
            {
#if UNITY_EDITOR
                if (!Application.isPlaying)
                    DestroyImmediate(pivotExistente.gameObject);
                else
#endif
                    Destroy(pivotExistente.gameObject);
            }

            var pivotGo = new GameObject(NomePivot);
            pivotLanca = pivotGo.transform;
            pivotLanca.SetParent(modeloRoot, false);
            pivotLanca.localPosition = modeloRoot.InverseTransformPoint(baseFixa.position);
            pivotLanca.localRotation = Quaternion.identity;
            pivotLanca.localScale = Vector3.one;

            ReparentarPreservandoMundo(lanca, pivotLanca);
            if (cabos != null)
                ReparentarPreservandoMundo(cabos, pivotLanca);

            _anguloAtualY = anguloRepousoGraus;
            _alvoAnguloY = anguloRepousoGraus;
            pivotLanca.localRotation = Quaternion.Euler(0f, anguloRepousoGraus, 0f);
        }

        void CapturarReferenciasIniciais()
        {
            if (gancho != null)
            {
                _ganchoYInicial = gancho.localPosition.y;
                _ganchoYAlto = _ganchoYInicial;
                _ganchoYBaixo = _ganchoYInicial * 0.35f;
                _ganchoDistanciaInicial = new Vector2(gancho.localPosition.x, gancho.localPosition.z).magnitude;
                _alvoGanchoLocal = gancho.localPosition;
            }

            if (cabos != null)
            {
                _cabosPosInicial = cabos.localPosition;
                _cabosEscalaInicial = cabos.localScale;
                _cabosEscalaYInicial = cabos.localScale.y;
            }
        }

        void DefinirLabelPadrao()
        {
            label?.DefinirTextoPadrao("GRUA\nDISPONIVEL\n0 kg\n- -> R-");
        }

        void Update()
        {
            if (!_rigPronto || pivotLanca == null)
                return;

            float t = Time.deltaTime * suavizacao * MultiplicadorVelocidade;
            _anguloAtualY = Mathf.LerpAngle(_anguloAtualY, _alvoAnguloY, t);
            pivotLanca.localRotation = Quaternion.Euler(0f, _anguloAtualY, 0f);

            AtualizarGancho(t);
            AtualizarCabos(t);
        }

        void AtualizarGancho(float t)
        {
            if (gancho == null)
                return;

            float y = Mathf.Lerp(_ganchoYBaixo, _ganchoYAlto, _alvoAlturaNorm);
            var alvo = new Vector3(_alvoGanchoLocal.x, y, _alvoGanchoLocal.z);
            gancho.localPosition = Vector3.Lerp(gancho.localPosition, alvo, t);
        }

        void AtualizarCabos(float t)
        {
            if (cabos == null || gancho == null)
                return;

            float fatorComprimento = Mathf.InverseLerp(_ganchoYAlto, _ganchoYBaixo, gancho.localPosition.y);
            fatorComprimento = Mathf.Clamp01(0.45f + fatorComprimento * 0.55f);

            var escalaAlvo = new Vector3(
                _cabosEscalaInicial.x,
                _cabosEscalaYInicial * fatorComprimento,
                _cabosEscalaInicial.z);
            cabos.localScale = Vector3.Lerp(cabos.localScale, escalaAlvo, t);

            var posAlvo = _cabosPosInicial;
            posAlvo.y = Mathf.Lerp(_cabosPosInicial.y, _cabosPosInicial.y * 0.65f, fatorComprimento);
            cabos.localPosition = Vector3.Lerp(cabos.localPosition, posAlvo, t);
        }

        public void AplicarTelemetria(GruaTelemetria dados)
        {
            if (!_rigPronto)
                AutoConfigurarRig();

            DefinirAlvoAngulo(dados);
            DefinirAlvoPosicaoGancho(dados);
            DefinirAlvoAltura(dados);
            AtualizarLabel(dados);
        }

        void DefinirAlvoAngulo(GruaTelemetria dados)
        {
            if (dados.AnguloLancaGraus.HasValue)
            {
                _alvoAnguloY = dados.AnguloLancaGraus.Value + offsetAnguloGraus;
                return;
            }

            var pos = ResolverAlvoMundo(dados);
            if (new Vector2(pos.x, pos.z).magnitude > EpsilonDistancia)
                _alvoAnguloY = Mathf.Atan2(pos.x, pos.z) * Mathf.Rad2Deg + offsetAnguloGraus;
        }

        void DefinirAlvoPosicaoGancho(GruaTelemetria dados)
        {
            if (gancho == null)
                return;

            Vector3 alvoMundo = ResolverAlvoMundo(dados);

            if (dados.ExtensaoGancho.HasValue && !TemPosicaoOperacional(dados))
            {
                float dist = Mathf.Max(0f, dados.ExtensaoGancho.Value) * PlantaLayout.RaioReatores;
                float rad = (_alvoAnguloY - offsetAnguloGraus) * Mathf.Deg2Rad;
                alvoMundo = new Vector3(Mathf.Sin(rad) * dist, 0f, Mathf.Cos(rad) * dist);
            }

            _alvoGanchoLocal = transform.InverseTransformPoint(alvoMundo);
            _alvoGanchoLocal.y = gancho.localPosition.y;

            if (new Vector2(_alvoGanchoLocal.x, _alvoGanchoLocal.z).magnitude <= EpsilonDistancia &&
                _ganchoDistanciaInicial > EpsilonDistancia)
            {
                float rad = (_alvoAnguloY - offsetAnguloGraus) * Mathf.Deg2Rad;
                _alvoGanchoLocal.x = Mathf.Sin(rad) * _ganchoDistanciaInicial;
                _alvoGanchoLocal.z = Mathf.Cos(rad) * _ganchoDistanciaInicial;
            }
        }

        Vector3 ResolverAlvoMundo(GruaTelemetria dados)
        {
            if (dados.GruaStatus == "carregando" && dados.PontoAbastecimentoId.HasValue)
                return PlantaLayout.PosicaoPontoAbastecimento(dados.PontoAbastecimentoId.Value);

            if (dados.GruaStatus == "descarregando" && dados.ReatorDestino.HasValue)
                return PlantaLayout.PosicaoReator(dados.ReatorDestino.Value);

            if (dados.PosicaoAtualXY != null && dados.PosicaoAtualXY.Length >= 2)
                return new Vector3(dados.PosicaoAtualXY[0], 0f, dados.PosicaoAtualXY[1]);

            if (dados.ReatorDestino.HasValue)
                return PlantaLayout.PosicaoReator(dados.ReatorDestino.Value);

            return PlantaLayout.PosicaoPatioGrua();
        }

        static bool TemPosicaoOperacional(GruaTelemetria dados)
        {
            if (dados.GruaStatus == "carregando" && dados.PontoAbastecimentoId.HasValue)
                return true;

            if (dados.GruaStatus == "descarregando" && dados.ReatorDestino.HasValue)
                return true;

            return dados.PosicaoAtualXY != null && dados.PosicaoAtualXY.Length >= 2;
        }

        void DefinirAlvoAltura(GruaTelemetria dados)
        {
            if (dados.AlturaGanchoNormalizada.HasValue)
            {
                _alvoAlturaNorm = Mathf.Clamp01(dados.AlturaGanchoNormalizada.Value);
                return;
            }

            _alvoAlturaNorm = dados.GruaStatus switch
            {
                "carregando" => Mathf.Lerp(0.15f, 0.85f, dados.PesoNaBalancaKg / 1500f),
                "descarregando" => 0.1f,
                "movendo" => 0.82f,
                _ => 0.55f
            };
        }

        void AtualizarLabel(GruaTelemetria dados)
        {
            if (label == null)
                return;

            string dest = dados.ReatorDestino.HasValue
                ? dados.ReatorDestino.Value.ToString("D2")
                : "-";
            string abast = dados.PontoAbastecimentoId.HasValue
                ? $"A{dados.PontoAbastecimentoId.Value}"
                : "-";
            string fase = string.IsNullOrEmpty(dados.DestinoMovimento) ? "" : $"\n{dados.DestinoMovimento}";
            label.DefinirTexto(
                $"GRUA\n{dados.GruaStatus}{fase}\n{dados.PesoNaBalancaKg:F0} kg\n{abast} -> R{dest}");
        }

        static Transform BuscarFilho(Transform raiz, string nome)
        {
            if (raiz == null)
                return null;

            foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == nome)
                    return t;
            }

            return null;
        }

        static bool EscalaUniforme(Vector3 s)
        {
            float ax = Mathf.Abs(s.x);
            float ay = Mathf.Abs(s.y);
            float az = Mathf.Abs(s.z);
            return Mathf.Abs(ax - ay) < 0.0001f && Mathf.Abs(ax - az) < 0.0001f;
        }

        static float SinalNaoZero(float valor) => valor < 0f ? -1f : 1f;

        static void ReparentarPreservandoMundo(Transform filho, Transform novoPai)
        {
            if (filho == null || novoPai == null || filho.parent == novoPai)
                return;

            filho.SetParent(novoPai, true);
        }
    }
}
