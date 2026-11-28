using System;
using System.Collections.Generic;
using UnityEngine;

namespace Colorfall.Services
{
    /// <summary>
    /// Google Play Games Services (sign-in, cloud save, achievements, leaderboard). Gameplay code only talks to this
    /// interface; the SDK lives in <see cref="GpgsPlayGamesService"/> (Android builds only).
    /// </summary>
    public interface IPlayGamesService
    {
        /// <summary>False until a Play Games app id is configured (Window ▸ Google Play Games ▸ Setup).</summary>
        bool IsAvailable { get; }
        bool IsSignedIn { get; }
        string PlayerName { get; }
        event Action Changed;
        /// <summary>Silent sign-in at start-up (Play Games v2 signs returning players in automatically).</summary>
        void Initialize();
        /// <summary>Interactive sign-in from a button. Calls back with true when signed in.</summary>
        void SignIn(Action<bool> done);
        void ShowAchievements();
        void ShowLeaderboard();
        void UnlockAchievement(string id);
        void ReportScore(string leaderboardId, long score);
        /// <summary>Reads the cloud save (null when there is none or it can't be read).</summary>
        void LoadCloud(Action<string> done);
        void SaveCloud(string json, TimeSpan played, string description, Action<bool> done);
    }

    /// <summary>
    /// Ids from Play Console ▸ Play Games Services ▸ Achievements / Leaderboards (Get resources). Empty ids are skipped,
    /// so the game works before they exist. See Docs/store-listing/play-games.md for the list to create.
    /// </summary>
    public static class PlayGamesIds
    {
        public static readonly Dictionary<string, string> Achievements = new Dictionary<string, string>
        {
            { AchievementKeys.FirstFlow, "" },
            { AchievementKeys.GardenRestored, "" },
            { AchievementKeys.WorkshopRestored, "" },
            { AchievementKeys.CavernsRestored, "" },
            { AchievementKeys.IslesRestored, "" },
            { AchievementKeys.Centurion, "" },
            { AchievementKeys.Alchemist, "" },
            { AchievementKeys.Perfectionist10, "" },
            { AchievementKeys.Perfectionist30, "" },
            { AchievementKeys.Perfectionist100, "" },
            { AchievementKeys.Flawless, "" },
        };

        public const string LeaderboardTotalStars = "";

        public static string Achievement(string key) => Achievements.TryGetValue(key, out var id) ? id : "";
    }

    public static class AchievementKeys
    {
        public const string FirstFlow = "first_flow";
        public const string GardenRestored = "garden_restored";
        public const string WorkshopRestored = "workshop_restored";
        public const string CavernsRestored = "caverns_restored";
        public const string IslesRestored = "isles_restored";
        public const string Centurion = "levels_250";
        public const string Perfectionist100 = "perfect_100";
        public const string Alchemist = "alchemist";
        public const string Perfectionist10 = "perfect_10";
        public const string Perfectionist30 = "perfect_30";
        public const string Flawless = "flawless";
    }

    /// <summary>Release builds without a configured Play Games project, and non-Android players.</summary>
    public sealed class UnavailablePlayGamesService : IPlayGamesService
    {
        public bool IsAvailable => false;
        public bool IsSignedIn => false;
        public string PlayerName => "";
        public event Action Changed { add { } remove { } }
        public void Initialize() { }
        public void SignIn(Action<bool> done) => done?.Invoke(false);
        public void ShowAchievements() { }
        public void ShowLeaderboard() { }
        public void UnlockAchievement(string id) { }
        public void ReportScore(string leaderboardId, long score) { }
        public void LoadCloud(Action<string> done) => done?.Invoke(null);
        public void SaveCloud(string json, TimeSpan played, string description, Action<bool> done) => done?.Invoke(false);
    }

    /// <summary>Editor / capture stand-in: a pretend player whose "cloud" is a PlayerPrefs entry.</summary>
    public sealed class FakePlayGamesService : IPlayGamesService
    {
        const string Key = "Colorfall.FakeCloudSave";
        bool signedIn;
        public bool IsAvailable => true;
        public bool IsSignedIn => signedIn;
        public string PlayerName => signedIn ? "Test Player" : "";
        public event Action Changed;
        public void Initialize() { }
        public void SignIn(Action<bool> done)
        {
            signedIn = true;
            Changed?.Invoke();
            done?.Invoke(true);
        }
        public void ShowAchievements() => Shell.App.I?.Overlay.Toast("Achievements open here on a phone");
        public void ShowLeaderboard() => Shell.App.I?.Overlay.Toast("The leaderboard opens here on a phone");
        public void UnlockAchievement(string id) => Debug.Log("[PlayGames] unlock " + id);
        public void ReportScore(string leaderboardId, long score) => Debug.Log("[PlayGames] score " + score);
        public void LoadCloud(Action<string> done) => done?.Invoke(signedIn ? PlayerPrefs.GetString(Key, null) : null);
        public void SaveCloud(string json, TimeSpan played, string description, Action<bool> done)
        {
            if (!signedIn) { done?.Invoke(false); return; }
            PlayerPrefs.SetString(Key, json);
            PlayerPrefs.Save();
            done?.Invoke(true);
        }
    }

    /// <summary>
    /// Merges two saves of the same player (this device + the cloud). Progress is never lost: per-level stars and
    /// completion take the best of both, purchases are united; coins and hints come from the most recent save.
    /// </summary>
    public static class SaveMerge
    {
        public static bool HasProgress(SaveData d) => d != null && (d.lifetimeCompleted > 0 || d.levels.Exists(l => l.completed));

        public static SaveData Merge(SaveData local, SaveData cloud)
        {
            if (cloud == null) return local;
            if (local == null) return cloud;
            // A reset on one device wins over older progress from the other.
            if (local.progressResetUtc > 0 && cloud.savedUtc > 0 && cloud.savedUtc < local.progressResetUtc) return local;
            if (cloud.progressResetUtc > 0 && local.savedUtc < cloud.progressResetUtc) return KeepDeviceSettings(Clone(cloud), local);
            if (!HasProgress(cloud) && cloud.ownedProducts.Count == 0) return local;
            if (!HasProgress(local) && local.ownedProducts.Count == 0) return KeepDeviceSettings(Clone(cloud), local);

            var m = Clone(local);
            bool cloudNewer = cloud.savedUtc > local.savedUtc;
            var byId = new Dictionary<string, LevelRecord>();
            foreach (var r in m.levels) if (!string.IsNullOrEmpty(r.id)) byId[r.id] = r;
            foreach (var c in cloud.levels)
            {
                if (string.IsNullOrEmpty(c.id)) continue;
                if (!byId.TryGetValue(c.id, out var r))
                {
                    r = new LevelRecord { id = c.id, completed = c.completed, stars = c.stars, bestMoves = c.bestMoves, attempts = c.attempts };
                    m.levels.Add(r);
                    byId[c.id] = r;
                    continue;
                }
                r.completed |= c.completed;
                r.stars = Math.Max(r.stars, c.stars);
                if (c.bestMoves > 0) r.bestMoves = r.bestMoves > 0 ? Math.Min(r.bestMoves, c.bestMoves) : c.bestMoves;
                r.attempts = Math.Max(r.attempts, c.attempts);
            }
            if (cloudNewer)
            {
                m.coins = cloud.coins;
                m.hintTokens = cloud.hintTokens;
            }
            Union(m.ownedProducts, cloud.ownedProducts);
            Union(m.tutorialsSeen, cloud.tutorialsSeen);
            Union(m.piecesSeen, cloud.piecesSeen);
            Union(m.achievementsUnlocked, cloud.achievementsUnlocked);
            m.removeAds |= cloud.removeAds;
            m.reviewAsked |= cloud.reviewAsked;
            m.lifetimeCompleted = Math.Max(m.lifetimeCompleted, cloud.lifetimeCompleted);
            m.lastPlayedGlobal = Math.Max(m.lastPlayedGlobal, cloud.lastPlayedGlobal);
            m.progressResetUtc = Math.Max(m.progressResetUtc, cloud.progressResetUtc);
            m.passUntilDay = Math.Max(m.passUntilDay, cloud.passUntilDay);
            m.passClaimDay = Math.Max(m.passClaimDay, cloud.passClaimDay);
            if (cloud.dailyDay > m.dailyDay) { m.dailyDay = cloud.dailyDay; m.dailyStreak = cloud.dailyStreak; m.dailyDoubled = cloud.dailyDoubled; }
            return m;
        }

        static SaveData KeepDeviceSettings(SaveData m, SaveData device)
        {
            m.musicVolume = device.musicVolume;
            m.sfxVolume = device.sfxVolume;
            m.haptics = device.haptics;
            m.colorblindSymbols = device.colorblindSymbols;
            m.fastFlow = device.fastFlow;
            m.sessions = device.sessions;
            m.lastInterstitialUtc = device.lastInterstitialUtc;
            m.lastRewardedUtc = device.lastRewardedUtc;
            m.freeCoinsDay = device.freeCoinsDay;
            m.freeCoinsToday = device.freeCoinsToday;
            Union(m.ownedProducts, device.ownedProducts);
            m.removeAds |= device.removeAds;
            m.passUntilDay = Math.Max(m.passUntilDay, device.passUntilDay);
            m.passClaimDay = Math.Max(m.passClaimDay, device.passClaimDay);
            return m;
        }

        static void Union(List<string> into, List<string> from)
        {
            if (from == null) return;
            foreach (var s in from) if (!into.Contains(s)) into.Add(s);
        }

        static SaveData Clone(SaveData d) => SaveService.FromJson(JsonUtility.ToJson(d));
    }
}
