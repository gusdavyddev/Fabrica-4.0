using GemeoDigital.UI;
using GemeoDigital.Player;
using GemeoDigital.Views;
using UnityEngine;

namespace GemeoDigital.Planta
{
    public enum ModoInicializacaoPlanta
    {
        /// <summary>Mantém a cena montada no Editor ao dar Play (recomendado).</summary>
        UsarCenaSalva = 0,
        /// <summary>Regenera planta a cada Play (usa escala/posição salvos no builder).</summary>
        RegenerarNoPlay = 1,
    }

    /// <summary>Gera cena 3D procedural: chão, 12 reatores e grua (layout = Python).</summary>
    public class PlantaSceneBuilder : MonoBehaviour
    {
        [Header("Play Mode")]
        [SerializeField] ModoInicializacaoPlanta modoInicializacao = ModoInicializacaoPlanta.UsarCenaSalva;

        [Header("Modelos 3D")]
        [SerializeField] GameObject prefabReator;
        [SerializeField] GameObject prefabGrua;
        [SerializeField] Vector3 escalaReator = new(1.2f, 1.2f, 1.2f);
        [SerializeField] Vector3 escalaGrua = new(0.4f, 0.4f, 0.4f);
        [SerializeField] Vector3 posicaoLocalGrua = new(0f, -0.65f, 0f);
        [SerializeField] float alturaLabelReator = 8f;
        [SerializeField] float alturaLabelGrua = 12f;
        [SerializeField] float alturaMaximaIndicador = 5f;

        [Header("Pontos de abastecimento")]
        [SerializeField] GameObject prefabPilhaMetal;
        [SerializeField] Vector3 escalaPilhaMetal = new(2.5f, 2.5f, 2.5f);
        [SerializeField] float alturaLabelAbastecimento = 2.8f;

        [Header("Materiais fallback (sem prefab)")]
        [SerializeField] Material materialChao;
        [SerializeField] Material materialReator;
        [SerializeField] Material materialGrua;

        [Header("Ambiente externo")]
        [SerializeField] bool gerarAmbienteExterno = true;
        [SerializeField] Color corCeu = new(0.53f, 0.72f, 0.92f);
        [SerializeField] Color corHorizonte = new(0.78f, 0.84f, 0.82f);
        [SerializeField] Color corConcreto = new(0.34f, 0.36f, 0.35f);
        [SerializeField] Color corGalpao = new(0.46f, 0.50f, 0.52f);
        [SerializeField] Color corTubulacao = new(0.72f, 0.74f, 0.72f);
        [SerializeField] Material materialFundoMapa;
        [SerializeField] Texture2D imagemFundoMapa;
        [SerializeField] float limiteMapa = 52f;
        [SerializeField] float alturaFundoMapa = 18f;

        [Header("Prefabs opcionais do ambiente")]
        [SerializeField] GameObject prefabGalpaoProcesso;
        [SerializeField] GameObject prefabGalpaoManutencao;
        [SerializeField] GameObject prefabCasaBombas;
        [SerializeField] GameObject prefabContainer;
        [SerializeField] GameObject prefabTanqueAuxiliar;
        [SerializeField] GameObject prefabPipeRack;

        [Header("Jogador")]
        [SerializeField] bool criarJogadorDesktop = true;
        [SerializeField] Vector3 posicaoInicialJogador = new(0f, 1f, -34f);
        [SerializeField] float yawInicialJogador;

        GameObject _rootPlanta;

        void Start()
        {
            if (modoInicializacao == ModoInicializacaoPlanta.UsarCenaSalva)
            {
                if (InicializarCenaExistente())
                    return;
            }

            GerarCena();
        }

        [ContextMenu("Gerar Cena da Planta")]
        public void GerarCena()
        {
            if (_rootPlanta != null)
                DestruirObjeto(_rootPlanta);

            _rootPlanta = new GameObject("Planta_Quimica");

            CriarChao();
            var reatores = CriarReatores();
            CriarPontosAbastecimento();
            var grua = CriarGrua();
            CriarAmbienteExterno();
            GarantirColisoesFisicas(_rootPlanta.transform);
            ConfigurarGemeoDigital(reatores, grua);

            Debug.Log("[PlantaSceneBuilder] Cena gerada: 12 reatores + grua.");
        }

        /// <summary>Reutiliza Planta_Quimica já montada no Editor (preserva ajustes manuais).</summary>
        public bool InicializarCenaExistente()
        {
            var planta = GameObject.Find("Planta_Quimica");
            if (planta == null)
                return false;

            _rootPlanta = planta;
            var grua = planta.GetComponentInChildren<GruaView>(true);
            var reatores = planta.GetComponentsInChildren<ReatorView>(true);
            if (grua == null || reatores == null || reatores.Length == 0)
                return false;

            grua.AutoConfigurarRig();
            GarantirPontosAbastecimento(planta.transform);
            GarantirAmbienteExterno(planta.transform);
            GarantirColisoesFisicas(planta.transform);
            ConfigurarGemeoDigital(reatores, grua);
            Debug.Log("[PlantaSceneBuilder] Usando cena salva (sem regenerar).");
            return true;
        }

        [ContextMenu("Atualizar Ambiente Externo")]
        public void AtualizarAmbienteExterno()
        {
            var planta = GameObject.Find("Planta_Quimica");
            if (planta == null)
            {
                Debug.LogWarning("[PlantaSceneBuilder] Planta_Quimica nao encontrada.");
                return;
            }

            _rootPlanta = planta;
            var ambiente = planta.transform.Find("Ambiente_Fabrica_CeuAberto");
            if (ambiente != null)
                DestruirObjeto(ambiente.gameObject);

            CriarAmbienteExterno();
            GarantirColisoesFisicas(planta.transform);
            Debug.Log("[PlantaSceneBuilder] Ambiente externo atualizado.");
        }

        [ContextMenu("Atualizar Colisoes Fisicas")]
        public void AtualizarColisoesFisicas()
        {
            var planta = GameObject.Find("Planta_Quimica");
            if (planta == null)
            {
                Debug.LogWarning("[PlantaSceneBuilder] Planta_Quimica nao encontrada.");
                return;
            }

            GarantirColisoesFisicas(planta.transform);
            Debug.Log("[PlantaSceneBuilder] Colisoes fisicas atualizadas.");
        }

        void CriarChao()
        {
            var chao = GameObject.CreatePrimitive(PrimitiveType.Plane);
            chao.name = "Chao";
            chao.transform.SetParent(_rootPlanta.transform);
            chao.transform.position = PlantaLayout.CentroPlanta;
            chao.transform.localScale = new Vector3(6f, 1f, 6f);
            AplicarMaterial(chao, materialChao, new Color(0.25f, 0.28f, 0.3f));
        }

        void GarantirAmbienteExterno(Transform planta)
        {
            if (!gerarAmbienteExterno)
                return;

            ConfigurarCeuAberto();
            if (planta.Find("Ambiente_Fabrica_CeuAberto") != null)
                return;

            _rootPlanta = planta.gameObject;
            CriarAmbienteExterno();
        }

        void CriarAmbienteExterno()
        {
            if (!gerarAmbienteExterno || _rootPlanta == null)
                return;

            ConfigurarCeuAberto();

            var root = new GameObject("Ambiente_Fabrica_CeuAberto");
            root.transform.SetParent(_rootPlanta.transform);
            root.transform.localPosition = Vector3.zero;

            var matConcreto = CriarMaterial("Concreto Industrial", corConcreto, 0.38f);
            var matGalpao = CriarMaterial("Chapa Galpao", corGalpao, 0.55f);
            var matTubulacao = CriarMaterial("Tubulacao Clara", corTubulacao, 0.6f);
            var matSeguranca = CriarMaterial("Amarelo Seguranca", new Color(0.95f, 0.72f, 0.12f), 0.35f);
            var matAsfalto = CriarMaterial("Asfalto Acesso", new Color(0.12f, 0.13f, 0.13f), 0.5f);

            CriarBlocoAmbiente(root.transform, "Patio_Concreto", Vector3.zero, new Vector3(90f, 0.08f, 90f), matConcreto);
            CriarBlocoAmbiente(root.transform, "Via_Acesso_Norte", new Vector3(0f, 0.04f, 48f), new Vector3(26f, 0.05f, 18f), matAsfalto);
            CriarBlocoAmbiente(root.transform, "Via_Acesso_Leste", new Vector3(50f, 0.04f, 0f), new Vector3(18f, 0.05f, 30f), matAsfalto);

            CriarOuInstanciarModelo(root.transform, prefabGalpaoProcesso, "Galpao_Processo", new Vector3(-48f, 5f, 12f), Quaternion.identity, new Vector3(18f, 10f, 28f), matGalpao);
            CriarOuInstanciarModelo(root.transform, prefabGalpaoManutencao, "Galpao_Manutencao", new Vector3(44f, 4f, -30f), Quaternion.identity, new Vector3(24f, 8f, 14f), matGalpao);
            CriarOuInstanciarModelo(root.transform, prefabCasaBombas, "Casa_Bombas", new Vector3(-34f, 2.5f, -38f), Quaternion.identity, new Vector3(14f, 5f, 10f), matGalpao);
            CriarOuInstanciarContainer(root.transform, "Container_Operacao_01", new Vector3(30f, 1.25f, -42f), Quaternion.Euler(0f, 8f, 0f), matGalpao);
            CriarOuInstanciarContainer(root.transform, "Container_Operacao_02", new Vector3(38f, 1.25f, -42f), Quaternion.Euler(0f, 8f, 0f), matGalpao);
            CriarOuInstanciarContainer(root.transform, "Container_Manutencao", new Vector3(-42f, 1.25f, 36f), Quaternion.Euler(0f, -14f, 0f), matGalpao);

            CriarOuInstanciarPipeRack(root.transform, "PipeRack_Norte", new Vector3(-26f, 3.2f, 36f), 52f, true, matTubulacao, matSeguranca);
            CriarOuInstanciarPipeRack(root.transform, "PipeRack_Oeste", new Vector3(-38f, 3.2f, -4f), 42f, false, matTubulacao, matSeguranca);
            CriarOuInstanciarTanque(root.transform, "Tanque_Agua", new Vector3(36f, 0f, 32f), 3.2f, 8f, matTubulacao);
            CriarOuInstanciarTanque(root.transform, "Tanque_Quimico", new Vector3(-50f, 0f, -18f), 2.7f, 7f, matTubulacao);
            CriarCercaPerimetral(root.transform, matSeguranca);
            CriarParedesLimite(root.transform);
            CriarFundoVisualMapa(root.transform);
        }

        void ConfigurarCeuAberto()
        {
            var shader = Shader.Find("Skybox/Procedural");
            if (shader != null)
            {
                var skybox = new Material(shader)
                {
                    name = "Skybox_CeuAberto_Industrial"
                };
                skybox.SetColor("_SkyTint", corCeu);
                skybox.SetColor("_GroundColor", corHorizonte);
                skybox.SetFloat("_AtmosphereThickness", 0.85f);
                skybox.SetFloat("_Exposure", 1.18f);
                RenderSettings.skybox = skybox;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.72f, 0.79f, 0.84f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.55f, 0.54f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.29f, 0.28f);

            var sol = RenderSettings.sun ?? FindFirstObjectByType<Light>();
            if (sol != null)
            {
                sol.type = LightType.Directional;
                sol.name = "Sol_Directional_Light";
                sol.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
                sol.intensity = 1.15f;
                sol.color = new Color(1f, 0.96f, 0.88f);
                RenderSettings.sun = sol;
            }
        }

        void GarantirColisoesFisicas(Transform planta)
        {
            GarantirColliderChao(planta);
            GarantirCollidersPorNome(planta, "Container");
            GarantirCollidersPorNome(planta, "Abastecimento");
            GarantirCollidersPorNome(planta, "Galpao");
            GarantirCollidersPorNome(planta, "Casa_Bombas");
            GarantirCollidersPorNome(planta, "Tanque");
            GarantirCollidersPorNome(planta, "Patio_Concreto");
            GarantirCollidersPorNome(planta, "Via_Acesso");

            var ambiente = planta.Find("Ambiente_Fabrica_CeuAberto");
            if (ambiente != null && ambiente.Find("Limites_Mapa_Colisao") == null)
                CriarParedesLimite(ambiente);

            if (ambiente != null && ambiente.Find("Fundo_Visual_Mapa") == null)
                CriarFundoVisualMapa(ambiente);
        }

        static void GarantirColliderChao(Transform planta)
        {
            var chao = planta.Find("Chao");
            if (chao == null)
                chao = BuscarFilho(planta, "Chao");

            if (chao == null)
                return;

            if (chao.GetComponent<Collider>() != null)
                return;

            var renderer = chao.GetComponent<Renderer>();
            if (renderer != null)
            {
                var collider = chao.gameObject.AddComponent<BoxCollider>();
                Vector3 size = chao.InverseTransformVector(renderer.bounds.size);
                collider.size = new Vector3(Mathf.Abs(size.x), 0.2f, Mathf.Abs(size.z));
                collider.center = chao.InverseTransformPoint(renderer.bounds.center);
            }
            else
            {
                chao.gameObject.AddComponent<BoxCollider>();
            }
        }

        static void GarantirCollidersPorNome(Transform raiz, string trechoNome)
        {
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.IndexOf(trechoNome, System.StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                if (t.GetComponent<PlantaLabel3D>() != null)
                    continue;

                GarantirCollidersNosRenderers(t);
            }
        }

        static void GarantirCollidersNosRenderers(Transform raiz)
        {
            foreach (var renderer in raiz.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer == null || renderer.GetComponent<PlantaLabel3D>() != null)
                    continue;

                if (renderer.name.IndexOf("Label", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    renderer.name.IndexOf("Indicador", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;

                GarantirBoxCollider(renderer.gameObject);
            }
        }

        static void GarantirBoxCollider(GameObject go)
        {
            if (go == null || go.GetComponent<Collider>() != null)
                return;

            var renderer = go.GetComponent<Renderer>();
            var collider = go.AddComponent<BoxCollider>();
            if (renderer == null)
                return;

            Bounds bounds = renderer.bounds;
            collider.center = go.transform.InverseTransformPoint(bounds.center);
            Vector3 localSize = go.transform.InverseTransformVector(bounds.size);
            collider.size = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));
        }

        void CriarPontosAbastecimento()
        {
            var root = new GameObject("PontosAbastecimento");
            root.transform.SetParent(_rootPlanta.transform);
            for (int id = 1; id <= PlantaLayout.NumPontosAbastecimento; id++)
                CriarMarcadorAbastecimento(root.transform, id);
        }

        void GarantirPontosAbastecimento(Transform planta)
        {
            if (planta.Find("PontosAbastecimento") != null)
                return;

            var rootGo = new GameObject("PontosAbastecimento");
            rootGo.transform.SetParent(planta);
            for (int id = 1; id <= PlantaLayout.NumPontosAbastecimento; id++)
                CriarMarcadorAbastecimento(rootGo.transform, id);
        }

        /// <summary>Substitui marcadores procedurais pelos prefabs de pilha de metal.</summary>
        public void RegenerarPontosAbastecimento()
        {
            var planta = GameObject.Find("Planta_Quimica");
            if (planta == null)
            {
                Debug.LogWarning("[PlantaSceneBuilder] Planta_Quimica não encontrada.");
                return;
            }

            _rootPlanta = planta;
            var existente = planta.transform.Find("PontosAbastecimento");
            if (existente != null)
                DestruirObjeto(existente.gameObject);

            CriarPontosAbastecimento();
            Debug.Log("[PlantaSceneBuilder] Pontos de abastecimento regenerados.");
        }

        void CriarMarcadorAbastecimento(Transform parent, int id)
        {
            var pos = PlantaLayout.PosicaoPontoAbastecimento(id);
            GameObject marcador;

            if (prefabPilhaMetal != null)
            {
                marcador = Instantiate(prefabPilhaMetal, pos, Quaternion.identity, parent);
                marcador.name = $"Abastecimento_{id:D2}";
                marcador.transform.localScale = escalaPilhaMetal;
                AlinharBaseNoChao(marcador);
            }
            else
            {
                marcador = CriarPilhaMetalProcedural(parent, id, pos);
            }

            var label = PlantaLabel3D.Criar(marcador.transform, new Vector3(0f, alturaLabelAbastecimento, 0f));
            label.DefinirTextoPadrao($"ABAST.\n{id:D2}");
            label.DefinirTexto($"ABAST.\n{id:D2}");
        }

        static GameObject CriarPilhaMetalProcedural(Transform parent, int id, Vector3 posicao)
        {
            var raiz = new GameObject($"Abastecimento_{id:D2}");
            raiz.transform.SetParent(parent);
            raiz.transform.position = posicao;

            var corBase = new Color(0.45f, 0.28f, 0.18f);
            var corFerrugem = new Color(0.55f, 0.32f, 0.2f);
            CriarBlocoPilha(raiz.transform, new Vector3(0f, 0.35f, 0f), new Vector3(2.2f, 0.7f, 2f), corBase, id * 7);
            CriarBlocoPilha(raiz.transform, new Vector3(0.4f, 0.95f, 0.2f), new Vector3(1.5f, 0.55f, 1.4f), corFerrugem, id * 11);
            CriarBlocoPilha(raiz.transform, new Vector3(-0.35f, 1.35f, -0.15f), new Vector3(1.2f, 0.45f, 1.1f), corBase, id * 13);
            CriarBlocoPilha(raiz.transform, new Vector3(0.15f, 1.65f, 0.25f), new Vector3(0.9f, 0.35f, 0.85f), corFerrugem, id * 17);

            return raiz;
        }

        static void CriarBlocoPilha(Transform parent, Vector3 localPos, Vector3 escala, Color cor, int seed)
        {
            var bloco = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bloco.name = "Metal";
            bloco.transform.SetParent(parent);
            bloco.transform.localPosition = localPos;
            bloco.transform.localRotation = Quaternion.Euler(0f, (seed % 30) - 15f, ((seed * 3) % 16) - 8f);
            bloco.transform.localScale = escala;

            var r = bloco.GetComponent<Renderer>();
            if (r != null)
            {
                r.material = new Material(Shader.Find("Standard"));
                r.material.color = cor;
            }

            DestruirObjeto(bloco.GetComponent<Collider>());
        }

        static Material CriarMaterial(string nome, Color cor, float metallic = 0f)
        {
            var shader = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                return null;

            var mat = new Material(shader)
            {
                name = nome,
                color = cor
            };
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Glossiness", 0.28f);
            return mat;
        }

        static GameObject CriarBlocoAmbiente(Transform parent, string nome, Vector3 posicao, Vector3 escala, Material material)
        {
            var bloco = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bloco.name = nome;
            bloco.transform.SetParent(parent);
            bloco.transform.localPosition = posicao;
            bloco.transform.localRotation = Quaternion.identity;
            bloco.transform.localScale = escala;
            AplicarMaterial(bloco, material, Color.gray);
            return bloco;
        }

        GameObject CriarOuInstanciarModelo(Transform parent, GameObject prefab, string nome, Vector3 posicao, Quaternion rotacao, Vector3 escalaFallback, Material materialFallback)
        {
            if (prefab == null)
                return CriarBlocoAmbiente(parent, nome, posicao, escalaFallback, materialFallback);

            var instancia = Instantiate(prefab, parent);
            instancia.name = nome;
            instancia.transform.localPosition = posicao;
            instancia.transform.localRotation = rotacao;
            GarantirCollidersNosRenderers(instancia.transform);
            return instancia;
        }

        void CriarOuInstanciarContainer(Transform parent, string nome, Vector3 posicao, Quaternion rotacao, Material materialFallback)
        {
            if (prefabContainer == null)
            {
                CriarContainer(parent, nome, posicao, rotacao, materialFallback);
                return;
            }

            var instancia = Instantiate(prefabContainer, parent);
            instancia.name = nome;
            instancia.transform.localPosition = posicao;
            instancia.transform.localRotation = rotacao;
            GarantirCollidersNosRenderers(instancia.transform);
        }

        void CriarOuInstanciarTanque(Transform parent, string nome, Vector3 posicao, float raio, float altura, Material materialFallback)
        {
            if (prefabTanqueAuxiliar == null)
            {
                CriarTanqueAuxiliar(parent, nome, posicao, raio, altura, materialFallback);
                return;
            }

            var instancia = Instantiate(prefabTanqueAuxiliar, parent);
            instancia.name = nome;
            instancia.transform.localPosition = posicao;
            GarantirCollidersNosRenderers(instancia.transform);
        }

        void CriarOuInstanciarPipeRack(Transform parent, string nome, Vector3 origem, float comprimento, bool eixoX, Material matTubo, Material matEstrutura)
        {
            if (prefabPipeRack == null)
            {
                CriarPipeRack(parent, nome, origem, comprimento, eixoX, matTubo, matEstrutura);
                return;
            }

            var instancia = Instantiate(prefabPipeRack, parent);
            instancia.name = nome;
            instancia.transform.localPosition = origem;
            instancia.transform.localRotation = eixoX ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);
            GarantirCollidersNosRenderers(instancia.transform);
        }

        static void CriarContainer(Transform parent, string nome, Vector3 posicao, Quaternion rotacao, Material material)
        {
            var root = new GameObject(nome);
            root.transform.SetParent(parent);
            root.transform.localPosition = posicao;
            root.transform.localRotation = rotacao;

            var corpo = CriarBlocoAmbiente(root.transform, "Corpo_Container", Vector3.zero, new Vector3(6f, 2.5f, 2.4f), material);
            GarantirBoxCollider(corpo);

            var matEscuro = CriarMaterial("Detalhe Container Escuro", new Color(0.18f, 0.2f, 0.2f), 0.45f);
            CriarBlocoAmbiente(root.transform, "Porta_Esquerda", new Vector3(-3.05f, 0f, -0.62f), new Vector3(0.08f, 2.35f, 1.1f), matEscuro);
            CriarBlocoAmbiente(root.transform, "Porta_Direita", new Vector3(-3.05f, 0f, 0.62f), new Vector3(0.08f, 2.35f, 1.1f), matEscuro);

            for (int i = -2; i <= 2; i++)
            {
                float x = i * 1.1f;
                CriarBlocoAmbiente(root.transform, "Nervura", new Vector3(x, 0f, -1.23f), new Vector3(0.08f, 2.45f, 0.06f), matEscuro);
                CriarBlocoAmbiente(root.transform, "Nervura", new Vector3(x, 0f, 1.23f), new Vector3(0.08f, 2.45f, 0.06f), matEscuro);
            }
        }

        static void CriarPipeRack(Transform parent, string nome, Vector3 origem, float comprimento, bool eixoX, Material matTubo, Material matEstrutura)
        {
            var root = new GameObject(nome);
            root.transform.SetParent(parent);
            root.transform.localPosition = origem;

            int modulos = Mathf.Max(2, Mathf.RoundToInt(comprimento / 8f));
            float passo = comprimento / modulos;
            for (int i = 0; i <= modulos; i++)
            {
                float offset = -comprimento * 0.5f + i * passo;
                Vector3 posA = eixoX ? new Vector3(offset, 0f, -1.6f) : new Vector3(-1.6f, 0f, offset);
                Vector3 posB = eixoX ? new Vector3(offset, 0f, 1.6f) : new Vector3(1.6f, 0f, offset);
                CriarBlocoAmbiente(root.transform, "Suporte", posA, new Vector3(0.25f, 6.4f, 0.25f), matEstrutura);
                CriarBlocoAmbiente(root.transform, "Suporte", posB, new Vector3(0.25f, 6.4f, 0.25f), matEstrutura);
            }

            for (int linha = 0; linha < 3; linha++)
            {
                float altura = 2.4f + linha * 0.8f;
                float lateral = -1.2f + linha * 1.2f;
                Vector3 pos = eixoX ? new Vector3(0f, altura, lateral) : new Vector3(lateral, altura, 0f);
                Vector3 escala = eixoX ? new Vector3(comprimento, 0.18f, 0.18f) : new Vector3(0.18f, 0.18f, comprimento);
                CriarBlocoAmbiente(root.transform, "Tubulacao", pos, escala, matTubo);
            }
        }

        static void CriarTanqueAuxiliar(Transform parent, string nome, Vector3 posicao, float raio, float altura, Material material)
        {
            var tanque = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tanque.name = nome;
            tanque.transform.SetParent(parent);
            tanque.transform.localPosition = posicao + Vector3.up * (altura * 0.5f);
            tanque.transform.localScale = new Vector3(raio, altura * 0.5f, raio);
            AplicarMaterial(tanque, material, Color.gray);
        }

        static void CriarCercaPerimetral(Transform parent, Material material)
        {
            const float limite = 46f;
            const float altura = 1.4f;
            CriarBlocoAmbiente(parent, "Cerca_Norte", new Vector3(0f, altura, limite), new Vector3(92f, 0.12f, 0.12f), material);
            CriarBlocoAmbiente(parent, "Cerca_Sul", new Vector3(0f, altura, -limite), new Vector3(92f, 0.12f, 0.12f), material);
            CriarBlocoAmbiente(parent, "Cerca_Leste", new Vector3(limite, altura, 0f), new Vector3(0.12f, 0.12f, 92f), material);
            CriarBlocoAmbiente(parent, "Cerca_Oeste", new Vector3(-limite, altura, 0f), new Vector3(0.12f, 0.12f, 92f), material);

            for (int i = -5; i <= 5; i++)
            {
                float p = i * 8f;
                CriarBlocoAmbiente(parent, "Poste_Cerca", new Vector3(p, altura * 0.5f, limite), new Vector3(0.18f, altura, 0.18f), material);
                CriarBlocoAmbiente(parent, "Poste_Cerca", new Vector3(p, altura * 0.5f, -limite), new Vector3(0.18f, altura, 0.18f), material);
                CriarBlocoAmbiente(parent, "Poste_Cerca", new Vector3(limite, altura * 0.5f, p), new Vector3(0.18f, altura, 0.18f), material);
                CriarBlocoAmbiente(parent, "Poste_Cerca", new Vector3(-limite, altura * 0.5f, p), new Vector3(0.18f, altura, 0.18f), material);
            }
        }

        void CriarParedesLimite(Transform parent)
        {
            const float altura = 6f;
            const float espessura = 1f;
            float limite = Mathf.Max(10f, limiteMapa);
            float comprimento = limite * 2f;

            var root = new GameObject("Limites_Mapa_Colisao");
            root.transform.SetParent(parent);
            root.transform.localPosition = Vector3.zero;

            CriarParedeLimite(root.transform, "Parede_Limite_Norte", new Vector3(0f, altura * 0.5f, limite), new Vector3(comprimento, altura, espessura));
            CriarParedeLimite(root.transform, "Parede_Limite_Sul", new Vector3(0f, altura * 0.5f, -limite), new Vector3(comprimento, altura, espessura));
            CriarParedeLimite(root.transform, "Parede_Limite_Leste", new Vector3(limite, altura * 0.5f, 0f), new Vector3(espessura, altura, comprimento));
            CriarParedeLimite(root.transform, "Parede_Limite_Oeste", new Vector3(-limite, altura * 0.5f, 0f), new Vector3(espessura, altura, comprimento));
        }

        static void CriarParedeLimite(Transform parent, string nome, Vector3 posicao, Vector3 tamanho)
        {
            var parede = new GameObject(nome);
            parede.transform.SetParent(parent);
            parede.transform.localPosition = posicao;
            var collider = parede.AddComponent<BoxCollider>();
            collider.size = tamanho;
        }

        void CriarFundoVisualMapa(Transform parent)
        {
            var root = new GameObject("Fundo_Visual_Mapa");
            root.transform.SetParent(parent);
            root.transform.localPosition = Vector3.zero;

            var material = materialFundoMapa != null ? materialFundoMapa : CriarMaterialFundoMapa();
            float limite = Mathf.Max(10f, limiteMapa + 0.5f);
            float largura = limite * 2f;
            float altura = Mathf.Max(4f, alturaFundoMapa);
            float y = altura * 0.5f;

            CriarPainelFundo(root.transform, "Fundo_Norte", new Vector3(0f, y, limite), Quaternion.Euler(0f, 180f, 0f), new Vector2(largura, altura), material);
            CriarPainelFundo(root.transform, "Fundo_Sul", new Vector3(0f, y, -limite), Quaternion.identity, new Vector2(largura, altura), material);
            CriarPainelFundo(root.transform, "Fundo_Leste", new Vector3(limite, y, 0f), Quaternion.Euler(0f, -90f, 0f), new Vector2(largura, altura), material);
            CriarPainelFundo(root.transform, "Fundo_Oeste", new Vector3(-limite, y, 0f), Quaternion.Euler(0f, 90f, 0f), new Vector2(largura, altura), material);
        }

        Material CriarMaterialFundoMapa()
        {
            var shader = Shader.Find("Unlit/Texture") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Standard");
            if (shader == null)
                return null;

            var mat = new Material(shader)
            {
                name = "Material_Fundo_Visual_Mapa"
            };

            if (imagemFundoMapa != null)
            {
                mat.mainTexture = imagemFundoMapa;
                mat.color = Color.white;
            }
            else
            {
                mat.color = new Color(0.38f, 0.45f, 0.48f);
            }

            return mat;
        }

        static void CriarPainelFundo(Transform parent, string nome, Vector3 posicao, Quaternion rotacao, Vector2 tamanho, Material material)
        {
            var painel = GameObject.CreatePrimitive(PrimitiveType.Quad);
            painel.name = nome;
            painel.transform.SetParent(parent);
            painel.transform.localPosition = posicao;
            painel.transform.localRotation = rotacao;
            painel.transform.localScale = new Vector3(tamanho.x, tamanho.y, 1f);
            AplicarMaterial(painel, material, new Color(0.38f, 0.45f, 0.48f));
            DestruirObjeto(painel.GetComponent<Collider>());
        }

        ReatorView[] CriarReatores()
        {
            var root = new GameObject("Reatores");
            root.transform.SetParent(_rootPlanta.transform);
            var views = new ReatorView[PlantaLayout.NumReatores];

            for (int id = 1; id <= PlantaLayout.NumReatores; id++)
            {
                var pos = PlantaLayout.PosicaoReator(id);
                views[id - 1] = CriarReator(root.transform, id, pos);
            }

            return views;
        }

        ReatorView CriarReator(Transform parent, int id, Vector3 posicao)
        {
            if (prefabReator != null)
                return CriarReatorDePrefab(parent, id, posicao);

            return CriarReatorPrimitivo(parent, id, posicao);
        }

        ReatorView CriarReatorPrimitivo(Transform parent, int id, Vector3 posicao)
        {
            var reator = new GameObject($"Reator_{id:D2}");
            reator.transform.SetParent(parent);
            reator.transform.position = posicao;
            OrientarParaCentro(reator.transform);

            var baseCol = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseCol.name = "Base";
            baseCol.transform.SetParent(reator.transform);
            baseCol.transform.localPosition = Vector3.zero;
            baseCol.transform.localScale = new Vector3(2.5f, 1.5f, 2.5f);
            var baseRenderer = baseCol.GetComponent<Renderer>();
            AplicarMaterial(baseCol, materialReator, new Color(0.2f, 0.55f, 0.85f));

            var indicador = CriarIndicadorNivel(reator.transform);
            var label = PlantaLabel3D.Criar(reator.transform, new Vector3(0f, 4f, 0f));

            var view = reator.AddComponent<ReatorView>();
            view.Configurar(id, indicador, new[] { baseRenderer }, label);
            return view;
        }

        ReatorView CriarReatorDePrefab(Transform parent, int id, Vector3 posicao)
        {
            var instancia = Instantiate(prefabReator, posicao, Quaternion.identity, parent);
            instancia.name = $"Reator_{id:D2}";
            instancia.transform.localScale = escalaReator;
            OrientarParaCentro(instancia.transform);
            AlinharBaseNoChao(instancia);

            var indicador = BuscarFilho(instancia.transform, "IndicadorNivel");
            if (indicador == null)
                indicador = CriarIndicadorNivel(instancia.transform);

            var renderers = ColetarRenderersSilo(instancia.transform);
            var label = BuscarLabel(instancia.transform) ??
                        PlantaLabel3D.Criar(instancia.transform, new Vector3(0f, alturaLabelReator, 0f));

            var view = instancia.GetComponent<ReatorView>();
            if (view == null)
                view = instancia.AddComponent<ReatorView>();
            view.Configurar(id, indicador, renderers, label);
            return view;
        }

        GruaView CriarGrua()
        {
            if (prefabGrua != null)
                return CriarGruaDePrefab();

            return CriarGruaPrimitiva();
        }

        GruaView CriarGruaPrimitiva()
        {
            var grua = new GameObject("Grua");
            grua.transform.SetParent(_rootPlanta.transform);
            grua.transform.position = PlantaLayout.PosicaoPatioGrua();
            grua.transform.localScale = escalaGrua;
            grua.transform.localPosition = posicaoLocalGrua;

            var corpo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            corpo.name = "Corpo";
            corpo.transform.SetParent(grua.transform);
            corpo.transform.localPosition = new Vector3(0f, 2f, 0f);
            corpo.transform.localScale = new Vector3(3f, 0.6f, 2f);
            AplicarMaterial(corpo, materialGrua, new Color(0.85f, 0.45f, 0.1f));

            var gancho = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gancho.name = "Gancho";
            gancho.transform.SetParent(grua.transform);
            gancho.transform.localPosition = new Vector3(0f, 1f, 0f);
            gancho.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
            AplicarMaterial(gancho, materialGrua, new Color(0.9f, 0.9f, 0.2f));

            var label = PlantaLabel3D.Criar(grua.transform, new Vector3(0f, 7f, 0f));
            label.DefinirTextoPadrao("GRUA\nDISPONIVEL\n0 kg\n- -> R-");

            var view = grua.AddComponent<GruaView>();
            view.Configurar(grua.transform, gancho.transform, label);
            return view;
        }

        GruaView CriarGruaDePrefab()
        {
            var instancia = Instantiate(
                prefabGrua,
                PlantaLayout.PosicaoPatioGrua(),
                Quaternion.identity,
                _rootPlanta.transform);
            instancia.name = "Grua";
            instancia.transform.localScale = escalaGrua;
            instancia.transform.localPosition = posicaoLocalGrua;

            var ganchoT = BuscarFilho(instancia.transform, "Gancho") ?? instancia.transform;
            var label = BuscarLabel(instancia.transform) ??
                        PlantaLabel3D.Criar(instancia.transform, new Vector3(0f, alturaLabelGrua, 0f));
            label.DefinirTextoPadrao("GRUA\nDISPONIVEL\n0 kg\n- -> R-");

            var view = instancia.GetComponent<GruaView>();
            if (view == null)
                view = instancia.AddComponent<GruaView>();
            view.Configurar(instancia.transform, ganchoT, label);
            view.AutoConfigurarRig();
            return view;
        }

        void ConfigurarGemeoDigital(ReatorView[] reatores, GruaView grua)
        {
            var mqtt = FindFirstObjectByType<Mqtt.MqttTwinClient>();
            if (mqtt == null)
            {
                var mqttGo = new GameObject("MqttTwinClient");
                mqtt = mqttGo.AddComponent<Mqtt.MqttTwinClient>();
            }

            var controller = FindFirstObjectByType<DigitalTwinController>();
            if (controller == null)
            {
                var ctrlGo = new GameObject("DigitalTwinController");
                controller = ctrlGo.AddComponent<DigitalTwinController>();
            }

            controller.Configurar(mqtt, grua, reatores);

            if (FindFirstObjectByType<MqttStatusHud>() == null)
                mqtt.gameObject.AddComponent<MqttStatusHud>();

            if (FindFirstObjectByType<CreditsPanel>() == null)
                mqtt.gameObject.AddComponent<CreditsPanel>();

            if (FindFirstObjectByType<PlayerControlHud>() == null)
                mqtt.gameObject.AddComponent<PlayerControlHud>();

            CriarOuConfigurarJogador();
        }

        void CriarOuConfigurarJogador()
        {
            if (ExisteRigVr())
                return;

            if (!criarJogadorDesktop)
                return;

            var existente = FindFirstObjectByType<DesktopPlayerController>();
            if (existente != null)
            {
                if (Camera.main != null)
                    existente.Configurar(Camera.main);
                return;
            }

            var camera = Camera.main;
            if (camera == null)
            {
                var camGo = new GameObject("Main Camera");
                camera = camGo.AddComponent<Camera>();
                camera.tag = "MainCamera";
                camGo.AddComponent<AudioListener>();
            }

            var playerGo = new GameObject("Player_Desktop");
            playerGo.transform.position = posicaoInicialJogador;
            playerGo.transform.rotation = Quaternion.Euler(0f, yawInicialJogador, 0f);
            var controller = playerGo.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.32f;
            controller.center = new Vector3(0f, 0.9f, 0f);

            var player = playerGo.AddComponent<DesktopPlayerController>();
            player.Configurar(camera);
        }

        static bool ExisteRigVr()
        {
            foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string nome = t.name.ToLowerInvariant();
                if (nome.Contains("xr origin") || nome.Contains("xr rig") || nome.Contains("xrorigin"))
                    return true;
            }

            return false;
        }

        static Transform CriarIndicadorNivel(Transform parent)
        {
            var indicador = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            indicador.name = "IndicadorNivel";
            indicador.transform.SetParent(parent);
            indicador.transform.localRotation = Quaternion.identity;
            indicador.transform.localScale = new Vector3(0.35f, 0.02f, 0.35f);
            indicador.transform.localPosition = new Vector3(0f, 0.02f, 0f);

            var r = indicador.GetComponent<Renderer>();
            if (r != null)
            {
                r.material = new Material(Shader.Find("Standard"));
                r.material.color = new Color(0.1f, 0.85f, 0.4f, 0.75f);
            }

            DestruirObjeto(indicador.GetComponent<Collider>());
            return indicador.transform;
        }

        static Renderer[] ColetarRenderersSilo(Transform raiz)
        {
            var todos = raiz.GetComponentsInChildren<Renderer>(true);
            var lista = new System.Collections.Generic.List<Renderer>();
            foreach (var r in todos)
            {
                if (r.name.Contains("Indicador") || r.name.Contains("Label"))
                    continue;
                lista.Add(r);
            }
            return lista.ToArray();
        }

        static PlantaLabel3D BuscarLabel(Transform raiz)
        {
            foreach (var label in raiz.GetComponentsInChildren<PlantaLabel3D>(true))
                return label;
            return null;
        }

        static void AlinharBaseNoChao(GameObject go)
        {
            var renderers = ColetarRenderersSilo(go.transform);
            if (renderers.Length == 0)
                return;

            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            float dy = -bounds.min.y;
            if (Mathf.Abs(dy) > 0.001f)
                go.transform.position += new Vector3(0f, dy, 0f);
        }

        static void AplicarMaterial(GameObject go, Material mat, Color cor)
        {
            var r = go.GetComponent<Renderer>();
            if (r == null) return;
            if (mat != null)
                r.material = mat;
            else
                r.material.color = cor;
        }

        static void DestruirObjeto(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying)
                Destroy(obj);
            else
                DestroyImmediate(obj);
        }

        static void OrientarParaCentro(Transform t)
        {
            var dir = PlantaLayout.CentroPlanta - t.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f)
                t.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        }

        static Transform BuscarFilho(Transform raiz, string nome)
        {
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.Equals(nome, System.StringComparison.OrdinalIgnoreCase))
                    return t;
            }
            return null;
        }
    }
}
