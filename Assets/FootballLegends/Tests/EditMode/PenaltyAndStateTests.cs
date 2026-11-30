using System;
using System.Collections.Generic;
using System.Linq;
using FootballLegends.Core;
using NUnit.Framework;

namespace FootballLegends.Tests
{
    public class PenaltyEngineTests
    {
        private static void Run(PenaltyEngine g, double seconds, Action each = null)
        {
            for (var i = 0; i < (int)Math.Ceiling(seconds * 120); i++)
            {
                g.Step(1 / 120.0);
                each?.Invoke();
            }
        }

        [Test]
        public void CurlingShotStillHitsTheTarget()
        {
            var g = new PenaltyEngine(Difficulty.Normal, Rngs.Seeded(1));
            g.SetAim(3, 1.8);
            g.Shoot(0.7);
            var closest = double.PositiveInfinity;
            Run(g, 0.6, () =>
            {
                if (Math.Abs(g.Ball.Pos.Z) < 0.2) closest = Math.Min(closest, Mathx.Hypot(g.Ball.Pos.X - 3, g.Ball.Pos.Y - 1.8));
            });
            Assert.Less(closest, 0.35);
        }

        [Test]
        public void WideShotIsAMiss()
        {
            var g = new PenaltyEngine(Difficulty.Normal, Rngs.Seeded(2));
            g.SetAim(5, 3.2);
            g.Shoot(0.7);
            Run(g, 0.8);
            Assert.AreEqual(ShotResult.Miss, g.LastResult);
        }

        [Test]
        public void SeriesEndsAfterTenShots()
        {
            var g = new PenaltyEngine(Difficulty.Easy, Rngs.Seeded(3));
            for (var i = 0; i < PenaltyEngine.TotalShots; i++)
            {
                Assert.AreEqual(PenaltyPhase.Ready, g.Phase);
                g.SetAim(i % 2 == 1 ? 3 : -3, 0.5);
                g.Shoot(0.75);
                Run(g, 2.6);
            }
            Assert.AreEqual(PenaltyPhase.Over, g.Phase);
            Assert.Greater(g.Goals, 0);
            g.Restart();
            Assert.AreEqual(0, g.History.Count);
        }

        [Test]
        public void BallStaysInsideNetAfterGoal()
        {
            var checkedFrames = 0;
            for (uint seed = 1; seed <= 40; seed++)
            {
                var g = new PenaltyEngine(Difficulty.Easy, Rngs.Seeded(seed));
                g.SetAim(seed % 2 == 1 ? 3.4 : -3.4, 2.2);
                g.Shoot(0.8);
                Run(g, 1.6, () =>
                {
                    if (g.LastResult != ShotResult.Goal || g.Ball.Pos.Z >= 0) return;
                    Assert.Less(Math.Abs(g.Ball.Pos.X), Pitch.GoalHalfWidth);
                    Assert.Less(g.Ball.Pos.Y, Pitch.GoalHeight);
                    checkedFrames++;
                });
            }
            Assert.Greater(checkedFrames, 0);
        }

        [TestCase(Difficulty.Easy)]
        [TestCase(Difficulty.Normal)]
        [TestCase(Difficulty.Hard)]
        public void CornersBeatTheMiddleButAreNotGuaranteed(Difficulty level)
        {
            double Rate(double x, double y)
            {
                var rng = Rngs.Seeded(11);
                var goals = 0;
                var total = 0;
                for (var round = 0; round < 60; round++)
                {
                    var g = new PenaltyEngine(level, rng);
                    for (var i = 0; i < PenaltyEngine.TotalShots; i++)
                    {
                        g.SetAim(i % 2 == 1 ? x : -x, y);
                        g.Shoot(0.75);
                        Run(g, 2.2);
                        total++;
                    }
                    goals += g.Goals;
                }
                return (double)goals / total;
            }
            var corner = Rate(3.1, 0.5);
            var middle = Rate(1.4, 1);
            Assert.That(corner, Is.InRange(0.45, 0.9));
            Assert.Less(middle, corner + 0.05);
        }
    }

    public class GameStateTests
    {
        private sealed class MemoryStore : ISaveStore
        {
            public string Value;
            public string Load() => Value;
            public void Save(string json) => Value = json;
        }

        /// <summary>Testlar uchun JSON o'rniga chuqur nusxa — saqlash/yuklash zanjiri tekshiriladi.</summary>
        private sealed class CloneJson : IJson
        {
            private readonly Dictionary<string, SaveData> _saved = new Dictionary<string, SaveData>();

            public string ToJson(SaveData data)
            {
                var key = Guid.NewGuid().ToString();
                _saved[key] = Copy(data);
                return key;
            }

            public SaveData FromJson(string json) => _saved.TryGetValue(json, out var d) ? Copy(d) : throw new FormatException(json);

            private static SaveData Copy(SaveData d)
            {
                var c = (SaveData)typeof(object).GetMethod("MemberwiseClone", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(d, null);
                c.lineup = d.lineup.Select(p => p.Clone()).ToList();
                c.reserves = d.reserves.Select(p => p.Clone()).ToList();
                c.settings = (Settings)typeof(object).GetMethod("MemberwiseClone", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(d.settings, null);
                return c;
            }
        }

        private static GameState Create(MemoryStore store = null, CloneJson json = null) =>
            new GameState(store ?? new MemoryStore(), json ?? new CloneJson(), Rngs.Seeded(7));

        [Test]
        public void WinUpdatesRewardsTableAndCareer()
        {
            var s = Create();
            var coins = s.Data.coins;
            var wins = s.Data.career.wins;
            var reward = s.RecordMatch(new MatchReport { GoalsFor = 3, GoalsAgainst = 1, Assists = 2 });
            Assert.AreEqual(150_000, reward.Coins);
            Assert.AreEqual(coins + 150_000, s.Data.coins);
            Assert.AreEqual(wins + 1, s.Data.career.wins);
            Assert.AreEqual(13, s.Data.table.First(r => r.clubId == "rma").played);
        }

        [Test]
        public void SettingsSurviveReload()
        {
            var store = new MemoryStore();
            var json = new CloneJson();
            Create(store, json).UpdateSettings(x => x.matchLength = 360);
            Assert.AreEqual(360, Create(store, json).Data.settings.matchLength);
        }

        [Test]
        public void CorruptSaveFallsBackToDefaults()
        {
            var s = Create(new MemoryStore { Value = "not-json" });
            Assert.AreEqual(11, s.Data.lineup.Count);
        }

        [Test]
        public void StartersCannotBeSold()
        {
            var s = Create();
            Assert.IsFalse(s.SellPlayer(s.Data.lineup[9].id));
            Assert.IsTrue(s.SellPlayer(s.Data.reserves[0].id));
            Assert.AreEqual(11, s.Data.lineup.Count);
        }

        [Test]
        public void EveryFormationKeepsKeeperInGoal()
        {
            var s = Create();
            foreach (var name in Formations.Names)
            {
                Assert.AreEqual(11, Formations.All[name].Length);
                s.SetFormation(name);
                Assert.AreEqual(11, s.Data.lineup.Select(p => p.id).Distinct().Count());
                Assert.AreEqual("GK", s.Data.lineup[0].position);
            }
        }

        [Test]
        public void KeeperOnlySwapsWithKeeper()
        {
            var s = Create();
            var gk = s.Data.lineup[0];
            Assert.IsFalse(s.SwapPlayers(gk.id, s.Data.lineup[1].id));
            Assert.IsTrue(s.SwapPlayers(gk.id, "lunin"));
            Assert.AreEqual("lunin", s.Data.lineup[0].id);
        }

        [Test]
        public void PacksNeedFundsAndDuplicatesBecomeCoins()
        {
            var s = Create();
            Assert.AreEqual(PurchaseResult.Ok, s.OpenPack("premium", out var cards));
            Assert.AreEqual(5, cards.Count);
            var ids = s.AllPlayers.Select(p => p.id).ToList();
            Assert.AreEqual(ids.Count, ids.Distinct().Count());
            while (s.OpenPack("legends", out _) == PurchaseResult.Ok) { }
            Assert.AreEqual(PurchaseResult.NotEnoughFunds, s.OpenPack("legends", out _));
            Assert.GreaterOrEqual(s.Data.gems, 0);
        }

        [Test]
        public void AchievementClaimsOnce()
        {
            var s = Create();
            for (var i = 0; i < 3; i++) s.RecordMatch(new MatchReport { GoalsFor = 2, GoalsAgainst = 0 });
            Assert.IsFalse(s.ClaimAchievement("win_10"), "6 + 3 = 9 g'alaba — hali yetmaydi");
            for (var i = 0; i < 1; i++) s.RecordMatch(new MatchReport { GoalsFor = 2, GoalsAgainst = 0 });
            Assert.IsTrue(s.ClaimAchievement("win_10"));
            Assert.IsFalse(s.ClaimAchievement("win_10"));
        }

        [Test]
        public void TrainingCostsPointsAndImprovesStats()
        {
            var s = Create();
            var pace = s.Data.lineup[9].pace;
            var points = s.Data.trainingPoints;
            Assert.AreEqual(PurchaseResult.Ok, s.Train("ball"));
            Assert.AreEqual(Math.Min(99, pace + 1), s.Data.lineup[9].pace);
            Assert.AreEqual(points - 1, s.Data.trainingPoints);
        }

        [Test]
        public void DailyBonusOncePerDay()
        {
            var s = Create();
            Assert.IsTrue(s.ClaimDailyBonus("A"));
            Assert.IsFalse(s.ClaimDailyBonus("A"));
            Assert.IsTrue(s.ClaimDailyBonus("B"));
        }
    }
}
