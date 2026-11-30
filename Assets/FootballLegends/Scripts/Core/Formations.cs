using System;
using System.Collections.Generic;
using System.Linq;

namespace FootballLegends.Core
{
    /// <summary>x: -1 (chap) .. 1 (o'ng); y: 1 (o'z darvozamiz) .. -1 (hujum).</summary>
    public readonly struct Slot
    {
        public readonly string Role;
        public readonly double X, Y;

        public Slot(string role, double x, double y) { Role = role; X = x; Y = y; }
    }

    public static class Formations
    {
        public static readonly IReadOnlyDictionary<string, Slot[]> All = new Dictionary<string, Slot[]>
        {
            ["4-3-3"] = new[]
            {
                new Slot("GK", 0, 0.94), new Slot("LB", -0.78, 0.6), new Slot("CB", -0.28, 0.68), new Slot("CB", 0.28, 0.68),
                new Slot("RB", 0.78, 0.6), new Slot("CM", -0.55, 0.14), new Slot("CM", 0, 0.28), new Slot("CM", 0.55, 0.14),
                new Slot("LW", -0.76, -0.56), new Slot("ST", 0, -0.78), new Slot("RW", 0.76, -0.56),
            },
            ["4-2-3-1"] = new[]
            {
                new Slot("GK", 0, 0.94), new Slot("LB", -0.78, 0.6), new Slot("CB", -0.28, 0.68), new Slot("CB", 0.28, 0.68),
                new Slot("RB", 0.78, 0.6), new Slot("CM", -0.3, 0.3), new Slot("CM", 0.3, 0.3), new Slot("LW", -0.7, -0.2),
                new Slot("CM", 0, -0.25), new Slot("RW", 0.7, -0.2), new Slot("ST", 0, -0.78),
            },
            ["4-4-2"] = new[]
            {
                new Slot("GK", 0, 0.94), new Slot("LB", -0.78, 0.6), new Slot("CB", -0.28, 0.68), new Slot("CB", 0.28, 0.68),
                new Slot("RB", 0.78, 0.6), new Slot("LM", -0.78, 0.04), new Slot("CM", -0.28, 0.18), new Slot("CM", 0.28, 0.18),
                new Slot("RM", 0.78, 0.04), new Slot("ST", -0.28, -0.68), new Slot("ST", 0.28, -0.68),
            },
            ["3-5-2"] = new[]
            {
                new Slot("GK", 0, 0.94), new Slot("CB", -0.52, 0.64), new Slot("CB", 0, 0.7), new Slot("CB", 0.52, 0.64),
                new Slot("LM", -0.8, 0.08), new Slot("CM", -0.4, 0.14), new Slot("CM", 0, 0.34), new Slot("CM", 0.4, 0.14),
                new Slot("RM", 0.8, 0.08), new Slot("ST", -0.28, -0.68), new Slot("ST", 0.28, -0.68),
            },
        };

        public static readonly IReadOnlyList<string> Names = All.Keys.ToArray();

        private static readonly Dictionary<string, int> Line = new Dictionary<string, int>
        {
            ["GK"] = 0, ["LB"] = 1, ["CB"] = 1, ["RB"] = 1, ["LM"] = 2, ["CM"] = 2, ["RM"] = 2, ["LW"] = 3, ["ST"] = 3, ["RW"] = 3,
        };

        /// <summary>O'yinchi shu o'ringa qanchalik mos (katta = yaxshi).</summary>
        public static int Fitness(string position, string role)
        {
            if (position == role) return 100;
            if (position == "GK" || role == "GK") return -1000;
            return 60 - Math.Abs(Line[position] - Line[role]) * 25;
        }

        /// <summary>Nomzodlardan sxema o'rinlariga eng mos 11 tasini joylaydi.</summary>
        public static List<Player> Arrange(IEnumerable<Player> candidates, string formation)
        {
            var free = candidates.ToList();
            var slots = All[formation];
            var result = new Player[slots.Length];

            // Avval aniq mos pozitsiyalar (eng yuqori reyting bo'yicha).
            for (var i = 0; i < slots.Length; i++)
            {
                var exact = free.Where(p => p.position == slots[i].Role).OrderByDescending(p => p.rating).FirstOrDefault();
                if (exact == null) continue;
                result[i] = exact;
                free.Remove(exact);
            }
            for (var i = 0; i < slots.Length; i++)
            {
                if (result[i] != null) continue;
                var role = slots[i].Role;
                var best = free.OrderByDescending(p => Fitness(p.position, role) + p.rating * 2).First();
                result[i] = best;
                free.Remove(best);
            }
            return result.ToList();
        }
    }
}
