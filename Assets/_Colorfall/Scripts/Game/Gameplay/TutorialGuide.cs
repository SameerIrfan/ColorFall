using System.Collections.Generic;
using Colorfall.Core;
using Colorfall.Shell;
using Colorfall.UI;
using Colorfall.Visual;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Colorfall.Gameplay
{
    /// <summary>
    /// Interactive tutorial (workflow P5.4) that needs no per-level scripting: it follows the level's recorded
    /// solution and shows the next action with an animated pointer and a one-line caption.
    /// </summary>
    public sealed class TutorialGuide
    {
        readonly GameController game;
        readonly GameHUD hud;
        readonly BoardView view;
        readonly CameraRig rig;
        readonly Board board;
        bool active;
        string id;
        RectTransform pointerRoot;
        Image dot, ring;
        Tween loop;
        HintKind lastKind = HintKind.None;
        Cell lastCell;

        static readonly HashSet<string> Guided = new HashSet<string> { "first_flow", "guided" };

        public TutorialGuide(GameController g, GameHUD h, BoardView v, CameraRig r, Board b)
        {
            game = g; hud = h; view = v; rig = r; board = b;
        }

        public bool Begin(string tutorialId)
        {
            id = tutorialId;
            if (string.IsNullOrEmpty(id) || !Guided.Contains(id)) return false;
            if (App.I.Save.Data.tutorialsSeen.Contains(id + "_" + board.Level.Id)) return false;
            active = true;
            pointerRoot = UIKit.Rect(hud.Canvas.transform, "TutorialPointer");
            UIKit.Stretch(pointerRoot);
            pointerRoot.SetAsLastSibling();
            ring = UIKit.Img(pointerRoot, "ring", new Color(1f, 0.85f, 0.45f, 1f), "ring");
            ring.rectTransform.sizeDelta = new Vector2(170, 170);
            dot = UIKit.Img(pointerRoot, "softdot", new Color(1f, 0.92f, 0.65f, 1f), "dot");
            dot.rectTransform.sizeDelta = new Vector2(110, 110);
            var cg = pointerRoot.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;
            Step();
            return true;
        }

        public void OnBoardChanged() { if (active) Step(); }

        public void OnPlay()
        {
            if (!active) return;
            Hide();
            hud.HideTip();
        }

        public void End()
        {
            if (!active) return;
            active = false;
            Hide();
            hud.HideTip();
            App.I.Save.Data.tutorialsSeen.Add(id + "_" + board.Level.Id);
            App.I.Save.MarkDirty();
            if (pointerRoot) Object.Destroy(pointerRoot.gameObject);
        }

        void Hide()
        {
            loop?.Kill();
            if (pointerRoot) pointerRoot.gameObject.SetActive(false);
            view.Hover(null, false);
        }

        Vector2 CellToCanvas(Cell c, float y = 0.3f)
        {
            var sp = rig.Cam.WorldToScreenPoint(view.CellPos(c) + Vector3.up * y);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(pointerRoot, sp, null, out var lp);
            return lp;
        }

        Vector2 RectToCanvas(RectTransform rt)
        {
            var sp = RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(rt.rect.center));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(pointerRoot, sp, null, out var lp);
            return lp;
        }

        void Step()
        {
            if (!active || pointerRoot == null || board == null) return;
            var h = HintFinder.Find(board);
            if (h.Kind == lastKind && h.Cell == lastCell && h.Kind != HintKind.None) return;
            lastKind = h.Kind;
            lastCell = h.Cell;
            loop?.Kill();
            pointerRoot.gameObject.SetActive(true);
            view.Hover(null, false);
            switch (h.Kind)
            {
                case HintKind.Place:
                {
                    var slot = hud.SlotRect(h.Target.Type);
                    if (slot == null) { Hide(); return; }
                    hud.ShowTip("Drag a " + PieceCatalog.DisplayName(h.Target.Type).ToLower() + " onto the glowing tile");
                    view.Hover(h.Cell, true);
                    var from = RectToCanvas(slot);
                    var to = CellToCanvas(h.Cell);
                    ring.rectTransform.anchoredPosition = to;
                    loop = Tween.Run(1.6f, k =>
                    {
                        if (!dot) return;
                        float m = Mathf.Clamp01((k - 0.1f) / 0.7f);
                        float e = Tween.Evaluate(Ease.InOutCubic, m);
                        dot.rectTransform.anchoredPosition = Vector2.Lerp(from, to, e) + Vector2.up * Mathf.Sin(e * Mathf.PI) * 120f;
                        dot.color = new Color(1f, 0.92f, 0.65f, k < 0.85f ? 1f : (1f - k) / 0.15f);
                        ring.transform.localScale = Vector3.one * (0.8f + 0.3f * Mathf.Sin(k * Mathf.PI * 2f));
                    }, Ease.Linear);
                    loop.Done = () => { lastKind = HintKind.None; Step(); };
                    break;
                }
                case HintKind.Rotate:
                {
                    var selected = game.Input.Selected.HasValue && game.Input.Selected.Value == h.Cell;
                    hud.ShowTip(selected ? "Tap it again to rotate until the openings line up" : "Tap the pipe to select it, then tap again to rotate");
                    var at = CellToCanvas(h.Cell);
                    ring.rectTransform.anchoredPosition = at;
                    dot.rectTransform.anchoredPosition = at;
                    loop = Tween.Run(0.9f, k =>
                    {
                        if (!dot) return;
                        float s = 1f - Mathf.Sin(k * Mathf.PI) * 0.35f;
                        dot.transform.localScale = Vector3.one * s;
                        ring.transform.localScale = Vector3.one * (0.6f + k * 0.6f);
                        ring.color = new Color(1f, 0.85f, 0.45f, 1f - k);
                    }, Ease.Linear);
                    loop.Done = () => { lastKind = HintKind.None; Step(); };
                    break;
                }
                case HintKind.Remove:
                    hud.ShowTip("Drag the extra pipe off the board to return it");
                    ring.rectTransform.anchoredPosition = CellToCanvas(h.Cell);
                    dot.rectTransform.anchoredPosition = CellToCanvas(h.Cell);
                    break;
                default:
                {
                    hud.ShowTip("The path is ready. Press Play to start the flow!");
                    var at = RectToCanvas(hud.PlayRect);
                    ring.rectTransform.anchoredPosition = at;
                    dot.rectTransform.anchoredPosition = at;
                    ring.color = new Color(1f, 0.85f, 0.45f, 1f);
                    loop = Tween.Run(1f, k =>
                    {
                        if (!ring) return;
                        ring.transform.localScale = Vector3.one * (1.2f + k * 1.2f);
                        ring.color = new Color(1f, 0.85f, 0.45f, 1f - k);
                        dot.color = new Color(1f, 0.92f, 0.65f, 0f);
                    }, Ease.OutCubic);
                    loop.Done = () => { lastKind = HintKind.Place; Step(); };
                    break;
                }
            }
        }
    }

    /// <summary>Screen-space labels showing each source's amount and each destination's requirement.</summary>
    public sealed class AmountLabels : MonoBehaviour
    {
        BoardView view;
        CameraRig rig;
        Board board;
        RectTransform root;
        readonly List<(RectTransform rt, Cell cell)> items = new List<(RectTransform, Cell)>();

        public static AmountLabels Create(RectTransform parent, BoardView view, CameraRig rig, Board board)
        {
            var rt = UIKit.Rect(parent, "AmountLabels");
            UIKit.Stretch(rt);
            rt.SetAsFirstSibling();
            var l = rt.gameObject.AddComponent<AmountLabels>();
            l.view = view; l.rig = rig; l.board = board; l.root = rt;
            bool names = App.I != null && App.I.Save.Data.colorblindSymbols;
            foreach (var kv in board.Level.Fixed)
            {
                var p = kv.Value;
                if (p.Type != PieceType.Source && p.Type != PieceType.Destination) continue;
                var item = UIKit.Rect(rt, "Label");
                float w = names ? 230 : 140;
                item.sizeDelta = new Vector2(w, 58);
                UIKit.Stretch(UIKit.Img(item, "pill_rim", new Color(1f, 0.99f, 0.96f, 0.93f), "bg").rectTransform);
                var dot = UIKit.Img(item, "circle", Palette.Liquid(p.Color), "dot");
                UIKit.Place(dot.rectTransform, new Vector2(0, 0.5f), new Vector2(30, 0), new Vector2(40, 40));
                var sym = UIKit.Img(dot.rectTransform, "sym_" + RecipesPopup.SymName(p.Color), Color.white, "sym");
                UIKit.Stretch(sym.rectTransform, 9, 9, 9, 9);
                string text = (p.Type == PieceType.Destination ? "" : "") + p.Amount + (names ? " " + LiquidColorUtil.Name(p.Color) : "");
                var t = UIKit.Text(item, text, 32, Palette.Ink, UIKit.FontHeavy, TextAlignmentOptions.MidlineLeft);
                UIKit.Stretch(t.rectTransform, 56, 8, 0, 0);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                l.items.Add((item, kv.Key));
            }
            return l;
        }

        void LateUpdate()
        {
            if (rig == null || rig.Cam == null) return;
            foreach (var (rt, cell) in items)
            {
                var world = view.CellPos(cell) + new Vector3(0.18f, 0.02f, -0.46f);
                var sp = rig.Cam.WorldToScreenPoint(world);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sp, null, out var lp);
                rt.anchoredPosition = lp;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            }
        }
    }
}
