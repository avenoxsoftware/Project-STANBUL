using UnityEngine;

namespace Istanbul1
{
    /// Şerit üzerinde giden hafif kinematik sivil araç
    [RequireComponent(typeof(Rigidbody), typeof(HealthComponent))]
    public class TrafficVehicle : MonoBehaviour
    {
        public float cruiseSpeed = 9f;
        public float endX = 145f;
        public Renderer body;

        static readonly RaycastHit[] hits = new RaycastHit[8];
        Rigidbody rb;
        HealthComponent health;
        float speed, nextSense, panicUntil, laneZ;
        int direction = 1;
        bool blocked;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            health = GetComponent<HealthComponent>();
            nextSense = Time.time + Random.value * 0.15f;
        }

        void OnEnable() => health.Damaged += OnDamaged;
        void OnDisable() => health.Damaged -= OnDamaged;
        void OnDamaged(Transform attacker) => panicUntil = Time.time + 6f;

        public void Place(float x, float z, int dir)
        {
            laneZ = z;
            direction = dir;
            var rot = Quaternion.Euler(0f, dir > 0 ? 90f : -90f, 0f);
            var pos = new Vector3(x, 0.05f, z);
            transform.SetPositionAndRotation(pos, rot);
            rb.position = pos;
            rb.rotation = rot;
        }

        void FixedUpdate()
        {
            if (Time.time >= nextSense)
            {
                nextSense = Time.time + 0.15f;
                blocked = Blocked(rb.position, 3f + speed * 0.5f);
            }
            float target = health.IsDead || blocked ? 0f : (Time.time < panicUntil ? cruiseSpeed * 1.6f : cruiseSpeed);
            speed = Mathf.MoveTowards(speed, target, (target < speed ? 14f : 3f) * Time.fixedDeltaTime);
            if (speed <= 0f) return;

            Vector3 p = rb.position + Vector3.right * (direction * speed * Time.fixedDeltaTime);
            if (p.x * direction > endX)
            {
                Vector3 entry = new Vector3(-endX * direction, 0.05f, laneZ);
                if (Physics.CheckBox(entry + Vector3.up, new Vector3(3.5f, 0.6f, 1f))) return;
                rb.position = entry;
                transform.position = entry;
                return;
            }
            rb.MovePosition(p);
        }

        bool Blocked(Vector3 position, float distance)
        {
            Vector3 forward = Vector3.right * direction;
            Vector3 origin = position + forward * 1.8f + Vector3.up;
            int n = Physics.SphereCastNonAlloc(origin, 0.7f, forward, hits, distance,
                                               Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (!hits[i].collider.transform.IsChildOf(transform)) return true;
            return false;
        }
    }
}
