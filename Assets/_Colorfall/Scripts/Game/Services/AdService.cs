using System;
using UnityEngine;

namespace Colorfall.Services
{
    /// <summary>Ad placements (workflow §4). Rewarded ones always give the player something; none is required to finish a level.</summary>
    public enum AdPlacement
    {
        RewardedHint,
        RewardedExtraHint,
        RewardedDoubleCoins,
        RewardedFreeCoins,
        RewardedDailyDouble,
        RewardedSpin,
        RewardedFreeHint,
        InterstitialLevelBreak,
    }

    public static class AdPlacementExt
    {
        public static bool IsRewarded(this AdPlacement p) => p != AdPlacement.InterstitialLevelBreak;
    }

    /// <summary>Ad unit ids + frequency rules. Test ids are Google's public sample units (safe to click).</summary>
    public sealed class AdsConfig
    {
        // Google's official Android test IDs (https://developers.google.com/admob/android/test-ads)
        public const string TestAppId = "ca-app-pub-3940256099942544~3347511713";
        public const string TestRewarded = "ca-app-pub-3940256099942544/5224354917";
        public const string TestInterstitial = "ca-app-pub-3940256099942544/1033173712";

        // Live ids: fill in after creating the AdMob app (workflow P8.6), then build a release.
        public string LiveAppId = "";
        public string LiveRewardedHint = "";
        public string LiveRewardedExtraHint = "";
        public string LiveRewardedDoubleCoins = "";
        public string LiveRewardedFreeCoins = "";
        // Optional extra units (each falls back to Rewarded_FreeCoins, then Rewarded_Hint, when left empty)
        public string LiveRewardedDailyDouble = "";
        public string LiveRewardedSpin = "";
        public string LiveRewardedFreeHint = "";
        public string LiveInterstitial = "";

        /// <summary>Release builds use live ids only when all of them are filled in; otherwise test ids.</summary>
        public bool UseTestAds => Debug.isDebugBuild || string.IsNullOrEmpty(LiveRewardedHint) || string.IsNullOrEmpty(LiveInterstitial);

        // Interstitial frequency rules
        public int LevelsBetweenInterstitials = 4;
        public int MinLifetimeLevelsBeforeInterstitials = 6;
        public float MinSecondsBetweenInterstitials = 180f;
        public float MinSecondsAfterRewarded = 90f;

        static string Or(string a, string b) => string.IsNullOrEmpty(a) ? b : a;

        public string UnitId(AdPlacement p)
        {
            if (UseTestAds) return p.IsRewarded() ? TestRewarded : TestInterstitial;
            switch (p)
            {
                case AdPlacement.RewardedHint: return LiveRewardedHint;
                case AdPlacement.RewardedExtraHint: return string.IsNullOrEmpty(LiveRewardedExtraHint) ? LiveRewardedHint : LiveRewardedExtraHint;
                case AdPlacement.RewardedDoubleCoins: return string.IsNullOrEmpty(LiveRewardedDoubleCoins) ? LiveRewardedHint : LiveRewardedDoubleCoins;
                case AdPlacement.RewardedFreeCoins: return string.IsNullOrEmpty(LiveRewardedFreeCoins) ? LiveRewardedHint : LiveRewardedFreeCoins;
                case AdPlacement.RewardedDailyDouble: return Or(LiveRewardedDailyDouble, UnitId(AdPlacement.RewardedFreeCoins));
                case AdPlacement.RewardedSpin: return Or(LiveRewardedSpin, UnitId(AdPlacement.RewardedFreeCoins));
                case AdPlacement.RewardedFreeHint: return Or(LiveRewardedFreeHint, UnitId(AdPlacement.RewardedHint));
                default: return LiveInterstitial;
            }
        }
    }

    public interface IAdService
    {
        void Initialize(Action done);
        bool IsRewardedReady(AdPlacement p);
        /// <summary>Show a rewarded video. <paramref name="onRewarded"/> runs only when the user earned the reward; <paramref name="onClosed"/> always runs last.</summary>
        void ShowRewarded(AdPlacement p, Action onRewarded, Action onClosed);
        bool IsInterstitialReady { get; }
        void ShowInterstitial(Action onClosed);
        /// <summary>Raised when availability changes, so buttons can enable/disable.</summary>
        event Action AvailabilityChanged;
        bool ConsentRequiresPrivacyOptions { get; }
        void ShowPrivacyOptions(Action done);
    }

    /// <summary>Applies the interstitial rules from <see cref="AdsConfig"/> and keeps ads away from gameplay.</summary>
    public sealed class AdPolicy
    {
        readonly SaveService save;
        readonly AdsConfig cfg;

        public AdPolicy(SaveService save, AdsConfig cfg) { this.save = save; this.cfg = cfg; }

        static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        public bool AdsRemoved => save.Data.removeAds;

        /// <summary>The Flow Pass also switches interstitials off while it's active.</summary>
        public bool PassActive => RewardsLogic.PassActive(save.Data, DayClock.Today);

        public bool InterstitialDue()
        {
            var d = save.Data;
            if (d.removeAds || PassActive) return false;
            if (d.lifetimeCompleted < cfg.MinLifetimeLevelsBeforeInterstitials) return false;
            if (d.completedSinceInterstitial < cfg.LevelsBetweenInterstitials) return false;
            if (Now - d.lastInterstitialUtc < cfg.MinSecondsBetweenInterstitials) return false;
            if (Now - d.lastRewardedUtc < cfg.MinSecondsAfterRewarded) return false;
            return true;
        }

        public void NoteInterstitialShown()
        {
            save.Data.lastInterstitialUtc = Now;
            save.Data.completedSinceInterstitial = 0;
            save.Save();
        }

        public void NoteRewardedShown()
        {
            save.Data.lastRewardedUtc = Now;
            save.MarkDirty();
        }
    }

    /// <summary>
    /// Stand-in used in the editor and whenever the real SDK isn't present. A presenter (set by the UI)
    /// shows a short "test video" card, so every reward flow can be exercised without an ad network.
    /// </summary>
    public sealed class FakeAdService : IAdService
    {
        public static Action<string, float, Action<bool>> Presenter; // (label, seconds, done(completed))
        public event Action AvailabilityChanged;
        public bool ConsentRequiresPrivacyOptions => false;
        public void ShowPrivacyOptions(Action done) => done?.Invoke();

        public void Initialize(Action done) { done?.Invoke(); AvailabilityChanged?.Invoke(); }
        public bool IsRewardedReady(AdPlacement p) => true;
        public bool IsInterstitialReady => true;

        public void ShowRewarded(AdPlacement p, Action onRewarded, Action onClosed)
        {
            if (Presenter == null) { onRewarded?.Invoke(); onClosed?.Invoke(); return; }
            Presenter("Test video · " + p, 2.5f, completed =>
            {
                if (completed) onRewarded?.Invoke();
                onClosed?.Invoke();
            });
        }

        public void ShowInterstitial(Action onClosed)
        {
            if (Presenter == null) { onClosed?.Invoke(); return; }
            Presenter("Test interstitial", 1.5f, _ => onClosed?.Invoke());
        }
    }
}
