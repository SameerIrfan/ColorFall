#if !HARNESS
namespace Colorfall.Tests
{
    public static partial class TestPaths
    {
        public static string LevelsDir => System.IO.Path.Combine(UnityEngine.Application.dataPath, "_Colorfall", "Resources", "Levels");
    }
}
#endif
