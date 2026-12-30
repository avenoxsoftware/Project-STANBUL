using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Istanbul1
{
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IDragHandler
    {
        public GameAction action;
        public Image background;
        public Color idle = new Color(0f, 0f, 0f, 0.45f);
        public Color pressed = new Color(1f, 0.65f, 0.1f, 0.75f);
        int pointer = int.MinValue;

        public void OnPointerDown(PointerEventData e)
        {
            if (pointer != int.MinValue) return;
            pointer = e.pointerId;
            GameInput.Press(action);
            Paint(true);
        }

        // ATEŞ butonunda parmağı kaydırarak aynı anda nişan düzeltilebilir
        public void OnDrag(PointerEventData e)
        {
            if (action == GameAction.Fire) GameInput.AddLook(e.delta * (1080f / Mathf.Max(1, Screen.height)));
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId == pointer) Up();
        }

        public void OnPointerExit(PointerEventData e)
        {
            if (e.pointerId == pointer) Up();
        }

        void OnEnable() => Paint(false);

        void OnDisable()
        {
            if (pointer != int.MinValue) Up();
        }

        void Up()
        {
            pointer = int.MinValue;
            GameInput.Release(action);
            Paint(false);
        }

        void Paint(bool down)
        {
            if (background == null) return;
            bool on = down || (action == GameAction.RunToggle && GameInput.RunToggled)
                           || (action == GameAction.Aim && GameInput.AimToggled);
            background.color = on ? pressed : idle;
        }
    }
}
