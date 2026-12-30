using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Istanbul1.EditorTools
{
    public static class IstanbulPhase3Setup
    {
        const string Base = "Assets/_Project";
        const string Prefix = "P3_";

        [MenuItem("Tools/Istanbul/Aşama 3: Silah, Düşman ve Trafik Kur")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("Önce Play modundan çıkın."); return; }
            var phase2 = GameObject.Find("_Phase2");
            var playerT = phase2 != null ? phase2.transform.Find("Player") : null;
            var hud = Object.FindAnyObjectByType<MobileHUDManager>(FindObjectsInactive.Include);
            var follow = Object.FindAnyObjectByType<ThirdPersonCamera>();
            if (playerT == null || hud == null || follow == null)
            {
                EditorUtility.DisplayDialog("Aşama 2 eksik",
                    "Önce 'Aşama 2: Karakter ve Araçları Kur' komutunu çalıştırın.", "Tamam");
                return;
            }
            Directory.CreateDirectory(Base + "/Materials");
            Directory.CreateDirectory(Base + "/Textures");
            AssetDatabase.Refresh();
            AddLayer("NPC");

            // Eski kurulumu temizle
            var old = GameObject.Find("_Phase3");
            if (old != null) Object.DestroyImmediate(old);
            RemovePrefixed(playerT);
            RemovePrefixed(hud.transform);

            var root = new GameObject("_Phase3").transform;
            Physics.SyncTransforms();
            follow.obstacles &= ~LayerMask.GetMask("NPC", "Vehicle", "Player");
            EditorUtility.SetDirty(follow);

            var weapon = SetupPlayer(playerT.gameObject, follow);
            SpawnEnemies(root);
            SpawnTraffic(root);
            var wanted = BuildPolice(root);
            BuildHud(hud, weapon, wanted);

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Aşama 3 kuruldu. Play'e basın.");
        }

        // ------------------------------------------------------------ Oyuncu

        static WeaponSystem SetupPlayer(GameObject player, ThirdPersonCamera follow)
        {
            var model = player.transform.Find("Model");
            if (model == null)
            {
                model = Empty("Model", player.transform, Vector3.zero).transform;
                foreach (var name in new[] { "Gövde", "Yüz_Yönü" })
                {
                    var part = player.transform.Find(name);
                    if (part != null) part.SetParent(model, false);
                }
            }
            var health = Get<HealthComponent>(player);
            health.maxHealth = 100f;
            health.regenPerSecond = 8f;
            health.regenDelay = 6f;
            health.respawn = true;

            var gun = BuildGun(model, out Transform muzzle, out ShotEffect fx);
            var weapon = Get<WeaponSystem>(player);
            weapon.followCamera = follow;
            weapon.model = model;
            weapon.pistol = gun;
            weapon.muzzle = muzzle;
            weapon.effect = fx;
            gun.SetActive(false);
            EditorUtility.SetDirty(weapon);
            EditorUtility.SetDirty(health);
            return weapon;
        }

        static GameObject BuildGun(Transform model, out Transform muzzle, out ShotEffect effect)
        {
            var skin = Lit("M_Oyuncu_Yuz", new Color(0.65f, 0.45f, 0.32f), 0f, 0.3f);
            var steel = Lit("M_Silah", new Color(0.06f, 0.06f, 0.07f), 0.8f, 0.55f);
            Part(PrimitiveType.Cube, Prefix + "Kol", model, new Vector3(0.33f, 1.28f, 0.2f),
                 new Vector3(0.11f, 0.11f, 0.45f), skin);

            var gun = Empty(Prefix + "Tabanca", model, new Vector3(0.33f, 1.32f, 0.5f));
            Part(PrimitiveType.Cube, "Kızak", gun.transform, Vector3.zero, new Vector3(0.07f, 0.09f, 0.28f), steel);
            Part(PrimitiveType.Cube, "Kabza", gun.transform, new Vector3(0, -0.1f, -0.08f),
                 new Vector3(0.06f, 0.15f, 0.08f), steel);
            muzzle = Empty("Namlu", gun.transform, new Vector3(0, 0.01f, 0.17f)).transform;

            var flashMat = Unlit("M_Namlu_Atesi", new Color(1f, 0.75f, 0.25f));
            var flash = Part(PrimitiveType.Sphere, "Alev", muzzle, Vector3.zero, new Vector3(0.12f, 0.12f, 0.2f), flashMat);
            var light = flash.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.7f, 0.3f);
            light.range = 6f;
            light.intensity = 6f;
            light.shadows = LightShadows.None;

            var line = muzzle.gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.startWidth = 0.025f;
            line.endWidth = 0.008f;
            line.sharedMaterial = flashMat;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            effect = gun.AddComponent<ShotEffect>();
            effect.tracer = line;
            effect.flashLight = light;
            effect.flashMesh = flash.gameObject;
            line.enabled = false;
            flash.gameObject.SetActive(false);
            return gun;
        }

        // ------------------------------------------------------------ Düşmanlar

        static void SpawnEnemies(Transform root)
        {
            var group = Empty("Dusmanlar", root, Vector3.zero).transform;
            int count = 0;

            // Karaköy otoparkı koridorları (oyuncu başlangıcından uzakta)
            var routes = new[]
            {
                new[] { new Vector3(32, 0, -37), new Vector3(48, 0, -37) },
                new[] { new Vector3(28, 0, -23), new Vector3(40, 0, -23) },
                new[] { new Vector3(-75, 0, -37), new Vector3(-60, 0, -37) }
            };
            foreach (var r in routes)
            {
                for (int i = 0; i < r.Length; i++)
                    if (Physics.Raycast(r[i] + Vector3.up * 4f, Vector3.down, out var h, 10f)) r[i] = h.point;
                BuildEnemy(group, ++count, r);
                Physics.SyncTransforms();
            }

            // Beyoğlu: binaların arasındaki gerçek sokak noktalarını ara
            var found = new List<Vector3>();
            for (float z = 55f; z <= 130f && found.Count < 2; z += 7f)
                for (float x = -60f; x <= 50f && found.Count < 2; x += 0.75f)
                {
                    if (!StreetPoint(x, z, out var a) || !StreetPoint(x, z + 8f, out var b)) continue;
                    if (Physics.CheckCapsule(a + Vector3.up * 0.9f, b + Vector3.up * 0.9f, 0.4f)) continue;
                    if (found.Count > 0 && Vector3.Distance(found[0], a) < 30f) continue;
                    found.Add(a);
                    BuildEnemy(group, ++count, new[] { a, b });
                    Physics.SyncTransforms();
                }
            if (count < 4) Debug.LogWarning("Beyoğlu'nda yeterli boş sokak bulunamadı; düşman sayısı: " + count);
        }

        static bool StreetPoint(float x, float z, out Vector3 point)
        {
            point = default;
            if (!Physics.Raycast(new Vector3(x, 60f, z), Vector3.down, out var hit, 80f)) return false;
            if (hit.collider.name != "Yamaç_Asfalt") return false;
            point = hit.point + Vector3.up * 0.05f;
            return !Physics.CheckCapsule(point + Vector3.up * 0.55f, point + Vector3.up * 1.6f, 0.45f);
        }

        internal static GameObject BuildEnemy(Transform group, int index, Vector3[] route)
        {
            var go = Empty("Dusman_" + index, group, Vector3.zero);
            go.layer = LayerMask.NameToLayer("NPC");
            go.transform.position = route[0] + Vector3.up * 0.05f;
            var forward = route[1] - route[0];
            forward.y = 0;
            go.transform.rotation = Quaternion.LookRotation(forward);

            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0, 0.9f, 0);
            cc.stepOffset = 0.35f;
            go.AddComponent<HealthComponent>().maxHealth = 100f;

            var model = Empty("Model", go.transform, Vector3.zero).transform;
            var coat = Lit("M_Dusman", new Color(0.35f, 0.05f, 0.04f), 0f, 0.25f);
            var face = Lit("M_Oyuncu_Yuz", new Color(0.65f, 0.45f, 0.32f), 0f, 0.3f);
            Part(PrimitiveType.Capsule, "Gövde", model, new Vector3(0, 0.9f, 0), new Vector3(0.62f, 0.9f, 0.62f), coat);
            Part(PrimitiveType.Cube, "Yüz", model, new Vector3(0, 1.5f, 0.28f), new Vector3(0.3f, 0.2f, 0.12f), face);
            BuildGun(model, out Transform muzzle, out ShotEffect fx);

            var ai = go.AddComponent<EnemyAI>();
            ai.waypoints = route;
            ai.model = model;
            ai.muzzle = muzzle;
            ai.effect = fx;
            return go;
        }

        // ------------------------------------------------------------ Trafik ve polis

        static GameObject BuildVehicle(Transform parent, string name, Material paint, out Renderer body)
        {
            var go = Empty(name, parent, Vector3.zero);
            go.layer = LayerMask.NameToLayer("Vehicle");
            var t = go.transform;
            var glass = Lit("M_Sedan_Cam", new Color(0.03f, 0.05f, 0.07f), 0.3f, 0.92f);
            var tire = Lit("M_Lastik", new Color(0.02f, 0.02f, 0.02f), 0f, 0.2f);
            body = Part(PrimitiveType.Cube, "Gövde", t, new Vector3(0, 0.74f, 0), new Vector3(1.8f, 0.6f, 4.4f), paint);
            Part(PrimitiveType.Cube, "Camlar", t, new Vector3(0, 1.24f, -0.3f), new Vector3(1.64f, 0.45f, 2.2f), glass);
            for (int i = 0; i < 4; i++)
            {
                var wheel = Part(PrimitiveType.Cylinder, "Teker", t,
                    new Vector3(i % 2 == 0 ? -0.85f : 0.85f, 0.34f, i < 2 ? 1.45f : -1.4f),
                    new Vector3(0.68f, 0.12f, 0.68f), tire);
                wheel.transform.localRotation = Quaternion.Euler(0, 0, 90);
            }
            return go;
        }

        static void SpawnTraffic(Transform root)
        {
            var spawnerGo = Empty("Trafik", root, Vector3.zero);
            var paints = new[]
            {
                Lit("M_Trafik_Mavi", new Color(0.04f, 0.12f, 0.35f), 0.4f, 0.8f),
                Lit("M_Trafik_Gri", new Color(0.3f, 0.31f, 0.33f), 0.6f, 0.75f),
                Lit("M_Sedan_Beyaz", new Color(0.8f, 0.81f, 0.83f), 0.35f, 0.85f),
                Lit("M_Taksi", new Color(0.95f, 0.66f, 0.02f), 0.35f, 0.8f)
            };
            var go = BuildVehicle(spawnerGo.transform, "Sivil_Sablon", paints[0], out Renderer body);
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0, 0.95f, 0);
            box.size = new Vector3(1.8f, 1.1f, 4.4f);
            go.AddComponent<HealthComponent>().maxHealth = 200f;
            var vehicle = go.AddComponent<TrafficVehicle>();
            vehicle.body = body;
            go.SetActive(false);

            var spawner = spawnerGo.AddComponent<TrafficSpawner>();
            spawner.template = vehicle;
            spawner.paints = paints;
            spawner.count = 6;
        }

        static WantedSystem BuildPolice(Transform root)
        {
            var group = Empty("Aranma_Sistemi", root, Vector3.zero);
            var wanted = group.AddComponent<WantedSystem>();
            var paint = Lit("M_Polis", new Color(0.82f, 0.84f, 0.86f), 0.35f, 0.85f);
            var stripe = Lit("M_Polis_Serit", new Color(0.02f, 0.08f, 0.45f), 0.3f, 0.7f);
            var off = Lit("M_Cakar_Kapali", new Color(0.12f, 0.12f, 0.14f), 0f, 0.7f);
            var red = Lit("M_Cakar_Kirmizi", Color.red, 0f, 0.7f, new Color(5f, 0.05f, 0.02f));
            var blue = Lit("M_Cakar_Mavi", Color.blue, 0f, 0.7f, new Color(0.05f, 0.3f, 6f));
            wanted.police = new PoliceCar[2];

            for (int i = 0; i < 2; i++)
            {
                var go = BuildVehicle(group.transform, "Polis_" + (i + 1), paint, out _);
                var t = go.transform;
                Part(PrimitiveType.Cube, "Şerit", t, new Vector3(0, 0.74f, 0), new Vector3(1.83f, 0.16f, 4.42f), stripe);
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = 1500f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
                var box = go.AddComponent<BoxCollider>();
                box.center = new Vector3(0, 1.05f, 0);
                box.size = new Vector3(1.8f, 0.9f, 4.4f);
                foreach (float z in new[] { -1.45f, 1.45f })   // küre "tekerler" bordürlerden rahat geçer
                {
                    var s = go.AddComponent<SphereCollider>();
                    s.center = new Vector3(0, 0.55f, z);
                    s.radius = 0.55f;
                }
                var car = go.AddComponent<PoliceCar>();
                car.wanted = wanted;
                car.redOn = red;
                car.blueOn = blue;
                car.lampOff = off;
                car.redLamp = Part(PrimitiveType.Cube, "Çakar_K", t, new Vector3(-0.35f, 1.55f, -0.3f),
                                   new Vector3(0.6f, 0.14f, 0.3f), off);
                car.blueLamp = Part(PrimitiveType.Cube, "Çakar_M", t, new Vector3(0.35f, 1.55f, -0.3f),
                                    new Vector3(0.6f, 0.14f, 0.3f), off);
                go.transform.position = new Vector3(-135f + i * 8f, 0.15f, 3.5f);
                go.SetActive(false);
                wanted.police[i] = car;
            }
            return wanted;
        }

        // ------------------------------------------------------------ Arayüz

        static void BuildHud(MobileHUDManager hud, WeaponSystem weapon, WantedSystem wanted)
        {
            var circle = SpriteAsset("T_UI_Daire", false);
            var star = SpriteAsset("T_UI_Yildiz", true);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var foot = hud.footGroup.transform;
            var safe = hud.interactButton.transform.parent;
            var combat = Get<CombatHUD>(hud.gameObject);
            Vector2 br = new Vector2(1, 0), tr = Vector2.one, mid = Vector2.one * 0.5f;

            // Hasar flaşı en arkada, dokunuşları engellemez
            var flashRect = Rect(Prefix + "Hasar", hud.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            flashRect.SetAsFirstSibling();
            combat.damageFlash = Img(flashRect, null, Color.clear);

            Button(foot, "SİLAH\nÇEK/GİZLE", GameAction.Holster, br, new Vector2(-420, 600), 160, circle, font);
            combat.armedButtons = new[]
            {
                Button(foot, "ATEŞ\nET", GameAction.Fire, br, new Vector2(-200, 440), 240, circle, font),
                Button(foot, "NİŞAN\n(ADS)", GameAction.Aim, br, new Vector2(-470, 385), 170, circle, font),
                Button(foot, "ŞARJÖR", GameAction.Reload, br, new Vector2(-180, 670), 150, circle, font)
            };
            foreach (var b in combat.armedButtons) b.SetActive(false);

            // BİN butonu ateş butonuyla çakışmasın: alt orta
            var interact = (RectTransform)hud.interactButton.transform;
            interact.anchorMin = interact.anchorMax = new Vector2(0.5f, 0f);
            interact.anchoredPosition = new Vector2(130, 180);

            var rain = safe.Find("Btn_Rain");
            if (rain != null) rain.GetComponentInChildren<Text>().text = "YAĞ";

            var bar = Rect(Prefix + "Can_Bari", safe, tr, tr, new Vector2(-200, -150), new Vector2(320, 26));
            Img(bar, null, new Color(0, 0, 0, 0.55f));
            var fill = Rect("Dolgu", bar, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Img(fill, null, new Color(0.85f, 0.16f, 0.14f, 0.95f));
            combat.healthFill = fill;

            combat.ammoText = Label(Prefix + "Mermi", safe, tr, new Vector2(-200, -205), new Vector2(320, 60), 44, font);
            combat.ammoText.text = "12 / 60";
            combat.ammoText.gameObject.SetActive(false);

            combat.stars = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var r = Rect(Prefix + "Yildiz_" + i, safe, tr, tr, new Vector2(-210 + i * 70, -275), new Vector2(62, 62));
                combat.stars[i] = Img(r, star, new Color(1, 1, 1, 0.18f));
            }

            var cross = Rect(Prefix + "Nisangah", hud.transform, mid, mid, Vector2.zero, Vector2.zero);
            foreach (var d in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
                Img(Rect("Çizgi", cross, mid, mid, d * 18f,
                         d.x == 0 ? new Vector2(4, 16) : new Vector2(16, 4)), null, Color.white);
            Img(Rect("Nokta", cross, mid, mid, Vector2.zero, new Vector2(5, 5)), circle, Color.white);
            cross.gameObject.SetActive(false);
            combat.crosshair = cross.gameObject;

            combat.weapon = weapon;
            combat.wanted = wanted;
            EditorUtility.SetDirty(combat);
        }

        static Image Img(RectTransform r, Sprite sprite, Color color)
        {
            var image = r.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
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

        static Text Label(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, Font font)
        {
            var r = Rect(name, parent, anchor, anchor, pos, size);
            var t = r.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = fontSize;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = Color.white;
            t.raycastTarget = false;
            return t;
        }

        static GameObject Button(Transform parent, string label, GameAction action, Vector2 anchor, Vector2 pos,
                                 float size, Sprite sprite, Font font)
        {
            var r = Rect(Prefix + "Btn_" + action, parent, anchor, anchor, pos, new Vector2(size, size));
            var image = r.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            var button = r.gameObject.AddComponent<HoldButton>();
            button.action = action;
            button.background = image;
            image.color = button.idle;
            var text = Label("Yazi", r, Vector2.one * 0.5f, Vector2.zero, new Vector2(size, size),
                             Mathf.RoundToInt(size * 0.16f), font);
            text.text = label;
            return r.gameObject;
        }

        static Sprite SpriteAsset(string name, bool isStar)
        {
            string path = Base + "/Textures/" + name + ".png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) return sprite;
            const int size = 128;
            float c = (size - 1) / 2f;
            var poly = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                poly[i] = new Vector2(c, c) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i % 2 == 0 ? c : c * 0.42f);
            }
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float alpha = isStar ? (Inside(poly, new Vector2(x, y)) ? 1f : 0f)
                                         : Mathf.Clamp01(c - Vector2.Distance(new Vector2(x, y), new Vector2(c, c)));
                    px[y * size + x] = new Color(1, 1, 1, alpha);
                }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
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

        static bool Inside(Vector2[] poly, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                    p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            return inside;
        }

        // ------------------------------------------------------------ Genel yardımcılar

        static void RemovePrefixed(Transform root)
        {
            var list = root.GetComponentsInChildren<Transform>(true);
            for (int i = list.Length - 1; i >= 0; i--)
                if (list[i] != null && list[i].name.StartsWith(Prefix, System.StringComparison.Ordinal))
                    Object.DestroyImmediate(list[i].gameObject);
        }

        static T Get<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        static GameObject Empty(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.layer = parent.gameObject.layer;
            return go;
        }

        static Renderer Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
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
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }

        static Material Lit(string name, Color color, float metallic, float smooth, Color? glow = null)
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

        static Material Unlit(string name, Color color)
        {
            string path = Base + "/Materials/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.SetColor("_BaseColor", color * 2f);
            AssetDatabase.CreateAsset(m, path);
            return m;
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
    }
}
