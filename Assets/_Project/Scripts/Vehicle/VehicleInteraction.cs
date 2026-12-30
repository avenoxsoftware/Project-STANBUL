using UnityEngine;

namespace Istanbul1
{
    [RequireComponent(typeof(SimpleCarController))]
    public class VehicleInteraction : MonoBehaviour, IInteractable
    {
        public Transform driverDoor;
        public ThirdPersonCamera followCamera;
        public float interactionRadius = 2.2f;
        public float maxExitSpeed = 15f;

        readonly RaycastHit[] hits = new RaycastHit[16];
        SimpleCarController car;
        PlayerInteractor driver;
        int enteredFrame;

        // Yerel koordinatlarda iniş adayları: sol kapı öncelikli
        static readonly Vector3[] exitSpots =
        {
            new Vector3(-1.6f, 0f, 0.2f), new Vector3(-1.6f, 0f, -1.2f), new Vector3(1.6f, 0f, 0.2f),
            new Vector3(0f, 0f, -3.1f), new Vector3(0f, 0f, 3.1f)
        };

        public bool CanInteract => driver == null && car.SpeedKmh < maxExitSpeed && transform.up.y > 0.6f;
        public Vector3 InteractionPoint => driverDoor.position;
        public float InteractionRadius => interactionRadius;

        void Awake() => car = GetComponent<SimpleCarController>();
        void OnEnable() => Interactables.All.Add(this);
        void OnDisable() => Interactables.All.Remove(this);

        public void Interact(PlayerInteractor who)
        {
            driver = who;
            enteredFrame = Time.frameCount;
            who.gameObject.SetActive(false);
            PlayerRef.Vehicle = transform;
            car.SetOccupied(true);
            followCamera.SetTarget(transform, true);
            MobileHUDManager.Instance.SetVehicle(car);
        }

        void Update()
        {
            if (driver == null) return;
            car.SetInput(GameInput.Throttle, GameInput.Brake, GameInput.Steer, GameInput.Handbrake);
            if (Time.frameCount > enteredFrame && GameInput.Consume(GameAction.Interact)) TryExit();
        }

        void TryExit()
        {
            var hud = MobileHUDManager.Instance;
            if (car.SpeedKmh > maxExitSpeed) { hud.ShowMessage("Önce yavaşla"); return; }
            if (!FindExit(out Vector3 spot)) { hud.ShowMessage("İnmek için yer yok"); return; }

            var who = driver;
            driver = null;
            car.SetOccupied(false);
            PlayerRef.Vehicle = null;
            float yaw = transform.eulerAngles.y;
            who.gameObject.SetActive(true);
            who.GetComponent<MobileThirdPersonController>().Teleport(spot, yaw);
            followCamera.SetTarget(who.transform, false);
            hud.SetVehicle(null);
            GameInput.Consume(GameAction.Jump);   // el freni (Space) zıplamaya dönüşmesin
        }

        bool FindExit(out Vector3 result)
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            int mask = Physics.DefaultRaycastLayers;
            if (playerLayer >= 0) mask &= ~(1 << playerLayer);
            Quaternion flat = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            Vector3 center = transform.position + Vector3.up * 1f;

            for (int i = 0; i < exitSpots.Length; i++)
            {
                Vector3 p = transform.position + flat * exitSpots[i];
                if (!Cast(p + Vector3.up * 1.5f, Vector3.down, 4f, mask, out float d)) continue;
                p.y += 1.5f - d + 0.05f;
                Vector3 to = p + Vector3.up - center;
                if (Cast(center, to.normalized, to.magnitude, mask, out _)) continue;   // arada duvar var
                if (Physics.CheckCapsule(p + Vector3.up * 0.45f, p + Vector3.up * 1.45f, 0.35f, mask,
                                         QueryTriggerInteraction.Ignore)) continue;
                result = p;
                return true;
            }
            result = default;
            return false;
        }

        /// Kendi gövdesini yok sayan ışın
        bool Cast(Vector3 origin, Vector3 dir, float length, int mask, out float distance)
        {
            int n = Physics.RaycastNonAlloc(origin, dir, hits, length, mask, QueryTriggerInteraction.Ignore);
            distance = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].collider.transform.IsChildOf(transform)) continue;
                if (hits[i].distance < distance) distance = hits[i].distance;
            }
            return distance < float.MaxValue;
        }
    }
}
