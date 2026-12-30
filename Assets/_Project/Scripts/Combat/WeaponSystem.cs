using UnityEngine;

namespace Istanbul1
{
    [RequireComponent(typeof(HealthComponent))]
    public class WeaponSystem : MonoBehaviour
    {
        [Header("Referanslar")]
        public ThirdPersonCamera followCamera;
        public Transform model;
        public GameObject pistol;
        public Transform muzzle;
        public ShotEffect effect;

        [Header("Tabanca")]
        public int magazineSize = 12;
        public int startReserve = 60;
        public float damage = 34f;
        public float fireInterval = 0.22f;
        public float reloadTime = 1.4f;
        public float range = 120f;
        public float hipSpread = 2.2f;
        public float aimSpread = 0.35f;

        public bool Armed { get; private set; }
        public bool Locked { get; private set; }   // hikaye silahı açana kadar
        public bool Aiming { get; private set; }
        public bool Reloading { get; private set; }
        public int Ammo { get; private set; }
        public int Reserve { get; private set; }

        HealthComponent health;
        MobileThirdPersonController controller;
        PlayerInteractor interactor;
        Camera cam;
        float nextShot, reloadDone, faceUntil;

        void Awake()
        {
            health = GetComponent<HealthComponent>();
            controller = GetComponent<MobileThirdPersonController>();
            interactor = GetComponent<PlayerInteractor>();
            cam = followCamera.GetComponent<Camera>();
            Ammo = magazineSize;
            Reserve = startReserve;
            PlayerRef.Health = health;
            health.Died += OnDied;
            health.Revived += OnRevived;
            pistol.SetActive(false);
        }

        void OnDestroy()
        {
            health.Died -= OnDied;
            health.Revived -= OnRevived;
        }

        // Araca binince nesne kapanır: nişan ve şarjör işlemi iptal edilir
        void OnDisable()
        {
            Aiming = false;
            Reloading = false;
            GameInput.ClearAim();
            if (followCamera != null) followCamera.SetAim(false, false);
            if (controller != null) controller.lockFacing = false;
        }

        void Update()
        {
            if (health.IsDead) return;
            if (Locked)
            {
                GameInput.Consume(GameAction.Holster);
                GameInput.Consume(GameAction.Fire);
                GameInput.Consume(GameAction.Reload);
                return;
            }
            if (GameInput.Consume(GameAction.Holster)) SetArmed(!Armed);
            bool fire = GameInput.Consume(GameAction.Fire);
            bool reload = GameInput.Consume(GameAction.Reload);

            Aiming = Armed && GameInput.Aiming;
            followCamera.SetAim(Armed, Aiming);
            controller.lockFacing = Aiming || Time.time < faceUntil;
            if (!Armed) return;

            if (Reloading)
            {
                if (Time.time < reloadDone) return;
                int take = Mathf.Min(magazineSize - Ammo, Reserve);
                Ammo += take;
                Reserve -= take;
                Reloading = false;
            }
            if (reload) StartReload();
            else if (fire && Time.time >= nextShot)
            {
                if (Ammo > 0) Shoot();
                else StartReload();
            }
        }

        public void SetLocked(bool value)
        {
            Locked = value;
            if (!value) return;
            SetArmed(false);
            Aiming = false;
            if (followCamera != null) followCamera.SetAim(false, false);
            if (controller != null) controller.lockFacing = false;
        }

        void SetArmed(bool value)
        {
            Armed = value;
            Reloading = false;
            pistol.SetActive(value);
            if (!value) GameInput.ClearAim();
        }

        void StartReload()
        {
            if (Reloading || Ammo >= magazineSize || Reserve <= 0) return;
            Reloading = true;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayReload();
            reloadDone = Time.time + reloadTime;
        }

        void Shoot()
        {
            Ammo--;
            nextShot = Time.time + fireInterval;
            faceUntil = Time.time + 0.7f;
            Transform view = cam.transform;
            transform.rotation = Quaternion.Euler(0f, view.eulerAngles.y, 0f);

            // 1) Ekran merkezinden hedefi bul (kamera ile oyuncu arasını atla)
            float spread = Mathf.Tan((Aiming ? aimSpread : hipSpread) * Mathf.Deg2Rad);
            Vector2 r = Random.insideUnitCircle * spread;
            Vector3 dir = (view.forward + view.right * r.x + view.up * r.y).normalized;
            float skip = Mathf.Max(0f, Vector3.Dot(transform.position + Vector3.up * 1.4f - view.position, view.forward));
            Vector3 origin = view.position + dir * skip;
            Vector3 target = Ballistics.Cast(origin, dir, range, transform, out var look) ? look.point : origin + dir * range;

            // 2) Göğüsten namluya ve hedefe: siper arkasından ateş edilemez
            Vector3 chest = transform.position + Vector3.up * 1.3f;
            Vector3 toTarget = target - chest;
            Vector3 end = target;
            if (Ballistics.Cast(chest, toTarget.normalized, toTarget.magnitude + 0.2f, transform, out var hit))
            {
                end = hit.point;
                var victim = hit.collider.GetComponentInParent<HealthComponent>();
                if (victim != null && !victim.IsDead)
                {
                    victim.TakeDamage(damage, transform);
                    CombatEvents.RaiseCrime(victim.IsDead ? 0.95f : 0.25f);
                }
            }

            effect.Play(muzzle.position, end);
            followCamera.Kick(Aiming ? 0.8f : 1.4f);
            CombatEvents.RaiseGunShot(transform.position);
            CombatEvents.RaiseCrime(0.1f);
        }

        void OnDied()
        {
            SetArmed(false);
            followCamera.SetAim(false, false);
            controller.enabled = false;
            interactor.enabled = false;
            if (MobileHUDManager.Instance != null)
            {
                MobileHUDManager.Instance.ShowInteract(false);
                MobileHUDManager.Instance.ShowMessage("Vuruldun");
            }
            model.localRotation = Quaternion.Euler(-88f, 0f, 0f);
            model.localPosition = new Vector3(0f, 0.3f, 0f);
        }

        void OnRevived()
        {
            model.localRotation = Quaternion.identity;
            model.localPosition = Vector3.zero;
            controller.enabled = true;
            interactor.enabled = true;
            Ammo = magazineSize;
            Reserve = startReserve;
        }
    }
}
