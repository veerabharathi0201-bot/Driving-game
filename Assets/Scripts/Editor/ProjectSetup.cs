// ProjectSetup.cs
// Applies every project setting from code, so nobody has to click through
// Project Settings by hand. Safe to run many times.
// Menu: Driving > Apply Project Settings   (also called by BuildScript in CI)

using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DrivingTrainer.EditorTools
{
    public static class ProjectSetup
    {
        public const string PackageName = "com.veera.drivingtrainer";
        public const string ProductName = "Driving Trainer";
        public const string CompanyName = "Veera";

        const string SettingsFolder = "Assets/Settings";
        const string UrpAssetPath = SettingsFolder + "/MobileURP.asset";
        const string RendererPath = SettingsFolder + "/MobileURP_Renderer.asset";

        [MenuItem("Driving/Apply Project Settings")]
        public static void Apply()
        {
            ApplyPlayerSettings();
            ApplyRenderPipeline();
            ApplyInputHandling();
            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectSetup] Project settings applied.");
        }

        static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;

            var android = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, PackageName);
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;

            // Landscape only (both directions, so the phone can be flipped).
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            PlayerSettings.colorSpace = ColorSpace.Linear;
        }

        static void ApplyRenderPipeline()
        {
            if (!AssetDatabase.IsValidFolder(SettingsFolder))
                AssetDatabase.CreateFolder("Assets", "Settings");

            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (urp == null)
            {
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
                if (renderer == null)
                {
                    renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(renderer, RendererPath);
                }
                urp = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(urp, UrpAssetPath);
            }

            // Mobile-friendly defaults. Phase 6 adds Low/Medium/High presets.
            urp.renderScale = 1f;
            urp.msaaSampleCount = 2;
            urp.supportsHDR = false;
            urp.shadowDistance = 60f;
            EditorUtility.SetDirty(urp);

            GraphicsSettings.defaultRenderPipeline = urp;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = null;   // use the default URP asset above
            }
            QualitySettings.SetQualityLevel(current, false);
        }

        /// <summary>Enable both the Input System package and the old Input Manager.</summary>
        static void ApplyInputHandling()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var prop = so.FindProperty("activeInputHandler");
            if (prop != null && prop.intValue != 2)
            {
                prop.intValue = 2; // 0 = old, 1 = new, 2 = both
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
