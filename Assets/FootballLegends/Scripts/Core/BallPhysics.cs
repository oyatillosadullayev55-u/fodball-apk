using System;

namespace FootballLegends.Core
{
    public static class BallPhysics
    {
        /// <summary>Erkin to'pni bir qadam suradi. Ustun yoki to'singa tegsa <c>true</c>.</summary>
        public static bool StepFree(Ball ball, double dt)
        {
            ball.Vel.Y -= Pitch.Gravity * dt;
            ball.Pos += ball.Vel * dt;

            if (ball.Pos.Y <= Pitch.BallRadius)
            {
                ball.Pos.Y = Pitch.BallRadius;
                if (ball.Vel.Y < -1)
                {
                    ball.Vel.Y = -ball.Vel.Y * 0.45;
                    ball.Vel.X *= 0.86;
                    ball.Vel.Z *= 0.86;
                }
                else
                {
                    ball.Vel.Y = 0;
                    var k = Math.Exp(-Pitch.RollingDrag * dt);
                    ball.Vel.X *= k;
                    ball.Vel.Z *= k;
                }
            }
            return CollideWithFrame(ball);
        }

        /// <summary>Ikki ustun va to'sin bilan to'qnashuv.</summary>
        private static bool CollideWithFrame(Ball ball)
        {
            const double reach = Pitch.BallRadius + Pitch.PostRadius;
            foreach (var side in new[] { -1.0, 1.0 })
            {
                var goalX = side * Pitch.HalfLength;
                if (Math.Abs(ball.Pos.X - goalX) > reach) continue;

                foreach (var postZ in new[] { -Pitch.GoalHalfWidth, Pitch.GoalHalfWidth })
                {
                    if (ball.Pos.Y > Pitch.GoalHeight + reach) continue;
                    if (Reflect(ball, ball.Pos.X - goalX, 0, ball.Pos.Z - postZ, reach)) return true;
                }
                if (Math.Abs(ball.Pos.Z) < Pitch.GoalHalfWidth &&
                    Reflect(ball, ball.Pos.X - goalX, ball.Pos.Y - Pitch.GoalHeight, 0, reach))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool Reflect(Ball b, double nx, double ny, double nz, double r)
        {
            var d = Math.Sqrt(nx * nx + ny * ny + nz * nz);
            if (d >= r || d == 0) return false;
            var u = new V3(nx / d, ny / d, nz / d);
            var approach = b.Vel.X * u.X + b.Vel.Y * u.Y + b.Vel.Z * u.Z;
            if (approach >= 0) return false;
            const double bounce = 1.65;
            b.Vel -= u * (bounce * approach);
            b.Pos += u * (r - d);
            return true;
        }

        /// <summary>Darvozaga kirgan to'p to'r ichida qoladi.</summary>
        public static void ContainInNet(Ball ball)
        {
            var side = Mathx.SignOr(ball.Pos.X, 1);
            const double back = Pitch.HalfLength + Pitch.GoalDepth - Pitch.BallRadius;
            if (Math.Abs(ball.Pos.X) > back)
            {
                ball.Pos.X = side * back;
                ball.Vel.X *= -0.1;
                ball.Vel.Z *= 0.4;
            }
            const double limit = Pitch.GoalHalfWidth - Pitch.BallRadius;
            if (Math.Abs(ball.Pos.Z) > limit)
            {
                ball.Pos.Z = Math.Sign(ball.Pos.Z) * limit;
                ball.Vel.Z *= -0.2;
            }
        }

        /// <summary>Yer bo'ylab pas: nishonga taxminan <paramref name="arrive"/> m/s tezlikda yetadi.</summary>
        public static V3 GroundPassVelocity(V3 from, V3 to, double arrive = 9)
        {
            var dx = to.X - from.X;
            var dz = to.Z - from.Z;
            var d = Mathx.Hypot(dx, dz);
            if (d == 0) d = 1;
            var speed = Math.Min(30, arrive + Pitch.RollingDrag * d);
            return new V3(dx / d * speed, 0, dz / d * speed);
        }

        /// <summary>Berilgan vaqtda nishonga tushadigan ballistik traektoriya.</summary>
        public static V3 BallisticVelocity(V3 from, V3 to, double time) => new V3(
            (to.X - from.X) / time,
            (to.Y - from.Y + 0.5 * Pitch.Gravity * time * time) / time,
            (to.Z - from.Z) / time);
    }
}
