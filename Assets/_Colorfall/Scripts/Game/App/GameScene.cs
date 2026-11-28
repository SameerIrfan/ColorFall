using UnityEngine;

namespace Colorfall.Shell
{
    public sealed class GameScene : MonoBehaviour
    {
        void Start()
        {
            var app = App.Ensure();
            app.InitServices(() => { });
            gameObject.AddComponent<Gameplay.GameController>();
        }
    }
}
