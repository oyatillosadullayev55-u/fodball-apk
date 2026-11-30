using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace FootballLegends.Core
{
    public enum Difficulty { Easy, Normal, Hard }

    [Serializable]
    public class Player
    {
        public string id;
        public string name;
        /// <summary>GK, LB, CB, RB, LM, CM, RM, LW, ST, RW.</summary>
        public string position;
        public int rating;
        public int number;
        public int pace;
        public int shooting;
        public int passing;
        public int defending;

        public Player Clone() => (Player)MemberwiseClone();

        public string Initials
        {
            get
            {
                var parts = name.Replace(".", "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) return "?";
                if (parts.Length == 1) return parts[0].Substring(0, Math.Min(2, parts[0].Length)).ToUpperInvariant();
                return (parts[0].Substring(0, 1) + parts[parts.Length - 1].Substring(0, 1)).ToUpperInvariant();
            }
        }
    }

    public sealed class Club
    {
        public string Id, Name, Short, Primary, Secondary;
    }

    [Serializable]
    public class Standing
    {
        public string clubId;
        public int played, won, drawn, lost, goalsFor, goalsAgainst;

        public int Points => won * 3 + drawn;
        public int GoalDifference => goalsFor - goalsAgainst;
    }

    public sealed class TransferTarget
    {
        public Player Player;
        public long Price;
        public string SellingClub;
    }

    public enum Currency { Coins, Gems }

    public sealed class Pack
    {
        public string Id, Name, Tag, Accent;
        public long Price;
        public Currency Currency;
        public int Count;
        public int MinRating;
    }

    public sealed class AchievementDef
    {
        public string Id, Title, Description;
        public long RewardCoins;
        public int Target;
    }

    public sealed class TrainingDrill
    {
        public string Id, Category, Title, Description, Stat, Accent;
        public int Minutes;
        public long Cost;
    }

    /// <summary>Boshlang'ich ma'lumotlar (Flutter va veb versiyalardagi mock ma'lumotlar).</summary>
    public static class GameData
    {
        public const string ProfileName = "OYATILLO_4349";
        public const string ManagerTitle = "Club Manager";

        public static string PlayerId(string name)
        {
            var normalized = name.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (var c in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                sb.Append(char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : '-');
            }
            var id = sb.ToString();
            while (id.Contains("--")) id = id.Replace("--", "-");
            return id.Trim('-');
        }

        private static Player P(string name, string position, int rating, int number, int pace = 80, int shooting = 80,
            int passing = 80, int defending = 80) => new Player
        {
            id = PlayerId(name), name = name, position = position, rating = rating, number = number,
            pace = pace, shooting = shooting, passing = passing, defending = defending,
        };

        public static readonly IReadOnlyDictionary<string, Club> Clubs = new Dictionary<string, Club>
        {
            ["rma"] = new Club { Id = "rma", Name = "Real Madrid", Short = "RMA", Primary = "#FEE48B", Secondary = "#8A6D1D" },
            ["bar"] = new Club { Id = "bar", Name = "Barcelona", Short = "FCB", Primary = "#A50044", Secondary = "#004D98" },
            ["atm"] = new Club { Id = "atm", Name = "Atlético Madrid", Short = "ATM", Primary = "#CB3524", Secondary = "#26437A" },
            ["vil"] = new Club { Id = "vil", Name = "Villarreal", Short = "VIL", Primary = "#FFF36E", Secondary = "#235B4E" },
            ["sev"] = new Club { Id = "sev", Name = "Sevilla", Short = "SEV", Primary = "#FFFFFF", Secondary = "#C1272D" },
        };

        public static Club UserClub => Clubs["rma"];
        public static Club RivalClub => Clubs["bar"];

        /// <summary>4-3-3 o'rinlari tartibida (0 — darvozabon).</summary>
        public static readonly IReadOnlyList<Player> StartingSquad = new[]
        {
            P("Courtois", "GK", 93, 1, 50, 40, 80, 94),
            P("Mendy", "LB", 86, 23, 88, 60, 80, 85),
            P("Rüdiger", "CB", 89, 22, 85, 62, 82, 90),
            P("Militão", "CB", 89, 3, 86, 64, 80, 89),
            P("Carvajal", "RB", 87, 2, 84, 70, 84, 86),
            P("Valverde", "CM", 90, 15, 89, 85, 88, 84),
            P("Bellingham", "CM", 94, 5, 83, 90, 92, 84),
            P("Modrić", "CM", 90, 10, 72, 82, 94, 70),
            P("Vinícius Jr.", "LW", 94, 7, 96, 88, 87, 45),
            P("Mbappé", "ST", 96, 9, 98, 96, 86, 42),
            P("Rodrygo", "RW", 89, 11, 91, 86, 84, 42),
        };

        public static readonly IReadOnlyList<Player> StartingReserves = new[]
        {
            P("Lunin", "GK", 84, 13, 48, 40, 76, 85),
            P("Camavinga", "CM", 88, 6, 85, 74, 86, 84),
            P("Tchouaméni", "CM", 87, 18, 78, 72, 84, 87),
            P("Güler", "RW", 85, 24, 82, 84, 87, 40),
            P("Alaba", "CB", 86, 4, 76, 70, 85, 87),
        };

        public static readonly IReadOnlyList<Player> PackPool = new[]
        {
            P("Haaland", "ST", 97, 9, 93, 96, 78, 45),
            P("Kane", "ST", 95, 10, 74, 95, 84, 48),
            P("Saka", "RW", 94, 7, 90, 87, 88, 52),
            P("Foden", "CM", 94, 47, 87, 88, 92, 60),
            P("Musiala", "CM", 93, 42, 89, 86, 90, 58),
            P("Wirtz", "CM", 92, 10, 85, 85, 91, 55),
            P("Leão", "LW", 92, 10, 94, 85, 84, 40),
            P("Osimhen", "ST", 92, 9, 91, 89, 72, 42),
            P("Kvaratskhelia", "LW", 91, 77, 92, 84, 86, 38),
            P("Barella", "CM", 91, 23, 84, 82, 89, 76),
            P("Alexander-Arnold", "RB", 92, 66, 86, 85, 93, 80),
            P("Koundé", "RB", 90, 23, 89, 70, 84, 89),
            P("Saliba", "CB", 91, 2, 87, 62, 82, 91),
            P("Gabriel", "CB", 90, 6, 84, 65, 80, 90),
            P("Ter Stegen", "GK", 92, 1, 52, 40, 86, 92),
            P("Donnarumma", "GK", 93, 99, 50, 38, 84, 93),
            P("Pedri", "CM", 91, 8, 84, 82, 95, 74),
            P("Yamal", "RW", 92, 19, 93, 87, 88, 40),
            P("Lewandowski", "ST", 91, 9, 76, 94, 82, 45),
            P("Raphinha", "LW", 89, 11, 90, 86, 85, 46),
        };

        /// <summary>Raqib (Barcelona) tarkibi 4-3-3 tartibida.</summary>
        public static IReadOnlyList<Player> RivalSquad => new[]
        {
            "ter-stegen", "kounde", "saliba", "gabriel", "alexander-arnold",
            "pedri", "musiala", "wirtz", "raphinha", "lewandowski", "yamal",
        }.Select(id => PackPool.First(p => p.id == id)).ToArray();

        public static readonly IReadOnlyList<TransferTarget> TransferMarket = new[]
        {
            T("Haaland", 185_000_000, "Man City"),
            T("Kane", 95_000_000, "Bayern"),
            T("Foden", 110_000_000, "Man City"),
            T("Saka", 120_000_000, "Arsenal"),
            T("Musiala", 130_000_000, "Bayern"),
            T("Saliba", 85_000_000, "Arsenal"),
            T("Wirtz", 140_000_000, "Leverkusen"),
            T("Donnarumma", 75_000_000, "PSG"),
        };

        private static TransferTarget T(string name, long price, string club) =>
            new TransferTarget { Player = PackPool.First(p => p.name == name), Price = price, SellingClub = club };

        public static Standing[] Standings() => new[]
        {
            new Standing { clubId = "rma", played = 12, won = 11, drawn = 1, lost = 0, goalsFor = 34, goalsAgainst = 9 },
            new Standing { clubId = "bar", played = 12, won = 10, drawn = 1, lost = 1, goalsFor = 37, goalsAgainst = 12 },
            new Standing { clubId = "atm", played = 12, won = 9, drawn = 1, lost = 2, goalsFor = 26, goalsAgainst = 11 },
            new Standing { clubId = "vil", played = 12, won = 8, drawn = 2, lost = 2, goalsFor = 24, goalsAgainst = 14 },
            new Standing { clubId = "sev", played = 12, won = 7, drawn = 3, lost = 2, goalsFor = 19, goalsAgainst = 13 },
        };

        public static readonly IReadOnlyList<Pack> Packs = new[]
        {
            new Pack { Id = "standard", Name = "STANDARD PACK", Price = 100_000, Currency = Currency.Coins, Count = 3, MinRating = 90, Accent = "#2F80ED", Tag = "3 CARDS" },
            new Pack { Id = "premium", Name = "PREMIUM PACK", Price = 500, Currency = Currency.Gems, Count = 5, MinRating = 91, Accent = "#8B5CF6", Tag = "5 CARDS · 91+" },
            new Pack { Id = "legends", Name = "LEGENDS PACK", Price = 2_500, Currency = Currency.Gems, Count = 1, MinRating = 94, Accent = "#F5C518", Tag = "LIMITED TIME" },
        };

        public static readonly IReadOnlyList<AchievementDef> Achievements = new[]
        {
            new AchievementDef { Id = "win_10", Title = "WIN 10 MATCHES", Description = "Win matches in any mode", RewardCoins = 100_000, Target = 10 },
            new AchievementDef { Id = "score_50", Title = "SCORE 50 GOALS", Description = "Score goals with your club", RewardCoins = 150_000, Target = 50 },
            new AchievementDef { Id = "level_25", Title = "REACH LEVEL 25", Description = "Gain experience in every mode", RewardCoins = 200_000, Target = 25 },
            new AchievementDef { Id = "tournament", Title = "WIN A TOURNAMENT", Description = "Lift the Champions League trophy", RewardCoins = 500_000, Target = 1 },
            new AchievementDef { Id = "sniper", Title = "PENALTY SNIPER", Description = "Score 8 penalties in a row", RewardCoins = 80_000, Target = 8 },
        };

        public static readonly IReadOnlyList<TrainingDrill> Drills = new[]
        {
            new TrainingDrill { Id = "ball", Category = "TECHNICAL", Title = "BALL CONTROL", Description = "Dribbling, first touch and close control", Stat = "pace", Accent = "#2F80ED", Minutes = 20, Cost = 25_000 },
            new TrainingDrill { Id = "finish", Category = "ATTACK", Title = "FINISHING", Description = "Improve shot accuracy and composure", Stat = "shooting", Accent = "#F5C518", Minutes = 25, Cost = 30_000 },
            new TrainingDrill { Id = "shape", Category = "TACTICS", Title = "TEAM SHAPE", Description = "Improve positioning and team movement", Stat = "passing", Accent = "#27C281", Minutes = 30, Cost = 30_000 },
            new TrainingDrill { Id = "strength", Category = "FITNESS", Title = "STRENGTH", Description = "Build stamina and physical duels", Stat = "defending", Accent = "#2F80ED", Minutes = 20, Cost = 25_000 },
        };
    }
}
