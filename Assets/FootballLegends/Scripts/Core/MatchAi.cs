using System;
using System.Collections.Generic;
using System.Linq;

namespace FootballLegends.Core
{
    /// <summary>Jamoa sun'iy intellekti uchun dunyo holatining ko'rinishi.</summary>
    public sealed class AiView
    {
        public IReadOnlyList<MatchPlayer> Players;
        public Ball Ball;
        public MatchPlayer Owner;
        /// <summary>Pas yo'llangan o'yinchi.</summary>
        public MatchPlayer Receiver;
        public double Time;
    }

    /// <summary>Sof funksiyalar: "qayerga yugurish kerak" va "kimga pas berish kerak".</summary>
    public static class MatchAi
    {
        public static double NearestOpponentDistance(AiView view, MatchPlayer player)
        {
            var best = double.PositiveInfinity;
            foreach (var q in view.Players)
            {
                if (q.Team != player.Team) best = Math.Min(best, Mathx.FlatDist(q.Pos, player.Pos));
            }
            return best;
        }

        /// <summary>Pas chizig'i raqibdan qanchalik toza (metr; katta = xavfsiz).</summary>
        public static double LaneClearance(AiView view, V3 from, V3 to, int team)
        {
            var dx = to.X - from.X;
            var dz = to.Z - from.Z;
            var len2 = dx * dx + dz * dz;
            if (len2 == 0) len2 = 1;
            var best = 8.0;
            foreach (var q in view.Players)
            {
                if (q.Team == team) continue;
                var t = Mathx.Clamp(((q.Pos.X - from.X) * dx + (q.Pos.Z - from.Z) * dz) / len2, 0.1, 1);
                best = Math.Min(best, Mathx.Hypot(q.Pos.X - from.X - dx * t, q.Pos.Z - from.Z - dz * t));
            }
            return best;
        }

        /// <summary>Eng yaxshi pas varianti. <paramref name="aimX"/>/<paramref name="aimZ"/> — joystik yo'nalishi.</summary>
        public static MatchPlayer BestPassTarget(AiView view, MatchPlayer me, double aimX = 0, double aimZ = 0, bool lng = false)
        {
            MatchPlayer best = null;
            var bestScore = double.NegativeInfinity;
            var dir = Teams.AttackDir(me.Team);
            foreach (var p in view.Players)
            {
                if (p.Team != me.Team || p == me || p.IsKeeper) continue;
                var dx = p.Pos.X - me.Pos.X;
                var dz = p.Pos.Z - me.Pos.Z;
                var dist = Mathx.Hypot(dx, dz);
                if (dist < (lng ? 14 : 3)) continue;
                var aimed = (dx * aimX + dz * aimZ) / dist;
                var forward = dx * dir;
                var open = Math.Min(10, NearestOpponentDistance(view, p));
                var lane = lng ? 4 : LaneClearance(view, me.Pos, p.Pos, me.Team);
                var score = lng
                    ? aimed * 26 + forward * 1.1 + open * 1.6 - dist * 0.2
                    : aimed * 22 + forward * 0.45 + open * 0.9 + lane * 2.4 - dist * 0.55;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = p;
                }
            }
            return best;
        }

        /// <summary>Jamoaning maydon o'yinchilari to'pga yaqinlik bo'yicha.</summary>
        public static List<MatchPlayer> ChaseOrder(AiView view, int team) => view.Players
            .Where(p => p.Team == team && !p.IsKeeper)
            .OrderBy(p => Mathx.FlatDist(p.Pos, view.Ball.Pos))
            .ToList();

        private static V3 ShapePosition(AiView view, MatchPlayer p, bool attacking)
        {
            var dir = Teams.AttackDir(p.Team);
            var push = attacking ? 12 * dir : -3 * dir;
            var x = p.Home.X + push + view.Ball.Pos.X * 0.42;
            var z = p.Home.Z + (view.Ball.Pos.Z - p.Home.Z) * (attacking ? 0.16 : 0.32);
            // Hujumda oldinga yugurishlar jonli ko'rinishi uchun mayda tebranish.
            var run = attacking ? Math.Sin(view.Time * 0.9 + p.Index * 1.7) * 3 : 0;
            return new V3(
                Mathx.Clamp(x + run * dir, -Pitch.HalfLength + 6, Pitch.HalfLength - 7),
                0,
                Mathx.Clamp(z + run, -Pitch.HalfWidth + 2, Pitch.HalfWidth - 2));
        }

        /// <summary>To'p egasi (AI) darvozaga boradi va raqibni aylanib o'tadi.</summary>
        public static Steering Carrier(AiView view, MatchPlayer p)
        {
            var dir = Teams.AttackDir(p.Team);
            var goalX = dir * Pitch.HalfLength;
            var weave = Math.Sin(view.Time * 0.8 + p.Index) * 5;
            var target = new V3(goalX - dir * 8, 0, Mathx.Clamp(p.Pos.Z * 0.6 + weave, -22, 22));
            var threat = Mathx.MinBy(
                view.Players.Where(q => q.Team != p.Team && (q.Pos.X - p.Pos.X) * dir > -0.5),
                q => Mathx.FlatDist(q.Pos, p.Pos));
            if (threat != null && Mathx.FlatDist(threat.Pos, p.Pos) < 5)
            {
                var away = Mathx.SignOr(p.Pos.Z - threat.Pos.Z, 1);
                target.X = p.Pos.X + dir * 4;
                target.Z = Mathx.Clamp(p.Pos.Z + away * 5, -Pitch.HalfWidth + 2, Pitch.HalfWidth - 2);
            }
            return new Steering(target, 0.98);
        }

        public static Steering Keeper(AiView view, MatchPlayer p)
        {
            var dir = Teams.AttackDir(p.Team);
            var goalX = -dir * Pitch.HalfLength;
            var ball = view.Ball.Pos;
            var inBox = Math.Abs(ball.X - goalX) < Pitch.BoxDepth - 4 && Math.Abs(ball.Z) < 12;
            // Jarima maydonidagi egasiz to'pga chiqadi.
            if (view.Owner == null && inBox && ClosestToBall(view, p))
            {
                return new Steering(new V3(ball.X, 0, ball.Z), 1);
            }
            // Raqib yakkama-yakka chiqsa, burchakni toraytiradi.
            var oneOnOne = view.Owner != null && view.Owner.Team != p.Team && inBox;
            var depth = oneOnOne ? 3.6 : 1.3;
            return new Steering(new V3(goalX + dir * depth, 0, Mathx.Clamp(ball.Z * 0.2, -2.8, 2.8)), 0.85);
        }

        private static bool ClosestToBall(AiView view, MatchPlayer keeper)
        {
            var mine = Mathx.FlatDist(keeper.Pos, view.Ball.Pos);
            return view.Players.All(q => q == keeper || Mathx.FlatDist(q.Pos, view.Ball.Pos) >= mine - 0.5);
        }

        /// <summary>To'pga ega bo'lmagan maydon o'yinchisi uchun nishon.</summary>
        public static Steering Outfield(AiView view, MatchPlayer p, IList<MatchPlayer> order)
        {
            var owner = view.Owner;
            var ball = view.Ball;
            var rank = order.IndexOf(p);

            if (owner == null)
            {
                if (p == view.Receiver || rank == 0)
                {
                    // To'pning sal oldinroqdagi nuqtasini mo'ljallaydi (kesib chiqish).
                    var lead = Mathx.Clamp(Mathx.FlatDist(p.Pos, ball.Pos) / 18, 0, 0.8);
                    return new Steering(new V3(ball.Pos.X + ball.Vel.X * lead, 0, ball.Pos.Z + ball.Vel.Z * lead), 1);
                }
                return new Steering(ShapePosition(view, p, false), 0.75);
            }

            if (owner.Team == p.Team) return new Steering(ShapePosition(view, p, true), 0.82);

            var ownGoalX = -Teams.AttackDir(p.Team) * Pitch.HalfLength;
            if (rank == 0)
            {
                return new Steering(new V3(owner.Pos.X + owner.Vel.X * 0.25, 0, owner.Pos.Z + owner.Vel.Z * 0.25), 0.96);
            }
            if (rank == 1)
            {
                // Ikkinchi himoyachi to'p egasi va darvoza orasini yopadi.
                var dx = ownGoalX - owner.Pos.X;
                var dz = -owner.Pos.Z;
                var d = Mathx.Hypot(dx, dz);
                if (d == 0) d = 1;
                return new Steering(new V3(owner.Pos.X + dx / d * 6, 0, owner.Pos.Z + dz / d * 6), 0.9);
            }

            var shape = ShapePosition(view, p, false);
            var mark = Mathx.MinBy(
                view.Players.Where(q => q.Team == Teams.Opponent(p.Team) && q != owner && !q.IsKeeper),
                q => Mathx.FlatDist(q.Pos, shape));
            if (mark != null && Mathx.FlatDist(mark.Pos, shape) < 11)
            {
                shape.X = (shape.X + mark.Pos.X + Math.Sign(ownGoalX - mark.Pos.X) * 1.6) / 2;
                shape.Z = (shape.Z + mark.Pos.Z) / 2;
            }
            return new Steering(shape, 0.8);
        }
    }
}
