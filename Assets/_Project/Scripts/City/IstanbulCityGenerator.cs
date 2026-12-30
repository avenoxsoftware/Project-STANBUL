using System;
using System.Collections.Generic;
using UnityEngine;

namespace Istanbul1
{
    [Serializable]
    public class CityMaterials
    {
        public Material asphalt, sidewalk, ground, concrete, roof, metal, paint, water;
        public Material lampGlow, shop, stone, lead, darkGlass, carRed, carWhite, carTaxi;
        public Material[] facades = new Material[5];
    }

    /// Ölçek: 1 birim = 1 metre. +Z kuzey (Beyoğlu yokuşu), -Z güney (deniz).
    public class IstanbulCityGenerator : MonoBehaviour
    {
        const string RootName = "_GeneratedCity";
        const float FloorH = 3.1f;
        const float FacadeTile = FloorH * 4f;   // doku 4 kat x 4 pencere kaplar
        const float HillStart = 22f, HillEnd = 202f;

        [Header("Üretim")]
        public int seed = 1453;
        public bool generateOnStart = false;
        [Range(0f, 0.14f)] public float hillSlope = 0.09f;

        [Header("Materyaller (boşsa otomatik oluşturulur)")]
        public CityMaterials materials = new CityMaterials();

        System.Random rng;
        Transform root;
        readonly Vector3 towerXZ = new Vector3(-95f, 0f, 150f);

        void Start()
        {
            if (generateOnStart) Generate();
        }

        float Rand(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        bool Chance(float p) => rng.NextDouble() < p;
        float HillY(float z) => Mathf.Clamp(z - HillStart, 0f, HillEnd - HillStart) * hillSlope;
        float SlopeAngle => Mathf.Atan(hillSlope) * Mathf.Rad2Deg;

        [ContextMenu("Şehri Üret")]
        public void Generate()
        {
            Clear();
            EnsureMaterials();
            rng = new System.Random(seed);
            root = new GameObject(RootName).transform;
            root.SetParent(transform, false);

            BuildLandAndSea();
            BuildBeyoglu();
            BuildBoulevard();
            BuildE5();
            BuildKarakoy();
            BuildGalataTower();
            BuildFarShore();
        }

        [ContextMenu("Şehri Temizle")]
        public void Clear()
        {
            Transform old = transform.Find(RootName);
            if (old == null) return;
            // Üretilen mesh'leri de serbest bırak (bellek sızıntısını önler)
            foreach (var mf in old.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = mf.sharedMesh;
                if (m != null && m.name.StartsWith("gen_", StringComparison.Ordinal)) Kill(m);
            }
            old.SetParent(null);
            Kill(old.gameObject);
        }

        static void Kill(UnityEngine.Object o)
        {
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }

        // ---------------------------------------------------------------- Bölgeler

        void BuildLandAndSea()
        {
            Transform p = Group("Zemin_ve_Deniz");
            Slab("Kara_Güney", p, -150, 150, -60, HillStart, 0f, 4f, materials.ground, "Ground");
            Slab("Kara_Doğu", p, 100, 150, HillStart, 262, 0f, 4f, materials.ground, "Ground");

            // Eğimli Beyoğlu yamacı: yüzeyi aynı zamanda ara sokak asfaltıdır
            SlopeBox("Yamaç_Asfalt", p, -150, 100, HillStart, HillEnd, 0f, 1.5f, materials.asphalt, "Road");
            float top = HillY(HillEnd);
            Slab("Tepe_Platosu", p, -150, 100, HillEnd, 262, top, 4f, materials.ground, "Ground");

            // Yamacın yanlarını kapatan istinat duvarları
            for (float z = HillStart; z < HillEnd; z += 6f)
            {
                float h = HillY(z + 3f) + 3f;
                foreach (float x in new[] { -149.5f, 99.5f })
                    Box("İstinat", p, new Vector3(x, HillY(z + 3f) - h / 2f - 0.2f, z + 3f),
                        new Vector3(1f, h, 6f), materials.stone, "Building");
            }

            GameObject sea = Box("Deniz", p, new Vector3(0, -3f, -460), new Vector3(1400, 2f, 800),
                                 materials.water, null, false, 14f);
            sea.AddComponent<WaterScroller>();
        }

        void BuildBeyoglu()
        {
            Transform p = Group("Beyoglu");
            float x = -144f;
            while (x < 80f)
            {
                float w = Mathf.Min(Rand(19f, 27f), 96f - x);
                float z = HillStart + Rand(2f, 5f);
                while (z < HillEnd - 16f)
                {
                    float d = Mathf.Min(Rand(26f, 42f), HillEnd - 2f - z);
                    BuildBlock(p, x, x + w, z, z + d);
                    z += d + Rand(4f, 6f);   // enine sokak
                }
                x += w + Rand(3.8f, 5.8f);   // yokuş sokağı
            }
        }

        void BuildBlock(Transform p, float x0, float x1, float z0, float z1)
        {
            const float walk = 1.2f;
            SlopeBox("Kaldırım", p, x0, x1, z0, z1, 0.15f, 0.4f, materials.sidewalk, "Ground");
            float mid = (x0 + x1) / 2f;
            for (int side = 0; side < 2; side++)
            {
                float z = z0 + walk;
                while (z < z1 - walk - 0.1f)
                {
                    float len = Rand(5.5f, 9f);
                    if (z1 - walk - (z + len) < 5f) len = z1 - walk - z;
                    float setback = Rand(0f, 0.45f);
                    float bx0 = side == 0 ? x0 + walk + setback : mid;
                    float bx1 = side == 0 ? mid : x1 - walk - setback;
                    BuildApartment(p, bx0, bx1, z, z + len, side == 0 ? -1 : 1);
                    z += len;                // bitişik nizam
                }
            }
            // Bloğun iki yanına duvar tipi sokak lambası
            float lz = (z0 + z1) / 2f;
            var west = new Vector3(x0 + 0.4f, HillY(lz), lz);
            var east = new Vector3(x1 - 0.4f, HillY(lz + 7f), lz + 7f);
            if (!InTowerSquare(west)) Lamp(p, west, Vector3.left, 4.6f, 0.6f);
            if (!InTowerSquare(east)) Lamp(p, east, Vector3.right, 4.6f, 0.6f);
        }

        bool InTowerSquare(Vector3 v) =>
            Mathf.Abs(v.x - towerXZ.x) < 14f && Mathf.Abs(v.z - towerXZ.z) < 14f;

        void BuildApartment(Transform p, float x0, float x1, float z0, float z1, int streetDir)
        {
            float cx = (x0 + x1) / 2f, cz = (z0 + z1) / 2f;
            float nx = Mathf.Clamp(towerXZ.x, x0, x1), nz = Mathf.Clamp(towerXZ.z, z0, z1);
            if (new Vector2(nx - towerXZ.x, nz - towerXZ.z).magnitude < 16f) return;   // kule meydanı

            int floors = rng.Next(4, 7);
            float ground = HillY(cz);
            float bottom = HillY(z0) - 0.5f;
            float top = ground + floors * FloorH;
            Material facade = materials.facades[rng.Next(materials.facades.Length)];
            float u = rng.Next(4) * 0.25f;
            float w = x1 - x0, len = z1 - z0;

            Transform b = Box("Apartman", p, new Vector3(cx, (bottom + top) / 2f, cz),
                new Vector3(w, top - bottom, len), facade, "Building", true, FacadeTile,
                u, (bottom - ground) / FacadeTile).transform;

            float face = streetDir < 0 ? x0 : x1;
            // Zemin kat dükkânı (yokuşun altını da kapatır)
            float shopBottom = HillY(z0) - 0.3f;
            Box("Dükkan", b, new Vector3(face, (shopBottom + ground + 2.9f) / 2f, cz),
                new Vector3(0.16f, ground + 2.9f - shopBottom, len - 0.5f), materials.shop, "Building", false);
            Box("Saçak", b, new Vector3(cx + streetDir * 0.15f, top + 0.15f, cz),
                new Vector3(w + 0.3f, 0.3f, len), materials.concrete, "Building", false);

            if (Chance(0.5f))   // cumba
            {
                float ch = (floors - 1) * FloorH - 0.3f;
                Box("Cumba", b, new Vector3(face + streetDir * 0.35f, ground + FloorH + ch / 2f, cz),
                    new Vector3(0.7f, ch, len * 0.55f), facade, "Building", true, FacadeTile, u);
            }
            else if (Chance(0.6f))   // balkonlar
            {
                for (int f = 1; f < floors; f++)
                    Box("Balkon", b, new Vector3(face + streetDir * 0.4f, ground + f * FloorH + 0.1f, cz),
                        new Vector3(0.8f, 0.14f, len * 0.6f), materials.metal, "Building", false);
            }

            if (Chance(0.6f))
                Box("Çatı_Deposu", b, new Vector3(cx + Rand(-1f, 1f), top + 0.9f, cz + Rand(-1f, 1f)),
                    new Vector3(1.4f, 1.2f, 1.4f), materials.roof, "Building", false);
        }

        void BuildBoulevard()
        {
            Transform p = Group("Ana_Cadde");
            const float x0 = -150, x1 = 150;
            Slab("Kaldırım_G", p, x0, x1, -6, -2, 0.18f, 0.4f, materials.sidewalk, "Ground");
            Slab("Şerit_Doğu", p, x0, x1, -2, 5.5f, 0.05f, 0.3f, materials.asphalt, "Road");
            Slab("Refüj", p, x0, x1, 5.5f, 8.5f, 0.3f, 0.5f, materials.concrete, "Ground");
            Slab("Şerit_Batı", p, x0, x1, 8.5f, 16, 0.05f, 0.3f, materials.asphalt, "Road");
            Slab("Kaldırım_K", p, x0, x1, 16, 20, 0.18f, 0.4f, materials.sidewalk, "Ground");

            for (float x = x0 + 2f; x < x1; x += 9f)
            {
                Mark(p, x, 1.75f, 3f, 0.15f);
                Mark(p, x, 12.25f, 3f, 0.15f);
            }
            foreach (float z in new[] { -1.7f, 5.2f, 8.8f, 15.7f })
                Mark(p, 0f, z, x1 - x0, 0.15f);

            for (float x = x0 + 12f; x < x1; x += 24f)
            {
                Lamp(p, new Vector3(x, 0.3f, 7f), Vector3.back, 8f, 2.2f);
                Lamp(p, new Vector3(x + 12f, 0.3f, 7f), Vector3.forward, 8f, 2.2f);
            }
        }

        void BuildE5()
        {
            Transform p = Group("E5_Baglantisi");
            const float x = 119f, width = 13f, height = 8f, z0 = 20f, z1 = 100f, end = 250f;
            float run = z1 - z0;
            float angle = Mathf.Atan2(height, run) * Mathf.Rad2Deg;
            float len = Mathf.Sqrt(run * run + height * height);
            Quaternion rot = Quaternion.Euler(-angle, 0, 0);
            Vector3 center = new Vector3(x, height / 2f, (z0 + z1) / 2f) - rot * Vector3.up * 0.4f;

            Box("Rampa", p, center, new Vector3(width, 0.8f, len), materials.asphalt, "Road").transform.rotation = rot;
            Box("Viyadük", p, new Vector3(x, height - 0.4f, (z1 + end) / 2f),
                new Vector3(width, 0.8f, end - z1), materials.asphalt, "Road");

            foreach (float side in new[] { -1f, 1f })
            {
                float bx = x + side * (width / 2f - 0.2f);
                Box("Bariyer_Rampa", p, new Vector3(bx, height / 2f, (z0 + z1) / 2f) + rot * Vector3.up * 0.45f,
                    new Vector3(0.4f, 0.9f, len), materials.concrete, "Building").transform.rotation = rot;
                Box("Bariyer_Viyadük", p, new Vector3(bx, height + 0.45f, (z1 + end) / 2f),
                    new Vector3(0.4f, 0.9f, end - z1), materials.concrete, "Building");
            }
            for (float z = z1; z < end; z += 25f)
                Box("Ayak", p, new Vector3(x, (height - 0.8f) / 2f, z),
                    new Vector3(2.5f, height - 0.8f, 2.5f), materials.concrete, "Building");
            for (float z = z1 + 10f; z < end; z += 28f)
                Lamp(p, new Vector3(x - width / 2f + 0.5f, height, z), Vector3.right, 8f, 2.2f);
        }

        void BuildKarakoy()
        {
            Transform p = Group("Karakoy_Sahil");
            Slab("Otopark", p, -110, 55, -50, -8, 0.04f, 0.3f, materials.asphalt, "Road");
            Slab("Rıhtım", p, -150, 150, -60, -52, 0.2f, 0.5f, materials.sidewalk, "Ground");

            Material[] paints = { materials.carRed, materials.carWhite, materials.carTaxi, materials.darkGlass };
            foreach (float rowZ in new[] { -44f, -30f, -16f })
            {
                for (float x = -106f; x <= 50f; x += 2.8f)
                {
                    Mark(p, x, rowZ, 0.12f, 5f);
                    if (x < 50f && Chance(0.45f))
                        Car(p, new Vector3(x + 1.4f, 0.04f, rowZ), paints[rng.Next(paints.Length)]);
                }
            }

            for (float x = -149f; x <= 149f; x += 2.5f)
            {
                Box("Korkuluk_Dikme", p, new Vector3(x, 0.75f, -59.4f), new Vector3(0.12f, 1.1f, 0.12f),
                    materials.metal, null, false);
            }
            Box("Korkuluk", p, new Vector3(0, 1.3f, -59.4f), new Vector3(300f, 0.1f, 0.15f),
                materials.metal, "Building", false);
            var wall = Child("Korkuluk_Collider", p, new Vector3(0, 0.8f, -59.4f), "Building");
            wall.AddComponent<BoxCollider>().size = new Vector3(300f, 1.2f, 0.3f);

            for (float x = -135f; x <= 135f; x += 22f)
                Lamp(p, new Vector3(x, 0.2f, -54f), Vector3.back, 5.5f, 0.8f);
            for (float x = -90f; x <= 45f; x += 45f)
                Lamp(p, new Vector3(x, 0.04f, -23f), Vector3.forward, 9f, 1.5f);

            // Sahil hattının doğu ucunda Karaköy han blokları
            for (float x = 68f; x < 135f; x += 14f)
            {
                int floors = rng.Next(3, 6);
                Box("Karakoy_Han", p, new Vector3(x, floors * FloorH / 2f, -30f),
                    new Vector3(13f, floors * FloorH, 24f), materials.facades[rng.Next(5)],
                    "Building", true, FacadeTile);
                Box("Han_Saçağı", p, new Vector3(x, floors * FloorH + 0.2f, -30f),
                    new Vector3(13.5f, 0.4f, 24.5f), materials.concrete, "Building", false);
            }
        }

        void BuildGalataTower()
        {
            Transform p = Group("Galata_Kulesi");
            float y = HillY(towerXZ.z + 13f) + 0.2f;
            Vector3 c = new Vector3(towerXZ.x, y, towerXZ.z);
            Slab("Meydan", p, c.x - 13, c.x + 13, c.z - 13, c.z + 13, y, 6f,
                 materials.sidewalk, "Ground");
            Cyl("Gövde", p, c + Vector3.up * 24f, 16f, 48f, materials.stone);
            Cyl("Seyir_Terası", p, c + Vector3.up * 48.6f, 19f, 1.2f, materials.stone);
            Cyl("Üst_Kat", p, c + Vector3.up * 53.2f, 14f, 8f, materials.stone);
            Cyl("Saçak", p, c + Vector3.up * 57.5f, 17f, 0.6f, materials.stone);
            Cone("Külah", p, c + Vector3.up * 57.8f, 8.3f, 13f, materials.lead);

            for (int i = 0; i < 14; i++)
            {
                Quaternion q = Quaternion.Euler(0, i * 360f / 14f, 0);
                Window(p, c + Vector3.up * 53.5f + q * Vector3.forward * 7f, q, new Vector3(1.6f, 3.2f, 0.25f));
                if (i % 2 == 0)
                    for (float h = 14f; h < 46f; h += 8f)
                        Window(p, c + Vector3.up * h + q * Vector3.forward * 8f, q, new Vector3(0.9f, 1.8f, 0.25f));
            }
        }

        void BuildFarShore()
        {
            // Karşı kıyı: Tarihi Yarımada silüeti (yalnızca uzaktan görülür, collider yok)
            Transform p = Group("Karsi_Kiyi_Siluet");
            Box("Karşı_Kıyı", p, new Vector3(0, -1f, -370), new Vector3(600, 6, 90), materials.ground, null, false);
            for (float x = -290f; x < 290f; x += Rand(11f, 17f))
            {
                float h = Rand(7f, 18f);
                Box("Uzak_Bina", p, new Vector3(x, 2f + h / 2f, -350f + Rand(-12f, 8f)),
                    new Vector3(10f, h, 10f), materials.facades[rng.Next(5)], null, false, FacadeTile);
            }

            Vector3 m = new Vector3(-40f, 2f, -385f);
            Box("Cami_Gövde", p, m + Vector3.up * 14f, new Vector3(46, 28, 40), materials.stone, null, false);
            Dome(p, m + Vector3.up * 28f, 32f);
            foreach (float dx in new[] { -18f, 18f })
                foreach (float dz in new[] { -15f, 15f })
                    Dome(p, m + new Vector3(dx, 28f, dz), 11f);
            foreach (float dx in new[] { -29f, 29f })
                foreach (float dz in new[] { -23f, 23f })
                {
                    Vector3 b = m + new Vector3(dx, 0, dz);
                    Cyl("Minare", p, b + Vector3.up * 31f, 3.2f, 62f, materials.stone, false);
                    Cyl("Şerefe", p, b + Vector3.up * 44f, 5.5f, 1f, materials.stone, false);
                    Cone("Minare_Külahı", p, b + Vector3.up * 62f, 1.9f, 10f, materials.lead);
                }
        }

        // ---------------------------------------------------------------- Yardımcılar

        Transform Group(string name) => Child(name, root, Vector3.zero, null).transform;

        static GameObject Child(string name, Transform parent, Vector3 pos, string layer)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            SetLayer(go, layer);
            return go;
        }

        static void SetLayer(GameObject go, string layer)
        {
            if (string.IsNullOrEmpty(layer)) return;
            int id = LayerMask.NameToLayer(layer);
            if (id >= 0) go.layer = id;
            else Debug.LogWarning("Layer eksik: " + layer);
        }

        GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat, string layer,
                       bool collider = true, float tile = 4f, float uOff = 0f, float vOff = 0f)
        {
            var go = Child(name, parent, pos, layer);
            go.AddComponent<MeshFilter>().sharedMesh = BoxMesh(size, tile, uOff, vOff);
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (collider) go.AddComponent<BoxCollider>().size = size;
            go.isStatic = true;
            return go;
        }

        /// Üst yüzeyi 'top' yüksekliğinde düz plaka
        void Slab(string name, Transform p, float x0, float x1, float z0, float z1, float top,
                  float thick, Material mat, string layer)
        {
            Box(name, p, new Vector3((x0 + x1) / 2f, top - thick / 2f, (z0 + z1) / 2f),
                new Vector3(x1 - x0, thick, z1 - z0), mat, layer);
        }

        /// Yamaç düzlemine oturan eğimli plaka
        void SlopeBox(string name, Transform p, float x0, float x1, float z0, float z1, float lift,
                      float thick, Material mat, string layer)
        {
            float zc = (z0 + z1) / 2f;
            Quaternion rot = Quaternion.Euler(-SlopeAngle, 0, 0);
            float len = (z1 - z0) / Mathf.Cos(SlopeAngle * Mathf.Deg2Rad);
            Vector3 pos = new Vector3((x0 + x1) / 2f, HillY(zc) + lift, zc) - rot * Vector3.up * (thick / 2f);
            Box(name, p, pos, new Vector3(x1 - x0, thick, len), mat, layer).transform.rotation = rot;
        }

        void Mark(Transform p, float x, float z, float w, float d)
        {
            Box("Çizgi", p, new Vector3(x, 0.056f, z), new Vector3(w, 0.01f, d), materials.paint, null, false);
        }

        void Window(Transform p, Vector3 pos, Quaternion rot, Vector3 size)
        {
            Box("Kule_Penceresi", p, pos, size, materials.shop, null, false).transform.rotation = rot;
        }

        void Car(Transform p, Vector3 pos, Material paint)
        {
            var car = Box("Araç", p, pos + Vector3.up * 0.65f, new Vector3(1.8f, 0.7f, 4.3f), paint, null).transform;
            Box("Kabin", car, pos + new Vector3(0, 1.3f, -0.2f), new Vector3(1.65f, 0.6f, 2.2f),
                materials.darkGlass, null, false);
            foreach (float dx in new[] { -0.82f, 0.82f })
                foreach (float dz in new[] { -1.35f, 1.35f })
                    Box("Teker", car, pos + new Vector3(dx, 0.33f, dz), new Vector3(0.25f, 0.66f, 0.66f),
                        materials.roof, null, false);
        }

        void Lamp(Transform p, Vector3 foot, Vector3 dir, float height, float arm)
        {
            var lamp = Child("Sokak_Lambası", p, foot, null).transform;
            Box("Direk", lamp, foot + Vector3.up * height / 2f, new Vector3(0.18f, height, 0.18f),
                materials.metal, "Building");
            Vector3 head = foot + Vector3.up * height + dir * arm;
            Vector3 armSize = new Vector3(Mathf.Abs(dir.x) * arm + 0.1f, 0.1f, Mathf.Abs(dir.z) * arm + 0.1f);
            Box("Kol", lamp, foot + Vector3.up * height + dir * arm / 2f, armSize, materials.metal, null, false);
            Box("Armatür", lamp, head, new Vector3(0.45f, 0.18f, 0.45f), materials.lampGlow, null, false);

            var lightGo = Child("Işık", lamp, head + Vector3.down * 0.15f, null);
            lightGo.transform.rotation = Quaternion.Euler(90, 0, 0);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Spot;
            l.color = new Color(1f, 0.72f, 0.42f);
            l.range = height * 2.6f;
            l.spotAngle = 135f;
            l.innerSpotAngle = 70f;
            l.intensity = height * height * 1.6f;
            l.shadows = LightShadows.None;   // performans: lambalar gölge üretmez
            l.enabled = false;
            lightGo.AddComponent<StreetLamp>();
        }

        void Cyl(string name, Transform p, Vector3 pos, float diameter, float height, Material mat,
                 bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            var old = go.GetComponent<Collider>();
            old.enabled = false;
            Kill(old);
            go.transform.SetParent(p, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(diameter, height / 2f, diameter);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (collider)
            {
                go.AddComponent<BoxCollider>().size = new Vector3(0.85f, 2f, 0.85f);
                SetLayer(go, "Building");
            }
            go.isStatic = true;
        }

        void Dome(Transform p, Vector3 pos, float diameter)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Kubbe";
            var old = go.GetComponent<Collider>();
            old.enabled = false;
            Kill(old);
            go.transform.SetParent(p, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(diameter, diameter * 0.8f, diameter);
            go.GetComponent<MeshRenderer>().sharedMaterial = materials.lead;
            go.isStatic = true;
        }

        void Cone(string name, Transform p, Vector3 basePos, float radius, float height, Material mat)
        {
            const int seg = 24;
            var v = new Vector3[seg * 3];
            var t = new int[seg * 3];
            var uv = new Vector2[seg * 3];
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg, b = (i + 1) * Mathf.PI * 2f / seg;
                v[i * 3] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius;
                v[i * 3 + 1] = Vector3.up * height;
                v[i * 3 + 2] = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * radius;
                uv[i * 3] = new Vector2(0, 0);
                uv[i * 3 + 1] = new Vector2(0.5f, 1);
                uv[i * 3 + 2] = new Vector2(1, 0);
                for (int k = 0; k < 3; k++) t[i * 3 + k] = i * 3 + k;
            }
            var mesh = new Mesh { name = "gen_cone", vertices = v, uv = uv, triangles = t };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = Child(name, p, basePos, null);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.isStatic = true;
        }

        /// UV'leri metre cinsinden döşenen kutu: ölçek değişse de doku esnemez.
        static Mesh BoxMesh(Vector3 size, float tile, float uOff, float vOff)
        {
            Vector3[] normals = { Vector3.back, Vector3.forward, Vector3.left, Vector3.right, Vector3.up, Vector3.down };
            var v = new Vector3[24];
            var n = new Vector3[24];
            var uv = new Vector2[24];
            var t = new int[36];
            Vector3 h = size * 0.5f;
            for (int f = 0; f < 6; f++)
            {
                Vector3 nrm = normals[f];
                Vector3 up = f < 4 ? Vector3.up : (f == 4 ? Vector3.forward : Vector3.back);
                Vector3 right = Vector3.Cross(up, -nrm);
                Vector3 c = Vector3.Scale(nrm, h);
                Vector3 r = Vector3.Scale(right, h);
                Vector3 u = Vector3.Scale(up, h);
                int i = f * 4;
                v[i] = c - r - u; v[i + 1] = c - r + u; v[i + 2] = c + r + u; v[i + 3] = c + r - u;
                float w = 2f * r.magnitude / tile, ht = 2f * u.magnitude / tile;
                uv[i] = new Vector2(uOff, vOff);
                uv[i + 1] = new Vector2(uOff, vOff + ht);
                uv[i + 2] = new Vector2(uOff + w, vOff + ht);
                uv[i + 3] = new Vector2(uOff + w, vOff);
                for (int k = 0; k < 4; k++) n[i + k] = nrm;
                int ti = f * 6;
                t[ti] = i; t[ti + 1] = i + 1; t[ti + 2] = i + 2;
                t[ti + 3] = i; t[ti + 4] = i + 2; t[ti + 5] = i + 3;
            }
            var mesh = new Mesh { name = "gen_box", vertices = v, normals = n, uv = uv, triangles = t };
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        // ---------------------------------------------------------------- Materyaller

        public void EnsureMaterials()
        {
            var m = materials;
            m.asphalt = Make(m.asphalt, "M_Asfalt", new Color(0.16f, 0.16f, 0.17f), 0f, 0.25f);
            m.sidewalk = Make(m.sidewalk, "M_Kaldirim", new Color(0.42f, 0.39f, 0.36f), 0f, 0.2f);
            m.ground = Make(m.ground, "M_Zemin", new Color(0.27f, 0.25f, 0.22f), 0f, 0.15f);
            m.concrete = Make(m.concrete, "M_Beton", new Color(0.55f, 0.53f, 0.5f), 0f, 0.2f);
            m.roof = Make(m.roof, "M_Koyu", new Color(0.07f, 0.07f, 0.07f), 0f, 0.3f);
            m.metal = Make(m.metal, "M_Metal", new Color(0.18f, 0.2f, 0.21f), 0.85f, 0.55f);
            m.paint = Make(m.paint, "M_YolCizgisi", new Color(0.8f, 0.8f, 0.76f), 0f, 0.3f);
            m.water = Make(m.water, "M_Deniz", new Color(0.02f, 0.09f, 0.12f), 0f, 0.93f);
            m.lampGlow = Make(m.lampGlow, "M_LambaIsik", new Color(0.9f, 0.85f, 0.7f), 0f, 0.5f, true);
            m.shop = Make(m.shop, "M_Vitrin", new Color(0.09f, 0.11f, 0.13f), 0.1f, 0.85f, true);
            m.stone = Make(m.stone, "M_Tas", new Color(0.52f, 0.46f, 0.37f), 0f, 0.15f);
            m.lead = Make(m.lead, "M_Kursun", new Color(0.24f, 0.28f, 0.32f), 0.6f, 0.45f);
            m.darkGlass = Make(m.darkGlass, "M_AracCam", new Color(0.04f, 0.05f, 0.07f), 0.3f, 0.9f);
            m.carRed = Make(m.carRed, "M_AracKirmizi", new Color(0.45f, 0.03f, 0.03f), 0.5f, 0.8f);
            m.carWhite = Make(m.carWhite, "M_AracBeyaz", new Color(0.75f, 0.76f, 0.78f), 0.4f, 0.8f);
            m.carTaxi = Make(m.carTaxi, "M_Taksi", new Color(0.95f, 0.66f, 0.02f), 0.35f, 0.8f);

            if (m.water.GetTexture("_BumpMap") == null)
            {
                m.water.SetTexture("_BumpMap", WaveNormal());
                m.water.SetFloat("_BumpScale", 0.45f);
                m.water.EnableKeyword("_NORMALMAP");
            }

            Color[] tones =
            {
                new Color(0.72f, 0.55f, 0.40f), new Color(0.78f, 0.72f, 0.58f), new Color(0.55f, 0.33f, 0.27f),
                new Color(0.50f, 0.58f, 0.57f), new Color(0.68f, 0.66f, 0.63f)
            };
            if (m.facades == null || m.facades.Length != 5) m.facades = new Material[5];
            Texture2D albedo = null, emission = null;
            for (int i = 0; i < 5; i++)
            {
                if (m.facades[i] != null) continue;
                if (albedo == null) FacadeTextures(out albedo, out emission);
                m.facades[i] = Make(null, "M_Cephe_" + i, tones[i], 0f, 0.2f, true);
                m.facades[i].SetTexture("_BaseMap", albedo);
                m.facades[i].SetTexture("_EmissionMap", emission);
            }
        }

        static Material Make(Material existing, string name, Color color, float metallic, float smooth,
                             bool emissive = false)
        {
            if (existing != null) return existing;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("URP bulunamadı: projeyi URP ile oluşturun.");
            var mat = new Material(shader) { name = name, enableInstancing = true };
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smooth);
            if (emissive)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            return mat;
        }

        static void FacadeTextures(out Texture2D albedo, out Texture2D emission)
        {
            const int size = 256, cell = 64;
            var a = new Color[size * size];
            var e = new Color[size * size];
            var r = new System.Random(7);
            var lit = new float[16];
            for (int i = 0; i < 16; i++) lit[i] = r.NextDouble() < 0.35 ? 0.45f + (float)r.NextDouble() * 0.55f : 0f;

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int cx = x % cell, cy = y % cell, id = x / cell + (y / cell) * 4;
                    float grime = 0.86f + Mathf.PerlinNoise(x * 0.06f, y * 0.02f) * 0.18f;
                    Color col = new Color(grime, grime, grime);
                    Color glow = Color.black;
                    if (cy < 3) col *= 0.7f;                                              // kat silmesi
                    if (cx >= 17 && cx < 47 && cy >= 14 && cy < 53)
                    {
                        col = new Color(0.95f, 0.93f, 0.88f);                             // doğrama
                        bool glass = cx >= 20 && cx < 44 && cy >= 17 && cy < 50 && cx != 31 && cx != 32 && cy != 40;
                        if (glass)
                        {
                            col = new Color(0.10f, 0.14f, 0.18f);
                            glow = new Color(1f, 0.68f, 0.34f) * lit[id];
                        }
                    }
                    if (cx >= 15 && cx < 49 && cy >= 10 && cy < 14) col *= 0.6f;          // denizlik
                    col.a = 1f;
                    glow.a = 1f;
                    a[y * size + x] = col;
                    e[y * size + x] = glow;
                }
            albedo = Tex("T_Cephe", size, a, false);
            emission = Tex("T_Cephe_Isik", size, e, false);
        }

        static Texture2D WaveNormal()
        {
            const int size = 128;
            var px = new Color[size * size];
            float k = Mathf.PI * 2f / size;   // tam periyot: doku dikişsiz döşenir
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Cos(k * (3 * x + y)) * 0.25f + Mathf.Cos(k * (7 * x - 4 * y)) * 0.18f;
                    float dy = Mathf.Cos(k * (x + 4 * y)) * 0.25f + Mathf.Cos(k * (5 * y + 6 * x)) * 0.15f;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                    px[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            return Tex("T_Dalga_Normal", size, px, true);
        }

        static Texture2D Tex(string name, int size, Color[] pixels, bool linear)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true, linear)
            { name = name, wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
            t.SetPixels(pixels);
            t.Apply(true);
            return t;
        }

        public IEnumerable<Material> AllMaterials()
        {
            var m = materials;
            Material[] list =
            {
                m.asphalt, m.sidewalk, m.ground, m.concrete, m.roof, m.metal, m.paint, m.water,
                m.lampGlow, m.shop, m.stone, m.lead, m.darkGlass, m.carRed, m.carWhite, m.carTaxi
            };
            foreach (var x in list) yield return x;
            foreach (var x in m.facades) yield return x;
        }
    }
}
