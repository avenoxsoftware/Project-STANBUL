using UnityEngine;

namespace Istanbul1
{
    /// NavMesh'siz takip: doğrudan görüş, oyuncunun izi ve basit engel sensörleri
    [RequireComponent(typeof(Rigidbody))]
    public class PoliceCar : MonoBehaviour
    {
        public WantedSystem wanted;
        public Renderer redLamp, blueLamp;
        public Material redOn, blueOn, lampOff;
        public float maxSpeed = 15f;
        public float turnRate = 100f;
        public float sightRange = 45f;

        static readonly RaycastHit[] hits = new RaycastHit[8];
        Rigidbody rb;
        Vector3 target;
        float nextThink, stuckTime, reverseUntil, desiredSpeed, turnBias;

        void Awake() => rb = GetComponent<Rigidbody>();

        public void Deploy(Vector3 position, float yaw)
        {
            gameObject.SetActive(true);
            var rot = Quaternion.Euler(0f, yaw, 0f);
            transform.SetPositionAndRotation(position, rot);
            rb.position = position;
            rb.rotation = rot;
            rb.linearVelocity = Vector3.zero;
            target = position;
            stuckTime = reverseUntil = nextThink = 0f;
        }

        void Update()
        {
            bool phase = Mathf.Repeat(Time.time * 4f, 1f) < 0.5f;
            Material r = phase ? redOn : lampOff, b = phase ? lampOff : blueOn;
            if (redLamp.sharedMaterial != r) redLamp.sharedMaterial = r;
            if (blueLamp.sharedMaterial != b) blueLamp.sharedMaterial = b;
        }

        void FixedUpdate()
        {
            if (!PlayerRef.Alive) return;
            if (Time.time >= nextThink) Think();

            Vector3 to = target - rb.position;
            to.y = 0f;
            float yaw = rb.rotation.eulerAngles.y;
            float wantedYaw = to.sqrMagnitude > 1f ? Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg : yaw;
            if (turnBias != 0f) wantedYaw = yaw + turnBias;
            bool reversing = Time.time < reverseUntil;
            float next = Mathf.MoveTowardsAngle(yaw, reversing ? yaw + 45f : wantedYaw, turnRate * Time.fixedDeltaTime);
            rb.MoveRotation(Quaternion.Euler(0f, next, 0f));

            Vector3 forward = Quaternion.Euler(0f, next, 0f) * Vector3.forward;
            Vector3 v = rb.linearVelocity;
            float current = Vector3.Dot(v, forward);
            float goal = reversing ? -4f : desiredSpeed;
            current = Mathf.MoveTowards(current, goal, 12f * Time.fixedDeltaTime);
            rb.linearVelocity = new Vector3(forward.x * current, v.y, forward.z * current);

            bool stuck = !reversing && desiredSpeed > 2f && new Vector2(v.x, v.z).magnitude < 0.6f;
            stuckTime = stuck ? stuckTime + Time.fixedDeltaTime : 0f;
            if (stuckTime > 1.5f) { reverseUntil = Time.time + 1.2f; stuckTime = 0f; }
            if (rb.position.y < -4f) Deploy(new Vector3(0f, 0.2f, 3.5f), 90f);
        }

        void Think()
        {
            nextThink = Time.time + 0.2f;
            Vector3 eye = rb.position + Vector3.up * 1.3f;
            Vector3 aim = PlayerRef.AimPoint;
            float dist = Vector3.Distance(eye, aim);
            bool sees = dist < sightRange && Ballistics.CanSee(eye, aim, transform, PlayerRef.Body);

            if (sees)
            {
                wanted.ReportSighting();
                target = PlayerRef.Body.position;
            }
            else if (!wanted.TryGetTrail(eye, transform, out target))
                target = new Vector3(Mathf.Clamp(aim.x, -140f, 140f), 0f, 3.5f);   // caddeden yaklaş

            float flat = Vector2.Distance(new Vector2(rb.position.x, rb.position.z), new Vector2(target.x, target.z));
            desiredSpeed = sees && flat < 7f ? 0f : Mathf.Clamp(flat * 0.8f, 3f, maxSpeed);

            // Engel sensörleri: ön, sol, sağ
            turnBias = 0f;
            float front = Probe(0f, 8f);
            if (front < 8f && !(sees && flat < 10f))
            {
                turnBias = Probe(-35f, 8f) > Probe(35f, 8f) ? -50f : 50f;
                desiredSpeed = Mathf.Min(desiredSpeed, Mathf.Max(3f, front));
            }
        }

        float Probe(float angle, float length)
        {
            Vector3 dir = rb.rotation * Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            Vector3 origin = rb.position + Vector3.up * 1.1f + dir * 1.5f;
            int n = Physics.SphereCastNonAlloc(origin, 0.6f, dir, hits, length, Physics.DefaultRaycastLayers,
                                               QueryTriggerInteraction.Ignore);
            float best = length;
            for (int i = 0; i < n; i++)
            {
                Transform t = hits[i].collider.transform;
                if (t.IsChildOf(transform) || t.IsChildOf(PlayerRef.Body)) continue;
                if (hits[i].normal.y > 0.7f) continue;   // yokuş zemini engel değildir
                best = Mathf.Min(best, hits[i].distance);
            }
            return best;
        }
    }
}
