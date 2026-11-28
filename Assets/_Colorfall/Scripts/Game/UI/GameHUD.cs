using System;
using System.Collections.Generic;
using Colorfall.Core;
using Colorfall.Gameplay;
using Colorfall.Shell;
using Colorfall.Visual;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Colorfall.UI
{
    public enum PlayButtonMode { Play, Fast, Edit }

    /// <summary>Gameplay HUD (GDD 7.3): top bar, inventory, Reset / Play / Hint.</summary>
    public sealed class GameHUD : MonoBehaviour
    {
        public Canvas Canvas { get; private set; }
        public RectTransform Safe { get; private set; }
        public Action OnBack, OnPause, OnReset, OnPlay, OnHint, OnRecipes;

        TextMeshProUGUI title, subtitle, moves;
        Image[] parStars = new Image[3];
        RectTransform inventoryBar, inventoryRow;
        CFButton playBtn, resetBtn, hintBtn;
        TextMeshProUGUI hintBadge;
        RectTransform tip;
        TextMeshProUGUI rotateHint;
        readonly Dictionary<PieceType, InventorySlot> slots = new Dictionary<PieceType, InventorySlot>();
        BoardInput input;

        public const float TopFraction = 0.155f;
        public const float BottomFraction = 0.285f;

        public static GameHUD Create(Transform parent)
        {
            var canvas = UIKit.CreateCanvas("HUD", 10, parent);
            var hud = canvas.gameObject.AddComponent<GameHUD>();
            hud.Canvas = canvas;
            hud.Safe = UIKit.SafeArea(canvas.transform);
            EventSystem.current.pixelDragThreshold = 12;
            return hud;
        }

        public void Build(LevelData lv, int globalNumber, BoardInput input, bool hasRecipes)
        {
            this.input = input;
            var top = UIKit.Rect(Safe, "Top");
            UIKit.HBand(top, 1f, 0, 300, 0, 1f);

            var heading = UIKit.Panel(top, "Level header", false);
            UIKit.Place(heading, new Vector2(0.5f, 1), new Vector2(0, -99), new Vector2(640, 152));
            var back = UIKit.IconButton(top, "home", BtnStyle.Secondary, () => OnBack?.Invoke(), 128);
            UIKit.Place((RectTransform)back.transform, new Vector2(0, 1), new Vector2(100, -96), new Vector2(128, 128));
            var pause = UIKit.IconButton(top, "pause", BtnStyle.Secondary, () => OnPause?.Invoke(), 128);
            UIKit.Place((RectTransform)pause.transform, new Vector2(1, 1), new Vector2(-100, -96), new Vector2(128, 128));
            if (hasRecipes)
            {
                var rec = UIKit.IconButton(top, "drop", BtnStyle.Brass, () => OnRecipes?.Invoke(), 104);
                UIKit.Place((RectTransform)rec.transform, new Vector2(1, 1), new Vector2(-100, -232), new Vector2(104, 104));
            }

            title = UIKit.Title(top, "Level " + globalNumber, 70);
            UIKit.Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -66), new Vector2(640, 90));
            subtitle = UIKit.Text(top, lv.Name, 38, Palette.InkSoft, UIKit.FontUI);
            UIKit.Place(subtitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(640, 56));

            var chip = UIKit.Rect(top, "Moves");
            UIKit.Place(chip, new Vector2(0.5f, 1), new Vector2(0, -200), new Vector2(430, 76));
            UIKit.Stretch(UIKit.Img(chip, "pill_rim", new Color(1, 1, 1, 0.72f), "bg").rectTransform);
            moves = UIKit.Text(chip, "", 36, Palette.Ink, UIKit.FontHeavy, TextAlignmentOptions.MidlineLeft);
            UIKit.Stretch(moves.rectTransform, 34, 150, 0, 0);
            for (int i = 0; i < 3; i++)
            {
                var s = UIKit.Img(chip, "reward_star", Color.white, "star" + i);
                UIKit.Place(s.rectTransform, new Vector2(1, 0.5f), new Vector2(-122 + i * 44, 2), new Vector2(46, 46));
                parStars[i] = s;
            }

            // ---- bottom
            var bottom = UIKit.Rect(Safe, "Bottom");
            UIKit.HBand(bottom, 0f, 0, 560, 0, 0f);

            inventoryBar = UIKit.Rect(bottom, "Inventory");
            UIKit.HBand(inventoryBar, 0f, 205, 230, 30, 0f);
            var invBg = UIKit.Img(inventoryBar, "panel", Color.white, "bg", true);
            UIKit.Stretch(invBg.rectTransform);
            var sh = UIKit.Img(inventoryBar, "shadow", new Color(0.2f, 0.15f, 0.1f, 0.25f), "shadow");
            UIKit.Stretch(sh.rectTransform, -40, -40, -30, -50);
            sh.transform.SetAsFirstSibling();
            inventoryRow = UIKit.Rect(inventoryBar, "Row");
            UIKit.Stretch(inventoryRow, 20, 20, 10, 10);
            var hl = inventoryRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.childAlignment = TextAnchor.MiddleCenter;
            hl.spacing = 18;
            hl.childControlWidth = false;
            hl.childControlHeight = false;
            hl.childForceExpandWidth = false;

            int typeCount = 0;
            foreach (var _ in lv.PlaceableTypesInLevel()) typeCount++;
            Canvas.ForceUpdateCanvases();
            float rowWidth = inventoryRow.rect.width > 10 ? inventoryRow.rect.width : 900f;
            float slotSize = Mathf.Min(180f, (rowWidth - 8f - 18f * (typeCount - 1)) / Mathf.Max(1, typeCount));
            foreach (var t in lv.PlaceableTypesInLevel())
            {
                var slot = InventorySlot.Create(inventoryRow, t, slotSize, input);
                slots[t] = slot;
            }

            var guide = UIKit.Img(bottom, "pill_rim", Palette.Paper.WithAlpha(0.94f), "Control hint");
            UIKit.HBand(guide.rectTransform, 0f, 446, 66, 112, 0f);
            rotateHint = UIKit.Text(guide.transform, "Drag pipes onto the board · tap twice to rotate", 32, Palette.Ink);
            UIKit.Stretch(rotateHint.rectTransform, 18, 18, 0, 0);
            rotateHint.enableAutoSizing = true;
            rotateHint.fontSizeMin = 23;
            rotateHint.fontSizeMax = 32;

            resetBtn = UIKit.IconButton(bottom, "reset", BtnStyle.Secondary, () => OnReset?.Invoke(), 150);
            UIKit.Place((RectTransform)resetBtn.transform, new Vector2(0.5f, 0), new Vector2(-330, 100), new Vector2(150, 150));
            playBtn = UIKit.Button(bottom, "Play", BtnStyle.Primary, () => OnPlay?.Invoke(), "play", 62);
            UIKit.Place((RectTransform)playBtn.transform, new Vector2(0.5f, 0), new Vector2(0, 100), new Vector2(430, 170));
            playBtn.Sound = "ui_play";
            hintBtn = UIKit.IconButton(bottom, "hint", BtnStyle.Brass, () => OnHint?.Invoke(), 150);
            UIKit.Place((RectTransform)hintBtn.transform, new Vector2(0.5f, 0), new Vector2(330, 100), new Vector2(150, 150));
            hintBadge = UIKit.Badge(hintBtn.transform, "0", Palette.Ink, new Vector2(0.86f, 0.86f), 62);
        }

        public bool IsOverInventory(Vector2 screen) =>
            inventoryBar != null && RectTransformUtility.RectangleContainsScreenPoint(inventoryBar, screen, null);

        public void Refresh(Board board, int hintTokens)
        {
            foreach (var kv in slots) kv.Value.SetCount(board.Remaining(kv.Key), board.IsUnlimited(kv.Key));
            int par = board.Level.Par;
            moves.text = "Moves " + board.Moves + " / " + par;
            bool underPar = board.Moves <= par;
            for (int i = 0; i < 3; i++)
                parStars[i].sprite = UIKit.S(i == 0 || underPar ? "reward_star" : "reward_empty");
            hintBadge.text = hintTokens > 0 ? hintTokens.ToString() : "+";
        }

        public void SetPlayMode(PlayButtonMode m)
        {
            switch (m)
            {
                case PlayButtonMode.Play:
                    playBtn.SetLabel("Play");
                    playBtn.Icon.sprite = UIKit.S("icon_play");
                    playBtn.Body.color = Palette.ActionMint;
                    break;
                case PlayButtonMode.Fast:
                    playBtn.SetLabel("Faster");
                    playBtn.Icon.sprite = UIKit.S("icon_fast");
                    playBtn.Body.color = Palette.ActionBlue;
                    break;
                case PlayButtonMode.Edit:
                    playBtn.SetLabel("Rebuild");
                    playBtn.Icon.sprite = UIKit.S("icon_rotate");
                    playBtn.Body.color = Palette.BrassLight;
                    break;
            }
        }

        public void SetBuildControls(bool on)
        {
            var cg = inventoryBar.GetComponent<CanvasGroup>();
            if (cg == null) cg = inventoryBar.gameObject.AddComponent<CanvasGroup>();
            Tween.KillOwner(cg);
            Tween.Fade(cg, on ? 1f : 0.45f, 0.25f);
            cg.blocksRaycasts = on;
            resetBtn.Interactable = on;
            hintBtn.Interactable = on;
        }

        public void PulsePlay()
        {
            Tween.Punch(playBtn.transform, 0.12f, 0.45f);
        }

        public RectTransform PlayRect => (RectTransform)playBtn.transform;
        public RectTransform SlotRect(PieceType t) => slots.TryGetValue(t, out var s) ? (RectTransform)s.transform : null;

        public void SetRotateHintVisible(bool on) { if (rotateHint) rotateHint.transform.parent.gameObject.SetActive(on); }

        /// <summary>Level intro tip banner (data-driven tutorial text); tap to dismiss.</summary>
        public void ShowTip(string text, float seconds = 0f)
        {
            HideTip();
            if (string.IsNullOrEmpty(text)) return;
            SetRotateHintVisible(false);
            tip = UIKit.Rect(Safe, "Tip");
            UIKit.HBand(tip, 0f, 610, 150, 50, 0f);
            UIKit.Stretch(UIKit.Img(tip, "shadow", new Color(0.2f, 0.15f, 0.1f, 0.25f), "sh").rectTransform, -36, -36, -26, -44);
            UIKit.Stretch(UIKit.Img(tip, "panel", Color.white, "bg", true).rectTransform);
            var icon = UIKit.Img(tip, "icon_hint", Palette.Cyan, "icon");
            UIKit.Place(icon.rectTransform, new Vector2(0, 0.5f), new Vector2(78, 0), new Vector2(70, 70));
            var t = UIKit.Text(tip, text, 36, Palette.Ink, UIKit.FontUI, TextAlignmentOptions.MidlineLeft);
            UIKit.Stretch(t.rectTransform, 140, 40, 14, 14);
            t.enableAutoSizing = true;
            t.fontSizeMin = 26;
            t.fontSizeMax = 36;
            var btn = tip.gameObject.AddComponent<CFButton>();
            btn.Visual = tip;
            btn.OnClick = HideTip;
            var cg = tip.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0;
            Tween.Fade(cg, 1, 0.3f, Ease.OutCubic, 0.4f);
            var rt = tip;
            if (seconds > 0) Tween.Delayed(seconds, () => { if (tip == rt) HideTip(); });
        }

        public void HideTip()
        {
            if (tip == null) return;
            var t = tip;
            tip = null;
            SetRotateHintVisible(true);
            var cg = t.GetComponent<CanvasGroup>();
            Tween.Fade(cg, 0, 0.2f, Ease.OutCubic, 0, () => { if (t) Destroy(t.gameObject); });
        }
    }

    /// <summary>One inventory pipe: icon + remaining count. Dragging out of it starts placing a new piece.</summary>
    public sealed class InventorySlot : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        PieceType type;
        BoardInput input;
        TextMeshProUGUI count;
        Image icon;
        CanvasGroup group;
        int lastCount = -99;

        public static InventorySlot Create(Transform parent, PieceType t, float size, BoardInput input)
        {
            var rt = UIKit.Rect(parent, "Slot_" + t);
            rt.sizeDelta = new Vector2(size, size);
            var s = rt.gameObject.AddComponent<InventorySlot>();
            s.type = t;
            s.input = input;
            UIKit.Stretch(UIKit.Img(rt, "circle_rim", Palette.BrassLight, "rim").rectTransform, 6, 6, 6, 6);
            UIKit.Stretch(UIKit.Img(rt, "circle_body", Palette.Paper, "body", true).rectTransform, 12, 12, 12, 12);
            s.icon = UIKit.Img(rt, "piece_" + IconName(t), Color.white, "icon");
            UIKit.Stretch(s.icon.rectTransform, size * 0.14f, size * 0.14f, size * 0.14f, size * 0.14f);
            s.count = UIKit.Badge(rt, "0", Palette.Ink, new Vector2(0.84f, 0.16f), size * 0.36f);
            s.group = rt.gameObject.AddComponent<CanvasGroup>();
            return s;
        }

        public static string IconName(PieceType t)
        {
            switch (t)
            {
                case PieceType.Straight: return "straight";
                case PieceType.Corner: return "corner";
                case PieceType.Tee: return "tee";
                case PieceType.Cross: return "cross";
                case PieceType.Splitter: return "splitter";
                case PieceType.Mixer: return "mixer";
                default: return "reservoir";
            }
        }

        public void SetCount(int n, bool unlimited)
        {
            if (n == lastCount) return;
            bool changed = lastCount != -99;
            lastCount = n;
            count.text = n.ToString();
            count.transform.parent.gameObject.SetActive(!unlimited);
            group.alpha = unlimited || n > 0 ? 1f : 0.42f;
            if (changed) Tween.Punch(transform, 0.1f, 0.25f);
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (input != null) input.BeginNewPiece(type);
        }

        public void OnDrag(PointerEventData e) { }
        public void OnEndDrag(PointerEventData e) { }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.dragging) return;
            App.I?.Overlay.Toast(PieceCatalog.DisplayName(type) + " · drag it onto the board");
            Tween.Punch(transform, 0.08f, 0.25f);
        }
    }
}
