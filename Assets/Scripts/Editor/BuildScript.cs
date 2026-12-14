// BuildScript.cs
// One entry point that GitHub Actions (GameCI) calls to make the APK:
//   -executeMethod DrivingTrainer.EditorTools.BuildScript.BuildAndroid
// It applies the project settings, rebuilds the test scene, then builds.
// Menu: Driving > Build Android APK  (for anyone who does have the editor)
//
// Command-line arguments read (GameCI passes them automatically):
//   -customBuildPath <file.apk or folder>   output location
//   -androidVersionCode <int>               increases with each build
//   -buildVersion <x.y.z>                   shown as the app version

using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DrivingTrainer.EditorTools
{
    public static class BuildScript
    {
        const string DefaultOutput = "Builds/Android/DrivingTrainer.apk";

        /// <summary>
        /// CI pass 1: switch to Android and apply project settings, then quit without building.
        /// Changing "Active Input Handling" only takes effect after the editor restarts; building
        /// in the same session gives "script class layout is incompatible between the editor and
        /// the player". So CI runs this first, then BuildAndroid in a fresh editor.
        /// </summary>
        public static void PrepareProject()
        {
            try
            {
                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                    EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                ProjectSetup.Apply();
                AssetDatabase.SaveAssets();
                Debug.Log("[BuildScript] Project prepared; run BuildAndroid in a new editor session.");
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Fail(e.Message);
            }
        }

        [MenuItem("Driving/Build Android APK")]
        public static void BuildAndroid()
        {
            try
            {
                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                    EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

                ProjectSetup.Apply();
                SceneBuilder.BuildTestScene();

                string version = GetArg("-buildVersion");
                if (!string.IsNullOrEmpty(version) && version != "none")
                    PlayerSettings.bundleVersion = version;
                if (int.TryParse(GetArg("-androidVersionCode"), out int code) && code > 0)
                    PlayerSettings.Android.bundleVersionCode = code;

                EditorUserBuildSettings.buildAppBundle = false; // APK, for installing straight on the phone
                ApplySigning();

                string output = GetArg("-customBuildPath");
                if (string.IsNullOrEmpty(output)) output = DefaultOutput;
                if (!output.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
                    output = Path.Combine(output, "DrivingTrainer.apk");
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));

                var options = new BuildPlayerOptions
                {
                    scenes = new[] { SceneBuilder.ScenePath },
                    locationPathName = output,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None,
                };

                BuildReport report = BuildPipeline.BuildPlayer(options);
                var s = report.summary;
                Debug.Log($"[BuildScript] Result: {s.result}, size {s.totalSize / (1024f * 1024f):F1} MB, " +
                          $"time {s.totalTime}, errors {s.totalErrors}, output {output}");

                if (s.result != BuildResult.Succeeded) Fail("Build did not succeed: " + s.result);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Fail(e.Message);
            }
        }

        /// <summary>
        /// Sign with the project's release key when GameCI passes it (from the ANDROID_KEYSTORE_* /
        /// ANDROID_KEYALIAS_* secrets; GameCI writes the keystore file into the project folder).
        /// Without it (a local editor build) the APK is debug-signed.
        /// </summary>
        static void ApplySigning()
        {
            string name = GetArg("-androidKeystoreName");
            if (string.IsNullOrEmpty(name))
            {
                PlayerSettings.Android.useCustomKeystore = false;
                Debug.LogWarning("[BuildScript] No release keystore given: debug-signed APK (will not install over a release build).");
                return;
            }

            string path = Path.GetFullPath(name);
            if (!File.Exists(path)) throw new Exception("Release keystore file not found: " + path);

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = path;
            PlayerSettings.Android.keystorePass = GetArg("-androidKeystorePass");
            PlayerSettings.Android.keyaliasName = GetArg("-androidKeyaliasName");
            PlayerSettings.Android.keyaliasPass = GetArg("-androidKeyaliasPass");
            Debug.Log($"[BuildScript] Signing with release keystore {Path.GetFileName(path)}, alias {PlayerSettings.Android.keyaliasName}.");
        }

        static void Fail(string message)
        {
            Debug.LogError("[BuildScript] " + message);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }

        static string GetArg(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
