using System.Collections.Generic;
using UnityEngine;
using ZeroDay.Engine.Presentation;

namespace ZeroDay.Game
{
    /// <summary>
    /// The city district west of the NEXUS plaza: an avenue with cross streets, sidewalks, about 40-60 buildings with lit windows, street lights,
    /// traffic and people. The layout comes from the engine's tested CityPlan. Everything is generated when the scene starts, so the scene file stays small.
    /// Performance: buildings are static-batched, there are no real-time lights in the city, the moving crowd and traffic switch off when you are indoors,
    /// and the district fog only applies while you are outside.
    /// </summary>
    public sealed class CityDistrict : MonoBehaviour
    {
        public int seed = 2026;
        public int pedestrianCount = 10;
        public int carCount = 8;
        public Transform player;

        private GameObject _dynamicRoot;
        private bool _built, _outside;
        private float _nextCheck;

        private void Start() { Build(); }

        private void Build()
        {
            if (_built) return;
            _built = true;
            var plan = CityPlan.Generate(seed);
            var statics = new GameObject("CityStatic");
            statics.transform.SetParent(transform, false);

            BuildGround(statics.transform, plan);
            BuildBuildings(statics.transform, plan);
            BuildLamps(statics.transform, plan);
            BuildBoundaries();
            try { StaticBatchingUtility.Combine(statics); }
            catch (System.Exception e) { Debug.LogWarning("City static batching skipped: " + e.Message); }

            _dynamicRoot = new GameObject("CityLife");
            _dynamicRoot.transform.SetParent(transform, false);
            SpawnPeople(_dynamicRoot.transform);
            SpawnCars(_dynamicRoot.transform);
            _dynamicRoot.SetActive(false);
        }

        // ---------- ground and roads ----------

        private void BuildGround(Transform root, CityPlan plan)
        {
            var ground = RuntimeMaterials.Get(new Color(0.16f, 0.17f, 0.2f), 0.1f);          // sidewalks
            var asphalt = RuntimeMaterials.Get(new Color(0.05f, 0.055f, 0.065f), 0.35f);
            var paint = RuntimeMaterials.Get(new Color(0.75f, 0.75f, 0.7f), 0.2f);
            float x0 = CityPlan.MinX - 3f, x1 = -63f;
            Slab(root, "CityGround", new Vector3((x0 + x1) / 2f, -0.1f, 0f), new Vector3(x1 - x0, 0.2f, CityPlan.HalfZ * 2f + 4f), ground, true);
            foreach (var r in plan.Roads)
            {
                float w = r.Width, cx = r.X;
                if (r.Z == 0f && r.Depth < 20f) { w = x1 - x0; cx = (x0 + x1) / 2f; }      // the avenue runs on through the plaza gate
                Slab(root, "Road", new Vector3(cx, 0.015f, r.Z), new Vector3(w, 0.03f, r.Depth), asphalt, false);
            }
            for (float x = x1 - 2f; x > CityPlan.MinX; x -= 7f)
                Slab(root, "LaneDash", new Vector3(x, 0.035f, 0f), new Vector3(3f, 0.01f, 0.18f), paint, false);
            foreach (float cx in CityPlan.CrossStreetX)
                for (float z = -CityPlan.HalfZ + 4f; z < CityPlan.HalfZ; z += 7f)
                    if (Mathf.Abs(z) > CityPlan.AvenueHalfWidth + 2f) Slab(root, "CrossDash", new Vector3(cx, 0.035f, z), new Vector3(0.18f, 0.01f, 3f), paint, false);
            // zebra crossings where each cross street meets the avenue
            foreach (float cx in CityPlan.CrossStreetX)
                for (int s = -1; s <= 1; s += 2)
                    for (int i = 0; i < 6; i++)
                        Slab(root, "Zebra", new Vector3(cx - 3f + i * 1.2f, 0.04f, s * (CityPlan.AvenueHalfWidth + 1.2f)), new Vector3(0.6f, 0.01f, 2.0f), paint, false);
        }

        private static GameObject Slab(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool collider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Destroy(go.GetComponent<Collider>());
            return go;
        }

        // ---------- buildings ----------

        private static Material[] _windowMats;

        private static Material[] WindowMaterials()
        {
            if (_windowMats != null && _windowMats[0] != null) return _windowMats;
            Color[] walls = { new Color(0.10f, 0.12f, 0.17f), new Color(0.13f, 0.12f, 0.14f), new Color(0.08f, 0.13f, 0.15f), new Color(0.15f, 0.15f, 0.17f) };
            float[] lit = { 0.30f, 0.45f, 0.20f, 0.38f };
            Color[] glow = { new Color(1f, 0.85f, 0.55f), new Color(0.7f, 0.9f, 1f), new Color(1f, 0.8f, 0.45f), new Color(0.85f, 0.95f, 1f) };
            _windowMats = new Material[CityPlan.StyleCount];
            for (int s = 0; s < CityPlan.StyleCount; s++)
            {
                const int w = 128, h = 256, cell = 32;
                var albedo = new Texture2D(w, h, TextureFormat.RGBA32, true);
                var emit = new Texture2D(w, h, TextureFormat.RGBA32, true);
                var rnd = new System.Random(500 + s);
                for (int cy = 0; cy < h / cell; cy++)
                    for (int cx = 0; cx < w / cell; cx++)
                    {
                        bool on = rnd.NextDouble() < lit[s];
                        Color pane = on ? Color.Lerp(glow[s], glow[(s + 1) % 4], (float)rnd.NextDouble() * 0.4f) : new Color(0.03f, 0.05f, 0.08f);
                        for (int py = 0; py < cell; py++)
                            for (int px = 0; px < cell; px++)
                            {
                                bool inPane = px >= 6 && px < 26 && py >= 7 && py < 27;
                                albedo.SetPixel(cx * cell + px, cy * cell + py, inPane ? pane : walls[s]);
                                emit.SetPixel(cx * cell + px, cy * cell + py, inPane && on ? pane * 0.9f : Color.black);
                            }
                    }
                albedo.wrapMode = TextureWrapMode.Repeat; emit.wrapMode = TextureWrapMode.Repeat;
                albedo.filterMode = FilterMode.Bilinear; emit.filterMode = FilterMode.Bilinear;
                albedo.Apply(); emit.Apply();
                var m = RuntimeMaterials.New();
                m.color = Color.white; m.mainTexture = albedo;
                RuntimeMaterials.Apply(m, 0.2f, Color.white);
                m.SetTexture("_EmissionMap", emit);
                _windowMats[s] = m;
            }
            return _windowMats;
        }

        private void BuildBuildings(Transform root, CityPlan plan)
        {
            var mats = WindowMaterials();
            var roofMat = RuntimeMaterials.Get(new Color(0.06f, 0.065f, 0.075f), 0.1f);
            var rnd = new System.Random(seed);
            foreach (var b in plan.Buildings)
            {
                var go = new GameObject("Building");
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(b.X, 0f, b.Z);
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = BuildingMesh(b.Width, b.Depth, b.Height, (float)rnd.NextDouble(), (float)rnd.NextDouble());
                go.AddComponent<MeshRenderer>().sharedMaterial = mats[b.Style];
                var col = go.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, b.Height / 2f, 0f); col.size = new Vector3(b.Width, b.Height, b.Depth);
                // rooftop parapet and a plant room so the skyline is not flat
                Slab(go.transform, "Parapet", new Vector3(b.X, b.Height + 0.25f, b.Z), new Vector3(b.Width + 0.2f, 0.5f, b.Depth + 0.2f), roofMat, false);
                if (b.Width > 9f && b.Depth > 9f)
                    Slab(go.transform, "PlantRoom", new Vector3(b.X + (float)(rnd.NextDouble() - 0.5) * b.Width * 0.3f, b.Height + 1.6f, b.Z + (float)(rnd.NextDouble() - 0.5) * b.Depth * 0.3f),
                        new Vector3(b.Width * 0.3f, 2.2f, b.Depth * 0.3f), roofMat, false);
            }
        }

        /// <summary>Four walls and a roof. Texture coordinates are in metres, so window size is the same on every building.</summary>
        private static Mesh BuildingMesh(float w, float d, float h, float offU, float offV)
        {
            const float tileW = 12.8f, tileH = 28.8f;
            float hw = w / 2f, hd = d / 2f;
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            // each wall: bottom-left, bottom-right, top-right, top-left as seen from outside
            Wall(verts, uvs, tris, new Vector3(-hw, 0, -hd), new Vector3(hw, 0, -hd), h, w, tileW, tileH, offU, offV);   // south
            Wall(verts, uvs, tris, new Vector3(hw, 0, -hd), new Vector3(hw, 0, hd), h, d, tileW, tileH, offU, offV);     // east
            Wall(verts, uvs, tris, new Vector3(hw, 0, hd), new Vector3(-hw, 0, hd), h, w, tileW, tileH, offU, offV);     // north
            Wall(verts, uvs, tris, new Vector3(-hw, 0, hd), new Vector3(-hw, 0, -hd), h, d, tileW, tileH, offU, offV);   // west
            int r = verts.Count;                                                                                             // roof, UVs on a plain wall pixel
            verts.Add(new Vector3(-hw, h, -hd)); verts.Add(new Vector3(-hw, h, hd)); verts.Add(new Vector3(hw, h, hd)); verts.Add(new Vector3(hw, h, -hd));
            for (int i = 0; i < 4; i++) uvs.Add(new Vector2(0.01f, 0.01f));
            tris.AddRange(new[] { r, r + 1, r + 2, r, r + 2, r + 3 });
            var mesh = new Mesh();
            mesh.vertices = verts.ToArray(); mesh.uv = uvs.ToArray(); mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        private static void Wall(List<Vector3> v, List<Vector2> uv, List<int> t, Vector3 a, Vector3 b, float h, float length, float tileW, float tileH, float offU, float offV)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(b + new Vector3(0, h, 0)); v.Add(a + new Vector3(0, h, 0));
            float u1 = length / tileW;
            uv.Add(new Vector2(offU, offV)); uv.Add(new Vector2(offU + u1, offV)); uv.Add(new Vector2(offU + u1, offV + h / tileH)); uv.Add(new Vector2(offU, offV + h / tileH));
            t.AddRange(new[] { i, i + 3, i + 2, i, i + 2, i + 1 });
        }

        // ---------- street lights ----------

        private void BuildLamps(Transform root, CityPlan plan)
        {
            var pole = RuntimeMaterials.Get(new Color(0.08f, 0.09f, 0.1f), 0.4f);
            var head = RuntimeMaterials.Get(new Color(1f, 0.9f, 0.7f), 0.2f, new Color(2.2f, 1.7f, 1.0f));
            foreach (var l in plan.Lamps)
            {
                float side = l.Z > 0 ? -1f : 1f;
                Slab(root, "LampPole", new Vector3(l.X, 3.2f, l.Z), new Vector3(0.14f, 6.4f, 0.14f), pole, false);
                Slab(root, "LampArm", new Vector3(l.X, 6.3f, l.Z + side * 0.7f), new Vector3(0.1f, 0.1f, 1.5f), pole, false);
                Slab(root, "LampHead", new Vector3(l.X, 6.2f, l.Z + side * 1.4f), new Vector3(0.5f, 0.12f, 0.9f), head, false);
            }
        }

        // ---------- invisible edges ----------

        private void BuildBoundaries()
        {
            var edge = new GameObject("CityBoundary").transform;
            edge.SetParent(transform, false);
            Wall(edge, new Vector3(CityPlan.MinX - 3f, 5f, 0f), new Vector3(1f, 10f, CityPlan.HalfZ * 2f + 4f));
            Wall(edge, new Vector3((CityPlan.MinX + -63f) / 2f, 5f, CityPlan.HalfZ + 2f), new Vector3(-63f - CityPlan.MinX + 4f, 10f, 1f));
            Wall(edge, new Vector3((CityPlan.MinX + -63f) / 2f, 5f, -CityPlan.HalfZ - 2f), new Vector3(-63f - CityPlan.MinX + 4f, 10f, 1f));
            // a dark skyline wall closes the far end of the avenue so it does not simply stop
            var skyline = RuntimeMaterials.Get(new Color(0.03f, 0.035f, 0.05f), 0.05f);
            Slab(edge, "Skyline", new Vector3(CityPlan.MinX - 6f, 25f, 0f), new Vector3(2f, 50f, CityPlan.HalfZ * 2f + 4f), skyline, false);
        }

        private static void Wall(Transform parent, Vector3 pos, Vector3 size)
        {
            var go = new GameObject("Boundary");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.AddComponent<BoxCollider>().size = size;
        }

        // ---------- people and traffic ----------

        private void SpawnPeople(Transform root)
        {
            var rnd = new System.Random(seed + 11);
            for (int i = 0; i < pedestrianCount; i++)
            {
                var go = new GameObject("Pedestrian" + i);
                go.transform.SetParent(root, false);
                CharacterFactory.Build(CharacterDesigns.Pedestrian(i + 1), go.transform, true);
                var w = go.AddComponent<PedestrianWalker>();
                float side = i % 2 == 0 ? 1f : -1f;
                float z = side * (CityPlan.AvenueHalfWidth + 1.5f + (float)rnd.NextDouble() * 1.2f);
                float x0 = -70f - (float)rnd.NextDouble() * 110f, x1 = x0 - 14f - (float)rnd.NextDouble() * 24f;
                w.a = new Vector3(x0, 0.03f, z); w.b = new Vector3(Mathf.Max(x1, CityPlan.MinX + 4f), 0.03f, z);
                w.speed = 1.0f + (float)rnd.NextDouble() * 0.7f;
            }
        }

        private void SpawnCars(Transform root)
        {
            var rnd = new System.Random(seed + 23);
            Color[] colours = { new Color(0.55f, 0.08f, 0.1f), new Color(0.08f, 0.2f, 0.45f), new Color(0.75f, 0.75f, 0.78f), new Color(0.06f, 0.06f, 0.07f), new Color(0.12f, 0.35f, 0.25f) };
            for (int i = 0; i < carCount; i++)
            {
                var car = BuildCar(root, colours[i % colours.Length]);
                var drv = car.AddComponent<CarDriver>();
                drv.direction = i % 2 == 0 ? -1f : 1f;
                drv.laneZ = drv.direction < 0 ? 2.6f : -2.6f;
                drv.speed = 7f + (float)rnd.NextDouble() * 5f;
                drv.minX = CityPlan.MinX + 2f; drv.maxX = -64f;
                drv.startX = drv.minX + (float)rnd.NextDouble() * (drv.maxX - drv.minX);
                drv.player = player;
            }
        }

        private static GameObject BuildCar(Transform parent, Color colour)
        {
            var car = new GameObject("Car");
            car.transform.SetParent(parent, false);
            var paint = RuntimeMaterials.Get(colour, 0.6f);
            var glass = RuntimeMaterials.Get(new Color(0.03f, 0.04f, 0.06f), 0.9f);
            var tyre = RuntimeMaterials.Get(new Color(0.02f, 0.02f, 0.02f), 0.1f);
            var lamp = RuntimeMaterials.Get(new Color(1f, 0.95f, 0.8f), 0.3f, new Color(2f, 1.9f, 1.4f));
            var tail = RuntimeMaterials.Get(new Color(0.8f, 0.05f, 0.05f), 0.3f, new Color(1.6f, 0.1f, 0.1f));
            Slab(car.transform, "Body", new Vector3(0, 0.6f, 0), new Vector3(4.2f, 0.7f, 1.8f), paint, false).transform.SetParent(car.transform, false);
            Slab(car.transform, "Cabin", new Vector3(-0.2f, 1.2f, 0), new Vector3(2.2f, 0.6f, 1.6f), glass, false);
            foreach (float x in new[] { -1.4f, 1.4f })
                foreach (float z in new[] { -0.95f, 0.95f })
                    Slab(car.transform, "Wheel", new Vector3(x, 0.32f, z), new Vector3(0.64f, 0.64f, 0.25f), tyre, false);
            Slab(car.transform, "HeadL", new Vector3(2.1f, 0.65f, -0.6f), new Vector3(0.08f, 0.15f, 0.35f), lamp, false);
            Slab(car.transform, "HeadR", new Vector3(2.1f, 0.65f, 0.6f), new Vector3(0.08f, 0.15f, 0.35f), lamp, false);
            Slab(car.transform, "TailL", new Vector3(-2.1f, 0.65f, -0.6f), new Vector3(0.08f, 0.15f, 0.35f), tail, false);
            Slab(car.transform, "TailR", new Vector3(-2.1f, 0.65f, 0.6f), new Vector3(0.08f, 0.15f, 0.35f), tail, false);
            return car;
        }

        // ---------- atmosphere and activity ----------

        private void Update()
        {
            if (!_built || Time.unscaledTime < _nextCheck) return;
            _nextCheck = Time.unscaledTime + 0.5f;
            if (player == null)
            {
                var fpc = FindObjectOfType<FirstPersonController>();
                if (fpc != null) player = fpc.transform;
                if (player == null) return;
            }
            bool outside = player.position.x < -30f;
            if (outside == _outside) return;
            _outside = outside;
            _dynamicRoot.SetActive(outside);
            RenderSettings.fog = outside;
            if (outside)
            {
                RenderSettings.fogMode = FogMode.Exponential;
                RenderSettings.fogColor = new Color(0.03f, 0.05f, 0.09f);
                RenderSettings.fogDensity = 0.011f;
            }
        }

        private void OnDestroy() { RenderSettings.fog = false; }
    }

    /// <summary>A car that drives along one lane of the avenue, loops at the ends, and brakes if you stand in front of it.</summary>
    public sealed class CarDriver : MonoBehaviour
    {
        public float direction = -1f, laneZ, speed = 8f, minX, maxX, startX;
        public Transform player;
        private float _current;

        private void Start()
        {
            transform.position = new Vector3(startX, 0f, laneZ);
            transform.rotation = Quaternion.Euler(0f, direction < 0 ? 180f : 0f, 0f);
            _current = speed;
        }

        private void Update()
        {
            if (SettingsStore.ReduceMotion) return;
            float target = speed;
            if (player != null)
            {
                float ahead = (player.position.x - transform.position.x) * direction;
                if (ahead > 0f && ahead < 9f && Mathf.Abs(player.position.z - laneZ) < 2.2f) target = 0f;
            }
            _current = Mathf.Lerp(_current, target, Mathf.Clamp01(Time.deltaTime * 3f));
            float x = transform.position.x + direction * _current * Time.deltaTime;
            if (x < minX) x = maxX; else if (x > maxX) x = minX;
            transform.position = new Vector3(x, 0f, laneZ);
        }
    }
}
