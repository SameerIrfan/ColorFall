using System;
using System.Linq;
using Colorfall.Levels;
using UnityEngine;

namespace Colorfall.Services
{
    /// <summary>
    /// Connects Play Games to the rest of the game: merges the cloud save after sign-in, pushes progress back
    /// (throttled, and when the app goes to the background), unlocks achievements and posts the star total.
    /// </summary>
    public sealed class GamesHub
    {
        readonly IPlayGamesService games;
        readonly SaveService save;
        readonly ProgressService progress;
        bool syncedThisSession;
        bool syncing;
        bool pushPending;
        bool pushing;
        float lastPush = -999f;
        const float PushInterval = 20f;

        /// <summary>Raised after cloud progress was merged in, so open screens can refresh.</summary>
        public event Action Synced;
        public event Action Changed;

        public IPlayGamesService Service => games;
        public bool IsAvailable => games.IsAvailable;
        public bool IsSignedIn => games.IsSignedIn;
        public string PlayerName => games.PlayerName;
        public bool IsSyncing => syncing;

        public GamesHub(IPlayGamesService games, SaveService save, ProgressService progress)
        {
            this.games = games;
            this.save = save;
            this.progress = progress;
            games.Changed += OnServiceChanged;
        }

        public void Initialize() => games.Initialize();

        public void SignIn(Action<bool> done) => games.SignIn(ok => { done?.Invoke(ok); });

        void OnServiceChanged()
        {
            Changed?.Invoke();
            if (games.IsSignedIn && !syncedThisSession) SyncNow(null);
        }

        /// <summary>Load the cloud save, merge it with this device's progress and write the result back.</summary>
        public void SyncNow(Action<bool> done)
        {
            if (!games.IsSignedIn || syncing) { done?.Invoke(false); return; }
            syncing = true;
            Changed?.Invoke();
            games.LoadCloud(json =>
            {
                try
                {
                    var cloud = SaveService.FromJson(json);
                    if (cloud != null)
                    {
                        var merged = SaveMerge.Merge(save.Data, cloud);
                        if (!ReferenceEquals(merged, save.Data)) save.Replace(merged);
                    }
                    syncedThisSession = true;
                    ResendAchievements();
                    ReportStars();
                    Push(true);
                    Synced?.Invoke();
                    done?.Invoke(true);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[PlayGames] sync: " + e.Message);
                    done?.Invoke(false);
                }
                finally
                {
                    syncing = false;
                    Changed?.Invoke();
                }
            });
        }

        /// <summary>Call after every win: achievements, leaderboard and a (throttled) cloud backup.</summary>
        public void OnLevelWon()
        {
            EvaluateAchievements();
            ReportStars();
            pushPending = true;
        }

        public void RequestPush() => pushPending = true;

        /// <summary>Called every frame by the App.</summary>
        public void Tick()
        {
            if (pushPending && Time.unscaledTime - lastPush > PushInterval) Push(false);
        }

        /// <summary>The app is going to the background: back up right away.</summary>
        public void Flush()
        {
            if (pushPending) Push(true);
        }

        void Push(bool force)
        {
            if (!games.IsSignedIn || pushing || (!force && !syncedThisSession)) return;
            pushing = true;
            pushPending = false;
            lastPush = Time.unscaledTime;
            string desc = progress.TotalStars + " stars · " + save.Data.lifetimeCompleted + " levels restored";
            games.SaveCloud(save.ToJson(), TimeSpan.FromSeconds(Math.Max(1, save.Data.playSeconds)), desc, ok =>
            {
                pushing = false;
                if (!ok) pushPending = true;
            });
        }

        void ReportStars() => games.ReportScore(PlayGamesIds.LeaderboardTotalStars, progress.TotalStars);

        void ResendAchievements()
        {
            EvaluateAchievements();
            foreach (var key in save.Data.achievementsUnlocked) games.UnlockAchievement(PlayGamesIds.Achievement(key));
        }

        void EvaluateAchievements()
        {
            var all = LevelLibrary.All;
            int perfect = all.Count(l => progress.Stars(l) >= 3);
            Check(AchievementKeys.FirstFlow, all.Any(progress.Completed));
            Check(AchievementKeys.GardenRestored, WorldDone(1));
            Check(AchievementKeys.WorkshopRestored, WorldDone(2));
            Check(AchievementKeys.CavernsRestored, WorldDone(3));
            Check(AchievementKeys.IslesRestored, WorldDone(4));
            Check(AchievementKeys.Centurion, all.Count(progress.Completed) >= 250);
            var firstCavern = LevelLibrary.FirstInWorld(3);
            Check(AchievementKeys.Alchemist, firstCavern != null && progress.Completed(firstCavern));
            Check(AchievementKeys.Perfectionist10, perfect >= 10);
            Check(AchievementKeys.Perfectionist30, perfect >= 30);
            Check(AchievementKeys.Perfectionist100, perfect >= 100);
            Check(AchievementKeys.Flawless, all.Count > 0 && perfect == all.Count);
        }

        bool WorldDone(int world)
        {
            var levels = LevelLibrary.InWorld(world);
            return levels.Count > 0 && levels.All(progress.Completed);
        }

        void Check(string key, bool earned)
        {
            if (!earned || save.Data.achievementsUnlocked.Contains(key)) return;
            save.Data.achievementsUnlocked.Add(key);
            save.MarkDirty();
            games.UnlockAchievement(PlayGamesIds.Achievement(key));
        }
    }
}
