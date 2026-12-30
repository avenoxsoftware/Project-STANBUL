using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Istanbul1.EditorTools
{
    public static class IstanbulPhase5Setup
    {
        const string ProductName = "Project: İstanbul";
        const string UiName = "_Phase5_UI";

        static Font font;
        static Sprite circle;
        static readonly Color gold = new Color(1f, 0.76f, 0.3f);
        static readonly Color dark = new Color(0.14f, 0.15f, 0.18f, 1f);

        [MenuItem("Tools/Istanbul/Aşama 5: Ana Menü, Ses ve Android Finalini Kur")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("Önce Play modundan çıkın."); return; }
            var hud = Object.FindAnyObjectByType<MobileHUDManager>(FindObjectsInactive.Include);
            var prolog = Object.FindAnyObjectByType<HotelPrologSequence>(FindObjectsInactive.Include);
            if (hud == null || prolog == null || hud.transform.Find("P4_Arayuz") == null)
            {
                EditorUtility.DisplayDialog("Aşama 4 eksik",
                    "Önce 'Aşama 4: Hikaye, Telefon ve Görevleri Kur' komutunu çalıştırın.", "Tamam");
                return;
            }
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            circle = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Textures/T_UI_Daire.png");

            var old = GameObject.Find("_Phase5");
            if (old != null) Object.DestroyImmediate(old);
            var oldUi = hud.transform.Find(UiName);
            if (oldUi != null) Object.DestroyImmediate(oldUi.gameObject);

            new GameObject("_Phase5").AddComponent<AudioManager>();
            FixCarSidePoint(prolog);
            BuildUi(hud.transform);
            ApplyPlayerSettings();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scene.path, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("Aşama 5 kuruldu. APK adımları için KURULUM.md'ye bakın.");
        }

        /// Eski Aşama 4 kurulumunda boş kalan "arabanın yanı" noktası
        static void FixCarSidePoint(HotelPrologSequence prolog)
        {
            if (prolog.carSidePoint != null) return;
            var side = new GameObject("Araba_Yani").transform;
            side.SetParent(prolog.transform, false);
            side.SetPositionAndRotation(prolog.drive.transform.position + new Vector3(0, 0.1f, 6f),
                                        Quaternion.Euler(0, 180f, 0));
            prolog.carSidePoint = side;
            EditorUtility.SetDirty(prolog);
        }

        static void ApplyPlayerSettings()
        {
            PlayerSettings.productName = ProductName;
            if (string.IsNullOrEmpty(PlayerSettings.companyName) || PlayerSettings.companyName == "DefaultCompany")
                PlayerSettings.companyName = "Istanbul Studio";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            var android = NamedBuildTarget.Android;
            string id = PlayerSettings.GetApplicationIdentifier(android);
            if (string.IsNullOrEmpty(id) || id.Contains("DefaultCompany") || id.Contains("UnityTechnologies"))
                PlayerSettings.SetApplicationIdentifier(android, "com.istanbulstudio.projectistanbul");
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.bundleVersion = "0.5.0";
        }

        // ------------------------------------------------------------ Arayüz

        static void BuildUi(Transform hud)
        {
            Vector2 mid = Vector2.one * 0.5f, left = new Vector2(0f, 0.5f);
            var root = Stretch(UiName, hud);
            var menu = root.gameObject.AddComponent<MainMenuUI>();

            var safe = Stretch("DuraklatAlani", root);
            safe.gameObject.AddComponent<SafeArea>();
            menu.pauseButton = Btn("Btn_Duraklat", safe, Vector2.one, new Vector2(-480, -70), new Vector2(100, 100),
                                   "II", 40, dark);

            // Ana menü: solda koyu sütun, sağda şehir görünür
            var main = Stretch("AnaMenu", root);
            Img(main, new Color(0, 0, 0, 0.2f), true);
            menu.mainPanel = main.gameObject;
            var column = Rect("Sutun", main, left, new Vector2(390, 0), new Vector2(660, 1400));
            Img(column, new Color(0.02f, 0.025f, 0.035f, 0.9f), false);
            Label("Baslik", column, mid, new Vector2(0, 330), new Vector2(620, 90), 76, "PROJECT:").color = Color.white;
            Label("Baslik2", column, mid, new Vector2(0, 240), new Vector2(620, 100), 96, "İSTANBUL").color = gold;
            Img(Rect("Cizgi", column, mid, new Vector2(0, 170), new Vector2(440, 4)), gold, false);
            menu.playButton = Btn("Btn_Oyna", column, mid, new Vector2(0, 60), new Vector2(500, 110),
                                  "OYNA / DEVAM ET", 40, new Color(0.55f, 0.38f, 0.08f, 1f));
            menu.newGameButton = Btn("Btn_Yeni", column, mid, new Vector2(0, -75), new Vector2(500, 110),
                                     "YENİ OYUN", 36, dark);
            menu.newGameText = menu.newGameButton.GetComponentInChildren<Text>();
            menu.menuSettingsButton = Btn("Btn_Ayarlar", column, mid, new Vector2(0, -210), new Vector2(500, 110),
                                          "AYARLAR", 36, dark);
            menu.saveInfoText = Label("Kayit", column, mid, new Vector2(0, -330), new Vector2(560, 50), 28, "");

            // Duraklatma
            var pause = Dialog("Duraklatma", root, "DURAKLATILDI", out var pauseBox);
            menu.pausePanel = pause;
            menu.resumeButton = Btn("Btn_Devam", pauseBox, mid, new Vector2(0, 100), new Vector2(520, 110),
                                    "DEVAM ET", 38, dark);
            menu.pauseSettingsButton = Btn("Btn_Ayarlar", pauseBox, mid, new Vector2(0, -35), new Vector2(520, 110),
                                           "AYARLAR", 38, dark);
            menu.toMenuButton = Btn("Btn_AnaMenu", pauseBox, mid, new Vector2(0, -170), new Vector2(520, 110),
                                    "ANA MENÜ", 38, dark);

            // Ayarlar
            menu.settingsPanel = Dialog("Ayarlar", root, "AYARLAR", out var box);
            Label("SesYazi", box, mid, new Vector2(0, 160), new Vector2(600, 50), 32, "Ses Seviyesi (Master Volume)");
            menu.volumeSlider = BuildSlider(box, new Vector2(0, 80));
            Label("GrafikYazi", box, mid, new Vector2(0, -20), new Vector2(600, 50), 32, "Grafik Kalitesi");
            string[] names = { "DÜŞÜK", "ORTA", "YÜKSEK" };
            menu.qualityButtons = new Button[3];
            for (int i = 0; i < 3; i++)
                menu.qualityButtons[i] = Btn("Btn_Kalite" + i, box, mid, new Vector2((i - 1) * 210, -100),
                                             new Vector2(190, 90), names[i], 30, dark);
            menu.backButton = Btn("Btn_Geri", box, mid, new Vector2(0, -235), new Vector2(360, 90), "GERİ", 34, dark);

            EditorUtility.SetDirty(menu);
        }

        static GameObject Dialog(string name, Transform parent, string title, out RectTransform box)
        {
            Vector2 mid = Vector2.one * 0.5f;
            var shade = Stretch(name, parent);
            Img(shade, new Color(0, 0, 0, 0.75f), true);
            box = Rect("Kutu", shade, mid, Vector2.zero, new Vector2(760, 640));
            Img(box, new Color(0.035f, 0.04f, 0.055f, 0.98f), true);
            Label("Baslik", box, mid, new Vector2(0, 250), new Vector2(700, 70), 52, title).color = gold;
            return shade.gameObject;
        }

        static Slider BuildSlider(Transform parent, Vector2 pos)
        {
            Vector2 mid = Vector2.one * 0.5f;
            var root = Rect("SesSlider", parent, mid, pos, new Vector2(560, 70));
            Img(root, Color.clear, true);   // geniş dokunma alanı
            var back = Rect("Zemin", root, mid, Vector2.zero, new Vector2(560, 16));
            Img(back, dark, false);
            var fillArea = Rect("DolguAlani", root, mid, Vector2.zero, new Vector2(560, 16));
            var fill = Stretch("Dolgu", fillArea);
            Img(fill, gold, false);
            var handleArea = Rect("TutamacAlani", root, mid, Vector2.zero, new Vector2(500, 60));
            var handle = Rect("Tutamac", handleArea, mid, Vector2.zero, new Vector2(60, 0));
            var knob = Img(handle, Color.white, true);
            knob.sprite = circle;

            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = knob;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.value = 0.8f;
            return slider;
        }

        static Button Btn(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size,
                          string text, int fontSize, Color color)
        {
            var r = Rect(name, parent, anchor, pos, size);
            var image = Img(r, color, true);
            var button = r.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            Label("Yazi", r, Vector2.one * 0.5f, Vector2.zero, size, fontSize, text);
            return button;
        }

        static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = anchor;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            return r;
        }

        static RectTransform Stretch(string name, Transform parent)
        {
            var r = Rect(name, parent, Vector2.zero, Vector2.zero, Vector2.zero);
            r.anchorMax = Vector2.one;
            return r;
        }

        static Image Img(RectTransform r, Color color, bool raycast)
        {
            var image = r.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        static Text Label(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size,
                          int fontSize, string content)
        {
            var t = Rect(name, parent, anchor, pos, size).gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = fontSize;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = Color.white;
            t.raycastTarget = false;
            t.text = content;
            return t;
        }
    }
}
