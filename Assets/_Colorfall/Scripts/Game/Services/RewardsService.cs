using System;

namespace Colorfall.Services
{
    /// <summary>A bundle of coins and/or hints.</summary>
    public struct Prize
    {
        public int Coins, Hints;
        public Prize(int coins, int hints) { Coins = coins; Hints = hints; }
        public Prize Times(int k) => new Prize(Coins * k, Hints * k);
        public override string ToString()
        {
            if (Coins > 0 && Hints > 0) return Coins + " coins + " + Hints + (Hints == 1 ? " hint" : " hints");
            if (Hints > 0) return Hints + (Hints == 1 ? " hint" : " hints");
            return Coins + " coins";
        }
    }

    /// <summary>Tunable values for the reward features (daily bonus, lucky spin, Flow Pass, reward videos).</summary>
    public sealed class RewardsConfig
    {
        /// <summary>7-day login calendar; day 7 is the gift box, then the cycle starts again.</summary>
        public readonly Prize[] Daily =
        {
            new Prize(50, 0), new Prize(0, 1), new Prize(100, 0), new Prize(0, 2),
            new Prize(150, 0), new Prize(0, 3), new Prize(300, 3),
        };

        /// <summary>Wheel segments clockwise from the top; must match the colours of the wheel sprite.</summary>
        public readonly Prize[] Wheel =
        {
            new Prize(30, 0), new Prize(0, 1), new Prize(60, 0), new Prize(0, 2),
            new Prize(100, 0), new Prize(40, 0), new Prize(0, 3), new Prize(300, 0),
        };
        public readonly int[] WheelWeights = { 22, 18, 18, 10, 12, 14, 4, 2 };

        public int FreeSpinsPerDay = 1;
        public int AdSpinsPerDay = 3;
        public int DailyDoubleAdsPerDay = 1;
        public int FreeHintVideosPerDay = 3;

        public int PassDays = 30;
        public Prize PassDaily = new Prize(100, 1);
        public int PassExtraSpins = 1;
    }

    /// <summary>Local calendar day number (days since 2020-01-01). Replaceable in tests.</summary>
    public static class DayClock
    {
        public static Func<DateTime> Now = () => DateTime.Now;
        static readonly DateTime Epoch = new DateTime(2020, 1, 1);
        public static int Today => (int)(Now().Date - Epoch).TotalDays;
    }

    /// <summary>
    /// The rules, on plain save data (no Unity, no I/O) so they can be unit-tested. Days are local calendar days;
    /// moving the clock backwards never grants anything extra.
    /// </summary>
    public static class RewardsLogic
    {
        // ------------------------------------------------------------ daily bonus

        public static bool CanClaimDaily(SaveData d, int today) => today > d.dailyDay;

        /// <summary>Index (0..6) of the reward that a claim today gives (or gave, if already claimed).</summary>
        public static int DailyIndex(SaveData d, int today)
        {
            if (!CanClaimDaily(d, today)) return Math.Max(0, d.dailyStreak - 1) % 7;
            bool continues = d.dailyDay == today - 1;
            return (continues ? d.dailyStreak : 0) % 7;
        }

        /// <summary>Calendar days already collected in the current 7-day cycle (for the ticks on the calendar).</summary>
        public static int DailyCollectedInCycle(SaveData d, int today)
        {
            if (!CanClaimDaily(d, today)) return (d.dailyStreak - 1) % 7 + 1;
            return d.dailyDay == today - 1 ? d.dailyStreak % 7 : 0;
        }

        public static Prize ClaimDaily(SaveData d, RewardsConfig cfg, int today)
        {
            if (!CanClaimDaily(d, today)) return default;
            int idx = DailyIndex(d, today);
            d.dailyStreak = d.dailyDay == today - 1 ? d.dailyStreak + 1 : 1;
            d.dailyDay = today;
            d.dailyDoubled = false;
            return cfg.Daily[idx];
        }

        /// <summary>The "watch a video to double it" bonus: once, on the day of the claim.</summary>
        public static bool CanDoubleDaily(SaveData d, int today) => d.dailyDay == today && !d.dailyDoubled;

        public static Prize DoubleDaily(SaveData d, RewardsConfig cfg, int today)
        {
            if (!CanDoubleDaily(d, today)) return default;
            d.dailyDoubled = true;
            return cfg.Daily[DailyIndex(d, today)];
        }

        // ------------------------------------------------------------ lucky spin

        static void RollSpinDay(SaveData d, int today)
        {
            if (d.spinDay == today) return;
            d.spinDay = today;
            d.spinsFreeUsed = 0;
            d.spinsAdUsed = 0;
        }

        public static int FreeSpinsLeft(SaveData d, RewardsConfig cfg, int today)
        {
            int used = d.spinDay == today ? d.spinsFreeUsed : 0;
            int allowance = cfg.FreeSpinsPerDay + (PassActive(d, today) ? cfg.PassExtraSpins : 0);
            return Math.Max(0, allowance - used);
        }

        public static int AdSpinsLeft(SaveData d, RewardsConfig cfg, int today) =>
            Math.Max(0, cfg.AdSpinsPerDay - (d.spinDay == today ? d.spinsAdUsed : 0));

        /// <summary>Picks the segment (weighted) and books the spin. Returns -1 if no spin is available.</summary>
        public static int Spin(SaveData d, RewardsConfig cfg, int today, bool viaAd, Random rnd)
        {
            if (today < d.spinDay) return -1;
            RollSpinDay(d, today);
            if (viaAd) { if (AdSpinsLeft(d, cfg, today) <= 0) return -1; d.spinsAdUsed++; }
            else { if (FreeSpinsLeft(d, cfg, today) <= 0) return -1; d.spinsFreeUsed++; }
            int total = 0;
            foreach (var w in cfg.WheelWeights) total += w;
            int roll = rnd.Next(total);
            for (int i = 0; i < cfg.WheelWeights.Length; i++)
            {
                if (roll < cfg.WheelWeights[i]) return i;
                roll -= cfg.WheelWeights[i];
            }
            return 0;
        }

        // ------------------------------------------------------------ Flow Pass

        public static bool PassActive(SaveData d, int today) => d.passUntilDay >= today;
        public static int PassDaysLeft(SaveData d, int today) => PassActive(d, today) ? d.passUntilDay - today + 1 : 0;

        /// <summary>Adds days to the pass (buying again while active extends it).</summary>
        public static void ExtendPass(SaveData d, int today, int days) => d.passUntilDay = Math.Max(d.passUntilDay, today - 1) + days;

        public static bool CanClaimPassDaily(SaveData d, int today) => PassActive(d, today) && today > d.passClaimDay;

        public static Prize ClaimPassDaily(SaveData d, RewardsConfig cfg, int today)
        {
            if (!CanClaimPassDaily(d, today)) return default;
            d.passClaimDay = today;
            return cfg.PassDaily;
        }

        // ------------------------------------------------------------ free hint videos

        public static int FreeHintVideosLeft(SaveData d, RewardsConfig cfg, int today) =>
            Math.Max(0, cfg.FreeHintVideosPerDay - (d.freeHintDay == today ? d.freeHintsToday : 0));

        public static bool BookFreeHintVideo(SaveData d, RewardsConfig cfg, int today)
        {
            if (today < d.freeHintDay || FreeHintVideosLeft(d, cfg, today) <= 0) return false;
            if (d.freeHintDay != today) { d.freeHintDay = today; d.freeHintsToday = 0; }
            d.freeHintsToday++;
            return true;
        }
    }

    /// <summary>The reward features on top of the save, economy and analytics (what the UI calls).</summary>
    public sealed class RewardsService
    {
        readonly SaveService save;
        readonly EconomyService economy;
        readonly IAnalyticsService analytics;
        readonly Random rnd = new Random();
        public readonly RewardsConfig Config = new RewardsConfig();

        /// <summary>Raised whenever something becomes claimed (badges refresh).</summary>
        public event Action Changed;

        public RewardsService(SaveService save, EconomyService economy, IAnalyticsService analytics)
        {
            this.save = save;
            this.economy = economy;
            this.analytics = analytics;
        }

        SaveData D => save.Data;
        static int Today => DayClock.Today;

        void Give(Prize p, string source)
        {
            if (p.Coins > 0) economy.AddCoins(p.Coins, source);
            if (p.Hints > 0) economy.AddHints(p.Hints, source);
            save.Save();
            analytics.Log("reward_claimed", "source", source, "coins", p.Coins, "hints", p.Hints);
            Changed?.Invoke();
        }

        /// <summary>True when the player has something free to collect (red dot on the home screen).</summary>
        public bool AnythingToClaim => CanClaimDaily || FreeSpinsLeft > 0 || CanClaimPassDaily;

        // daily bonus
        public bool CanClaimDaily => RewardsLogic.CanClaimDaily(D, Today);
        public int DailyIndex => RewardsLogic.DailyIndex(D, Today);
        public int DailyCollectedInCycle => RewardsLogic.DailyCollectedInCycle(D, Today);
        public bool CanDoubleDaily => RewardsLogic.CanDoubleDaily(D, Today);

        public Prize ClaimDaily()
        {
            var p = RewardsLogic.ClaimDaily(D, Config, Today);
            Give(p, "daily_bonus");
            return p;
        }

        /// <summary>Call only from the rewarded video's earned-reward callback.</summary>
        public Prize DoubleDaily()
        {
            var p = RewardsLogic.DoubleDaily(D, Config, Today);
            Give(p, "daily_bonus_video");
            return p;
        }

        // lucky spin
        public int FreeSpinsLeft => RewardsLogic.FreeSpinsLeft(D, Config, Today);
        public int AdSpinsLeft => RewardsLogic.AdSpinsLeft(D, Config, Today);

        /// <summary>Spins (the prize is granted at once, so closing the app mid-animation loses nothing). -1 = no spin left.</summary>
        public int Spin(bool viaAd)
        {
            int seg = RewardsLogic.Spin(D, Config, Today, viaAd, rnd);
            if (seg >= 0) Give(Config.Wheel[seg], viaAd ? "lucky_spin_video" : "lucky_spin");
            return seg;
        }

        // Flow Pass
        public bool PassActive => RewardsLogic.PassActive(D, Today);
        public int PassDaysLeft => RewardsLogic.PassDaysLeft(D, Today);
        public bool CanClaimPassDaily => RewardsLogic.CanClaimPassDaily(D, Today);

        public Prize ClaimPassDaily()
        {
            var p = RewardsLogic.ClaimPassDaily(D, Config, Today);
            Give(p, "flow_pass_daily");
            return p;
        }

        /// <summary>Called by Entitlements when a Flow Pass purchase is granted.</summary>
        public void ExtendPass(int days)
        {
            RewardsLogic.ExtendPass(D, Today, days);
            save.Save();
            Changed?.Invoke();
        }

        // free hint videos
        public int FreeHintVideosLeft => RewardsLogic.FreeHintVideosLeft(D, Config, Today);

        /// <summary>Call only from the rewarded video's earned-reward callback.</summary>
        public bool GrantFreeHintVideo()
        {
            if (!RewardsLogic.BookFreeHintVideo(D, Config, Today)) return false;
            Give(new Prize(0, 1), "free_hint_video");
            return true;
        }
    }
}
