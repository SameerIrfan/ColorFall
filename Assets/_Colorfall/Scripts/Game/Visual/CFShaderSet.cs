using UnityEngine;

namespace Colorfall.Visual
{
    /// <summary>Holds references to every Colorfall shader so they're always included in builds (Resources/CFShaderSet).</summary>
    public sealed class CFShaderSet : ScriptableObject
    {
        public Shader ceramic;
        public Shader glass;
        public Shader liquid;
        public Shader background;
        public Shader particle;
        public Shader unlit;
    }
}
