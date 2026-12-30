using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Istanbul1
{
    /// Sağ tık basılı: bak. WASD: hareket. E/Q: yüksel/alçal. Shift: hızlı. Tekerlek: hız.
    public class FreeFlyCamera : MonoBehaviour
    {
        public float speed = 12f;
        public float fastMultiplier = 5f;
        public float sensitivity = 0.12f;
        public float smoothing = 10f;

        float yaw, pitch;
        Vector3 velocity;

        void OnEnable()
        {
            Vector3 e = transform.eulerAngles;
            yaw = e.y;
            pitch = e.x > 180f ? e.x - 360f : e.x;
        }

        void OnDisable() => Lock(false);

        static void Lock(bool value)
        {
            Cursor.lockState = value ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !value;
        }

        void Update()
        {
            Vector3 move = Vector3.zero;
            Vector2 look = Vector2.zero;
            bool looking, fast;
            float scroll;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null || mouse == null) return;
            if (kb.wKey.isPressed) move.z += 1;
            if (kb.sKey.isPressed) move.z -= 1;
            if (kb.dKey.isPressed) move.x += 1;
            if (kb.aKey.isPressed) move.x -= 1;
            if (kb.eKey.isPressed) move.y += 1;
            if (kb.qKey.isPressed) move.y -= 1;
            fast = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            looking = mouse.rightButton.isPressed;
            if (looking) look = mouse.delta.ReadValue();
            scroll = mouse.scroll.ReadValue().y;
#else
            if (Input.GetKey(KeyCode.W)) move.z += 1;
            if (Input.GetKey(KeyCode.S)) move.z -= 1;
            if (Input.GetKey(KeyCode.D)) move.x += 1;
            if (Input.GetKey(KeyCode.A)) move.x -= 1;
            if (Input.GetKey(KeyCode.E)) move.y += 1;
            if (Input.GetKey(KeyCode.Q)) move.y -= 1;
            fast = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            looking = Input.GetMouseButton(1);
            if (looking) look = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 15f;
            scroll = Input.mouseScrollDelta.y;
#endif
            Lock(looking);
            if (scroll != 0f) speed = Mathf.Clamp(speed * (scroll > 0f ? 1.15f : 0.87f), 2f, 80f);

            yaw += look.x * sensitivity;
            pitch = Mathf.Clamp(pitch - look.y * sensitivity, -89f, 89f);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);

            Vector3 flat = transform.rotation * new Vector3(move.x, 0f, move.z);
            Vector3 target = Vector3.ClampMagnitude(flat + Vector3.up * move.y, 1f) * speed * (fast ? fastMultiplier : 1f);
            velocity = Vector3.Lerp(velocity, target, 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime));
            transform.position += velocity * Time.unscaledDeltaTime;
        }
    }
}
