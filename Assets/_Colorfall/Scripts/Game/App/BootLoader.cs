using UnityEngine;

namespace Colorfall.Shell
{
    /// <summary>Boot scene: create the App, run consent/SDK init, then open the menu.</summary>
    public sealed class BootLoader : MonoBehaviour
    {
        void Start()
        {
            var app = App.Ensure();
            app.Overlay.ShowSplash();
            app.InitServices(() => app.Overlay.FadeToScene("Menu", 0.35f));
        }
    }
}
