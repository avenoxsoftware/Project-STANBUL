using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Istanbul1
{
    /// Üç kalite seviyesi. URP asset'inin kopyası değiştirilir; projedeki asset'e dokunulmaz.
    public static class GraphicsQuality
    {
        static UniversalRenderPipelineAsset copy;
        static RenderPipelineAsset original;

        public static void Apply(int level)
        {
            if (copy == null && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset active)
            {
                original = QualitySettings.renderPipeline;
                copy = Object.Instantiate(active);
                QualitySettings.renderPipeline = copy;
                Application.quitting += Restore;
            }
            if (copy != null)
            {
                copy.renderScale = level == 0 ? 0.65f : level == 1 ? 0.8f : 1f;
                copy.shadowDistance = level == 0 ? 0f : level == 1 ? 35f : 70f;
            }
            Application.targetFrameRate = level == 0 ? 30 : 60;

            var cam = Camera.main;
            if (cam != null) cam.GetUniversalAdditionalCameraData().renderPostProcessing = level > 0;

            var lamps = Object.FindAnyObjectByType<StreetLightCuller>();
            if (lamps != null) lamps.maxActive = level == 0 ? 8 : level == 1 ? 12 : 20;

            var rain = Object.FindAnyObjectByType<RainController>(FindObjectsInactive.Include);
            if (rain != null)
            {
                rain.dropsPerSecond = level == 0 ? 600f : level == 1 ? 1200f : 2200f;
                var emission = rain.GetComponent<ParticleSystem>().emission;
                emission.rateOverTime = rain.dropsPerSecond;
            }
        }

        static void Restore()
        {
            Application.quitting -= Restore;
            QualitySettings.renderPipeline = original;
            if (copy != null) Object.Destroy(copy);
            copy = null;
        }
    }
}
