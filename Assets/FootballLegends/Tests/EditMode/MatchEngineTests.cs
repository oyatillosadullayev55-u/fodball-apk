using System;
using System.Linq;
using FootballLegends.Core;
using NUnit.Framework;

namespace FootballLegends.Tests
{
    public class MatchEngineTests
    {
        private const double Dt = 1 / 120.0;

        private static MatchEngine Create(uint seed = 1, double length = 90) => new MatchEngine(new MatchOptions
        {
            Home = new TeamSetup { Players = GameData.StartingSquad },
            Away = new TeamSetup { Players = GameData.RivalSquad },
            MatchLength = length,
            Rng = Rngs.Seeded(seed),
        });

        private static void Run(MatchEngine m, double seconds, Action each = null)
        {
            var frames = (int)Math.Ceiling(seconds / Dt);
            for (var i = 0; i < frames; i++)
            {
                m.Step(Dt);
                each?.Invoke();
            }
        }

        /// <summary>To'pni egasiz qilib qo'yadi va o'yinchilarni chetga suradi.</summary>
        private static void LooseBall(MatchEngine m, double x, double z, double vx, double vz)
        {
            m.PlaceLooseBall(new V3(x, Pitch.BallRadius, z), new V3(vx, 0, vz));
            foreach (var p in m.Players) p.Pos = new V3(p.Team == 0 ? -20 : 20, 0, -25 + p.Index * 2);
        }

        [Test]
        public void StartsWith22PlayersInOwnHalf()
        {
            var m = Create();
            Assert.AreEqual(22, m.Players.Count);
            Assert.AreEqual(Phase.Kickoff, m.Phase);
            foreach (var p in m.Players) Assert.LessOrEqual(p.Pos.X * Teams.AttackDir(p.Team), 0);
        }

        [Test]
        public void KickoffGivesBallToUser()
        {
            var m = Create();
            Run(m, 1.5);
            Assert.AreEqual(Phase.Playing, m.Phase);
            Assert.AreEqual(0, m.Owner.Team);
            Assert.AreSame(m.Owner, m.Controlled);
        }

        [Test]
        public void BallOverGoalLineIsAGoal()
        {
            var m = Create();
            var goals = 0;
            m.Event += e => { if (e.Type == MatchEventType.Goal) goals++; };
            Run(m, 1.5);
            LooseBall(m, Pitch.HalfLength - 1, 0, 20, 0);
            Run(m, 0.3);
            CollectionAssert.AreEqual(new[] { 1, 0 }, m.Score);
            Assert.AreEqual(Phase.Goal, m.Phase);
            Assert.AreEqual(1, goals);
        }

        [Test]
        public void BallOverTouchlineIsAThrowIn()
        {
            var m = Create();
            Run(m, 1.5);
            LooseBall(m, 0, Pitch.HalfWidth - 0.5, 0, 15);
            Run(m, 0.2);
            Assert.AreEqual(RestartKind.ThrowIn, m.DeadBall.Kind);
            Assert.Less(Math.Abs(m.Ball.Pos.Z), Pitch.HalfWidth);
        }

        [Test]
        public void AttackerLastTouchWideIsAGoalKick()
        {
            var m = Create();
            Run(m, 1.5);
            LooseBall(m, Pitch.HalfLength - 1, 15, 20, 0);
            Run(m, 0.2);
            Assert.AreEqual(RestartKind.GoalKick, m.DeadBall.Kind);
            Assert.AreEqual(1, m.DeadBall.Taker.Team);
        }

        [Test]
        public void PassReleasesBallToReceiver()
        {
            var m = Create();
            Run(m, 1.5);
            var passer = m.Owner;
            m.Pass();
            Assert.IsNull(m.Owner);
            Assert.AreNotSame(passer, m.Controlled);
        }

        [Test]
        public void ChargedShotIsCounted()
        {
            var m = Create();
            Run(m, 1.5);
            m.StartCharge();
            Run(m, 0.4);
            Assert.Greater(m.Charge, 0.3);
            m.ReleaseShot();
            Assert.AreEqual(1, m.Stats.Shots[0]);
        }

        [Test]
        public void HasHalfTimeAndFullTime()
        {
            var m = Create(3, 30);
            var sawHalf = false;
            Run(m, 80, () => sawHalf |= m.Phase == Phase.HalfTime);
            Assert.IsTrue(sawHalf);
            Assert.AreEqual(Phase.FullTime, m.Phase);
            Assert.AreEqual(90, m.Clock.Minute);
        }

        [TestCase(1u)]
        [TestCase(2u)]
        [TestCase(3u)]
        [TestCase(4u)]
        public void FullAiMatchIsStable(uint seed)
        {
            var m = Create(seed, 120);
            var frame = 0;
            var stuck = 0;
            var longest = 0;
            var last = m.Ball.Pos;
            Run(m, 200, () =>
            {
                frame++;
                m.SetInput(new MoveInput(1, Math.Sin(frame / 200.0) * 0.5, frame % 600 < 200));
                if (frame % 300 == 0) m.Pass();
                if (frame % 470 == 0) m.StartCharge();
                if (frame % 470 == 40) m.ReleaseShot();
                if (frame % 150 == 0) m.Tackle();
                var pos = m.Ball.Pos;
                if (Mathx.FlatDist(pos, last) > 0.5 || m.Phase != Phase.Playing)
                {
                    last = pos;
                    stuck = 0;
                }
                else
                {
                    longest = Math.Max(longest, ++stuck);
                }
                Assert.IsFalse(double.IsNaN(pos.X + pos.Y + pos.Z));
                Assert.Less(Math.Abs(pos.X), Pitch.HalfLength + 4);
                Assert.Less(Math.Abs(pos.Z), Pitch.HalfWidth + 3);
            });
            Assert.AreEqual(Phase.FullTime, m.Phase);
            Assert.Less(longest * Dt, 10, "To'p 10 soniyadan ko'p qotib qolmasligi kerak");
            Assert.Greater(m.Stats.Shots[1], 0);
            Assert.Less(m.Score.Sum(), 15);
        }
    }
}
