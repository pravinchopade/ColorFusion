using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace ColorFusion.Editor
{
    public static class AndroidBuildHelper
    {
        private const string PackageName = "com.agastyasolutions.colorfusion";
        private const string AppName = "Color Fusion";
        private const string Version = "1.0.0";

        [MenuItem("ColorFusion/Android/1. Configure Player Settings")]
        public static void ConfigureAndroidSettings()
        {
            PlayerSettings.productName = AppName;
            PlayerSettings.companyName = "Agastya Solutions";
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageName);
            PlayerSettings.Android.bundleVersionCode = 2;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.High);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.Android.minifyRelease = true;

            Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ColorIconGenerator.AppIconPath);
            if (iconTex != null)
            {
                PlayerSettings.SetIcons(NamedBuildTarget.Android, new Texture2D[] { iconTex }, IconKind.Application);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[ColorFusion] Android Player Settings configured ({PackageName}, Portrait).");
        }

        [MenuItem("ColorFusion/Android/2. Build Android APK")]
        public static string BuildAndroidAPK()
        {
            GameSceneBuilder.BuildGameScene();
            ConfigureAndroidSettings();

            bool prevCustomKeystore = PlayerSettings.Android.useCustomKeystore;
            if (prevCustomKeystore && string.IsNullOrEmpty(PlayerSettings.Android.keystorePass))
            {
                string envPass = System.Environment.GetEnvironmentVariable("CF_KEYSTORE_PASS");
                if (!string.IsNullOrEmpty(envPass))
                {
                    PlayerSettings.Android.keystorePass = envPass;
                    PlayerSettings.Android.keyaliasPass = System.Environment.GetEnvironmentVariable("CF_KEYALIAS_PASS") ?? envPass;
                }
                else
                {
                    Debug.LogWarning("[ColorFusion] No keystore password in batchmode; using debug signing key for local APK.");
                    PlayerSettings.Android.useCustomKeystore = false;
                }
            }

            string buildDir = Path.Combine(Directory.GetCurrentDirectory(), "Builds", "Android");
            Directory.CreateDirectory(buildDir);

            EditorUserBuildSettings.buildAppBundle = false;
            string apkPath = Path.Combine(buildDir, "ColorFusion.apk");

            var options = new BuildPlayerOptions
            {
                scenes = new[] { GameSceneBuilder.ScenePath },
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            PlayerSettings.Android.useCustomKeystore = prevCustomKeystore;
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[ColorFusion] APK Build succeeded: {apkPath}");
                return apkPath;
            }

            Debug.LogError($"[ColorFusion] Build failed with {report.summary.totalErrors} errors.");
            return null;
        }

        [MenuItem("ColorFusion/Android/3. Build Play Store AAB (App Bundle)")]
        public static string BuildPlayStoreAAB()
        {
            GameSceneBuilder.BuildGameScene();
            ConfigureAndroidSettings();

            string envPass = System.Environment.GetEnvironmentVariable("CF_KEYSTORE_PASS");
            if (!string.IsNullOrEmpty(envPass))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystorePass = envPass;
                PlayerSettings.Android.keyaliasPass = System.Environment.GetEnvironmentVariable("CF_KEYALIAS_PASS") ?? envPass;
            }
            else if (Application.isBatchMode && PlayerSettings.Android.useCustomKeystore && string.IsNullOrEmpty(PlayerSettings.Android.keystorePass))
            {
                Debug.LogError("[ColorFusion] Keystore password required for Play Store AAB. Set CF_KEYSTORE_PASS.");
                return null;
            }

            string buildDir = Path.Combine(Directory.GetCurrentDirectory(), "Builds", "Android");
            Directory.CreateDirectory(buildDir);

            EditorUserBuildSettings.buildAppBundle = true;
            string aabPath = Path.Combine(buildDir, "ColorFusion.aab");

            var options = new BuildPlayerOptions
            {
                scenes = new[] { GameSceneBuilder.ScenePath },
                locationPathName = aabPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[ColorFusion] AAB Build succeeded: {aabPath}");
                return aabPath;
            }

            Debug.LogError($"[ColorFusion] AAB Build failed with {report.summary.totalErrors} errors.");
            return null;
        }
    }
}
