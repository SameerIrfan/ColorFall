#if COLORFALL_ADMOB
using System;
using System.Collections.Generic;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace Colorfall.Services
{
    /// <summary>
    /// Google AdMob implementation (workflow P6.3/P6.4): UMP consent first, then rewarded + interstitial ads.
    /// Rewards are granted only from the user-earned-reward callback. Loads retry with exponential back-off.
    /// </summary>
    public sealed class AdMobAdService : IAdService
    {
        readonly AdsConfig cfg;
        // One loaded video per ad unit: placements that share a unit (see AdsConfig.UnitId) share the video.
        readonly Dictionary<string, RewardedAd> rewarded = new Dictionary<string, RewardedAd>();
        readonly Dictionary<string, float> retryDelay = new Dictionary<string, float>();
        readonly HashSet<string> loading = new HashSet<string>();
        InterstitialAd interstitial;
        bool interstitialLoading;
        float interstitialRetry = 2f;
        bool initialized;
        bool showing;

        static readonly AdPlacement[] RewardedPlacements =
        {
            AdPlacement.RewardedHint, AdPlacement.RewardedExtraHint, AdPlacement.RewardedDoubleCoins, AdPlacement.RewardedFreeCoins,
            AdPlacement.RewardedDailyDouble, AdPlacement.RewardedSpin, AdPlacement.RewardedFreeHint,
        };

        public event Action AvailabilityChanged;

        public AdMobAdService(AdsConfig cfg) { this.cfg = cfg; }

        public bool ConsentRequiresPrivacyOptions =>
            ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        public void ShowPrivacyOptions(Action done)
        {
            ConsentForm.ShowPrivacyOptionsForm(err =>
            {
                if (err != null) Debug.LogWarning("[Ads] Privacy options: " + err.Message);
                done?.Invoke();
            });
        }

        public void Initialize(Action done)
        {
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            var request = new ConsentRequestParameters { TagForUnderAgeOfConsent = false };
            bool finished = false;
            void Finish()
            {
                if (finished) return;
                finished = true;
                done?.Invoke();
            }
            try
            {
                ConsentInformation.Update(request, updateError =>
                {
                    if (updateError != null) Debug.LogWarning("[Ads] Consent update: " + updateError.Message);
                    ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                    {
                        if (formError != null) Debug.LogWarning("[Ads] Consent form: " + formError.Message);
                        if (ConsentInformation.CanRequestAds()) StartSdk();
                        Finish();
                    });
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Ads] Consent flow failed: " + e.Message);
                Finish();
            }
            // Never block the game on the ad network: continue after a few seconds regardless.
            Tween.Delayed(6f, Finish);
        }

        void StartSdk()
        {
            if (initialized) return;
            initialized = true;
            MobileAds.Initialize(status =>
            {
                var units = new HashSet<string>();
                foreach (var p in RewardedPlacements) units.Add(cfg.UnitId(p));
                foreach (var u in units) LoadRewarded(u);
                LoadInterstitial();
            });
        }

        // ---------------------------------------------------------------- rewarded

        void LoadRewarded(string p)
        {
            if (!initialized || string.IsNullOrEmpty(p) || loading.Contains(p)) return;
            loading.Add(p);
            RewardedAd.Load(p, new AdRequest(), (ad, error) =>
            {
                loading.Remove(p);
                if (error != null || ad == null)
                {
                    float d = retryDelay.TryGetValue(p, out var x) ? Mathf.Min(64f, x * 2f) : 2f;
                    retryDelay[p] = d;
                    Tween.Delayed(d, () => LoadRewarded(p));
                    return;
                }
                retryDelay[p] = 2f;
                if (rewarded.TryGetValue(p, out var old) && old != null) old.Destroy();
                rewarded[p] = ad;
                AvailabilityChanged?.Invoke();
            });
        }

        public bool IsRewardedReady(AdPlacement p) =>
            !showing && rewarded.TryGetValue(cfg.UnitId(p), out var ad) && ad != null && ad.CanShowAd();

        public void ShowRewarded(AdPlacement p, Action onRewarded, Action onClosed)
        {
            if (!IsRewardedReady(p))
            {
                Shell.App.I?.Overlay.Toast("Video not available right now");
                onClosed?.Invoke();
                return;
            }
            var unit = cfg.UnitId(p);
            var ad = rewarded[unit];
            rewarded.Remove(unit);
            showing = true;
            bool earned = false, closed = false, granted = false, finished = false;
            Shell.App.I?.Audio.PauseAll(true);
            // The reward callback can arrive after the close callback on some devices, so the reward is granted on
            // whichever comes last (closed + earned), and the close is reported after a short grace period.
            void TryGrant()
            {
                if (granted || !earned || !closed) return;
                granted = true;
                onRewarded?.Invoke();
            }
            void Finish()
            {
                if (finished) return;
                finished = true;
                TryGrant();
                onClosed?.Invoke();
            }
            ad.OnAdFullScreenContentClosed += () =>
            {
                showing = false;
                closed = true;
                Shell.App.I?.Audio.PauseAll(false);
                ad.Destroy();
                TryGrant();
                if (granted) Finish(); else Tween.Delayed(0.6f, Finish);
                LoadRewarded(unit);
                AvailabilityChanged?.Invoke();
            };
            ad.OnAdFullScreenContentFailed += err =>
            {
                showing = false;
                Shell.App.I?.Audio.PauseAll(false);
                ad.Destroy();
                finished = true;
                onClosed?.Invoke();
                LoadRewarded(unit);
                AvailabilityChanged?.Invoke();
            };
            ad.Show(reward =>
            {
                earned = true;
                if (closed && !finished) { TryGrant(); Finish(); }
            });
        }

        // ---------------------------------------------------------------- interstitial

        void LoadInterstitial()
        {
            if (!initialized || interstitialLoading) return;
            interstitialLoading = true;
            InterstitialAd.Load(cfg.UnitId(AdPlacement.InterstitialLevelBreak), new AdRequest(), (ad, error) =>
            {
                interstitialLoading = false;
                if (error != null || ad == null)
                {
                    interstitialRetry = Mathf.Min(64f, interstitialRetry * 2f);
                    Tween.Delayed(interstitialRetry, LoadInterstitial);
                    return;
                }
                interstitialRetry = 2f;
                interstitial?.Destroy();
                interstitial = ad;
            });
        }

        public bool IsInterstitialReady => !showing && interstitial != null && interstitial.CanShowAd();

        public void ShowInterstitial(Action onClosed)
        {
            if (!IsInterstitialReady) { onClosed?.Invoke(); return; }
            var ad = interstitial;
            interstitial = null;
            showing = true;
            ad.OnAdFullScreenContentClosed += () =>
            {
                showing = false;
                ad.Destroy();
                onClosed?.Invoke();
                LoadInterstitial();
            };
            ad.OnAdFullScreenContentFailed += err =>
            {
                showing = false;
                ad.Destroy();
                onClosed?.Invoke();
                LoadInterstitial();
            };
            ad.Show();
        }
    }
}
#endif
