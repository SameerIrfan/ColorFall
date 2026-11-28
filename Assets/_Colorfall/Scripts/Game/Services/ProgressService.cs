using Colorfall.Levels;
using UnityEngine;

namespace Colorfall.Services
{
    public struct LevelReward
    {
        public bool FirstClear;
        public int NewStars;
        public int Coins;
        public bool UnlockedWorld;
        public int UnlockedWorldIndex;
    }

    /// <summary>Level unlocks, stars and world gating (workflow §4).</summary>
    public sealed class ProgressService
    {
        readonly SaveService save;
        readonly EconomyConfig econ;

        public ProgressService(SaveService save, EconomyConfig econ) { this.save = save; this.econ = econ; }

        public int Stars(LevelDefinition l) => save.Record(l.levelId)?.stars ?? 0;
        public bool Completed(LevelDefinition l) => save.Record(l.levelId)?.completed ?? false;

        public int TotalStars
        {
            get
            {
                int s = 0;
                foreach (var r in save.Data.levels) s += r.stars;
                return s;
            }
        }

        public int StarsInWorld(int world)
        {
            int s = 0;
            foreach (var l in LevelLibrary.InWorld(world)) s += Stars(l);
            return s;
        }

        public int CompletedInWorld(int world)
        {
            int n = 0;
            foreach (var l in LevelLibrary.InWorld(world)) if (Completed(l)) n++;
            return n;
        }

        public bool WorldUnlocked(int world)
        {
            if (world <= 1) return true;
            if (!WorldUnlocked(world - 1)) return false;
            var info = LevelLibrary.World(world);
            int need = Mathf.Min(info.LevelsToUnlock, LevelLibrary.CountInWorld(world - 1));
            return CompletedInWorld(world - 1) >= need;
        }

        public bool IsUnlocked(LevelDefinition l)
        {
            if (l == null) return false;
            if (!WorldUnlocked(l.world)) return false;
            if (l.number == 1) return true;
            var prev = LevelLibrary.ByGlobal(l.GlobalNumber - 1);
            return prev == null || Completed(prev);
        }

        /// <summary>The level the Play button should open: the first unlocked, uncompleted level.</summary>
        public LevelDefinition NextToPlay()
        {
            LevelDefinition lastUnlocked = null;
            foreach (var l in LevelLibrary.All)
            {
                if (!IsUnlocked(l)) break;
                lastUnlocked = l;
                if (!Completed(l)) return l;
            }
            return lastUnlocked ?? (LevelLibrary.Count > 0 ? LevelLibrary.All[0] : null);
        }

        public LevelReward RecordWin(LevelDefinition l, int stars, int moves)
        {
            var r = save.Record(l.levelId, true);
            bool worldLockedBefore = LevelLibrary.Worlds.Length > l.world && !WorldUnlocked(l.world + 1);
            var reward = new LevelReward { FirstClear = !r.completed };
            int newStars = Mathf.Max(0, stars - r.stars);
            reward.NewStars = newStars;
            if (reward.FirstClear)
            {
                reward.Coins = econ.FirstClearCoins + econ.CoinsPerExtraStar * Mathf.Max(0, stars - 1);
                save.Data.lifetimeCompleted++;
            }
            else
            {
                reward.Coins = econ.CoinsPerExtraStar * newStars;
            }
            r.completed = true;
            r.stars = Mathf.Max(r.stars, stars);
            r.bestMoves = r.bestMoves <= 0 ? moves : Mathf.Min(r.bestMoves, moves);
            r.attempts++;
            save.Data.completedSinceInterstitial++;
            if (worldLockedBefore && WorldUnlocked(l.world + 1))
            {
                reward.UnlockedWorld = true;
                reward.UnlockedWorldIndex = l.world + 1;
            }
            save.MarkDirty();
            return reward;
        }

        public void RecordAttempt(LevelDefinition l)
        {
            var r = save.Record(l.levelId, true);
            r.attempts++;
            save.MarkDirty();
        }
    }
}
