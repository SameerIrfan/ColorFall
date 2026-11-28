using System;

namespace Colorfall.Services
{
    /// <summary>Tunable economy values (workflow §4 "Economy").</summary>
    public sealed class EconomyConfig
    {
        public int StartCoins = 100;
        public int StartHints = 3;
        public int FirstClearCoins = 10;
        public int CoinsPerExtraStar = 5;
        public int HintCost = 40;
        public int DoubleCoinsMinimumBonus = 10;
        public int FreeCoinsReward = 25;
        public int FreeCoinsPerDay = 5;
        public int MaxAdHintsPerLevel = 3;
    }

    /// <summary>Coins and hint tokens. Every change is saved and reported to analytics.</summary>
    public sealed class EconomyService
    {
        readonly SaveService save;
        readonly IAnalyticsService analytics;
        public readonly EconomyConfig Config;

        public event Action Changed;

        public EconomyService(SaveService save, EconomyConfig config, IAnalyticsService analytics)
        {
            this.save = save;
            Config = config;
            this.analytics = analytics;
        }

        public int Coins => save.Data.coins;
        public int HintTokens => save.Data.hintTokens;

        public void AddCoins(int amount, string source)
        {
            if (amount <= 0) return;
            save.Data.coins += amount;
            save.Save();
            analytics.Log("coins_earned", "amount", amount, "source", source);
            Changed?.Invoke();
        }

        public bool TrySpendCoins(int amount, string sink)
        {
            if (save.Data.coins < amount) return false;
            save.Data.coins -= amount;
            save.Save();
            analytics.Log("coins_spent", "amount", amount, "sink", sink);
            Changed?.Invoke();
            return true;
        }

        public void AddHints(int n, string source)
        {
            if (n <= 0) return;
            save.Data.hintTokens += n;
            save.Save();
            analytics.Log("hints_earned", "amount", n, "source", source);
            Changed?.Invoke();
        }

        public bool TryUseHintToken()
        {
            if (save.Data.hintTokens <= 0) return false;
            save.Data.hintTokens--;
            save.Save();
            Changed?.Invoke();
            return true;
        }

        // Free coins (rewarded video in the Store) — capped per local day
        public int FreeCoinsLeftToday
        {
            get
            {
                string today = DateTime.Now.ToString("yyyy-MM-dd");
                if (save.Data.freeCoinsDay != today) return Config.FreeCoinsPerDay;
                return Math.Max(0, Config.FreeCoinsPerDay - save.Data.freeCoinsToday);
            }
        }

        public void ClaimFreeCoins()
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (save.Data.freeCoinsDay != today) { save.Data.freeCoinsDay = today; save.Data.freeCoinsToday = 0; }
            save.Data.freeCoinsToday++;
            AddCoins(Config.FreeCoinsReward, "rewarded_free_coins");
        }
    }
}
