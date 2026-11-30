using System;
using System.Collections.Generic;

namespace FootballLegends.Core
{
    /// <summary>Maydon o'lchamlari (metr).</summary>
    public static class Pitch
    {
        public const double HalfLength = 52.5;
        public const double HalfWidth = 34;
        public const double GoalHalfWidth = 3.66;
        public const double GoalHeight = 2.44;
        public const double GoalDepth = 2;
        public const double BoxDepth = 16.5;
        public const double BoxHalfWidth = 20.16;
        public const double SmallBoxDepth = 5.5;
        public const double SmallBoxHalfWidth = 9.16;
        public const double PenaltySpot = 11;
        public const double CentreRadius = 9.15;

        public const double BallRadius = 0.11;
        public const double PostRadius = 0.1;
        public const double Gravity = 9.8;
        /// <summary>Yerda dumalash ishqalanishi (eksponensial so'nish koeffitsienti).</summary>
        public const double RollingDrag = 0.55;
    }

    public sealed class DifficultyProfile
    {
        public double Speed, Steal, ShotError, KeeperReaction, KeeperSkill;

        public static DifficultyProfile For(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Easy: return new DifficultyProfile { Speed = 0.88, Steal = 0.7, ShotError = 2.2, KeeperReaction = 0.32, KeeperSkill = -0.14 };
                case Difficulty.Hard: return new DifficultyProfile { Speed = 1.03, Steal = 1.3, ShotError = 0.6, KeeperReaction = 0.13, KeeperSkill = 0.1 };
                default: return new DifficultyProfile { Speed = 0.96, Steal = 1, ShotError = 1.3, KeeperReaction = 0.22, KeeperSkill = 0 };
            }
        }

        /// <summary>Foydalanuvchi jamoasining darvozaboni qiyinlikka bog'liq emas.</summary>
        public const double UserKeeperReaction = 0.2;
        public const double UserKeeperSkill = 0.02;
    }

    public enum Phase { Kickoff, Playing, Goal, HalfTime, FullTime }

    public enum RestartKind { ThrowIn, Corner, GoalKick, FreeKick, Penalty }

    public sealed class MatchPlayer
    {
        /// <summary>0 — foydalanuvchi (+x ga hujum qiladi), 1 — raqib.</summary>
        public int Team;
        public int Index;
        public Player Info;
        public bool IsKeeper;
        public V3 Home;
        public V3 Pos;
        public V3 Vel;
        /// <summary>Burchak (radian): atan2(x, z).</summary>
        public double Facing;
        /// <summary>Yugurish sikli fazasi.</summary>
        public double Stride;
        public double KickTimer;
        public double TackleTimer;
        /// <summary>Darvozabon sakrashi: z o'qi bo'yicha -1 / 0 / 1.</summary>
        public double DiveDir;
        public double DiveTimer;
    }

    public sealed class Ball
    {
        public V3 Pos = new V3(0, Pitch.BallRadius, 0);
        public V3 Vel;
    }

    public sealed class Shot
    {
        public int Team;
        public double Age;
        /// <summary>Darvozabon allaqachon urinib ko'rgan (har zarbaga bitta imkon).</summary>
        public bool KeeperTried;
    }

    public sealed class DeadBall
    {
        public RestartKind Kind;
        public MatchPlayer Taker;
        public double Age;
    }

    public sealed class MatchStats
    {
        public readonly int[] Shots = new int[2];
        public readonly int[] OnTarget = new int[2];
        public readonly int[] Saves = new int[2];
        public readonly int[] Tackles = new int[2];
        public readonly int[] Fouls = new int[2];
        public readonly int[] Corners = new int[2];
        public readonly double[] Possession = new double[2];
    }

    public sealed class Commentary
    {
        public int Id;
        public string Text;
        /// <summary>0, 1 yoki -1 (neytral).</summary>
        public int Team;
        public double Age;
    }

    public sealed class GoalInfo
    {
        public int Team;
        public string Scorer;
        public string Assist;
        public bool OwnGoal;
    }

    public enum MatchEventType { Kick, Goal, Save, Post, Tackle, Whistle }

    public enum WhistleKind { Start, Half, Full, Foul }

    public sealed class MatchEvent
    {
        public MatchEventType Type;
        public double Strength;
        public int Team;
        public bool Success;
        public WhistleKind Whistle;
        public GoalInfo Goal;
    }

    public sealed class TeamSetup
    {
        /// <summary>Sxema tartibida aynan 11 o'yinchi (0 — darvozabon).</summary>
        public IReadOnlyList<Player> Players;
        public string Formation = "4-3-3";
    }

    public sealed class MatchOptions
    {
        public TeamSetup Home;
        public TeamSetup Away;
        /// <summary>Real soniyalardagi davomiylik.</summary>
        public double MatchLength = 180;
        public Difficulty Difficulty = Difficulty.Normal;
        public Rng Rng;
    }

    public struct MoveInput
    {
        public double X, Z;
        public bool Sprint;

        public MoveInput(double x, double z, bool sprint) { X = x; Z = z; Sprint = sprint; }
    }

    public static class Teams
    {
        public static int Opponent(int team) => team == 0 ? 1 : 0;

        /// <summary>Jamoa qaysi tomonga hujum qiladi: +1 yoki -1.</summary>
        public static int AttackDir(int team) => team == 0 ? 1 : -1;
    }

    public struct Steering
    {
        public V3 Target;
        public double Speed;

        public Steering(V3 target, double speed) { Target = target; Speed = speed; }
    }

    internal static class Guard
    {
        public static void Require(bool condition, string message)
        {
            if (!condition) throw new ArgumentException(message);
        }
    }
}
