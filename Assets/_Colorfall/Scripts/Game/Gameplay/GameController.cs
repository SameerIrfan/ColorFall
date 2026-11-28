using System.Collections.Generic;
using System.Linq;
using Colorfall.Core;
using Colorfall.Levels;
using Colorfall.Services;
using Colorfall.Shell;
using Colorfall.UI;
using Colorfall.Visual;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Colorfall.Gameplay
{
    public enum GameState { Build, Simulating, Result, Celebrating }

    /// <summary>
    /// Runs one level: build → play → evaluate → restore (GDD 2.1). Owns the board, view, input, HUD and popups.
    /// </summary>
    public sealed class GameController : MonoBehaviour
    {
        public LevelDefinition Def { get; private set; }
        public Board Board { get; private set; }
        public GameState State { get; private set; }

        App app;
        BoardView view;
        CameraRig rig;
        BoardInput input;
        LiquidAnimator anim;
        FxPool fx;
        GameHUD hud;
        AmountLabels labels;
        TutorialGuide tutorial;
        SimResult lastResult;
        int hintsThisLevel;
        int adHintsThisLevel;
        float startTime;
        int attempts;

        void Start()
        {
            app = App.Ensure();
            Def = App.CurrentLevel;
            if (Def == null) { Debug.LogError("No levels found"); return; }
            var data = Def.Data;
            var theme = Themes.ForWorld(Def.world);

            rig = CameraRig.Create(transform);
            rig.SetTheme(theme);
            var boardGo = new GameObject("Board");
            boardGo.transform.SetParent(transform, false);
            view = boardGo.AddComponent<BoardView>();
            view.Build(data, theme, Def.GlobalNumber * 7919 + 17);
            fx = FxPool.Create(transform);
            anim = gameObject.AddComponent<LiquidAnimator>();
            anim.Init(view, fx);

            Board = new Board(data);
            Board.Changed += OnBoardChanged;

            hud = GameHUD.Create(transform);
            input = gameObject.AddComponent<BoardInput>();
            input.Board = Board;
            input.View = view;
            input.Rig = rig;
            input.IsOverInventory = hud.IsOverInventory;
            input.TappedLocked += _ => app.Overlay.Toast("This pipe is fixed in place");
            hud.Build(data, Def.GlobalNumber, input, data.UsesType(PieceType.Mixer));
            hud.OnBack = () => app.OpenMenu("map");
            hud.OnPause = Pause;
            hud.OnReset = ResetPressed;
            hud.OnPlay = PlayPressed;
            hud.OnHint = HintPressed;
            hud.OnRecipes = () => RecipesPopup.Show(hud.Canvas.transform, Def.world >= 3 ? RecipeBook.EnabledCount : 3);
            app.Economy.Changed += RefreshHud;

            labels = AmountLabels.Create(hud.Safe, view, rig, Board);

            rig.Fit(view.Environment.Bounds, GameHUD.TopFraction, GameHUD.BottomFraction);
            Mats.SetRestore(view.Environment.Bounds.center, -1f);
            rig.SetBackdropSaturation(0.62f);
            fx.Dust(view.Environment.Bounds, 18);

            view.Sync(Board, false);
            SetState(GameState.Build);
            RefreshHud();

            app.Audio.PlayMusic(Themes.Music(theme));
            app.Analytics.Log("level_start", "level", Def.GlobalNumber);
            startTime = Time.unscaledTime;

            // Board intro: tiles settle in
            view.transform.localScale = Vector3.one * 0.94f;
            Tween.Scale(view.transform, Vector3.one, 0.6f, Ease.OutBack);

            tutorial = new TutorialGuide(this, hud, view, rig, Board);
            IntroduceNewPieces(() =>
            {
                if (!tutorial.Begin(data.Tutorial) && !string.IsNullOrEmpty(data.Intro)) hud.ShowTip(data.Intro, 9f);
            });
        }

        void OnDestroy()
        {
            if (app != null) app.Economy.Changed -= RefreshHud;
        }

        void IntroduceNewPieces(System.Action then)
        {
            var queue = new Queue<PieceType>();
            foreach (var t in Def.Data.PlaceableTypesInLevel())
            {
                string key = t.ToString();
                if (!app.Save.Data.piecesSeen.Contains(key))
                {
                    app.Save.Data.piecesSeen.Add(key);
                    if (t != PieceType.Straight && t != PieceType.Corner) queue.Enqueue(t);
                }
            }
            app.Save.MarkDirty();
            void Next()
            {
                if (queue.Count == 0) { then?.Invoke(); return; }
                NewPiecePopup.Show(hud.Canvas.transform, queue.Dequeue(), Next);
            }
            if (queue.Count > 0) Tween.Delayed(0.6f, () => { if (this != null) Next(); }); else then?.Invoke();
        }

        void SetState(GameState s)
        {
            State = s;
            input.Enabled = s == GameState.Build;
            if (s != GameState.Build) input.Select(null);
            hud.SetBuildControls(s == GameState.Build);
            hud.SetPlayMode(s == GameState.Build ? PlayButtonMode.Play : s == GameState.Simulating ? PlayButtonMode.Fast : PlayButtonMode.Edit);
            view.UpdatePortMarkers(Board, s == GameState.Build, null);
        }

        void OnBoardChanged()
        {
            view.Sync(Board);
            view.ClearHighlights();
            view.UpdatePortMarkers(Board, State == GameState.Build, fx);
            RefreshHud();
            tutorial?.OnBoardChanged();
        }

        void RefreshHud() { if (hud != null && Board != null) hud.Refresh(Board, app.Economy.HintTokens); }

        void Update()
        {
            // Android back button arrives as Escape
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) BackPressed();
        }

        void BackPressed()
        {
            if (app.Overlay.IsBusy) return;
            var popup = hud.Canvas.GetComponentsInChildren<Popup>().LastOrDefault(p => !p.IsClosing);
            if (popup != null) { popup.Close(); return; }
            if (State == GameState.Simulating) { anim.Finish(); return; }
            Pause();
        }

        // ---------------------------------------------------------------- buttons

        void Pause()
        {
            // The restoration sequence is short and ends in the victory card, which has its own navigation.
            if (State == GameState.Celebrating) return;
            input.CancelDrag();
            PausePopup.Show(hud.Canvas.transform,
                () => { },
                () => RestartLevel(),
                () => SettingsPopup.Show(hud.Canvas.transform),
                () => app.OpenMenu("map"),
                () => app.OpenMenu());
        }

        void ResetPressed()
        {
            if (State != GameState.Build) return;
            if (Board.PlayerPlacements().Count == 0) { app.Overlay.Toast("Nothing to clear yet"); return; }
            ConfirmPopup.Show(hud.Canvas.transform, "Clear the board?", "All the pipes you placed go back to the tray and your move count resets.", "Clear", RestartLevel);
        }

        void RestartLevel()
        {
            if (State == GameState.Celebrating) return;
            anim.Stop();
            view.ResetLiquid();
            view.ClearHighlights();
            Board.Restart();
            SetState(GameState.Build);
            app.Audio.Play("remove", 0.7f);
        }

        void PlayPressed()
        {
            switch (State)
            {
                case GameState.Build: RunSimulation(); break;
                case GameState.Simulating: anim.Speed = anim.Speed < 2f ? 3f : 6f; break;
                case GameState.Result: BackToBuild(); break;
            }
        }

        void BackToBuild()
        {
            anim.Stop();
            view.ResetLiquid();
            view.ClearHighlights();
            SetState(GameState.Build);
        }

        void RunSimulation()
        {
            input.CancelDrag();
            hud.HideTip();
            attempts++;
            lastResult = FlowSolver.Solve(Board);
            var timeline = TimelineBuilder.Build(lastResult);
            view.ResetLiquid();
            view.HideMarkers();
            SetState(GameState.Simulating);
            anim.Speed = app.Save.Data.fastFlow ? 1.8f : 1f;
            tutorial?.OnPlay();
            anim.Play(lastResult, timeline, OnSimulationDone);
        }

        void OnSimulationDone()
        {
            var r = lastResult;
            if (r.Win) Win(r);
            else Fail(r);
        }

        // ---------------------------------------------------------------- results

        void Fail(SimResult r)
        {
            SetState(GameState.Result);
            var cells = r.Fails.Where(f => f.HasCell).Select(f => f.Cell).Distinct().ToList();
            // Show spilling ends too
            foreach (var n in r.Ordered)
                for (int d = 0; d < 4; d++)
                    if (n.Ports[d].Kind == PortFlowKind.Spill && !cells.Contains(n.Cell)) cells.Add(n.Cell);
            view.HighlightErrors(cells);
            app.Audio.Play("fail", 0.8f);
            app.Haptics.Medium();
            app.Analytics.Log("level_fail", "level", Def.GlobalNumber, "reason", r.PrimaryFail.ToString());
            app.Progress.RecordAttempt(Def);
            Tween.Delayed(0.6f, () =>
            {
                if (this == null || State != GameState.Result) return;
                string hintLabel = app.Economy.HintTokens > 0 ? "Use a hint (" + app.Economy.HintTokens + " left)" : "Get a hint";
                FailPopup.Show(hud.Canvas.transform, r.PrimaryFail, BackToBuild, () => { BackToBuild(); HintPressed(); }, hintLabel);
            });
        }

        void Win(SimResult r)
        {
            SetState(GameState.Celebrating);
            var reward = app.Progress.RecordWin(Def, r.Stars, r.Moves);
            if (reward.Coins > 0) app.Economy.AddCoins(reward.Coins, "level_complete");
            app.Save.Save();
            app.Games.OnLevelWon();
            app.Analytics.Log("level_complete", "level", Def.GlobalNumber, "stars", r.Stars, "moves", r.Moves, "seconds", (int)(Time.unscaledTime - startTime), "attempts", attempts);
            tutorial?.End();

            Restore(() =>
            {
                if (this == null) return;
                SetState(GameState.Result);
                var next = LevelLibrary.ByGlobal(Def.GlobalNumber + 1);
                bool hasNext = next != null && app.Progress.IsUnlocked(next);
                int coins = reward.Coins;
                VictoryPopup popup = null;
                popup = VictoryPopup.Show(hud.Canvas.transform, Def.displayName, r.Stars, r.Moves, Def.Data.Par, r.Waste, coins,
                    canDouble: coins > 0 && app.Ads.IsRewardedReady(AdPlacement.RewardedDoubleCoins),
                    onDouble: () =>
                    {
                        app.Ads.ShowRewarded(AdPlacement.RewardedDoubleCoins, () =>
                        {
                            int bonus = Mathf.Max(coins, app.Economy.Config.DoubleCoinsMinimumBonus);
                            app.Economy.AddCoins(bonus, "rewarded_double_coins");
                            app.AdPolicy.NoteRewardedShown();
                            app.Analytics.Log("ad_rewarded_earned", "placement", "double_coins");
                            app.Audio.Play("coins", 0.9f);
                            if (popup) popup.SetCoins(coins + bonus);
                        }, null);
                    },
                    next: () => AfterLevel(() => app.OpenLevel(Def.GlobalNumber + 1)),
                    replay: () => AfterLevel(() => app.OpenLevel(Def.GlobalNumber)),
                    map: () => AfterLevel(() => app.OpenMenu("map")),
                    hasNext: hasNext);
                if (reward.UnlockedWorld)
                {
                    var w = LevelLibrary.World(reward.UnlockedWorldIndex);
                    Tween.Delayed(1.4f, () =>
                    {
                        if (this == null) return;
                        var first = LevelLibrary.FirstInWorld(w.Index);
                        WorldUnlockedPopup.Show(hud.Canvas.transform, w.Name, w.UnlockLine,
                            () => AfterLevel(() => app.OpenLevel(first != null ? first.GlobalNumber : Def.GlobalNumber + 1)), null);
                    });
                }
            });
        }

        /// <summary>Interstitial gate between levels (never during gameplay, workflow §4).</summary>
        void AfterLevel(System.Action go)
        {
            if (app.AdPolicy.InterstitialDue() && app.Ads.IsInterstitialReady)
            {
                app.Audio.PauseAll(true);
                app.Ads.ShowInterstitial(() =>
                {
                    app.Audio.PauseAll(false);
                    app.AdPolicy.NoteInterstitialShown();
                    app.Analytics.Log("ad_interstitial_shown");
                    go();
                });
            }
            else go();
        }

        /// <summary>The signature moment (GDD 15): a colour wave restores the diorama.</summary>
        void Restore(System.Action done)
        {
            var env = view.Environment;
            var center = env.Bounds.center;
            float maxR = env.Bounds.extents.magnitude + 3f;
            app.Audio.Play("restore", 1f);
            app.Audio.Duck(0.35f, 2.5f);
            app.Haptics.Success();
            Tween.Run(2.4f, k =>
            {
                Mats.SetRestore(center, Mathf.Lerp(-0.5f, maxR, k), 2.2f);
                if (rig) rig.SetBackdropSaturation(Mathf.Lerp(0.62f, 1f, k));
                if (env) env.Life = k;
            }, Ease.InOutSine);
            foreach (var l in env.Lamps) if (l) Tween.Punch(l.transform, 0.3f, 0.5f);
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                Tween.Delayed(0.2f + i * 0.35f, () =>
                {
                    if (fx == null) return;
                    var c = Palette.Liquid((LiquidColor)(1 + (idx * 2) % 6));
                    fx.Petals(center + new Vector3(Random.Range(-1.5f, 1.5f), 0.3f, Random.Range(-1f, 1.5f)), c, 22);
                });
            }
            // camera breath-in
            float baseSize = rig.Cam.orthographicSize;
            Tween.Run(1.2f, k => { if (rig) rig.Cam.orthographicSize = baseSize * (1f - 0.04f * Mathf.Sin(k * Mathf.PI)); }, Ease.InOutSine);
            Tween.Delayed(2.3f, done);
        }

        // ---------------------------------------------------------------- hints

        void HintPressed()
        {
            if (State == GameState.Result) BackToBuild();
            if (State != GameState.Build) return;
            var h = HintFinder.Find(Board);
            if (h.Kind == HintKind.None)
            {
                app.Overlay.Toast("Everything's in place. Press Play!");
                hud.PulsePlay();
                return;
            }
            if (app.Economy.TryUseHintToken()) { ApplyHint(h, "token"); return; }

            bool extra = hintsThisLevel > 0;
            var placement = extra ? AdPlacement.RewardedExtraHint : AdPlacement.RewardedHint;
            int cost = app.Economy.Config.HintCost;
            HintPopup.Show(hud.Canvas.transform, app.Economy.Coins, cost, app.Economy.Coins >= cost,
                app.Ads.IsRewardedReady(placement), adHintsThisLevel < app.Economy.Config.MaxAdHintsPerLevel, extra,
                useCoins: () =>
                {
                    if (app.Economy.TrySpendCoins(cost, "hint")) ApplyHint(HintFinder.Find(Board), "coins");
                },
                watchAd: () =>
                {
                    app.Analytics.Log("ad_rewarded_offer", "placement", placement.ToString());
                    app.Ads.ShowRewarded(placement, () =>
                    {
                        adHintsThisLevel++;
                        app.AdPolicy.NoteRewardedShown();
                        app.Analytics.Log("ad_rewarded_earned", "placement", placement.ToString());
                        ApplyHint(HintFinder.Find(Board), "video");
                    }, null);
                },
                openStore: () => StorePopup.Show(hud.Canvas.transform));
        }

        void ApplyHint(Hint h, string source)
        {
            if (State == GameState.Result) BackToBuild();
            if (h.Kind == HintKind.None) return;
            if (HintFinder.Apply(Board, h))
            {
                hintsThisLevel++;
                view.HintGlow(h.Cell);
                fx.Sparkle(view.CellPos(h.Cell) + Vector3.up * 0.4f, new Color(0.6f, 1f, 0.95f), 24);
                app.Audio.Play("hint", 0.9f);
                input.Select(h.Kind == HintKind.Remove ? (Cell?)null : h.Cell);
                app.Analytics.Log("hint_used", "level", Def.GlobalNumber, "source", source);
                if (FlowSolver.Solve(Board).Win) { app.Overlay.Toast("That's it. Press Play!"); hud.PulsePlay(); }
            }
        }

        // Exposed for the tutorial guide
        public BoardInput Input => input;

        // ---------------------------------------------------------------- capture / debug hooks

        /// <summary>Place a fraction of the first recorded solution (screenshots, QA).</summary>
        public void DebugApplySolution(float fraction)
        {
            if (Def.Data.Solutions.Count == 0) return;
            Board.Restart();
            var sol = Def.Data.Solutions[0];
            int n = Mathf.CeilToInt(sol.Count * Mathf.Clamp01(fraction));
            for (int i = 0; i < n; i++) Board.Place(sol[i].Type, sol[i].Cell, sol[i].Rotation, countMove: false);
            Board.SetMoves(LevelData.MovesFor(sol.GetRange(0, n)));
            RefreshHud();
        }

        public void DebugPlay() { if (State == GameState.Build) RunSimulation(); }
    }
}
