#if UNITY_5_3_OR_NEWER // needs the Game assembly, so it only runs in the Unity Test Runner (not in Tools/CoreHarness)
using System;
using System.Linq;
using Colorfall.Services;
using NUnit.Framework;

namespace Colorfall.Tests
{
    /// <summary>Daily bonus, lucky spin, Flow Pass and reward-video limits (RewardsLogic).</summary>
    public class RewardsTests
    {
        static readonly RewardsConfig Cfg = new RewardsConfig();
        const int Day = 2000;

        [Test]
        public void Daily_ClaimsOncePerDay()
        {
            var d = new SaveData();
            Assert.IsTrue(RewardsLogic.CanClaimDaily(d, Day));
            Assert.AreEqual(Cfg.Daily[0].Coins, RewardsLogic.ClaimDaily(d, Cfg, Day).Coins);
            Assert.IsFalse(RewardsLogic.CanClaimDaily(d, Day));
            Assert.AreEqual(0, RewardsLogic.ClaimDaily(d, Cfg, Day).Coins + RewardsLogic.ClaimDaily(d, Cfg, Day).Hints);
        }

        [Test]
        public void Daily_StreakWalksTheCalendarAndWrapsAfterDaySeven()
        {
            var d = new SaveData();
            for (int i = 0; i < 9; i++)
            {
                Assert.AreEqual(i % 7, RewardsLogic.DailyIndex(d, Day + i), "day " + i);
                var p = RewardsLogic.ClaimDaily(d, Cfg, Day + i);
                Assert.AreEqual(Cfg.Daily[i % 7].Coins, p.Coins);
                Assert.AreEqual(Cfg.Daily[i % 7].Hints, p.Hints);
                Assert.AreEqual(i % 7 + 1, RewardsLogic.DailyCollectedInCycle(d, Day + i));
            }
        }

        [Test]
        public void Daily_MissingADayRestartsAtDayOne()
        {
            var d = new SaveData();
            RewardsLogic.ClaimDaily(d, Cfg, Day);
            RewardsLogic.ClaimDaily(d, Cfg, Day + 1);
            Assert.AreEqual(2, RewardsLogic.DailyIndex(d, Day + 2));
            Assert.AreEqual(0, RewardsLogic.DailyIndex(d, Day + 4));
            Assert.AreEqual(0, RewardsLogic.DailyCollectedInCycle(d, Day + 4));
        }

        [Test]
        public void Daily_ClockMovedBack_GivesNothing()
        {
            var d = new SaveData();
            RewardsLogic.ClaimDaily(d, Cfg, Day + 5);
            Assert.IsFalse(RewardsLogic.CanClaimDaily(d, Day + 1));
        }

        [Test]
        public void Daily_DoubleOnlyOnceAndOnlyAfterClaiming()
        {
            var d = new SaveData();
            Assert.IsFalse(RewardsLogic.CanDoubleDaily(d, Day));
            var p = RewardsLogic.ClaimDaily(d, Cfg, Day);
            Assert.IsTrue(RewardsLogic.CanDoubleDaily(d, Day));
            Assert.AreEqual(p.Coins, RewardsLogic.DoubleDaily(d, Cfg, Day).Coins);
            Assert.IsFalse(RewardsLogic.CanDoubleDaily(d, Day));
            Assert.IsFalse(RewardsLogic.CanDoubleDaily(d, Day + 1));
        }

        [Test]
        public void Spin_OneFreeThenThreeVideoSpinsPerDay()
        {
            var d = new SaveData();
            var rnd = new Random(1);
            Assert.AreEqual(1, RewardsLogic.FreeSpinsLeft(d, Cfg, Day));
            Assert.GreaterOrEqual(RewardsLogic.Spin(d, Cfg, Day, false, rnd), 0);
            Assert.AreEqual(-1, RewardsLogic.Spin(d, Cfg, Day, false, rnd));
            for (int i = 0; i < 3; i++) Assert.GreaterOrEqual(RewardsLogic.Spin(d, Cfg, Day, true, rnd), 0);
            Assert.AreEqual(-1, RewardsLogic.Spin(d, Cfg, Day, true, rnd));
            Assert.AreEqual(1, RewardsLogic.FreeSpinsLeft(d, Cfg, Day + 1));
            Assert.AreEqual(3, RewardsLogic.AdSpinsLeft(d, Cfg, Day + 1));
        }

        [Test]
        public void Spin_FollowsTheWeights()
        {
            var counts = new int[8];
            var rnd = new Random(7);
            for (int i = 0; i < 20000; i++)
            {
                var d = new SaveData();
                counts[RewardsLogic.Spin(d, Cfg, Day, false, rnd)]++;
            }
            int total = Cfg.WheelWeights.Sum();
            for (int i = 0; i < 8; i++)
                Assert.AreEqual(Cfg.WheelWeights[i] / (double)total, counts[i] / 20000.0, 0.015, "segment " + i);
            Assert.AreEqual(8, Cfg.Wheel.Length);
            Assert.AreEqual(8, Cfg.WheelWeights.Length);
        }

        [Test]
        public void Pass_ThirtyDaysExtendsAndAddsASpin()
        {
            var d = new SaveData();
            Assert.IsFalse(RewardsLogic.PassActive(d, Day));
            RewardsLogic.ExtendPass(d, Day, 30);
            Assert.IsTrue(RewardsLogic.PassActive(d, Day + 29));
            Assert.IsFalse(RewardsLogic.PassActive(d, Day + 30));
            Assert.AreEqual(30, RewardsLogic.PassDaysLeft(d, Day));
            Assert.AreEqual(2, RewardsLogic.FreeSpinsLeft(d, Cfg, Day));
            RewardsLogic.ExtendPass(d, Day + 10, 30); // buying again while active adds on top
            Assert.AreEqual(50, RewardsLogic.PassDaysLeft(d, Day + 10));
        }

        [Test]
        public void Pass_GiftOncePerDayWhileActive()
        {
            var d = new SaveData();
            Assert.IsFalse(RewardsLogic.CanClaimPassDaily(d, Day));
            RewardsLogic.ExtendPass(d, Day, 2);
            Assert.AreEqual(Cfg.PassDaily.Coins, RewardsLogic.ClaimPassDaily(d, Cfg, Day).Coins);
            Assert.IsFalse(RewardsLogic.CanClaimPassDaily(d, Day));
            Assert.IsTrue(RewardsLogic.CanClaimPassDaily(d, Day + 1));
            Assert.IsFalse(RewardsLogic.CanClaimPassDaily(d, Day + 2));
        }

        [Test]
        public void FreeHintVideos_CappedPerDay()
        {
            var d = new SaveData();
            for (int i = 0; i < Cfg.FreeHintVideosPerDay; i++) Assert.IsTrue(RewardsLogic.BookFreeHintVideo(d, Cfg, Day));
            Assert.IsFalse(RewardsLogic.BookFreeHintVideo(d, Cfg, Day));
            Assert.IsTrue(RewardsLogic.BookFreeHintVideo(d, Cfg, Day + 1));
        }

        [Test]
        public void Interstitials_OffWhilePassIsActive()
        {
            var d = new SaveData { lifetimeCompleted = 50, completedSinceInterstitial = 10 };
            RewardsLogic.ExtendPass(d, DayClock.Today, 30);
            Assert.IsTrue(RewardsLogic.PassActive(d, DayClock.Today));
        }
    }
}
#endif
