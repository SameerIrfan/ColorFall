using System;
using Colorfall.Core;
using Colorfall.Levels;
using Colorfall.Services;
using Colorfall.Shell;
using Colorfall.Visual;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Colorfall.UI
{
    static class Layout
    {
        public static VerticalLayoutGroup Column(RectTransform rt, float spacing = 26f)
        {
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.childAlignment = TextAnchor.UpperCenter;
            v.spacing = spacing;
            v.childControlWidth = true;
            v.childControlHeight = false;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        public static T Sized<T>(T c, float h) where T : Component
        {
            var rt = (RectTransform)c.transform;
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, h);
            var le = c.gameObject.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = h;
            le.minHeight = h;
            return c;
        }

        public static RectTransform Spacer(Transform parent, float h)
        {
            var rt = UIKit.Rect(parent, "Spacer");
            Sized(rt, h);
            return rt;
        }

        public static TextMeshProUGUI Para(Transform parent, string text, float size = 40f, float h = 120f, Color? color = null)
        {
            var t = UIKit.Text(parent, text, size, color ?? Palette.InkSoft);
            Sized(t, h);
            return t;
        }
    }

    // ------------------------------------------------------------------ confirm

    public sealed class ConfirmPopup : Popup
    {
        public static void Show(Transform canvas, string title, string body, string yes, Action onYes, string no = "Cancel", BtnStyle yesStyle = BtnStyle.Primary)
        {
            var p = Open<ConfirmPopup>(canvas, new Vector2(900, 700), title);
            Layout.Column(p.Content);
            Layout.Para(p.Content, body, 42, 160);
            Layout.Sized(UIKit.Button(p.Content, yes, yesStyle, () => { p.Close(); onYes?.Invoke(); }), 150);
            Layout.Sized(UIKit.Button(p.Content, no, BtnStyle.Secondary, p.Close), 130);
        }
    }

    // ------------------------------------------------------------------ pause

    public sealed class PausePopup : Popup
    {
        public static PausePopup Show(Transform canvas, Action resume, Action restart, Action settings, Action map, Action home)
        {
            var p = Open<PausePopup>(canvas, new Vector2(860, 1120), "Paused");
            Layout.Column(p.Content, 28);
            Layout.Sized(UIKit.Button(p.Content, "Resume", BtnStyle.Primary, () => { p.Close(); resume?.Invoke(); }, "play"), 160);
            Layout.Sized(UIKit.Button(p.Content, "Restart level", BtnStyle.Secondary, () => { p.Close(); restart?.Invoke(); }, "reset"), 140);
            Layout.Sized(UIKit.Button(p.Content, "Settings", BtnStyle.Secondary, () => { settings?.Invoke(); }, "settings"), 140);
            Layout.Sized(UIKit.Button(p.Content, "Level map", BtnStyle.Secondary, () => { p.Close(); map?.Invoke(); }, "levels"), 140);
            Layout.Sized(UIKit.Button(p.Content, "Home", BtnStyle.Secondary, () => { p.Close(); home?.Invoke(); }, "home"), 140);
            return p;
        }
    }

    // ------------------------------------------------------------------ victory

    public sealed class VictoryPopup : Popup
    {
        TextMeshProUGUI coinsText;
        CFButton doubleBtn;

        public static VictoryPopup Show(Transform canvas, string levelName, int stars, int moves, int par, int waste, int coins,
            bool canDouble, Action onDouble, Action next, Action replay, Action map, bool hasNext)
        {
            float cardH = 1180 + (canDouble && coins > 0 ? 165 : 0);
            var p = Open<VictoryPopup>(canvas, new Vector2(920, cardH), null);
            var title = UIKit.Title(p.Card, "Restored!", 96);
            UIKit.HBand(title.rectTransform, 1f, -110, 120, 40);
            var sub = UIKit.Text(p.Card, levelName, 42, Palette.InkSoft);
            UIKit.HBand(sub.rectTransform, 1f, -186, 60, 40);

            // Glazed reward stars with a soft halo behind the earned centre.
            var glow = UIKit.Img(p.Card, "glow", Palette.Yellow.WithAlpha(0.52f), "Reward glow");
            UIKit.Place(glow.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -331), new Vector2(560, 320));
            for (int i = 0; i < 3; i++)
            {
                var slot = UIKit.Img(p.Card, "reward_empty", Color.white, "starbg" + i);
                float x = (i - 1) * 210f;
                float y = i == 1 ? -330 : -360;
                float s = i == 1 ? 190 : 160;
                UIKit.Place(slot.rectTransform, new Vector2(0.5f, 1), new Vector2(x, y), new Vector2(s, s));
                if (i < stars)
                {
                    var star = UIKit.Img(p.Card, "reward_star", Color.white, "star" + i);
                    UIKit.Place(star.rectTransform, new Vector2(0.5f, 1), new Vector2(x, y), new Vector2(s, s));
                    star.transform.localScale = Vector3.zero;
                    int idx = i;
                    Tween.Scale(star.transform, Vector3.one, 0.55f, Ease.OutBack, 0.35f + i * 0.28f);
                    Tween.Delayed(0.35f + i * 0.28f, () => App.I?.Audio.Play("star", 0.9f, 0f, 1f + idx * 0.12f));
                }
            }

            string detail = "Moves " + moves + " / par " + par + "   ·   " + (waste == 0 ? "Nothing spilled" : waste + " drops spilled");
            var d = UIKit.Text(p.Card, detail, 36, Palette.InkSoft);
            UIKit.HBand(d.rectTransform, 1f, -500, 56, 40);
            string tipText = stars == 3 ? "Perfect flow!" : stars == 2 ? "Spill nothing for the third star." : "Finish within par for more stars.";
            var tip = UIKit.Text(p.Card, tipText, 34, Palette.BrassInk, UIKit.FontHeavy);
            UIKit.HBand(tip.rectTransform, 1f, -556, 50, 40);

            // coins
            var coinRow = UIKit.Rect(p.Card, "Coins");
            UIKit.Place(coinRow, new Vector2(0.5f, 1), new Vector2(0, -650), new Vector2(420, 100));
            var ci = UIKit.Img(coinRow, "coin", Color.white, "coin");
            UIKit.Place(ci.rectTransform, new Vector2(0, 0.5f), new Vector2(60, 0), new Vector2(92, 92));
            p.coinsText = UIKit.Text(coinRow, "+" + coins, 64, Palette.Ink, UIKit.FontHeavy, TextAlignmentOptions.MidlineLeft);
            UIKit.Stretch(p.coinsText.rectTransform, 130, 0, 0, 0);
            if (coins <= 0) coinRow.gameObject.SetActive(false);

            var col = UIKit.Rect(p.Card, "Buttons");
            UIKit.Stretch(col, 70, 70, 760, 60);
            Layout.Column(col, 24);
            if (hasNext)
                Layout.Sized(UIKit.Button(col, "Next level", BtnStyle.Primary, () => { p.Close(); next?.Invoke(); }, "next"), 160);
            else
                Layout.Sized(UIKit.Button(col, "Level map", BtnStyle.Primary, () => { p.Close(); map?.Invoke(); }, "levels"), 160);
            if (canDouble && coins > 0)
            {
                p.doubleBtn = UIKit.Button(col, "Double coins", BtnStyle.Brass, () => onDouble?.Invoke(), "video", 46);
                Layout.Sized(p.doubleBtn, 140);
            }
            var row = UIKit.Rect(col, "Row");
            Layout.Sized(row, 130);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 24;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = true;
            UIKit.Button(row, "Replay", BtnStyle.Secondary, () => { p.Close(); replay?.Invoke(); }, "reset", 42);
            UIKit.Button(row, "Map", BtnStyle.Secondary, () => { p.Close(); map?.Invoke(); }, "levels", 42);
            return p;
        }

        public void SetCoins(int coins)
        {
            coinsText.text = "+" + coins;
            Tween.Punch(coinsText.transform, 0.25f, 0.4f);
            if (doubleBtn != null) { doubleBtn.Interactable = false; doubleBtn.SetLabel("Coins doubled!"); }
        }
    }

    // ------------------------------------------------------------------ failure

    public sealed class FailPopup : Popup
    {
        public static string Message(FailReason r)
        {
            switch (r)
            {
                case FailReason.Contaminated: return "Two different colours met in a pipe. Only a Mixing Chamber can blend colours.";
                case FailReason.WrongColor: return "A destination received the wrong colour. Follow each colour to its matching symbol.";
                case FailReason.MixerMissingInput: return "A Mixing Chamber needs liquid flowing in from both sides.";
                case FailReason.MixerIncompatible: return "Those two colours don't make a recipe. Tap the drop button to see the recipes.";
                case FailReason.Underfilled: return "A destination didn't get enough liquid. Look for open pipe ends and uneven splits.";
                case FailReason.ExcessiveWaste: return "Too much liquid spilled from open pipe ends.";
                case FailReason.Loop: return "The pipes loop back on themselves. Give the liquid a clear path.";
            }
            return "Not quite. Adjust the pipes and try again.";
        }

        public static FailPopup Show(Transform canvas, FailReason reason, Action retry, Action hint, string hintLabel)
        {
            var p = Open<FailPopup>(canvas, new Vector2(900, 900), "Try another route");
            Layout.Column(p.Content, 26);
            var icon = UIKit.Img(p.Content, "retry_drop", Color.white, "icon");
            Layout.Sized(icon, 110);
            icon.preserveAspect = true;
            Layout.Para(p.Content, Message(reason), 40, 170, Palette.Ink);
            Layout.Sized(UIKit.Button(p.Content, "Adjust pipes", BtnStyle.Primary, () => { p.Close(); retry?.Invoke(); }, "rotate"), 150);
            Layout.Sized(UIKit.Button(p.Content, hintLabel, BtnStyle.Brass, () => { p.Close(); hint?.Invoke(); }, "hint", 44), 130);
            return p;
        }
    }

    // ------------------------------------------------------------------ hint offer

    public sealed class HintPopup : Popup
    {
        public static HintPopup Show(Transform canvas, int coins, int cost, bool canAfford, bool adReady, bool adAllowed, bool extra,
            Action useCoins, Action watchAd, Action openStore)
        {
            var p = Open<HintPopup>(canvas, new Vector2(900, 1000), extra ? "Another hint?" : "Need a hint?");
            p.CloseButton();
            Layout.Column(p.Content, 24);
            var tok = UIKit.Img(p.Content, "hint_token", Color.white, "token");
            tok.preserveAspect = true;
            Layout.Sized(tok, 150);
            Layout.Para(p.Content, "A hint places the next pipe of a working solution for you.", 38, 110);
            if (adAllowed)
            {
                var b = UIKit.Button(p.Content, adReady ? (extra ? "Watch video: extra hint" : "Watch video: free hint") : "Video not available", BtnStyle.Primary, () => { p.Close(); watchAd?.Invoke(); }, "video", 44);
                b.Interactable = adReady;
                Layout.Sized(b, 150);
            }
            var c = UIKit.Button(p.Content, "Use " + cost + " coins", BtnStyle.Brass, () => { p.Close(); useCoins?.Invoke(); }, null, 46);
            c.Interactable = canAfford;
            Layout.Sized(c, 140);
            if (!canAfford)
                Layout.Sized(UIKit.Button(p.Content, "Get coins", BtnStyle.Secondary, () => { p.Close(); openStore?.Invoke(); }, "store", 42), 120);
            return p;
        }
    }

    // ------------------------------------------------------------------ recipes

    public sealed class RecipesPopup : Popup
    {
        public static void Show(Transform canvas, int count = 3)
        {
            count = Mathf.Clamp(count, 1, RecipeBook.EnabledCount);
            var p = Open<RecipesPopup>(canvas, new Vector2(900, 530 + count * 150), "Recipes");
            p.CloseButton();
            Layout.Column(p.Content, count > 3 ? 4 : 30);
            for (int i = 0; i < count; i++)
            {
                var r = RecipeBook.All[i];
                var row = UIKit.Rect(p.Content, "Recipe" + i);
                Layout.Sized(row, 150);
                Drop(row, r.A, -270);
                Op(row, "+", -135);
                Drop(row, r.B, 0);
                Op(row, "=", 135);
                Drop(row, r.Result, 270);
            }
            Layout.Para(p.Content, "Feed equal amounts into both sides of a Mixing Chamber.", 34, 100);
        }

        static void Drop(RectTransform row, LiquidColor c, float x)
        {
            var d = UIKit.Img(row, "icon_drop", Palette.Liquid(c), "drop");
            UIKit.Place(d.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, 14), new Vector2(110, 110));
            var sym = UIKit.Img(d.rectTransform, "sym_" + SymName(c), Color.white, "sym");
            UIKit.Place(sym.rectTransform, new Vector2(0.5f, 0.42f), Vector2.zero, new Vector2(42, 42));
            var t = UIKit.Text(row, LiquidColorUtil.Name(c), 28, Palette.InkSoft, UIKit.FontHeavy);
            UIKit.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, -60), new Vector2(180, 40));
        }

        static void Op(RectTransform row, string s, float x)
        {
            var t = UIKit.Text(row, s, 70, Palette.Brass, UIKit.FontHeavy);
            UIKit.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, 14), new Vector2(80, 100));
        }

        public static string SymName(LiquidColor c)
        {
            switch (Palette.SymbolOf(c))
            {
                case Palette.Symbol.Circle: return "circle";
                case Palette.Symbol.Triangle: return "triangle";
                case Palette.Symbol.Square: return "square";
                case Palette.Symbol.Diamond: return "diamond";
                case Palette.Symbol.Plus: return "plus";
                case Palette.Symbol.Hexagon: return "hexagon";
                case Palette.Symbol.Star: return "star";
                default: return "drop";
            }
        }
    }

    // ------------------------------------------------------------------ new piece card

    public sealed class NewPiecePopup : Popup
    {
        public static string Blurb(PieceType t)
        {
            switch (t)
            {
                case PieceType.Straight: return "Carries liquid straight across a tile.";
                case PieceType.Corner: return "Turns the flow by 90°. Tap it twice to rotate.";
                case PieceType.Tee: return "Joins three directions. It splits flow evenly, or merges two streams of the same colour.";
                case PieceType.Cross: return "Connects all four sides. Liquid leaves through every other opening.";
                case PieceType.Splitter: return "Divides one stream into two equal halves. Liquid enters at the arrow.";
                case PieceType.Mixer: return "Blends two colours into a new one. Feed it from both sides.";
                case PieceType.Reservoir: return "Collects liquid, then releases up to its capacity. Anything beyond that overflows.";
            }
            return "";
        }

        public static void Show(Transform canvas, PieceType t, Action closed)
        {
            var p = Open<NewPiecePopup>(canvas, new Vector2(880, 1000), "New piece!");
            p.Closed = closed;
            Layout.Column(p.Content, 22);
            var icon = UIKit.Img(p.Content, "piece_" + InventorySlot.IconName(t), Color.white, "icon");
            icon.preserveAspect = true;
            Layout.Sized(icon, 260);
            Tween.Punch(icon.transform, 0.12f, 0.6f);
            var name = UIKit.Text(p.Content, PieceCatalog.DisplayName(t), 56, Palette.Ink, UIKit.FontHeavy);
            Layout.Sized(name, 80);
            Layout.Para(p.Content, Blurb(t), 38, 150);
            Layout.Sized(UIKit.Button(p.Content, "Got it", BtnStyle.Primary, p.Close, "check"), 150);
        }
    }

    // ------------------------------------------------------------------ google play games

    public sealed class PlayGamesPopup : Popup
    {
        public static void Show(Transform canvas)
        {
            var app = App.I;
            var games = app.Games;
            var p = Open<PlayGamesPopup>(canvas, new Vector2(900, 1060), "Play Games");
            p.CloseButton();
            Layout.Column(p.Content, 24);
            var icon = UIKit.Img(p.Content, "icon_games", Palette.Brass, "icon");
            icon.preserveAspect = true;
            Layout.Sized(icon, 120);
            var who = UIKit.Text(p.Content, "Signed in as " + games.PlayerName, 42, Palette.Ink, UIKit.FontHeavy);
            Layout.Sized(who, 70);
            Layout.Para(p.Content, "Your progress is backed up to your Google account automatically.", 34, 96);
            Layout.Sized(UIKit.Button(p.Content, "Achievements", BtnStyle.Primary, () => games.Service.ShowAchievements(), "trophy", 46), 140);
            Layout.Sized(UIKit.Button(p.Content, "Leaderboard", BtnStyle.Brass, () => games.Service.ShowLeaderboard(), "podium", 46), 140);
            CFButton sync = null;
            sync = UIKit.Button(p.Content, "Sync now", BtnStyle.Secondary, () =>
            {
                sync.Interactable = false;
                games.SyncNow(ok =>
                {
                    app.Overlay.Toast(ok ? "Progress synced" : "Couldn't reach Google Play right now");
                    if (sync) sync.Interactable = true;
                });
            }, "cloud", 42);
            Layout.Sized(sync, 130);
        }
    }

    // ------------------------------------------------------------------ world unlocked

    public sealed class WorldUnlockedPopup : Popup
    {
        public static void Show(Transform canvas, string worldName, string subtitle, Action go, Action later)
        {
            var p = Open<WorldUnlockedPopup>(canvas, new Vector2(900, 1020), "New world!");
            Layout.Column(p.Content, 22);
            var world = Array.Find(LevelLibrary.Worlds, w => w.Name == worldName);
            var icon = world != null
                ? UIKit.Img(p.Content, "world_badge_" + world.Index, Color.white, "World illustration")
                : UIKit.Img(p.Content, "icon_trophy", Palette.BrassInk, "icon");
            Layout.Sized(icon, 210);
            var n = UIKit.Title(p.Content, worldName, 64);
            Layout.Sized(n, 90);
            Layout.Para(p.Content, subtitle, 38, 80);
            Layout.Sized(UIKit.Button(p.Content, "Let's go", BtnStyle.Primary, () => { p.Close(); go?.Invoke(); }, "next"), 150);
            Layout.Sized(UIKit.Button(p.Content, "Later", BtnStyle.Secondary, () => { p.Close(); later?.Invoke(); }), 120);
        }
    }
}
