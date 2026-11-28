using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Colorfall.Levels
{
    public sealed class WorldInfo
    {
        public int Index;
        public string Name;
        public string Subtitle;
        public string UnlockLine;       // shown on the world-unlocked card
        /// <summary>Levels of the previous world that must be completed to open this one.</summary>
        public int LevelsToUnlock;
    }

    /// <summary>All shipped levels, ordered (world, number). Loaded once from Resources/Levels.</summary>
    public static class LevelLibrary
    {
        public static readonly WorldInfo[] Worlds =
        {
            new WorldInfo { Index = 1, Name = "The Glass Garden", Subtitle = "Where every bloom waits for colour", UnlockLine = "", LevelsToUnlock = 0 },
            new WorldInfo { Index = 2, Name = "The Brass Workshop", Subtitle = "Gears, gauges and gleaming glass", UnlockLine = "Brass machinery awaits your colours.", LevelsToUnlock = 40 },
            new WorldInfo { Index = 3, Name = "The Crystal Caverns", Subtitle = "Glowing seams of orange and violet", UnlockLine = "Deep below, the crystals wait for Orange and Violet.", LevelsToUnlock = 40 },
            new WorldInfo { Index = 4, Name = "The Floating Isles", Subtitle = "Gardens adrift above the clouds", UnlockLine = "Islands drift above the clouds. Build between the gaps.", LevelsToUnlock = 40 },
        };

        static List<LevelDefinition> all;
        static Dictionary<LevelDefinition, int> globalIndex;
        static Dictionary<int, List<LevelDefinition>> byWorld;

        public static IReadOnlyList<LevelDefinition> All
        {
            get
            {
                if (all == null)
                {
                    all = Resources.LoadAll<LevelDefinition>("Levels")
                        .OrderBy(l => l.world).ThenBy(l => l.number).ToList();
                    globalIndex = new Dictionary<LevelDefinition, int>();
                    for (int i = 0; i < all.Count; i++) globalIndex[all[i]] = i + 1;
                    byWorld = all.GroupBy(l => l.world).ToDictionary(g => g.Key, g => g.ToList());
                }
                return all;
            }
        }

        public static int Count => All.Count;

        /// <summary>1-based position across all worlds (the number the player sees).</summary>
        public static int GlobalOf(LevelDefinition l)
        {
            if (all == null) _ = All;
            return l != null && globalIndex.TryGetValue(l, out var g) ? g : 0;
        }

        public static LevelDefinition ByGlobal(int globalNumber)
        {
            var list = All;
            return globalNumber >= 1 && globalNumber <= list.Count ? list[globalNumber - 1] : null;
        }

        static readonly List<LevelDefinition> None = new List<LevelDefinition>();

        public static IReadOnlyList<LevelDefinition> InWorld(int world)
        {
            if (all == null) _ = All;
            return byWorld.TryGetValue(world, out var l) ? l : None;
        }

        public static LevelDefinition FirstInWorld(int world) { var l = InWorld(world); return l.Count > 0 ? l[0] : null; }
        public static LevelDefinition LastInWorld(int world) { var l = InWorld(world); return l.Count > 0 ? l[l.Count - 1] : null; }
        public static int CountInWorld(int world) => InWorld(world).Count;

        public static WorldInfo World(int index) => Worlds[Mathf.Clamp(index - 1, 0, Worlds.Length - 1)];
    }
}
