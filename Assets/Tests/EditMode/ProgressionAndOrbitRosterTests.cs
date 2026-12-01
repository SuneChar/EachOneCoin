using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using QFramework;

namespace EachOneCoin.Tests.EditMode
{
    public sealed class ProgressionAndOrbitRosterTests
    {
        private sealed class InMemoryProgressionStorage : IProgressionStorage
        {
            public ProgressionSaveData Stored;
            public int SaveCount;
            public int ClearCount;

            public bool TryLoad(out ProgressionSaveData data)
            {
                if (Stored == null)
                {
                    data = null;
                    return false;
                }
                data = Stored.Clone();
                return true;
            }

            public void Save(ProgressionSaveData data)
            {
                Stored = data != null ? data.Clone() : null;
                SaveCount++;
            }

            public void Clear()
            {
                Stored = null;
                ClearCount++;
            }
        }

        private ProgressionModel model;
        private ProgressionSystem system;
        private InMemoryProgressionStorage storage;
        private string tempDir;

        [SetUp]
        public void SetUp()
        {
            model = GameArchitecture.Interface.GetModel<ProgressionModel>();
            system = GameArchitecture.Interface.GetSystem<ProgressionSystem>();
            storage = new InMemoryProgressionStorage();

            var rules = new List<AchievementRuleSpec>
            {
                new AchievementRuleSpec("first_match", "初次登台", "完成 1 场对局", AchievementMetric.MatchesPlayed, 1),
                new AchievementRuleSpec("long_coin_chain", "长一串金币", "在 5 秒内连续收集到 5 枚金币", AchievementMetric.CoinStreakFiveInFiveSeconds, 1),
                new AchievementRuleSpec("replay_watch", "复盘达人", "观看 1 次回放", AchievementMetric.ReplaysWatched, 1),
                new AchievementRuleSpec("codex_read", "图鉴探索", "查看 2 条图鉴", AchievementMetric.CodexEntriesViewed, 2)
            };

            system.Configure(storage, rules);
            system.ClearAllProgress();

            tempDir = Path.Combine(Path.GetTempPath(), "EachOneCoin_ProgTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
        }

        [TearDown]
        public void TearDown()
        {
            system.ClearAllProgress();
            system.Configure(null, Array.Empty<AchievementRuleSpec>());
            if (!string.IsNullOrEmpty(tempDir) && Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        [Test]
        public void RecordMatchOutcome_IgnoresReplayMatches()
        {
            ProjectProgression.RecordMatch(system, new MatchOutcomeRecord
            {
                IsReplay = true,
                Won = true,
                CoinsCollected = 25,
                MapId = "arena_default"
            });

            Assert.AreEqual(0, model.GetMetricValue(AchievementMetric.MatchesPlayed));
            Assert.AreEqual(0, model.GetMetricValue(AchievementMetric.MatchesWon));
            Assert.AreEqual(0, model.GetMetricValue(AchievementMetric.CoinsCollected));
            Assert.IsFalse(model.IsAchievementUnlocked("first_match"));
            Assert.AreEqual(0, storage.SaveCount);
        }

        [Test]
        public void RecordMatchOutcome_UpdatesMetricsUnlocksAchievementsAndPersists()
        {
            var unlocked = new List<string>();
            Action<string> handler = id => unlocked.Add(id);
            model.AchievementUnlocked += handler;
            try
            {
                ProjectProgression.RecordMatch(system, new MatchOutcomeRecord
                {
                    IsReplay = false,
                    IsLan = false,
                    Won = true,
                    CoinsCollected = 12,
                    CoinsStolen = 3,
                    DashHits = 4,
                    Flawless = true,
                    AchievedFiveCoinsInFiveSeconds = true,
                    SurvivedSeconds = 90,
                    MapId = "arena_default"
                });

                Assert.AreEqual(1, model.GetMetricValue(AchievementMetric.MatchesPlayed));
                Assert.AreEqual(1, model.GetMetricValue(AchievementMetric.SoloWins));
                Assert.AreEqual(1, model.GetMetricValue(AchievementMetric.CoinStreakFiveInFiveSeconds));
                Assert.AreEqual(1, model.GetMetricValue(AchievementMetric.UniqueMapsPlayed));
                Assert.IsTrue(model.IsAchievementUnlocked("first_match"));
                Assert.IsTrue(model.IsAchievementUnlocked("long_coin_chain"));
                Assert.AreEqual(2, unlocked.Count);
                Assert.IsNotNull(storage.Stored);
                Assert.AreEqual(2, storage.Stored.unlockedAchievementIds.Count);
            }
            finally
            {
                model.AchievementUnlocked -= handler;
            }
        }

        [Test]
        public void RecordCodexAndReplay_DeduplicatesCodexEntriesAndUnlocks()
        {
            ProjectProgression.RecordCodexEntryViewed(system, "hazard_spike_trap");
            ProjectProgression.RecordCodexEntryViewed(system, "hazard_spike_trap");
            Assert.AreEqual(1, model.GetMetricValue(AchievementMetric.CodexEntriesViewed));
            Assert.IsFalse(model.IsAchievementUnlocked("codex_read"));

            ProjectProgression.RecordCodexEntryViewed(system, "hazard_moving_obstacle");
            Assert.AreEqual(2, model.GetMetricValue(AchievementMetric.CodexEntriesViewed));
            Assert.IsTrue(model.IsAchievementUnlocked("codex_read"));

            ProjectProgression.RecordReplayWatched(system);
            Assert.IsTrue(model.IsAchievementUnlocked("replay_watch"));
        }

        [Test]
        public void Apply_BatchesChangesAndDeduplicatesUniqueEntries()
        {
            var changes = new ProgressionChangeSet();
            changes.Add(AchievementMetric.MatchesPlayed, 1);
            changes.Maximum(AchievementMetric.MaxCoinsSingleMatch, 7);
            changes.UniqueMap("arena_default");
            changes.UniqueCodexEntry("hazard_spike");
            system.Apply(changes);
            Assert.AreEqual(1, storage.SaveCount);
            Assert.AreEqual(7, model.GetMetricValue(AchievementMetric.MaxCoinsSingleMatch));
            Assert.AreEqual(1, model.GetMetricValue(AchievementMetric.UniqueMapsPlayed));
            Assert.AreEqual(1, model.GetMetricValue(AchievementMetric.CodexEntriesViewed));
            var duplicates = new ProgressionChangeSet();
            duplicates.Maximum(AchievementMetric.MaxCoinsSingleMatch, 5);
            duplicates.UniqueMap("arena_default");
            duplicates.UniqueCodexEntry("hazard_spike");
            system.Apply(duplicates);
            Assert.AreEqual(1, storage.SaveCount);
        }

        [Test]
        public void RecordMatchOutcome_LanWinUsesLanCounterAndSavesOnce()
        {
            ProjectProgression.RecordMatch(system, new MatchOutcomeRecord { IsLan = true, Won = true });
            Assert.AreEqual(1, model.GetMetricValue(AchievementMetric.LanWins));
            Assert.AreEqual(0, model.GetMetricValue(AchievementMetric.SoloWins));
            Assert.AreEqual(1, storage.SaveCount);
        }

        [Test]
        public void MatchProgressionTracker_CountsOnlyLocalCoinEventsAndDetectsStreak()
        {
            var trackerType = Type.GetType("EachOneCoin.Gameplay.MatchProgressionTracker, Assembly-CSharp", true);
            var coordinatorType = Type.GetType("EachOneCoin.Gameplay.MatchCoordinator, Assembly-CSharp", true);
            var feedType = Type.GetType("EachOneCoin.Gameplay.MatchFeedEvent, Assembly-CSharp", true);
            var root = new UnityEngine.GameObject("ProgressionTrackerTest");
            root.SetActive(false);
            try
            {
                var coordinator = root.AddComponent(coordinatorType);
                var tracker = root.AddComponent(trackerType);
                const BindingFlags instance = BindingFlags.NonPublic | BindingFlags.Instance;
                trackerType.GetField("match", instance).SetValue(tracker, coordinator);
                var create = feedType.GetMethod("CreateCoinCollected");
                var handle = trackerType.GetMethod("HandleFeedEvent", instance);
                handle.Invoke(tracker, new[] { create.Invoke(null, new object[] { 1, 4 }) });
                Assert.AreEqual(0, trackerType.GetField("coinsCollected", instance).GetValue(tracker));
                handle.Invoke(tracker, new[] { create.Invoke(null, new object[] { 0, 5 }) });
                Assert.AreEqual(5, trackerType.GetField("coinsCollected", instance).GetValue(tracker));
                Assert.IsTrue((bool)trackerType.GetField("achievedFiveCoinsInFiveSeconds", instance).GetValue(tracker));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void JsonProgressionStorage_RoundTripsAndRecoversFromCorruptJson()
        {
            var storageType = Type.GetType("EachOneCoin.Gameplay.Codex.JsonProgressionStorage, Assembly-CSharp", true);
            string filePath = Path.Combine(tempDir, "prog.json");
            var jsonStorage = (IProgressionStorage)Activator.CreateInstance(storageType, new object[] { filePath });

            var sample = new ProgressionSaveData();
            sample.AddCounter(AchievementMetric.MatchesPlayed, 3);
            sample.Unlock("first_match");
            jsonStorage.Save(sample);

            Assert.IsTrue(jsonStorage.TryLoad(out var loaded));
            Assert.IsNotNull(loaded);
            Assert.AreEqual(3, loaded.GetCounter(AchievementMetric.MatchesPlayed));
            Assert.IsTrue(loaded.IsUnlocked("first_match"));

            File.WriteAllText(filePath, "{corrupt json!!!");
            Assert.IsFalse(jsonStorage.TryLoad(out var recovered));
            Assert.IsNull(recovered);
            Assert.IsTrue(File.Exists(filePath + ".corrupt"));

            var buildFileName = storageType.GetMethod("BuildFileName", BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(buildFileName);
            string nameA = (string)buildFileName.Invoke(null, new object[] { "E:/CloneA/Assets", true });
            string nameB = (string)buildFileName.Invoke(null, new object[] { "E:/CloneB/Assets", true });
            Assert.AreNotEqual(nameA, nameB);
        }

        [Test]
        public void BootOrbitRosterService_BuildsSoloAndLanOfflineSlots()
        {
            var serviceType = Type.GetType("EachOneCoin.Gameplay.Boot.BootOrbitRosterService, Assembly-CSharp", true);
            var modeType = Type.GetType("EachOneCoin.Gameplay.Boot.BootPlayMode, Assembly-CSharp", true);
            var nodeType = Type.GetType("EachOneCoin.Gameplay.Boot.BootOrbitNodeInfo, Assembly-CSharp", true);
            var method = serviceType.GetMethod("BuildSoloOrOfflineRoster", BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(method);

            var buffer = Array.CreateInstance(nodeType, 4);
            object soloMode = Enum.Parse(modeType, "Solo");
            method.Invoke(null, new object[] { soloMode, "测试玩家", buffer });

            object slot0 = buffer.GetValue(0);
            object slot1 = buffer.GetValue(1);
            Assert.AreEqual("测试玩家", nodeType.GetField("DisplayName").GetValue(slot0));
            Assert.AreEqual("YOU", nodeType.GetField("RoleTag").GetValue(slot0));
            Assert.AreEqual("BOT", nodeType.GetField("RoleTag").GetValue(slot1));

            object lanMode = Enum.Parse(modeType, "Lan");
            method.Invoke(null, new object[] { lanMode, "测试玩家", buffer });
            object lanSlot0 = buffer.GetValue(0);
            object lanSlot1 = buffer.GetValue(1);
            Assert.AreEqual("P1", nodeType.GetField("RoleTag").GetValue(lanSlot0));
            Assert.AreEqual("P2", nodeType.GetField("RoleTag").GetValue(lanSlot1));
            Assert.AreEqual(false, nodeType.GetField("IsOccupied").GetValue(lanSlot1));
        }
    }
}
