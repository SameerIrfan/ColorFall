using UnityEngine;

namespace Colorfall.Shell
{
    public sealed class MenuScene : MonoBehaviour
    {
        void Start()
        {
            var app = App.Ensure();
            app.InitServices(() => { });
            gameObject.AddComponent<Menu.MenuController>();
        }
    }
}
