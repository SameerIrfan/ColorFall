#if UNITY_5_3_OR_NEWER // needs the Game assembly, so it only runs in the Unity Test Runner (not in Tools/CoreHarness)
using System.Collections.Generic;
using Colorfall.Services;
using NUnit.Framework;

namespace Colorfall.Tests
{
    /// <summary>Cloud save merge (Google Play Games): progress is never lost and purchases are never dropped.</summary>
    public class SaveMergeTests
    {
        static SaveData Save(long saved, int coins, params (string id, int stars)[] levels)
        {
            var d = new SaveData { savedUtc = saved, coins = coins };
            foreach (var (id, stars) in levels)
            {
                d.levels.Add(new LevelRecord { id = id, completed = stars > 0, stars = stars, bestMoves = 10 - stars });
                if (stars > 0) d.lifetimeCompleted++;
            }
            return d;
        }

        static int Stars(SaveData d, string id) => d.levels.Find(l => l.id == id)?.stars ?? 0;

        [Test]
        public void Merge_TakesBestStarsPerLevelFromBothSides()
        {
            var local = Save(100, 50, ("w1_01", 3), ("w1_02", 1));
            var cloud = Save(200, 80, ("w1_02", 2), ("w1_03", 1));
            var m = SaveMerge.Merge(local, cloud);
            Assert.AreEqual(3, Stars(m, "w1_01"));
            Assert.AreEqual(2, Stars(m, "w1_02"));
            Assert.AreEqual(1, Stars(m, "w1_03"));
        }

        [Test]
        public void Merge_CoinsComeFromTheNewerSave()
        {
            Assert.AreEqual(80, SaveMerge.Merge(Save(100, 50, ("a", 1)), Save(200, 80, ("a", 1))).coins);
            Assert.AreEqual(50, SaveMerge.Merge(Save(300, 50, ("a", 1)), Save(200, 80, ("a", 1))).coins);
        }

        [Test]
        public void Merge_FreshInstall_RestoresEverythingFromTheCloud()
        {
            var fresh = Save(999, 100); // new phone: newer timestamp but no progress
            var cloud = Save(10, 1234, ("w1_01", 3));
            cloud.ownedProducts.Add(Catalog.RemoveAds);
            cloud.removeAds = true;
            var m = SaveMerge.Merge(fresh, cloud);
            Assert.AreEqual(1234, m.coins);
            Assert.AreEqual(3, Stars(m, "w1_01"));
            Assert.IsTrue(m.removeAds);
        }

        [Test]
        public void Merge_KeepsPurchasesFromEitherSide()
        {
            var local = Save(100, 0, ("a", 1));
            local.ownedProducts.Add(Catalog.StarterPack);
            var cloud = Save(200, 0, ("a", 1));
            cloud.ownedProducts.Add(Catalog.RemoveAds);
            var m = SaveMerge.Merge(local, cloud);
            CollectionAssert.AreEquivalent(new List<string> { Catalog.StarterPack, Catalog.RemoveAds }, m.ownedProducts);
        }

        [Test]
        public void Merge_ResetOnThisDevice_IgnoresOlderCloudProgress()
        {
            var local = Save(500, 100);
            local.progressResetUtc = 400;
            var cloud = Save(300, 900, ("w1_01", 3));
            Assert.AreSame(local, SaveMerge.Merge(local, cloud));
        }

        [Test]
        public void Merge_NoCloudSave_KeepsLocal()
        {
            var local = Save(100, 5, ("a", 2));
            Assert.AreSame(local, SaveMerge.Merge(local, null));
        }
    }
}
#endif
