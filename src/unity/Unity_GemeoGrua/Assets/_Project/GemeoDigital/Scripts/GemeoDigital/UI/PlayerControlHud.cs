using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GemeoDigital.UI
{
    /// <summary>Painel de controle do player (IMGUI). Permite alterar velocidade e forçar enchimentos.</summary>
    public class PlayerControlHud : MonoBehaviour
    {
        [SerializeField] DigitalTwinController controller;
        [SerializeField] Key abaToggleKey = Key.Tab;
        
        public bool Aberto { get; private set; }
        float _velocidadeSlider = 1f;
        int _reatorSelecionado = 1;
        float _quantidadeEnchimento = 1200f;

        Vector2 _scrollPos;

        // Estilos
        GUIStyle _estiloJanela;
        GUIStyle _estiloTitulo;
        GUIStyle _estiloTexto;
        GUIStyle _estiloAlerta;
        GUIStyle _estiloCritico;

        void Awake()
        {
            if (controller == null)
                controller = FindFirstObjectByType<DigitalTwinController>();
        }

        void Update()
        {
            var teclado = Keyboard.current;
            if (teclado != null && teclado[abaToggleKey].wasPressedThisFrame)
            {
                Aberto = !Aberto;
                
                // Libera/trava o cursor dependendo do painel
                if (Aberto)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
                else
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }
        }

        void InicializarEstilos()
        {
            if (_estiloJanela != null) return;

            _estiloJanela = new GUIStyle(GUI.skin.box);
            // Ajustar o background com textura semi-transparente se quisermos depois
            
            _estiloTitulo = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            
            _estiloTexto = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14
            };

            _estiloAlerta = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                normal = { textColor = new Color(1f, 0.8f, 0.2f) } // Amarelo
            };

            _estiloCritico = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                normal = { textColor = new Color(1f, 0.3f, 0.3f) }, // Vermelho
                fontStyle = FontStyle.Bold
            };
        }

        void OnGUI()
        {
            if (!Aberto || controller == null) return;

            InicializarEstilos();

            float largura = 450f;
            float altura = 600f;
            float x = (Screen.width - largura) / 2f;
            float y = (Screen.height - altura) / 2f;

            GUI.Box(new Rect(x, y, largura, altura), "", _estiloJanela);
            
            GUILayout.BeginArea(new Rect(x + 10, y + 10, largura - 20, altura - 20));
            
            GUILayout.Label("Painel de Controle da Planta", _estiloTitulo);
            GUILayout.Space(15);

            DesenharSecaoVelocidadeGrua();
            GUILayout.Space(20);
            
            DesenharSecaoForcarEnchimento();
            GUILayout.Space(20);
            
            DesenharStatusReport();

            GUILayout.EndArea();
        }

        void DesenharSecaoVelocidadeGrua()
        {
            GUILayout.Label("Velocidade da Grua (Local)", _estiloTexto);
            GUILayout.BeginHorizontal();
            _velocidadeSlider = GUILayout.HorizontalSlider(_velocidadeSlider, 0.25f, 4.0f);
            GUILayout.Label($"{_velocidadeSlider:F2}x", GUILayout.Width(50));
            
            if (GUILayout.Button("Reset", GUILayout.Width(60)))
                _velocidadeSlider = 1f;
            GUILayout.EndHorizontal();

            if (controller.Grua != null)
                controller.Grua.MultiplicadorVelocidade = _velocidadeSlider;
        }

        void DesenharSecaoForcarEnchimento()
        {
            GUILayout.Label("Ordem de Enchimento (MQTT)", _estiloTexto);
            
            GUILayout.BeginHorizontal();
            GUILayout.Label("Reator Destino:", _estiloTexto, GUILayout.Width(110));
            if (GUILayout.Button("<", GUILayout.Width(30))) 
                _reatorSelecionado = Mathf.Max(1, _reatorSelecionado - 1);
            
            GUILayout.Label($"R{_reatorSelecionado:D2}", _estiloTexto, GUILayout.Width(30));
            
            if (GUILayout.Button(">", GUILayout.Width(30))) 
                _reatorSelecionado = Mathf.Min(12, _reatorSelecionado + 1);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Quantidade:", _estiloTexto, GUILayout.Width(110));
            _quantidadeEnchimento = GUILayout.HorizontalSlider(_quantidadeEnchimento, 100f, 3000f);
            GUILayout.Label($"{_quantidadeEnchimento:F0} kg", GUILayout.Width(60));
            GUILayout.EndHorizontal();

            if (GUILayout.Button("Forçar Enchimento da Grua", GUILayout.Height(30)))
            {
                controller.ForcarEnchimentoReator(_reatorSelecionado, _quantidadeEnchimento);
            }

            if (!string.IsNullOrEmpty(controller.StatusComandoPlayer))
            {
                GUILayout.Label($"Status Comando: {controller.StatusComandoPlayer}", _estiloAlerta);
            }
        }

        void DesenharStatusReport()
        {
            GUILayout.Label("Status da Planta", _estiloTitulo);
            
            _scrollPos = GUILayout.BeginScrollView(_scrollPos);
            
            // Grua Status
            GUILayout.Label("Status da Grua", _estiloTexto);
            var gruaStatus = controller.UltimaGruaTelemetria;
            if (gruaStatus != null)
            {
                GUILayout.Label($"- Status: {gruaStatus.GruaStatus.ToUpper()}", _estiloTexto);
                GUILayout.Label($"- Peso Carga: {gruaStatus.PesoNaBalancaKg:F1} kg", _estiloTexto);
                string destino = gruaStatus.ReatorDestino.HasValue ? $"R{gruaStatus.ReatorDestino.Value:D2}" : "Nenhum";
                GUILayout.Label($"- Destino: {destino} ({gruaStatus.DestinoMovimento})", _estiloTexto);
            }
            else
            {
                GUILayout.Label("Aguardando telemetria...", _estiloTexto);
            }

            GUILayout.Space(10);
            
            // Reatores Status
            GUILayout.Label("Reatores", _estiloTexto);
            
            if (controller.Reatores != null && controller.Reatores.Length > 0)
            {
                var reatores = controller.Reatores.OrderBy(r => r.ReatorId).ToArray();
                
                GUILayout.BeginHorizontal();
                GUILayout.Label("ID", _estiloTexto, GUILayout.Width(30));
                GUILayout.Label("Nível", _estiloTexto, GUILayout.Width(60));
                GUILayout.Label("Peso", _estiloTexto, GUILayout.Width(80));
                GUILayout.Label("Status", _estiloTexto, GUILayout.Width(80));
                GUILayout.EndHorizontal();

                foreach (var r in reatores)
                {
                    GUILayout.BeginHorizontal();
                    
                    var estilo = _estiloTexto;
                    if (r.StatusAlerta == "atencao") estilo = _estiloAlerta;
                    if (r.StatusAlerta == "critico") estilo = _estiloCritico;

                    GUILayout.Label($"R{r.ReatorId:D2}", estilo, GUILayout.Width(30));
                    GUILayout.Label($"{r.NivelPercentual:F1}%", estilo, GUILayout.Width(60));
                    GUILayout.Label($"{r.PesoMaterialKg:F0} kg", estilo, GUILayout.Width(80));
                    GUILayout.Label(r.StatusAlerta.ToUpper(), estilo, GUILayout.Width(80));
                    
                    GUILayout.EndHorizontal();
                }
            }

            GUILayout.Space(10);
            GUILayout.Label("Pilhas de Abastecimento", _estiloTexto);
            if (gruaStatus != null && gruaStatus.PilhasAbastecimentoKg != null)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("ID", _estiloTexto, GUILayout.Width(30));
                GUILayout.Label("Material Disponível", _estiloTexto, GUILayout.Width(150));
                GUILayout.EndHorizontal();

                foreach (var kvp in gruaStatus.PilhasAbastecimentoKg.OrderBy(x => x.Key))
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label($"A{kvp.Key.PadLeft(2, '0')}", _estiloTexto, GUILayout.Width(30));
                    GUILayout.Label($"{kvp.Value:F0} kg", _estiloTexto, GUILayout.Width(150));
                    GUILayout.EndHorizontal();
                }
            }
            else
            {
                GUILayout.Label("Aguardando dados...", _estiloTexto);
            }

            GUILayout.EndScrollView();
            GUILayout.Space(5);
            GUILayout.Label("Pressione [TAB] para fechar", _estiloTexto);
        }
    }
}
