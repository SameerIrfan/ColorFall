using System.Text;
using UnityEngine;

namespace Colorfall.Services
{
    /// <summary>Analytics facade (workflow P6.7). Firebase can be plugged in later without touching gameplay code.</summary>
    public interface IAnalyticsService
    {
        void Log(string evt, params object[] keyValues);
        void SetConsent(bool granted);
    }

    /// <summary>Default implementation: logs to the console in development builds, silent in release.</summary>
    public sealed class DebugAnalyticsService : IAnalyticsService
    {
        bool consent = true;

        public void SetConsent(bool granted) => consent = granted;

        public void Log(string evt, params object[] kv)
        {
            if (!consent || !Debug.isDebugBuild) return;
            var sb = new StringBuilder("[Analytics] ").Append(evt);
            for (int i = 0; i + 1 < kv.Length; i += 2) sb.Append(' ').Append(kv[i]).Append('=').Append(kv[i + 1]);
            Debug.Log(sb.ToString());
        }
    }
}
