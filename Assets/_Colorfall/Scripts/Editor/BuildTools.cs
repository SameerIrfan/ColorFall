using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Colorfall.EditorTools
{
    /// <summary>
    /// Build commands (workflow P1.7 / P7.6). Each has a menu item and a batch-mode entry point:
    ///   Unity.exe -batchmode -quit -projectPath D:\Colorfall -executeMethod Colorfall.EditorTools.BuildTools.AndroidDevApk
    /// Signing for release builds reads CF_KEYSTORE, CF_KEYSTORE_PASS, CF_KEY_ALIAS, CF_KEY_PASS from the environment.
    /// </summary>
    public static class BuildTools
    {
        static string[] Scenes => EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        static string Out(string name) { Directory.CreateDirectory("Builds"); return Path.Combine("Builds", name); }

        [MenuItem("Colorfall/Build/Android Dev APK")]
        public static void AndroidDevApk() => BuildAndroid(false, true, "Colorfall-dev.apk");

        [MenuItem("Colorfall/Build/Android Release APK (for testing)")]
        public static void AndroidReleaseApk() => BuildAndroid(false, false, "Colorfall-" + PlayerSettings.bundleVersion + ".apk");

        [MenuItem("Colorfall/Build/Android Release AAB (Google Play)")]
        public static void AndroidReleaseAab() => BuildAndroid(true, false, "Colorfall-" + PlayerSettings.bundleVersion + ".aab");

        [MenuItem("Colorfall/Build/Windows Capture Build")]
        public static void WindowsCapture()
        {
            var opts = new BuildPlayerOptions
            {
                scenes = Scenes,
                locationPathName = Out("Win/Colorfall.exe"),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            };
            Finish(BuildPipeline.BuildPlayer(opts));
        }

        static void BuildAndroid(bool aab, bool development, string file)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = aab;
            EditorUserBuildSettings.development = development;
            PlayerSettings.Android.useCustomKeystore = false;

            if (!development)
            {
                // Auto-increment the version code for every release build
                PlayerSettings.Android.bundleVersionCode = Math.Max(1, PlayerSettings.Android.bundleVersionCode) + (aab ? 1 : 0);
                string ks = Environment.GetEnvironmentVariable("CF_KEYSTORE");
                if (!string.IsNullOrEmpty(ks) && File.Exists(ks))
                {
                    PlayerSettings.Android.useCustomKeystore = true;
                    PlayerSettings.Android.keystoreName = ks;
                    PlayerSettings.Android.keystorePass = Environment.GetEnvironmentVariable("CF_KEYSTORE_PASS");
                    PlayerSettings.Android.keyaliasName = Environment.GetEnvironmentVariable("CF_KEY_ALIAS");
                    PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable("CF_KEY_PASS");
                }
                else if (aab)
                {
                    Debug.LogWarning("[Colorfall] No upload keystore configured (CF_KEYSTORE). The AAB will be debug-signed and Google Play will reject it.");
                }
                UnityEditor.Android.UserBuildSettings.DebugSymbols.level = Unity.Android.Types.DebugSymbolLevel.SymbolTable;
                UnityEditor.Android.UserBuildSettings.DebugSymbols.format = Unity.Android.Types.DebugSymbolFormat.Zip;
            }

            var opts = new BuildPlayerOptions
            {
                scenes = Scenes,
                locationPathName = Out(file),
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = development ? BuildOptions.Development : BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            PlayerSettings.Android.keystorePass = "";
            PlayerSettings.Android.keyaliasPass = "";
            Finish(report);
        }

        static void Finish(BuildReport report)
        {
            var s = report.summary;
            Debug.Log("[Colorfall] Build " + s.result + " → " + s.outputPath + " (" + (s.totalSize / (1024f * 1024f)).ToString("0.0") + " MB, " + s.totalTime + ")");
            if (Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>Batch entry: run the EditMode tests first is handled by the caller script.</summary>
        public static void PrintVersion() => Debug.Log("[Colorfall] " + PlayerSettings.bundleVersion + " (" + PlayerSettings.Android.bundleVersionCode + ")");
    }
}
