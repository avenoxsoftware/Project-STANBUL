using UnityEngine;
using UnityEngine.EventSystems;

namespace Istanbul1
{
    /// Ekranın sağ yarısı: parmak kaydırma kamerayı döndürür.
    public class TouchLookArea : MonoBehaviour, IDragHandler
    {
        public void OnDrag(PointerEventData e)
        {
            // Editörde sağ tık bakışı GameInput okur; çift sayma olmasın
            if (e.button != PointerEventData.InputButton.Left) return;
            GameInput.AddLook(e.delta * (1080f / Mathf.Max(1, Screen.height)));
        }
    }
}
