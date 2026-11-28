using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Colorfall.Services
{
    [Serializable]
    public sealed class LevelRecord
    {
        public string id;
        public bool completed;
        public int stars;
        public int bestMoves;
        public int attempts;
    }

    /// <summary>Everything persisted locally (GDD 9.2-F). Versioned so it can migrate and later sync to the cloud.</summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public List<LevelRecord> levels = new List<LevelRecord>();
        public int coins = 100;
        public int hintTokens = 3;
        public List<string> ownedProducts = new List<string>();
        public bool removeAds;

        // Settings
        public float musicVolume = 0.65f;
        public float sfxVolume = 1f;
        public bool haptics = true;
        public bool colorblindSymbols = false;
        public bool fastFlow = false;

        // Progress helpers
        public List<string> tutorialsSeen = new List<string>();
        public List<string> piecesSeen = new List<string>();
        public int lifetimeCompleted;
        public int completedSinceInterstitial;
        public long lastInterstitialUtc;
        public long lastRewardedUtc;
        public string freeCoinsDay = "";
        public int freeCoinsToday;
        public bool reviewAsked;
        public int lastPlayedGlobal = 1;
        public string firstLaunchUtc = "";
        public int sessions;

        // Google Play Games
        public bool playGamesAutoSignIn = true;   // false after the player declined; they can still sign in from Settings
        public long progressResetUtc;              // a cloud save older than this is not merged back in
        public long savedUtc;                      // last local change, used to pick between local and cloud
        public List<string> achievementsUnlocked = new List<string>();
        public long playSeconds;

        // Rewards (days are local calendar days since 2020-01-01, see DayClock)
        public int dailyDay;                       // last day the daily bonus was collected
        public int dailyStreak;                    // consecutive days collected
        public bool dailyDoubled;                  // the video "double it" was used for that claim
        public int spinDay;
        public int spinsFreeUsed;
        public int spinsAdUsed;
        public int passUntilDay;                   // Flow Pass is active up to and including this day
        public int passClaimDay;                   // last day the pass gift was collected
        public int freeHintDay;
        public int freeHintsToday;                   // total time in the app (Saved Games uses it to pick the newest save)
    }

    /// <summary>JSON save in persistentDataPath with atomic writes and a backup copy (workflow P3.9).</summary>
    public sealed class SaveService
    {
        public SaveData Data { get; private set; }
        readonly Dictionary<string, LevelRecord> index = new Dictionary<string, LevelRecord>();
        readonly string path;
        readonly string backupPath;
        bool dirty;

        public SaveService(string fileName = "colorfall_save.json")
        {
            path = Path.Combine(Application.persistentDataPath, fileName);
            backupPath = path + ".bak";
            Load();
        }

        public void Load()
        {
            Data = TryRead(path) ?? TryRead(backupPath) ?? new SaveData();
            Migrate(Data);
            index.Clear();
            foreach (var r in Data.levels) if (!string.IsNullOrEmpty(r.id)) index[r.id] = r;
            if (string.IsNullOrEmpty(Data.firstLaunchUtc)) Data.firstLaunchUtc = DateTime.UtcNow.ToString("o");
        }

        static SaveData TryRead(string p)
        {
            try
            {
                if (!File.Exists(p)) return null;
                var json = File.ReadAllText(p);
                if (string.IsNullOrWhiteSpace(json)) return null;
                var d = JsonUtility.FromJson<SaveData>(json);
                return d;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] Could not read " + p + ": " + e.Message);
                return null;
            }
        }

        static void Migrate(SaveData d)
        {
            if (d.levels == null) d.levels = new List<LevelRecord>();
            if (d.ownedProducts == null) d.ownedProducts = new List<string>();
            if (d.tutorialsSeen == null) d.tutorialsSeen = new List<string>();
            if (d.piecesSeen == null) d.piecesSeen = new List<string>();
            if (d.achievementsUnlocked == null) d.achievementsUnlocked = new List<string>();
            // Future schema changes go here, keyed on d.version.
            d.version = SaveData.CurrentVersion;
        }

        public LevelRecord Record(string id, bool create = false)
        {
            if (index.TryGetValue(id, out var r)) return r;
            if (!create) return null;
            r = new LevelRecord { id = id };
            Data.levels.Add(r);
            index[id] = r;
            return r;
        }

        public void MarkDirty() => dirty = true;

        public void SaveIfDirty() { if (dirty) Save(); }

        public void Save()
        {
            dirty = false;
            try
            {
                Data.savedUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                var json = JsonUtility.ToJson(Data, true);
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, json);
                if (!File.Exists(path)) { File.Move(tmp, path); return; }
                try { File.Replace(tmp, path, backupPath, true); }
                catch (Exception)
                {
                    // Some file systems don't support an atomic replace: fall back to copy + move.
                    File.Copy(path, backupPath, true);
                    File.Delete(path);
                    File.Move(tmp, path);
                }
            }
            catch (Exception e)
            {
                Debug.LogError("[Save] Failed: " + e.Message);
            }
        }

        /// <summary>
        /// Delete all progress (Settings → Reset progress, and tests). Things the player paid for (Remove Ads, owned
        /// packs) and their settings survive, so a reset never takes away a purchase.
        /// </summary>
        public void Wipe(bool keepPurchasesAndSettings = true)
        {
            var old = Data;
            Data = new SaveData { firstLaunchUtc = DateTime.UtcNow.ToString("o") };
            if (keepPurchasesAndSettings && old != null)
            {
                Data.ownedProducts = new List<string>(old.ownedProducts);
                Data.removeAds = old.removeAds;
                Data.musicVolume = old.musicVolume;
                Data.sfxVolume = old.sfxVolume;
                Data.haptics = old.haptics;
                Data.colorblindSymbols = old.colorblindSymbols;
                Data.fastFlow = old.fastFlow;
                Data.sessions = old.sessions;
                Data.firstLaunchUtc = old.firstLaunchUtc;
                Data.playGamesAutoSignIn = old.playGamesAutoSignIn;
                Data.passUntilDay = old.passUntilDay;   // a bought Flow Pass survives a reset
                Data.passClaimDay = old.passClaimDay;
            }
            Data.progressResetUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            index.Clear();
            Save();
            Changed?.Invoke();
        }

        /// <summary>Replace everything with <paramref name="d"/> (cloud restore).</summary>
        public void Replace(SaveData d)
        {
            if (d == null) return;
            Migrate(d);
            Data = d;
            index.Clear();
            foreach (var r in Data.levels) if (!string.IsNullOrEmpty(r.id)) index[r.id] = r;
            Save();
            Changed?.Invoke();
        }

        /// <summary>Raised when the whole save is replaced (reset, cloud restore).</summary>
        public event Action Changed;

        public string ToJson() => JsonUtility.ToJson(Data);

        public static SaveData FromJson(string json)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(json)) return null;
                var d = JsonUtility.FromJson<SaveData>(json);
                if (d != null) Migrate(d);
                return d;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] Bad cloud data: " + e.Message);
                return null;
            }
        }
    }
}
