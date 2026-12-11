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

        [UnityTest]
        public IEnumerator MapsCategory_HidesCardIconsAndRendersAdaptiveBlueprintPreview()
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
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Boot/CodexPanel.prefab");
            var codexCatalog = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/Data/Boot/CodexCatalog.asset");
            Assert.IsNotNull(prefab);
            Assert.IsNotNull(codexCatalog);

            var instance = UnityEngine.Object.Instantiate(prefab);
            var ui = instance.GetComponent(uiType);
            try
            {
                system.Configure(new MemoryStorage(), oldRules);
                var initialize = uiType.GetMethods().Single(m => m.Name == "Initialize" && m.GetParameters().Length == 7);
                initialize.Invoke(ui, new object[] { null, null, codexCatalog, null, null, null, null });
                uiType.GetMethod("Open").Invoke(ui, null);

                var selectCategory = uiType.GetMethod("SelectCategory");
                var cardsField = uiType.GetField("spawnedCards", hidden);
                var detailImageField = uiType.GetField("detailImage", hidden);
                var sheetRootField = uiType.GetField("mapBlueprintSheetRoot", hidden);
                var blueprintViewField = uiType.GetField("mapBlueprintView", hidden);
                var mapLoreField = uiType.GetField("mapLoreText", hidden);
                var mapStatsField = uiType.GetField("mapStatsText", hidden);

                IList Cards() => (IList)cardsField.GetValue(ui);
                void Click(Component card)
                {
                    var button = card.GetType().GetField("selectButton", hidden).GetValue(card);
                    var onClick = button.GetType().GetProperty("onClick").GetValue(button);
                    onClick.GetType().GetMethod("Invoke", Type.EmptyTypes).Invoke(onClick, null);
                }

                // 1. Maps tab: left cards hide exclamation icon & shift text left; right shows adaptive blueprint preview
                selectCategory.Invoke(ui, new object[] { CodexCategory.Maps });
                yield return null;

                Assert.That(Cards().Count, Is.GreaterThanOrEqualTo(2), "maps tab should spawn multiple map cards");
                var firstCard = (Component)Cards()[0];
                var iconBehaviour = (Behaviour)firstCard.GetType().GetField("iconImage", hidden).GetValue(firstCard);
                var titleComp = (Component)firstCard.GetType().GetField("titleText", hidden).GetValue(firstCard);
                Assert.IsFalse(iconBehaviour.enabled, "map card iconImage should be disabled");
                Assert.IsFalse(iconBehaviour.gameObject.activeSelf, "map card icon object should be inactive");
                Assert.Less(titleComp.GetComponent<RectTransform>().anchoredPosition.x, 30f, "map card title should shift left when iconless");

                var detailImg = (Behaviour)detailImageField.GetValue(ui);
                Assert.IsFalse(detailImg.enabled, "maps detail top-right placeholder image should be hidden");

                var sheetRoot = (GameObject)sheetRootField.GetValue(ui);
                var blueprintView = blueprintViewField.GetValue(ui);
                Assert.IsNotNull(sheetRoot, "CodexPanel must wire mapBlueprintSheetRoot");
                Assert.IsNotNull(blueprintView, "CodexPanel must wire mapBlueprintView");
                Assert.IsTrue(sheetRoot.activeSelf, "mapBlueprintSheetRoot must be active on Maps tab");
                Assert.IsTrue(((Component)mapLoreField.GetValue(ui)).gameObject.activeSelf);
                Assert.IsTrue(((Component)mapStatsField.GetValue(ui)).gameObject.activeSelf);

                var lastLayoutProp = blueprintView.GetType().GetProperty("LastLayout");
                object layout0 = lastLayoutProp.GetValue(blueprintView);
                int w0 = (int)layout0.GetType().GetField("Width").GetValue(layout0);
                int h0 = (int)layout0.GetType().GetField("Height").GetValue(layout0);
                Vector2 board0 = (Vector2)layout0.GetType().GetField("BoardSize").GetValue(layout0);
                Vector2 sheet0 = sheetRoot.GetComponent<RectTransform>().sizeDelta;
                Assert.That(w0, Is.GreaterThan(0));
                Assert.That(h0, Is.GreaterThan(0));
                Assert.That(sheet0.y, Is.LessThanOrEqualTo(372f));

                // Click a smaller map (e.g. 15x15 or 13x13) and verify the sheet dynamically shrinks like SinglePlayer
                int smallerIdx = -1;
                int cardCount = Cards().Count;
                for (int i = 1; i < cardCount; i++)
                {
                    Click((Component)Cards()[i]);
                    object layoutI = lastLayoutProp.GetValue(blueprintView);
                    int wi = (int)layoutI.GetType().GetField("Width").GetValue(layoutI);
                    int hi = (int)layoutI.GetType().GetField("Height").GetValue(layoutI);
                    if (wi < w0 || hi < h0)
                    {
                        smallerIdx = i;
                        Vector2 boardI = (Vector2)layoutI.GetType().GetField("BoardSize").GetValue(layoutI);
                        Vector2 sheetI = sheetRoot.GetComponent<RectTransform>().sizeDelta;
                        Assert.Less(boardI.y, board0.y, "smaller map should produce a smaller blueprint board");
                        Assert.Less(sheetI.y, sheet0.y, "smaller map should shrink blueprint sheet height");
                        break;
                    }
                }
                Assert.That(smallerIdx, Is.GreaterThan(0), "expected at least one smaller map in catalog to verify adaptive sizing");

                // 2. Switching to Achievements hides map blueprint & restores icon-bearing card layout
                selectCategory.Invoke(ui, new object[] { CodexCategory.Achievements });
                yield return null;
                Assert.IsFalse(sheetRoot.activeSelf, "mapBlueprintSheetRoot should hide outside Maps tab");
                Assert.IsFalse(((Component)mapLoreField.GetValue(ui)).gameObject.activeSelf);
                Assert.IsFalse(((Component)mapStatsField.GetValue(ui)).gameObject.activeSelf);

                var achCard = (Component)Cards()[0];
                var achIcon = (Behaviour)achCard.GetType().GetField("iconImage", hidden).GetValue(achCard);
                var achTitle = (Component)achCard.GetType().GetField("titleText", hidden).GetValue(achCard);
                Assert.IsTrue(achIcon.enabled, "achievement card icon should remain enabled");
                Assert.GreaterOrEqual(achTitle.GetComponent<RectTransform>().anchoredPosition.x, 70f, "achievement card title should keep icon offset");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
                storageField.SetValue(system, previousStorage);
                model.SetRules(oldRules);
                model.LoadData(oldData);
                queue.Clear();
                foreach (string id in oldQueue) queue.Enqueue(id);
            }
        }
    }
}
#endif
