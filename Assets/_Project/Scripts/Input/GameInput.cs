using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Istanbul1
{
    public enum GameAction { Jump, RunToggle, Interact, Gas, Brake, Handbrake, Left, Right, DayNight, Rain, Holster, Aim, Fire, Reload, Phone }

    /// Dokunmatik arayüz ile klavye/fareyi tek noktada birleştirir. Çalışırken GC üretmez.
    [DefaultExecutionOrder(-100)]
    public class GameInput : MonoBehaviour
    {
        const int Count = 15;
        static readonly bool[] held = new bool[Count];
        static readonly int[] pressedFrame = new int[Count];
        static Vector2 joystick, lookAccum, keyMove;
        static bool aimToggled, mouseAim, runToggled, keyRun, keyGas, keyBrake, keyHand, keyLeft, keyRight;

        public static bool Blocked;   // menü / duraklatma
        public static Vector2 Look { get; private set; }   // bu karedeki bakış (1080p pikseli)
        public static Vector2 Move => keyMove.sqrMagnitude > 0f ? keyMove.normalized : joystick;
        public static bool Run => keyRun || runToggled || (keyMove == Vector2.zero && joystick.magnitude > 0.95f);
        public static bool RunToggled => runToggled;
        public static bool AimToggled => aimToggled;
        public static bool Aiming => aimToggled || mouseAim;
        public static void ClearAim() => aimToggled = false;
        public static float Throttle => keyGas || held[(int)GameAction.Gas] ? 1f : 0f;
        public static float Brake => keyBrake || held[(int)GameAction.Brake] ? 1f : 0f;
        public static bool Handbrake => keyHand || held[(int)GameAction.Handbrake];
        public static float Steer =>
            (keyRight || held[(int)GameAction.Right] ? 1f : 0f) - (keyLeft || held[(int)GameAction.Left] ? 1f : 0f);

        public static void SetJoystick(Vector2 v) => joystick = v;
        public static void AddLook(Vector2 delta) => lookAccum += delta;

        public static void Press(GameAction a)
        {
            held[(int)a] = true;
            pressedFrame[(int)a] = Time.frameCount;
            if (a == GameAction.RunToggle) runToggled = !runToggled;
            if (a == GameAction.Aim) aimToggled = !aimToggled;
        }

        public static void Release(GameAction a) => held[(int)a] = false;

        /// Bir basışı yalnızca tek bir sistem tüketebilir.
        public static bool Consume(GameAction a)
        {
            int f = pressedFrame[(int)a];
            if (f < 0 || Time.frameCount - f > 1) return false;
            pressedFrame[(int)a] = -1;
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetAll()
        {
            for (int i = 0; i < Count; i++) { held[i] = false; pressedFrame[i] = -1; }
            joystick = lookAccum = keyMove = Vector2.zero;
            Look = Vector2.zero;
            aimToggled = mouseAim = runToggled = keyRun = keyGas = keyBrake = keyHand = keyLeft = keyRight = false;
        }

        void Awake() => Application.targetFrameRate = 60;

        void OnApplicationFocus(bool focus)
        {
            if (!focus) ResetAll();
        }

#if UNITY_EDITOR || UNITY_STANDALONE
        readonly List<RaycastResult> uiHits = new List<RaycastResult>(8);
        PointerEventData probe;

        bool PointerOnControl(Vector2 position)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            if (probe == null) probe = new PointerEventData(es);
            probe.position = position;
            uiHits.Clear();
            es.RaycastAll(probe, uiHits);
            return uiHits.Count > 0 && uiHits[0].gameObject.GetComponent<TouchLookArea>() == null;
        }
#endif

        void Update()
        {
            if (Blocked) { ResetAll(); return; }
            bool w = false, a = false, s = false, d = false, shift = false, space = false;
            bool spaceDown = false, eDown = false, holsterDown = false, reloadDown = false;
            bool fireDown = false, aimHeld = false, phoneDown = false;
            Vector2 pointer = Vector2.zero;
            Vector2 mouseLook = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                w = kb.wKey.isPressed; a = kb.aKey.isPressed; s = kb.sKey.isPressed; d = kb.dKey.isPressed;
                shift = kb.leftShiftKey.isPressed; space = kb.spaceKey.isPressed;
                spaceDown = kb.spaceKey.wasPressedThisFrame; eDown = kb.eKey.wasPressedThisFrame;
                holsterDown = kb.tabKey.wasPressedThisFrame || kb.digit1Key.wasPressedThisFrame;
                reloadDown = kb.rKey.wasPressedThisFrame;
                phoneDown = kb.pKey.wasPressedThisFrame;
            }
            var mouse = Mouse.current;
            if (mouse != null)
            {
                aimHeld = mouse.rightButton.isPressed;
                if (aimHeld) mouseLook = mouse.delta.ReadValue();
                fireDown = mouse.leftButton.wasPressedThisFrame;
                pointer = mouse.position.ReadValue();
            }
#else
            w = Input.GetKey(KeyCode.W); a = Input.GetKey(KeyCode.A);
            s = Input.GetKey(KeyCode.S); d = Input.GetKey(KeyCode.D);
            shift = Input.GetKey(KeyCode.LeftShift); space = Input.GetKey(KeyCode.Space);
            spaceDown = Input.GetKeyDown(KeyCode.Space); eDown = Input.GetKeyDown(KeyCode.E);
            holsterDown = Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.Alpha1);
            reloadDown = Input.GetKeyDown(KeyCode.R);
            phoneDown = Input.GetKeyDown(KeyCode.P);
            aimHeld = Input.GetMouseButton(1);
            fireDown = Input.GetMouseButtonDown(0);
            pointer = Input.mousePosition;
            if (Input.GetMouseButton(1))
                mouseLook = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 15f;
#endif
            keyMove = new Vector2((d ? 1 : 0) - (a ? 1 : 0), (w ? 1 : 0) - (s ? 1 : 0));
            keyRun = shift;
            keyGas = w; keyBrake = s; keyLeft = a; keyRight = d; keyHand = space;
            if (spaceDown) pressedFrame[(int)GameAction.Jump] = Time.frameCount;
            if (eDown) pressedFrame[(int)GameAction.Interact] = Time.frameCount;

            if (holsterDown) pressedFrame[(int)GameAction.Holster] = Time.frameCount;
            if (reloadDown) pressedFrame[(int)GameAction.Reload] = Time.frameCount;
            if (phoneDown) pressedFrame[(int)GameAction.Phone] = Time.frameCount;
#if UNITY_EDITOR || UNITY_STANDALONE
            // Fare ile ateş yalnızca editör/masaüstünde; butonların üstündeki tıklar sayılmaz
            mouseAim = aimHeld;
            if (fireDown && !PointerOnControl(pointer)) pressedFrame[(int)GameAction.Fire] = Time.frameCount;
#endif
            Look = lookAccum + mouseLook;
            lookAccum = Vector2.zero;
        }
    }
}
