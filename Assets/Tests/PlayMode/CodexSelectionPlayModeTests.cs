#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using QFramework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace EachOneCoin.Tests
{
    public sealed class CodexSelectionPlayModeTests
    {
        private sealed class MemoryStorage : IProgressionStorage
        {
            public bool TryLoad(out ProgressionSaveData data) { data = new ProgressionSaveData(); return true; }
            public void Save(ProgressionSaveData data) { }
            public void Clear() { }
            public bool TryClear(out string error) { error = string.Empty; return true; }
        }

        [UnityTest]
        public IEnumerator FirstViewAndProgressRefresh_KeepSelectedEntryAndFocus_InAllCategories()
        {
            var model = GameArchitecture.Interface.GetModel<ProgressionModel>();
            var system = GameArchitecture.Interface.GetSystem<ProgressionSystem>();
            var oldData = model.Data.Clone();
            var oldRules = model.Rules.ToArray();
            const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            var storageField = typeof(ProgressionSystem).GetField("storage", hidden);
            var previousStorage = storageField.GetValue(system);
            var queueField = typeof(ProgressionModel).GetField("pendingNotifications", hidden);
            var queue = (Queue<string>)queueField.GetValue(model);
            var oldQueue = queue.ToArray();
            var uiType = Type.GetType("EachOneCoin.Gameplay.Codex.CodexUI, Assembly-CSharp", true);
            var achievementType = Type.GetType("EachOneCoin.Gameplay.Codex.AchievementCatalog, Assembly-CSharp", true);
            var eventType = Type.GetType("UnityEngine.EventSystems.EventSystem, UnityEngine.UI", true);
            var currentProperty = eventType.GetProperty("current", BindingFlags.Public | BindingFlags.Static);
            var selectedProperty = eventType.GetProperty("currentSelectedGameObject");
            var eventSystem = currentProperty.GetValue(null);
            GameObject eventRoot = null;
            if (eventSystem == null)
            {
                eventRoot = new GameObject("CodexSelectionTestEventSystem");
                eventSystem = eventRoot.AddComponent(eventType);
            }
            var previousSelected = selectedProperty.GetValue(eventSystem) as GameObject;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Boot/CodexPanel.prefab");
            var codexCatalog = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/Data/Boot/CodexCatalog.asset");
            var achievementCatalog = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/Data/Boot/AchievementCatalog.asset");
            Assert.IsNotNull(prefab);
            Assert.IsNotNull(codexCatalog);
            Assert.IsNotNull(achievementCatalog);
            var instance = UnityEngine.Object.Instantiate(prefab);
            var ui = instance.GetComponent(uiType);
            try
            {
                var rules = (IReadOnlyList<AchievementRuleSpec>)achievementType.GetProperty("Achievements").GetValue(achievementCatalog);
                system.Configure(new MemoryStorage(), rules);
                var initialize = uiType.GetMethods().Single(m => m.Name == "Initialize" && m.GetParameters().Length == 7);
                initialize.Invoke(ui, new object[] { null, null, codexCatalog, null, null, null, null });
                uiType.GetMethod("Open").Invoke(ui, null);
                var cardsField = uiType.GetField("spawnedCards", hidden);
                var titleField = uiType.GetField("detailTitleText", hidden);
                var selectCategory = uiType.GetMethod("SelectCategory");
                var setSelected = eventType.GetMethod("SetSelectedGameObject", new[] { typeof(GameObject) });
                string Text(object text) => (string)text.GetType().GetProperty("text").GetValue(text);
                string Detail() => Text(titleField.GetValue(ui));
                IList Cards() => (IList)cardsField.GetValue(ui);
                void Click(Component card)
                {
                    var button = card.GetType().GetField("selectButton", hidden).GetValue(card);
                    var onClick = button.GetType().GetProperty("onClick").GetValue(button);
                    onClick.GetType().GetMethod("Invoke", Type.EmptyTypes).Invoke(onClick, null);
                }

                var zoom = (GameObject)uiType.GetField("achievementZoomPanel", hidden).GetValue(ui);
                var zoomImage = uiType.GetField("achievementZoomImage", hidden).GetValue(ui);
                var openZoom = uiType.GetMethod("OpenAchievementZoom", hidden);
                var zoomClose = uiType.GetField("achievementZoomCloseButton", hidden).GetValue(ui);
                void ClickZoomClose()
                {
                    var onClick = zoomClose.GetType().GetProperty("onClick").GetValue(zoomClose);
                    onClick.GetType().GetMethod("Invoke", Type.EmptyTypes).Invoke(onClick, null);
                }
                openZoom.Invoke(ui, null);
                Assert.IsFalse(zoom.activeSelf, "locked achievements cannot be enlarged");

                // A newly unlocked achievement stays pending until its reveal completes.
                model.Data.Unlock(rules[0].id);
                uiType.GetField("achievementRevealSeconds", hidden).SetValue(ui, 0.15f);
                uiType.GetMethod("RebuildCards", hidden).Invoke(ui, null);
                var lore = uiType.GetField("achievementLoreText", hidden).GetValue(ui);
                var image = uiType.GetField("achievementLargeImage", hidden).GetValue(ui);
                Assert.AreEqual(string.Empty, Text(lore));
                Click((Component)Cards()[0]);
                Assert.IsTrue(model.Data.IsAchievementRevealPending(rules[0].id));
                openZoom.Invoke(ui, null);
                Assert.IsFalse(zoom.activeSelf, "reveal in progress cannot be enlarged");
                Assert.AreEqual(string.Empty, Text(lore));
                Assert.Less((float)image.GetType().GetProperty("fillAmount").GetValue(image), 1f);
                selectCategory.Invoke(ui, new object[] { CodexCategory.Cosmetics });
                Assert.IsTrue(model.Data.IsAchievementRevealPending(rules[0].id), "interrupted reveal remains pending");
                selectCategory.Invoke(ui, new object[] { CodexCategory.Achievements });
                Click((Component)Cards()[0]);
                float deadline = Time.realtimeSinceStartup + 3f;
                while (model.Data.IsAchievementRevealPending(rules[0].id) && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.IsFalse(model.Data.IsAchievementRevealPending(rules[0].id), "completed reveal is saved as viewed");
                Assert.AreEqual(rules[0].lore, Text(lore));
                Assert.AreEqual(1f, (float)image.GetType().GetProperty("fillAmount").GetValue(image));
                openZoom.Invoke(ui, null);
                Assert.IsTrue(zoom.activeSelf, "revealed achievement can be enlarged");
                Assert.AreSame(rules[0].image, zoomImage.GetType().GetProperty("sprite").GetValue(zoomImage));
                ClickZoomClose();
                Assert.IsFalse(zoom.activeSelf, "click closes enlarged image");
                openZoom.Invoke(ui, null);
                uiType.GetMethod("Close").Invoke(ui, null);
                Assert.IsFalse(zoom.activeSelf, "back closes enlarged image first");
                Assert.IsTrue((bool)uiType.GetProperty("IsOpen").GetValue(ui));
                openZoom.Invoke(ui, null);
                selectCategory.Invoke(ui, new object[] { CodexCategory.Cosmetics });
                Assert.IsFalse(zoom.activeSelf, "switching category closes enlarged image");

                foreach (CodexCategory category in Enum.GetValues(typeof(CodexCategory)))
                {
                    model.LoadData(new ProgressionSaveData());
                    selectCategory.Invoke(ui, new object[] { category });
                    yield return null;
                    Assert.That(Cards().Count, Is.GreaterThanOrEqualTo(2), category.ToString());
                    var selected = (Component)Cards()[1];
                    string expected = Text(selected.GetType().GetField("titleText", hidden).GetValue(selected));
                    setSelected.Invoke(eventSystem, new object[] { selected.gameObject });
                    Click(selected);
                    Assert.AreEqual(expected, Detail(), category + " first click");
                    Assert.AreSame(((Component)Cards()[1]).gameObject, selectedProperty.GetValue(eventSystem), category + " focus after rebuild");
                    yield return null;
                    Click((Component)Cards()[1]);
                    Assert.AreEqual(expected, Detail(), category + " repeat click");
                    var changes = new ProgressionChangeSet();
                    changes.Add(AchievementMetric.WardrobeChanges, 1);
                    system.Apply(changes);
                    Assert.AreEqual(expected, Detail(), category + " unrelated progress refresh");
                }

                selectCategory.Invoke(ui, new object[] { CodexCategory.Achievements });
                Assert.AreEqual(Text(((Component)Cards()[0]).GetType().GetField("titleText", hidden).GetValue(Cards()[0])), Detail(), "category switch selects first entry");
                uiType.GetField("selectedEntryId", hidden).SetValue(ui, "missing-test-id");
                uiType.GetMethod("RebuildCards", hidden).Invoke(ui, null);
                Assert.AreEqual(Text(((Component)Cards()[0]).GetType().GetField("titleText", hidden).GetValue(Cards()[0])), Detail(), "missing selection falls back to first entry");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
                storageField.SetValue(system, previousStorage);
                model.SetRules(oldRules);
                model.LoadData(oldData);
                queue.Clear();
                foreach (string id in oldQueue) queue.Enqueue(id);
                if (eventRoot != null) UnityEngine.Object.DestroyImmediate(eventRoot);
                else if (eventSystem != null) eventType.GetMethod("SetSelectedGameObject", new[] { typeof(GameObject) }).Invoke(eventSystem, new object[] { previousSelected });
            }
        }
    }
}
#endif
