using System;
using System.Collections.Generic;
using System.Linq;

namespace FootballLegends.Core
{
    /// <summary>
    /// 11×11 o'yin dvigateli: fizika, jamoa AI, qoidalar, hisob va statistika.
    /// UnityEngine'dan mustaqil — <see cref="Step"/> qat'iy qadam bilan chaqiriladi,
    /// ko'rinish qatlami holatni o'qiydi, ovoz va effektlar <see cref="Event"/>ga obuna bo'ladi.
    /// </summary>
    public sealed class MatchEngine
    {
        private const double KickoffDelay = 1.4;
        private const double GoalDelay = 3.2;
        private const double HalftimeDelay = 2.6;

        public readonly List<MatchPlayer> Players = new List<MatchPlayer>();
        public readonly Ball Ball = new Ball();
        public readonly int[] Score = new int[2];
        public readonly MatchStats Stats = new MatchStats();
        public readonly List<Commentary> Commentary = new List<Commentary>();
        public readonly double MatchLength;
        /// <summary>Foydalanuvchi jamoasining golli uzatmalari.</summary>
        public int Assists { get; private set; }

        public Phase Phase { get; private set; } = Phase.Kickoff;
        public double PhaseTimer { get; private set; } = KickoffDelay;
        public double Time { get; private set; }
        public double Elapsed { get; private set; }
        public bool SecondHalf { get; private set; }

        public MatchPlayer Owner { get; set; }
        public DeadBall DeadBall { get; set; }
        public MatchPlayer Controlled { get; private set; }
        public MatchPlayer PassTarget { get; private set; }
        public GoalInfo LastGoal { get; private set; }

        public double Stamina { get; private set; } = 1;
        public bool Charging { get; private set; }
        public double Charge { get; private set; }

        public event Action<MatchEvent> Event;

        private MoveInput _input;
        private MatchPlayer _receiver;
        private MatchPlayer _lastTouch;
        private MatchPlayer _previousTouch;
        private Shot _shot;
        private MatchPlayer _kickLockPlayer;
        private double _kickLockTime;
        private double _protectTimer;
        private double _holdTime;
        private double _decisionTimer;
        private double _tackleCooldown;
        private bool _tackleResolved = true;
        private double _skillTimer;
        private V3 _skillDir;
        private double _manualSwitchTimer;
        private int _kickoffTeam;
        private int _commentaryId;
        private readonly Rng _rng;
        private readonly DifficultyProfile _profile;

        public MatchEngine(MatchOptions options)
        {
            _rng = options.Rng ?? Rngs.System();
            _profile = DifficultyProfile.For(options.Difficulty);
            MatchLength = options.MatchLength;
            Spawn(0, options.Home);
            Spawn(1, options.Away);
            Kickoff(0);
        }

        // -----------------------------------------------------------------
        // Ochiq API
        // -----------------------------------------------------------------

        /// <summary>O'yin soati 0..90 daqiqa.</summary>
        public (int Minute, int Second) Clock
        {
            get
            {
                var total = Mathx.Clamp(Elapsed / MatchLength, 0, 1) * 90 * 60;
                return ((int)(total / 60), (int)(total % 60));
            }
        }

        public bool UserHasBall => Owner != null && Owner.Team == 0;
        public bool IsSkilling => _skillTimer > 0;
        public MatchPlayer LastTouch { get => _lastTouch; set => _lastTouch = value; }

        public int PossessionPercent(int team)
        {
            var a = Stats.Possession[0];
            var b = Stats.Possession[1];
            if (a + b <= 0) return 50;
            var home = (int)Math.Round(a / (a + b) * 100);
            return team == 0 ? home : 100 - home;
        }

        public void SetInput(MoveInput input)
        {
            var mag = Mathx.Hypot(input.X, input.Z);
            var k = mag > 1 ? 1 / mag : 1;
            _input = new MoveInput(input.X * k, input.Z * k, input.Sprint);
        }

        public void Pass()
        {
            var me = UserCarrier();
            if (me == null) return;
            var target = MatchAi.BestPassTarget(View(), me, _input.X, _input.Z);
            if (target != null) PassTo(me, target);
        }

        public void LongPass()
        {
            var me = UserCarrier();
            if (me == null) return;
            var target = MatchAi.BestPassTarget(View(), me, _input.X, _input.Z, true)
                         ?? MatchAi.BestPassTarget(View(), me, _input.X, _input.Z);
            if (target != null) LobTo(me, target);
        }

        public void StartCharge()
        {
            if (UserCarrier() == null || Charging) return;
            Charging = true;
            Charge = 0;
        }

        public void ReleaseShot()
        {
            if (!Charging) return;
            var charge = Charge;
            CancelCharge();
            var me = UserCarrier();
            if (me != null) ShootFrom(me, 0.35 + 0.65 * charge);
        }

        public void CancelCharge()
        {
            Charging = false;
            Charge = 0;
        }

        public void Tackle()
        {
            var me = Controlled;
            if (Phase != Phase.Playing || (Owner != null && Owner.Team == 0) || DeadBall != null) return;
            if (_tackleCooldown > 0 || me.IsKeeper) return;
            me.TackleTimer = 0.42;
            _tackleCooldown = 1.1;
            _tackleResolved = false;
        }

        public void SkillMove()
        {
            var me = UserCarrier();
            if (me == null || DeadBall != null || _skillTimer > 0 || Stamina < 0.2) return;
            var mag = Mathx.Hypot(_input.X, _input.Z);
            _skillDir = mag > 0.2
                ? new V3(_input.X / mag, 0, _input.Z / mag)
                : new V3(Math.Sin(me.Facing), 0, Math.Cos(me.Facing));
            _skillTimer = 0.4;
            Stamina -= 0.2;
            Say("Skill move!", 0);
        }

        public void SwitchPlayer()
        {
            if (Phase != Phase.Playing || (Owner != null && Owner.Team == 0)) return;
            var next = MatchAi.ChaseOrder(View(), 0).FirstOrDefault(p => p != Controlled);
            if (next == null) return;
            Controlled = next;
            _receiver = null;
            _manualSwitchTimer = 1.6;
        }

        public void Step(double dt)
        {
            dt = Mathx.Clamp(dt, 0, 0.05);
            if (dt == 0 || Phase == Phase.FullTime) return;
            Time += dt;
            StepTimers(dt);

            switch (Phase)
            {
                case Phase.Kickoff:
                    PhaseTimer -= dt;
                    if (PhaseTimer <= 0) BeginPlay();
                    return;
                case Phase.Goal:
                    StepCelebration(dt * 0.5);
                    PhaseTimer -= dt;
                    if (PhaseTimer <= 0) Kickoff(Teams.Opponent(LastGoal.Team));
                    return;
                case Phase.HalfTime:
                    PhaseTimer -= dt;
                    if (PhaseTimer <= 0) Kickoff(1);
                    return;
            }

            Elapsed += dt;
            if (Elapsed >= MatchLength)
            {
                Finish();
                return;
            }
            if (!SecondHalf && Elapsed >= MatchLength / 2)
            {
                SecondHalf = true;
                Phase = Phase.HalfTime;
                PhaseTimer = HalftimeDelay;
                CancelCharge();
                Say("Half time", -1);
                Emit(new MatchEvent { Type = MatchEventType.Whistle, Whistle = WhistleKind.Half });
                return;
            }

            if (Owner != null) Stats.Possession[Owner.Team] += dt;
            StepStamina(dt);
            ResolveTackle();
            ThinkCarrier(dt);
            StepPlayers(dt);
            StepBall(dt);
            if (CheckBounds()) return;
            ResolvePossession(dt);
            SelectControlled();
            PassTarget = UserHasBall ? MatchAi.BestPassTarget(View(), Owner, _input.X, _input.Z) : null;
        }

        /// <summary>Testlar va debug uchun: to'pni egasiz qilib, istalgan joyga qo'yadi.</summary>
        public void PlaceLooseBall(V3 pos, V3 vel)
        {
            Owner = null;
            DeadBall = null;
            Ball.Pos = pos;
            Ball.Vel = vel;
        }

        /// <summary>Testlar va debug uchun: o'yinchiga to'pni beradi.</summary>
        public void GiveBall(MatchPlayer p)
        {
            DeadBall = null;
            GainPossession(p);
        }

        /// <summary>Testlar va debug uchun: o'yin vaqtini oldinga suradi.</summary>
        public void SkipTo(double elapsed, bool secondHalf)
        {
            Elapsed = elapsed;
            SecondHalf = secondHalf;
        }

        // -----------------------------------------------------------------
        // Tuzilish va fazalar
        // -----------------------------------------------------------------

        private void Spawn(int team, TeamSetup setup)
        {
            Guard.Require(setup.Players.Count == 11, "Jamoada aynan 11 o'yinchi bo'lishi shart");
            var dir = Teams.AttackDir(team);
            var slots = Formations.All[setup.Formation];
            for (var index = 0; index < 11; index++)
            {
                var slot = slots[index];
                var x = index == 0 ? -48 : -slot.Y * 36 - 13;
                // +x ga hujum qilayotgan jamoaning o'ng qanoti +z tomonda.
                var home = new V3(x * dir, 0, slot.X * 31 * dir);
                Players.Add(new MatchPlayer
                {
                    Team = team,
                    Index = index,
                    Info = setup.Players[index],
                    IsKeeper = index == 0,
                    Home = home,
                    Pos = home,
                    Facing = dir > 0 ? Math.PI / 2 : -Math.PI / 2,
                });
            }
        }

        private void Kickoff(int team)
        {
            _kickoffTeam = team;
            foreach (var p in Players)
            {
                var dir = Teams.AttackDir(p.Team);
                // Boshlanishda hamma o'z yarmida turadi.
                var x = Math.Min(p.Home.X * dir, -1.5) * dir;
                p.Pos = new V3(p.IsKeeper ? p.Home.X : x, 0, p.Home.Z);
                p.Vel = V3.Zero;
                p.Facing = dir > 0 ? Math.PI / 2 : -Math.PI / 2;
                p.KickTimer = p.TackleTimer = p.DiveTimer = p.DiveDir = 0;
            }
            var taker = KickoffTaker(team);
            taker.Pos = new V3(-Teams.AttackDir(team) * 0.6, 0, 0);
            Ball.Pos = new V3(0, Pitch.BallRadius, 0);
            Ball.Vel = V3.Zero;
            ResetPlayState();
            Controlled = team == 0 ? taker : KickoffTaker(0);
            Phase = Phase.Kickoff;
            PhaseTimer = KickoffDelay;
        }

        private MatchPlayer KickoffTaker(int team)
        {
            var dir = Teams.AttackDir(team);
            return Mathx.MinBy(
                Players.Where(p => p.Team == team && !p.IsKeeper),
                p => -(p.Home.X * dir) * 100 + Math.Abs(p.Home.Z));
        }

        private void ResetPlayState()
        {
            Owner = null;
            DeadBall = null;
            _receiver = null;
            _lastTouch = null;
            _previousTouch = null;
            _shot = null;
            _kickLockPlayer = null;
            PassTarget = null;
            _skillTimer = 0;
            _manualSwitchTimer = 0;
            _tackleResolved = true;
            CancelCharge();
        }

        private void BeginPlay()
        {
            Phase = Phase.Playing;
            GainPossession(KickoffTaker(_kickoffTeam));
            Emit(new MatchEvent { Type = MatchEventType.Whistle, Whistle = WhistleKind.Start });
        }

        private void Finish()
        {
            Elapsed = MatchLength;
            Phase = Phase.FullTime;
            CancelCharge();
            Say("Full time", -1);
            Emit(new MatchEvent { Type = MatchEventType.Whistle, Whistle = WhistleKind.Full });
        }

        // -----------------------------------------------------------------
        // Taymerlar va o'yinchilar
        // -----------------------------------------------------------------

        private void StepTimers(double dt)
        {
            foreach (var c in Commentary) c.Age += dt;
            foreach (var p in Players)
            {
                p.KickTimer = Math.Max(0, p.KickTimer - dt);
                p.TackleTimer = Math.Max(0, p.TackleTimer - dt);
                p.DiveTimer = Math.Max(0, p.DiveTimer - dt);
            }
            _tackleCooldown = Math.Max(0, _tackleCooldown - dt);
            _manualSwitchTimer = Math.Max(0, _manualSwitchTimer - dt);
            _protectTimer = Math.Max(0, _protectTimer - dt);
            _skillTimer = Math.Max(0, _skillTimer - dt);
            if (_shot != null) _shot.Age += dt;
            if (DeadBall != null) DeadBall.Age += dt;
            if (_kickLockPlayer != null)
            {
                _kickLockTime -= dt;
                if (_kickLockTime <= 0) _kickLockPlayer = null;
            }
            if (Charging) Charge = Mathx.Clamp(Charge + dt * 1.25, 0, 1);
        }

        private void StepStamina(double dt)
        {
            var running = _input.Sprint && Mathx.Hypot(_input.X, _input.Z) > 0.1;
            Stamina = Mathx.Clamp(Stamina + (running ? -0.14 : 0.09) * dt, 0, 1);
        }

        private AiView View() => new AiView
        {
            Players = Players,
            Ball = Ball,
            Owner = Owner,
            Receiver = _receiver,
            Time = Time,
        };

        private double TopSpeed(MatchPlayer p)
        {
            var baseSpeed = 5.6 + (p.Info.pace - 60) / 40.0 * 2.4;
            return p.Team == 1 ? baseSpeed * _profile.Speed : baseSpeed;
        }

        private void StepPlayers(double dt)
        {
            var view = View();
            var orders = new[] { MatchAi.ChaseOrder(view, 0), MatchAi.ChaseOrder(view, 1) };
            var mag = Mathx.Hypot(_input.X, _input.Z);

            foreach (var p in Players)
            {
                if (DeadBall != null && DeadBall.Taker == p)
                {
                    // To'p o'lik: ijrochi joyida, faqat yo'nalishini tanlaydi.
                    p.Vel = V3.Zero;
                    if (p == Controlled && p.Team == 0 && mag > 0.2) p.Facing = Math.Atan2(_input.X, _input.Z);
                    continue;
                }
                if (p == Controlled && StepControlled(p, mag, dt)) continue;

                Steering steering;
                if (p == Owner) steering = p.IsKeeper ? new Steering(p.Pos, 0) : MatchAi.Carrier(view, p);
                else if (p.IsKeeper) steering = KeeperPlan(p, view);
                else steering = MatchAi.Outfield(view, p, orders[p.Team]);
                MoveToward(p, steering, dt);
            }
            Separate();
            foreach (var p in Players)
            {
                p.Pos.X = Mathx.Clamp(p.Pos.X, -Pitch.HalfLength - 1.5, Pitch.HalfLength + 1.5);
                p.Pos.Z = Mathx.Clamp(p.Pos.Z, -Pitch.HalfWidth - 1.5, Pitch.HalfWidth + 1.5);
                p.Stride += p.Vel.FlatLength * dt * 1.9;
            }
        }

        /// <summary>Foydalanuvchi boshqaruvi. <c>false</c> — bu qadamda AI harakatlantirsin.</summary>
        private bool StepControlled(MatchPlayer p, double mag, double dt)
        {
            double vx = 0, vz = 0;
            if (_skillTimer > 0 && p == Owner)
            {
                vx = _skillDir.X * TopSpeed(p) * 1.55;
                vz = _skillDir.Z * TopSpeed(p) * 1.55;
            }
            else if (p.TackleTimer > 0)
            {
                var aim = Owner != null && Owner.Team == 1 ? Owner.Pos : Ball.Pos;
                var d = Mathx.FlatDist(aim, p.Pos);
                if (d > 0.05)
                {
                    vx = (aim.X - p.Pos.X) / d * TopSpeed(p) * 1.6;
                    vz = (aim.Z - p.Pos.Z) / d * TopSpeed(p) * 1.6;
                }
            }
            else if (mag > 0.08)
            {
                var sprinting = _input.Sprint && Stamina > 0.04;
                var speed = TopSpeed(p) * (sprinting ? 1.38 : 1) * (p == Owner ? 0.92 : 1);
                var k = 1 - Math.Exp(-14 * dt);
                vx = p.Vel.X + (_input.X * speed - p.Vel.X) * k;
                vz = p.Vel.Z + (_input.Z * speed - p.Vel.Z) * k;
            }
            else if (Owner == null && p == _receiver)
            {
                // Pas qabul qiluvchi boshqaruvsiz qolsa, o'zi to'pga chiqadi.
                return false;
            }
            p.Vel = new V3(vx, 0, vz);
            if (Mathx.Hypot(vx, vz) > 0.4) p.Facing = Math.Atan2(vx, vz);
            p.Pos.X += vx * dt;
            p.Pos.Z += vz * dt;
            return true;
        }

        private void MoveToward(MatchPlayer p, Steering steering, double dt)
        {
            var dx = steering.Target.X - p.Pos.X;
            var dz = steering.Target.Z - p.Pos.Z;
            var d = Mathx.Hypot(dx, dz);
            var speed = TopSpeed(p) * steering.Speed;
            if (p.IsKeeper && p.DiveTimer > 0) speed = 7.2;
            // Nishonga yaqinlashganda sekinlashadi.
            speed *= Mathx.Clamp(d / 1.5, 0, 1);
            var wantX = d > 0.15 ? dx / d * speed : 0;
            var wantZ = d > 0.15 ? dz / d * speed : 0;
            var k = 1 - Math.Exp(-(p.DiveTimer > 0 ? 20 : 7) * dt);
            p.Vel.X += (wantX - p.Vel.X) * k;
            p.Vel.Z += (wantZ - p.Vel.Z) * k;
            p.Pos.X += p.Vel.X * dt;
            p.Pos.Z += p.Vel.Z * dt;
            if (p.Vel.FlatLength > 0.6) p.Facing = Math.Atan2(p.Vel.X, p.Vel.Z);
            else if (p != Owner) p.Facing = Math.Atan2(Ball.Pos.X - p.Pos.X, Ball.Pos.Z - p.Pos.Z);
        }

        /// <summary>O'yinchilar bir-birining ichiga kirib ketmasligi uchun.</summary>
        private void Separate()
        {
            const double min = 0.8;
            for (var i = 0; i < Players.Count; i++)
            {
                var a = Players[i];
                for (var j = i + 1; j < Players.Count; j++)
                {
                    var b = Players[j];
                    var dx = b.Pos.X - a.Pos.X;
                    var dz = b.Pos.Z - a.Pos.Z;
                    var d = Mathx.Hypot(dx, dz);
                    if (d >= min || d == 0) continue;
                    var push = (min - d) / 2 / d;
                    a.Pos.X -= dx * push;
                    a.Pos.Z -= dz * push;
                    b.Pos.X += dx * push;
                    b.Pos.Z += dz * push;
                }
            }
        }

        private Steering KeeperPlan(MatchPlayer p, AiView view)
        {
            var reaction = p.Team == 1 ? _profile.KeeperReaction : DifficultyProfile.UserKeeperReaction;
            if (_shot != null && _shot.Team != p.Team && Owner == null && _shot.Age > reaction)
            {
                var vx = Ball.Vel.X;
                var eta = Math.Abs(vx) > 1 ? (p.Pos.X - Ball.Pos.X) / vx : -1;
                if (eta > 0 && eta < 1.5)
                {
                    var z = Mathx.Clamp(Ball.Pos.Z + Ball.Vel.Z * eta, -Pitch.GoalHalfWidth, Pitch.GoalHalfWidth);
                    if (p.DiveTimer == 0 && Math.Abs(z - p.Pos.Z) > 0.9 && eta < 0.6)
                    {
                        p.DiveDir = Math.Sign(z - p.Pos.Z);
                        p.DiveTimer = 0.9;
                    }
                    return new Steering(new V3(p.Pos.X, 0, z), 1);
                }
            }
            return MatchAi.Keeper(view, p);
        }

        // -----------------------------------------------------------------
        // To'p egasining qarorlari
        // -----------------------------------------------------------------

        private void ThinkCarrier(double dt)
        {
            var p = Owner;
            if (p == null) return;
            _holdTime += dt;

            if (DeadBall != null)
            {
                // AI tezroq o'ynaydi; foydalanuvchiga 6 soniya beriladi.
                var limit = p.Team == 1 ? 1.2 : 6;
                if (DeadBall.Age >= limit) TakeDeadBall(p);
                return;
            }
            if (p.IsKeeper)
            {
                if (_holdTime > (p.Team == 1 ? 1.3 : 3.5))
                {
                    var target = MatchAi.BestPassTarget(View(), p);
                    if (target != null)
                    {
                        if (Mathx.FlatDist(p.Pos, target.Pos) > 30) LobTo(p, target);
                        else PassTo(p, target);
                    }
                }
                return;
            }
            if (p.Team == 0) return;

            _decisionTimer -= dt;
            if (_decisionTimer > 0) return;
            _decisionTimer = 0.22;

            var goalX = Teams.AttackDir(p.Team) * Pitch.HalfLength;
            var range = Mathx.Hypot(goalX - p.Pos.X, p.Pos.Z);
            if (range < 27 && _rng() < (range < 16 ? 0.75 : 0.26))
            {
                ShootFrom(p, 0.55 + _rng() * 0.4);
                return;
            }
            if (_holdTime < 0.6) return;
            var pressed = MatchAi.NearestOpponentDistance(View(), p) < 3.5;
            if (_rng() < (pressed ? 0.55 : 0.1))
            {
                var lng = _rng() < 0.15;
                var target = MatchAi.BestPassTarget(View(), p, 0, 0, lng);
                if (target != null)
                {
                    if (lng) LobTo(p, target);
                    else PassTo(p, target);
                }
            }
        }

        private void TakeDeadBall(MatchPlayer p)
        {
            var kind = DeadBall.Kind;
            if (kind == RestartKind.Penalty)
            {
                ShootFrom(p, 0.8);
                return;
            }
            var lng = kind == RestartKind.Corner || (kind == RestartKind.GoalKick && _rng() < 0.5);
            var target = MatchAi.BestPassTarget(View(), p, 0, 0, lng) ?? MatchAi.BestPassTarget(View(), p);
            if (target == null) return;
            if (lng) LobTo(p, target);
            else PassTo(p, target);
        }

        private MatchPlayer UserCarrier() => Phase == Phase.Playing && UserHasBall ? Owner : null;

        // -----------------------------------------------------------------
        // Zarba va pas
        // -----------------------------------------------------------------

        private void Release(MatchPlayer from, V3 velocity, double strength)
        {
            Ball.Vel = velocity;
            Owner = null;
            DeadBall = null;
            _shot = null;
            _skillTimer = 0;
            _kickLockPlayer = from;
            _kickLockTime = 0.45;
            from.KickTimer = 0.35;
            from.Facing = Math.Atan2(velocity.X, velocity.Z);
            CancelCharge();
            Emit(new MatchEvent { Type = MatchEventType.Kick, Strength = strength, Team = from.Team });
        }

        private double Spread(MatchPlayer p) => (100 - p.Info.passing) / 100.0 * 0.22 * (_rng() * 2 - 1);

        private void PassTo(MatchPlayer from, MatchPlayer to)
        {
            var d = Mathx.FlatDist(from.Pos, to.Pos);
            var lead = d / 17 * 0.7;
            var aim = new V3(to.Pos.X + to.Vel.X * lead, Pitch.BallRadius, to.Pos.Z + to.Vel.Z * lead);
            var v = BallPhysics.GroundPassVelocity(Ball.Pos, aim);
            var angle = Spread(from);
            var cos = Math.Cos(angle);
            var sin = Math.Sin(angle);
            Release(from, new V3(v.X * cos - v.Z * sin, 0, v.X * sin + v.Z * cos), 0.35);
            _receiver = to;
            if (from.Team == 0) Controlled = to;
        }

        private void LobTo(MatchPlayer from, MatchPlayer to)
        {
            var time = Mathx.Clamp(Mathx.FlatDist(from.Pos, to.Pos) / 17, 0.8, 2.2);
            var error = Spread(from) * 12;
            var aim = new V3(to.Pos.X + to.Vel.X * time * 0.7 + error, Pitch.BallRadius, to.Pos.Z + to.Vel.Z * time * 0.7 + error);
            Release(from, BallPhysics.BallisticVelocity(Ball.Pos, aim, time), 0.65);
            _receiver = to;
            if (from.Team == 0) Controlled = to;
            Say($"Long ball to {to.Info.name}", from.Team);
        }

        private void ShootFrom(MatchPlayer p, double power)
        {
            var goalX = Teams.AttackDir(p.Team) * (Pitch.HalfLength + 0.4);
            var dist = Mathx.Hypot(goalX - p.Pos.X, p.Pos.Z);
            var user = p.Team == 0;
            // Burchak: foydalanuvchida joystik tanlaydi, aks holda tasodifiy.
            var aimed = user && Math.Abs(_input.Z) > 0.25;
            var corner = aimed ? Math.Sign(_input.Z) : _rng() < 0.5 ? -1 : 1;
            var skill = (100 - p.Info.shooting) / 100.0;
            var sloppiness =
                (user ? (1 - power) * 1.6 + Math.Max(0, power - 0.9) * 8 : _profile.ShotError) +
                skill * 2 +
                Math.Max(0, dist - 18) * 0.07;
            var z = corner * (2.1 + _rng() * 1.2) + (_rng() * 2 - 1) * sloppiness;
            var y = Mathx.Clamp(0.25 + power * 1.4 + (_rng() - 0.35) * sloppiness * 0.8, 0.15, 3.4);
            var speed = Mathx.Clamp(15 + p.Info.shooting / 14.0 + power * 11, 18, 33);
            var target = new V3(goalX, y, z);
            var time = Math.Max(0.15, Mathx.Dist(Ball.Pos, target) / speed);
            Release(p, BallPhysics.BallisticVelocity(Ball.Pos, target, time), power);
            _shot = new Shot { Team = p.Team };
            _receiver = null;
            Stats.Shots[p.Team]++;
            Say(power > 0.88 ? $"Thunderous strike from {p.Info.name}!" : $"{p.Info.name} shoots!", p.Team);
        }

        // -----------------------------------------------------------------
        // Tackle va egalik
        // -----------------------------------------------------------------

        private void ResolveTackle()
        {
            if (_tackleResolved) return;
            var me = Controlled;
            var carrier = Owner;
            if (me.TackleTimer == 0 || (carrier != null && carrier.Team == 0))
            {
                _tackleResolved = true;
                return;
            }
            if (carrier == null || carrier.IsKeeper || DeadBall != null) return;
            if (Mathx.FlatDist(me.Pos, carrier.Pos) > 1.35) return;
            _tackleResolved = true;

            // Orqadan kirish faul ehtimolini oshiradi.
            var behind = Math.Sin(carrier.Facing) * (carrier.Pos.X - me.Pos.X) +
                         Math.Cos(carrier.Facing) * (carrier.Pos.Z - me.Pos.Z) > 0.5;
            if (_rng() < (behind ? 0.32 : 0.09))
            {
                Foul(me, carrier);
                return;
            }
            var chance = Mathx.Clamp(0.72 + (me.Info.defending - carrier.Info.pace) / 200.0, 0.35, 0.92);
            var success = _rng() < chance;
            if (success)
            {
                Stats.Tackles[0]++;
                GainPossession(me);
                Say($"Ball won by {me.Info.name}!", 0);
            }
            else
            {
                Say("Tackle missed", -1);
            }
            Emit(new MatchEvent { Type = MatchEventType.Tackle, Success = success, Team = 0 });
        }

        private void Foul(MatchPlayer offender, MatchPlayer victim)
        {
            Stats.Fouls[offender.Team]++;
            offender.TackleTimer = 0;
            var goalX = Teams.AttackDir(victim.Team) * Pitch.HalfLength;
            var inBox = Math.Abs(goalX - victim.Pos.X) < Pitch.BoxDepth && Math.Abs(victim.Pos.Z) < Pitch.BoxHalfWidth;
            Emit(new MatchEvent { Type = MatchEventType.Whistle, Whistle = WhistleKind.Foul });
            Say($"FOUL on {victim.Info.name}!", victim.Team);
            if (inBox)
            {
                Restart(RestartKind.Penalty, victim.Team,
                    new V3(goalX - Teams.AttackDir(victim.Team) * Pitch.PenaltySpot, 0, 0));
            }
            else
            {
                Restart(RestartKind.FreeKick, victim.Team, victim.Pos, victim);
            }
        }

        private void GainPossession(MatchPlayer p)
        {
            if (_lastTouch != p)
            {
                _previousTouch = _lastTouch != null && _lastTouch.Team == p.Team ? _lastTouch : null;
                _lastTouch = p;
            }
            if (Owner == null || Owner.Team != p.Team) CancelCharge();
            Owner = p;
            _receiver = null;
            _shot = null;
            _protectTimer = 0.75;
            _holdTime = 0;
            _decisionTimer = 0.35;
            if (p.Team == 0) Controlled = p;
            if (p.IsKeeper)
            {
                // Darvozabon to'p bilan o'z darvozasiga burilib qolmasin.
                if (DeadBall == null) p.Facing = Teams.AttackDir(p.Team) * (Math.PI / 2);
                p.Vel = V3.Zero;
                p.DiveTimer = 0;
            }
            FollowOwner();
        }

        private void FollowOwner()
        {
            var p = Owner;
            if (p == null) return;
            var reach = DeadBall != null ? 0.5 : 0.55 + Math.Abs(Math.Sin(p.Stride * 1.4)) * 0.18;
            Ball.Pos = new V3(
                p.Pos.X + Math.Sin(p.Facing) * reach,
                p.IsKeeper ? 1.05 : Pitch.BallRadius,
                p.Pos.Z + Math.Cos(p.Facing) * reach);
            Ball.Vel = p.Vel;
            if (p.IsKeeper)
            {
                const double limit = Pitch.HalfLength - 0.1;
                Ball.Pos.X = Mathx.Clamp(Ball.Pos.X, -limit, limit);
            }
        }

        private void StepBall(double dt)
        {
            if (Owner != null)
            {
                FollowOwner();
            }
            else if (BallPhysics.StepFree(Ball, dt))
            {
                Emit(new MatchEvent { Type = MatchEventType.Post });
                Say("Off the woodwork!", -1);
            }
        }

        private void ResolvePossession(double dt)
        {
            var owner = Owner;
            if (owner != null)
            {
                if (DeadBall != null || owner.IsKeeper || _protectTimer > 0) return;
                if (owner.Team == 0 && _skillTimer > 0) return;
                foreach (var q in Players)
                {
                    if (q.Team == owner.Team || Mathx.FlatDist(q.Pos, Ball.Pos) > 0.85) continue;
                    var duel = Mathx.Clamp(1 + (q.Info.defending - owner.Info.pace) / 60.0, 0.4, 1.8);
                    // Foydalanuvchining AI sheriklari kamroq tortib oladi — himoya asosan sizda.
                    var rate = duel * (q.Team == 1 ? 1.35 * _profile.Steal : q == Controlled ? 1.3 : 0.8);
                    if (_rng() < rate * dt)
                    {
                        q.TackleTimer = 0.3;
                        Stats.Tackles[q.Team]++;
                        GainPossession(q);
                        return;
                    }
                }
                return;
            }

            foreach (var p in Players)
            {
                if (p == _kickLockPlayer) continue;
                if (p.IsKeeper && _shot != null && _shot.Team != p.Team)
                {
                    if (TryKeeperSave(p, _shot)) return;
                    continue;
                }
                var reach = p.IsKeeper ? 1.15 : 0.75;
                var height = p.IsKeeper ? 2.4 : 1.5;
                if (Ball.Pos.Y > height || Mathx.FlatDist(p.Pos, Ball.Pos) > reach) continue;
                // Juda tez to'pni maydon o'yinchisi to'xtata olmay, qaytarib yuboradi.
                if (!p.IsKeeper && p != _receiver && Ball.Vel.Length > 23)
                {
                    Deflect(p);
                    return;
                }
                GainPossession(p);
                return;
            }
        }

        private bool TryKeeperSave(MatchPlayer p, Shot shot)
        {
            if (shot.KeeperTried) return false;
            var reach = p.DiveTimer > 0 ? 1.7 : 1.15;
            var dx = Math.Abs(Ball.Pos.X - p.Pos.X);
            if (dx > 0.6 || Math.Abs(Ball.Pos.Z - p.Pos.Z) > reach || Ball.Pos.Y > 2.35) return false;
            shot.KeeperTried = true;
            var speed = Ball.Vel.Length;
            var bonus = p.Team == 1 ? _profile.KeeperSkill : DifficultyProfile.UserKeeperSkill;
            var stretch = Math.Abs(Ball.Pos.Z - p.Pos.Z) / reach;
            var chance = Mathx.Clamp(
                0.92 + (p.Info.defending - 90) / 80.0 + bonus - Math.Max(0, speed - 20) * 0.02 - stretch * 0.25,
                0.12, 0.92);
            if (_rng() >= chance) return false;

            Stats.Saves[p.Team]++;
            Stats.OnTarget[shot.Team]++;
            Say($"What a save by {p.Info.name}!", p.Team);
            Emit(new MatchEvent { Type = MatchEventType.Save, Team = p.Team });
            if (speed < 23) GainPossession(p);
            else Deflect(p);
            return true;
        }

        private void Deflect(MatchPlayer p)
        {
            var side = Mathx.SignOr(Ball.Pos.Z - p.Pos.Z, _rng() < 0.5 ? -1 : 1);
            Ball.Vel = new V3(-Ball.Vel.X * 0.22, 1.5 + _rng() * 2.5, side * (4 + _rng() * 5));
            _previousTouch = null;
            // Qaytgan to'p kimga tegsa, aut/burchak hisobi o'shanga yoziladi.
            _lastTouch = p;
            _kickLockPlayer = p;
            _kickLockTime = 0.35;
            _shot = null;
            _receiver = null;
        }

        private void SelectControlled()
        {
            if (UserHasBall)
            {
                Controlled = Owner;
                return;
            }
            if (Owner == null && _receiver != null && _receiver.Team == 0)
            {
                Controlled = _receiver;
                return;
            }
            if (_manualSwitchTimer > 0 || Controlled.TackleTimer > 0) return;
            var nearest = MatchAi.ChaseOrder(View(), 0)[0];
            var current = Mathx.FlatDist(Controlled.Pos, Ball.Pos);
            // Gisterezis: o'yinchi faqat sezilarli ustunlikda almashadi.
            if (Controlled.IsKeeper || current - Mathx.FlatDist(nearest.Pos, Ball.Pos) > 3.5) Controlled = nearest;
        }

        // -----------------------------------------------------------------
        // Chiziqlar, gol va restartlar
        // -----------------------------------------------------------------

        /// <summary>Gol yoki aut bo'lsa <c>true</c>.</summary>
        private bool CheckBounds()
        {
            var pos = Ball.Pos;
            var side = Mathx.SignOr(pos.X, 1);

            if (Math.Abs(pos.X) > Pitch.HalfLength + Pitch.BallRadius)
            {
                var attacker = side > 0 ? 0 : 1;
                var defender = Teams.Opponent(attacker);
                if (Math.Abs(pos.Z) < Pitch.GoalHalfWidth && pos.Y < Pitch.GoalHeight)
                {
                    ScoreGoal(attacker);
                    return true;
                }
                if (_shot != null && Math.Abs(pos.Z) < Pitch.GoalHalfWidth + 2.5) Say("So close! Just wide", -1);
                if (_lastTouch != null && _lastTouch.Team == defender)
                {
                    Stats.Corners[attacker]++;
                    Restart(RestartKind.Corner, attacker,
                        new V3(side * (Pitch.HalfLength - 0.4), 0, Mathx.SignOr(pos.Z, 1) * (Pitch.HalfWidth - 0.4)));
                }
                else
                {
                    Restart(RestartKind.GoalKick, defender, new V3(side * (Pitch.HalfLength - Pitch.SmallBoxDepth), 0, 0));
                }
                return true;
            }

            if (Math.Abs(pos.Z) > Pitch.HalfWidth + Pitch.BallRadius)
            {
                var team = Teams.Opponent(_lastTouch?.Team ?? 1);
                Restart(RestartKind.ThrowIn, team, new V3(
                    Mathx.Clamp(pos.X, -Pitch.HalfLength + 1, Pitch.HalfLength - 1),
                    0,
                    Math.Sign(pos.Z) * (Pitch.HalfWidth - 0.2)));
                return true;
            }
            return false;
        }

        private static readonly Dictionary<RestartKind, string> RestartLabel = new Dictionary<RestartKind, string>
        {
            [RestartKind.ThrowIn] = "Throw-in",
            [RestartKind.Corner] = "Corner kick",
            [RestartKind.GoalKick] = "Goal kick",
            [RestartKind.FreeKick] = "Free kick",
            [RestartKind.Penalty] = "PENALTY!",
        };

        private void Restart(RestartKind kind, int team, V3 spot, MatchPlayer preferred = null)
        {
            var mates = Players.Where(p => p.Team == team).ToList();
            var taker = preferred ??
                        (kind == RestartKind.GoalKick
                            ? mates[0]
                            : kind == RestartKind.Penalty
                                ? mates.Skip(1).OrderByDescending(p => p.Info.shooting).First()
                                : Mathx.MinBy(mates.Skip(1), p => Mathx.FlatDist(p.Pos, spot)));

            ResetPlayState();
            // Ijrochi to'p orqasida, darvozaga yoki maydon markaziga qarab turadi.
            var aim = kind == RestartKind.Penalty || kind == RestartKind.FreeKick || kind == RestartKind.GoalKick
                ? new V3(Teams.AttackDir(team) * Pitch.HalfLength, 0, 0)
                : new V3(spot.X * 0.6, 0, 0);
            taker.Facing = Math.Atan2(aim.X - spot.X, aim.Z - spot.Z);
            taker.Pos = new V3(spot.X - Math.Sin(taker.Facing) * 0.5, 0, spot.Z - Math.Cos(taker.Facing) * 0.5);
            taker.Vel = V3.Zero;

            if (kind == RestartKind.Corner) CrowdTheBox(team, taker);
            ClearAround(spot, taker, kind);

            DeadBall = new DeadBall { Kind = kind, Taker = taker };
            GainPossession(taker);
            if (team != 0) Controlled = MatchAi.ChaseOrder(View(), 0)[0];
            Say(RestartLabel[kind], team);
        }

        private void CrowdTheBox(int team, MatchPlayer taker)
        {
            var dir = Teams.AttackDir(team);
            var x = dir * (Pitch.HalfLength - 9);
            var spots = new[] { -6, -1.5, 3, 7.5 };
            var attackers = Players.Where(p => p.Team == team && !p.IsKeeper && p != taker)
                .OrderByDescending(p => p.Home.X * dir).ToList();
            var defenders = Players.Where(p => p.Team != team && !p.IsKeeper).ToList();
            for (var i = 0; i < spots.Length; i++)
            {
                if (i < attackers.Count) attackers[i].Pos = new V3(x - dir * (i % 2) * 3, 0, spots[i]);
                if (i < defenders.Count) defenders[i].Pos = new V3(x + dir * 1.4, 0, spots[i] + 0.8);
            }
        }

        private void ClearAround(V3 spot, MatchPlayer taker, RestartKind kind)
        {
            foreach (var p in Players)
            {
                if (p == taker) continue;
                if (kind == RestartKind.Penalty)
                {
                    var dir = Teams.AttackDir(taker.Team);
                    if (p.IsKeeper && p.Team != taker.Team)
                    {
                        p.Pos = new V3(dir * (Pitch.HalfLength - 0.3), 0, 0);
                    }
                    else if (Math.Abs(p.Pos.X) > Pitch.HalfLength - Pitch.BoxDepth - 1 && Math.Sign(p.Pos.X) == dir)
                    {
                        p.Pos.X = dir * (Pitch.HalfLength - Pitch.BoxDepth - 2);
                    }
                    continue;
                }
                if (p.Team == taker.Team) continue;
                var radius = kind == RestartKind.ThrowIn ? 4 : 8;
                var d = Mathx.FlatDist(p.Pos, spot);
                if (d >= radius) continue;
                var dx = d > 0.01 ? (p.Pos.X - spot.X) / d : -Mathx.SignOr(spot.X, -1);
                var dz = d > 0.01 ? (p.Pos.Z - spot.Z) / d : -Math.Sign(spot.Z);
                p.Pos.X = Mathx.Clamp(spot.X + dx * radius, -Pitch.HalfLength, Pitch.HalfLength);
                p.Pos.Z = Mathx.Clamp(spot.Z + dz * radius, -Pitch.HalfWidth, Pitch.HalfWidth);
            }
        }

        private void ScoreGoal(int team)
        {
            var touch = _lastTouch;
            var ownGoal = touch != null && touch.Team != team && !touch.IsKeeper;
            var scorerPlayer = (touch != null && touch.Team == team) || ownGoal ? touch : KickoffTaker(team);
            var assist = !ownGoal && scorerPlayer == touch ? _previousTouch?.Info.name : null;

            Score[team]++;
            if (!ownGoal) Stats.OnTarget[team]++;
            if (team == 0 && assist != null) Assists++;
            LastGoal = new GoalInfo { Team = team, Scorer = scorerPlayer.Info.name, Assist = assist, OwnGoal = ownGoal };
            Owner = null;
            DeadBall = null;
            _shot = null;
            _receiver = null;
            PassTarget = null;
            CancelCharge();
            Phase = Phase.Goal;
            PhaseTimer = GoalDelay;
            Say(ownGoal ? $"Own goal by {LastGoal.Scorer}" : $"GOAL! {LastGoal.Scorer} scores!", team);
            Emit(new MatchEvent { Type = MatchEventType.Goal, Team = team, Goal = LastGoal });
        }

        private void StepCelebration(double dt)
        {
            BallPhysics.StepFree(Ball, dt);
            BallPhysics.ContainInNet(Ball);
            var goal = LastGoal;
            var hero = Players.FirstOrDefault(p => p.Team == goal.Team && p.Info.name == goal.Scorer);
            var corner = new V3(Teams.AttackDir(goal.Team) * (Pitch.HalfLength - 6), 0, Pitch.HalfWidth - 6);
            foreach (var p in Players)
            {
                var celebrating = p.Team == goal.Team && !p.IsKeeper && !goal.OwnGoal;
                var target = celebrating ? (p == hero ? corner : hero?.Pos ?? corner) : p.Pos;
                MoveToward(p, new Steering(target, celebrating && p != hero ? 0.8 : 0.9), dt);
                p.Stride += p.Vel.FlatLength * dt * 1.9;
            }
            Separate();
        }

        // -----------------------------------------------------------------

        private void Say(string text, int team)
        {
            Commentary.Add(new Commentary { Id = ++_commentaryId, Text = text, Team = team });
            if (Commentary.Count > 5) Commentary.RemoveAt(0);
        }

        private void Emit(MatchEvent e) => Event?.Invoke(e);
    }
}
