#if UNITY_ANDROID
using System;
using System.Text;
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using GooglePlayGames.BasicApi.SavedGame;
using UnityEngine;

namespace Colorfall.Services
{
    /// <summary>
    /// Google Play Games Services v2 through the official Unity plugin. Sign-in is automatic for returning players;
    /// the Settings button calls the interactive flow. Progress is stored in one Saved Games snapshot.
    /// </summary>
    public sealed class GpgsPlayGamesService : IPlayGamesService
    {
        const string SnapshotName = "colorfall_progress";
        bool activated;
        bool signedIn;
        string playerName = "";

        public event Action Changed;

        /// <summary>True once the Play Games app id has been set up (otherwise the SDK must not be started).</summary>
        public static bool Configured
        {
            get
            {
                var s = PlayGamesSettings.LoadInstance();
                return s != null && !string.IsNullOrEmpty(s.AppId);
            }
        }

        public bool IsAvailable => Configured;
        public bool IsSignedIn => signedIn;
        public string PlayerName => playerName;

        void Activate()
        {
            if (activated) return;
            activated = true;
            PlayGamesPlatform.DebugLogEnabled = Debug.isDebugBuild;
            PlayGamesPlatform.Activate();
        }

        public void Initialize()
        {
            if (!Configured) return;
            try
            {
                Activate();
                PlayGamesPlatform.Instance.Authenticate(OnAuth);
            }
            catch (Exception e) { Debug.LogWarning("[PlayGames] " + e.Message); }
        }

        public void SignIn(Action<bool> done)
        {
            if (!Configured) { done?.Invoke(false); return; }
            if (signedIn) { done?.Invoke(true); return; }
            try
            {
                Activate();
                PlayGamesPlatform.Instance.ManuallyAuthenticate(status =>
                {
                    OnAuth(status);
                    done?.Invoke(signedIn);
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PlayGames] " + e.Message);
                done?.Invoke(false);
            }
        }

        void OnAuth(SignInStatus status)
        {
            signedIn = status == SignInStatus.Success;
            playerName = "";
            if (signedIn)
            {
                try { playerName = PlayGamesPlatform.Instance.GetUserDisplayName() ?? ""; } catch (Exception) { }
            }
            Debug.Log("[PlayGames] sign-in: " + status);
            Changed?.Invoke();
        }

        public void ShowAchievements()
        {
            if (signedIn) PlayGamesPlatform.Instance.ShowAchievementsUI();
        }

        public void ShowLeaderboard()
        {
            if (!signedIn) return;
            if (string.IsNullOrEmpty(PlayGamesIds.LeaderboardTotalStars)) PlayGamesPlatform.Instance.ShowLeaderboardUI();
            else PlayGamesPlatform.Instance.ShowLeaderboardUI(PlayGamesIds.LeaderboardTotalStars);
        }

        public void UnlockAchievement(string id)
        {
            if (signedIn && !string.IsNullOrEmpty(id)) PlayGamesPlatform.Instance.UnlockAchievement(id, null);
        }

        public void ReportScore(string leaderboardId, long score)
        {
            if (signedIn && !string.IsNullOrEmpty(leaderboardId)) PlayGamesPlatform.Instance.ReportScore(score, leaderboardId, ok => { });
        }

        ISavedGameClient Saves => PlayGamesPlatform.Instance.SavedGame;

        public void LoadCloud(Action<string> done)
        {
            if (!signedIn) { done?.Invoke(null); return; }
            try
            {
                Saves.OpenWithAutomaticConflictResolution(SnapshotName, DataSource.ReadNetworkOnly, ConflictResolutionStrategy.UseLongestPlaytime, (status, meta) =>
                {
                    if (status != SavedGameRequestStatus.Success || meta == null) { done?.Invoke(null); return; }
                    Saves.ReadBinaryData(meta, (st, bytes) =>
                    {
                        if (st != SavedGameRequestStatus.Success || bytes == null || bytes.Length == 0) { done?.Invoke(null); return; }
                        done?.Invoke(Encoding.UTF8.GetString(bytes));
                    });
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PlayGames] load: " + e.Message);
                done?.Invoke(null);
            }
        }

        public void SaveCloud(string json, TimeSpan played, string description, Action<bool> done)
        {
            if (!signedIn) { done?.Invoke(false); return; }
            try
            {
                Saves.OpenWithAutomaticConflictResolution(SnapshotName, DataSource.ReadCacheOrNetwork, ConflictResolutionStrategy.UseLongestPlaytime, (status, meta) =>
                {
                    if (status != SavedGameRequestStatus.Success || meta == null) { done?.Invoke(false); return; }
                    var update = new SavedGameMetadataUpdate.Builder()
                        .WithUpdatedDescription(description)
                        .WithUpdatedPlayedTime(played > meta.TotalTimePlayed ? played : meta.TotalTimePlayed + TimeSpan.FromSeconds(1))
                        .Build();
                    Saves.CommitUpdate(meta, update, Encoding.UTF8.GetBytes(json), (st, _) => done?.Invoke(st == SavedGameRequestStatus.Success));
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PlayGames] save: " + e.Message);
                done?.Invoke(false);
            }
        }
    }
}
#endif
