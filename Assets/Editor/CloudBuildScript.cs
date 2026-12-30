using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Istanbul1.EditorTools
{
    public static class CloudBuildScript
    {
        static void Check(bool condition, string message)
        {
            if (!condition)
                throw new Exception("KURULUM HATASI: " + message);
        }

        static UniversalRenderPipelineAsset PrepareURP()
        {
            const string settingsFolder = "Assets/_Project/Settings";
            const string rendererPath = settingsFolder + "/UniversalRenderer.asset";
            const string pipelinePath = settingsFolder + "/UniversalRenderPipeline.asset";

            Directory.CreateDirectory(settingsFolder);
            AssetDatabase.Refresh();

            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(
                pipelinePath
            );

            if (urp == null)
            {
                var renderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(
                    rendererPath
                );

                if (renderer == null)
                {
                    renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(renderer, rendererPath);
                    AssetDatabase.SaveAssets();
                }

                urp = UniversalRenderPipelineAsset.Create(renderer);

                Check(urp != null, "URP Asset oluşturulamadı.");

                AssetDatabase.CreateAsset(urp, pipelinePath);
                AssetDatabase.SaveAssets();
            }

            Check(urp != null, "URP varlığı yüklenemedi.");

            GraphicsSettings.defaultRenderPipeline = urp;

            int previousQuality = QualitySettings.GetQualityLevel();

            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }

            QualitySettings.SetQualityLevel(previousQuality, false);
            QualitySettings.renderPipeline = urp;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("URP hazır: " + urp.name);

            return urp;
        }

        public static void BuildAndroid()
        {
            try
            {
                Debug.Log("===== PROJECT ISTANBUL BULUT DERLEMESİ =====");

                PrepareURP();

                EditorSceneManager.NewScene(
                    NewSceneSetup.EmptyScene,
                    NewSceneMode.Single
                );

                Debug.Log("AŞAMA 1: Şehir kuruluyor.");

                IstanbulSceneSetup.Build();

                Check(
                    Object.FindAnyObjectByType<IstanbulCityGenerator>() != null,
                    "Aşama 1 şehir oluşturamadı."
                );

                Check(Camera.main != null, "Ana kamera oluşturulamadı.");

                Debug.Log("AŞAMA 1 BAŞARILI");

                Debug.Log("AŞAMA 2: Karakter ve araç.");

                IstanbulPhase2Setup.Build();

                Check(GameObject.Find("_Phase2") != null,
                    "Aşama 2 oluşturulamadı.");

                Debug.Log("AŞAMA 2 BAŞARILI");

                Debug.Log("AŞAMA 3: Oyun sistemleri.");

                IstanbulPhase3Setup.Build();

                Check(GameObject.Find("_Phase3") != null,
                    "Aşama 3 oluşturulamadı.");

                Debug.Log("AŞAMA 3 BAŞARILI");

                Debug.Log("AŞAMA 4: Hikâye ve görevler.");

                IstanbulPhase4Setup.Build();

                Check(
                    Object.FindAnyObjectByType<HotelPrologSequence>(
                        FindObjectsInactive.Include
                    ) != null,
                    "Aşama 4 prolog oluşturamadı."
                );

                Debug.Log("AŞAMA 4 BAŞARILI");

                Debug.Log("AŞAMA 5: Menü ve Android ayarları.");

                IstanbulPhase5Setup.Build();

                Check(GameObject.Find("_Phase5") != null,
                    "Aşama 5 oluşturulamadı.");

                AssetDatabase.SaveAssets();

                var scene = EditorSceneManager.GetActiveScene();

                Check(!string.IsNullOrEmpty(scene.path),
                    "Sahne kaydedilmedi.");

                EditorSceneManager.SaveScene(scene);

                Check(
                    EditorBuildSettings.scenes.Any(
                        s => s.enabled && s.path == scene.path
                    ),
                    "Şehir sahnesi Build Settings'e eklenmedi."
                );

                Debug.Log("TÜM AŞAMALAR BAŞARILI.");

                Directory.CreateDirectory("build");

                var options = new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes
                        .Where(s => s.enabled)
                        .Select(s => s.path)
                        .ToArray(),

                    locationPathName = "build/ProjectIstanbul.apk",
                    target = BuildTarget.Android,
                    options = BuildOptions.None
                };

                Debug.Log("ANDROID APK DERLEMESİ BAŞLIYOR.");

                BuildReport report = BuildPipeline.BuildPlayer(options);

                Check(
                    report.summary.result == BuildResult.Succeeded,
                    "Android derlemesi başarısız: " +
                    report.summary.result
                );

                Debug.Log(
                    "APK BAŞARILI: " +
                    report.summary.totalSize +
                    " byte"
                );

                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }
    }
}
