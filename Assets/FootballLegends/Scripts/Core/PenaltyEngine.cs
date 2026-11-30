using System;
using System.Collections.Generic;

namespace FootballLegends.Core
{
    public enum PenaltyPhase { Ready, Aiming, Flying, Result, Over }

    public enum ShotResult { Goal, Saved, Post, Miss }

    public sealed class PenaltyKeeper
    {
        public double X;
        /// <summary>0..1 sakrash darajasi.</summary>
        public double Dive;
        public int Dir = 1;
        public bool High;
    }

    /// <summary>
    /// Penalti seriyasi. Darvoza z = 0 tekisligida, to'p z = +6 dan uchadi,
    /// x — darvoza bo'ylab, y — balandlik.
    /// </summary>
    public sealed class PenaltyEngine
    {
        public const int TotalShots = 10;
        public const double MinPower = 0.45;
        /// <summary>Shundan yuqori kuch aniqlikni kamaytiradi.</summary>
        public const double SafePower = 0.82;
        public const double AimLimitX = 5.2;
        public const double AimMaxY = 3.3;
        public static readonly V3 BallHome = new V3(0, Pitch.BallRadius, 6);

        // Darvozabon imkoniyatlari (balans testi: PenaltyEngineTests).
        private const double KeeperSpeed = 8.8;
        private const double KeeperStretch = 0.9;
        private const double KeeperReachX = 0.65;
        private const double KeeperReachY = 0.7;

        public PenaltyPhase Phase { get; private set; } = PenaltyPhase.Ready;
        public double Time { get; private set; }
        public int Goals { get; private set; }
        public int Streak { get; private set; }
        public int BestStreak { get; private set; }
        public readonly List<ShotResult> History = new List<ShotResult>();
        public readonly Ball Ball = new Ball { Pos = BallHome };
        public readonly PenaltyKeeper Keeper = new PenaltyKeeper();
        public V3 Aim { get; private set; } = new V3(0, 1.15, 0);
        public double Power { get; private set; } = 0.75;
        public ShotResult? LastResult { get; private set; }

        public event Action<ShotResult> Result;
        public event Action<double> Kick;
        public event Action Over;

        private double _curve;
        private double _resultTimer;
        private double _flightTime;
        private double _keeperTargetX;
        private double _keeperDelay;
        private bool _resolved;
        private readonly Rng _rng;
        private readonly double _skillBase, _skillStep, _grip;

        public PenaltyEngine(Difficulty difficulty = Difficulty.Normal, Rng rng = null)
        {
            _rng = rng ?? Rngs.System();
            switch (difficulty)
            {
                case Difficulty.Easy: _skillBase = 0.28; _skillStep = 0.03; _grip = 0.55; break;
                case Difficulty.Hard: _skillBase = 0.56; _skillStep = 0.05; _grip = 0.82; break;
                default: _skillBase = 0.42; _skillStep = 0.045; _grip = 0.68; break;
            }
        }

        public int Accuracy => History.Count == 0 ? 0 : (int)Math.Round(Goals * 100.0 / History.Count);

        /// <summary>Darvozabon qo'li yopadigan nuqta.</summary>
        public (double X, double Y) KeeperCover =>
            (Keeper.X + Keeper.Dir * KeeperStretch * Keeper.Dive, Keeper.Dive > 0 ? (Keeper.High ? 1.6 : 0.6) : 0.9);

        public void SetAim(double x, double y)
        {
            if (Phase != PenaltyPhase.Ready && Phase != PenaltyPhase.Aiming) return;
            Aim = new V3(Mathx.Clamp(x, -AimLimitX, AimLimitX), Mathx.Clamp(y, Pitch.BallRadius, AimMaxY), 0);
        }

        public void BeginAim()
        {
            if (Phase != PenaltyPhase.Ready) return;
            Phase = PenaltyPhase.Aiming;
            Power = MinPower;
        }

        public void CancelAim()
        {
            if (Phase == PenaltyPhase.Aiming) Phase = PenaltyPhase.Ready;
        }

        public void Shoot(double? power = null)
        {
            if (Phase != PenaltyPhase.Ready && Phase != PenaltyPhase.Aiming) return;
            Power = Mathx.Clamp(power ?? Power, MinPower, 1);

            // Ortiqcha kuch — nishondan og'ish.
            var scatter = Math.Max(0, Power - SafePower) * 5;
            var target = new V3(
                Aim.X + (_rng() * 2 - 1) * scatter,
                Math.Max(Pitch.BallRadius, Aim.Y + (_rng() * 2 - 1) * scatter * 0.7),
                0);

            var flight = 6 / (13 + 15 * Power);
            // Banan effekti hisobga olingan: to'p baribir nishonga tegadi.
            _curve = -target.X * 1.1;
            Ball.Pos = BallHome;
            Ball.Vel = BallPhysics.BallisticVelocity(Ball.Pos, target, flight);
            Ball.Vel.X -= 0.5 * _curve * flight;

            _resolved = false;
            _flightTime = 0;
            Phase = PenaltyPhase.Flying;
            PlanKeeper(target);
            Kick?.Invoke(Power);
        }

        public void Restart()
        {
            Goals = 0;
            Streak = 0;
            BestStreak = 0;
            History.Clear();
            ResetShot();
        }

        public void Step(double dt)
        {
            dt = Mathx.Clamp(dt, 0, 0.05);
            if (dt == 0) return;
            Time += dt;

            if (Phase == PenaltyPhase.Ready || Phase == PenaltyPhase.Aiming)
            {
                Keeper.X = Math.Sin(Time * 1.6) * 0.25;
                if (Phase == PenaltyPhase.Aiming) Power = Math.Min(1, Power + dt * 0.6);
                return;
            }
            if (Phase == PenaltyPhase.Over) return;

            StepKeeper(dt);
            // Aniqlik uchun mayda qadamlar.
            var remaining = dt;
            while (remaining > 1e-6)
            {
                var h = Math.Min(1 / 240.0, remaining);
                remaining -= h;
                Integrate(h);
            }

            if (Phase != PenaltyPhase.Result) return;
            _resultTimer -= dt;
            if (_resultTimer > 0) return;
            if (History.Count >= TotalShots)
            {
                Phase = PenaltyPhase.Over;
                Over?.Invoke();
            }
            else
            {
                ResetShot();
            }
        }

        private void ResetShot()
        {
            Phase = PenaltyPhase.Ready;
            Ball.Pos = BallHome;
            Ball.Vel = V3.Zero;
            Keeper.X = 0;
            Keeper.Dive = 0;
            Keeper.High = false;
            Aim = new V3(0, 1.15, 0);
            Power = 0.75;
            LastResult = null;
            _resolved = false;
        }

        private void Integrate(double h)
        {
            _flightTime += h;
            if (_flightTime > 3) return;
            var prev = Ball.Pos;

            if (!_resolved) Ball.Vel.X += _curve * h;
            Ball.Vel.Y -= Pitch.Gravity * h;
            Ball.Pos += Ball.Vel * h;

            if (Ball.Pos.Y < Pitch.BallRadius)
            {
                Ball.Pos.Y = Pitch.BallRadius;
                Ball.Vel.Y = Ball.Vel.Y < -0.8 ? -Ball.Vel.Y * 0.45 : 0;
                Ball.Vel.X *= 0.97;
                Ball.Vel.Z *= 0.97;
            }

            if (!_resolved && prev.Z > 0 && Ball.Pos.Z <= 0)
            {
                var t = prev.Z / (prev.Z - Ball.Pos.Z);
                Resolve(new V3(prev.X + (Ball.Pos.X - prev.X) * t, prev.Y + (Ball.Pos.Y - prev.Y) * t, 0));
            }

            if (LastResult != ShotResult.Goal) return;
            // To'r ichida qoladi: orqa, yon to'r va tom.
            if (Ball.Pos.Z < -Pitch.GoalDepth + 0.1)
            {
                Ball.Pos.Z = -Pitch.GoalDepth + 0.1;
                Ball.Vel.Z = Math.Abs(Ball.Vel.Z) * 0.08;
                Ball.Vel.X *= 0.3;
            }
            if (Ball.Pos.Z < 0)
            {
                const double side = Pitch.GoalHalfWidth - Pitch.BallRadius;
                const double roof = Pitch.GoalHeight - Pitch.BallRadius;
                if (Math.Abs(Ball.Pos.X) > side)
                {
                    Ball.Pos.X = Math.Sign(Ball.Pos.X) * side;
                    Ball.Vel.X *= -0.15;
                }
                if (Ball.Pos.Y > roof)
                {
                    Ball.Pos.Y = roof;
                    Ball.Vel.Y = Math.Min(0, Ball.Vel.Y);
                }
            }
        }

        private void Resolve(V3 cross)
        {
            _resolved = true;
            var result = Judge(cross);
            if (result == ShotResult.Goal)
            {
                Goals++;
                Streak++;
                BestStreak = Math.Max(BestStreak, Streak);
                Ball.Vel *= 0.35;
            }
            else
            {
                Streak = 0;
                if (result == ShotResult.Saved || result == ShotResult.Post)
                {
                    Ball.Pos.Z = Pitch.BallRadius;
                    Ball.Vel = new V3(Ball.Vel.X * -0.4, Math.Abs(Ball.Vel.Y) * 0.4 + 1.5, Math.Abs(Ball.Vel.Z) * 0.35);
                }
            }
            LastResult = result;
            History.Add(result);
            Phase = PenaltyPhase.Result;
            _resultTimer = 1.8;
            Result?.Invoke(result);
        }

        private ShotResult Judge(V3 cross)
        {
            if (KeeperReaches(cross) && _rng() < _grip) return ShotResult.Saved;

            const double reach = Pitch.BallRadius + Pitch.PostRadius * 0.7;
            var postDistance = Mathx.Hypot(Math.Abs(cross.X) - Pitch.GoalHalfWidth, Math.Max(0, cross.Y - Pitch.GoalHeight));
            if (Math.Abs(cross.X) <= Pitch.GoalHalfWidth) postDistance = Math.Min(postDistance, Math.Abs(cross.Y - Pitch.GoalHeight));
            if (postDistance < reach) return ShotResult.Post;

            var inside = Math.Abs(cross.X) < Pitch.GoalHalfWidth && cross.Y < Pitch.GoalHeight;
            return inside ? ShotResult.Goal : ShotResult.Miss;
        }

        /// <summary>Qo'l uchi yoki sakrayotgan tananing o'zi to'pga yetadimi.</summary>
        private bool KeeperReaches(V3 cross)
        {
            var cover = KeeperCover;
            var hands = Math.Abs(cross.X - cover.X) < KeeperReachX && Math.Abs(cross.Y - cover.Y) < KeeperReachY;
            var from = Math.Min(Keeper.X, cover.X) - 0.35;
            var to = Math.Max(Keeper.X, cover.X) + 0.35;
            var torsoY = Keeper.Dive > 0 ? (Keeper.High ? 1.3 : 0.7) : 0.9;
            var body = cross.X > from && cross.X < to && Math.Abs(cross.Y - torsoY) < 0.65;
            return hands || body;
        }

        private void PlanKeeper(V3 target)
        {
            var skill = Mathx.Clamp(_skillBase + _skillStep * History.Count, 0, 0.88);
            var reads = _rng() < skill;
            var guess = reads
                ? target.X * (0.62 + _rng() * 0.45)
                : (_rng() * 2 - 1) * Pitch.GoalHalfWidth * 0.85;
            _keeperTargetX = Mathx.Clamp(guess, -Pitch.GoalHalfWidth + 0.5, Pitch.GoalHalfWidth - 0.5);
            Keeper.Dir = _keeperTargetX >= Keeper.X ? 1 : -1;
            Keeper.High = _rng() < (target.Y > 1.35 ? 0.72 : 0.22);
            Keeper.Dive = 0;
            _keeperDelay = 0.01 + _rng() * 0.05;
        }

        private void StepKeeper(double dt)
        {
            if (_keeperDelay > 0)
            {
                _keeperDelay -= dt;
                return;
            }
            var speed = Keeper.High ? KeeperSpeed * 0.9 : KeeperSpeed;
            var delta = _keeperTargetX - Keeper.X;
            Keeper.X += Math.Sign(delta) * Math.Min(Math.Abs(delta), speed * dt);
            if (Math.Abs(_keeperTargetX) > 0.7) Keeper.Dive = Math.Min(1, Keeper.Dive + dt * 6.5);
        }
    }
}
