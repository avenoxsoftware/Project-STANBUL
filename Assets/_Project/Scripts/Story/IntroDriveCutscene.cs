using System.Collections;
using UnityEngine;

namespace Istanbul1
{
    /// Siyah sedan: "BİN" ile arka koltuk kamerası, dikiz aynasında silüet, altyazılı yolculuk.
    public class IntroDriveCutscene : MonoBehaviour, IInteractable, IInteractionLabel
    {
        [Header("Referanslar")]
        public MobileThirdPersonController player;
        public ThirdPersonCamera followCamera;
        public DayNightLighting dayNight;
        public TutorialMissions missions;
        public GameObject traffic;

        [Header("Araç")]
        public GameObject exterior, interior;
        public Transform seatCamera, mirror, dropPoint;
        public Collider bodyCollider;
        public Vector3[] path;
        public float interactionRadius = 3.2f;
        public float secondsPerLine = 4.2f;
        public bool dayAfterDrive = true;

        static readonly string[] lines =
        {
            "Geçmişin silindi. Bundan sonra senin yeni bir adın var.",
            "Bu şehirde artık tek bir kişiye çalışıyorsun: Kral.",
            "Emirler o elindeki telefondan gelecek. Soru sormak yok.",
            "İlk işin basit; kendini kanıtla."
        };

        bool armed, playing;

        public bool Driving { get; private set; }   // motor sesi için
        public float SpeedKmh { get; private set; }

        public bool CanInteract => armed && !playing;
        public Vector3 InteractionPoint => transform.position;
        public float InteractionRadius => interactionRadius;
        public string Label => "BİN";

        void Awake() => interior.SetActive(false);
        void OnEnable() => Interactables.All.Add(this);
        void OnDisable() => Interactables.All.Remove(this);

        public void Arm()
        {
            armed = true;
            MissionManager.Instance.SetTarget(transform);
            MissionManager.Instance.SetObjective("Uyanış", "Ara sokaktaki siyah arabaya bin.");
        }

        public void Interact(PlayerInteractor who)
        {
            if (!CanInteract) return;
            playing = true;
            armed = false;
            StartCoroutine(Play());
        }

        IEnumerator Play()
        {
            var hud = MobileHUDManager.Instance;
            var fader = ScreenFader.Instance;
            var mission = MissionManager.Instance;
            var subtitle = SubtitleUI.Instance;
            var phone = PhoneUI.Instance;
            var cam = followCamera.GetComponent<Camera>();

            hud.SetControlsVisible(false);
            phone.SetAvailable(false);
            mission.ClearTarget();
            mission.SetHidden(true);
            subtitle.Hide();
            yield return fader.Fade(1f, 0.5f);

            player.gameObject.SetActive(false);
            followCamera.enabled = false;
            followCamera.shake = Vector3.zero;
            if (traffic != null) traffic.SetActive(false);
            var rain = dayNight != null && dayNight.rain != null
                ? dayNight.rain.GetComponent<ParticleSystemRenderer>() : null;
            if (rain != null) rain.enabled = false;   // tavandan içeri yağmasın
            bodyCollider.enabled = false;
            exterior.SetActive(false);
            interior.SetActive(true);
            float oldFov = cam.fieldOfView, oldNear = cam.nearClipPlane;
            cam.nearClipPlane = 0.05f;

            float length = 0f;
            for (int i = 1; i < path.Length; i++) length += Vector3.Distance(path[i - 1], path[i]);
            float duration = lines.Length * secondsPerLine + 2f;
            int shown = -1;
            StartCoroutine(fader.Fade(0f, 0.8f));

            Driving = true;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                float travelled = Mathf.Lerp(k, Mathf.SmoothStep(0f, 1f, k), 0.6f) * length;
                Vector3 position = Sample(travelled);
                Vector3 ahead = Sample(Mathf.Min(length, travelled + 5f)) - position;
                if (Time.deltaTime > 0f)
                    SpeedKmh = Vector3.Distance(transform.position, position) / Time.deltaTime * 3.6f;
                transform.position = position;
                if (ahead.sqrMagnitude > 0.05f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(ahead),
                                                          1f - Mathf.Exp(-6f * Time.deltaTime));

                Vector3 bump = transform.up * (Mathf.Sin(t * 17f) * 0.003f);
                Vector3 eye = seatCamera.position + bump;
                cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(mirror.position - eye, transform.up));
                cam.fieldOfView = Mathf.Lerp(50f, 21f, Mathf.SmoothStep(0f, 1f, t / (duration * 0.6f)));

                int line = Mathf.FloorToInt((t - 1f) / secondsPerLine);
                if (t >= 1f && line != shown && line < lines.Length)
                {
                    shown = line;
                    subtitle.Show(lines[line], secondsPerLine - 0.2f, "Şoför");
                }
                yield return null;
            }

            yield return fader.Fade(1f, 0.8f);
            Driving = false;
            Finish();
            cam.fieldOfView = oldFov;
            cam.nearClipPlane = oldNear;
            if (rain != null) rain.enabled = true;
            yield return new WaitForSeconds(0.6f);
            yield return fader.Fade(0f, 0.9f);
            missions.Begin(StoryStage.Mission1);
        }

        /// Aracı son noktaya koyar ve kontrolü oyuncuya geri verir
        void Finish()
        {
            transform.position = path[path.Length - 1];
            transform.rotation = Quaternion.LookRotation(path[path.Length - 1] - path[path.Length - 2]);
            interior.SetActive(false);
            exterior.SetActive(true);
            bodyCollider.enabled = true;
            if (traffic != null) traffic.SetActive(true);
            if (dayNight != null && dayAfterDrive)
            {
                dayNight.isNight = dayNight.isRaining = false;
                dayNight.Apply();
            }
            player.gameObject.SetActive(true);
            player.Teleport(dropPoint.position, dropPoint.eulerAngles.y);
            followCamera.enabled = true;
            followCamera.SetTarget(player.transform, false, true);
            MobileHUDManager.Instance.SetControlsVisible(true);
            PhoneUI.Instance.SetAvailable(true);
            MissionManager.Instance.SetHidden(false);
            SubtitleUI.Instance.Hide();
        }

        Vector3 Sample(float distance)
        {
            for (int i = 1; i < path.Length; i++)
            {
                float segment = Vector3.Distance(path[i - 1], path[i]);
                if (distance <= segment) return Vector3.Lerp(path[i - 1], path[i], distance / segment);
                distance -= segment;
            }
            return path[path.Length - 1];
        }
    }
}
