using System.Collections.Generic;
using System.IO;
using System.Linq;
using Colorfall.Core;
using NUnit.Framework;

namespace Colorfall.Tests
{
    /// <summary>Workflow P3.8: every shipped level is validated with the gameplay solver.</summary>
    public class AllLevelsTests
    {
        public static IEnumerable<string> LevelFiles()
        {
            if (!Directory.Exists(TestPaths.LevelsDir)) return new string[0];
            return Directory.GetFiles(TestPaths.LevelsDir, "*.cflevel", SearchOption.AllDirectories)
                .Select(Path.GetFileName).OrderBy(s => s).ToArray();
        }

        static LevelData Load(string file)
        {
            var path = Directory.GetFiles(TestPaths.LevelsDir, file, SearchOption.AllDirectories)[0];
            return LevelParser.Parse(File.ReadAllText(path), file);
        }

        [TestCaseSource(nameof(LevelFiles))]
        public void Level_IsValid(string file)
        {
            var issues = LevelValidator.Validate(Load(file));
            Assert.IsEmpty(issues, file + ":\n  " + string.Join("\n  ", issues.ToArray()));
        }

        [Test]
        public void Catalog_HasFiveHundredUniqueSequentialLevels()
        {
            var levels = LevelFiles().Select(Load).ToList();
            Assert.AreEqual(500, levels.Count, "Four worlds of 125 levels");
            Assert.AreEqual(levels.Count, levels.Select(l => l.Id).Distinct().Count(), "Level ids must be unique");
            Assert.AreEqual(levels.Count, levels.Select(l => l.Name).Distinct().Count(), "Level names must be unique");
            foreach (var world in levels.GroupBy(l => l.World))
            {
                var nums = world.Select(l => l.Number).OrderBy(n => n).ToList();
                Assert.AreEqual(125, nums.Count, "World " + world.Key + " level count");
                for (int i = 0; i < nums.Count; i++) Assert.AreEqual(i + 1, nums[i], "Numbering gap in world " + world.Key);
            }
            CollectionAssert.AreEquivalent(new[] { 1, 2, 3, 4 }, levels.Select(l => l.World).Distinct().ToArray());
        }

        [Test]
        public void Levels_FitOnAPhoneScreen()
        {
            foreach (var lv in LevelFiles().Select(Load))
                Assert.IsTrue(lv.Width <= 7 && lv.Height <= 8, lv.Id + " is " + lv.Width + "x" + lv.Height);
        }

        [Test]
        public void SecondaryColours_OnlyAppearFromWorldThree()
        {
            foreach (var lv in LevelFiles().Select(Load).Where(l => l.World < 3))
                foreach (var p in lv.Fixed.Values)
                    Assert.IsFalse(p.Color == LiquidColor.Orange || p.Color == LiquidColor.Violet, lv.Id + " uses a World 3 colour");
        }
    }
}
