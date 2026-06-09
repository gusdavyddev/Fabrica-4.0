using GemeoDigital.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GemeoDigital.Editor
{
    /// <summary>
    /// Corrige materiais quebrados do import glTFast (texturas em slots errados).
    /// </summary>
    public static class ScrapMetalMaterialFix
    {
        const string ProjectRoot = "Assets/_Project/GemeoDigital";
        const string ScrapMetalRoot = ProjectRoot + "/Art/Models/Abastecimento/ScrapMetal";
        const string MaterialPath = ScrapMetalRoot + "/Materials/PilhaMetal.mat";
        const string BaseColorPath = ScrapMetalRoot + "/textures/DefaultMaterial_baseColor.jpeg";
        const string MetallicRoughnessPath = ScrapMetalRoot + "/textures/DefaultMaterial_metallicRoughness.png";
        const string NormalPath = ScrapMetalRoot + "/textures/DefaultMaterial_normal.png";
        const string CenaPrincipal = ProjectRoot + "/Scenes/Cena_Grua.unity";
        const string PrefabPilha = ProjectRoot + "/Prefabs/Abastecimento/PilhaMetal.prefab";

        [MenuItem("Gêmeo Digital/7. Corrigir texturas da pilha de metal")]
        public static void CorrigirTexturasMenu()
        {
            if (!CorrigirTexturasPilhaMetal())
            {
                EditorUtility.DisplayDialog("Erro", "Não foi possível corrigir o material PilhaMetal.", "OK");
                return;
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("Pronto", "Texturas aplicadas em todas as pilhas de abastecimento.\nSalve a cena (Ctrl+S).", "OK");
        }

        public static void CorrigirTexturasPilhaMetalBatch()
        {
            EditorSceneManager.OpenScene(CenaPrincipal);
            CorrigirTexturasPilhaMetal();
            EditorSceneManager.SaveOpenScenes();
        }

        public static bool CorrigirTexturasPilhaMetal()
        {
            CorrigirImportacaoTexturas();
            var material = ObterOuCriarMaterialPilha();
            if (material == null)
                return false;

            int count = 0;
            foreach (var renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!PertenceAbastecimento(renderer.transform))
                    continue;

                if (!DeveReceberMaterialPilha(renderer))
                {
                    RestaurarMaterialLabel(renderer);
                    continue;
                }

                AplicarMaterial(renderer, material);
                count++;
            }

            RestaurarLabelsNaCena();

            AplicarMaterialNoPrefabAsset(material);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ScrapMetalMaterialFix] Material aplicado em {count} renderers + prefab.");
            return true;
        }

        static void CorrigirImportacaoTexturas()
        {
            ConfigurarTextura(BaseColorPath, sRgb: true, normal: false);
            ConfigurarTextura(MetallicRoughnessPath, sRgb: false, normal: false);
            ConfigurarTextura(NormalPath, sRgb: false, normal: true);
            AssetDatabase.Refresh();
        }

        static void ConfigurarTextura(string path, bool sRgb, bool normal)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                return;

            importer.sRGBTexture = sRgb;
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.SaveAndReimport();
        }

        static Material ObterOuCriarMaterialPilha()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material != null)
                return material;

            var shader = Shader.Find("glTF/PBR") ?? Shader.Find("Standard");
            material = new Material(shader);

            var baseColor = AssetDatabase.LoadAssetAtPath<Texture2D>(BaseColorPath);
            var metallicRoughness = AssetDatabase.LoadAssetAtPath<Texture2D>(MetallicRoughnessPath);
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(NormalPath);

            if (shader.name.Contains("glTF"))
            {
                material.SetTexture("baseColorTexture", baseColor);
                material.SetTexture("metallicRoughnessTexture", metallicRoughness);
                material.SetTexture("normalTexture", normal);
                material.SetTexture("occlusionTexture", metallicRoughness);
                material.SetFloat("metallicFactor", 1f);
                material.SetFloat("roughnessFactor", 1f);
                material.SetFloat("_CullMode", 0f);
                material.doubleSidedGI = true;
            }
            else
            {
                material.SetTexture("_MainTex", baseColor);
                material.SetTexture("_MetallicGlossMap", metallicRoughness);
                material.SetTexture("_BumpMap", normal);
                material.EnableKeyword("_METALLICGLOSSMAP");
                material.EnableKeyword("_NORMALMAP");
            }

            AssetDatabase.CreateAsset(material, MaterialPath);
            AssetDatabase.SaveAssets();
            return material;
        }

        static bool DeveReceberMaterialPilha(MeshRenderer renderer)
        {
            if (renderer.GetComponent<PlantaLabel3D>() != null)
                return false;
            if (renderer.GetComponent<TextMesh>() != null)
                return false;
            if (renderer.gameObject.name == "Label")
                return false;

            var t = renderer.transform;
            while (t != null)
            {
                if (t.name == "Label" || t.GetComponent<PlantaLabel3D>() != null)
                    return false;
                t = t.parent;
            }

            return true;
        }

        static void RestaurarLabelsNaCena()
        {
            foreach (var label in Object.FindObjectsByType<PlantaLabel3D>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var renderer = label.GetComponent<MeshRenderer>();
                if (renderer != null)
                    RestaurarMaterialLabel(renderer);
            }
        }

        static void RestaurarMaterialLabel(MeshRenderer renderer)
        {
            var textMesh = renderer.GetComponent<TextMesh>();
            if (textMesh == null || textMesh.font == null)
                return;

            renderer.sharedMaterial = textMesh.font.material;
            textMesh.color = Color.white;
            EditorUtility.SetDirty(renderer);
        }

        static bool PertenceAbastecimento(Transform t)
        {
            var atual = t;
            while (atual != null)
            {
                var nome = atual.name;
                if (nome.StartsWith("Abastecimento_") || nome == "PilhaMetal" || nome == "PontosAbastecimento")
                    return true;
                atual = atual.parent;
            }

            return false;
        }

        static void AplicarMaterial(MeshRenderer renderer, Material material)
        {
            var slots = renderer.sharedMaterials;
            if (slots == null || slots.Length == 0)
            {
                renderer.sharedMaterial = material;
                return;
            }

            for (int i = 0; i < slots.Length; i++)
                slots[i] = material;
            renderer.sharedMaterials = slots;
            EditorUtility.SetDirty(renderer);
        }

        static void AplicarMaterialNoPrefabAsset(Material material)
        {
            var prefabRoot = PrefabUtility.LoadPrefabContents(PrefabPilha);
            if (prefabRoot == null)
                return;

            foreach (var renderer in prefabRoot.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!DeveReceberMaterialPilha(renderer))
                    continue;
                AplicarMaterial(renderer, material);
            }

            PrefabUtility.SaveAsPrefabAsset(prefabRoot, PrefabPilha);
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }
    }
}
