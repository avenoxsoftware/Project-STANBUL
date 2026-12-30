using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Istanbul1.EditorTools
{
    public static class IstanbulSceneSetup
    {
        const string Base = "Assets/_Project";

        [MenuItem("Tools/Istanbul/Tek Tıkla Sahneyi Kur")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("Önce Play modundan çıkın."); return; }
            if (GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset == null)
            {
                EditorUtility.DisplayDialog("URP gerekli", "Aktif Render Pipeline URP değil.", "Tamam");
                return;
            }
            foreach (var f in new[] { "Scenes", "Materials", "Prefabs", "Textures", "Lighting", "Settings" })
                Directory.CreateDirectory(Base + "/" + f);
            AssetDatabase.Refresh();
            EnsureLayers("Ground", "Building", "Road");

            var city = Object.FindAnyObjectByType<IstanbulCityGenerator>();
            if (city == null) city = new GameObject("IstanbulCity").AddComponent<IstanbulCityGenerator>();
            city.EnsureMaterials();
            SaveMaterials(city);
            city.Generate();

            var lamps = Get<StreetLightCuller>(city.gameObject);
            var env = GameObject.Find("Environment_Lighting") ?? new GameObject("Environment_Lighting");
            var day = Get<DayNightLighting>(env);
            day.city = city;
            day.lamps = lamps;

            // Güneş
            Light sun = RenderSettings.sun;
            if (sun == null)
                foreach (var go in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                {
                    var l = go.GetComponent<Light>();
                    if (l != null && l.type == LightType.Directional) { sun = l; break; }
                }
            if (sun == null) sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            day.sun = sun;

            // Post-processing
            day.volume = Get<Volume>(Child(env, "PostProcess_Volume"));
            day.volume.isGlobal = true;
            day.volume.priority = 10;
            day.dayProfile = Profile("PP_Gunduz", false);
            day.nightProfile = Profile("PP_Gece", true);

            // Gökyüzü
            day.daySky = Sky("M_Sky_Gunduz", 1.1f, 1.1f, new Color(0.5f, 0.5f, 0.5f));
            day.nightSky = Sky("M_Sky_Gece", 0.12f, 0.6f, new Color(0.15f, 0.2f, 0.35f));

            // Yansımalar
            var probe = Get<ReflectionProbe>(Child(env, "Reflection_Probe"));
            probe.transform.position = new Vector3(0, 25, -40);
            probe.size = new Vector3(1400, 300, 1000);
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.resolution = 256;
            probe.farClipPlane = 800;
            probe.hdr = true;
            day.probe = probe;

            // Yağmur
            var rain = Get<RainController>(Child(env, "Rain"));
            rain.rainMaterial = RainMaterial();
            rain.Configure();
            day.rain = rain;

            // Kamera
            Camera cam = Camera.main;
            if (cam == null)
            {
                cam = new GameObject("Main Camera").AddComponent<Camera>();
                cam.tag = "MainCamera";
                cam.gameObject.AddComponent<AudioListener>();
            }
            cam.transform.SetPositionAndRotation(new Vector3(-20, 55, -150), Quaternion.Euler(17, 0, 0));
            cam.farClipPlane = 1500;
            cam.nearClipPlane = 0.2f;
            cam.allowHDR = true;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            Get<FreeFlyCamera>(cam.gameObject);

            day.Apply();
            EditorUtility.SetDirty(day);
            EditorUtility.SetDirty(city);
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            string path = string.IsNullOrEmpty(scene.path) ? Base + "/Scenes/Istanbul_Blockout.unity" : scene.path;
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log("İstanbul sahnesi hazır: " + path);
        }

        [MenuItem("Tools/Istanbul/Gece - Gündüz Değiştir")]
        public static void Toggle()
        {
            var day = Object.FindAnyObjectByType<DayNightLighting>();
            if (day == null) { Debug.LogWarning("Önce sahneyi kurun."); return; }
            day.Toggle();
            EditorUtility.SetDirty(day);
            if (!EditorApplication.isPlaying) EditorSceneManager.MarkSceneDirty(day.gameObject.scene);
        }

        static T Get<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        static GameObject Child(GameObject parent, string name)
        {
            var t = parent.transform.Find(name);
            if (t != null) return t.gameObject;
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        static void EnsureLayers(params string[] names)
        {
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tags.FindProperty("layers");
            foreach (var name in names)
            {
                if (LayerMask.NameToLayer(name) >= 0) continue;
                bool added = false;
                for (int i = 8; i < 32 && !added; i++)
                {
                    var slot = layers.GetArrayElementAtIndex(i);
                    if (!string.IsNullOrEmpty(slot.stringValue)) continue;
                    slot.stringValue = name;
                    added = true;
                }
                if (!added) Debug.LogError("Boş layer yuvası yok: " + name);
                tags.ApplyModifiedProperties();
            }
        }

        static void SaveMaterials(IstanbulCityGenerator city)
        {
            foreach (var mat in city.AllMaterials())
            {
                if (AssetDatabase.Contains(mat)) continue;
                foreach (var prop in new[] { "_BaseMap", "_BumpMap", "_EmissionMap" })
                {
                    var tex = mat.GetTexture(prop);
                    if (tex != null && !AssetDatabase.Contains(tex))
                        AssetDatabase.CreateAsset(tex, AssetDatabase.GenerateUniqueAssetPath(Base + "/Textures/" + tex.name + ".asset"));
                }
                AssetDatabase.CreateAsset(mat, AssetDatabase.GenerateUniqueAssetPath(Base + "/Materials/" + mat.name + ".mat"));
            }
        }

        static Material Sky(string name, float exposure, float thickness, Color tint)
        {
            string path = Base + "/Materials/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Skybox/Procedural"));
            mat.SetFloat("_Exposure", exposure);
            mat.SetFloat("_AtmosphereThickness", thickness);
            mat.SetColor("_SkyTint", tint);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static Material RainMaterial()
        {
            string path = Base + "/Materials/M_Yagmur.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static VolumeProfile Profile(string name, bool night)
        {
            string path = Base + "/Settings/" + name + ".asset";
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (p != null) return p;   // elle yaptığınız ayarlar korunur
            p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, path);

            var tone = Add<Tonemapping>(p);
            tone.mode.Override(TonemappingMode.ACES);

            var bloom = Add<Bloom>(p);
            bloom.threshold.Override(night ? 0.95f : 1.2f);
            bloom.intensity.Override(night ? 0.8f : 0.2f);
            bloom.scatter.Override(0.68f);

            var vignette = Add<Vignette>(p);
            vignette.intensity.Override(night ? 0.3f : 0.2f);
            vignette.smoothness.Override(0.45f);

            var color = Add<ColorAdjustments>(p);
            color.postExposure.Override(night ? 0.35f : 0.15f);
            color.contrast.Override(night ? 14f : 10f);
            color.saturation.Override(night ? -6f : 4f);
            color.colorFilter.Override(night ? new Color(0.9f, 0.94f, 1f) : new Color(1f, 0.97f, 0.93f));

            EditorUtility.SetDirty(p);
            return p;
        }

        static T Add<T>(VolumeProfile p) where T : VolumeComponent
        {
            var c = p.Add<T>(false);
            c.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(c, p);
            return c;
        }
    }
}
