using System.IO;
using System.IO.Compression;
using GemeoDigital.Planta;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GemeoDigital.Editor
{
    public static class GemeoDigitalPrefabSetup
    {
        const string ProjectRoot = "Assets/_Project/GemeoDigital";
        const string ModelsRoot = ProjectRoot + "/Art/Models";
        const string PrefabsRoot = ProjectRoot + "/Prefabs";
        const string GruaFbx = ModelsRoot + "/Grua/kb_403.fbx";
        const string SiloFbx = ModelsRoot + "/Reator/Silo.fbx";
        const string ZipScrapMetal = ModelsRoot + "/Abastecimento/scrap_metal.zip";
        const string PastaScrapMetal = ModelsRoot + "/Abastecimento/ScrapMetal";
        const string GltfScrapMetal = ModelsRoot + "/Abastecimento/ScrapMetal/scene.gltf";
        const string FbxScrapMetal = ModelsRoot + "/Abastecimento/ScrapMetalPile.fbx";
        const string PrefabGrua = PrefabsRoot + "/Grua/Grua_KB403.prefab";
        const string PrefabReator = PrefabsRoot + "/Reator/Reator_Silo.prefab";
        const string PrefabPilha = PrefabsRoot + "/Abastecimento/PilhaMetal.prefab";
        const string CenaPrincipal = ProjectRoot + "/Scenes/Cena_Grua.unity";

        static readonly string[] CaminhosModeloPilha =
        {
            GltfScrapMetal,
            FbxScrapMetal,
            ModelsRoot + "/Abastecimento/scene.gltf",
        };

        [MenuItem("Gêmeo Digital/3. Criar prefabs e aplicar na cena")]
        static void CriarPrefabsEAplicar()
        {
            var gruaPrefab = CriarPrefabGrua();
            var reatorPrefab = CriarPrefabReator();

            if (gruaPrefab == null || reatorPrefab == null)
            {
                EditorUtility.DisplayDialog(
                    "Modelos não encontrados",
                    "Confirme que existem:\n" + GruaFbx + "\n" + SiloFbx,
                    "OK");
                return;
            }

            var root = GameObject.Find("GemeoDigital_Root") ?? new GameObject("GemeoDigital_Root");
            var builder = root.GetComponent<PlantaSceneBuilder>() ?? root.AddComponent<PlantaSceneBuilder>();

            var so = new SerializedObject(builder);
            so.FindProperty("prefabGrua").objectReferenceValue = gruaPrefab;
            so.FindProperty("prefabReator").objectReferenceValue = reatorPrefab;
            so.FindProperty("modoInicializacao").enumValueIndex = (int)ModoInicializacaoPlanta.UsarCenaSalva;
            so.FindProperty("escalaReator").vector3Value = new Vector3(1.2f, 1.2f, 1.2f);
            so.FindProperty("escalaGrua").vector3Value = new Vector3(0.2f, 0.2f, 0.4f);
            so.FindProperty("posicaoLocalGrua").vector3Value = new Vector3(0f, -0.65f, 0f);
            so.ApplyModifiedPropertiesWithoutUndo();

            builder.GerarCena();
            GemeoDigitalMenu.PosicionarCameraEditorPublico();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            EditorUtility.DisplayDialog("Pronto", "Prefabs Silo + KB-403 aplicados.\nSalve a cena (Ctrl+S).", "OK");
        }

        [MenuItem("Gêmeo Digital/4. Salvar ajustes da grua no builder")]
        static void SalvarAjustesGrua()
        {
            var planta = GameObject.Find("Planta_Quimica");
            var grua = planta != null ? planta.transform.Find("Grua") : null;
            var builder = Object.FindFirstObjectByType<PlantaSceneBuilder>();

            if (grua == null || builder == null)
            {
                EditorUtility.DisplayDialog("Erro", "Não encontrei Planta_Quimica/Grua ou PlantaSceneBuilder.", "OK");
                return;
            }

            var so = new SerializedObject(builder);
            so.FindProperty("escalaGrua").vector3Value = grua.localScale;
            so.FindProperty("posicaoLocalGrua").vector3Value = grua.localPosition;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            Debug.Log($"[Gêmeo Digital] Grua salva: escala={grua.localScale}, pos={grua.localPosition}");
            EditorUtility.DisplayDialog(
                "Ajustes salvos",
                "Escala e posição da grua foram gravadas no PlantaSceneBuilder.\n" +
                "Use modo 'Regenerar no Play' se quiser recriar a cena com esses valores.\nSalve a cena (Ctrl+S).",
                "OK");
        }

        [MenuItem("Gêmeo Digital/5. Criar prefab pilha de metal (abastecimento)")]
        static void CriarPrefabPilhaMetalMenu()
        {
            if (!ExtrairZipScrapMetalSeNecessario())
            {
                EditorUtility.DisplayDialog(
                    "Modelo não encontrado",
                    "Coloque scrap_metal.zip ou scene.gltf em " + ModelsRoot + "/Abastecimento/\n" +
                    "Ver Docs/MODELOS_3D.md",
                    "OK");
                return;
            }

            var prefab = CriarPrefabPilhaMetal();
            if (prefab == null)
            {
                EditorUtility.DisplayDialog("Erro", "Não foi possível importar o modelo de pilha.", "OK");
                return;
            }

            VincularPrefabPilhaNoBuilder(prefab);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorUtility.DisplayDialog(
                "Prefab criado",
                "PilhaMetal.prefab salvo.\nUse o menu 6 para aplicar na cena.",
                "OK");
        }

        [MenuItem("Gêmeo Digital/6. Extrair zip e aplicar pilha nos pontos de abastecimento")]
        static void ExtrairEAplicarPilhaMenu()
        {
            if (!AplicarPilhaMetalAbastecimento())
            {
                EditorUtility.DisplayDialog(
                    "Falha",
                    "Não foi possível extrair/importar o modelo.\n" +
                    "Confirme scrap_metal.zip em " + ModelsRoot + "/Abastecimento/",
                    "OK");
                return;
            }

            EditorUtility.DisplayDialog(
                "Pronto",
                "Pilha de metal aplicada nos 4 pontos de abastecimento.\nSalve a cena (Ctrl+S).",
                "OK");
        }

        /// <summary>Entrada para Unity -batchmode -executeMethod</summary>
        public static void AplicarPilhaMetalAbastecimentoBatch()
        {
            AplicarPilhaMetalAbastecimento();
        }

        static bool AplicarPilhaMetalAbastecimento()
        {
            if (!File.Exists(CenaPrincipal))
            {
                Debug.LogError($"Cena não encontrada: {CenaPrincipal}");
                return false;
            }

            EditorSceneManager.OpenScene(CenaPrincipal);

            if (!ExtrairZipScrapMetalSeNecessario())
                return false;

            AssetDatabase.Refresh();
            AssetDatabase.ImportAsset(GltfScrapMetal, ImportAssetOptions.ForceUpdate);

            var prefab = CriarPrefabPilhaMetal();
            if (prefab == null)
                return false;

            var builder = VincularPrefabPilhaNoBuilder(prefab);
            if (builder == null)
                return false;

            builder.RegenerarPontosAbastecimento();
            ScrapMetalMaterialFix.CorrigirTexturasPilhaMetal();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();

            Debug.Log("[Gêmeo Digital] Pilha de metal aplicada nos pontos de abastecimento.");
            return true;
        }

        static PlantaSceneBuilder VincularPrefabPilhaNoBuilder(GameObject prefab)
        {
            var root = GameObject.Find("GemeoDigital_Root") ?? new GameObject("GemeoDigital_Root");
            var builder = root.GetComponent<PlantaSceneBuilder>() ?? root.AddComponent<PlantaSceneBuilder>();

            var so = new SerializedObject(builder);
            so.FindProperty("prefabPilhaMetal").objectReferenceValue = prefab;
            so.FindProperty("escalaPilhaMetal").vector3Value = new Vector3(1.8f, 1.8f, 1.8f);
            so.FindProperty("alturaLabelAbastecimento").floatValue = 2.2f;
            so.ApplyModifiedPropertiesWithoutUndo();
            return builder;
        }

        static bool ExtrairZipScrapMetalSeNecessario()
        {
            if (File.Exists(PathAbs(GltfScrapMetal)))
                return true;

            var zipAbs = PathAbs(ZipScrapMetal);
            if (!File.Exists(zipAbs))
                return CarregarModeloPilhaAsset() != null;

            EnsureFolder(PastaScrapMetal);
            var tempDir = Path.Combine(Path.GetDirectoryName(zipAbs)!, "_scrap_metal_tmp");
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, true);

            ZipFile.ExtractToDirectory(zipAbs, tempDir);

            foreach (var file in Directory.GetFiles(tempDir, "*", SearchOption.AllDirectories))
            {
                var rel = Path.GetRelativePath(tempDir, file);
                var dest = Path.Combine(PathAbs(PastaScrapMetal), rel);
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                File.Copy(file, dest, true);
            }

            Directory.Delete(tempDir, true);
            AssetDatabase.Refresh();
            Debug.Log("[Gêmeo Digital] scrap_metal.zip extraído para ScrapMetal/");
            return File.Exists(PathAbs(GltfScrapMetal));
        }

        static GameObject CriarPrefabPilhaMetal()
        {
            var asset = CarregarModeloPilhaAsset();
            if (asset == null)
            {
                Debug.LogError("[Gêmeo Digital] Modelo de pilha não encontrado (gltf/fbx).");
                return null;
            }

            var root = new GameObject("PilhaMetal");
            var modelo = PrefabUtility.InstantiatePrefab(asset) as GameObject;
            if (modelo == null)
            {
                Object.DestroyImmediate(root);
                Debug.LogError("[Gêmeo Digital] Falha ao instanciar modelo de pilha.");
                return null;
            }

            modelo.transform.SetParent(root.transform);
            modelo.transform.localPosition = Vector3.zero;
            modelo.transform.localRotation = Quaternion.identity;
            modelo.transform.localScale = Vector3.one;
            AlinharModeloNoChao(modelo);

            var prefab = SalvarPrefabAbastecimento(root, PrefabPilha);
            ScrapMetalMaterialFix.CorrigirTexturasPilhaMetal();
            return prefab;
        }

        static GameObject CarregarModeloPilhaAsset()
        {
            foreach (var path in CaminhosModeloPilha)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset != null)
                    return asset;
            }

            return null;
        }

        static string PathAbs(string assetsPath) =>
            Path.Combine(Application.dataPath, assetsPath["Assets/".Length..].Replace('/', Path.DirectorySeparatorChar));

        static GameObject SalvarPrefabAbastecimento(GameObject instancia, string path)
        {
            EnsureFolder(PrefabsRoot + "/Abastecimento");
            return SalvarPrefab(instancia, path);
        }

        static GameObject CriarPrefabGrua()
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(GruaFbx);
            if (asset == null)
            {
                Debug.LogError($"FBX não encontrado: {GruaFbx}");
                return null;
            }

            var root = new GameObject("Grua_KB403");
            var modelo = PrefabUtility.InstantiatePrefab(asset) as GameObject;
            modelo.transform.SetParent(root.transform);
            modelo.transform.localPosition = Vector3.zero;
            modelo.transform.localRotation = Quaternion.identity;
            modelo.transform.localScale = Vector3.one;

            var gancho = new GameObject("Gancho");
            gancho.transform.SetParent(root.transform);
            gancho.transform.localPosition = new Vector3(0f, 2f, 8f);

            return SalvarPrefab(root, PrefabGrua);
        }

        static GameObject CriarPrefabReator()
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(SiloFbx);
            if (asset == null)
            {
                Debug.LogError($"FBX não encontrado: {SiloFbx}");
                return null;
            }

            var root = new GameObject("Reator_Silo");
            var silo = PrefabUtility.InstantiatePrefab(asset) as GameObject;
            silo.name = "ModeloSilo";
            silo.transform.SetParent(root.transform);
            silo.transform.localPosition = Vector3.zero;
            silo.transform.localRotation = Quaternion.identity;
            silo.transform.localScale = Vector3.one;

            AlinharModeloNoChao(silo);

            var indicador = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            indicador.name = "IndicadorNivel";
            indicador.transform.SetParent(root.transform);
            indicador.transform.localRotation = Quaternion.identity;
            indicador.transform.localScale = new Vector3(0.35f, 0.02f, 0.35f);
            indicador.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            var renderer = indicador.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.material = new Material(Shader.Find("Standard"));
                renderer.material.color = new Color(0.1f, 0.85f, 0.4f, 0.75f);
            }
            Object.DestroyImmediate(indicador.GetComponent<Collider>());

            return SalvarPrefab(root, PrefabReator);
        }

        static void AlinharModeloNoChao(GameObject modelo)
        {
            var renderers = modelo.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;

            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            modelo.transform.localPosition = new Vector3(0f, -bounds.min.y + modelo.transform.position.y, 0f);
        }

        static GameObject SalvarPrefab(GameObject instancia, string path)
        {
            EnsureFolder(PrefabsRoot + "/Grua");
            EnsureFolder(PrefabsRoot + "/Reator");
            var prefab = PrefabUtility.SaveAsPrefabAsset(instancia, path);
            Object.DestroyImmediate(instancia);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return prefab;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            var parts = path.Split('/');
            var current = parts[0];
            for (var i = 1; i < parts.Length; i++)
            {
                var next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
