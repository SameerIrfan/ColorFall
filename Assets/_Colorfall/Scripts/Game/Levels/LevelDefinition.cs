using System;
using Colorfall.Core;
using UnityEngine;

namespace Colorfall.Levels
{
    /// <summary>
    /// A level asset (imported from a .cflevel text file by CfLevelImporter). The text is the single
    /// source of truth; it's parsed with the same Core parser the tests and the solver use.
    /// </summary>
    public sealed class LevelDefinition : ScriptableObject
    {
        [TextArea(8, 40)] public string source;
        public string levelId;
        public int world;
        public int number;
        public string displayName;

        [NonSerialized] LevelData cached;

        public LevelData Data
        {
            get
            {
                if (cached == null) cached = LevelParser.Parse(source, name);
                return cached;
            }
        }

        /// <summary>1-based position across all worlds (World 1 = 1..125, World 2 = 126..250, …).</summary>
        public int GlobalNumber => LevelLibrary.GlobalOf(this);
    }
}
