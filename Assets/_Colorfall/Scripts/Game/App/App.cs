using System;
using Colorfall.Levels;
using Colorfall.Services;
using Colorfall.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Colorfall.Shell
{
    /// <summary>
    /// Application root: owns every service (one instance, DontDestroyOnLoad). Scenes call <see cref="Ensure"/>
    /// so any scene can be opened directly in the editor.
    /// </summary>
    public sealed class App : MonoBehaviour
    {
        public static App I { get; private set; }

        public SaveService Save { get; private set; }
        public ProgressService Progress { get; private set; }
        public EconomyService Economy { get; private set; }
        public AudioService Audio { get; private set; }
        public HapticsService Haptics { get; private set; }
        public IAnalyticsService Analytics { get; private set; }
        public IAdService Ads { get; private set; }
        public AdPolicy AdPolicy { get; private set; }
        public AdsConfig AdsConfig { get; private set; }
        public Entitlements Entitlements { get; private set; }
        public IStoreService Store { get; private set; }
        public GamesHub Games { get; private set; }
        public RewardsService Rewards { get; private set; }
        /// <summary>The daily bonus pops up by itself at most once per app session.</summary>
        public bool DailyPopupShownThisSession;
        public Overlay Overlay { get; private set; }

        /// <summary>Global level number to open when the Game scene loads.</summary>
        public int PendingLevel = 1;
        /// <summary>Menu screen to show when returning to the Menu scene.</summary>
        public string PendingMenuScreen = "";

        public bool ServicesReady { get; private set; }

        public static App Ensure()
        {
            if (I != null) return I;
            var go = new GameObject("[App]");
            DontDestroyOnLoad(go);
            I = go.AddComponent<App>();
            I.Create();
            return I;
        }

        void Create()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;

            Analytics = new DebugAnalyticsService();
            Save = new SaveService();
            Save.Data.sessions++;
            var econCfg = new EconomyConfig();
            Economy = new EconomyService(Save, econCfg, Analytics);
            Progress = new ProgressService(Save, econCfg);
            Audio = new AudioService(Save, gameObject);
            Haptics = new HapticsService(Save);
            AdsConfig = new AdsConfig();
            AdPolicy = new AdPolicy(Save, AdsConfig);
            Entitlements = new Entitlements(Save, Economy);
            Rewards = new RewardsService(Save, Economy, Analytics);
            Entitlements.ExtendPass = days => Rewards.ExtendPass(days);
            Ads = AdServiceFactory.Create(AdsConfig);
            Store = StoreServiceFactory.Create(Entitlements);
            Games = new GamesHub(PlayGamesFactory.Create(), Save, Progress);
            Overlay = Overlay.Create(transform);
            FakeAdService.Presenter = (label, seconds, done) => Overlay.ShowFakeAd(label, seconds, done);
            QualityTier.ApplyAuto(Save);
            Save.Save();
#if UNITY_EDITOR
            // Level Editor "Play-test" opens the Game scene directly with this level.
            PendingLevel = UnityEditor.EditorPrefs.GetInt("Colorfall.PlayTestLevel", Save.Data.lastPlayedGlobal);
#endif
            CaptureDirector.TryStart(this);
        }

        /// <summary>Consent → ads → store. Calls back when the app can continue.</summary>
        public void InitServices(Action done)
        {
            if (ServicesReady) { done?.Invoke(); return; }
            Ads.Initialize(() =>
            {
                Store.Initialize(() =>
                {
                    ServicesReady = true;
                    Games.Initialize(); // silent sign-in; the cloud merge follows in the background
                    done?.Invoke();
                });
            });
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused) return;
            Save?.Save();
            Games?.Flush();
        }

        void OnApplicationQuit() => Save?.Save();

        double playClock;

        void LateUpdate()
        {
            playClock += Time.unscaledDeltaTime;
            if (playClock >= 1.0 && Save != null)
            {
                long whole = (long)playClock;
                Save.Data.playSeconds += whole;
                playClock -= whole;
            }
            Save?.SaveIfDirty();
            Games?.Tick();
        }

        // ---------------------------------------------------------------- navigation

        public void OpenLevel(int globalNumber)
        {
            PendingLevel = globalNumber;
            Save.Data.lastPlayedGlobal = globalNumber;
            Save.MarkDirty();
            Overlay.FadeToScene("Game");
        }

        public void OpenMenu(string screen = "")
        {
            PendingMenuScreen = screen;
            Overlay.FadeToScene("Menu");
        }

        public static LevelDefinition CurrentLevel => LevelLibrary.ByGlobal(I != null ? I.PendingLevel : 1) ?? (LevelLibrary.Count > 0 ? LevelLibrary.All[0] : null);
    }

    /// <summary>Chooses Low/Medium/High on first launch from device memory and GPU (workflow P4.9).</summary>
    public static class QualityTier
    {
        public static void ApplyAuto(SaveService save)
        {
            int mem = SystemInfo.systemMemorySize;
            int tier;
            if (Application.isEditor || Application.platform == RuntimePlatform.WindowsPlayer) tier = 2;
            else if (mem < 3500 || SystemInfo.graphicsMemorySize < 600) tier = 0;
            else if (mem < 6000) tier = 1;
            else tier = 2;
            QualitySettings.SetQualityLevel(Mathf.Clamp(tier, 0, QualitySettings.names.Length - 1), true);
            Application.targetFrameRate = tier == 0 ? 30 : 60;
        }
    }

    public static class AdServiceFactory
    {
        public static IAdService Create(AdsConfig cfg)
        {
#if COLORFALL_ADMOB && UNITY_ANDROID && !UNITY_EDITOR
            return new AdMobAdService(cfg);
#else
            return new FakeAdService();
#endif
        }
    }

    public static class PlayGamesFactory
    {
        public static IPlayGamesService Create()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            // The SDK may only start once a Play Games project id is configured; until then the button explains why.
            if (GpgsPlayGamesService.Configured) return new GpgsPlayGamesService();
            return new UnavailablePlayGamesService();
#else
            if (Application.isEditor || Application.platform == RuntimePlatform.WindowsPlayer) return new FakePlayGamesService();
            return new UnavailablePlayGamesService();
#endif
        }
    }

    public static class StoreServiceFactory
    {
        public static IStoreService Create(Entitlements ent)
        {
#if COLORFALL_IAP && UNITY_ANDROID && !UNITY_EDITOR
            return new UnityIapStoreService(ent);
#else
            if (Application.isEditor || Debug.isDebugBuild) return new FakeStoreService(ent);
            return new UnavailableStoreService();
#endif
        }
    }
}
