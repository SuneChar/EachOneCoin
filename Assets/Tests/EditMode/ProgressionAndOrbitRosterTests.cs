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
            public bool FailClear;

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
                TryClear(out _);
            }

            public bool TryClear(out string error)
            {
                ClearCount++;
                error = FailClear ? "模拟存档清理失败" : string.Empty;
                if (FailClear) return false;
                Stored = null;
                return true;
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
            storage.FailClear = false;
            system.ClearAllProgress();
            system.Configure(null, Array.Empty<AchievementRuleSpec>());
            if (!string.IsNullOrEmpty(tempDir) && Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        [Test]
        public void AchievementReveal_LegacySavesAreViewed_NewUnlockPersistsUntilRevealed()
        {
            var legacy = UnityEngine.JsonUtility.FromJson<ProgressionSaveData>("{\"unlockedAchievementIds\":[\"old\"]}");
            Assert.IsFalse(legacy.IsAchievementRevealPending("old"));
            Assert.IsTrue(legacy.Unlock("new"));
            Assert.IsTrue(legacy.IsAchievementRevealPending("new"));
            var reloaded = UnityEngine.JsonUtility.FromJson<ProgressionSaveData>(UnityEngine.JsonUtility.ToJson(legacy.Clone()));
            Assert.IsTrue(reloaded.IsAchievementRevealPending("new"));
            Assert.IsTrue(reloaded.MarkAchievementRevealed("new"));
            Assert.IsFalse(reloaded.MarkAchievementRevealed("new"));
            Assert.IsFalse(reloaded.IsAchievementRevealPending("new"));
            Assert.IsTrue(reloaded.IsUnlocked("new"));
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
        public void AchievementCards_RespectVisibilityAndUnlockLore()
        {
            var catalogType = Type.GetType("EachOneCoin.Gameplay.Codex.AchievementCatalog, Assembly-CSharp", true);
            var codexType = Type.GetType("EachOneCoin.Gameplay.Codex.CodexCatalog, Assembly-CSharp", true);
            var uiType = Type.GetType("EachOneCoin.Gameplay.Codex.CodexUI, Assembly-CSharp", true);
            var catalog = UnityEngine.ScriptableObject.CreateInstance(catalogType);
            var codex = UnityEngine.ScriptableObject.CreateInstance(codexType);
            var go = new UnityEngine.GameObject("CodexVisibilityTest");
            go.SetActive(false);
            try
            {
                var rules = new[] {
                    new AchievementRuleSpec("a", "秘密名称", "秘密条件", AchievementMetric.MatchesPlayed, 1) { visibility = AchievementVisibility.Hidden, lore = "秘密世界观" },
                    new AchievementRuleSpec("b", "部分名称", "部分条件", AchievementMetric.MatchesPlayed, 1) { visibility = AchievementVisibility.NameOnly },
                    new AchievementRuleSpec("c", "公开名称", "公开条件", AchievementMetric.MatchesPlayed, 1)
                };
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                catalogType.GetField("achievements", flags).SetValue(catalog, rules);
                codexType.GetField("achievementCatalog", flags).SetValue(codex, catalog);
                var ui = go.AddComponent(uiType);
                uiType.GetField("catalog", flags).SetValue(ui, codex);
                var entries = (System.Collections.IList)uiType.GetField("currentEntries", flags).GetValue(ui);
                var build = uiType.GetMethod("BuildAchievementEntries", flags);
                build.Invoke(ui, new object[] { model, UnityEngine.Color.white });
                string Field(int index, string name) => (string)entries[index].GetType().GetField(name).GetValue(entries[index]);
                Assert.AreEqual(string.Empty, Field(0, "Title"));
                Assert.AreEqual(string.Empty, Field(0, "Description"));
                Assert.AreEqual("部分名称", Field(1, "Title"));
                Assert.AreEqual(string.Empty, Field(1, "Description"));
                Assert.AreEqual("公开条件", Field(2, "Description"));
                model.Data.Unlock("a");
                entries.Clear();
                build.Invoke(ui, new object[] { model, UnityEngine.Color.white });
                Assert.AreEqual("秘密名称", Field(0, "Title"));
                Assert.AreEqual("秘密条件", Field(0, "Description"));
                Assert.AreEqual("秘密世界观", Field(0, "Lore"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(codex);
                UnityEngine.Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void HistoryConfirmation_CancelDoesNotClearProgress()
        {
            ProjectProgression.RecordMatch(system, new MatchOutcomeRecord { Won = true });
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/UI/Boot/SettingsPanel.prefab");
            Assert.IsNotNull(prefab);
            var panel = UnityEngine.Object.Instantiate(prefab);
            var ownerObject = new UnityEngine.GameObject("HistoryConfirmationOwner");
            ownerObject.SetActive(false);
            try
            {
                var bootType = Type.GetType("BootMenu, Assembly-CSharp", true);
                var pageType = Type.GetType("EachOneCoin.Gameplay.Boot.BootMenuPage, Assembly-CSharp", true);
                var viewType = Type.GetType("EachOneCoin.Gameplay.Boot.PlayerHistorySettingsView, Assembly-CSharp", true);
                var owner = ownerObject.AddComponent(bootType);
                var state = bootType.GetField("navState", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(owner);
                state.GetType().GetMethod("SetPageOpen").Invoke(state, new object[] { Enum.Parse(pageType, "Settings"), true });
                var view = panel.GetComponent(viewType);
                Assert.IsNotNull(view);
                viewType.GetMethod("Initialize").Invoke(view, new[] { owner });
                viewType.GetMethod("OpenConfirmation").Invoke(view, null);
                Assert.IsTrue((bool)viewType.GetProperty("IsConfirmOpen").GetValue(view));
                viewType.GetMethod("CancelConfirmation").Invoke(view, null);
                Assert.IsFalse((bool)viewType.GetProperty("IsConfirmOpen").GetValue(view));
                Assert.AreEqual(1, model.GetMetricValue(AchievementMetric.MatchesPlayed));
                Assert.IsTrue(model.IsAchievementUnlocked("first_match"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(panel);
                UnityEngine.Object.DestroyImmediate(ownerObject);
            }
        }

        [Test]
        public void ClearAllProgress_FailurePreservesProgressAndSkipsNameClear()
        {
            ProjectProgression.RecordMatch(system, new MatchOutcomeRecord { Won = true });
            storage.FailClear = true;
            bool nameCleared = false;
            var type = Type.GetType("EachOneCoin.Gameplay.Boot.PlayerHistorySettingsView, Assembly-CSharp", true);
            var method = type.GetMethod("TryClearHistory", BindingFlags.Public | BindingFlags.Static);
            object[] args = { system, (Action)(() => nameCleared = true), null };
            Assert.IsFalse((bool)method.Invoke(null, args));
            Assert.IsFalse(nameCleared);
            Assert.AreEqual(1, model.GetMetricValue(AchievementMetric.MatchesPlayed));
            Assert.IsTrue(model.IsAchievementUnlocked("first_match"));
            Assert.IsNotEmpty((string)args[2]);
            storage.FailClear = false;
        }

        [Test]
        public void ClearAllProgress_SuccessResetsProgressAndClearsName()
        {
            ProjectProgression.RecordMatch(system, new MatchOutcomeRecord { Won = true });
            bool nameCleared = false;
            var type = Type.GetType("EachOneCoin.Gameplay.Boot.PlayerHistorySettingsView, Assembly-CSharp", true);
            object[] args = { system, (Action)(() => nameCleared = true), null };
            Assert.IsTrue((bool)type.GetMethod("TryClearHistory").Invoke(null, args));
            Assert.IsTrue(nameCleared);
            Assert.AreEqual(0, model.GetMetricValue(AchievementMetric.MatchesPlayed));
            Assert.IsFalse(model.IsAchievementUnlocked("first_match"));
            Assert.IsNull(storage.Stored);
            Assert.IsFalse(model.TryTakeNotification(out _));
        }

        [Test]
        public void Unlock_RecordTimeOnce_AndLegacyDataHasNoInventedTime()
        {
            var old = new ProgressionSaveData();
            old.unlockedAchievementIds.Add("legacy");
            Assert.AreEqual(string.Empty, old.GetUnlockTime("legacy"));
            Assert.IsTrue(old.Unlock("new"));
            string timestamp = old.GetUnlockTime("new");
            Assert.IsTrue(DateTime.TryParse(timestamp, out _));
            Assert.IsFalse(old.Unlock("new"));
            Assert.AreEqual(timestamp, old.Clone().GetUnlockTime("new"));
        }

        [Test]
        public void AchievementToast_AnimationRisesLogarithmicallyAndFadesOut()
        {
            var type = Type.GetType("EachOneCoin.Gameplay.Codex.AchievementToastView, Assembly-CSharp", true);
            var evaluate = type.GetMethod("EvaluateAnimation", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(evaluate);
            (float offset, float alpha) Evaluate(float time)
            {
                object[] args = { time, 3f, 0.4f, 0.3f, 32f, 0.85f, 0f, 0f };
                evaluate.Invoke(null, args);
                return ((float)args[6], (float)args[7]);
            }
            var start = Evaluate(0f);
            Assert.That(start.offset, Is.EqualTo(-32f).Within(0.001f));
            Assert.That(start.alpha, Is.Zero.Within(0.001f));
            var middle = Evaluate(0.2f);
            Assert.That(middle.offset, Is.GreaterThan(-16f), "Log easing should travel more than half the distance in the first half.");
            Assert.That(middle.alpha, Is.EqualTo(0.425f).Within(0.001f));
            var hold = Evaluate(1f);
            Assert.That(hold.offset, Is.Zero.Within(0.001f));
            Assert.That(hold.alpha, Is.EqualTo(0.85f).Within(0.001f));
            var fade = Evaluate(2.85f);
            Assert.That(fade.offset, Is.Zero.Within(0.001f));
            Assert.That(fade.alpha, Is.EqualTo(0.425f).Within(0.001f));
            Assert.That(Evaluate(3f).alpha, Is.Zero.Within(0.001f));
        }

        [Test]
        public void UnlockNotifications_AreQueuedInOrderAndCanBeRestored()
        {
            var changes = new ProgressionChangeSet();
            changes.Add(AchievementMetric.MatchesPlayed, 1);
            changes.Add(AchievementMetric.CoinStreakFiveInFiveSeconds, 1);
            system.Apply(changes);
            Assert.IsTrue(model.TryTakeNotification(out var first));
            Assert.AreEqual("first_match", first);
            model.RestoreNotification(first);
            Assert.IsTrue(model.TryTakeNotification(out first));
            Assert.AreEqual("first_match", first);
            Assert.IsTrue(model.TryTakeNotification(out var second));
            Assert.AreEqual("long_coin_chain", second);
            Assert.IsFalse(model.TryTakeNotification(out _));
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
            jsonStorage.Save(sample);
            File.WriteAllText(filePath + ".tmp", "stale progress");
            Assert.IsTrue(jsonStorage.TryClear(out var clearError), clearError);
            Assert.IsFalse(File.Exists(filePath));
            Assert.IsFalse(File.Exists(filePath + ".tmp"));
            Assert.IsFalse(File.Exists(filePath + ".corrupt"));
            Assert.IsTrue(jsonStorage.TryClear(out clearError), clearError);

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
