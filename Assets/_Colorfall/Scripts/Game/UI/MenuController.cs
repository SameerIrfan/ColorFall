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
    /// <summary>Main menu (GDD 7.1) with an illustrated diorama, and the level map (GDD 7.2).</summary>
    public sealed class MenuController : MonoBehaviour
    {
        App app;
        Canvas canvas;
        RectTransform safe;
        RectTransform home, map;
        bool illustratedHome;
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
            BuildHomeBackdrop();
            BuildHome();
            if (app.PendingMenuScreen == "map") ShowMap(false);
            app.PendingMenuScreen = "";
            app.Audio.PlayMusic("music_menu");
            app.Economy.Changed += RefreshCurrency;
            app.Games.Changed += RefreshGames;
            app.Games.Synced += OnCloudSynced;
            app.Rewards.Changed += RefreshRewardsDot;
            // The daily bonus greets the player once per session when it's ready to collect.
            if (!app.DailyPopupShownThisSession && app.Rewards.CanClaimDaily && map == null && !CaptureDirector.Active)
            {
                app.DailyPopupShownThisSession = true;
                Tween.Delayed(0.9f, () => { if (this != null && (map == null || !map.gameObject.activeSelf)) DailyBonusPopup.Show(canvas.transform, RefreshRewardsDot); });
            }
        }

        void OnDestroy()
        {
            if (app == null) return;
            app.Economy.Changed -= RefreshCurrency;
            app.Games.Changed -= RefreshGames;
            app.Games.Synced -= OnCloudSynced;
            app.Rewards.Changed -= RefreshRewardsDot;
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

        void BuildHomeBackdrop()
        {
            illustratedHome = UIKit.S("illustration_home") != null;
            if (!illustratedHome)
            {
                BuildShowcase();
                return;
            }

            // Leave the background camera free of 3D content while the illustrated home is active.
            if (Camera.main == null)
            {
                var cameraObject = new GameObject("Menu backdrop camera");
                cameraObject.transform.SetParent(transform, false);
                var backdropCamera = cameraObject.AddComponent<Camera>();
                backdropCamera.clearFlags = CameraClearFlags.SolidColor;
                backdropCamera.backgroundColor = Palette.DeepTeal;
                backdropCamera.cullingMask = 0;
            }
            var background = UIKit.Img(canvas.transform, null, Palette.DeepTeal, "Home backdrop");
            background.transform.SetAsFirstSibling();
            UIKit.Stretch(background.rectTransform);
            var scene = UIKit.Img(background.transform, "illustration_home", Color.white, "Glass Garden illustration");
            var rect = scene.rectTransform;
            rect.anchorMin = new Vector2(0.012f, 0.24f);
            rect.anchorMax = new Vector2(0.988f, 0.76f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            Wobble.Add(scene.gameObject, Wobble.Kind.Bob, 8f, 1.4f);
        }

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
            UIKit.HBand(logo.rectTransform, 1f, -251, 244, 68);
            Wobble.Add(logo.gameObject, Wobble.Kind.Bob, 6f, 1.3f);
            var tag = UIKit.Text(home, "The Art of Flow", 46, illustratedHome ? Palette.LightMint : Palette.InkSoft, UIKit.FontTitle);
            UIKit.HBand(tag.rectTransform, 1f, -385, 64, 42);

            var next = app.Progress.NextToPlay();
            int n = next != null ? next.GlobalNumber : 1;
            var play = UIKit.Button(home, "Play", BtnStyle.Primary, () => { if (next != null) app.OpenLevel(next.GlobalNumber); }, "play", 76);
            UIKit.HBand((RectTransform)play.transform, 0f, 348, 159, 220);
            play.Sound = "ui_play";
            var lvl = UIKit.Text(home, "Level " + n + (next != null ? "  ·  " + next.displayName : ""), 40,
                illustratedHome ? Palette.LightMint : Palette.Ink, UIKit.FontHeavy);
            UIKit.HBand(lvl.rectTransform, 0f, 236, 60, 45);
            lvl.enableAutoSizing = true;
            lvl.fontSizeMin = 28;
            lvl.fontSizeMax = 40;
            Wobble.Add(play.gameObject, Wobble.Kind.Pulse, 0.025f, 3f);

            var row = UIKit.Rect(home, "Row");
            UIKit.Place(row, new Vector2(0.5f, 0), new Vector2(0, 120), new Vector2(860, 144));
            // Google Play Games account button (top centre)
            gamesBtn = UIKit.IconButton(home, "games", BtnStyle.Secondary, GamesPressed, 110);
            UIKit.Place((RectTransform)gamesBtn.transform, new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(110, 110));
            gamesDot = UIKit.Img(gamesBtn.transform, "circle", Palette.Success, "dot");
            UIKit.Place(gamesDot.rectTransform, new Vector2(0.84f, 0.84f), Vector2.zero, new Vector2(30, 30));
            RefreshGames();

            var levels = UIKit.IconButton(row, "levels", BtnStyle.Secondary, () => ShowMap(true), 140);
            UIKit.Place((RectTransform)levels.transform, new Vector2(0.5f, 0.5f), new Vector2(-279, 0), new Vector2(140, 140));
            var rewards = UIKit.IconButton(row, "gift", BtnStyle.Primary, () => RewardsPopup.Show(canvas.transform), 140);
            UIKit.Place((RectTransform)rewards.transform, new Vector2(0.5f, 0.5f), new Vector2(-93, 0), new Vector2(140, 140));
            rewardsDot = UIKit.Img(rewards.transform, "circle", Palette.Danger, "dot");
            UIKit.Place(rewardsDot.rectTransform, new Vector2(0.86f, 0.86f), Vector2.zero, new Vector2(36, 36));
            Wobble.Add(rewardsDot.gameObject, Wobble.Kind.Pulse, 0.12f, 3f);
            RefreshRewardsDot();
            var store = UIKit.IconButton(row, "store", BtnStyle.Brass, () => StorePopup.Show(canvas.transform), 140);
            UIKit.Place((RectTransform)store.transform, new Vector2(0.5f, 0.5f), new Vector2(93, 0), new Vector2(140, 140));
            var settings = UIKit.IconButton(row, "settings", BtnStyle.Secondary, () => SettingsPopup.Show(canvas.transform), 140);
            UIKit.Place((RectTransform)settings.transform, new Vector2(0.5f, 0.5f), new Vector2(279, 0), new Vector2(140, 140));
            Caption(row, "Levels", -279, illustratedHome);
            Caption(row, "Rewards", -93, illustratedHome);
            Caption(row, "Store", 93, illustratedHome);
            Caption(row, "Settings", 279, illustratedHome);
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

        Image rewardsDot;

        void RefreshRewardsDot()
        {
            if (this == null || rewardsDot == null) return;
            rewardsDot.gameObject.SetActive(app.Rewards.AnythingToClaim);
        }

        static void Caption(RectTransform row, string text, float x, bool onDark)
        {
            var t = UIKit.Text(row, text, 34, onDark ? Palette.Paper : Palette.Ink, UIKit.FontHeavy);
            UIKit.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, -88), new Vector2(186, 44));
            t.enableAutoSizing = true;
            t.fontSizeMin = 24;
            t.fontSizeMax = 34;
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
            var backdrop = UIKit.Img(root, "map_backdrop", Color.white, "Map backdrop", true);
            backdrop.preserveAspect = false;
            if (backdrop.sprite == null) backdrop.color = Palette.DeepTeal;
            UIKit.Stretch(backdrop.rectTransform);
            var area = UIKit.Rect(root, "Safe");
            area.gameObject.AddComponent<SafeAreaFitter>();

            var header = UIKit.Rect(area, "Header");
            UIKit.HBand(header, 1f, 0, 220, 0, 1f);
            var back = UIKit.IconButton(header, "back", BtnStyle.Secondary, ShowHome, 128);
            UIKit.Place((RectTransform)back.transform, new Vector2(0, 1), new Vector2(100, -100), new Vector2(128, 128));
            var title = UIKit.Title(header, "Levels", 80, Palette.Paper);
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
            var card = UIKit.Rect(area, "World" + world);
            UIKit.HBand(card, 1f, -189, 344, 40, 1f);
            var art = UIKit.Img(card, "illustration_world_" + world, Color.white, "World illustration");
            art.preserveAspect = false;
            if (art.sprite == null) art.color = Palette.DeepTeal;
            UIKit.Stretch(art.rectTransform);
            var copy = UIKit.Rect(card, "World details");
            copy.anchorMin = new Vector2(0.15f, 0);
            copy.anchorMax = new Vector2(0.59f, 1);
            copy.offsetMin = copy.offsetMax = Vector2.zero;
            var wt = UIKit.Title(copy, w.Name, 56, Palette.Paper);
            wt.alignment = TextAlignmentOptions.MidlineLeft;
            UIKit.HBand(wt.rectTransform, 1f, -92, 120);
            wt.enableAutoSizing = true;
            wt.fontSizeMin = 30;
            wt.fontSizeMax = 56;
            wt.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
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
            var ws = UIKit.Text(copy, sub, 32, Palette.Paper, UIKit.FontUI, TextAlignmentOptions.MidlineLeft);
            UIKit.HBand(ws.rectTransform, 1f, -188, 90);
            ws.enableAutoSizing = true;
            ws.fontSizeMin = 22;
            ws.fontSizeMax = 32;
            int count = LevelLibrary.CountInWorld(world);
            var wst = UIKit.Text(copy, app.Progress.StarsInWorld(world) + " / " + count * 3 + " stars  ·  " + app.Progress.CompletedInWorld(world) + " / " + count + " restored",
                29, Palette.BrassLight, UIKit.FontHeavy, TextAlignmentOptions.MidlineLeft);
            UIKit.HBand(wst.rectTransform, 1f, -269, 64);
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
            UIKit.Stretch(scrollRoot, 0, 0, 565, 0);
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
            var dot = Palette.LightMint.WithAlpha(0.68f);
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
            string style = current ? "node_current" : stars > 0 ? "node_done" : unlocked ? "node" : "node_locked";
            var bg = UIKit.Img(rt, style, Color.white, "bg", true);
            UIKit.Stretch(bg.rectTransform);
            if (unlocked)
            {
                var num = UIKit.Text(rt, l.GlobalNumber.ToString(), 62, Palette.Ink, UIKit.FontTitle);
                UIKit.Stretch(num.rectTransform, 0, 0, 0, 30);
                for (int s = 0; s < 3; s++)
                {
                    var st = UIKit.Img(rt, s < stars ? "reward_star" : "reward_empty", Color.white, "star");
                    UIKit.Place(st.rectTransform, new Vector2(0.5f, 0), new Vector2((s - 1) * 39, s == 1 ? 34 : 43), new Vector2(42, 42));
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
