using System.Collections;
using UnityEngine;

namespace Istanbul1
{
    /// Prolog: otel odasında uyanış, üç eşya, ilk mesaj, kapının açılması.
    /// Hikayenin başlangıç noktasıdır; sonrasını IntroDriveCutscene ve TutorialMissions sürdürür.
    public class HotelPrologSequence : MonoBehaviour
    {
        [Header("Referanslar")]
        public MobileThirdPersonController player;
        public ThirdPersonCamera followCamera;
        public DayNightLighting dayNight;
        public IntroDriveCutscene drive;
        public TutorialMissions missions;

        [Header("Oda")]
        public Transform wakePoint, carSidePoint, doorPivot;
        public ExamineItem[] items;           // 0: telefon, 1: anahtar, 2: kimlik
        public GameObject windowRain;
        public float indoorCameraDistance = 2.6f;

        const string Sender = "Bilinmeyen Numara";
        const string FirstMessage =
            "Uyanmışsın. Fazla vaktin yok. 200 metre aşağıda, ara sokaktaki siyah arabaya bin. Soru sorma.";

        int collected;
        bool read, indoors;
        float outdoorDistance;
        ParticleSystemRenderer cityRain;

        IEnumerator Start()
        {
            var mission = MissionManager.Instance;
            var fader = ScreenFader.Instance;
            var phone = PhoneUI.Instance;
            var menu = MainMenuUI.Instance;
            while (menu != null && !menu.GameStarted) yield return null;
            StoryStage stage = mission.startStage;
            if (stage == StoryStage.Prolog) fader.Set(1f);
            yield return null;   // diğer sistemlerin Start'ı tamamlansın

            if (stage == StoryStage.CarRide)
            {
                SetWeather(true);
                Place(carSidePoint);
                drive.Arm();
                yield break;
            }
            if (stage != StoryStage.Prolog)
            {
                missions.Begin(stage);
                yield break;
            }

            SetWeather(true);
            outdoorDistance = followCamera.footDistance;
            followCamera.footDistance = indoorCameraDistance;
            if (dayNight != null && dayNight.rain != null)
                cityRain = dayNight.rain.GetComponent<ParticleSystemRenderer>();
            SetIndoors(true);
            Place(wakePoint);
            phone.SetAvailable(false);
            phone.MessagesRead += OnRead;
            foreach (var item in items) item.Collected += OnCollected;

            // Baş ağrısıyla uyanış: karartıdan açılış + sönümlenen sallanma
            StartCoroutine(Headache(7f));
            yield return fader.Fade(0.35f, 1.2f);
            yield return fader.Fade(0.85f, 0.4f);
            yield return fader.Fade(0f, 1.8f);
            SubtitleUI.Instance.Show("Başım... Neredeyim ben?", 3.5f);
            UpdateObjective();

            while (collected < items.Length) yield return null;
            yield return new WaitForSeconds(1.5f);
            phone.Receive(Sender, FirstMessage);
            mission.SetObjective("Uyanış", "Telefondaki mesajı oku.");

            while (!read || phone.IsOpen) yield return null;
            SaveManager.SaveStage(StoryStage.CarRide);
            mission.SetObjective("Uyanış", "Ara sokaktaki siyah arabaya git.");
            drive.Arm();
            yield return OpenDoor();
        }

        void OnDestroy()
        {
            if (PhoneUI.Instance != null) PhoneUI.Instance.MessagesRead -= OnRead;
        }

        void Update()
        {
            // Kapıdan çıkınca kamera ve yağmur normale döner
            if (!indoors || doorPivot == null || !player.gameObject.activeSelf) return;
            if (player.transform.position.z > doorPivot.position.z - 0.6f) return;
            followCamera.footDistance = outdoorDistance;
            SetIndoors(false);
        }

        void SetIndoors(bool value)
        {
            indoors = value;
            if (cityRain != null) cityRain.enabled = !value;
            windowRain.SetActive(value);
        }

        void SetWeather(bool rainyNight)
        {
            if (dayNight == null) return;
            dayNight.isNight = dayNight.isRaining = rainyNight;
            dayNight.Apply();
        }

        void Place(Transform point)
        {
            player.Teleport(point.position, point.eulerAngles.y);
            followCamera.SetTarget(player.transform, false, true);
        }

        void OnRead() => read = true;

        void OnCollected(ExamineItem item)
        {
            collected++;
            if (item == items[0]) PhoneUI.Instance.SetAvailable(true);
            UpdateObjective();
        }

        void UpdateObjective() =>
            MissionManager.Instance.SetObjective("Uyanış", "Masadaki eşyaları incele (" + collected + "/" + items.Length + ")");

        IEnumerator Headache(float duration)
        {
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = 1f - t / duration;
                float pulse = 1f + Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 5f)), 6f);
                followCamera.shake = new Vector3(Mathf.Sin(t * 1.7f) * 1.6f, Mathf.Sin(t * 1.1f) * 2f,
                                                 Mathf.Sin(t * 2.3f) * 3.5f) * (k * k * pulse);
                yield return null;
            }
            followCamera.shake = Vector3.zero;
        }

        IEnumerator OpenDoor()
        {
            SubtitleUI.Instance.Show("Kapının kilidi açıldı...", 3f);
            Quaternion from = doorPivot.localRotation, to = from * Quaternion.Euler(0f, 100f, 0f);
            for (float t = 0f; t < 1f; t += Time.deltaTime)
            {
                doorPivot.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            doorPivot.localRotation = to;
        }
    }
}
