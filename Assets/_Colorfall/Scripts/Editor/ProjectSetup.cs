using System.IO;
using System.Linq;
using Colorfall.Visual;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Colorfall.EditorTools
{
    /// <summary>
    /// Workflow P1.3/P1.6: one command that puts the project into its known-good state.
    /// Safe to run repeatedly. Batch mode: -executeMethod Colorfall.EditorTools.ProjectSetup.ApplyBatch
    /// </summary>
    public static class ProjectSetup
    {
        public const string CompanyName = "Colorfall Studio";
        public const string ProductName = "Colorfall";
        /// <summary>Permanent once uploaded to Play. Change here before the first upload if you want another.</summary>
        public const string PackageName = "com.colorfallstudio.colorfall";

        const string Root = "Assets/_Colorfall";

        [MenuItem("Colorfall/Setup/Apply Project Settings")]
        public static void Apply()
        {
            ApplyPlayerSettings();
            EnsureTmpEssentials();
            EnsureShaderSet();
            EnsureFonts();
            EnsureScenes();
            EnsureAdMobSettings();
            EnsureIcons();
            AssetDatabase.SaveAssets();
            Debug.Log("[Colorfall] Project settings applied.");
        }

        public static void ApplyBatch()
        {
            try { Apply(); EditorApplication.Exit(0); }
            catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageName);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, PackageName);
            if (string.IsNullOrEmpty(PlayerSettings.bundleVersion) || PlayerSettings.bundleVersion == "0.1" || PlayerSettings.bundleVersion == "1.0")
                PlayerSettings.bundleVersion = "1.0.0";

            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.GameActivity;
            PlayerSettings.Android.optimizedFramePacing = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);
            PlayerSettings.gcIncremental = true;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.muteOtherAudioSources = false;
            PlayerSettings.runInBackground = false;

            // Windows build is only used for automated screenshots of the portrait UI.
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 1170;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);

            // New Input System only
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (ps != null)
            {
                var so = new SerializedObject(ps);
                var p = so.FindProperty("activeInputHandler");
                if (p != null) { p.intValue = 1; so.ApplyModifiedPropertiesWithoutUndo(); }
            }

            EditorSettings.serializationMode = SerializationMode.ForceText;
            VersionControlSettings.mode = "Visible Meta Files";
        }

        static void EnsureTmpEssentials()
        {
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length > 0) return;
            string pkg = Path.GetFullPath("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage");
            if (File.Exists(pkg))
            {
                AssetDatabase.ImportPackage(pkg, false);
                AssetDatabase.Refresh();
                Debug.Log("[Colorfall] Imported TMP Essential Resources");
            }
            else Debug.LogWarning("[Colorfall] TMP Essential Resources package not found at " + pkg);
        }

        static void EnsureShaderSet()
        {
            string path = Root + "/Resources/CFShaderSet.asset";
            var set = AssetDatabase.LoadAssetAtPath<CFShaderSet>(path);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<CFShaderSet>();
                AssetDatabase.CreateAsset(set, path);
            }
            set.ceramic = Shader.Find("Colorfall/Ceramic");
            set.glass = Shader.Find("Colorfall/Glass");
            set.liquid = Shader.Find("Colorfall/Liquid");
            set.background = Shader.Find("Colorfall/Background");
            set.particle = Shader.Find("Colorfall/Particle");
            set.unlit = Shader.Find("Colorfall/Unlit");
            EditorUtility.SetDirty(set);
            if (set.ceramic == null || set.glass == null || set.liquid == null || set.background == null || set.particle == null || set.unlit == null)
                Debug.LogError("[Colorfall] One or more Colorfall shaders failed to load");
        }

        static void EnsureFonts()
        {
            MakeFont("Nunito-Bold", "UI");
            MakeFont("Nunito-Black", "UIHeavy");
            MakeFont("Fraunces-SemiBold", "Title");
        }

        static void MakeFont(string ttfName, string assetName)
        {
            string dir = Root + "/Resources/Fonts";
            string path = dir + "/" + assetName + " SDF.asset";
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path) != null) return;
            var font = AssetDatabase.LoadAssetAtPath<Font>(dir + "/" + ttfName + ".ttf");
            if (font == null) { Debug.LogError("[Colorfall] Missing font " + ttfName); return; }
            var fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            fa.name = assetName + " SDF";
            AssetDatabase.CreateAsset(fa, path);
            fa.material.name = fa.name + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            for (int i = 0; i < fa.atlasTextures.Length; i++)
            {
                fa.atlasTextures[i].name = fa.name + " Atlas " + i;
                AssetDatabase.AddObjectToAsset(fa.atlasTextures[i], fa);
            }
            // Pre-warm the common character set so first frames don't hitch.
            fa.TryAddCharacters(" !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~×–—’“”…•★", out _);
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Sets the AdMob Android App ID in the plugin's settings asset. Uses Google's public TEST app ID until
        /// the live ID is filled in (workflow P8.6). The settings class is internal, so reflection is used.
        /// </summary>
        public const string AdMobAndroidAppId = Colorfall.Services.AdsConfig.TestAppId;

        static void EnsureAdMobSettings()
        {
            var type = System.Type.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings, GoogleMobileAds.Editor");
            if (type == null) { Debug.LogWarning("[Colorfall] Google Mobile Ads plugin not found"); return; }
            var load = type.GetMethod("LoadInstance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            var settings = load?.Invoke(null, null) as Object;
            if (settings == null) { Debug.LogWarning("[Colorfall] Could not load GoogleMobileAdsSettings"); return; }
            var prop = type.GetProperty("GoogleMobileAdsAndroidAppId");
            string current = prop?.GetValue(settings) as string;
            string live = new Colorfall.Services.AdsConfig().LiveAppId;
            string target = string.IsNullOrEmpty(live) ? AdMobAndroidAppId : live;
            if (current != target) { prop?.SetValue(settings, target); EditorUtility.SetDirty(settings); }
            Debug.Log("[Colorfall] AdMob Android App ID: " + target);
        }

        static void EnsureIcons()
        {
            const string dir = Root + "/Art/Icon/";
            var legacy = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "icon_legacy.png");
            var round = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "icon_round.png");
            var bg = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "icon_adaptive_bg.png");
            var fg = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "icon_adaptive_fg.png");
            if (legacy == null || bg == null || fg == null) { Debug.LogWarning("[Colorfall] Icons missing; run Tools/art/make_icon.py"); return; }
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { legacy }, IconKind.Application);
            var target = NamedBuildTarget.Android;
            void Fill(PlatformIconKind kind, System.Func<int, Texture2D[]> layers)
            {
                var icons = PlayerSettings.GetPlatformIcons(target, kind);
                for (int i = 0; i < icons.Length; i++) icons[i].SetTextures(layers(icons[i].minLayerCount));
                PlayerSettings.SetPlatformIcons(target, kind, icons);
            }
            Fill(UnityEditor.Android.AndroidPlatformIconKind.Adaptive, n => n >= 2 ? new[] { bg, fg } : new[] { fg });
            Fill(UnityEditor.Android.AndroidPlatformIconKind.Round, n => new[] { round ?? legacy });
            Fill(UnityEditor.Android.AndroidPlatformIconKind.Legacy, n => new[] { legacy });
        }

        static void EnsureScenes()
        {
            string dir = Root + "/Scenes";
            string[] names = { "Boot", "Menu", "Game" };
            string[] components = { "Colorfall.Shell.BootLoader", "Colorfall.Shell.MenuScene", "Colorfall.Shell.GameScene" };
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>();
            for (int i = 0; i < names.Length; i++)
            {
                string path = dir + "/" + names[i] + ".unity";
                if (!File.Exists(path))
                {
                    var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    var go = new GameObject(names[i]);
                    var type = System.Type.GetType(components[i] + ", Colorfall.Game");
                    if (type != null) go.AddComponent(type);
                    else Debug.LogError("[Colorfall] Missing component type " + components[i]);
                    EditorSceneManager.SaveScene(scene, path);
                }
                list.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
