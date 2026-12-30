using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Istanbul1.EditorTools
{
    public static class IstanbulPhase4Setup
    {
        const string Base = "Assets/_Project";
        const string Prefix = "P4_";

        // Otel haritanın doğu ucunda (Beyoğlu yamacının yanındaki düzlük); araba 200 m aşağıda
        static readonly Vector3 Room = new Vector3(137f, 0.06f, 232f);
        static readonly Vector3 BlackCarPos = new Vector3(137f, 0f, 28.5f);

        static Font font;
        static Sprite circle;

        [MenuItem("Tools/Istanbul/Aşama 4: Hikaye, Telefon ve Görevleri Kur")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("Önce Play modundan çıkın."); return; }
            var phase2 = GameObject.Find("_Phase2");
            var phase3 = GameObject.Find("_Phase3");
            var playerT = phase2 != null ? phase2.transform.Find("Player") : null;
            var hud = Object.FindAnyObjectByType<MobileHUDManager>(FindObjectsInactive.Include);
            var follow = Object.FindAnyObjectByType<ThirdPersonCamera>();
            var weapon = playerT != null ? playerT.GetComponent<WeaponSystem>() : null;
            if (phase3 == null || weapon == null || hud == null || follow == null)
            {
                EditorUtility.DisplayDialog("Aşama 3 eksik",
                    "Önce Aşama 2 ve Aşama 3 kurulum komutlarını çalıştırın.", "Tamam");
                return;
            }
            Directory.CreateDirectory(Base + "/Materials");
            AssetDatabase.Refresh();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            circle = AssetDatabase.LoadAssetAtPath<Sprite>(Base + "/Textures/T_UI_Daire.png");

            // Eski Aşama 4'ü temizle
            var old = GameObject.Find("_Phase4");
            if (old != null) Object.DestroyImmediate(old);
            var oldUi = hud.transform.Find(Prefix + "Arayuz");
            if (oldUi != null) Object.DestroyImmediate(oldUi.gameObject);

            var root = new GameObject("_Phase4").transform;
            Physics.SyncTransforms();

            var mission = root.gameObject.AddComponent<MissionManager>();
            var prolog = root.gameObject.AddComponent<HotelPrologSequence>();
            var tutorial = root.gameObject.AddComponent<TutorialMissions>();

            BuildHotel(root, prolog);
            BuildAlley(root);
            var drive = BuildBlackSedan(root);
            BuildMissions(root, tutorial, follow);
            BuildBeacon(root, mission);
            BuildUi(hud, mission);

            var player = playerT.GetComponent<MobileThirdPersonController>();
            var day = Object.FindAnyObjectByType<DayNightLighting>();
            var traffic = phase3.transform.Find("Trafik");

            drive.player = player;
            drive.followCamera = follow;
            drive.dayNight = day;
            drive.missions = tutorial;
            drive.traffic = traffic != null ? traffic.gameObject : null;

            prolog.player = player;
            prolog.followCamera = follow;
            prolog.dayNight = day;
            prolog.drive = drive;
            prolog.missions = tutorial;

            tutorial.player = player;
            tutorial.weapon = weapon;
            tutorial.followCamera = follow;
            tutorial.wanted = phase3.GetComponentInChildren<WantedSystem>(true);
            var enemies = phase3.transform.Find("Dusmanlar");
            tutorial.freeRoamEnemies = enemies != null ? enemies.gameObject : null;
            var holster = hud.footGroup.transform.Find("P3_Btn_Holster");
            tutorial.holsterButton = holster != null ? holster.gameObject : null;

            foreach (var c in root.GetComponentsInChildren<MonoBehaviour>(true)) EditorUtility.SetDirty(c);
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Aşama 4 kuruldu. Play'e basın.");
        }

        // ------------------------------------------------------------ Otel odası

        static void BuildHotel(Transform root, HotelPrologSequence prolog)
        {
            var room = Empty("Otel_Odasi", root, Room);
            var wall = Mat("M_Otel_Duvar", new Color(0.23f, 0.18f, 0.15f));
            var wood = Mat("M_Otel_Ahsap", new Color(0.16f, 0.08f, 0.04f));
            var sheet = Mat("M_Otel_Carsaf", new Color(0.45f, 0.43f, 0.4f));
            var metal = Mat("M_Otel_Metal", new Color(0.6f, 0.5f, 0.2f), 0.8f);

            Block("Zemin", room, new Vector3(0, -0.05f, 0), new Vector3(7.2f, 0.1f, 7.2f), wood);
            Block("Tavan", room, new Vector3(0, 3.3f, 0), new Vector3(7.2f, 0.2f, 7.2f), wall);
            Block("Duvar_K", room, new Vector3(0, 1.6f, 3.5f), new Vector3(7.2f, 3.2f, 0.2f), wall);
            Block("Duvar_D", room, new Vector3(3.5f, 1.6f, 0), new Vector3(0.2f, 3.2f, 7f), wall);
            // Güney duvarı: 1.4 m kapı boşluğu
            Block("Duvar_G1", room, new Vector3(-2.1f, 1.6f, -3.5f), new Vector3(2.8f, 3.2f, 0.2f), wall);
            Block("Duvar_G2", room, new Vector3(2.1f, 1.6f, -3.5f), new Vector3(2.8f, 3.2f, 0.2f), wall);
            Block("Duvar_G3", room, new Vector3(0, 2.85f, -3.5f), new Vector3(1.4f, 0.7f, 0.2f), wall);
            // Batı duvarı: pencere boşluğu z -0.2..2.2, y 1.1..2.5
            Block("Duvar_B1", room, new Vector3(-3.5f, 1.6f, -1.85f), new Vector3(0.2f, 3.2f, 3.3f), wall);
            Block("Duvar_B2", room, new Vector3(-3.5f, 1.6f, 2.85f), new Vector3(0.2f, 3.2f, 1.3f), wall);
            Block("Duvar_B3", room, new Vector3(-3.5f, 0.55f, 1f), new Vector3(0.2f, 1.1f, 2.4f), wall);
            Block("Duvar_B4", room, new Vector3(-3.5f, 2.85f, 1f), new Vector3(0.2f, 0.7f, 2.4f), wall);
            Visual("Cerceve_Dikey", room, new Vector3(-3.5f, 1.8f, 1f), new Vector3(0.08f, 1.4f, 0.07f), wood);
            Visual("Cerceve_Yatay", room, new Vector3(-3.5f, 1.8f, 1f), new Vector3(0.08f, 0.07f, 2.4f), wood);
            var glass = Empty("Cam_Engeli", room, new Vector3(-3.5f, 1.8f, 1f));
            glass.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.1f, 1.4f, 2.4f);

            var hinge = Empty("Kapi_Menteşe", room, new Vector3(-0.7f, 0, -3.5f));
            Block("Kapi", hinge, new Vector3(0.7f, 1.25f, 0), new Vector3(1.38f, 2.48f, 0.1f), wood);
            Visual("Kol", hinge, new Vector3(1.2f, 1.1f, 0.09f), new Vector3(0.12f, 0.05f, 0.08f), metal);
            prolog.doorPivot = hinge;

            Block("Yatak", room, new Vector3(2.2f, 0.3f, 1.8f), new Vector3(1.8f, 0.6f, 2.6f), wood);
            Visual("Carsaf", room, new Vector3(2.2f, 0.65f, 1.65f), new Vector3(1.75f, 0.12f, 2.1f), sheet);
            Visual("Yastik", room, new Vector3(2.2f, 0.75f, 2.85f), new Vector3(1.1f, 0.18f, 0.4f), sheet);
            Block("Masa", room, new Vector3(-2.85f, 0.74f, 0.8f), new Vector3(0.9f, 0.08f, 1.9f), wood);
            foreach (float z in new[] { -0.05f, 1.65f })
                Visual("Masa_Ayagi", room, new Vector3(-2.85f, 0.35f, z), new Vector3(0.8f, 0.7f, 0.08f), wood);

            var screen = Mat("M_Telefon_Ekran", new Color(0.1f, 0.4f, 0.2f), 0f, new Color(0.2f, 1.6f, 0.5f));
            var black = Mat("M_Telefon_Govde", new Color(0.02f, 0.02f, 0.025f), 0.3f);
            var card = Mat("M_Kimlik", new Color(0.6f, 0.7f, 0.8f), 0f, new Color(0.15f, 0.2f, 0.3f));
            var gold = Mat("M_Anahtar", new Color(0.9f, 0.7f, 0.2f), 0.9f, new Color(0.35f, 0.25f, 0.05f));

            var phone = Item("Tuslu_Telefon", room, new Vector3(-2.7f, 0.81f, 0.15f), "Eski bir tuşlu telefon. Benim değil.");
            Visual("Govde", phone.transform, Vector3.zero, new Vector3(0.11f, 0.04f, 0.24f), black);
            Visual("Ekran", phone.transform, new Vector3(0, 0.022f, 0.05f), new Vector3(0.08f, 0.01f, 0.09f), screen);
            var key = Item("Araba_Anahtari", room, new Vector3(-2.7f, 0.8f, 0.8f), "Bir araba anahtarı... Hangi arabanın?");
            Visual("Bas", key.transform, Vector3.zero, new Vector3(0.09f, 0.03f, 0.09f), black);
            Visual("Dil", key.transform, new Vector3(0, 0, 0.11f), new Vector3(0.025f, 0.012f, 0.14f), gold);
            var id = Item("Sahte_Kimlik", room, new Vector3(-2.7f, 0.79f, 1.45f), "Fotoğraf benim. İsim benim değil.");
            Visual("Kart", id.transform, Vector3.zero, new Vector3(0.17f, 0.01f, 0.26f), card);
            Visual("Foto", id.transform, new Vector3(0, 0.008f, 0.06f), new Vector3(0.09f, 0.005f, 0.09f), black);
            prolog.items = new[] { phone, key, id };

            Lamp("Masa_Lambasi", room, new Vector3(-2.6f, 1.8f, 0.8f), new Color(1f, 0.68f, 0.38f), 5f, 2.2f);
            Lamp("Pencere_Isigi", room, new Vector3(-3f, 2.2f, 1f), new Color(0.35f, 0.5f, 0.9f), 6f, 1.4f);

            // Pencere manzarası: uzak bina silüetleri ve yanan pencereler
            var tower = Mat("M_Siluet", new Color(0.025f, 0.03f, 0.05f));
            var lit = Mat("M_Siluet_Pencere", new Color(0.9f, 0.7f, 0.35f), 0f, new Color(2f, 1.3f, 0.6f));
            var city = Empty("Manzara", room, Vector3.zero);
            for (int i = 0; i < 6; i++)
            {
                float z = -8f + i * 3.8f, x = -8f - (i % 3) * 1.2f, h = 4f + (i * 7 % 5) * 1.4f;
                Visual("Bina", city, new Vector3(x, h / 2f, z), new Vector3(2.6f, h, 2.8f), tower);
                for (int w = 0; w < 5; w++)
                    Visual("Pencere", city, new Vector3(x + 1.32f, 0.8f + (w * 3 % 5) * h / 6f, z - 0.8f + (w % 3) * 0.8f),
                           new Vector3(0.05f, 0.35f, 0.3f), lit);
            }

            prolog.windowRain = WindowRain(room);
            var wake = Empty("Uyanis_Noktasi", room, new Vector3(0.5f, 0.02f, 1.2f));
            wake.rotation = Quaternion.Euler(0, -90f, 0);
            prolog.wakePoint = wake;
            var side = Empty("Araba_Yani", room, Vector3.zero);
            side.position = BlackCarPos + new Vector3(0, 0.1f, 6f);
            side.rotation = Quaternion.Euler(0, 180f, 0);
            prolog.carSidePoint = side;
        }

        static GameObject WindowRain(Transform room)
        {
            var go = new GameObject("Pencere_Yagmuru", typeof(ParticleSystem));
            go.transform.SetParent(room, false);
            go.transform.localPosition = new Vector3(-4.6f, 4f, 1f);
            var ps = go.GetComponent<ParticleSystem>();
            var main = ps.main;
            main.startSpeed = 0f;
            main.startLifetime = 0.55f;
            main.startSize = 0.02f;
            main.startColor = new Color(0.65f, 0.72f, 0.85f, 0.5f);
            main.maxParticles = 300;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 350f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1.6f, 0.2f, 4f);
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(0f);
            velocity.y = new ParticleSystem.MinMaxCurve(-9f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.04f;
            r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Base + "/Materials/M_Yagmur.mat");
            go.SetActive(false);
            return go;
        }

        static void BuildAlley(Transform root)
        {
            var alley = Empty("Ara_Sokak", root, Vector3.zero);
            var bin = Mat("M_Cop_Konteyner", new Color(0.05f, 0.18f, 0.1f), 0.4f);
            for (int i = 0; i < 5; i++)
            {
                float z = 205f - i * 36f;
                Block("Konteyner", alley, new Vector3(i % 2 == 0 ? 131f : 145f, 0.65f, z), new Vector3(1.4f, 1.3f, 2.4f), bin);
                Lamp("Sokak_Isigi", alley, new Vector3(137f, 4.5f, z - 12f), new Color(1f, 0.7f, 0.4f), 16f, 3f);
            }
        }

        // ------------------------------------------------------------ Sinematik sedan

        static IntroDriveCutscene BuildBlackSedan(Transform root)
        {
            var car = Empty("Sinematik_Sedan", root, BlackCarPos);
            car.rotation = Quaternion.Euler(0, 180f, 0);
            var drive = car.gameObject.AddComponent<IntroDriveCutscene>();
            var box = car.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0, 0.95f, 0);
            box.size = new Vector3(1.85f, 1.2f, 4.5f);
            drive.bodyCollider = box;

            var paint = Mat("M_Hikaye_Sedan", new Color(0.012f, 0.012f, 0.015f), 0.55f);
            var glass = Mat("M_Hikaye_Cam", new Color(0.02f, 0.04f, 0.06f), 0.3f);
            var trim = Mat("M_Hikaye_Ic", new Color(0.035f, 0.03f, 0.028f));
            var shadow = Unlit("M_Siluet_Surucu", new Color(0.004f, 0.004f, 0.005f));
            var mirrorBg = Unlit("M_Ayna", new Color(0.09f, 0.11f, 0.14f));
            var eye = Unlit("M_Ayna_Goz", new Color(0.35f, 0.33f, 0.3f));

            var outside = Empty("Dis", car, Vector3.zero);
            Visual("Govde", outside, new Vector3(0, 0.72f, 0), new Vector3(1.8f, 0.55f, 4.5f), paint);
            Visual("Camlar", outside, new Vector3(0, 1.2f, -0.3f), new Vector3(1.62f, 0.42f, 2.25f), glass);
            Visual("Tavan", outside, new Vector3(0, 1.45f, -0.35f), new Vector3(1.55f, 0.09f, 1.65f), paint);
            for (int i = 0; i < 4; i++)
            {
                var wheel = Part(PrimitiveType.Cylinder, "Teker", outside,
                    new Vector3(i % 2 == 0 ? -0.85f : 0.85f, 0.34f, i < 2 ? 1.45f : -1.4f),
                    new Vector3(0.68f, 0.12f, 0.68f), trim, false);
                wheel.localRotation = Quaternion.Euler(0, 0, 90);
            }
            drive.exterior = outside.gameObject;

            // İç mekan: ön cam açık bırakılır, yol görünür
            var inside = Empty("Ic", car, Vector3.zero);
            Visual("Taban", inside, new Vector3(0, 0.45f, -0.2f), new Vector3(1.75f, 0.08f, 2.8f), trim);
            Visual("Torpido", inside, new Vector3(0, 0.87f, 1.05f), new Vector3(1.75f, 0.22f, 0.45f), trim);
            Visual("Kaput", inside, new Vector3(0, 0.88f, 1.8f), new Vector3(1.75f, 0.1f, 1.1f), paint);
            Visual("Tavan", inside, new Vector3(0, 1.62f, -0.35f), new Vector3(1.75f, 0.08f, 2f), trim);
            foreach (float x in new[] { -0.86f, 0.86f })
            {
                Visual("Kapi_Ic", inside, new Vector3(x, 0.78f, -0.2f), new Vector3(0.08f, 0.62f, 2.8f), trim);
                var pillar = Part(PrimitiveType.Cube, "A_Diregi", inside, new Vector3(x, 1.32f, 0.87f),
                                  new Vector3(0.09f, 0.72f, 0.1f), trim, false);
                pillar.localRotation = Quaternion.Euler(-35f, 0, 0);
                Visual("B_Diregi", inside, new Vector3(x, 1.33f, -0.3f), new Vector3(0.09f, 0.55f, 0.14f), trim);
            }
            Visual("Koltuk_Surucu", inside, new Vector3(-0.42f, 0.78f, 0f), new Vector3(0.55f, 0.62f, 0.16f), trim);
            Visual("Koltuk_Yolcu", inside, new Vector3(0.48f, 0.76f, 0f), new Vector3(0.55f, 0.58f, 0.16f), trim);
            Part(PrimitiveType.Capsule, "Sofor_Govde", inside, new Vector3(-0.42f, 0.92f, 0.18f),
                 new Vector3(0.42f, 0.32f, 0.28f), shadow, false);
            Part(PrimitiveType.Sphere, "Sofor_Bas", inside, new Vector3(-0.42f, 1.29f, 0.17f),
                 new Vector3(0.23f, 0.27f, 0.23f), shadow, false);

            // Dikiz aynası: yansıma sahtedir (render texture yok, mobilde bedava)
            var mirror = Empty("Dikiz_Aynasi", inside, new Vector3(0.02f, 1.37f, 0.72f));
            mirror.localRotation = Quaternion.LookRotation(new Vector3(0, 1.3f, -0.6f) - new Vector3(0.02f, 1.37f, 0.72f));
            // Yerel +Z kameraya bakar
            Visual("Cerceve", mirror, new Vector3(0, 0, -0.015f), new Vector3(0.45f, 0.18f, 0.025f), trim);
            Visual("Cam", mirror, Vector3.zero, new Vector3(0.42f, 0.15f, 0.005f), mirrorBg);
            Visual("Sap", mirror, new Vector3(0, 0.14f, -0.02f), new Vector3(0.03f, 0.12f, 0.03f), trim);
            Part(PrimitiveType.Sphere, "Yansima_Bas", mirror, new Vector3(0, -0.005f, 0.004f),
                 new Vector3(0.17f, 0.17f, 0.006f), shadow, false);
            Visual("Yansima_Omuz", mirror, new Vector3(0, -0.062f, 0.006f), new Vector3(0.3f, 0.026f, 0.003f), shadow);
            foreach (float x in new[] { -0.03f, 0.03f })
                Part(PrimitiveType.Sphere, "Goz", mirror, new Vector3(x, 0.008f, 0.009f),
                     new Vector3(0.022f, 0.008f, 0.004f), eye, false);
            drive.mirror = mirror;
            drive.interior = inside.gameObject;
            drive.seatCamera = Empty("Arka_Koltuk_Kamerasi", car, new Vector3(0.1f, 1.3f, -0.65f));

            drive.path = new[]
            {
                BlackCarPos, new Vector3(137f, 0f, 23f), new Vector3(134f, 0.05f, 17.5f),
                new Vector3(129f, 0.06f, 14.6f), new Vector3(46f, 0.06f, 14.6f)
            };
            var drop = Empty("Inis_Noktasi", root, OnGround(46f, 18f));
            drop.rotation = Quaternion.Euler(0, -90f, 0);
            drive.dropPoint = drop;
            return drive;
        }

        // ------------------------------------------------------------ Görev noktaları

        static void BuildMissions(Transform root, TutorialMissions tutorial, ThirdPersonCamera follow)
        {
            var group = Empty("Gorevler", root, Vector3.zero);
            var line = Mat("M_Gorev_Cizgi", new Color(0.85f, 0.7f, 0.1f));

            // Görev 1: park cebindeki beyaz sedan
            foreach (float x in new[] { 12f, 18f })
                Visual("Park_Cizgisi", group, new Vector3(x, 0.19f, 18f), new Vector3(0.12f, 0.02f, 3.6f), line);
            var white = AssetDatabase.LoadAssetAtPath<Material>(Base + "/Materials/M_Sedan_Beyaz.mat");
            var car = IstanbulPhase2Setup.BuildCar(group, "Sedan_Gorev", OnGround(15f, 18f), -90f, white, follow);
            tutorial.targetCar = car.GetComponent<VehicleInteraction>();
            tutorial.harbourPoint = Empty("Hedef_Karakoy_Otopark", group, OnGround(-52f, -37f));

            // Görev 2: paket ve güvenli alan
            var crate = Mat("M_Paket", new Color(0.35f, 0.2f, 0.07f));
            var package = Item("Paket", group, OnGround(-20f, -55f), "Ağır. İçine bakmasam daha iyi.");
            package.buttonLabel = "AL";
            package.radius = 2f;
            Visual("Kasa", package.transform, new Vector3(0, 0.3f, 0), new Vector3(0.8f, 0.6f, 0.6f), crate);
            Visual("Bant", package.transform, new Vector3(0, 0.3f, 0), new Vector3(0.14f, 0.62f, 0.62f), line);
            tutorial.package = package;
            tutorial.safePoint = Empty("Hedef_Guvenli_Alan", group, OnGround(137f, 60f));
            var pad = Mat("M_Guvenli_Alan", new Color(0.05f, 0.35f, 0.15f));
            Visual("Guvenli_Alan_Zemin", group, tutorial.safePoint.position, new Vector3(8f, 0.02f, 9f), pad);

            // Görev 3: siperler ve iki düşman
            var cover = Mat("M_Siper", new Color(0.25f, 0.25f, 0.27f));
            foreach (float x in new[] { 132f, 141f })
                Block("Siper", group, new Vector3(x, 0.65f, 78f), new Vector3(2.4f, 1.3f, 0.9f), cover);
            Physics.SyncTransforms();
            var templates = Empty("Dusman_Sablonlari", group, Vector3.zero);
            tutorial.enemyTemplates = new[]
            {
                IstanbulPhase3Setup.BuildEnemy(templates, 41, new[] { new Vector3(131f, 0, 96f), new Vector3(143f, 0, 96f) }),
                IstanbulPhase3Setup.BuildEnemy(templates, 42, new[] { new Vector3(145f, 0, 108f), new Vector3(131f, 0, 108f) })
            };
            foreach (var t in tutorial.enemyTemplates) t.SetActive(false);

            tutorial.mission1Start = Start("Baslangic_G1", group, OnGround(46f, 18f), -90f);
            tutorial.mission2Start = Start("Baslangic_G2", group, OnGround(-24f, -37f), 90f);
            tutorial.mission3Start = Start("Baslangic_G3", group, OnGround(137f, 60f), 0f);
        }

        static Transform Start(string name, Transform parent, Vector3 position, float yaw)
        {
            var t = Empty(name, parent, position);
            t.rotation = Quaternion.Euler(0, yaw, 0);
            return t;
        }

        static Vector3 OnGround(float x, float z) =>
            Physics.Raycast(new Vector3(x, 3f, z), Vector3.down, out var hit, 10f)
                ? hit.point + Vector3.up * 0.05f : new Vector3(x, 0.1f, z);

        static void BuildBeacon(Transform root, MissionManager mission)
        {
            var beam = Transparent("M_Hedef_Isigi", new Color(1f, 0.75f, 0.15f, 0.28f));
            var solid = Unlit("M_Hedef_Elmas", new Color(1f, 0.75f, 0.15f));
            var beacon = Empty("Hedef_Isigi", root, Vector3.zero);
            Part(PrimitiveType.Cylinder, "Sutun", beacon, new Vector3(0, 8f, 0), new Vector3(0.7f, 8f, 0.7f), beam, false);
            var gem = Empty("Elmas", beacon, new Vector3(0, 3f, 0));
            var cube = Part(PrimitiveType.Cube, "Kup", gem, Vector3.zero, Vector3.one * 0.5f, solid, false);
            cube.localRotation = Quaternion.Euler(45f, 0, 45f);
            beacon.gameObject.SetActive(false);
            mission.beacon = beacon;
            mission.gem = gem;
        }

        // ------------------------------------------------------------ Arayüz

        static void BuildUi(MobileHUDManager hud, MissionManager mission)
        {
            Vector2 zero = Vector2.zero, one = Vector2.one, mid = one * 0.5f;
            Vector2 top = new Vector2(0.5f, 1f), topLeft = new Vector2(0f, 1f), bottom = new Vector2(0.5f, 0f);

            var ui = Stretch(Prefix + "Arayuz", hud.transform);
            var safe = Stretch("GuvenliAlan", ui);
            safe.gameObject.AddComponent<SafeArea>();

            // Hedef oku
            var marker = Rect("Hedef_Isareti", safe, mid, Vector2.zero, new Vector2(10, 10));
            var diamond = Rect("Elmas", marker, mid, Vector2.zero, new Vector2(30, 30));
            diamond.localRotation = Quaternion.Euler(0, 0, 45);
            Img(diamond, null, new Color(1f, 0.75f, 0.15f));
            var tip = Rect("Yon", marker, mid, Vector2.zero, new Vector2(16, 16));
            Img(tip, circle, Color.white);
            mission.marker = marker;
            mission.markerTip = tip;
            mission.distanceText = Label("Mesafe", marker, mid, new Vector2(0, -44), new Vector2(180, 40), 28);

            // Görev paneli (hız göstergesinin altında)
            var panel = Rect("Gorev_Paneli", safe, topLeft, new Vector2(340, -270), new Vector2(620, 140));
            Img(panel, null, new Color(0, 0, 0, 0.55f));
            mission.objectivePanel = panel.gameObject;
            mission.titleText = Label("Baslik", panel, mid, new Vector2(0, 38), new Vector2(580, 40), 32);
            mission.titleText.color = new Color(1f, 0.78f, 0.34f);
            mission.titleText.alignment = TextAnchor.MiddleLeft;
            mission.descriptionText = Label("Hedef", panel, mid, new Vector2(0, -24), new Vector2(580, 76), 28);
            mission.descriptionText.fontStyle = FontStyle.Normal;
            mission.descriptionText.alignment = TextAnchor.UpperLeft;

            // Altyazı
            var subtitle = ui.gameObject.AddComponent<SubtitleUI>();
            var box = Rect("Altyazi", safe, bottom, new Vector2(0, 370), new Vector2(1150, 120));
            Img(box, null, new Color(0, 0, 0, 0.7f));
            subtitle.box = box.gameObject;
            subtitle.text = Label("Yazi", box, mid, Vector2.zero, new Vector2(1100, 110), 36);

            // Telefon butonu ve bildirim bandı
            var phone = ui.gameObject.AddComponent<PhoneUI>();
            var button = Rect("Telefon_Butonu", safe, one, new Vector2(-340, -70), new Vector2(150, 100));
            phone.buttonImage = Img(button, null, new Color(0.08f, 0.09f, 0.11f, 0.92f), true);
            phone.phoneButton = UiButton(button, phone.buttonImage);
            Label("Yazi", button, mid, Vector2.zero, new Vector2(150, 100), 28).text = "TELEFON";
            var dot = Rect("Okunmadi", button, one, new Vector2(-6, -6), new Vector2(30, 30));
            Img(dot, circle, new Color(0.95f, 0.2f, 0.15f));
            phone.unreadDot = dot.gameObject;

            var banner = Rect("Bildirim", safe, top, new Vector2(0, -75), new Vector2(720, 80));
            Img(banner, null, new Color(0.08f, 0.22f, 0.13f, 0.95f));
            phone.banner = banner.gameObject;
            phone.bannerText = Label("Yazi", banner, mid, Vector2.zero, new Vector2(700, 80), 30);

            BuildPhonePanel(safe, phone);

            var fade = Stretch("Karartma", ui);
            Img(fade, null, Color.black, true);
            fade.gameObject.AddComponent<CanvasGroup>().alpha = 0f;
            fade.GetComponent<CanvasGroup>().blocksRaycasts = false;
            fade.gameObject.AddComponent<ScreenFader>();
            // Altyazı karartmanın üstünde kalsın
            box.SetParent(ui, true);
            box.SetAsLastSibling();
        }

        static void BuildPhonePanel(Transform safe, PhoneUI phone)
        {
            Vector2 mid = Vector2.one * 0.5f, top = new Vector2(0.5f, 1f), bottom = new Vector2(0.5f, 0f);
            var body = Rect("Telefon_Paneli", safe, mid, new Vector2(330, 0), new Vector2(560, 960));
            Img(body, null, new Color(0.035f, 0.038f, 0.045f, 0.98f), true);
            phone.panel = body.gameObject;
            Label("Hoparlor", body, top, new Vector2(0, -28), new Vector2(300, 30), 24).text = "━━━━";
            var head = Label("Baslik", body, top, new Vector2(0, -75), new Vector2(500, 50), 34);
            head.text = "MESAJLAR";
            head.color = new Color(0.49f, 0.86f, 0.54f);

            var view = Rect("Ekran", body, mid, new Vector2(0, 55), new Vector2(500, 630));
            Img(view, null, new Color(0.07f, 0.1f, 0.09f, 1f), true);
            view.gameObject.AddComponent<RectMask2D>();
            var content = Rect("Icerik", view, top, Vector2.zero, new Vector2(500, 0));
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = Vector2.one;
            content.pivot = top;
            content.sizeDelta = Vector2.zero;
            Layout(content, 12, 12);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            phone.scroll = scroll;

            var bubble = Rect("Balon_Sablonu", content, mid, Vector2.zero, new Vector2(476, 100));
            Img(bubble, null, new Color(0.14f, 0.17f, 0.17f, 1f));
            Layout(bubble, 16, 0);
            var text = Label("Yazi", bubble, mid, Vector2.zero, new Vector2(440, 80), 30);
            text.fontStyle = FontStyle.Normal;
            text.alignment = TextAnchor.UpperLeft;
            bubble.gameObject.SetActive(false);
            phone.messageTemplate = bubble.gameObject;

            var close = Rect("Kapat", body, bottom, new Vector2(0, 180), new Vector2(500, 76));
            var closeImage = Img(close, null, new Color(0.3f, 0.09f, 0.08f, 1f), true);
            phone.closeButton = UiButton(close, closeImage);
            Label("Yazi", close, mid, Vector2.zero, new Vector2(500, 76), 32).text = "KAPAT";

            string[] keys = { "1", "2 abc", "3 def", "4 ghi", "5 jkl", "6 mno" };
            for (int i = 0; i < keys.Length; i++)
            {
                var key = Rect("Tus", body, bottom, new Vector2((i % 3 - 1) * 170, i < 3 ? 100 : 40), new Vector2(150, 48));
                Img(key, null, new Color(0.12f, 0.13f, 0.15f, 1f));
                Label("Yazi", key, mid, Vector2.zero, new Vector2(150, 48), 24).text = keys[i];
            }
        }

        static void Layout(RectTransform r, int padding, int spacing)
        {
            var layout = r.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.spacing = spacing;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
        }

        static Button UiButton(RectTransform r, Image image)
        {
            var button = r.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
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

        static Image Img(RectTransform r, Sprite sprite, Color color, bool raycast = false)
        {
            var image = r.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        static Text Label(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize)
        {
            var t = Rect(name, parent, anchor, pos, size).gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = fontSize;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = Color.white;
            t.raycastTarget = false;
            t.supportRichText = true;
            return t;
        }

        // ------------------------------------------------------------ Sahne yardımcıları

        static Transform Empty(string name, Transform parent, Vector3 localPos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        static Transform Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale,
                              Material mat, bool collider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            if (!collider) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        static void Block(string name, Transform parent, Vector3 pos, Vector3 size, Material mat) =>
            Part(PrimitiveType.Cube, name, parent, pos, size, mat, true);

        static void Visual(string name, Transform parent, Vector3 pos, Vector3 size, Material mat) =>
            Part(PrimitiveType.Cube, name, parent, pos, size, mat, false);

        static ExamineItem Item(string name, Transform parent, Vector3 pos, string thought)
        {
            var item = Empty(name, parent, pos).gameObject.AddComponent<ExamineItem>();
            item.thought = thought;
            return item;
        }

        static void Lamp(string name, Transform parent, Vector3 pos, Color color, float range, float intensity)
        {
            var light = Empty(name, parent, pos).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
        }

        static Material Asset(string name, string shader, System.Action<Material> configure)
        {
            string path = Base + "/Materials/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find(shader));
            configure(m);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static Material Mat(string name, Color color, float metallic = 0f, Color? glow = null) =>
            Asset(name, "Universal Render Pipeline/Lit", m =>
            {
                m.enableInstancing = true;
                m.SetColor("_BaseColor", color);
                m.SetFloat("_Metallic", metallic);
                m.SetFloat("_Smoothness", 0.35f + metallic * 0.5f);
                if (!glow.HasValue) return;
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", glow.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            });

        static Material Unlit(string name, Color color) =>
            Asset(name, "Universal Render Pipeline/Unlit", m => m.SetColor("_BaseColor", color));

        static Material Transparent(string name, Color color) =>
            Asset(name, "Universal Render Pipeline/Unlit", m =>
            {
                m.SetColor("_BaseColor", color);
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            });
    }
}
