using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EachOneCoin.Tests
{
    public class SinglePlayerAndDifficultyMenuTests
    {
        private const string SetupMenuHint = "请先在 Unity 执行菜单 EachOneCoin/Setup/Apply SinglePlayer & AI Difficulty Menu";
        private const string BootScenePath = "Assets/Scenes/BootScene.unity";
        private const string MapCatalogPath = "Assets/Data/Maps/ArenaMapCatalog.asset";

        private readonly List<GameObject> createdObjects = new List<GameObject>();
        private bool hasSavedSelectionState;
        private object previousDifficultySelection;
        private object previousMapSelection;

        [SetUp]
        public void SetUp()
        {
            Type diffSelectionType = Type.GetType("EachOneCoin.Gameplay.NpcDifficultySelection, Assembly-CSharp", true);
            Type mapSelectionType = Type.GetType("EachOneCoin.Gameplay.ArenaMapSelection, Assembly-CSharp", true);
            previousDifficultySelection = diffSelectionType.GetProperty("Selected", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            previousMapSelection = mapSelectionType.GetProperty("Selected", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            hasSavedSelectionState = true;
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();

            if (hasSavedSelectionState)
            {
                Type diffSelectionType = Type.GetType("EachOneCoin.Gameplay.NpcDifficultySelection, Assembly-CSharp", true);
                Type mapSelectionType = Type.GetType("EachOneCoin.Gameplay.ArenaMapSelection, Assembly-CSharp", true);
                diffSelectionType.GetProperty("Selected", BindingFlags.Public | BindingFlags.Static).SetValue(null, previousDifficultySelection);
                mapSelectionType.GetProperty("Selected", BindingFlags.Public | BindingFlags.Static).SetValue(null, previousMapSelection);
                hasSavedSelectionState = false;
            }
        }

        [Test]
        public void NpcController_CycleAndSanitizeDifficulty_BehavesConsistently()
        {
            Type npcType = Type.GetType("EachOneCoin.Gameplay.NpcController, Assembly-CSharp", true);
            Type difficultyType = Type.GetType("EachOneCoin.Gameplay.NpcController+Difficulty, Assembly-CSharp", true);

            object normal = Enum.Parse(difficultyType, "Normal");
            object easy = Enum.Parse(difficultyType, "Easy");
            object hard = Enum.Parse(difficultyType, "Hard");

            Assert.That(Convert.ToInt32(normal), Is.EqualTo(0));
            Assert.That(Convert.ToInt32(easy), Is.EqualTo(1));
            Assert.That(Convert.ToInt32(hard), Is.EqualTo(2));

            MethodInfo cycle = npcType.GetMethod("CycleDifficulty", BindingFlags.Public | BindingFlags.Static);
            MethodInfo sanitize = npcType.GetMethod("SanitizeDifficulty", BindingFlags.Public | BindingFlags.Static);
            MethodInfo nameOf = npcType.GetMethod("DifficultyName", BindingFlags.Public | BindingFlags.Static);

            // CycleDifficulty: Easy <-> Normal <-> Hard
            Assert.That(cycle.Invoke(null, new[] { easy, (object)1 }), Is.EqualTo(normal));
            Assert.That(cycle.Invoke(null, new[] { normal, (object)1 }), Is.EqualTo(hard));
            Assert.That(cycle.Invoke(null, new[] { hard, (object)1 }), Is.EqualTo(easy));

            Assert.That(cycle.Invoke(null, new[] { easy, (object)-1 }), Is.EqualTo(hard));
            Assert.That(cycle.Invoke(null, new[] { normal, (object)-1 }), Is.EqualTo(easy));
            Assert.That(cycle.Invoke(null, new[] { hard, (object)-1 }), Is.EqualTo(normal));

            // SanitizeDifficulty: valid bytes map to enum, invalid bytes fall back to Normal
            Assert.That(sanitize.Invoke(null, new object[] { (byte)0 }), Is.EqualTo(normal));
            Assert.That(sanitize.Invoke(null, new object[] { (byte)1 }), Is.EqualTo(easy));
            Assert.That(sanitize.Invoke(null, new object[] { (byte)2 }), Is.EqualTo(hard));
            Assert.That(sanitize.Invoke(null, new object[] { (byte)3 }), Is.EqualTo(normal));
            Assert.That(sanitize.Invoke(null, new object[] { (byte)99 }), Is.EqualTo(normal));
            Assert.That(sanitize.Invoke(null, new object[] { byte.MaxValue }), Is.EqualTo(normal));

            // DifficultyName: display names
            Assert.That(nameOf.Invoke(null, new[] { easy }), Is.EqualTo("简单"));
            Assert.That(nameOf.Invoke(null, new[] { normal }), Is.EqualTo("普通"));
            Assert.That(nameOf.Invoke(null, new[] { hard }), Is.EqualTo("困难"));
            Assert.That(nameOf.Invoke(null, new[] { Enum.ToObject(difficultyType, 99) }), Is.EqualTo("普通"));

            // SetDifficulty & CurrentDifficulty
            var go = Track(new GameObject("NpcControllerTemp"));
            Component npc = go.AddComponent(npcType);
            MethodInfo setDifficulty = npcType.GetMethod("SetDifficulty", BindingFlags.Public | BindingFlags.Instance);
            PropertyInfo currentDifficulty = npcType.GetProperty("CurrentDifficulty", BindingFlags.Public | BindingFlags.Instance);

            setDifficulty.Invoke(npc, new[] { hard });
            Assert.That(currentDifficulty.GetValue(npc), Is.EqualTo(hard));
            setDifficulty.Invoke(npc, new[] { Enum.ToObject(difficultyType, 99) });
            Assert.That(currentDifficulty.GetValue(npc), Is.EqualTo(normal));
        }

        [Test]
        public void RoomState_NpcDifficulty_ClampsInvalidValues()
        {
            Type roomType = Type.GetType("EachOneCoin.Networking.RoomState, Assembly-CSharp", true);
            object room = Activator.CreateInstance(roomType);
            PropertyInfo npcDiffProp = roomType.GetProperty("NpcDifficulty", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo setNpcDiff = roomType.GetMethod("SetNpcDifficulty", BindingFlags.Public | BindingFlags.Instance);

            Assert.That(npcDiffProp.GetValue(room), Is.EqualTo((byte)0));

            setNpcDiff.Invoke(room, new object[] { (byte)1 });
            Assert.That(npcDiffProp.GetValue(room), Is.EqualTo((byte)1));

            setNpcDiff.Invoke(room, new object[] { (byte)2 });
            Assert.That(npcDiffProp.GetValue(room), Is.EqualTo((byte)2));

            setNpcDiff.Invoke(room, new object[] { (byte)99 });
            Assert.That(npcDiffProp.GetValue(room), Is.EqualTo((byte)0));

            setNpcDiff.Invoke(room, new object[] { (byte)0 });
            Assert.That(npcDiffProp.GetValue(room), Is.EqualTo((byte)0));
        }

        [Test]
        public void SinglePlayerMenuUI_OpenCycleAndLaunch_SelectsMapAndDifficulty()
        {
            Type bootMenuType = Type.GetType("BootMenu, Assembly-CSharp", true);
            Type spMenuType = Type.GetType("SinglePlayerMenuUI, Assembly-CSharp", true);
            Type catalogType = Type.GetType("EachOneCoin.Gameplay.ArenaMapCatalog, Assembly-CSharp", true);
            Type difficultyType = Type.GetType("EachOneCoin.Gameplay.NpcController+Difficulty, Assembly-CSharp", true);
            Type diffSelectionType = Type.GetType("EachOneCoin.Gameplay.NpcDifficultySelection, Assembly-CSharp", true);
            Type mapSelectionType = Type.GetType("EachOneCoin.Gameplay.ArenaMapSelection, Assembly-CSharp", true);

            // Reset static selections before test
            diffSelectionType.GetProperty("Selected", BindingFlags.Public | BindingFlags.Static).SetValue(null, null);
            mapSelectionType.GetProperty("Selected", BindingFlags.Public | BindingFlags.Static).SetValue(null, null);

            // Build minimal GameObject hierarchy
            GameObject canvasGo = Track(new GameObject("TempBootCanvas"));
            GameObject startPanel = Track(new GameObject("StartPanel"));
            startPanel.transform.SetParent(canvasGo.transform, false);
            GameObject spPanel = Track(new GameObject("SinglePlayerPanel"));
            spPanel.transform.SetParent(canvasGo.transform, false);

            Component mapNameText = CreateTmpLabel(spPanel.transform, "MapName");
            Component difficultyText = CreateTmpLabel(spPanel.transform, "DifficultyName");
            Component statusText = CreateTmpLabel(spPanel.transform, "StatusText");
            Button prevMapBtn = CreateButton(spPanel.transform, "PreviousMapButton");
            Button nextMapBtn = CreateButton(spPanel.transform, "NextMapButton");
            Button prevDiffBtn = CreateButton(spPanel.transform, "PreviousDifficultyButton");
            Button nextDiffBtn = CreateButton(spPanel.transform, "NextDifficultyButton");
            Button startMatchBtn = CreateButton(spPanel.transform, "StartMatchButton");
            Button backBtn = CreateButton(spPanel.transform, "BackButton");
            Button bootStartBtn = CreateButton(startPanel.transform, "StartButton");

            Component bootMenu = canvasGo.AddComponent(bootMenuType);
            Component spMenu = canvasGo.AddComponent(spMenuType);

            UnityEngine.Object catalog = AssetDatabase.LoadAssetAtPath(MapCatalogPath, catalogType);
            Array catalogMaps = catalog != null
                ? catalogType.GetProperty("Maps", BindingFlags.Public | BindingFlags.Instance)?.GetValue(catalog) as Array
                : null;

            var spSo = new SerializedObject(spMenu);
            spSo.FindProperty("panel").objectReferenceValue = spPanel;
            spSo.FindProperty("mapNameText").objectReferenceValue = mapNameText;
            spSo.FindProperty("difficultyText").objectReferenceValue = difficultyText;
            spSo.FindProperty("statusText").objectReferenceValue = statusText;
            spSo.FindProperty("previousMapButton").objectReferenceValue = prevMapBtn;
            spSo.FindProperty("nextMapButton").objectReferenceValue = nextMapBtn;
            spSo.FindProperty("previousDifficultyButton").objectReferenceValue = prevDiffBtn;
            spSo.FindProperty("nextDifficultyButton").objectReferenceValue = nextDiffBtn;
            spSo.FindProperty("startMatchButton").objectReferenceValue = startMatchBtn;
            spSo.FindProperty("backButton").objectReferenceValue = backBtn;
            spSo.ApplyModifiedPropertiesWithoutUndo();

            var bootSo = new SerializedObject(bootMenu);
            bootSo.FindProperty("startPanel").objectReferenceValue = startPanel;
            bootSo.FindProperty("singlePlayerMenu").objectReferenceValue = spMenu;
            bootSo.FindProperty("startButton").objectReferenceValue = bootStartBtn;
            bootSo.FindProperty("mapCatalog").objectReferenceValue = catalog;
            bootSo.ApplyModifiedPropertiesWithoutUndo();

            spMenuType.GetMethod("Initialize", BindingFlags.Public | BindingFlags.Instance)
                .Invoke(spMenu, new object[] { bootMenu, catalog });

            Assert.That(spPanel.activeSelf, Is.False);

            // Open() shows SinglePlayerPanel and hides StartPanel
            spMenuType.GetMethod("Open", BindingFlags.Public | BindingFlags.Instance).Invoke(spMenu, null);
            Assert.That(spPanel.activeSelf, Is.True);
            Assert.That(startPanel.activeSelf, Is.False);
            Assert.That(GetTmpText(difficultyText), Is.EqualTo("普通"));

            // Cycle difficulties: Normal -> Hard -> Easy -> Normal -> Easy
            MethodInfo nextDiff = spMenuType.GetMethod("NextDifficulty", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo prevDiff = spMenuType.GetMethod("PreviousDifficulty", BindingFlags.Public | BindingFlags.Instance);
            nextDiff.Invoke(spMenu, null);
            Assert.That(GetTmpText(difficultyText), Is.EqualTo("困难"));
            nextDiff.Invoke(spMenu, null);
            Assert.That(GetTmpText(difficultyText), Is.EqualTo("简单"));
            prevDiff.Invoke(spMenu, null);
            Assert.That(GetTmpText(difficultyText), Is.EqualTo("困难"));
            prevDiff.Invoke(spMenu, null);
            Assert.That(GetTmpText(difficultyText), Is.EqualTo("普通"));
            prevDiff.Invoke(spMenu, null);
            Assert.That(GetTmpText(difficultyText), Is.EqualTo("简单"));

            // Cycle maps if catalog has multiple maps
            object expectedMap = catalogMaps != null && catalogMaps.Length > 0 ? catalogMaps.GetValue(0) : null;
            PropertyInfo selectedMapProperty = spMenuType.GetProperty("SelectedMap", BindingFlags.Public | BindingFlags.Instance);
            Assert.That(selectedMapProperty.GetValue(spMenu), Is.EqualTo(expectedMap));
            if (catalogMaps != null && catalogMaps.Length > 1)
            {
                string firstName = GetTmpText(mapNameText);
                spMenuType.GetMethod("NextMap", BindingFlags.Public | BindingFlags.Instance).Invoke(spMenu, null);
                expectedMap = catalogMaps.GetValue(1);
                Assert.That(GetTmpText(mapNameText), Is.Not.EqualTo(firstName));
                Assert.That(selectedMapProperty.GetValue(spMenu), Is.EqualTo(expectedMap));
            }

            // In EditMode the transition is not started; selection must still be saved.
            MethodInfo startMatch = spMenuType.GetMethod("StartMatch", BindingFlags.Public | BindingFlags.Instance);
            startMatch.Invoke(spMenu, null);

            object selectedDifficulty = diffSelectionType.GetProperty("Selected", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            object selectedMap = mapSelectionType.GetProperty("Selected", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            Assert.That(selectedDifficulty, Is.EqualTo(Enum.Parse(difficultyType, "Easy")));
            Assert.That(selectedMap, Is.EqualTo(expectedMap));

            // Close() restores StartPanel and hides SinglePlayerPanel
            spMenuType.GetMethod("Close", BindingFlags.Public | BindingFlags.Instance).Invoke(spMenu, null);
            Assert.That(spPanel.activeSelf, Is.False);
            Assert.That(startPanel.activeSelf, Is.True);
        }

        [Test]
        public void SinglePlayerMenu_SelectedMap_UsesFirstMapOrNull()
        {
            Type spMenuType = Type.GetType("SinglePlayerMenuUI, Assembly-CSharp", true);
            Type catalogType = Type.GetType("EachOneCoin.Gameplay.ArenaMapCatalog, Assembly-CSharp", true);
            Component spMenu = Track(new GameObject("TempSinglePlayerMenu")).AddComponent(spMenuType);
            PropertyInfo selectedMap = spMenuType.GetProperty("SelectedMap", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo initialize = spMenuType.GetMethod("Initialize", BindingFlags.Public | BindingFlags.Instance);
            Assert.That(selectedMap.GetValue(spMenu), Is.Null);

            UnityEngine.Object catalog = AssetDatabase.LoadAssetAtPath(MapCatalogPath, catalogType);
            Assert.That(catalog, Is.Not.Null);
            Array maps = (Array)catalogType.GetProperty("Maps").GetValue(catalog);
            Assert.That(maps.Length, Is.GreaterThan(0));
            initialize.Invoke(spMenu, new object[] { null, catalog });
            Assert.That(selectedMap.GetValue(spMenu), Is.EqualTo(maps.GetValue(0)));

            var emptyCatalog = ScriptableObject.CreateInstance(catalogType);
            try
            {
                initialize.Invoke(spMenu, new object[] { null, emptyCatalog });
                Assert.That(selectedMap.GetValue(spMenu), Is.Null);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(emptyCatalog);
            }
        }

        [Test]
        public void BootPrefabs_MatchNewMenuContracts()
        {
            Type focusHighlightType = Type.GetType("UIFocusHighlight, Assembly-CSharp", true);
            Type tmpTextType = Type.GetType("TMPro.TMP_Text, Unity.TextMeshPro", true);

            // 1. SinglePlayerPanel.prefab
            GameObject singlePlayerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Boot/SinglePlayerPanel.prefab");
            Assert.That(singlePlayerPrefab, Is.Not.Null, SetupMenuHint);
            Assert.That(singlePlayerPrefab.activeSelf, Is.False, "SinglePlayerPanel 根对象默认应未激活");
            Assert.That(singlePlayerPrefab.GetComponentsInChildren<Text>(true).Length, Is.EqualTo(0), "SinglePlayerPanel 不应包含旧版 UnityEngine.UI.Text");

            Type paperRefsType = Type.GetType("EachOneCoin.Gameplay.UI.SinglePlayerPaperViewRefs, Assembly-CSharp");
            Component paperRefs = paperRefsType != null ? singlePlayerPrefab.GetComponent(paperRefsType) : null;
            if (paperRefs == null)
            {
                Transform card = singlePlayerPrefab.transform.Find("Card");
                Assert.That(card, Is.Not.Null, "SinglePlayerPanel 缺少 Card 节点");
                Assert.That(card.GetComponent<RectTransform>().sizeDelta, Is.EqualTo(new Vector2(680f, 480f)));

                string[] requiredTmpNodes =
                {
                    "Card/Title",
                    "Card/MapRow/MapName",
                    "Card/DifficultyRow/DifficultyName",
                    "Card/StatusText"
                };
                foreach (string path in requiredTmpNodes)
                {
                    Transform node = singlePlayerPrefab.transform.Find(path);
                    Assert.That(node, Is.Not.Null, "SinglePlayerPanel 缺少文本节点: " + path);
                    Assert.That(node.GetComponent(tmpTextType), Is.Not.Null, "节点应挂载 TMP_Text: " + path);
                }

                string[] requiredButtonNodes =
                {
                    "Card/MapRow/PreviousMapButton",
                    "Card/MapRow/NextMapButton",
                    "Card/DifficultyRow/PreviousDifficultyButton",
                    "Card/DifficultyRow/NextDifficultyButton",
                    "Card/ActionsRow/StartMatchButton",
                    "Card/ActionsRow/BackButton"
                };
                foreach (string path in requiredButtonNodes)
                {
                    Transform node = singlePlayerPrefab.transform.Find(path);
                    Assert.That(node, Is.Not.Null, "SinglePlayerPanel 缺少按钮节点: " + path);
                    Assert.That(node.GetComponent<Button>(), Is.Not.Null, "节点应挂载 Button: " + path);
                    Assert.That(node.GetComponent(focusHighlightType), Is.Not.Null, "按钮应挂载 UIFocusHighlight: " + path);
                }
            }
            else
            {
                Type fitterType = Type.GetType("EachOneCoin.Gameplay.Boot.BootProportionalStageFitter, Assembly-CSharp", true);
                Type blueprintViewType = Type.GetType("EachOneCoin.Gameplay.UI.ArenaMapBlueprintView, Assembly-CSharp", true);

                Transform stageBox = singlePlayerPrefab.transform.Find("StageBox");
                Assert.That(stageBox, Is.Not.Null, "SinglePlayerPanel 缺少 StageBox 节点");
                Component stageFitter = stageBox.GetComponent(fitterType);
                Assert.That(stageFitter, Is.Not.Null, "StageBox 应挂载 BootProportionalStageFitter");
                var fitterSo = new SerializedObject(stageFitter);
                Assert.That(fitterSo.FindProperty("referenceSize").vector2Value, Is.EqualTo(new Vector2(1600f, 900f)));
                Assert.That((bool)fitterType.GetProperty("ApplySafeArea", BindingFlags.Public | BindingFlags.Instance).GetValue(stageFitter), Is.True,
                    "StageBox.BootProportionalStageFitter.ApplySafeArea 必须为 true");

                Assert.That(singlePlayerPrefab.GetComponentInChildren(blueprintViewType, true), Is.Not.Null,
                    "SinglePlayerPanel 应挂载 ArenaMapBlueprintView");

                string[] requiredTmpNames =
                {
                    "Title",
                    "MapName",
                    "DifficultyName",
                    "StatusText"
                };
                foreach (string nodeName in requiredTmpNames)
                {
                    Transform node = FindDescendantByName(singlePlayerPrefab.transform, nodeName);
                    Assert.That(node, Is.Not.Null, "SinglePlayerPanel 缺少文本节点: " + nodeName);
                    Assert.That(node.GetComponent(tmpTextType), Is.Not.Null, "节点应挂载 TMP_Text: " + nodeName);
                }

                string[] requiredButtonNames =
                {
                    "PreviousMapButton",
                    "NextMapButton",
                    "PreviousDifficultyButton",
                    "NextDifficultyButton",
                    "StartMatchButton",
                    "BackButton"
                };
                foreach (string nodeName in requiredButtonNames)
                {
                    Transform node = FindDescendantByName(singlePlayerPrefab.transform, nodeName);
                    Assert.That(node, Is.Not.Null, "SinglePlayerPanel 缺少按钮节点: " + nodeName);
                    Assert.That(node.GetComponent<Button>(), Is.Not.Null, "节点应挂载 Button: " + nodeName);
                    Assert.That(node.GetComponent(focusHighlightType), Is.Not.Null, "按钮应挂载 UIFocusHighlight: " + nodeName);
                }
            }

            // 2. StartPanel.prefab
            GameObject startPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Boot/StartPanel.prefab");
            Assert.That(startPrefab, Is.Not.Null);
            Assert.That(FindDescendantByName(startPrefab.transform, "PreviousMapButton"), Is.Null, SetupMenuHint);
            Assert.That(FindDescendantByName(startPrefab.transform, "MapName"), Is.Null, SetupMenuHint);
            Assert.That(FindDescendantByName(startPrefab.transform, "NextMapButton"), Is.Null, SetupMenuHint);
            Assert.That(startPrefab.GetComponentsInChildren<Text>(true).Length, Is.EqualTo(0), "StartPanel 不应包含旧版 UnityEngine.UI.Text");

            foreach (string directChild in new[] { "LanRoomButton", "WardrobeButton", "ReplayButton" })
            {
                Transform child = startPrefab.transform.Find(directChild);
                Assert.That(child, Is.Not.Null, "StartPanel 应保留直接子节点: " + directChild);
                Assert.That(child.GetComponent<Button>(), Is.Not.Null, "StartPanel 按钮组件缺失: " + directChild);
            }

            foreach (string menuColumnButton in new[] { "StartButton", "SettingsButton", "QuitButton" })
            {
                string path = "StageBox/MenuColumn/" + menuColumnButton;
                Transform child = startPrefab.transform.Find(path);
                Assert.That(child, Is.Not.Null, "StartPanel 缺少菜单列按钮: " + path);
                Assert.That(child.GetComponent<Button>(), Is.Not.Null, "StartPanel 按钮组件缺失: " + path);
            }

            // 3. LanRoomPanel.prefab
            GameObject lanPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Boot/LanRoomPanel.prefab");
            Assert.That(lanPrefab, Is.Not.Null);
            Assert.That(lanPrefab.GetComponentsInChildren<Text>(true).Length, Is.EqualTo(0), "LanRoomPanel 不应包含旧版 UnityEngine.UI.Text");

            Transform npcDiffBtn = lanPrefab.transform.Find("NpcDifficultyButton");
            Assert.That(npcDiffBtn, Is.Not.Null, SetupMenuHint);
            Assert.That(npcDiffBtn.GetComponent<Button>(), Is.Not.Null);
            Assert.That(npcDiffBtn.GetComponent(focusHighlightType), Is.Not.Null);
            Transform npcDiffLabel = npcDiffBtn.Find("Label");
            Assert.That(npcDiffLabel, Is.Not.Null);
            Assert.That(npcDiffLabel.GetComponent(tmpTextType), Is.Not.Null);

            Type lanPaperRefsType = Type.GetType("EachOneCoin.Gameplay.UI.LanRoomPaperViewRefs, Assembly-CSharp");
            Component lanPaperRefs = lanPaperRefsType != null ? lanPrefab.GetComponent(lanPaperRefsType) : null;
            if (lanPaperRefs == null)
            {
                RectTransform npcDiffRect = npcDiffBtn.GetComponent<RectTransform>();
                Assert.That(npcDiffRect.anchoredPosition, Is.EqualTo(new Vector2(649f, -245f)));
                Assert.That(npcDiffRect.sizeDelta, Is.EqualTo(new Vector2(250f, 65f)));
            }
            else
            {
                Type fitterType = Type.GetType("EachOneCoin.Gameplay.Boot.BootProportionalStageFitter, Assembly-CSharp", true);
                Type followerType = Type.GetType("EachOneCoin.Gameplay.Boot.BootAnchorFollower, Assembly-CSharp", true);

                Transform lanStageBox = lanPrefab.transform.Find("StageBox");
                Assert.That(lanStageBox, Is.Not.Null, "LanRoomPanel 缺少 StageBox 节点");
                Component lanStageFitter = lanStageBox.GetComponent(fitterType);
                Assert.That(lanStageFitter, Is.Not.Null, "LanRoomPanel.StageBox 应挂载 BootProportionalStageFitter");
                var lanFitterSo = new SerializedObject(lanStageFitter);
                Assert.That(lanFitterSo.FindProperty("referenceSize").vector2Value, Is.EqualTo(new Vector2(1600f, 900f)));
                Assert.That((bool)fitterType.GetProperty("ApplySafeArea", BindingFlags.Public | BindingFlags.Instance).GetValue(lanStageFitter), Is.True,
                    "LanRoomPanel.StageBox.BootProportionalStageFitter.ApplySafeArea 必须为 true");

                Component follower = npcDiffBtn.GetComponent(followerType);
                Assert.That(follower, Is.Not.Null, "LanRoomPanel.NpcDifficultyButton 应挂载 BootAnchorFollower");
                var followerSo = new SerializedObject(follower);
                RectTransform targetSlot = followerSo.FindProperty("targetSlot")?.objectReferenceValue as RectTransform;
                Assert.That(targetSlot, Is.Not.Null, "NpcDifficultyButton.BootAnchorFollower.targetSlot 不能为空");
                Assert.That(targetSlot.IsChildOf(lanPrefab.transform), Is.True, "NpcDifficultyButton.BootAnchorFollower.targetSlot 必须位于 LanRoomPanel 内");
            }
        }

        [Test]
        public void BootScene_SinglePlayerAndDifficultyMenus_AreWiredWithoutLegacyTextOrMissingScripts()
        {
            Type bootMenuType = Type.GetType("BootMenu, Assembly-CSharp", true);
            Type spMenuType = Type.GetType("SinglePlayerMenuUI, Assembly-CSharp", true);
            Type lanRoomType = Type.GetType("LanRoomUI, Assembly-CSharp", true);

            Scene scene = SceneManager.GetSceneByPath(BootScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Additive);

            try
            {
                Component bootMenu = scene.GetRootGameObjects()
                    .SelectMany(r => r.GetComponentsInChildren(bootMenuType, true))
                    .FirstOrDefault();
                Assert.That(bootMenu, Is.Not.Null);

                Transform bootCanvas = bootMenu.transform;
                Transform spPanel = bootCanvas.Find("SinglePlayerPanel");
                Assert.That(spPanel, Is.Not.Null, SetupMenuHint);
                Assert.That(spPanel.gameObject.activeSelf, Is.False);

                Component spMenu = bootCanvas.GetComponent(spMenuType);
                Assert.That(spMenu, Is.Not.Null, SetupMenuHint);

                var spSo = new SerializedObject(spMenu);
                foreach (string prop in new[]
                {
                    "panel",
                    "mapNameText",
                    "difficultyText",
                    "statusText",
                    "previousMapButton",
                    "nextMapButton",
                    "previousDifficultyButton",
                    "nextDifficultyButton",
                    "startMatchButton",
                    "backButton"
                })
                {
                    Assert.That(spSo.FindProperty(prop)?.objectReferenceValue, Is.Not.Null, SetupMenuHint + " (SinglePlayerMenuUI." + prop + ")");
                }

                var bootSo = new SerializedObject(bootMenu);
                Assert.That(bootSo.FindProperty("singlePlayerMenu")?.objectReferenceValue, Is.EqualTo(spMenu), SetupMenuHint);
                Assert.That(bootSo.FindProperty("startButton")?.objectReferenceValue, Is.Not.Null, SetupMenuHint);

                Component lanRoom = scene.GetRootGameObjects()
                    .SelectMany(r => r.GetComponentsInChildren(lanRoomType, true))
                    .FirstOrDefault();
                Assert.That(lanRoom, Is.Not.Null);
                var lanSo = new SerializedObject(lanRoom);
                Assert.That(lanSo.FindProperty("npcDifficultyButton")?.objectReferenceValue, Is.Not.Null, SetupMenuHint);
                Assert.That(lanSo.FindProperty("npcDifficultyLabel")?.objectReferenceValue, Is.Not.Null, SetupMenuHint);

                Assert.That(bootCanvas.GetComponentsInChildren<Text>(true).Length, Is.EqualTo(0));
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    {
                        Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject), Is.EqualTo(0), "Missing MonoBehaviour on " + t.name);
                    }
                }
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private GameObject Track(GameObject go)
        {
            createdObjects.Add(go);
            return go;
        }

        private static Component CreateTmpLabel(Transform parent, string name)
        {
            Type tmpUguiType = Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro", true);
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), tmpUguiType);
            go.transform.SetParent(parent, false);
            return go.GetComponent(tmpUguiType);
        }

        private static string GetTmpText(Component tmpText)
        {
            Type tmpTextType = Type.GetType("TMPro.TMP_Text, Unity.TextMeshPro", true);
            return (string)tmpTextType.GetProperty("text", BindingFlags.Public | BindingFlags.Instance).GetValue(tmpText);
        }

        private static Button CreateButton(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            return go.GetComponent<Button>();
        }

        private static Transform FindDescendantByName(Transform root, string targetName)
        {
            if (root == null || string.IsNullOrEmpty(targetName)) return null;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.name == targetName) return child;
                Transform nested = FindDescendantByName(child, targetName);
                if (nested != null) return nested;
            }
            return null;
        }
    }
}
