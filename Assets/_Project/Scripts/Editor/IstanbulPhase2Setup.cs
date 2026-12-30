using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace Istanbul1.EditorTools
{
    public static class IstanbulPhase2Setup
    {
        const string Base = "Assets/_Project";
        static Sprite circle;
        static Font font;

        [MenuItem("Tools/Istanbul/Aşama 2: Karakter ve Araçları Kur")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("Önce Play modundan çıkın."); return; }
            var city = Object.FindAnyObjectByType<IstanbulCityGenerator>();
            var cam = Camera.main;
            if (city == null || cam == null)
            {
                EditorUtility.DisplayDialog("Şehir bulunamadı",
                    "Aşama 1 sahnesini açın (Istanbul_Blockout) ve tekrar deneyin.", "Tamam");
                return;
            }
            Directory.CreateDirectory(Base + "/Materials");
            Directory.CreateDirectory(Base + "/Textures");
            AssetDatabase.Refresh();
            AddLayer("Player");
            AddLayer("Vehicle");

            Remove("_Phase2");
            Remove("MobileHUD");
            var root = new GameObject("_Phase2").transform;
            Physics.SyncTransforms();

            // Kamera
            var fly = cam.GetComponent<FreeFlyCamera>();
            if (fly != null) fly.enabled = false;
            var follow = cam.GetComponent<ThirdPersonCamera>();
            if (follow == null) follow = cam.gameObject.AddComponent<ThirdPersonCamera>();
            follow.obstacles = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player", "Vehicle");

            var player = BuildPlayer(root, OnGround(-20f, -34f), cam.transform);
            follow.target = player.transform;
            cam.transform.position = player.transform.position + new Vector3(0, 3, -5);
            cam.transform.LookAt(player.transform.position + Vector3.up * 1.5f);

            var black = Mat("M_Sedan_Siyah", new Color(0.015f, 0.015f, 0.018f), 0.5f, 0.85f);
            var white = Mat("M_Sedan_Beyaz", new Color(0.8f, 0.81f, 0.83f), 0.35f, 0.85f);
            BuildCar(root, "Sedan_Siyah", OnGround(-20f, -37f), 90f, black, follow);
            BuildCar(root, "Sedan_Beyaz", OnGround(-20f, 0f), 90f, white, follow);

            var day = Object.FindAnyObjectByType<DayNightLighting>();
            BuildHud(day);

            // Mobil için ucuz değerler
            var lamps = city.GetComponent<StreetLightCuller>();
            if (lamps != null) { lamps.maxActive = 16; lamps.maxDistance = 70f; EditorUtility.SetDirty(lamps); }
            if (day != null && day.rain != null)
            {
                day.rain.dropsPerSecond = 1500f;
                day.rain.Configure();
                EditorUtility.SetDirty(day.rain);
            }
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

            EditorUtility.SetDirty(follow);
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            if (string.IsNullOrEmpty(scene.path))
            {
                Directory.CreateDirectory(Base + "/Scenes");
                EditorSceneManager.SaveScene(scene, Base + "/Scenes/Istanbul_Blockout.unity");
            }
            else EditorSceneManager.SaveScene(scene);
            scene = EditorSceneManager.GetActiveScene();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scene.path, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("Aşama 2 kuruldu. Play'e basın.");
        }

        static void Remove(string name)
        {
            var go = GameObject.Find(name);
            if (go != null) Object.DestroyImmediate(go);
        }

        static Vector3 OnGround(float x, float z)
        {
            return Physics.Raycast(new Vector3(x, 3f, z), Vector3.down, out var hit, 10f)
                ? hit.point + Vector3.up * 0.05f : new Vector3(x, 0.1f, z);
        }

        static void AddLayer(string name)
        {
            if (LayerMask.NameToLayer(name) >= 0) return;
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tags.FindProperty("layers");
            for (int i = 8; i < 32; i++)
            {
                var slot = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(slot.stringValue)) continue;
                slot.stringValue = name;
                tags.ApplyModifiedProperties();
                return;
            }
            Debug.LogError("Boş layer yuvası yok: " + name);
        }

        static Material Mat(string name, Color color, float metallic, float smooth, Color? glow = null)
        {
            string path = Base + "/Materials/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smooth);
            if (glow.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", glow.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static Renderer Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale,
                             Material mat, bool shadow = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.layer = parent.gameObject.layer;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.On
                                         : UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }

        static GameObject Empty(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.layer = parent.gameObject.layer;
            return go;
        }

        static GameObject BuildPlayer(Transform root, Vector3 pos, Transform cam)
        {
            var go = Empty("Player", root, Vector3.zero);
            go.transform.position = pos;
            go.layer = LayerMask.NameToLayer("Player");
            go.tag = "Player";
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0, 0.9f, 0);
            cc.stepOffset = 0.35f;
            cc.slopeLimit = 45f;
            var jacket = Mat("M_Oyuncu", new Color(0.08f, 0.16f, 0.3f), 0f, 0.3f);
            var face = Mat("M_Oyuncu_Yuz", new Color(0.65f, 0.45f, 0.32f), 0f, 0.3f);
            Part(PrimitiveType.Capsule, "Gövde", go.transform, new Vector3(0, 0.9f, 0),
                 new Vector3(0.6f, 0.9f, 0.6f), jacket, true);
            Part(PrimitiveType.Cube, "Yüz_Yönü", go.transform, new Vector3(0, 1.5f, 0.27f),
                 new Vector3(0.3f, 0.2f, 0.12f), face);
            go.AddComponent<MobileThirdPersonController>().cameraTransform = cam;
            go.AddComponent<PlayerInteractor>();
            return go;
        }

        internal static GameObject BuildCar(Transform root, string name, Vector3 pos, float yaw, Material paint,
                             ThirdPersonCamera follow)
        {
            var go = Empty(name, root, Vector3.zero);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            go.layer = LayerMask.NameToLayer("Vehicle");
            var t = go.transform;

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 1350f;
            rb.linearDamping = 0.03f;
            rb.angularDamping = 0.5f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var lower = go.AddComponent<BoxCollider>();
            lower.center = new Vector3(0, 0.72f, 0);
            lower.size = new Vector3(1.8f, 0.6f, 4.5f);
            var upper = go.AddComponent<BoxCollider>();
            upper.center = new Vector3(0, 1.24f, -0.3f);
            upper.size = new Vector3(1.6f, 0.45f, 2.2f);

            var glass = Mat("M_Sedan_Cam", new Color(0.03f, 0.05f, 0.07f), 0.3f, 0.92f);
            var tire = Mat("M_Lastik", new Color(0.02f, 0.02f, 0.02f), 0f, 0.2f);
            var rim = Mat("M_Jant", new Color(0.6f, 0.62f, 0.65f), 0.9f, 0.7f);
            var head = Mat("M_Far", Color.white, 0f, 0.8f, Color.white * 1.2f);
            var off = Mat("M_Stop_Kapali", new Color(0.25f, 0.01f, 0.01f), 0f, 0.6f, Color.black);
            var on = Mat("M_Stop_Acik", new Color(0.8f, 0.02f, 0.02f), 0f, 0.6f, new Color(3f, 0.05f, 0.02f));

            Part(PrimitiveType.Cube, "Alt_Gövde", t, new Vector3(0, 0.72f, 0), new Vector3(1.8f, 0.55f, 4.5f), paint, true);
            Part(PrimitiveType.Cube, "Camlar", t, new Vector3(0, 1.2f, -0.3f), new Vector3(1.62f, 0.42f, 2.25f), glass, true);
            Part(PrimitiveType.Cube, "Tavan", t, new Vector3(0, 1.45f, -0.35f), new Vector3(1.55f, 0.09f, 1.65f), paint);
            Part(PrimitiveType.Cube, "B_Direği", t, new Vector3(0, 1.2f, -0.3f), new Vector3(1.64f, 0.44f, 0.12f), paint);

            var car = go.AddComponent<SimpleCarController>();
            car.brakeOff = off;
            car.brakeOn = on;
            car.brakeLamps = new Renderer[2];
            car.headlights = new Light[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Part(PrimitiveType.Cube, "Far", t, new Vector3(side * 0.6f, 0.8f, 2.26f), new Vector3(0.36f, 0.14f, 0.05f), head);
                car.brakeLamps[i] = Part(PrimitiveType.Cube, "Stop", t, new Vector3(side * 0.6f, 0.83f, -2.26f),
                                         new Vector3(0.4f, 0.14f, 0.05f), off);
                var l = Empty("Far_Işığı", t, new Vector3(side * 0.6f, 0.8f, 2.35f)).AddComponent<Light>();
                l.transform.localRotation = Quaternion.Euler(7f, 0, 0);
                l.type = LightType.Spot;
                l.range = 30f;
                l.spotAngle = 60f;
                l.innerSpotAngle = 30f;
                l.intensity = 120f;
                l.color = new Color(1f, 0.95f, 0.85f);
                l.shadows = LightShadows.None;
                l.enabled = false;
                car.headlights[i] = l;
            }

            string[] names = { "Teker_OnSol", "Teker_OnSag", "Teker_ArkaSol", "Teker_ArkaSag" };
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector3(i % 2 == 0 ? -0.82f : 0.82f, 0.4f, i < 2 ? 1.45f : -1.4f);
                var w = Empty(names[i] + "_Collider", t, p).AddComponent<WheelCollider>();
                w.radius = 0.34f;
                w.mass = 22f;
                w.suspensionDistance = 0.18f;
                w.forceAppPointDistance = 0.1f;
                w.wheelDampingRate = 0.3f;
                w.suspensionSpring = new JointSpring { spring = 35000f, damper = 4500f, targetPosition = 0.5f };
                w.forwardFriction = Friction(0.4f, 1f, 0.8f, 0.75f, 1.6f);
                w.sidewaysFriction = Friction(0.25f, 1f, 0.5f, 0.8f, 1.8f);
                car.wheels[i] = w;

                var visual = Empty(names[i], t, p).transform;
                var tyre = Part(PrimitiveType.Cylinder, "Lastik", visual, Vector3.zero, new Vector3(0.68f, 0.12f, 0.68f), tire);
                tyre.transform.localRotation = Quaternion.Euler(0, 0, 90);
                Part(PrimitiveType.Cube, "Jant", visual, Vector3.zero, new Vector3(0.26f, 0.4f, 0.09f), rim);
                car.wheelVisuals[i] = visual;
            }

            var interaction = go.AddComponent<VehicleInteraction>();
            interaction.driverDoor = Empty("Sürücü_Kapısı", t, new Vector3(-1.35f, 0f, 0.1f)).transform;
            interaction.followCamera = follow;
            return go;
        }

        static WheelFrictionCurve Friction(float es, float ev, float asSlip, float av, float stiffness)
        {
            return new WheelFrictionCurve
            {
                extremumSlip = es, extremumValue = ev,
                asymptoteSlip = asSlip, asymptoteValue = av, stiffness = stiffness
            };
        }

        // ------------------------------------------------------------ Arayüz

        static void BuildHud(DayNightLighting day)
        {
            circle = CircleSprite();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureEventSystem();

            var go = new GameObject("MobileHUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GameInput>();
            var hud = go.AddComponent<MobileHUDManager>();
            hud.dayNight = day;

            // Bakış alanı en altta olmalı ki butonlar dokunuşu önce alsın
            var lookRect = Rect("BakisAlani", go.transform, new Vector2(0.5f, 0), Vector2.one, Vector2.zero, Vector2.zero);
            lookRect.gameObject.AddComponent<Image>().color = Color.clear;
            lookRect.gameObject.AddComponent<TouchLookArea>();

            var safe = Rect("SafeArea", go.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            safe.gameObject.AddComponent<SafeArea>();
            var foot = Rect("Yaya", safe, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var drive = Rect("Arac", safe, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            hud.footGroup = foot.gameObject;
            hud.carGroup = drive.gameObject;

            Vector2 bl = Vector2.zero, br = new Vector2(1, 0), tr = Vector2.one;

            var pad = Rect("Joystick", foot, bl, bl, new Vector2(250, 250), new Vector2(300, 300));
            var padImage = pad.gameObject.AddComponent<Image>();
            padImage.sprite = circle;
            padImage.color = new Color(0, 0, 0, 0.35f);
            var knob = Rect("Topuz", pad, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(130, 130));
            var knobImage = knob.gameObject.AddComponent<Image>();
            knobImage.sprite = circle;
            knobImage.color = new Color(1, 1, 1, 0.7f);
            knobImage.raycastTarget = false;
            pad.gameObject.AddComponent<VirtualJoystick>().knob = knob;

            Button(foot, "ZIPLA", GameAction.Jump, br, new Vector2(-190, 190), 220);
            Button(foot, "KOŞ", GameAction.RunToggle, br, new Vector2(-430, 150), 180);

            Button(drive, "SOL", GameAction.Left, bl, new Vector2(170, 210), 220);
            Button(drive, "SAĞ", GameAction.Right, bl, new Vector2(420, 210), 220);
            Button(drive, "GAZ", GameAction.Gas, br, new Vector2(-170, 240), 240);
            Button(drive, "FREN\nGERİ", GameAction.Brake, br, new Vector2(-430, 170), 210);
            Button(drive, "EL\nFRENİ", GameAction.Handbrake, br, new Vector2(-170, 500), 170);
            Button(drive, "İN", GameAction.Interact, br, new Vector2(-430, 460), 160);

            // BİN butonu yaya grubunun dışında: görünürlüğünü etkileşim sistemi yönetir
            hud.interactButton = Button(safe, "BİN", GameAction.Interact, br, new Vector2(-270, 440), 230);

            Button(safe, "L", GameAction.DayNight, tr, new Vector2(-190, -70), 100);
            Button(safe, "R", GameAction.Rain, tr, new Vector2(-70, -70), 100);

            hud.speedText = Label("Hiz", safe, new Vector2(0, 1), new Vector2(170, -110), new Vector2(300, 170), 90);
            hud.messageText = Label("Mesaj", safe, new Vector2(0.5f, 1), new Vector2(0, -180), new Vector2(900, 100), 48);

            drive.gameObject.SetActive(false);
            hud.speedText.gameObject.SetActive(false);
            hud.interactButton.SetActive(false);
        }

        static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 pos, Vector2 size)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = min;
            r.anchorMax = max;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            return r;
        }

        static Text Label(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize)
        {
            var r = Rect(name, parent, anchor, anchor, pos, size);
            var t = r.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = fontSize;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = Color.white;
            t.raycastTarget = false;
            t.supportRichText = true;
            var shadow = r.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(2, -2);
            return t;
        }

        static GameObject Button(Transform parent, string label, GameAction action, Vector2 anchor,
                                 Vector2 pos, float size)
        {
            var r = Rect("Btn_" + action, parent, anchor, anchor, pos, new Vector2(size, size));
            var image = r.gameObject.AddComponent<Image>();
            image.sprite = circle;
            var button = r.gameObject.AddComponent<HoldButton>();
            button.action = action;
            button.background = image;
            image.color = button.idle;
            var text = Label("Yazi", r, Vector2.one * 0.5f, Vector2.zero, new Vector2(size, size),
                             Mathf.RoundToInt(size * 0.2f));
            text.text = label;
            return r.gameObject;
        }

        static void EnsureEventSystem()
        {
            var es = Object.FindAnyObjectByType<EventSystem>();
            if (es == null) es = new GameObject("EventSystem").AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            var old = es.GetComponent<StandaloneInputModule>();
            if (old != null) Object.DestroyImmediate(old);
            if (es.GetComponent<InputSystemUIInputModule>() == null)
                es.gameObject.AddComponent<InputSystemUIInputModule>();
#else
            if (es.GetComponent<StandaloneInputModule>() == null) es.gameObject.AddComponent<StandaloneInputModule>();
#endif
        }

        static Sprite CircleSprite()
        {
            string path = Base + "/Textures/T_UI_Daire.png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) return sprite;
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float c = (size - 1) / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    px[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(c - d));
                }
            tex.SetPixels(px);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
