using GemeoDigital.Planta;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GemeoDigital.Editor
{
    public static class GemeoDigitalMenu
    {
        [MenuItem("Gemeo Digital/1. Configurar cena de teste")]
        static void ConfigurarCena()
        {
            var root = ObterOuCriarRoot();
            if (root.GetComponent<PlantaSceneBuilder>() == null)
                root.AddComponent<PlantaSceneBuilder>();

            PosicionarCameraEditor();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = root;

            Debug.Log(
                "[Gemeo Digital] Objeto 'GemeoDigital_Root' criado. " +
                "Use o menu '2. Gerar planta na cena' ou pressione Play.");
        }

        [MenuItem("Gemeo Digital/2. Gerar planta na cena (sem Play)")]
        static void GerarPlantaNaCena()
        {
            var root = ObterOuCriarRoot();
            var builder = root.GetComponent<PlantaSceneBuilder>();
            if (builder == null)
                builder = root.AddComponent<PlantaSceneBuilder>();

            builder.GerarCena();
            PosicionarCameraEditor();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = GameObject.Find("Planta_Quimica") ?? root;

            Debug.Log("[Gemeo Digital] Planta gerada. Salve a cena (Ctrl+S).");
        }

        [MenuItem("Gemeo Digital/3. Atualizar ambiente externo")]
        static void AtualizarAmbienteExterno()
        {
            var root = ObterOuCriarRoot();
            var builder = root.GetComponent<PlantaSceneBuilder>();
            if (builder == null)
                builder = root.AddComponent<PlantaSceneBuilder>();

            builder.AtualizarAmbienteExterno();
            PosicionarCameraEditor();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            Debug.Log("[Gemeo Digital] Ambiente externo atualizado. Salve a cena (Ctrl+S).");
        }

        [MenuItem("Gemeo Digital/4. Atualizar colisoes")]
        static void AtualizarColisoes()
        {
            var root = ObterOuCriarRoot();
            var builder = root.GetComponent<PlantaSceneBuilder>();
            if (builder == null)
                builder = root.AddComponent<PlantaSceneBuilder>();

            builder.AtualizarColisoesFisicas();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            Debug.Log("[Gemeo Digital] Colisoes atualizadas. Salve a cena (Ctrl+S).");
        }

        [MenuItem("Gemeo Digital/Abrir pasta do projeto")]
        static void AbrirPasta()
        {
            EditorUtility.RevealInFinder(Application.dataPath);
        }

        static GameObject ObterOuCriarRoot()
        {
            var root = GameObject.Find("GemeoDigital_Root");
            if (root == null)
                root = new GameObject("GemeoDigital_Root");
            return root;
        }

        public static void PosicionarCameraEditorPublico() => PosicionarCameraEditor();

        static void PosicionarCameraEditor()
        {
            var cam = Camera.main;
            if (cam == null) return;
            var centro = PlantaLayout.CentroPlanta + Vector3.up * 2f;
            cam.transform.position = new Vector3(0f, 42f, -38f);
            cam.transform.LookAt(centro);
            SceneView.lastActiveSceneView?.Frame(PlantaLayout.BoundsPlanta(), false);
        }
    }
}
