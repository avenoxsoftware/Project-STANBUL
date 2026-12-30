using UnityEngine;

namespace Istanbul1
{
    /// Yaya/araç takip kamerası: yumuşak geçiş, omuz üstü nişan, SphereCast duvar koruması.
    public class ThirdPersonCamera : MonoBehaviour
    {
        public Transform target;
        public LayerMask obstacles = ~0;
        public float sensitivity = 0.16f;
        public float footDistance = 4.2f, footHeight = 1.55f;
        public float carDistance = 7f, carHeight = 1.7f;
        public float probeRadius = 0.25f;

        [Header("Silah")]
        public float aimDistance = 2f;
        public float armedShoulder = 0.45f, aimShoulder = 0.65f;
        public float aimFov = 42f;
        public float aimSensitivity = 0.55f;

        [HideInInspector] public Vector3 shake;   // hikaye sahneleri için açı sapması

        readonly RaycastHit[] hits = new RaycastHit[16];
        Camera cam;
        float yaw, pitch = 14f, distance, blend = 1f, lastLook, baseFov = 60f, aimBlend, shoulder;
        Vector3 pivot, blendFromPos;
        Quaternion blendFromRot;
        bool vehicle, armed, aiming;

        void Awake()
        {
            cam = GetComponent<Camera>();
            baseFov = cam.fieldOfView;
        }

        void Start()
        {
            if (target != null) SetTarget(target, false, true);
        }

        public void SetTarget(Transform newTarget, bool isVehicle, bool instant = false)
        {
            target = newTarget;
            vehicle = isVehicle;
            yaw = target.eulerAngles.y;
            pitch = isVehicle ? 12f : 14f;
            distance = isVehicle ? carDistance : footDistance;
            pivot = target.position + Vector3.up * (isVehicle ? carHeight : footHeight);
            blendFromPos = transform.position;
            blendFromRot = transform.rotation;
            blend = instant ? 1f : 0f;
        }

        public void SetAim(bool hasWeapon, bool isAiming)
        {
            armed = hasWeapon;
            aiming = isAiming;
        }

        public void Kick(float degrees) => pitch -= degrees;

        void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.deltaTime;
            aimBlend = Mathf.MoveTowards(aimBlend, aiming && !vehicle ? 1f : 0f, dt * 6f);
            cam.fieldOfView = Mathf.Lerp(baseFov, aimFov, aimBlend);

            Vector2 look = GameInput.Look * (sensitivity * Mathf.Lerp(1f, aimSensitivity, aimBlend));
            if (look.sqrMagnitude > 0.001f) lastLook = Time.time;
            yaw += look.x;
            pitch = Mathf.Clamp(pitch - look.y, -30f, 65f);

            // Araçta bir süre dokunulmazsa kamera aracın arkasına döner
            if (vehicle && Time.time - lastLook > 1.5f)
                yaw = Mathf.LerpAngle(yaw, target.eulerAngles.y, 1f - Mathf.Exp(-3f * dt));

            Vector3 wantedPivot = target.position + Vector3.up * (vehicle ? carHeight : footHeight);
            pivot = Vector3.Lerp(pivot, wantedPivot, 1f - Mathf.Exp(-30f * dt));

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            float wantedShoulder = vehicle || !armed ? 0f : Mathf.Lerp(armedShoulder, aimShoulder, aimBlend);
            shoulder = Mathf.MoveTowards(shoulder, wantedShoulder, dt * 3f);
            Vector3 right = rot * Vector3.right;
            Vector3 origin = pivot + right * (shoulder > 0.01f ? FreeDistance(pivot, right, shoulder) : 0f);

            Vector3 back = rot * Vector3.back;
            float max = vehicle ? carDistance : Mathf.Lerp(footDistance, aimDistance, aimBlend);
            float allowed = FreeDistance(origin, back, max);
            // Engelde anında yaklaş, engel kalkınca yumuşakça uzaklaş
            distance = allowed < distance ? allowed : Mathf.Lerp(distance, allowed, 1f - Mathf.Exp(-8f * dt));

            Vector3 pos = origin + back * distance;
            if (blend < 1f)
            {
                blend = Mathf.Min(1f, blend + dt / 0.7f);
                float t = Mathf.SmoothStep(0f, 1f, blend);
                pos = Vector3.Lerp(blendFromPos, pos, t);
                rot = Quaternion.Slerp(blendFromRot, rot, t);
            }
            transform.SetPositionAndRotation(pos, rot * Quaternion.Euler(shake));
        }

        float FreeDistance(Vector3 from, Vector3 dir, float max)
        {
            int n = Physics.SphereCastNonAlloc(from, probeRadius, dir, hits, max, obstacles,
                                               QueryTriggerInteraction.Ignore);
            float best = max;
            for (int i = 0; i < n; i++)
            {
                Collider c = hits[i].collider;
                if (hits[i].distance <= 0f || c.transform.IsChildOf(target)) continue;
                Vector3 size = c.bounds.size;
                if (size.x < 0.5f && size.z < 0.5f) continue;   // ince direkler kamerayı sıçratmasın
                if (hits[i].distance < best) best = hits[i].distance;
            }
            return Mathf.Max(Mathf.Min(0.4f, max), best);
        }
    }
}
