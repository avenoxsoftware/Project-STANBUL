using UnityEngine;

namespace Istanbul1
{
    [RequireComponent(typeof(CharacterController), typeof(HealthComponent))]
    public class EnemyAI : MonoBehaviour
    {
        public Vector3[] waypoints;
        public Transform model, muzzle;
        public ShotEffect effect;

        public float detectRange = 22f;
        public float hearingRange = 45f;
        public float fireRange = 28f;
        public float fireInterval = 1.2f;
        public float damage = 7f;
        public float spreadDegrees = 3.2f;
        public float walkSpeed = 1.3f;
        public float chaseSpeed = 3f;
        public float memory = 8f;

        CharacterController controller;
        HealthComponent health;
        Vector3 lastKnown, home;
        float nextThink, nextShot, lastSensed, waitUntil, flinch, fall;
        int waypoint;
        bool combat, sees;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            health = GetComponent<HealthComponent>();
            home = transform.position;
            nextThink = Random.value * 0.2f;   // düşünme yükünü karelere yay
        }

        void OnEnable()
        {
            health.Damaged += OnDamaged;
            health.Died += OnDied;
            CombatEvents.GunShot += OnGunShot;
        }

        void OnDisable()
        {
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
            CombatEvents.GunShot -= OnGunShot;
        }

        void OnGunShot(Vector3 position)
        {
            if (!health.IsDead && (position - transform.position).sqrMagnitude < hearingRange * hearingRange)
                Alert(position);
        }

        void OnDamaged(Transform attacker)
        {
            if (attacker != null) Alert(attacker.position);
            flinch = 1f;
            nextShot = Mathf.Max(nextShot, Time.time + 0.45f);
        }

        void OnDied()
        {
            controller.enabled = false;
            CombatEvents.GunShot -= OnGunShot;
        }

        void Alert(Vector3 position)
        {
            if (!combat) nextShot = Time.time + 0.7f;   // tepki süresi
            combat = true;
            lastKnown = position;
            lastSensed = Time.time;
        }

        void Update()
        {
            if (health.IsDead) { FallDown(); return; }
            if (!PlayerRef.Alive) { combat = sees = false; }
            else if (Time.time >= nextThink) Think();

            flinch = Mathf.MoveTowards(flinch, 0f, 4f * Time.deltaTime);
            model.localRotation = Quaternion.Euler(-14f * flinch, 0f, 0f);

            if (combat) Fight();
            else Patrol();
        }

        void Think()
        {
            nextThink = Time.time + 0.2f;
            Vector3 eye = transform.position + Vector3.up * 1.6f;
            Vector3 to = PlayerRef.AimPoint - eye;
            float dist = to.magnitude;
            float range = combat ? fireRange + 8f : detectRange;
            sees = dist < range && (combat || dist < 7f || Vector3.Angle(transform.forward, to) < 65f)
                   && Ballistics.CanSee(eye, PlayerRef.AimPoint, transform, PlayerRef.Body);
            // Araç içindeki oyuncuya yaya düşmanlar ateş açmaz; fark de etmez
            if (PlayerRef.Vehicle != null && !combat) sees = false;
            if (sees) Alert(PlayerRef.Body.position);
            else if (combat && Time.time - lastSensed > memory) combat = false;
        }

        void Fight()
        {
            Vector3 to = lastKnown - transform.position;
            to.y = 0f;
            Face(to, 360f);
            bool canShoot = sees && PlayerRef.Vehicle == null && to.magnitude < fireRange;
            if (!canShoot)
            {
                Move(!sees && to.magnitude > 3f ? to.normalized * chaseSpeed : Vector3.zero);
                return;
            }
            Move(Vector3.zero);
            if (Time.time >= nextShot && Vector3.Angle(transform.forward, to) < 20f) Shoot();
        }

        void Shoot()
        {
            nextShot = Time.time + fireInterval * Random.Range(0.8f, 1.3f);
            Vector3 origin = transform.position + Vector3.up * 1.3f;
            Vector3 dir = (PlayerRef.AimPoint - origin).normalized;
            float s = Mathf.Tan(spreadDegrees * Mathf.Deg2Rad);
            dir = (dir + Random.insideUnitSphere * s).normalized;
            Vector3 end = origin + dir * fireRange;
            if (Ballistics.Cast(origin, dir, fireRange, transform, out var hit))
            {
                end = hit.point;
                if (hit.collider.transform.IsChildOf(PlayerRef.Health.transform))
                    PlayerRef.Health.TakeDamage(damage, transform);
            }
            effect.Play(muzzle.position, end);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayEnemyShot(origin);
        }

        void Patrol()
        {
            if (waypoints == null || waypoints.Length == 0) { Move(Vector3.zero); return; }
            Vector3 to = (waypoints.Length > 1 ? waypoints[waypoint] : home) - transform.position;
            to.y = 0f;
            if (to.magnitude < 0.6f)
            {
                if (waypoints.Length > 1)
                {
                    waypoint = (waypoint + 1) % waypoints.Length;
                    waitUntil = Time.time + 2f;
                }
                Move(Vector3.zero);
                return;
            }
            if (Time.time < waitUntil) { Move(Vector3.zero); return; }
            Face(to, 180f);
            Move(to.normalized * walkSpeed);
        }

        void Face(Vector3 dir, float speed)
        {
            if (dir.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir),
                                                          speed * Time.deltaTime);
        }

        void Move(Vector3 velocity) => controller.SimpleMove(velocity);   // yerçekimi dahil

        void FallDown()
        {
            fall = Mathf.MoveTowards(fall, 1f, 2.5f * Time.deltaTime);
            model.localRotation = Quaternion.Euler(-88f * fall * fall, 0f, 0f);
            model.localPosition = new Vector3(0f, 0.3f * fall, 0f);
            if (fall >= 1f) enabled = false;
        }
    }
}
