// SceneBuilder.cs
// Builds Assets/Scenes/TestGround.unity from code, so the scene can be
// rebuilt at any time (also in CI, where nobody opens the editor).
// Menu: Driving > Build Test Scene
//
// Phase 2 content: a 200 m × 200 m practice ground with a two-lane road
// (keep left), cones, houses and trees for a sense of speed, and the
// player's right-hand-drive hatchback seen from the driver's seat:
// dashboard, bonnet, pillars, roof, mirror and a 3D steering wheel.
// The touch controls are built at run time by CockpitUI.

using DrivingTrainer.Controls;
using DrivingTrainer.Feel;
using DrivingTrainer.Hud;
using DrivingTrainer.Vehicle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace DrivingTrainer.EditorTools
{
    public static class SceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/TestGround.unity";
        const string GeneratedFolder = "Assets/Generated";

        const float GroundSize = 200f;   // metres
        const float RoadWidth = 7f;      // two 3.5 m lanes
        const float LaneOffset = -1.75f; // left lane centre (India drives on the left)

        static readonly Color Sky = new Color(0.62f, 0.78f, 0.93f);

        [MenuItem("Driving/Build Test Scene")]
        public static void BuildTestScene()
        {
            EnsureFolder("Assets", "Scenes");
            EnsureFolder("Assets", "Generated");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---- Materials ----
            var gridTex = MakeGridTexture();
            var groundMat = MakeMaterial("Ground", new Color(0.52f, 0.60f, 0.42f), gridTex, new Vector2(GroundSize / 2f, GroundSize / 2f));
            var roadMat = MakeMaterial("Asphalt", new Color(0.22f, 0.22f, 0.24f));
            var paintMat = MakeMaterial("RoadPaint", new Color(0.95f, 0.95f, 0.92f));
            var coneMat = MakeMaterial("Cone", new Color(1f, 0.42f, 0.05f), smoothness: 0.4f);
            var trunkMat = MakeMaterial("Trunk", new Color(0.36f, 0.27f, 0.18f));
            var leafMat = MakeMaterial("Leaves", new Color(0.24f, 0.45f, 0.18f));
            var roofMat = MakeMaterial("Roof", new Color(0.80f, 0.77f, 0.70f));
            Color[] wallColours =
            {
                new Color(0.95f, 0.79f, 0.75f), new Color(0.97f, 0.89f, 0.63f), new Color(0.75f, 0.88f, 0.91f),
                new Color(0.81f, 0.91f, 0.75f), new Color(0.96f, 0.94f, 0.90f), new Color(0.91f, 0.78f, 0.91f),
            };
            var wallMats = new Material[wallColours.Length];
            for (int i = 0; i < wallColours.Length; i++) wallMats[i] = MakeMaterial("Wall" + i, wallColours[i]);

            // ---- Light and environment ----
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.color = new Color(1f, 0.96f, 0.88f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.66f, 0.74f, 0.86f);
            RenderSettings.ambientEquatorColor = new Color(0.58f, 0.60f, 0.58f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.30f, 0.26f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.80f, 0.86f, 0.92f);
            RenderSettings.fogStartDistance = 70f;
            RenderSettings.fogEndDistance = 380f;

            // ---- Ground ----
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); // 10 m × 10 m
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(GroundSize / 10f, 1f, GroundSize / 10f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;
            ground.isStatic = true;

            // ---- Road along +Z ----
            var roadRoot = new GameObject("Road").transform;
            var road = GameObject.CreatePrimitive(PrimitiveType.Plane);
            road.name = "Asphalt";
            road.transform.SetParent(roadRoot);
            road.transform.position = new Vector3(0f, 0.01f, 0f);
            road.transform.localScale = new Vector3(RoadWidth / 10f, 1f, GroundSize / 10f);
            road.GetComponent<Renderer>().sharedMaterial = roadMat;
            road.isStatic = true;

            // Edge lines (solid) and centre line (dashed: 3 m paint, 3 m gap).
            MakePaint(roadRoot, paintMat, "EdgeLeft", new Vector3(-RoadWidth / 2f + 0.15f, 0.02f, 0f), GroundSize);
            MakePaint(roadRoot, paintMat, "EdgeRight", new Vector3(RoadWidth / 2f - 0.15f, 0.02f, 0f), GroundSize);
            for (float z = -GroundSize / 2f + 1.5f; z < GroundSize / 2f; z += 6f)
                MakePaint(roadRoot, paintMat, "CentreDash", new Vector3(0f, 0.02f, z), 3f);

            // ---- Things beside the road, so the driver can feel the speed ----
            var props = new GameObject("Roadside").transform;
            for (float z = -90f; z <= 90f; z += 15f)
                foreach (float x in new[] { -RoadWidth / 2f - 0.6f, RoadWidth / 2f + 0.6f })
                    MakeCone(props, coneMat, new Vector3(x, 0f, z));

            var rng = new System.Random(7);
            for (int i = 0; i < 44; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float x = side * (12f + (float)rng.NextDouble() * 50f);
                float z = -92f + (i / 2) * 8.5f + (float)rng.NextDouble() * 3f;
                float w = 6f + (float)rng.NextDouble() * 4f, d = 6f + (float)rng.NextDouble() * 4f;
                float h = 3.2f * (1 + rng.Next(3));
                MakeHouse(props, wallMats[rng.Next(wallMats.Length)], roofMat, new Vector3(x, 0f, z), new Vector3(w, h, d));
            }
            for (int i = 0; i < 70; i++)
            {
                float side = rng.Next(2) == 0 ? -1f : 1f;
                float x = side * (6.5f + (float)rng.NextDouble() * 70f);
                float z = -95f + (float)rng.NextDouble() * 190f;
                MakeTree(props, trunkMat, leafMat, new Vector3(x, 0f, z), 0.8f + (float)rng.NextDouble() * 0.6f);
            }

            // ---- The player's car ----
            BuildPlayerCar();

            // ---- Save and register in Build Settings ----
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[SceneBuilder] Built " + ScenePath);
        }

        // ------------------------------------------------------------------
        // Player car: right-hand drive, Unity axes +Z forward, +X right, +Y up.
        // ------------------------------------------------------------------

        static void BuildPlayerCar()
        {
            var dashMat = MakeMaterial("Dashboard", new Color(0.11f, 0.11f, 0.12f), smoothness: 0.25f);
            var trimMat = MakeMaterial("Trim", new Color(0.17f, 0.17f, 0.19f), smoothness: 0.3f);
            var headMat = MakeMaterial("Headliner", new Color(0.78f, 0.76f, 0.72f), smoothness: 0.05f);
            var paintMat = MakeMaterial("CarPaint", new Color(0.78f, 0.10f, 0.09f), smoothness: 0.8f);
            var leatherMat = MakeMaterial("Leather", new Color(0.06f, 0.06f, 0.07f), smoothness: 0.45f);
            var markMat = MakeMaterial("WheelMark", new Color(1f, 0.42f, 0.12f), smoothness: 0.3f);
            var mirrorMat = MakeMaterial("MirrorGlass", new Color(0.55f, 0.62f, 0.70f), smoothness: 0.95f);

            var car = new GameObject("PlayerCar");
            car.transform.position = new Vector3(LaneOffset, 0f, -80f);

            // Body: everything that pitches and rolls with the car (CarFeel moves it).
            var body = new GameObject("Body").transform;
            body.SetParent(car.transform, false);

            // Dashboard
            Box(body, "Dashboard", new Vector3(0f, 0.83f, 0.72f), new Vector3(1.6f, 0.24f, 0.55f), Vector3.zero, dashMat);
            Box(body, "DashTop", new Vector3(0f, 0.96f, 0.80f), new Vector3(1.6f, 0.04f, 0.40f), new Vector3(-6f, 0f, 0f), dashMat);
            var lip = Prim(PrimitiveType.Cylinder, body, "DashLip", new Vector3(0f, 0.89f, 0.60f), new Vector3(0.2f, 0.8f, 0.2f), new Vector3(0f, 0f, 90f), dashMat);
            Box(body, "ClusterHood", new Vector3(0.36f, 1.005f, 0.64f), new Vector3(0.42f, 0.035f, 0.16f), new Vector3(-8f, 0f, 0f), dashMat);
            foreach (float x in new[] { -0.62f, -0.12f, 0.12f, 0.66f })
                Box(body, "Vent", new Vector3(x, 0.95f, 0.47f), new Vector3(0.14f, 0.07f, 0.04f), Vector3.zero, trimMat);

            // Bonnet (slopes down toward the front)
            Box(body, "Bonnet", new Vector3(0f, 0.93f, 1.62f), new Vector3(1.62f, 0.06f, 1.35f), new Vector3(4f, 0f, 0f), paintMat);
            Box(body, "BonnetNose", new Vector3(0f, 0.86f, 2.28f), new Vector3(1.5f, 0.05f, 0.25f), new Vector3(20f, 0f, 0f), paintMat);

            // Roof, pillars, doors
            Box(body, "Roof", new Vector3(0f, 1.45f, -0.12f), new Vector3(1.56f, 0.04f, 0.9f), Vector3.zero, headMat);
            Box(body, "RoofFront", new Vector3(0f, 1.43f, 0.33f), new Vector3(1.56f, 0.06f, 0.12f), Vector3.zero, trimMat);
            foreach (float s in new[] { -1f, 1f })
            {
                Box(body, "Door", new Vector3(s * 0.76f, 0.72f, 0.10f), new Vector3(0.06f, 0.5f, 1.6f), Vector3.zero, trimMat);
                Box(body, "WindowRail", new Vector3(s * 0.76f, 0.98f, 0.10f), new Vector3(0.05f, 0.05f, 0.9f), Vector3.zero, trimMat);
                Box(body, "APillar", new Vector3(s * 0.73f, 1.20f, 0.62f), new Vector3(0.08f, 0.85f, 0.07f), new Vector3(-56f, 0f, 0f), trimMat);
                Box(body, "BPillar", new Vector3(s * 0.76f, 1.20f, -0.50f), new Vector3(0.06f, 0.5f, 0.08f), Vector3.zero, trimMat);
                Box(body, "SideMirror", new Vector3(s * 0.98f, 1.02f, 0.68f), new Vector3(0.22f, 0.13f, 0.12f), new Vector3(0f, s * 12f, 0f), paintMat);
            }

            // Rear-view mirror (working mirrors arrive in Phase 4)
            Box(body, "MirrorHousing", new Vector3(0.02f, 1.34f, 0.66f), new Vector3(0.29f, 0.095f, 0.03f), Vector3.zero, trimMat);
            Box(body, "MirrorGlass", new Vector3(0.02f, 1.34f, 0.645f), new Vector3(0.27f, 0.08f, 0.005f), Vector3.zero, mirrorMat);

            // Steering wheel on a column tilted 24° (top of the wheel leans away from the driver).
            var column = new GameObject("SteeringColumn").transform;
            column.SetParent(body, false);
            column.localPosition = new Vector3(0.36f, 0.86f, 0.40f);
            column.localRotation = Quaternion.Euler(24f, 0f, 0f);
            Box(column, "Column", new Vector3(0f, 0f, 0.14f), new Vector3(0.07f, 0.07f, 0.26f), Vector3.zero, trimMat);

            var wheel = new GameObject("SteeringWheel").transform;
            wheel.SetParent(column, false);
            const float r = 0.18f;
            const int segments = 28;
            for (int i = 0; i < segments; i++)
            {
                float a = i * 360f / segments;
                float rad = a * Mathf.Deg2Rad;
                Box(wheel, "Rim", new Vector3(Mathf.Cos(rad) * r, Mathf.Sin(rad) * r, 0f),
                    new Vector3(2f * Mathf.PI * r / segments * 1.2f, 0.03f, 0.032f), new Vector3(0f, 0f, a + 90f), leatherMat);
            }
            Box(wheel, "SpokeLeft", new Vector3(-0.09f, -0.01f, 0.01f), new Vector3(0.16f, 0.035f, 0.02f), Vector3.zero, trimMat);
            Box(wheel, "SpokeRight", new Vector3(0.09f, -0.01f, 0.01f), new Vector3(0.16f, 0.035f, 0.02f), Vector3.zero, trimMat);
            Box(wheel, "SpokeBottom", new Vector3(0f, -0.09f, 0.01f), new Vector3(0.035f, 0.16f, 0.02f), Vector3.zero, trimMat);
            Prim(PrimitiveType.Cylinder, wheel, "Hub", new Vector3(0f, 0f, 0.01f), new Vector3(0.12f, 0.025f, 0.12f), new Vector3(90f, 0f, 0f), trimMat);
            Box(wheel, "TopMark", new Vector3(0f, r, -0.004f), new Vector3(0.03f, 0.036f, 0.036f), Vector3.zero, markMat);

            // Driver's eyes, right-hand seat
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(body, false);
            camGo.transform.localPosition = new Vector3(0.36f, 1.22f, -0.12f);
            camGo.transform.localRotation = Quaternion.Euler(4f, 0f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Sky;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 400f;
            cam.fieldOfView = 62f;
            camGo.AddComponent<AudioListener>();

            // Behaviour
            car.AddComponent<DriverInput>();
            var controller = car.AddComponent<CarController>();
            controller.SteeringWheel3D = wheel;
            car.AddComponent<EngineAudio>();
            car.AddComponent<CockpitUI>();
            var feel = body.gameObject.AddComponent<CarFeel>();
            feel.Car = controller;

            _ = lip;
        }

        // ------------------------------------------------------------------

        static GameObject Box(Transform parent, string name, Vector3 localPos, Vector3 size, Vector3 euler, Material mat)
            => Prim(PrimitiveType.Cube, parent, name, localPos, size, euler, mat);

        static GameObject Prim(PrimitiveType type, Transform parent, string name, Vector3 localPos, Vector3 scale, Vector3 euler, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static void MakeCone(Transform parent, Material mat, Vector3 pos)
        {
            var c = Prim(PrimitiveType.Cylinder, parent, "Cone", pos + new Vector3(0f, 0.35f, 0f), new Vector3(0.3f, 0.35f, 0.3f), Vector3.zero, mat);
            c.isStatic = true;
        }

        static void MakeHouse(Transform parent, Material wall, Material roof, Vector3 pos, Vector3 size)
        {
            var h = Prim(PrimitiveType.Cube, parent, "House", pos + new Vector3(0f, size.y / 2f, 0f), size, Vector3.zero, wall);
            var t = Prim(PrimitiveType.Cube, parent, "Roof", pos + new Vector3(0f, size.y + 0.1f, 0f), new Vector3(size.x + 0.3f, 0.2f, size.z + 0.3f), Vector3.zero, roof);
            h.isStatic = true;
            t.isStatic = true;
        }

        static void MakeTree(Transform parent, Material trunk, Material leaves, Vector3 pos, float scale)
        {
            var t = Prim(PrimitiveType.Cylinder, parent, "Trunk", pos + new Vector3(0f, 1.3f * scale, 0f), new Vector3(0.3f, 1.3f, 0.3f) * scale, Vector3.zero, trunk);
            var c = Prim(PrimitiveType.Sphere, parent, "Crown", pos + new Vector3(0f, 3.2f * scale, 0f), new Vector3(3f, 2.6f, 3f) * scale, Vector3.zero, leaves);
            t.isStatic = true;
            c.isStatic = true;
        }

        static void MakePaint(Transform parent, Material mat, string name, Vector3 pos, float length)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(0.15f, 0.01f, length);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.isStatic = true;
        }

        static Material MakeMaterial(string name, Color colour, Texture tex = null, Vector2? tiling = null, float smoothness = 0.15f)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                throw new System.Exception("[SceneBuilder] URP Lit shader not found. Is the Universal RP package installed?");

            var mat = new Material(shader);
            mat.SetColor("_BaseColor", colour);
            mat.SetFloat("_Smoothness", smoothness);
            if (tex != null)
            {
                mat.SetTexture("_BaseMap", tex);
                mat.SetTextureScale("_BaseMap", tiling ?? Vector2.one);
            }

            string path = $"{GeneratedFolder}/{name}.mat";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>One 2 m grid cell: light fill with a darker 1-pixel-ish border.</summary>
        static Texture2D MakeGridTexture()
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "GroundGrid" };
            var fill = new Color(1f, 1f, 1f);
            var line = new Color(0.80f, 0.80f, 0.80f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, (x < 2 || y < 2) ? line : fill);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 4;
            tex.Apply(true);

            string path = $"{GeneratedFolder}/GroundGrid.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(tex, path);
            return tex;
        }

        static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + child))
                AssetDatabase.CreateFolder(parent, child);
        }
    }
}
