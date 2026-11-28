using System.Collections.Generic;
using System.Linq;
using Colorfall.Core;
using Colorfall.Gameplay;
using Colorfall.Levels;
using Colorfall.Shell;
using Colorfall.UI;
using Colorfall.Visual;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Colorfall.Menu
{
    /// <summary>Main menu (GDD 7.1) with a living diorama behind it, and the level map (GDD 7.2).</summary>
    public sealed class MenuController : MonoBehaviour
    {
        App app;
        Canvas canvas;
        RectTransform safe;
        RectTransform home, map;
        CameraRig rig;
        BoardView view;
        LiquidAnimator anim;
        FxPool fx;
        Board showcase;
        TextMeshProUGUI coinLabel, hintLabel;

        const string ShowcaseGarden = @"
id: showcase
world: 1
number: 99
inventory: I=* L=* M=* Y=*
S1: cyan 120 E
S2: yellow 120 W
D1: green 120 S
D2: green 120 S
grid:
.. D1 .. D2 ..
.. .. .. .. ..
.. .. .. .. ..
S1 .. .. .. S2
solution:
.. D1 .. D2 ..
.. I0 .. I0 ..
.. L0 Y0 L3 ..
S1 I1 M0 I1 S2
";
        void Start()
        {
            app = App.Ensure();
            canvas = UIKit.CreateCanvas("MenuUI", 10, transform);
            safe = UIKit.SafeArea(canvas.transform);
            BuildShowcase();
            BuildHome();
            if (app.PendingMenuScreen == "map") ShowMap(false);
            app.PendingMenuScreen = "";
            app.Audio.PlayMusic("music_menu");
            app.Economy.Changed += RefreshCurrency;
            app.Games.Changed += RefreshGames;
            app.Games.Synced += OnCloudSynced;
        }

        void OnDestroy()
        {
            if (app == null) return;
            app.Economy.Changed -= RefreshCurrency;
            app.Games.Changed -= RefreshGames;
            app.Games.Synced -= OnCloudSynced;
        }

        /// <summary>Cloud progress was merged in: rebuild whatever is on screen so stars and unlocks are current.</summary>
        void OnCloudSynced()
        {
            if (this == null) return;
            RefreshCurrency();
            bool mapOpen = map != null && map.gameObject.activeSelf;
            if (home != null) Destroy(home.gameObject);
            BuildHome();
            if (mapOpen) ShowMap(false, mapWorld);
        }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (app.Overlay.IsBusy) return;
                var popup = canvas.GetComponentsInChildren<Popup>().LastOrDefault(p => !p.IsClosing);
                if (popup != null) popup.Close();
                else if (map != null && map.gameObject.activeSelf) ShowHome();
                else ConfirmPopup.Show(canvas.transform, "Leave Colorfall?", "Your progress is saved.", "Quit", Application.Quit, "Stay");
            }
        }

        // ---------------------------------------------------------------- showcase diorama

        void BuildShowcase()
        {
            var lv = LevelParser.Parse(ShowcaseGarden, "showcase");
            rig = CameraRig.Create(transform);
            var next = app.Progress.NextToPlay();
            var theme = next != null ? Themes.ForWorld(next.world) : WorldTheme.Garden;
            rig.SetTheme(theme);
            var go = new GameObject("Showcase");
            go.transform.SetParent(transform, false);
            view = go.AddComponent<BoardView>();
            view.Build(lv, theme, 4242);
            fx = FxPool.Create(transform);
            anim = gameObject.AddComponent<LiquidAnimator>();
            anim.Init(view, fx);
            showcase = new Board(lv);
            showcase.Apply(lv.Solutions[0]);
            view.Sync(showcase, false);
            rig.Pitch = 46f;
            rig.Fit(view.Environment.Bounds, 0.36f, 0.30f);
            Mats.SetRestore(view.Environment.Bounds.center, -1f);
            rig.SetBackdropSaturation(0.62f);
            fx.Dust(view.Environment.Bounds, 24);
            Tween.Delayed(0.8f, LoopShowcase);
        }

        bool restored;

        void LoopShowcase()
        {
            if (this == null || view == null) return;
            view.ResetLiquid();
            var res = FlowSolver.Solve(showcase);
            anim.Play(res, TimelineBuilder.Build(res, 0.8f), () =>
            {
                if (!restored)
                {
                    restored = true;
                    var env = view.Environment;
                    var c = env.Bounds.center;
                    float maxR = env.Bounds.extents.magnitude + 3f;
                    Tween.Run(2.6f, k =>
                    {
                        Mats.SetRestore(c, Mathf.Lerp(-0.5f, maxR, k), 2.2f);
                        if (rig) rig.SetBackdropSaturation(Mathf.Lerp(0.62f, 1f, k));
                        if (env) env.Life = k;
                    }, Ease.InOutSine);
                    fx.Petals(c + Vector3.up * 0.4f, Palette.Magenta, 20);
                }
                Tween.Delayed(4.5f, LoopShowcase);
            });
        }

        // ---------------------------------------------------------------- home

        void BuildHome()
        {
            home = UIKit.Rect(safe, "Home");
            UIKit.Stretch(home);

            var coins = UIKit.CurrencyPill(home, "coin", app.Economy.Coins.ToString());
            UIKit.Place(coins.root, new Vector2(1, 1), new Vector2(-170, -70), new Vector2(260, 92));
            coinLabel = coins.label;
            var hints = UIKit.CurrencyPill(home, "hint_token", app.Economy.HintTokens.ToString());
            UIKit.Place(hints.root, new Vector2(0, 1), new Vector2(170, -70), new Vector2(260, 92));
            hintLabel = hints.label;

            var logo = UIKit.Img(home, "logo", Color.white, "Logo");
            UIKit.Place(logo.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -300), new Vector2(900, 270));
            Wobble.Add(logo.gameObject, Wobble.Kind.Bob, 6f, 1.3f);
            var tag = UIKit.Text(home, "The Art of Flow", 52, Palette.InkSoft, UIKit.FontTitle);
            UIKit.Place(tag.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -470), new Vector2(900, 80));

            var next = app.Progress.NextToPlay();
            int n = next != null ? next.GlobalNumber : 1;
            var play = UIKit.Button(home, "Play", BtnStyle.Primary, () => { if (next != null) app.OpenLevel(next.GlobalNumber); }, "play", 76);
            UIKit.Place((RectTransform)play.transform, new Vector2(0.5f, 0), new Vector2(0, 430), new Vector2(560, 200));
            play.Sound = "ui_play";
            var lvl = UIKit.Text(home, "Level " + n + (next != null ? "  ·  " + next.displayName : ""), 40, Palette.Ink, UIKit.FontHeavy);
            UIKit.Place(lvl.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 300), new Vector2(900, 60));
            Wobble.Add(play.gameObject, Wobble.Kind.Pulse, 0.025f, 3f);

            var row = UIKit.Rect(home, "Row");
            UIKit.Place(row, new Vector2(0.5f, 0), new Vector2(0, 140), new Vector2(720, 160));
            // Google Play Games account button (top centre)
            gamesBtn = UIKit.IconButton(home, "games", BtnStyle.Secondary, GamesPressed, 110);
            UIKit.Place((RectTransform)gamesBtn.transform, new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(110, 110));
            gamesDot = UIKit.Img(gamesBtn.transform, "circle", Palette.Success, "dot");
            UIKit.Place(gamesDot.rectTransform, new Vector2(0.84f, 0.84f), Vector2.zero, new Vector2(30, 30));
            RefreshGames();

            var levels = UIKit.IconButton(row, "levels", BtnStyle.Secondary, () => ShowMap(true), 150);
            UIKit.Place((RectTransform)levels.transform, new Vector2(0.5f, 0.5f), new Vector2(-240, 0), new Vector2(150, 150));
            var store = UIKit.IconButton(row, "store", BtnStyle.Brass, () => StorePopup.Show(canvas.transform), 150);
            UIKit.Place((RectTransform)store.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(150, 150));
            var settings = UIKit.IconButton(row, "settings", BtnStyle.Secondary, () => SettingsPopup.Show(canvas.transform), 150);
            UIKit.Place((RectTransform)settings.transform, new Vector2(0.5f, 0.5f), new Vector2(240, 0), new Vector2(150, 150));
            Caption(row, "Levels", -240);
            Caption(row, "Store", 0);
            Caption(row, "Settings", 240);
            // Daily Challenge is feature-flagged off for the MVP (workflow D8)
        }

        CFButton gamesBtn;
        Image gamesDot;

        void RefreshGames()
        {
            if (this == null || gamesDot == null) return;
            gamesDot.gameObject.SetActive(app.Games.IsSignedIn);
        }

        void GamesPressed()
        {
            var games = app.Games;
            if (!games.IsAvailable) { app.Overlay.Toast("Google Play Games arrives with the Play Store release"); return; }
            if (games.IsSignedIn) { PlayGamesPopup.Show(canvas.transform); return; }
            games.SignIn(ok => app.Overlay.Toast(ok ? "Signed in as " + games.PlayerName : "Couldn't sign in to Google Play Games"));
        }

        static void Caption(RectTransform row, string text, float x)
        {
            var t = UIKit.Text(row, text, 30, Palette.Ink, UIKit.FontHeavy);
            UIKit.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, -100), new Vector2(220, 44));
        }

        void RefreshCurrency()
        {
            if (coinLabel) coinLabel.text = app.Economy.Coins.ToString();
            if (hintLabel) hintLabel.text = app.Economy.HintTokens.ToString();
        }

        void ShowHome()
        {
            if (map != null) map.gameObject.SetActive(false);
            home.gameObject.SetActive(true);
            var cg = home.GetComponent<CanvasGroup>();
            if (cg == null) cg = home.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0;
            Tween.Fade(cg, 1, 0.25f);
        }

        // ---------------------------------------------------------------- level map

        int mapWorld;

        void ShowMap(bool animate) => ShowMap(animate, 0);

        /// <summary>Open the level map on one world (0 = the world of the next level to play).</summary>
        void ShowMap(bool animate, int world)
        {
            home.gameObject.SetActive(false);
            if (world <= 0)
            {
                var next = app.Progress.NextToPlay();
                world = next != null ? next.world : 1;
            }
            mapWorld = Mathf.Clamp(world, 1, LevelLibrary.Worlds.Length);
            if (map != null) Destroy(map.gameObject);
            map = BuildMap(mapWorld);
            if (animate)
            {
                var cg = map.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 0;
                Tween.Fade(cg, 1, 0.25f);
            }
        }

        RectTransform BuildMap(int world)
        {
            var w = LevelLibrary.World(world);
            var root = UIKit.Rect(canvas.transform, "Map");
            UIKit.Stretch(root);
            var veil = UIKit.Img(root, null, new Color(0.98f, 0.96f, 0.92f, 0.97f), "Veil", true);
            UIKit.Stretch(veil.rectTransform);
            var area = UIKit.Rect(root, "Safe");
            area.gameObject.AddComponent<SafeAreaFitter>();

            var header = UIKit.Rect(area, "Header");
            UIKit.HBand(header, 1f, 0, 220, 0, 1f);
            var back = UIKit.IconButton(header, "back", BtnStyle.Secondary, ShowHome, 128);
            UIKit.Place((RectTransform)back.transform, new Vector2(0, 1), new Vector2(100, -100), new Vector2(128, 128));
            var title = UIKit.Title(header, "Levels", 80);
            UIKit.Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(600, 110));
            var stars = UIKit.CurrencyPill(header, "icon_star", app.Progress.TotalStars + "/" + LevelLibrary.Count * 3);
            ((Image)stars.root.Find("icon").GetComponent<Image>()).color = Palette.Yellow;
            UIKit.Place(stars.root, new Vector2(1, 1), new Vector2(-185, -100), new Vector2(300, 92));
            stars.label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            stars.label.enableAutoSizing = true;
            stars.label.fontSizeMin = 24;
            stars.label.fontSizeMax = 46;

            // world card with arrows to the neighbouring worlds
            bool unlocked = app.Progress.WorldUnlocked(world);
            var card = UIKit.Panel(area, "World" + world);
            UIKit.HBand(card, 1f, -230, 270, 40, 1f);
            var wt = UIKit.Title(card, w.Name, 60);
            UIKit.HBand(wt.rectTransform, 1f, -66, 86, 130);
            wt.enableAutoSizing = true;
            wt.fontSizeMin = 40;
            wt.fontSizeMax = 60;
            string sub;
            if (unlocked) sub = w.Subtitle;
            else
            {
                var prev = LevelLibrary.World(world - 1);
                int done = app.Progress.CompletedInWorld(world - 1);
                int need = Mathf.Min(w.LevelsToUnlock, LevelLibrary.CountInWorld(world - 1));
                sub = app.Progress.WorldUnlocked(world - 1)
                    ? "Complete " + need + " levels in " + prev.Name + " to unlock (" + done + "/" + need + ")"
                    : "Unlock " + prev.Name + " first";
            }
            var ws = UIKit.Text(card, sub, 32, Palette.InkSoft);
            UIKit.HBand(ws.rectTransform, 1f, -138, 56, 130);
            ws.enableAutoSizing = true;
            ws.fontSizeMin = 22;
            ws.fontSizeMax = 32;
            int count = LevelLibrary.CountInWorld(world);
            var wst = UIKit.Text(card, app.Progress.StarsInWorld(world) + " / " + count * 3 + " stars  ·  " + app.Progress.CompletedInWorld(world) + " / " + count + " restored", 32, Palette.Brass, UIKit.FontHeavy);
            UIKit.HBand(wst.rectTransform, 1f, -204, 50, 130);
            wst.enableAutoSizing = true;
            wst.fontSizeMin = 22;
            wst.fontSizeMax = 32;
            if (world > 1)
            {
                var prevBtn = UIKit.IconButton(card, "back", BtnStyle.Secondary, () => ShowMap(false, world - 1), 104);
                UIKit.Place((RectTransform)prevBtn.transform, new Vector2(0, 0.5f), new Vector2(74, 0), new Vector2(104, 104));
            }
            if (world < LevelLibrary.Worlds.Length)
            {
                var nextBtn = UIKit.IconButton(card, "next", BtnStyle.Secondary, () => ShowMap(false, world + 1), 104);
                UIKit.Place((RectTransform)nextBtn.transform, new Vector2(1, 0.5f), new Vector2(-74, 0), new Vector2(104, 104));
            }

            var scrollRoot = UIKit.Rect(area, "Scroll");
            UIKit.Stretch(scrollRoot, 0, 0, 520, 0);
            var scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.decelerationRate = 0.12f;
            var viewport = UIKit.Rect(scrollRoot, "Viewport");
            UIKit.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            var vimg = viewport.gameObject.AddComponent<Image>();
            vimg.color = new Color(1, 1, 1, 0.001f);
            var content = UIKit.Rect(viewport, "Content");
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            scroll.viewport = viewport;
            scroll.content = content;

            // zig-zag path: four nodes per row, alternating direction, so 125 levels stay a short scroll
            const int cols = 4;
            const float colW = 215f, rowH = 205f;
            var levels = LevelLibrary.InWorld(world).ToList();
            var pts = new List<Vector2>();
            for (int i = 0; i < levels.Count; i++)
            {
                int row = i / cols, col = i % cols;
                if (row % 2 == 1) col = cols - 1 - col;
                pts.Add(new Vector2((col - (cols - 1) * 0.5f) * colW, -110 - row * rowH));
            }
            var dot = new Color(0.71f, 0.54f, 0.31f, 0.45f);
            for (int i = 0; i < pts.Count - 1; i++)
                for (int k = 1; k < 3; k++)
                {
                    var d = UIKit.Img(content, "circle", dot, "pathdot");
                    UIKit.Place(d.rectTransform, new Vector2(0.5f, 1), Vector2.Lerp(pts[i], pts[i + 1], k / 3f), new Vector2(16, 16));
                }
            RectTransform focus = null;
            var nextLevel = app.Progress.NextToPlay();
            for (int i = 0; i < levels.Count; i++)
            {
                var node = LevelNode(content, levels[i], pts[i], levels[i] == nextLevel);
                if (levels[i] == nextLevel) focus = node;
            }
            float height = pts.Count > 0 ? -pts[pts.Count - 1].y + 160 : 200;
            content.sizeDelta = new Vector2(0, height);
            Canvas.ForceUpdateCanvases();
            if (focus != null)
            {
                float view = ((RectTransform)viewport).rect.height;
                float target = Mathf.Clamp01(1f - ((-focus.anchoredPosition.y - view * 0.4f) / Mathf.Max(1f, height - view)));
                scroll.verticalNormalizedPosition = target;
            }
            return root;
        }

        RectTransform LevelNode(RectTransform content, LevelDefinition l, Vector2 pos, bool current)
        {
            bool unlocked = app.Progress.IsUnlocked(l);
            int stars = app.Progress.Stars(l);
            var rt = UIKit.Rect(content, "Node" + l.GlobalNumber);
            UIKit.Place(rt, new Vector2(0.5f, 1), pos, new Vector2(170, 170));
            if (current)
            {
                var glow = UIKit.Img(rt, "glow", new Color(0.3f, 0.95f, 1f, 0.8f), "glow");
                UIKit.Stretch(glow.rectTransform, -70, -70, -70, -70);
                Wobble.Add(glow.gameObject, Wobble.Kind.Glow, 0.3f, 3f);
            }
            var bg = UIKit.Img(rt, "node", unlocked ? Color.white : new Color(0.8f, 0.78f, 0.75f), "bg", true);
            UIKit.Stretch(bg.rectTransform);
            if (unlocked)
            {
                var num = UIKit.Text(rt, l.GlobalNumber.ToString(), 62, Palette.Ink, UIKit.FontTitle);
                UIKit.Stretch(num.rectTransform, 0, 0, 0, 8);
                for (int s = 0; s < 3; s++)
                {
                    var st = UIKit.Img(rt, "icon_star", s < stars ? Palette.Yellow : new Color(0.75f, 0.72f, 0.68f, 0.9f), "star");
                    UIKit.Place(st.rectTransform, new Vector2(0.5f, 0), new Vector2((s - 1) * 48, s == 1 ? -16 : -6), new Vector2(50, 50));
                }
                var btn = rt.gameObject.AddComponent<CFButton>();
                btn.Visual = rt;
                btn.Sound = "ui_play";
                int g = l.GlobalNumber;
                btn.OnClick = () => app.OpenLevel(g);
            }
            else
            {
                var lk = UIKit.Img(rt, "icon_lock", Palette.InkSoft, "lock");
                UIKit.Stretch(lk.rectTransform, 52, 52, 48, 56);
                var btn = rt.gameObject.AddComponent<CFButton>();
                btn.Visual = rt;
                btn.Sound = "cancel";
                btn.OnClick = () => app.Overlay.Toast(app.Progress.WorldUnlocked(l.world) ? "Finish the previous level to unlock" : "This world is still locked");
            }
            return rt;
        }
    }
}
