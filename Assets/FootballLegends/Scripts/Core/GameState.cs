using System;
using System.Collections.Generic;
using System.Linq;

namespace FootballLegends.Core
{
    [Serializable]
    public class ProgressEntry
    {
        public string id;
        public int value;
    }

    [Serializable]
    public class Settings
    {
        public bool sound = true;
        public bool haptics = true;
        public bool subtitles = true;
        public bool colorAssist;
        /// <summary>Match davomiyligi (real soniya).</summary>
        public int matchLength = 240;
        public Difficulty difficulty = Difficulty.Normal;
        /// <summary>0 — Low, 1 — Medium, 2 — High.</summary>
        public int quality = 2;
        public float masterVolume = 0.8f;
    }

    [Serializable]
    public class Career
    {
        public int matches = 128, wins = 92, goals = 86, assists = 52, trophies = 2;
        public int appearances = 24, seasonGoals = 18, seasonAssists = 9;
    }

    /// <summary>Saqlanadigan holat. JsonUtility uchun faqat ochiq maydonlar va List.</summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public int level = 18;
        public int xp = 7_240;
        public int xpMax = 10_000;
        public long coins = 2_450_000;
        public long gems = 8_750;
        public string formation = "4-3-3";
        public string mentality = "ATTACKING";
        /// <summary>Aynan 11 ta; indeks = sxemadagi o'rin.</summary>
        public List<Player> lineup = new List<Player>();
        public List<Player> reserves = new List<Player>();
        public List<string> signed = new List<string>();
        public List<Standing> table = new List<Standing>();
        public Career career = new Career();
        public bool uclChampion;
        public List<ProgressEntry> progress = new List<ProgressEntry>();
        public List<string> claimed = new List<string>();
        public int bestPenaltyGoals;
        public int trainingPoints = 12;
        public string dailyClaimedOn = "";
        public Settings settings = new Settings();

        public static SaveData CreateDefault()
        {
            var data = new SaveData
            {
                lineup = GameData.StartingSquad.Select(p => p.Clone()).ToList(),
                reserves = GameData.StartingReserves.Select(p => p.Clone()).ToList(),
                table = GameData.Standings().ToList(),
            };
            foreach (var (id, value) in new[] { ("win_10", 6), ("score_50", 41), ("level_25", 18), ("tournament", 0), ("sniper", 0) })
            {
                data.progress.Add(new ProgressEntry { id = id, value = value });
            }
            return data;
        }

        /// <summary>Saqlov to'g'riligini tekshiradi (eski yoki buzilgan bo'lsa false).</summary>
        public bool IsValid() =>
            version == CurrentVersion &&
            lineup != null && lineup.Count == 11 && lineup.All(p => p != null && !string.IsNullOrEmpty(p.id)) &&
            xpMax > 0 && xp >= 0 && xp < xpMax &&
            reserves != null && reserves.All(p => p != null && !string.IsNullOrEmpty(p.id)) &&
            signed != null && table != null && table.Count > 0 && table.All(row => row is object) &&
            formation != null && Formations.All.ContainsKey(formation) &&
            coins >= 0 && gems >= 0 && settings != null && career != null && progress != null &&
            progress.All(entry => entry != null) && claimed != null;
    }

    /// <summary>Saqlash joyi (Unity'da PlayerPrefs, testlarda xotira).</summary>
    public interface ISaveStore
    {
        string Load();
        void Save(string json);
    }

    public interface IBackupStore : ISaveStore
    {
        string LoadBackup();
        void SaveBackup(string json);
    }

    /// <summary>JSON (Unity'da JsonUtility).</summary>
    public interface IJson
    {
        string ToJson(SaveData data);
        SaveData FromJson(string json);
    }

    public struct MatchReport
    {
        public int GoalsFor, GoalsAgainst, Assists;
        public bool IsFinal;
    }

    public struct Reward
    {
        public long Coins, Gems;
        public int Xp;
    }

    public sealed class PackCard
    {
        public Player Player;
        public long DuplicateCoins;
    }

    public enum PurchaseResult { Ok, NotEnoughFunds, NotAvailable }

    /// <summary>O'yinning yagona holat manbai: har o'zgarishda saqlaydi va <see cref="Changed"/> yuboradi.</summary>
    public sealed class GameState
    {
        public const int MaxRating = 99;
        private readonly ISaveStore _store;
        private readonly IJson _json;
        private readonly Rng _rng;

        private string _lastValid;
        public bool RecoveredFromBackup { get; private set; }
        public bool SaveFailed { get; private set; }

        public SaveData Data { get; private set; }

        public event Action Changed;

        public GameState(ISaveStore store, IJson json, Rng rng = null)
        {
            _store = store;
            _json = json;
            _rng = rng ?? Rngs.System();
            if (store != null) Data = TryLoad(store.Load);
            if (Data == null && store is IBackupStore backup)
            {
                Data = TryLoad(backup.LoadBackup);
                RecoveredFromBackup = Data != null;
            }
            Data ??= SaveData.CreateDefault();
        }

        private SaveData TryLoad(Func<string> load)
        {
            try
            {
                var raw = load();
                if (string.IsNullOrEmpty(raw)) return null;
                var data = _json.FromJson(raw);
                if (data == null || !data.IsValid()) return null;
                _lastValid = raw;
                return data;
            }
            catch (Exception)
            {
                return null;
            }
        }

        // ---- Hisoblanadigan qiymatlar ----

        public double TeamPower => Data.lineup.Average(p => p.rating);

        public IEnumerable<Player> AllPlayers => Data.lineup.Concat(Data.reserves);

        public bool Owns(string id) => AllPlayers.Any(p => p.id == id);

        public IEnumerable<TransferTarget> Market =>
            GameData.TransferMarket.Where(t => !Owns(t.Player.id) && !Data.signed.Contains(t.Player.id));

        public int ProgressOf(string id)
        {
            var def = GameData.Achievements.FirstOrDefault(a => a.Id == id);
            var entry = Data.progress.FirstOrDefault(p => p.id == id);
            return Math.Min(def?.Target ?? 0, entry?.value ?? 0);
        }

        public bool IsClaimed(string id) => Data.claimed.Contains(id);

        public int ClaimableCount => GameData.Achievements.Count(a => ProgressOf(a.Id) >= a.Target && !IsClaimed(a.Id));

        /// <summary>Barcha yutuqlar bo'yicha umumiy foiz.</summary>
        public int LegacyPercent =>
            (int)Math.Round(GameData.Achievements.Average(a => (double)ProgressOf(a.Id) / a.Target) * 100);

        public static long SellPrice(Player p) => p.rating * 900_000L;

        public static long UpgradeCost(Player p) => Math.Max(1, p.rating - 84) * 40_000L;

        // ---- Match va mashg'ulot ----

        public Reward RecordMatch(MatchReport report)
        {
            var d = Data;
            var won = report.GoalsFor > report.GoalsAgainst;
            var draw = report.GoalsFor == report.GoalsAgainst;

            d.career.matches++;
            d.career.appearances++;
            d.career.goals += report.GoalsFor;
            d.career.seasonGoals += report.GoalsFor;
            d.career.assists += report.Assists;
            d.career.seasonAssists += report.Assists;
            if (won) d.career.wins++;

            foreach (var row in d.table)
            {
                int gf = report.GoalsFor, ga = report.GoalsAgainst;
                if (row.clubId != GameData.UserClub.Id)
                {
                    // Qolgan klublar natijasi simulyatsiya qilinadi.
                    gf = (int)(_rng() * 4);
                    ga = (int)(_rng() * 3);
                }
                row.played++;
                row.goalsFor += gf;
                row.goalsAgainst += ga;
                if (gf > ga) row.won++;
                else if (gf == ga) row.drawn++;
                else row.lost++;
            }
            d.table = d.table
                .OrderByDescending(r => r.Points).ThenByDescending(r => r.GoalDifference).ThenByDescending(r => r.goalsFor)
                .ToList();

            Bump("score_50", report.GoalsFor);
            if (won) Bump("win_10", 1);

            var reward = new Reward
            {
                Coins = won ? 150_000 : draw ? 60_000 : 25_000,
                Xp = won ? 400 : draw ? 200 : 100,
            };
            if (report.IsFinal && won)
            {
                d.uclChampion = true;
                d.career.trophies++;
                Bump("tournament", 1);
                reward.Coins += 500_000;
                reward.Gems += 250;
            }
            d.coins += reward.Coins;
            d.gems += reward.Gems;
            GainXp(reward.Xp);
            Commit();
            return reward;
        }

        public Reward RecordPenalties(int goals, int bestStreak)
        {
            var reward = new Reward { Coins = goals * 5_000L, Xp = goals * 20 };
            Data.coins += reward.Coins;
            Data.bestPenaltyGoals = Math.Max(Data.bestPenaltyGoals, goals);
            var sniper = Entry("sniper");
            sniper.value = Math.Max(sniper.value, bestStreak);
            GainXp(reward.Xp);
            Commit();
            return reward;
        }

        public bool ClaimAchievement(string id)
        {
            var def = GameData.Achievements.FirstOrDefault(a => a.Id == id);
            if (def == null || IsClaimed(id) || ProgressOf(id) < def.Target) return false;
            Data.claimed.Add(id);
            Data.coins += def.RewardCoins;
            Commit();
            return true;
        }

        /// <summary>Mashg'ulot: tanlangan statni starting XI bo'yicha +1 oshiradi.</summary>
        public PurchaseResult Train(string drillId)
        {
            var drill = GameData.Drills.FirstOrDefault(x => x.Id == drillId);
            if (drill == null) return PurchaseResult.NotAvailable;
            if (Data.trainingPoints <= 0 || Data.coins < drill.Cost) return PurchaseResult.NotEnoughFunds;
            Data.coins -= drill.Cost;
            Data.trainingPoints--;
            foreach (var p in Data.lineup)
            {
                switch (drill.Stat)
                {
                    case "pace": p.pace = Math.Min(MaxRating, p.pace + 1); break;
                    case "shooting": p.shooting = Math.Min(MaxRating, p.shooting + 1); break;
                    case "passing": p.passing = Math.Min(MaxRating, p.passing + 1); break;
                    default: p.defending = Math.Min(MaxRating, p.defending + 1); break;
                }
            }
            GainXp(60);
            Commit();
            return PurchaseResult.Ok;
        }

        // ---- Do'kon va transfer ----

        public PurchaseResult OpenPack(string packId, out List<PackCard> cards)
        {
            cards = new List<PackCard>();
            var pack = GameData.Packs.FirstOrDefault(p => p.Id == packId);
            if (pack == null) return PurchaseResult.NotAvailable;
            if (Balance(pack.Currency) < pack.Price) return PurchaseResult.NotEnoughFunds;
            Spend(pack.Currency, pack.Price);

            var pool = GameData.PackPool.Where(p => p.rating >= pack.MinRating).ToList();
            for (var i = 0; i < pack.Count; i++)
            {
                var player = Rngs.Pick(pool, _rng).Clone();
                // Takroriy karta tangaga aylanadi.
                var duplicate = Owns(player.id) ? player.rating * 500L : 0;
                if (duplicate > 0) Data.coins += duplicate;
                else Data.reserves.Add(player);
                cards.Add(new PackCard { Player = player, DuplicateCoins = duplicate });
            }
            Commit();
            return PurchaseResult.Ok;
        }

        /// <summary>Demo: kuniga bir marta bepul bonus (haqiqiy to'lov yo'q).</summary>
        public bool ClaimDailyBonus(string today)
        {
            if (Data.dailyClaimedOn == today) return false;
            Data.dailyClaimedOn = today;
            Data.coins += 250_000;
            Data.gems += 100;
            Commit();
            return true;
        }

        public PurchaseResult BuyPlayer(string id)
        {
            var target = Market.FirstOrDefault(t => t.Player.id == id);
            if (target == null) return PurchaseResult.NotAvailable;
            if (Data.coins < target.Price) return PurchaseResult.NotEnoughFunds;
            Data.coins -= target.Price;
            Data.reserves.Add(target.Player.Clone());
            Data.signed.Add(id);
            Commit();
            return PurchaseResult.Ok;
        }

        /// <summary>Faqat zaxiradagi o'yinchi sotiladi — asosiy 11 talik buzilmaydi.</summary>
        public bool SellPlayer(string id)
        {
            var player = Data.reserves.FirstOrDefault(p => p.id == id);
            if (player == null) return false;
            Data.reserves.Remove(player);
            Data.coins += SellPrice(player);
            Commit();
            return true;
        }

        public PurchaseResult UpgradePlayer(string id)
        {
            var player = AllPlayers.FirstOrDefault(p => p.id == id);
            if (player == null || player.rating >= MaxRating) return PurchaseResult.NotAvailable;
            var cost = UpgradeCost(player);
            if (Data.coins < cost) return PurchaseResult.NotEnoughFunds;
            Data.coins -= cost;
            player.rating++;
            player.pace = Math.Min(MaxRating, player.pace + 1);
            player.shooting = Math.Min(MaxRating, player.shooting + 1);
            player.passing = Math.Min(MaxRating, player.passing + 1);
            player.defending = Math.Min(MaxRating, player.defending + 1);
            Commit();
            return PurchaseResult.Ok;
        }

        // ---- Tarkib ----

        /// <summary>Ikki o'yinchini almashtiradi. Darvoza o'rniga faqat darvozabon tushadi.</summary>
        public bool SwapPlayers(string aId, string bId)
        {
            if (aId == bId) return false;
            var a = Locate(aId);
            var b = Locate(bId);
            if (a.list == null || b.list == null) return false;
            var pa = a.list[a.index];
            var pb = b.list[b.index];
            bool Allowed(List<Player> list, int i, Player incoming) =>
                list != Data.lineup || (i == 0) == (incoming.position == "GK");
            if (!Allowed(a.list, a.index, pb) || !Allowed(b.list, b.index, pa)) return false;
            a.list[a.index] = pb;
            b.list[b.index] = pa;
            Commit();
            return true;
        }

        private (List<Player> list, int index) Locate(string id)
        {
            var i = Data.lineup.FindIndex(p => p.id == id);
            if (i >= 0) return (Data.lineup, i);
            var j = Data.reserves.FindIndex(p => p.id == id);
            return j >= 0 ? (Data.reserves, j) : (null, -1);
        }

        public void SetFormation(string formation)
        {
            if (!Formations.All.ContainsKey(formation)) return;
            Data.lineup = Formations.Arrange(Data.lineup, formation);
            Data.formation = formation;
            Commit();
        }

        public void SetMentality(string mentality)
        {
            Data.mentality = mentality;
            Commit();
        }

        /// <summary>Eng kuchli va pozitsiyasiga mos 11 talik.</summary>
        public void AutoLineup()
        {
            var all = AllPlayers.ToList();
            var lineup = Formations.Arrange(all, Data.formation);
            var used = new HashSet<string>(lineup.Select(p => p.id));
            Data.lineup = lineup;
            Data.reserves = all.Where(p => !used.Contains(p.id)).OrderByDescending(p => p.rating).ToList();
            Commit();
        }

        public void UpdateSettings(Action<Settings> change)
        {
            change(Data.settings);
            Commit();
        }

        public void Reset()
        {
            Data = SaveData.CreateDefault();
            _lastValid = null;
            Commit();
        }

        // ---- Ichki ----

        private long Balance(Currency c) => c == Currency.Coins ? Data.coins : Data.gems;

        private void Spend(Currency c, long amount)
        {
            if (c == Currency.Coins) Data.coins -= amount;
            else Data.gems -= amount;
        }

        private ProgressEntry Entry(string id)
        {
            var entry = Data.progress.FirstOrDefault(p => p.id == id);
            if (entry != null) return entry;
            entry = new ProgressEntry { id = id };
            Data.progress.Add(entry);
            return entry;
        }

        private void Bump(string id, int delta) => Entry(id).value += delta;

        private void GainXp(int amount)
        {
            long pending = (long)Data.xp + amount;
            while (pending >= Data.xpMax)
            {
                pending -= Data.xpMax;
                Data.level++;
                Data.xpMax = (int)Math.Min(int.MaxValue, Math.Max(Data.xpMax + 1.0, Math.Round(Data.xpMax * 1.25)));
            }
            Data.xp = (int)pending;
            var level = Entry("level_25");
            level.value = Math.Max(level.value, Data.level);
        }

        private void Commit()
        {
            try
            {
                SaveFailed = false;
                if (_store != null)
                {
                    var raw = _json.ToJson(Data);
                    if (string.IsNullOrEmpty(raw)) throw new InvalidOperationException("Empty save");
                    // Never rotate unreadable on-disk data over the last known good copy.
                    if (_store is IBackupStore backup) backup.SaveBackup(_lastValid ?? raw);
                    _store.Save(raw);
                    _lastValid = raw;
                }
            }
            catch (Exception)
            {
                SaveFailed = true;
            }
            Changed?.Invoke();
        }
    }
}
