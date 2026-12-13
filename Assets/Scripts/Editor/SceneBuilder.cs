// SceneBuilder.cs
// Builds Assets/Scenes/TestGround.unity from code, so the scene can be
// rebuilt at any time (also in CI, where nobody opens the editor).
// Menu: Driving > Build Test Scene
//
// Phase 1 content: a 200 m × 200 m practice ground with a grid, a two-lane
// road with Indian-style lane markings (keep left), a box hatchback in the
// left lane, a sun and an orbiting camera.

using DrivingTrainer.Core;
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

        const float GroundSize = 200f;  // metres
        const float RoadWidth = 7f;     // two 3.5 m lanes
        const float LaneOffset = -1.75f; // left lane centre (India drives on the left)

        [MenuItem("Driving/Build Test Scene")]
        public static void BuildTestScene()
        {
            EnsureFolder("Assets", "Scenes");
            EnsureFolder("Assets", "Generated");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---- Materials ----
            var gridTex = MakeGridTexture();
            var groundMat = MakeMaterial("Ground", new Color(0.55f, 0.58f, 0.50f), gridTex, new Vector2(GroundSize / 2f, GroundSize / 2f));
            var roadMat = MakeMaterial("Asphalt", new Color(0.22f, 0.22f, 0.24f));
            var paintMat = MakeMaterial("RoadPaint", new Color(0.95f, 0.95f, 0.92f));
            var bodyMat = MakeMaterial("CarBody", new Color(0.80f, 0.10f, 0.10f), smoothness: 0.6f);
            var glassMat = MakeMaterial("CarGlass", new Color(0.15f, 0.20f, 0.25f), smoothness: 0.9f);
            var tyreMat = MakeMaterial("Tyre", new Color(0.08f, 0.08f, 0.08f));

            // ---- Light and environment ----
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.color = new Color(1f, 0.96f, 0.88f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.60f, 0.68f);
            RenderSettings.fog = false;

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

            // ---- Box hatchback (right-hand drive, in the left lane) ----
            var car = new GameObject("PlayerCar").transform;
            car.position = new Vector3(LaneOffset, 0f, 0f);

            MakeBox(car, "Body", new Vector3(0f, 0.65f, 0f), new Vector3(1.6f, 0.7f, 3.6f), bodyMat, keepCollider: true);
            MakeBox(car, "Cabin", new Vector3(0f, 1.25f, -0.25f), new Vector3(1.45f, 0.55f, 1.9f), glassMat, keepCollider: false);
            float wx = 0.72f, wz = 1.2f;
            MakeWheel(car, "WheelFL", new Vector3(-wx, 0.3f, wz), tyreMat);
            MakeWheel(car, "WheelFR", new Vector3(wx, 0.3f, wz), tyreMat);
            MakeWheel(car, "WheelRL", new Vector3(-wx, 0.3f, -wz), tyreMat);
            MakeWheel(car, "WheelRR", new Vector3(wx, 0.3f, -wz), tyreMat);

            // ---- Camera ----
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.62f, 0.78f, 0.93f);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 400f;
            cam.fieldOfView = 60f;
            camGo.AddComponent<AudioListener>();
            var orbit = camGo.AddComponent<OrbitCamera>();
            orbit.Target = car;
            camGo.transform.position = car.position + new Vector3(0f, 3f, -8f);
            camGo.transform.LookAt(car.position);

            // ---- Save and register in Build Settings ----
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[SceneBuilder] Built " + ScenePath);
        }

        // ------------------------------------------------------------------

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

        static void MakeBox(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        static void MakeWheel(Transform parent, string name, Vector3 localPos, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder); // 1 m wide, 2 m tall
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            go.transform.localScale = new Vector3(0.6f, 0.1f, 0.6f);   // 0.6 m diameter, 0.2 m wide
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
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
            var line = new Color(0.72f, 0.72f, 0.72f);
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
