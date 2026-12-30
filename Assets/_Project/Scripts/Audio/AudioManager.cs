using UnityEngine;
using Random = System.Random;

namespace Istanbul1
{
    /// Tüm sesler kodla üretilir. Inspector'dan klip atanırsa onun yerine o çalar.
    public class AudioManager : MonoBehaviour
    {
        const int Rate = 22050;

        [Header("İsteğe bağlı klipler (boşsa üretilir)")]
        public AudioClip engineClip;
        public AudioClip rainClip, shotClip, reloadClip, messageClip;

        public static AudioManager Instance { get; private set; }

        AudioSource engine, rain, sfx;
        RainController weather;
        ParticleSystemRenderer rainRenderer;
        IntroDriveCutscene cutscene;
        Transform vehicle;
        SimpleCarController car;

        void Awake()
        {
            Instance = this;
            AudioListener.volume = SaveManager.Volume;
            var random = new Random(34);
            if (engineClip == null) engineClip = Engine();
            if (rainClip == null) rainClip = PinkNoise(random);
            if (shotClip == null) shotClip = Shot(random);
            if (reloadClip == null) reloadClip = Reload(random);
            if (messageClip == null) messageClip = Message();
            engine = Source(engineClip, true);
            rain = Source(rainClip, true);
            sfx = Source(null, false);
        }

        void Start()
        {
            weather = FindAnyObjectByType<RainController>(FindObjectsInactive.Include);
            if (weather != null) rainRenderer = weather.GetComponent<ParticleSystemRenderer>();
            cutscene = FindAnyObjectByType<IntroDriveCutscene>();
        }

        void OnEnable() => CombatEvents.GunShot += OnPlayerShot;
        void OnDisable() => CombatEvents.GunShot -= OnPlayerShot;

        AudioSource Source(AudioClip clip, bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = loop;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            if (loop) s.volume = 0f;
            return s;
        }

        void OnPlayerShot(Vector3 position) => Play(shotClip, 0.8f);

        public void PlayEnemyShot(Vector3 position)
        {
            var cam = Camera.main;
            if (cam == null) return;
            float near = 1f - Vector3.Distance(cam.transform.position, position) / 60f;
            if (near > 0f) Play(shotClip, 0.6f * near);
        }

        public void PlayReload() => Play(reloadClip, 0.7f);
        public void PlayMessage() => Play(messageClip, 0.7f);

        void Play(AudioClip clip, float volume)
        {
            if (clip != null && sfx != null) sfx.PlayOneShot(clip, volume);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // Motor: oyuncunun aracı veya sinematikteki sedan
            float speed = -1f;
            if (PlayerRef.Vehicle != null)
            {
                if (vehicle != PlayerRef.Vehicle)
                {
                    vehicle = PlayerRef.Vehicle;
                    car = vehicle.GetComponent<SimpleCarController>();
                }
                if (car != null) speed = car.SpeedKmh;
            }
            else if (cutscene != null && cutscene.Driving) speed = cutscene.SpeedKmh;

            bool running = speed >= 0f;
            if (running)
            {
                float gear = speed < 130f ? Mathf.Repeat(speed, 45f) / 45f : 1f;   // basit vites hissi
                float pitch = 0.75f + Mathf.Min(speed, 170f) / 170f * 0.9f + gear * 0.35f;
                engine.pitch = Mathf.Lerp(engine.pitch, pitch, 8f * dt);
            }
            Fade(engine, running ? 0.35f : 0f, dt * 2f);

            // Yağmur: kapalı mekanda / araç içinde boğuk
            bool raining = weather != null && weather.IsRaining;
            bool sheltered = rainRenderer != null && !rainRenderer.enabled;
            Fade(rain, raining ? (sheltered ? 0.12f : 0.3f) : 0f, dt * 0.5f);
        }

        static void Fade(AudioSource s, float target, float step)
        {
            if (s.clip == null) return;
            s.volume = Mathf.MoveTowards(s.volume, target, step);
            if (s.volume > 0f && !s.isPlaying) s.Play();
            else if (s.volume <= 0f && s.isPlaying) s.Stop();
        }

        // ------------------------------------------------------------ Üreteçler

        static AudioClip Make(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Sine(float hz, float t) => Mathf.Sin(2f * Mathf.PI * hz * t);
        static float Noise(Random r) => (float)r.NextDouble() * 2f - 1f;

        static AudioClip Engine()
        {
            var d = new float[Rate];   // 1 sn; tam sayı frekanslar kesintisiz döner
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / Rate;
                float v = Sine(55, t) + 0.5f * Sine(110, t) + 0.33f * Sine(165, t) + 0.2f * Sine(220, t);
                d[i] = v * (0.75f + 0.25f * Sine(27, t)) * 0.4f;
            }
            return Make("Motor", d);
        }

        static AudioClip PinkNoise(Random r)
        {
            const int length = Rate * 3, overlap = Rate / 4;
            var raw = new float[length + overlap];
            float b0 = 0f, b1 = 0f, b2 = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                float white = Noise(r);
                b0 = 0.99765f * b0 + white * 0.099046f;
                b1 = 0.963f * b1 + white * 0.2965164f;
                b2 = 0.57f * b2 + white * 1.0526913f;
                raw[i] = Mathf.Clamp((b0 + b1 + b2 + white * 0.1848f) * 0.15f, -1f, 1f);
            }
            var d = new float[length];
            System.Array.Copy(raw, d, length);
            for (int i = 0; i < overlap; i++)   // döngü dikişini yumuşat
                d[i] = Mathf.Lerp(raw[length + i], raw[i], (float)i / overlap);
            return Make("Yagmur", d);
        }

        static AudioClip Shot(Random r)
        {
            var d = new float[Rate / 3];
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / Rate;
                d[i] = Mathf.Clamp(Noise(r) * Mathf.Exp(-t * 22f) + Sine(90, t) * Mathf.Exp(-t * 14f) * 0.8f, -1f, 1f);
            }
            return Make("Ates", d);
        }

        static AudioClip Reload(Random r)
        {
            var d = new float[(int)(Rate * 1.3f)];
            foreach (float at in new[] { 0.08f, 0.75f, 1.15f })
                for (int i = 0; i < Rate / 12; i++)
                {
                    float t = (float)i / Rate;
                    d[(int)(at * Rate) + i] = (Noise(r) * 0.6f + Sine(1800, t) * 0.4f) * Mathf.Exp(-t * 70f);
                }
            return Make("Sarjor", d);
        }

        static AudioClip Message()
        {
            var d = new float[Rate];
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / Rate;
                if (t < 0.12f) d[i] = Sine(880, t) * 0.5f;
                else if (t > 0.16f && t < 0.3f) d[i] = Sine(1320, t) * 0.5f;
                else if ((t > 0.45f && t < 0.65f) || (t > 0.75f && t < 0.95f))
                    d[i] = Mathf.Sign(Sine(150, t)) * 0.15f;   // titreşim vızıltısı
            }
            return Make("Mesaj", d);
        }
    }
}
