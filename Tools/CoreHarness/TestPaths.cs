namespace Colorfall.Tests
{
    public static partial class TestPaths
    {
        static string FindRoot()
        {
            var d = new System.IO.DirectoryInfo(System.AppContext.BaseDirectory);
            while (d != null && !System.IO.Directory.Exists(System.IO.Path.Combine(d.FullName, "Assets"))) d = d.Parent;
            return d?.FullName;
        }
        public static string LevelsDir => System.IO.Path.Combine(FindRoot(), "Assets", "_Colorfall", "Resources", "Levels");
    }
}
