using UnityEngine;
using UnityEngine.Rendering;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Istanbul1
{
    public class DayNightLighting : MonoBehaviour
    {
        [Header("Durum (L: gece/gündüz, T: yağmur)")]
        public bool isNight;
        public bool isRaining;

        [Header("Referanslar")]
        public IstanbulCityGenerator city;
        public StreetLightCuller lamps;
        public RainController rain;
        public Light sun;
        public Volume volume;
        public VolumeProfile dayProfile, nightProfile;
        public Material daySky, nightSky;
        public ReflectionProbe probe;

        void Start() => Apply();

        void Update()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return;
            bool l = kb.lKey.wasPressedThisFrame, r = kb.tKey.wasPressedThisFrame;
#else
            bool l = Input.GetKeyDown(KeyCode.L), r = Input.GetKeyDown(KeyCode.T);
#endif
            if (l) { isNight = !isNight; isRaining = isNight; Apply(); }   // L: gece + yağmur
            if (r) { isRaining = !isRaining; Apply(); }
        }

        [ContextMenu("Gece / Gündüz Değiştir")]
        public void Toggle()
        {
            isNight = !isNight;
            isRaining = isNight;
            Apply();
        }

        [ContextMenu("Ayarları Uygula")]
        public void Apply()
        {
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(isNight ? 55f : 38f, isNight ? 30f : -35f, 0f);
                sun.color = isNight ? new Color(0.5f, 0.62f, 0.9f) : new Color(1f, 0.93f, 0.82f);
                sun.intensity = isNight ? 0.18f : (isRaining ? 0.55f : 1.4f);
                sun.shadows = LightShadows.Soft;
                RenderSettings.sun = sun;
            }

            RenderSettings.skybox = isNight ? nightSky : daySky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = isNight ? new Color(0.09f, 0.12f, 0.2f) : new Color(0.55f, 0.65f, 0.8f);
            RenderSettings.ambientEquatorColor = isNight ? new Color(0.09f, 0.08f, 0.1f) : new Color(0.45f, 0.45f, 0.45f);
            RenderSettings.ambientGroundColor = isNight ? new Color(0.035f, 0.03f, 0.03f) : new Color(0.22f, 0.2f, 0.18f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = isNight ? new Color(0.055f, 0.07f, 0.11f) : new Color(0.66f, 0.72f, 0.79f);
            RenderSettings.fogDensity = isRaining ? 0.0038f : (isNight ? 0.0028f : 0.0018f);

            if (volume != null) volume.sharedProfile = isNight ? nightProfile : dayProfile;
            ApplyMaterials();
            if (lamps != null) lamps.SetNight(isNight);
            if (rain != null) rain.SetRaining(isRaining);
            if (probe != null && probe.isActiveAndEnabled) probe.RenderProbe();
        }

        void ApplyMaterials()
        {
            if (city == null) return;
            var m = city.materials;
            Wet(m.asphalt, new Color(0.16f, 0.16f, 0.17f), 0.25f, 0.82f);
            Wet(m.sidewalk, new Color(0.42f, 0.39f, 0.36f), 0.2f, 0.7f);
            Wet(m.ground, new Color(0.27f, 0.25f, 0.22f), 0.15f, 0.55f);
            Wet(m.concrete, new Color(0.55f, 0.53f, 0.5f), 0.2f, 0.6f);
            Wet(m.paint, new Color(0.8f, 0.8f, 0.76f), 0.3f, 0.8f);

            Glow(m.lampGlow, isNight ? new Color(1f, 0.7f, 0.38f) * 5f : Color.black);
            Glow(m.shop, isNight ? new Color(1f, 0.65f, 0.35f) * 0.7f : Color.black);
            foreach (var f in m.facades) Glow(f, isNight ? Color.white * 1.8f : Color.black);
        }

        void Wet(Material mat, Color dry, float drySmooth, float wetSmooth)
        {
            if (mat == null) return;
            Color c = isRaining ? dry * 0.6f : dry;
            c.a = 1f;
            mat.SetColor("_BaseColor", c);
            mat.SetFloat("_Smoothness", isRaining ? wetSmooth : drySmooth);
        }

        static void Glow(Material mat, Color c)
        {
            if (mat != null) mat.SetColor("_EmissionColor", c);
        }
    }
}
