using UnityEngine;
using UnityEngine.EventSystems;

namespace Istanbul1
{
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform knob;
        public float radius = 120f;
        public float deadZone = 0.12f;
        int pointer = int.MinValue;

        public void OnPointerDown(PointerEventData e)
        {
            if (pointer != int.MinValue) return;
            pointer = e.pointerId;
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != pointer) return;
            var rect = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out var p))
                return;
            p -= rect.rect.center;
            Vector2 v = Vector2.ClampMagnitude(p / radius, 1f);
            knob.anchoredPosition = v * radius;
            GameInput.SetJoystick(v.magnitude < deadZone ? Vector2.zero : v);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId == pointer) ResetStick();
        }

        void OnDisable() => ResetStick();

        void ResetStick()
        {
            pointer = int.MinValue;
            if (knob != null) knob.anchoredPosition = Vector2.zero;
            GameInput.SetJoystick(Vector2.zero);
        }
    }
}
