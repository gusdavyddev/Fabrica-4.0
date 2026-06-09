using UnityEngine;

namespace GemeoDigital.UI
{
    /// <summary>Exibe créditos CC BY dos modelos 3D (canto inferior).</summary>
    public class CreditsPanel : MonoBehaviour
    {
        void OnGUI()
        {
            var estilo = new GUIStyle(GUI.skin.box)
            {
                fontSize = 11,
                alignment = TextAnchor.LowerLeft,
                wordWrap = true
            };
            const string texto =
                "3D: Tower crane KB-403 by Randonavt (CC BY) | Low Poly Silo by CevoCreative (CC BY)";
            GUI.Box(new Rect(10, Screen.height - 36, 620, 28), texto, estilo);
        }
    }
}
