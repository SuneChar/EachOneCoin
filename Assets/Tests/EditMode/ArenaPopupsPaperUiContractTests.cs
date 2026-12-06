using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Tests.EditMode
{
    public sealed class ArenaPopupsPaperUiContractTests
    {
        private const string ExpectedMenuPath = "EachOneCoin/Setup/Arena/Apply Phase 5 (Arena Popups + Touch Layout)";
        private const string ArenaSettingsPanelPath = "Assets/Prefabs/UI/Arena/SettingsPanel.prefab";
        private const string ArenaPausePanelPath = "Assets/Prefabs/UI/Arena/PausePanel.prefab";
        private const string ArenaResultPanelPath = "Assets/Prefabs/UI/Arena/ResultPanel.prefab";
        private const string SinglePlayerVictoryPrefabPath = "Assets/Prefabs/UI/Arena/SinglePlayerVictoryPanel.prefab";
        private const string TouchLayoutEditorPrefabPath = "Assets/Prefabs/UI/Common/TouchLayoutEditorPanel.prefab";

        private static Type ResolveRuntimeType(string fullName)
        {
            return Type.GetType(fullName + ", Assembly-CSharp", true);
        }

        private static Type ResolveEditorType(string fullName)
        {
            return Type.GetType(fullName + ", Assembly-CSharp-Editor", true);
        }

        [Test]
        public void ArenaPopupsSetupUtility_ExposesExpectedMenuPathAndMethods()
        {
            Type utilityType = ResolveEditorType("EachOneCoin.Editor.ArenaPopupsSetupUtility");
            const BindingFlags constFlags = BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy;

            FieldInfo menuPathField = utilityType.GetField("MenuPath", constFlags);
            Assert.That(menuPathField, Is.Not.Null);
            Assert.That((string)menuPathField.GetValue(null), Is.EqualTo(ExpectedMenuPath));

            Assert.That((string)utilityType.GetField("ArenaSettingsPanelPath", constFlags)?.GetValue(null), Is.EqualTo(ArenaSettingsPanelPath));
            Assert.That((string)utilityType.GetField("ArenaPausePanelPath", constFlags)?.GetValue(null), Is.EqualTo(ArenaPausePanelPath));
            Assert.That((string)utilityType.GetField("ArenaResultPanelPath", constFlags)?.GetValue(null), Is.EqualTo(ArenaResultPanelPath));
            Assert.That((string)utilityType.GetField("SinglePlayerVictoryPrefabPath", constFlags)?.GetValue(null), Is.EqualTo(SinglePlayerVictoryPrefabPath));
            Assert.That((string)utilityType.GetField("TouchLayoutEditorPrefabPath", constFlags)?.GetValue(null), Is.EqualTo(TouchLayoutEditorPrefabPath));

            MethodInfo applyAll = utilityType.GetMethod("ApplyAllPhase5", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
            Assert.That(applyAll, Is.Not.Null, "缺少 ApplyAllPhase5()");
            MenuItem menuAttr = Attribute.GetCustomAttribute(applyAll, typeof(MenuItem)) as MenuItem;
            Assert.That(menuAttr, Is.Not.Null, "ApplyAllPhase5 必须挂载 [MenuItem]");
            Assert.That(menuAttr.menuItem, Is.EqualTo(ExpectedMenuPath));

            string[] requiredMethods =
            {
                "ApplyArenaSettingsPanel",
                "ApplyArenaPausePanel",
                "ApplyArenaResultPanel",
                "ApplyTouchLayoutEditorPanel",
                "ApplySinglePlayerVictoryPanelPrefabAndScene"
            };
            for (int i = 0; i < requiredMethods.Length; i++)
            {
                MethodInfo m = utilityType.GetMethod(requiredMethods[i], BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
                Assert.That(m, Is.Not.Null, "ArenaPopupsSetupUtility 缺少公开无参静态方法 " + requiredMethods[i]);
            }
        }

        [Test]
        public void ArenaPopupsAndTouchPrefabs_HaveZeroMissingScriptsNoLegacyUiAndValidViewRefs()
        {
            Type modalRefsType = ResolveRuntimeType("EachOneCoin.Gameplay.UI.LetterpressModalViewRefs");
            Type pauseRefsType = ResolveRuntimeType("EachOneCoin.Gameplay.UI.ArenaPausePaperViewRefs");
            Type resultRefsType = ResolveRuntimeType("EachOneCoin.Gameplay.UI.ArenaResultPaperViewRefs");
            Type victoryRefsType = ResolveRuntimeType("EachOneCoin.Gameplay.UI.ArenaVictoryBarPaperViewRefs");
            Type touchRefsType = ResolveRuntimeType("EachOneCoin.Gameplay.UI.TouchLayoutToolbarPaperViewRefs");

            // 1. Arena/SettingsPanel.prefab
            GameObject settingsPrefab = LoadAndAssertPrefabBaseline(ArenaSettingsPanelPath);
            Component settingsModalRefs = settingsPrefab.GetComponent(modalRefsType);
            if (settingsModalRefs != null)
            {
                AssertAllSerializedRefsNotNull(settingsModalRefs, new[]
                {
                    "scrimImage", "stageBox", "stageFitter", "cardRoot",
                    "cardShadowImage", "cardBackgroundImage", "cardOutlineImage",
                    "topAccentStrip", "bottomRightCornerFold", "titleText"
                }, "Arena/SettingsPanel.LetterpressModalViewRefs");
            }

            // 2. Arena/PausePanel.prefab
            GameObject pausePrefab = LoadAndAssertPrefabBaseline(ArenaPausePanelPath);
            Component pauseRefs = pausePrefab.GetComponent(pauseRefsType);
            if (pauseRefs != null)
            {
                AssertAllSerializedRefsNotNull(pauseRefs, new[]
                {
                    "modalRefs", "titleText", "resumeButton", "restartButton",
                    "settingsButton", "mainMenuButton", "mainMenuButtonLabel", "noSaveWarningText"
                }, "Arena/PausePanel.ArenaPausePaperViewRefs");
            }

            // 3. Arena/ResultPanel.prefab
            GameObject resultPrefab = LoadAndAssertPrefabBaseline(ArenaResultPanelPath);
            Component resultRefs = resultPrefab.GetComponent(resultRefsType);
            if (resultRefs != null)
            {
                AssertAllSerializedRefsNotNull(resultRefs, new[]
                {
                    "modalRefs", "resultTitleText", "resultSummaryText",
                    "restartButton", "mainMenuButton", "mainMenuButtonLabel", "lanRankingContainer"
                }, "Arena/ResultPanel.ArenaResultPaperViewRefs");

                var resultSo = new SerializedObject(resultRefs);
                SerializedProperty rowsProp = resultSo.FindProperty("lanRankingRows");
                Assert.That(rowsProp, Is.Not.Null, "lanRankingRows");
                Assert.That(rowsProp.arraySize, Is.EqualTo(4), "lanRankingRows 必须为 4 行");
                for (int i = 0; i < 4; i++)
                {
                    Component rowView = rowsProp.GetArrayElementAtIndex(i).objectReferenceValue as Component;
                    Assert.That(rowView, Is.Not.Null, "lanRankingRows[" + i + "]");
                    AssertAllSerializedRefsNotNull(rowView, new[]
                    {
                        "accentBar", "rankText", "nameText", "coinsText", "statusText"
                    }, "Arena/ResultPanel.lanRankingRows[" + i + "]");
                }
            }

            // 4. Common/TouchLayoutEditorPanel.prefab
            GameObject touchPrefab = LoadAndAssertPrefabBaseline(TouchLayoutEditorPrefabPath);
            Component touchRefs = touchPrefab.GetComponent(touchRefsType);
            if (touchRefs != null)
            {
                AssertAllSerializedRefsNotNull(touchRefs, new[]
                {
                    "toolbarCard", "selectedLabel", "statusLabel"
                }, "TouchLayoutEditorPanel.TouchLayoutToolbarPaperViewRefs");

                var touchSo = new SerializedObject(touchRefs);
                string[] arrays = { "selectorBackgrounds", "selectorAccentBars", "selectorLabels", "handleBorders" };
                for (int a = 0; a < arrays.Length; a++)
                {
                    SerializedProperty arr = touchSo.FindProperty(arrays[a]);
                    Assert.That(arr, Is.Not.Null, arrays[a]);
                    Assert.That(arr.arraySize, Is.EqualTo(5), arrays[a] + " 长度必须为 5");
                    for (int i = 0; i < 5; i++)
                    {
                        Assert.That(arr.GetArrayElementAtIndex(i).objectReferenceValue, Is.Not.Null, arrays[a] + "[" + i + "]");
                    }
                }
            }

            // 5. Arena/SinglePlayerVictoryPanel.prefab（装配后存在时强断言）
            if (File.Exists(SinglePlayerVictoryPrefabPath))
            {
                GameObject victoryPrefab = LoadAndAssertPrefabBaseline(SinglePlayerVictoryPrefabPath);
                Assert.That(victoryPrefab.GetComponent<Image>(), Is.Null, "SinglePlayerVictoryPanel 根不得挂载暗色遮罩 Image");
                Component victoryRefs = victoryPrefab.GetComponent(victoryRefsType);
                Assert.That(victoryRefs, Is.Not.Null, "SinglePlayerVictoryPanel 必须挂载 ArenaVictoryBarPaperViewRefs");
                AssertAllSerializedRefsNotNull(victoryRefs, new[]
                {
                    "stageBox", "stageFitter", "cardRoot", "topAccentStrip",
                    "titleText", "spectateButton", "exitButton", "exitButtonLabel"
                }, "Arena/SinglePlayerVictoryPanel.ArenaVictoryBarPaperViewRefs");
            }
        }

        [Test]
        public void TouchLayoutEditorPanel_PreservesOneToOneCoordinatesWithoutStageFitterOnHandles()
        {
            Type fitterType = ResolveRuntimeType("EachOneCoin.Gameplay.Boot.BootProportionalStageFitter");
            GameObject touchPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TouchLayoutEditorPrefabPath);
            Assert.That(touchPrefab, Is.Not.Null, TouchLayoutEditorPrefabPath);

            Assert.That(touchPrefab.GetComponent(fitterType), Is.Null,
                "TouchLayoutEditorPanel 根节点绝不允许挂载 BootProportionalStageFitter（破坏 1:1 屏幕坐标）");

            Transform hudPreview = touchPrefab.transform.Find("HUDPreview");
            Assert.That(hudPreview, Is.Not.Null, "HUDPreview 必须保持为 TouchLayoutEditorPanel 的直接子节点");
            Assert.That(hudPreview.parent, Is.EqualTo(touchPrefab.transform));

            Transform toolbarStageBox = touchPrefab.transform.Find("ToolbarStageBox");
            if (toolbarStageBox != null)
            {
                Assert.That(toolbarStageBox.GetComponent<Image>(), Is.Null,
                    "ToolbarStageBox 自身不得挂载 Image，以免拦截下方 Handle 拖拽射线");
            }

            for (int i = 0; i < 5; i++)
            {
                Transform handle = touchPrefab.transform.Find("Handle" + i);
                Assert.That(handle, Is.Not.Null, "Handle" + i + " 必须保持为 TouchLayoutEditorPanel 的直接子节点");
                Assert.That(handle.parent, Is.EqualTo(touchPrefab.transform));
                Assert.That(handle.GetComponent(fitterType), Is.Null,
                    "Handle" + i + " 绝不允许挂载 BootProportionalStageFitter");
                if (toolbarStageBox != null)
                {
                    Assert.That(toolbarStageBox.GetSiblingIndex(), Is.LessThan(handle.GetSiblingIndex()),
                        "ToolbarStageBox 必须位于 Handle" + i + " 之前，避免遮挡选中状态下的暂停/触控手柄");
                }
            }
        }

        [Test]
        public void ArenaGameUI_LegacyReflectionFlags_RemainSynchronizedWithModalNavigationState()
        {
            Type arenaUiType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaGameUI");
            const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

            FieldInfo pausePanelField = arenaUiType.GetField("pausePanel", privateInstance);
            FieldInfo settingsPanelField = arenaUiType.GetField("settingsPanel", privateInstance);
            FieldInfo resultPanelField = arenaUiType.GetField("resultPanel", privateInstance);
            FieldInfo victoryPanelField = arenaUiType.GetField("singlePlayerVictoryPanel", privateInstance);

            FieldInfo settingsOpenField = arenaUiType.GetField("settingsOpen", privateInstance);
            FieldInfo networkMenuOpenField = arenaUiType.GetField("networkMenuOpen", privateInstance);
            FieldInfo resultShownField = arenaUiType.GetField("resultShown", privateInstance);
            FieldInfo victoryShownField = arenaUiType.GetField("singlePlayerVictoryShown", privateInstance);

            MethodInfo currentNavPanelMethod = arenaUiType.GetMethod("CurrentNavigationPanel", privateInstance, null, Type.EmptyTypes, null);
            MethodInfo minimapBlockedMethod = arenaUiType.GetMethod("IsMinimapToggleBlocked", privateInstance, null, Type.EmptyTypes, null);

            Assert.That(pausePanelField, Is.Not.Null);
            Assert.That(settingsPanelField, Is.Not.Null);
            Assert.That(resultPanelField, Is.Not.Null);
            Assert.That(victoryPanelField, Is.Not.Null);
            Assert.That(settingsOpenField, Is.Not.Null);
            Assert.That(networkMenuOpenField, Is.Not.Null);
            Assert.That(resultShownField, Is.Not.Null);
            Assert.That(victoryShownField, Is.Not.Null);
            Assert.That(currentNavPanelMethod, Is.Not.Null);
            Assert.That(minimapBlockedMethod, Is.Not.Null);

            GameObject host = new GameObject("TestArenaGameUIHost");
            GameObject pauseGo = new GameObject("PausePanel");
            GameObject settingsGo = new GameObject("SettingsPanel");
            GameObject resultGo = new GameObject("ResultPanel");
            GameObject victoryGo = new GameObject("SinglePlayerVictoryPanel");

            try
            {
                pauseGo.transform.SetParent(host.transform, false);
                settingsGo.transform.SetParent(host.transform, false);
                resultGo.transform.SetParent(host.transform, false);
                victoryGo.transform.SetParent(host.transform, false);

                Component arenaUi = host.AddComponent(arenaUiType);
                pausePanelField.SetValue(arenaUi, pauseGo);
                settingsPanelField.SetValue(arenaUi, settingsGo);
                resultPanelField.SetValue(arenaUi, resultGo);
                victoryPanelField.SetValue(arenaUi, victoryGo);

                // 初始状态：无活跃导航面板，不阻塞小地图切换
                Assert.That(currentNavPanelMethod.Invoke(arenaUi, null), Is.Null);
                Assert.That((bool)minimapBlockedMethod.Invoke(arenaUi, null), Is.False);

                // 仅 singlePlayerVictoryShown = true
                victoryShownField.SetValue(arenaUi, true);
                Assert.That(currentNavPanelMethod.Invoke(arenaUi, null), Is.EqualTo(victoryGo));
                Assert.That((bool)minimapBlockedMethod.Invoke(arenaUi, null), Is.False);

                // 反射设置 networkMenuOpen = true -> 导航面板为 pausePanel，阻塞小地图切换
                networkMenuOpenField.SetValue(arenaUi, true);
                Assert.That(currentNavPanelMethod.Invoke(arenaUi, null), Is.EqualTo(pauseGo));
                Assert.That((bool)minimapBlockedMethod.Invoke(arenaUi, null), Is.True);

                // 反射设置 resultShown = true -> 导航面板优先为 resultPanel，阻塞小地图切换
                resultShownField.SetValue(arenaUi, true);
                Assert.That(currentNavPanelMethod.Invoke(arenaUi, null), Is.EqualTo(resultGo));
                Assert.That((bool)minimapBlockedMethod.Invoke(arenaUi, null), Is.True);

                // 反射设置 settingsOpen = true -> 导航面板优先为 settingsPanel，阻塞小地图切换
                settingsOpenField.SetValue(arenaUi, true);
                Assert.That(currentNavPanelMethod.Invoke(arenaUi, null), Is.EqualTo(settingsGo));
                Assert.That((bool)minimapBlockedMethod.Invoke(arenaUi, null), Is.True);

                // 清空全部标记 -> 恢复无阻塞
                settingsOpenField.SetValue(arenaUi, false);
                resultShownField.SetValue(arenaUi, false);
                networkMenuOpenField.SetValue(arenaUi, false);
                victoryShownField.SetValue(arenaUi, false);
                Assert.That(currentNavPanelMethod.Invoke(arenaUi, null), Is.Null);
                Assert.That((bool)minimapBlockedMethod.Invoke(arenaUi, null), Is.False);
            }
            finally
            {
                if (host != null) UnityEngine.Object.DestroyImmediate(host);
            }
        }

        private static GameObject LoadAndAssertPrefabBaseline(string prefabPath)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.That(prefab, Is.Not.Null, "缺少预制体: " + prefabPath);
            Assert.That(prefab.activeSelf, Is.False, "预制体根必须保持 inactive: " + prefabPath);

            int missingCount = CountMissingScriptsRecursive(prefab);
            Assert.That(missingCount, Is.EqualTo(0), "预制体存在 Missing Script: " + prefabPath);

            Assert.That(prefab.GetComponentsInChildren<Text>(true).Length, Is.EqualTo(0),
                "预制体不得包含旧版 UnityEngine.UI.Text: " + prefabPath);
            Assert.That(prefab.GetComponentsInChildren<InputField>(true).Length, Is.EqualTo(0),
                "预制体不得包含旧版 UnityEngine.UI.InputField: " + prefabPath);

            return prefab;
        }

        private static int CountMissingScriptsRecursive(GameObject root)
        {
            int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root);
            Transform tr = root.transform;
            for (int i = 0; i < tr.childCount; i++)
            {
                count += CountMissingScriptsRecursive(tr.GetChild(i).gameObject);
            }
            return count;
        }

        private static void AssertAllSerializedRefsNotNull(Component target, string[] propertyNames, string context)
        {
            var so = new SerializedObject(target);
            for (int i = 0; i < propertyNames.Length; i++)
            {
                SerializedProperty prop = so.FindProperty(propertyNames[i]);
                Assert.That(prop, Is.Not.Null, context + " 缺少序列化字段 " + propertyNames[i]);
                Assert.That(prop.objectReferenceValue, Is.Not.Null, context + "." + propertyNames[i] + " 不能为空");
            }
        }
    }
}
