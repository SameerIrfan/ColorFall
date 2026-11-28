using System;
using System.Collections;
using System.IO;
using Colorfall.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Colorfall.Shell
{
    /// <summary>
    /// Automated screenshots for development and store listings. Active only when the app is launched with
    /// <c>-cfCapture &lt;folder&gt; -cfScript "menu;map;level:12:solve;..."</c>. Never runs in normal play.
    /// </summary>
    public sealed class CaptureDirector : MonoBehaviour
    {
        string outDir;
        string[] steps;
        int scale = 1;

        public static void TryStart(App app)
        {
            var args = Environment.GetCommandLineArgs();
            string dir = null, script = null;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-cfCapture") dir = args[i + 1];
                if (args[i] == "-cfScript") script = args[i + 1];
            }
            if (dir == null) return;
            Directory.CreateDirectory(dir);
            var d = app.gameObject.AddComponent<CaptureDirector>();
            d.outDir = dir;
            d.steps = (script ?? "menu").Split(';');
            int si = Array.IndexOf(args, "-cfScale");
            if (si >= 0 && si + 1 < args.Length) int.TryParse(args[si + 1], out d.scale);
            if (Array.IndexOf(args, "-cfFresh") >= 0) app.Save.Wipe();
            if (Array.IndexOf(args, "-cfUnlockAll") >= 0)
            {
                foreach (var l in Levels.LevelLibrary.All)
                {
                    var r = app.Save.Record(l.levelId, true);
                    r.completed = true; r.stars = 3;
                }
                app.Save.Data.piecesSeen.AddRange(new[] { "Straight", "Corner", "Tee", "Cross", "Splitter", "Mixer", "Reservoir" });
                app.Save.Save();
            }
            d.StartCoroutine(d.Run());
        }

        IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(3f);
            int n = 0;
            foreach (var raw in steps)
            {
                var step = raw.Trim();
                if (step.Length == 0) continue;
                var parts = step.Split(':');
                string name = (n++).ToString("00") + "_" + step.Replace(':', '_');
                switch (parts[0])
                {
                    case "menu":
                        App.I.OpenMenu();
                        yield return WaitScene("Menu", 4.5f);
                        yield return Shot(name);
                        break;
                    case "map":
                        App.I.OpenMenu("map");
                        yield return WaitScene("Menu", 2.5f);
                        yield return Shot(name);
                        break;
                    case "store":
                    case "settings":
                    {
                        var canvas = FindFirstObjectByType<Canvas>();
                        if (parts[0] == "store") UI.StorePopup.Show(canvas.transform); else UI.SettingsPopup.Show(canvas.transform);
                        yield return new WaitForSecondsRealtime(1f);
                        yield return Shot(name);
                        break;
                    }
                    case "level":
                    {
                        int lvl = int.Parse(parts[1]);
                        string mode = parts.Length > 2 ? parts[2] : "empty";
                        App.I.OpenLevel(lvl);
                        yield return WaitScene("Game", 2.5f);
                        var gc = FindFirstObjectByType<GameController>();
                        if (mode == "empty") { yield return Shot(name); break; }
                        if (mode == "partial") { gc.DebugApplySolution(0.5f); yield return new WaitForSecondsRealtime(1f); yield return Shot(name); break; }
                        if (mode == "built") { gc.DebugApplySolution(1f); yield return new WaitForSecondsRealtime(1f); yield return Shot(name); break; }
                        gc.DebugApplySolution(mode == "fail" ? 0.7f : 1f);
                        yield return new WaitForSecondsRealtime(0.8f);
                        gc.DebugPlay();
                        yield return new WaitForSecondsRealtime(1.6f);
                        yield return Shot(name + "_flow");
                        float waited = 0f;
                        while (gc.State == GameState.Simulating && waited < 20f) { waited += Time.unscaledDeltaTime; yield return null; }
                        if (mode != "fail") { yield return new WaitForSecondsRealtime(1.3f); yield return Shot(name + "_restore"); }
                        yield return new WaitForSecondsRealtime(mode == "fail" ? 1.5f : 2.5f);
                        yield return Shot(name + "_result");
                        break;
                    }
                    case "wait":
                        yield return new WaitForSecondsRealtime(float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture));
                        break;
                }
            }
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }

        IEnumerator WaitScene(string scene, float settle)
        {
            float t = 0;
            while (SceneManager.GetActiveScene().name != scene && t < 10f) { t += Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSecondsRealtime(settle);
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var path = Path.Combine(outDir, name + ".png");
            ScreenCapture.CaptureScreenshot(path, Mathf.Max(1, scale));
            yield return new WaitForSecondsRealtime(0.3f);
            Debug.Log("[Capture] " + path);
        }
    }
}
