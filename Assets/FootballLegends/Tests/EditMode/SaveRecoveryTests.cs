using System;
using FootballLegends.Core;
using NUnit.Framework;

namespace FootballLegends.Tests
{
    public sealed class SaveRecoveryTests
    {
        private sealed class Store : IBackupStore, IJson
        {
            public string Primary, Backup;
            public bool Offline;
            public string Load() => Primary;
            public string LoadBackup() => Backup;
            public void SaveBackup(string json) => Backup = json;
            public void Save(string json)
            {
                if (Offline) throw new InvalidOperationException();
                Primary = json;
            }
            public string ToJson(SaveData data) => data.level.ToString();
            public SaveData FromJson(string json)
            {
                var data = SaveData.CreateDefault();
                if (json == "invalid") data.xpMax = 0;
                else data.level = int.Parse(json);
                return data;
            }
        }

        [TestCase("invalid")]
        [TestCase("broken")]
        [TestCase(null)]
        public void RecoverWithoutRotatingBadPrimary(string primary)
        {
            var store = new Store { Primary = primary, Backup = "32" };
            var state = new GameState(store, store);
            Assert.IsTrue(state.RecoveredFromBackup);
            Assert.AreEqual(32, state.Data.level);
            state.UpdateSettings(s => s.sound = false);
            Assert.AreEqual("32", store.Backup);
            Assert.AreEqual("32", store.Primary);
        }

        [Test]
        public void ExistingPrimaryWinsAndFailedWritesDoNotAdvanceBackup()
        {
            var store = new Store { Primary = "40", Backup = "30", Offline = true };
            var state = new GameState(store, store);
            Assert.IsFalse(state.RecoveredFromBackup);
            state.Data.level = 41;
            state.UpdateSettings(s => s.sound = false);
            Assert.IsTrue(state.SaveFailed);
            store.Offline = false;
            state.UpdateSettings(s => s.sound = true);
            Assert.IsFalse(state.SaveFailed);
            Assert.AreEqual("40", store.Backup);
            Assert.AreEqual("41", store.Primary);
        }

        [Test]
        public void ResetDoesNotResurrectPreviousCareer()
        {
            var store = new Store { Primary = "50" };
            new GameState(store, store).Reset();
            Assert.AreEqual(store.Primary, store.Backup);
            Assert.AreNotEqual("50", store.Primary);
        }
    }
}
