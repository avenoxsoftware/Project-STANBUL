using UnityEngine;

namespace Istanbul1
{
    [RequireComponent(typeof(CharacterController))]
    public class MobileThirdPersonController : MonoBehaviour
    {
        public Transform cameraTransform;
        public float walkSpeed = 2.6f;
        public float runSpeed = 6.2f;
        public float acceleration = 14f;
        public float jumpHeight = 1.1f;
        public float gravity = -20f;
        public float turnSmoothTime = 0.1f;

        [HideInInspector] public bool lockFacing;   // nişan alırken kameraya dön

        CharacterController controller;
        Vector3 planar, spawn;
        float vertical, turnVelocity, lastGrounded = -1f;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            spawn = transform.position;
        }

        void OnEnable()
        {
            planar = Vector3.zero;
            vertical = -2f;
        }

        public void Teleport(Vector3 position, float yaw)
        {
            var c = GetComponent<CharacterController>();
            c.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            c.enabled = true;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector2 input = GameInput.Move;
            float camYaw = cameraTransform != null ? cameraTransform.eulerAngles.y : 0f;
            Vector3 dir = Quaternion.Euler(0f, camYaw, 0f) * new Vector3(input.x, 0f, input.y);

            float speed = GameInput.Run && !lockFacing ? runSpeed : walkSpeed * Mathf.Clamp01(input.magnitude);
            Vector3 target = input.sqrMagnitude > 0.001f ? dir.normalized * speed : Vector3.zero;
            planar = Vector3.MoveTowards(planar, target, acceleration * dt);

            if (lockFacing || input.sqrMagnitude > 0.001f)
            {
                float yaw = lockFacing ? camYaw : Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                float smooth = Mathf.SmoothDampAngle(transform.eulerAngles.y, yaw, ref turnVelocity, turnSmoothTime);
                transform.rotation = Quaternion.Euler(0f, smooth, 0f);
            }

            if (controller.isGrounded)
            {
                lastGrounded = Time.time;
                if (vertical < 0f) vertical = -4f;   // yokuş aşağı zemine yapışık kal
            }
            if (GameInput.Consume(GameAction.Jump) && Time.time - lastGrounded < 0.15f)
            {
                vertical = Mathf.Sqrt(-2f * gravity * jumpHeight);
                lastGrounded = -1f;
            }
            vertical += gravity * dt;

            controller.Move((planar + Vector3.up * vertical) * dt);
            if (transform.position.y < -5f) Teleport(spawn, 0f);
        }
    }
}
