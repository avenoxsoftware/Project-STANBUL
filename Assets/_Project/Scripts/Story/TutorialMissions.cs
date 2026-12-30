using System.Collections;
using UnityEngine;

namespace Istanbul1
{
    /// Üç öğretici görev: İlk Adım (sürüş), Emanet (süreli teslimat), Refleks (silah).
    public class TutorialMissions : MonoBehaviour
    {
        [Header("Oyuncu")]
        public MobileThirdPersonController player;
        public WeaponSystem weapon;
        public ThirdPersonCamera followCamera;
        public GameObject holsterButton;
        public WantedSystem wanted;
        public GameObject freeRoamEnemies;    // Aşama 3 düşmanları: eğitim bitene kadar kapalı

        [Header("Görev 1")]
        public VehicleInteraction targetCar;
        public Transform harbourPoint;

        [Header("Görev 2")]
        public ExamineItem package;
        public Transform safePoint;
        public float deliveryTime = 75f;

        [Header("Görev 3")]
        public GameObject[] enemyTemplates;   // kapalı duran örnekler
        public Transform mission1Start, mission2Start, mission3Start;

        const string Sender = "Bilinmeyen Numara";
        HealthComponent[] enemies;
        bool packageTaken, retryEnemies, running;

        void Start()
        {
            SetWeaponLocked(true);
            if (freeRoamEnemies != null) freeRoamEnemies.SetActive(false);
            package.gameObject.SetActive(false);
            package.Collected += OnPackage;
            var health = player.GetComponent<HealthComponent>();
            health.Revived += OnRevived;
        }

        void OnDestroy()
        {
            if (package != null) package.Collected -= OnPackage;
            if (player != null) player.GetComponent<HealthComponent>().Revived -= OnRevived;
        }

        void OnPackage(ExamineItem item) => packageTaken = true;
        void OnRevived() => retryEnemies = enemies != null;

        public void Begin(StoryStage from)
        {
            if (running) return;
            running = true;
            StartCoroutine(Run(from));
        }

        IEnumerator Run(StoryStage from)
        {
            yield return null;   // Start'lar bitsin
            var start = from == StoryStage.Mission3 ? mission3Start
                      : from == StoryStage.Mission2 ? mission2Start : mission1Start;
            if (MissionManager.Instance.startStage >= StoryStage.Mission1)
            {
                player.Teleport(start.position, start.eulerAngles.y);
                followCamera.SetTarget(player.transform, false, true);
            }
            if (from == StoryStage.FreeRoam)
            {
                Checkpoint(mission1Start);
                SetWeaponLocked(false);
                if (freeRoamEnemies != null) freeRoamEnemies.SetActive(true);
                yield break;
            }
            if (from <= StoryStage.Mission1) yield return FirstStep();
            if (from <= StoryStage.Mission2) yield return Delivery();
            yield return Reflex();
        }

        IEnumerator FirstStep()
        {
            var mission = MissionManager.Instance;
            Checkpoint(mission1Start);
            SaveManager.SaveStage(StoryStage.Mission1);
            yield return new WaitForSeconds(1f);
            PhoneUI.Instance.Receive(Sender,
                "İlerideki park alanında duran beyaz sedanı al ve Karaköy sahilindeki otoparka götür.");

            var car = targetCar.GetComponent<SimpleCarController>();
            int phase = -1;
            while (true)
            {
                bool inside = PlayerRef.Vehicle == targetCar.transform;
                int now = inside ? 1 : 0;
                if (now != phase)
                {
                    phase = now;
                    if (inside)
                    {
                        mission.SetTarget(harbourPoint.position);
                        mission.SetObjective("Görev 1: İlk Adım", "Sedanı Karaköy sahil otoparkına götür ve dur.");
                    }
                    else
                    {
                        mission.SetTarget(targetCar.transform);
                        mission.SetObjective("Görev 1: İlk Adım", "Park alanındaki beyaz sedanı al (BİN).");
                    }
                }
                if (inside && car.SpeedKmh < 10f && Near(harbourPoint, 6f)) break;
                yield return null;
            }
            yield return Complete("Araç teslim edildi.");
        }

        IEnumerator Delivery()
        {
            var mission = MissionManager.Instance;
            Checkpoint(mission2Start);
            SaveManager.SaveStage(StoryStage.Mission2);
            PhoneUI.Instance.Receive(Sender,
                "İkinci nokta sahil yolundaki terk edilmiş kasa/paket. Al ve işaretli güvenli alana teslim et.");

            bool delivered = false;
            while (!delivered)
            {
                packageTaken = false;
                package.gameObject.SetActive(true);
                mission.SetTarget(package.transform.position);
                mission.SetObjective("Görev 2: Emanet", "Sahil yolundaki paketi al. Arabadaysan in.");
                while (!packageTaken) yield return null;

                mission.SetTarget(safePoint.position);
                CombatEvents.RaiseCrime(0.5f);   // peşine bir polis aracı takılır
                float left = deliveryTime;
                int shown = -1;
                while (left > 0f && !delivered && PlayerRef.Alive)
                {
                    left -= Time.deltaTime;
                    int seconds = Mathf.CeilToInt(left);
                    if (seconds != shown)
                    {
                        shown = seconds;
                        mission.SetObjective("Görev 2: Emanet", "Araçla güvenli alana ulaş: " + seconds + " sn");
                    }
                    var vehicle = PlayerRef.Vehicle;
                    delivered = vehicle != null && Near(safePoint, 7f)
                                && vehicle.GetComponent<SimpleCarController>().SpeedKmh < 20f;
                    yield return null;
                }
                if (wanted != null) wanted.Clear();
                if (delivered) continue;
                PhoneUI.Instance.Receive(Sender, "Geç kaldın. Paket aynı yerde. Tekrar.");
                while (!PlayerRef.Alive) yield return null;
            }
            yield return Complete("Paket teslim edildi.");
        }

        IEnumerator Reflex()
        {
            var mission = MissionManager.Instance;
            Checkpoint(mission3Start);
            SaveManager.SaveStage(StoryStage.Mission3);
            SetWeaponLocked(false);
            SpawnEnemies();
            PhoneUI.Instance.Receive(Sender, "Bölgedeki iki adam senin peşinde. İşini bitir ve çık.");
            SubtitleUI.Instance.Show("Torpidoda bir tabanca... SİLAH butonuyla çek.", 5f);

            int shown = -1;
            Transform marked = null;
            while (true)
            {
                if (retryEnemies && PlayerRef.Alive) { SpawnEnemies(); shown = -1; marked = null; }

                int alive = 0;
                Transform nearest = null;
                float best = float.MaxValue;
                foreach (var enemy in enemies)
                {
                    if (enemy.IsDead) continue;
                    alive++;
                    float d = (enemy.transform.position - PlayerRef.Body.position).sqrMagnitude;
                    if (d < best) { best = d; nearest = enemy.transform; }
                }
                if (alive == 0 && PlayerRef.Alive) break;
                if (nearest != null && nearest != marked) { marked = nearest; mission.SetTarget(nearest); }
                if (alive != shown)
                {
                    shown = alive;
                    mission.SetObjective("Görev 3: Refleks",
                                         "Adamları etkisiz hale getir (" + (enemies.Length - alive) + "/" + enemies.Length + ")");
                }
                yield return null;
            }

            mission.ClearTarget();
            enemies = null;
            yield return new WaitForSeconds(1.5f);
            SubtitleUI.Instance.Show("Nasıl bu kadar rahat nişan aldım?..", 4.5f);
            yield return new WaitForSeconds(5f);
            if (wanted != null) wanted.Clear();
            SaveManager.SaveStage(StoryStage.FreeRoam);
            yield return Complete("Eğitim tamamlandı. Şehir artık senin.");
            mission.SetObjective(null, null);
            if (freeRoamEnemies != null) freeRoamEnemies.SetActive(true);
        }

        void SpawnEnemies()
        {
            retryEnemies = false;
            if (enemies != null)
                foreach (var old in enemies) Destroy(old.gameObject);
            enemies = new HealthComponent[enemyTemplates.Length];
            for (int i = 0; i < enemyTemplates.Length; i++)
            {
                var go = Instantiate(enemyTemplates[i], transform);
                go.SetActive(true);
                enemies[i] = go.GetComponent<HealthComponent>();
            }
        }

        IEnumerator Complete(string note)
        {
            MissionManager.Instance.ClearTarget();
            MissionManager.Instance.SetObjective("GÖREV TAMAMLANDI", note);
            MobileHUDManager.Instance.ShowMessage("GÖREV TAMAMLANDI");
            yield return new WaitForSeconds(3f);
        }

        void Checkpoint(Transform point) =>
            player.GetComponent<HealthComponent>().SetSpawn(point.position, point.rotation);

        void SetWeaponLocked(bool locked)
        {
            weapon.SetLocked(locked);
            if (holsterButton != null) holsterButton.SetActive(!locked);
        }

        static bool Near(Transform point, float radius)
        {
            Vector3 d = PlayerRef.Body.position - point.position;
            d.y = 0f;
            return d.sqrMagnitude < radius * radius;
        }
    }
}
