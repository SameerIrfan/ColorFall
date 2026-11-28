using System.Collections.Generic;
using System.IO;
using System.Linq;
using Colorfall.Core;
using Colorfall.Levels;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Colorfall.EditorTools
{
    /// <summary>
    /// Colorfall ▸ Level Editor (workflow P3.7): edit a .cflevel with a live grid preview, validate it with the
    /// gameplay solver, simulate the recorded solution, and play-test it in the Game scene.
    /// </summary>
    public sealed class LevelEditorWindow : EditorWindow
    {
        LevelDefinition level;
        string path;
        string text = "";
        string parseError;
        LevelData data;
        List<string> issues = new List<string>();
        SimResult sim;
        int solutionIndex;
        Vector2 scrollText, scrollRight;

        [MenuItem("Colorfall/Level Editor")]
        public static void Open() => GetWindow<LevelEditorWindow>("Colorfall Levels");

        void OnSelectionChange()
        {
            if (Selection.activeObject is LevelDefinition l) { Load(l); Repaint(); }
        }

        void Load(LevelDefinition l)
        {
            level = l;
            path = AssetDatabase.GetAssetPath(l);
            text = File.ReadAllText(path);
            Reparse();
        }

        void Reparse()
        {
            parseError = null;
            sim = null;
            issues.Clear();
            try
            {
                data = LevelParser.Parse(text, Path.GetFileName(path ?? "level"));
                issues = LevelValidator.Validate(data);
            }
            catch (System.Exception e) { data = null; parseError = e.Message; }
        }

        void OnGUI()
        {
            EditorGUILayout.BeginHorizontal();
            var picked = (LevelDefinition)EditorGUILayout.ObjectField("Level", level, typeof(LevelDefinition), false);
            if (picked != level && picked != null) Load(picked);
            if (GUILayout.Button("New level", GUILayout.Width(90))) CreateNew();
            EditorGUILayout.EndHorizontal();
            if (level == null) { EditorGUILayout.HelpBox("Pick a level asset (Resources/Levels/W1 or W2) or create a new one.", MessageType.Info); return; }

            EditorGUILayout.BeginHorizontal();
            // ---- text
            EditorGUILayout.BeginVertical(GUILayout.Width(position.width * 0.48f));
            scrollText = EditorGUILayout.BeginScrollView(scrollText);
            EditorGUI.BeginChangeCheck();
            var style = new GUIStyle(EditorStyles.textArea) { font = Font.CreateDynamicFontFromOSFont("Consolas", 12), wordWrap = false };
            text = EditorGUILayout.TextArea(text, style, GUILayout.ExpandHeight(true));
            if (EditorGUI.EndChangeCheck()) Reparse();
            EditorGUILayout.EndScrollView();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Save")) { File.WriteAllText(path, text.Replace("\r", "")); AssetDatabase.ImportAsset(path); }
            if (GUILayout.Button("Revert")) Load(level);
            if (GUILayout.Button("Play-test")) PlayTest();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();

            // ---- preview + validation
            EditorGUILayout.BeginVertical();
            scrollRight = EditorGUILayout.BeginScrollView(scrollRight);
            if (parseError != null) EditorGUILayout.HelpBox(parseError, MessageType.Error);
            if (data != null)
            {
                EditorGUILayout.LabelField(data.Name + "  ·  " + data.Width + "×" + data.Height + "  ·  par " + data.Par + " (best " + data.BestSolutionMoves() + ")", EditorStyles.boldLabel);
                if (issues.Count == 0) EditorGUILayout.HelpBox("Valid: every recorded solution wins with 3 stars and hints solve the level.", MessageType.Info);
                foreach (var i in issues) EditorGUILayout.HelpBox(i, MessageType.Warning);
                EditorGUILayout.BeginHorizontal();
                solutionIndex = EditorGUILayout.IntSlider("Solution", solutionIndex, 0, Mathf.Max(0, data.Solutions.Count - 1));
                if (GUILayout.Button("Simulate", GUILayout.Width(80)) && data.Solutions.Count > 0)
                {
                    var b = new Board(data);
                    b.Apply(data.Solutions[solutionIndex]);
                    sim = FlowSolver.Solve(b);
                }
                EditorGUILayout.EndHorizontal();
                DrawGrid();
                if (sim != null)
                {
                    EditorGUILayout.LabelField("Win: " + sim.Win + "   Waste: " + sim.Waste + "/" + sim.TotalEmitted + "   Fails: " + string.Join(", ", sim.Fails));
                    foreach (var n in sim.Ordered)
                        EditorGUILayout.LabelField("  " + n.Cell + " " + n.Piece.Type + "  in " + n.InColor + ":" + n.InAmount + "  out " + n.OutColor + ":" + n.OutAmount + (n.Wasted > 0 ? "  waste " + n.Wasted : "") + (n.Error != FailReason.None ? "  ⚠ " + n.Error : ""));
                }
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        void DrawGrid()
        {
            var b = new Board(data);
            if (data.Solutions.Count > solutionIndex) b.Apply(data.Solutions[solutionIndex]);
            const float cell = 34f;
            var r = GUILayoutUtility.GetRect(data.Width * cell + 8, data.Height * cell + 8);
            for (int y = 0; y < data.Height; y++)
                for (int x = 0; x < data.Width; x++)
                {
                    var c = new Cell(x, y);
                    var rect = new Rect(r.x + 4 + x * cell, r.y + 4 + (data.Height - 1 - y) * cell, cell - 2, cell - 2);
                    var kind = data.KindAt(c);
                    Color bg = kind == CellKind.Rock ? new Color(0.45f, 0.5f, 0.45f) : kind == CellKind.Void ? new Color(0.2f, 0.2f, 0.2f) : new Color(0.92f, 0.9f, 0.86f);
                    var p = b.At(c);
                    if (p != null && (p.Type == PieceType.Source || p.Type == PieceType.Destination)) bg = Visual.Palette.Liquid(p.Color);
                    if (sim != null)
                    {
                        var n = sim.Node(c);
                        if (n != null && n.Error != FailReason.None) bg = new Color(1f, 0.4f, 0.35f);
                    }
                    EditorGUI.DrawRect(rect, bg);
                    if (p != null)
                    {
                        string label = p.Type == PieceType.Source || p.Type == PieceType.Destination ? p.Label : PieceCatalog.Code(p.Type) + "" + PieceCatalog.Canonical(p.Type, p.Rotation);
                        GUI.Label(rect, label, new GUIStyle(EditorStyles.miniBoldLabel) { alignment = TextAnchor.MiddleCenter, normal = { textColor = p.Locked ? Color.black : new Color(0.1f, 0.3f, 0.6f) } });
                    }
                }
        }

        void CreateNew()
        {
            string dir = "Assets/_Colorfall/Resources/Levels/W1";
            string file = EditorUtility.SaveFilePanelInProject("New level", "new_level", "cflevel", "Create a level file", dir);
            if (string.IsNullOrEmpty(file)) return;
            File.WriteAllText(file, "id: new_level\nname: New Level\nworld: 1\nnumber: 99\ninventory: I=* L=*\nS1: cyan 120 E\nD1: cyan 120 W\ngrid:\nS1 .. D1\nsolution:\nS1 I1 D1\n");
            AssetDatabase.ImportAsset(file);
            Load(AssetDatabase.LoadAssetAtPath<LevelDefinition>(file));
        }

        void PlayTest()
        {
            if (data == null) return;
            File.WriteAllText(path, text.Replace("\r", ""));
            AssetDatabase.ImportAsset(path);
            var def = LevelLibrary.All.FirstOrDefault(l => l.world == data.World && l.number == data.Number);
            EditorPrefs.SetInt("Colorfall.PlayTestLevel", def != null ? def.GlobalNumber : 1);
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene("Assets/_Colorfall/Scenes/Game.unity");
                EditorApplication.EnterPlaymode();
            }
        }
    }
}
