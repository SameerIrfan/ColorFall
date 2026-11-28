using System.Collections.Generic;
using Colorfall.Core;
using Colorfall.Visual;
using UnityEngine;

namespace Colorfall.Gameplay
{
    /// <summary>Keeps the 3D pieces in sync with the <see cref="Board"/> and shows build-mode feedback.</summary>
    public sealed class BoardView : MonoBehaviour
    {
        public LevelData Level { get; private set; }
        public WorldTheme Theme { get; private set; }
        public EnvironmentView Environment { get; private set; }

        readonly Dictionary<Cell, PieceView> views = new Dictionary<Cell, PieceView>();
        readonly Dictionary<PieceInstance, PieceView> byPiece = new Dictionary<PieceInstance, PieceView>();
        readonly Dictionary<PieceView, int> lastRotation = new Dictionary<PieceView, int>();
        readonly Dictionary<long, bool> connectedBefore = new Dictionary<long, bool>();
        readonly List<GameObject> highlights = new List<GameObject>();
        Transform piecesRoot;
        Transform selection;
        Transform hover;
        MeshRenderer hoverRenderer;

        public void Build(LevelData lv, WorldTheme theme, int seed)
        {
            Level = lv;
            Theme = theme;
            Environment = EnvironmentBuilder.Build(lv, theme, transform, seed);
            piecesRoot = new GameObject("Pieces").transform;
            piecesRoot.SetParent(transform, false);

            selection = MakeRing("Selection", new Color(1f, 0.86f, 0.5f, 0.9f), 0.42f, 0.03f, 0.4f).transform;
            selection.gameObject.SetActive(false);
            var hoverGo = new GameObject("Hover");
            hoverGo.transform.SetParent(transform, false);
            hoverGo.AddComponent<MeshFilter>().sharedMesh = MeshKit.Cached("hover_quad", () =>
            {
                var b = new MeshBuilder();
                MeshKit.RoundedBox(b, Vector3.zero, new Vector3(0.9f, 0.01f, 0.9f), 0.004f, 1);
                return b;
            });
            hoverRenderer = hoverGo.AddComponent<MeshRenderer>();
            hoverRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            hover = hoverGo.transform;
            hoverGo.SetActive(false);
        }

        GameObject MakeRing(string name, Color c, float R, float r, float pulse)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = MeshKit.Cached("ring_" + R + "_" + r, () =>
            {
                var b = new MeshBuilder();
                MeshKit.Torus(b, Vector3.zero, Quaternion.identity, R, r, 32, 6);
                return b;
            });
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mats.Unlit(c, true, pulse);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        public Vector3 CellPos(Cell c) => transform.TransformPoint(EnvironmentBuilder.CellPos(Level, c));

        public bool TryCellAt(Vector3 world, out Cell cell)
        {
            var local = transform.InverseTransformPoint(world);
            int x = Mathf.RoundToInt(local.x + (Level.Width - 1) * 0.5f);
            int y = Mathf.RoundToInt(local.z + (Level.Height - 1) * 0.5f);
            cell = new Cell(x, y);
            return Level.InBounds(cell);
        }

        public PieceView ViewAt(Cell c) => views.TryGetValue(c, out var v) ? v : null;

        public IEnumerable<PieceView> AllViews => views.Values;

        /// <summary>Create/move/rotate/destroy views to match the board. Animates changes.</summary>
        public void Sync(Board board, bool animate = true)
        {
            var seen = new HashSet<PieceInstance>();
            var newViews = new Dictionary<Cell, PieceView>();
            foreach (var kv in board.AllPieces())
            {
                var p = kv.Value;
                if (p.Type == PieceType.Blocker) continue;
                seen.Add(p);
                if (!byPiece.TryGetValue(p, out var v))
                {
                    v = PieceBuilder.Build(p, Theme, piecesRoot);
                    v.transform.position = CellPos(kv.Key);
                    byPiece[p] = v;
                    lastRotation[v] = p.Rotation;
                    if (animate && p.PlayerPlaced)
                    {
                        v.transform.localScale = Vector3.one * 0.6f;
                        Tween.Scale(v.transform, Vector3.one, 0.35f, Ease.OutBack);
                    }
                }
                else
                {
                    var target = CellPos(kv.Key);
                    if ((v.transform.position - target).sqrMagnitude > 0.0001f)
                    {
                        if (animate) Tween.Move(v.transform, transform.InverseTransformPoint(target) + Vector3.zero, 0.2f, Ease.OutCubic);
                        else v.transform.position = target;
                    }
                    if (lastRotation[v] != p.Rotation)
                    {
                        v.SetRotation(p.Rotation, animate);
                        lastRotation[v] = p.Rotation;
                    }
                }
                newViews[kv.Key] = v;
            }
            // Remove views for pieces that left the board
            var dead = new List<PieceInstance>();
            foreach (var kv in byPiece) if (!seen.Contains(kv.Key)) dead.Add(kv.Key);
            foreach (var p in dead)
            {
                var v = byPiece[p];
                byPiece.Remove(p);
                lastRotation.Remove(v);
                if (animate)
                {
                    Tween.KillOwner(v.transform);
                    Tween.Scale(v.transform, Vector3.zero, 0.18f, Ease.InCubic);
                    Destroy(v.gameObject, 0.2f);
                }
                else Destroy(v.gameObject);
            }
            views.Clear();
            foreach (var kv in newViews) views[kv.Key] = kv.Value;
        }

        /// <summary>Port feedback in build mode: open ends glow, bad pairs turn red, new connections sparkle.</summary>
        public void UpdatePortMarkers(Board board, bool show, FxPool fx)
        {
            foreach (var kv in views)
            {
                var cell = kv.Key;
                var v = kv.Value;
                var p = v.Piece;
                foreach (var d in DirUtil.All)
                {
                    var port = p.Port(d);
                    if (port == PortKind.None) continue;
                    var n = board.At(cell.Step(d));
                    var np = n != null ? n.Port(d.Opposite()) : PortKind.None;
                    bool connected = np != PortKind.None && Compatible(port, np);
                    bool bad = np != PortKind.None && !connected;
                    PortMarkerState s = !show ? PortMarkerState.Hidden : bad ? PortMarkerState.Bad : connected ? PortMarkerState.Connected : PortMarkerState.Open;
                    if (port == PortKind.In && s == PortMarkerState.Open && (p.Type == PieceType.Destination)) s = PortMarkerState.Open;
                    v.SetPortMarkerWorld(d, s);

                    long key = ((long)Level.Index(cell) << 3) | (long)d;
                    connectedBefore.TryGetValue(key, out bool was);
                    if (connected && !was && show && fx != null)
                    {
                        // sparkle once per new connection (only from one side)
                        if ((int)d < 2) fx.Sparkle(CellPos(cell) + new Vector3(d.Dx() * 0.5f, PieceBuilder.PipeY, d.Dy() * 0.5f), new Color(1f, 0.92f, 0.7f), 10);
                    }
                    connectedBefore[key] = connected;
                }
            }
        }

        static bool Compatible(PortKind a, PortKind b)
        {
            bool ab = (a == PortKind.Out || a == PortKind.Passive) && (b == PortKind.In || b == PortKind.Passive);
            bool ba = (b == PortKind.Out || b == PortKind.Passive) && (a == PortKind.In || a == PortKind.Passive);
            return ab || ba;
        }

        public void HideMarkers()
        {
            foreach (var v in views.Values) v.HideAllMarkers();
        }

        public void ResetLiquid()
        {
            foreach (var v in views.Values) v.ResetLiquid();
        }

        // ---------------------------------------------------------------- selection / hover / highlights

        public void Select(Cell? c)
        {
            if (c == null) { selection.gameObject.SetActive(false); return; }
            selection.gameObject.SetActive(true);
            selection.position = CellPos(c.Value) + new Vector3(0, 0.015f, 0);
            selection.localScale = Vector3.one * 0.8f;
            Tween.KillOwner(selection);
            Tween.Scale(selection, Vector3.one, 0.25f, Ease.OutBack);
        }

        public void Hover(Cell? c, bool valid)
        {
            if (c == null) { hover.gameObject.SetActive(false); return; }
            hover.gameObject.SetActive(true);
            hover.position = CellPos(c.Value) + new Vector3(0, 0.012f, 0);
            hoverRenderer.sharedMaterial = valid ? Mats.Unlit(new Color(0.55f, 0.95f, 1f, 0.45f), true, 0.3f) : Mats.Unlit(new Color(1f, 0.35f, 0.3f, 0.5f), true, 0.3f);
        }

        public void HighlightErrors(IEnumerable<Cell> cells)
        {
            ClearHighlights();
            foreach (var c in cells)
            {
                var g = MakeRing("Error", new Color(1f, 0.32f, 0.28f, 1f), 0.4f, 0.045f, 0.6f);
                g.transform.position = CellPos(c) + new Vector3(0, 0.02f, 0);
                highlights.Add(g);
                if (views.TryGetValue(c, out var v)) Tween.Shake(v.transform, 0.05f, 0.45f);
            }
        }

        public void ClearHighlights()
        {
            foreach (var g in highlights) if (g) Destroy(g);
            highlights.Clear();
        }

        /// <summary>A glowing marker that shows where a hint placed/rotated a piece.</summary>
        public void HintGlow(Cell c)
        {
            var g = MakeRing("Hint", new Color(0.5f, 1f, 0.95f, 1f), 0.44f, 0.05f, 0.7f);
            g.transform.position = CellPos(c) + new Vector3(0, 0.02f, 0);
            g.transform.localScale = Vector3.one * 1.6f;
            Tween.Scale(g.transform, Vector3.one, 0.5f, Ease.OutBack);
            Destroy(g, 2.6f);
        }
    }
}
