namespace Colorfall.Visual
{
    /// <summary>Per-world choices that aren't geometry: music track and the line shown when a world opens.</summary>
    public static class Themes
    {
        public static WorldTheme ForWorld(int world) => world >= 4 ? WorldTheme.Isles : world == 3 ? WorldTheme.Caverns : world == 2 ? WorldTheme.Workshop : WorldTheme.Garden;

        public static string Music(WorldTheme t)
        {
            switch (t)
            {
                case WorldTheme.Workshop: return "music_workshop";
                case WorldTheme.Caverns: return "music_caverns";
                case WorldTheme.Isles: return "music_isles";
                default: return "music_garden";
            }
        }
    }
}
