using System.IO;
using UnityEditor.Android;
using UnityEngine;

namespace Colorfall.EditorTools
{
    /// <summary>
    /// The Play Games SDK starts itself at app launch through an init provider. Until a Play Games project id is
    /// configured (Window ▸ Google Play Games ▸ Setup), that provider is removed from the final manifest, so a build made
    /// before the Play Console setup can't fail at start-up. Once the id exists the guard does nothing.
    /// </summary>
    public sealed class PlayGamesBuildGuard : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 900;

        public static bool Configured
        {
            get
            {
                var s = GooglePlayGames.PlayGamesSettings.LoadInstance();
                return s != null && !string.IsNullOrEmpty(s.AppId);
            }
        }

        public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
        {
            if (Configured) return;
            var manifest = Path.Combine(unityLibraryPath, "..", "launcher", "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifest)) { Debug.LogWarning("[PlayGamesGuard] launcher manifest not found: " + manifest); return; }
            var xml = File.ReadAllText(manifest);
            if (xml.Contains("PlayGamesInitProvider")) return;
            if (!xml.Contains("xmlns:tools="))
                xml = xml.Replace("<manifest ", "<manifest xmlns:tools=\"http://schemas.android.com/tools\" ");
            const string remove = "\n    <provider android:name=\"com.google.android.gms.games.provider.PlayGamesInitProvider\" tools:node=\"remove\" />";
            int app = xml.IndexOf("<application");
            int close = app >= 0 ? xml.IndexOf('>', app) : -1;
            if (close < 0) { Debug.LogWarning("[PlayGamesGuard] no <application> in launcher manifest"); return; }
            if (xml[close - 1] == '/')
                xml = xml.Substring(0, close - 1) + ">" + remove + "\n  </application>" + xml.Substring(close + 1);
            else
                xml = xml.Insert(close + 1, remove);
            File.WriteAllText(manifest, xml);
            Debug.Log("[PlayGamesGuard] Play Games not configured yet: SDK auto-start removed from this build.");
        }
    }
}
