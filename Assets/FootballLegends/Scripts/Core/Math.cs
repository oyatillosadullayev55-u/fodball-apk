using System;
using System.Collections.Generic;

namespace FootballLegends.Core
{
    /// <summary>
    /// Dvigatel uchun 3D vektor (metr). UnityEngine'ga bog'liq emas — shuning uchun
    /// o'yin mantig'i Unity'siz ham kompilyatsiya qilinadi va testlanadi.
    /// x — hujum o'qi, y — balandlik, z — maydon eni.
    /// </summary>
    [Serializable]
    public struct V3
    {
        public double X, Y, Z;

        public V3(double x, double y, double z) { X = x; Y = y; Z = z; }

        public static readonly V3 Zero = new V3(0, 0, 0);

        public static V3 operator +(V3 a, V3 b) => new V3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static V3 operator -(V3 a, V3 b) => new V3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static V3 operator *(V3 a, double s) => new V3(a.X * s, a.Y * s, a.Z * s);

        public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);
        public double FlatLength => Math.Sqrt(X * X + Z * Z);

        public override string ToString() => $"({X:F2}, {Y:F2}, {Z:F2})";
    }

    public static class Mathx
    {
        public static double Clamp(double v, double min, double max) => v < min ? min : v > max ? max : v;

        public static double Hypot(double a, double b) => Math.Sqrt(a * a + b * b);

        public static double FlatDist(V3 a, V3 b) => Hypot(a.X - b.X, a.Z - b.Z);

        public static double Dist(V3 a, V3 b) => (a - b).Length;

        /// <summary>JavaScript'dagi <c>Math.sign(x) || fallback</c> ga teng.</summary>
        public static double SignOr(double v, double fallback) => v > 0 ? 1 : v < 0 ? -1 : fallback;

        public static T MinBy<T>(IEnumerable<T> items, Func<T, double> score) where T : class
        {
            T best = null;
            var bestScore = double.PositiveInfinity;
            foreach (var item in items)
            {
                var s = score(item);
                if (s < bestScore)
                {
                    best = item;
                    bestScore = s;
                }
            }
            return best;
        }
    }

    /// <summary>Tasodifiy sonlar manbai: [0, 1). Testlarda urug' bilan takrorlanadi.</summary>
    public delegate double Rng();

    public static class Rngs
    {
        /// <summary>mulberry32 — kichik, tez va deterministik generator.</summary>
        public static Rng Seeded(uint seed)
        {
            var a = seed;
            return () =>
            {
                unchecked
                {
                    a += 0x6D2B79F5;
                    var t = a;
                    t = (t ^ (t >> 15)) * (t | 1);
                    t ^= t + (t ^ (t >> 7)) * (t | 61);
                    return (t ^ (t >> 14)) / 4294967296.0;
                }
            };
        }

        public static Rng System()
        {
            var random = new Random();
            return random.NextDouble;
        }

        public static T Pick<T>(IReadOnlyList<T> items, Rng rng) =>
            items[Math.Min(items.Count - 1, (int)(rng() * items.Count))];
    }
}
