using UnityEngine;

namespace GemeoDigital.UI
{
    /// <summary>Rotulo 3D simples (TextMesh nativo, sem pacote TextMeshPro).</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(TextMesh))]
    public class PlantaLabel3D : MonoBehaviour
    {
        [SerializeField, TextArea(1, 4)] string textoPadrao;

        TextMesh _mesh;

        void Awake()
        {
            AplicarConfiguracao();
        }

        void OnEnable()
        {
            AplicarConfiguracao();
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            AplicarConfiguracao();
        }
#endif

        public static PlantaLabel3D Criar(Transform parent, Vector3 localPos)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            return go.AddComponent<PlantaLabel3D>();
        }

        public void DefinirTextoPadrao(string texto, bool aplicarSeVazio = true)
        {
            textoPadrao = texto;
            AplicarConfiguracao();
            if (_mesh == null)
                return;

            if (aplicarSeVazio && string.IsNullOrWhiteSpace(_mesh.text))
                _mesh.text = textoPadrao;
        }

        public void DefinirTexto(string texto)
        {
            AplicarConfiguracao();
            if (_mesh == null)
                return;

            _mesh.text = texto;
        }

        void AplicarConfiguracao()
        {
            if (_mesh == null)
                _mesh = GetComponent<TextMesh>();

            if (_mesh == null)
                return;

            _mesh.anchor = TextAnchor.MiddleCenter;
            _mesh.alignment = TextAlignment.Center;
            _mesh.fontSize = 48;
            _mesh.characterSize = 0.08f;
            _mesh.color = Color.white;

            if (string.IsNullOrWhiteSpace(_mesh.text) && !string.IsNullOrWhiteSpace(textoPadrao))
                _mesh.text = textoPadrao;
        }
    }
}
