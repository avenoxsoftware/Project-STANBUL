using UnityEngine;

namespace Istanbul1
{
    public class WantedSystem : MonoBehaviour
    {
        public PoliceCar[] police;
        public float baseEscapeTime = 10f;
        public float escapePerStar = 4f;

        public int Stars { get; private set; }
        public bool Searching => Stars > 0 && Time.time - lastSeen > 2f;

        readonly Vector3[] trail = new Vector3[64];
        int head, length;
        float heat, lastSeen;
        HealthComponent player;

        void OnEnable() => CombatEvents.Crime += OnCrime;

        void OnDisable()
        {
            CombatEvents.Crime -= OnCrime;
            if (player != null) player.Died -= Clear;
        }

        void Start()
        {
            player = PlayerRef.Health;
            if (player != null) player.Died += Clear;
            for (int i = 0; i < police.Length; i++) police[i].gameObject.SetActive(false);
        }

        void OnCrime(float amount)
        {
            heat = Mathf.Min(3f, heat + amount);
            lastSeen = Time.time;
            int stars = Mathf.Min(3, Mathf.FloorToInt(heat + 0.65f));
            if (stars <= Stars) return;
            Stars = stars;
            DeployPolice();
        }

        public void ReportSighting() => lastSeen = Time.time;

        public void Clear()
        {
            heat = 0f;
            Stars = 0;
            head = length = 0;
            for (int i = 0; i < police.Length; i++) police[i].gameObject.SetActive(false);
        }

        void Update()
        {
            if (!PlayerRef.Alive) return;
            RecordTrail();
            if (Stars == 0)
            {
                if (Time.time - lastSeen > 8f) heat = Mathf.MoveTowards(heat, 0f, 0.1f * Time.deltaTime);
                return;
            }
            if (Time.time - lastSeen > baseEscapeTime + escapePerStar * Stars)
            {
                Clear();
                if (MobileHUDManager.Instance != null) MobileHUDManager.Instance.ShowMessage("İzini kaybettirdin");
            }
        }

        void RecordTrail()
        {
            Vector3 p = PlayerRef.Body.position + Vector3.up * 1.1f;
            if (length > 0 && (trail[(head + 63) % 64] - p).sqrMagnitude < 16f) return;
            trail[head] = p;
            head = (head + 1) % 64;
            length = Mathf.Min(64, length + 1);
        }

        /// Polisin görebildiği en yeni iz noktası
        public bool TryGetTrail(Vector3 eye, Transform self, out Vector3 point)
        {
            for (int i = 1; i <= length; i += 2)
            {
                Vector3 p = trail[(head - i + 64) % 64];
                if ((p - eye).sqrMagnitude < 25f) break;
                if (!Ballistics.CanSee(eye, p, self, PlayerRef.Body)) continue;
                point = p;
                return true;
            }
            point = default;
            return false;
        }

        void DeployPolice()
        {
            int wantedCount = Stars >= 2 ? 2 : 1;
            float px = PlayerRef.Body.position.x;
            for (int i = 0; i < police.Length && i < wantedCount; i++)
            {
                if (police[i].gameObject.activeSelf) continue;
                float side = i == 0 ? -1f : 1f;
                float x = Mathf.Clamp(px + side * 65f, -135f, 135f);
                if (Mathf.Abs(x - px) < 35f) x = Mathf.Clamp(px - side * 65f, -135f, 135f);
                float z = i == 0 ? 3.5f : 10.5f;
                for (int t = 0; t < 4 && Physics.CheckBox(new Vector3(x, 1.2f, z), new Vector3(3f, 0.6f, 1.2f)); t++)
                    x += side * 8f;
                police[i].Deploy(new Vector3(x, 0.15f, z), x < px ? 90f : -90f);
            }
        }
    }
}
