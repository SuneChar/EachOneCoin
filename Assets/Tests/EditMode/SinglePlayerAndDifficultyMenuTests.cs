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

            Assert.That(npcDiffProp.GetValue(room), Is.EqualTo((byte)1));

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
        public void RoomState_DifficultySettings_DefaultEasyAndRejectInvalidAtomically()
        {
            Type roomType = Type.GetType("EachOneCoin.Networking.RoomState, Assembly-CSharp", true);
            object room = Activator.CreateInstance(roomType);
            var property = roomType.GetProperty("DifficultySettings");
            var setter = roomType.GetMethod("SetDifficultySettings");
            var initial = (MatchDifficultySettings)property.GetValue(room);
            Assert.That(initial.IsValid, Is.True);
            Assert.That(initial.paint, Is.EqualTo(PaintDifficulty.Easy));
            Assert.That(initial.coins, Is.EqualTo(CoinDifficulty.Easy));
            Assert.That(initial.health, Is.EqualTo(HealthDifficulty.Easy));
            Assert.That(initial.npcDifficulty, Is.EqualTo(1));
            var changed = initial;
            changed.paint = PaintDifficulty.Connected;
            changed.npcDifficulty = 2;
            Assert.That(setter.Invoke(room, new object[] { changed }), Is.EqualTo(true));
            changed.health = (HealthDifficulty)99;
            Assert.That(setter.Invoke(room, new object[] { changed }), Is.EqualTo(false));
            var actual = (MatchDifficultySettings)property.GetValue(room);
            Assert.That(actual.paint, Is.EqualTo(PaintDifficulty.Connected));
            Assert.That(actual.health, Is.EqualTo(HealthDifficulty.Easy));
            Assert.That(actual.npcDifficulty, Is.EqualTo(2));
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
        public void DifficultyDropdown_PaintLevelsRoundTripIncludingPreservedConnectedCode()
        {
            Type type = Type.GetType("MatchDifficultyDropdownView, Assembly-CSharp", true);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Boot/SinglePlayerPanel.prefab");
            var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                var view = root.GetComponent(type);
                var set = type.GetMethod("SetSettings");
                var get = type.GetMethod("GetSettings");
                foreach (PaintDifficulty level in new[] { PaintDifficulty.Relaxed, PaintDifficulty.Easy, PaintDifficulty.Normal, PaintDifficulty.Connected })
                {
                    var settings = MatchDifficultySettings.Default;
                    settings.paint = level;
                    set.Invoke(view, new object[] { settings });
                    Assert.That(((MatchDifficultySettings)get.Invoke(view, null)).paint, Is.EqualTo(level));
                }
                Assert.That((byte)PaintDifficulty.Connected, Is.EqualTo(2), "保留已序列化的强制连通编码。");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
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

            Type dropdownViewType = Type.GetType("MatchDifficultyDropdownView, Assembly-CSharp", true);
            Component dropdownView = singlePlayerPrefab.GetComponent(dropdownViewType);
            Assert.That(dropdownView, Is.Not.Null, "SinglePlayerPanel 应挂载 MatchDifficultyDropdownView");
            var dropdownSo = new SerializedObject(dropdownView);
            foreach (string field in new[] { "paintDropdown", "coinDropdown", "healthDropdown", "aiDropdown" })
                Assert.That(dropdownSo.FindProperty(field).objectReferenceValue, Is.Not.Null, field);
            var settings = (MatchDifficultySettings)dropdownViewType.GetMethod("GetSettings").Invoke(dropdownView, null);
            Assert.That(settings.paint, Is.EqualTo(PaintDifficulty.Easy));
            Assert.That(settings.coins, Is.EqualTo(CoinDifficulty.Easy));
            Assert.That(settings.health, Is.EqualTo(HealthDifficulty.Easy));
            Assert.That(settings.npcDifficulty, Is.EqualTo(1));

            Type paperRefsType = Type.GetType("EachOneCoin.Gameplay.UI.SinglePlayerPaperViewRefs, Assembly-CSharp");
            Component paperRefs = paperRefsType != null ? singlePlayerPrefab.GetComponent(paperRefsType) : null;
            if (paperRefs == null)
            {
                Transform card = singlePlayerPrefab.transform.Find("Card");
                Assert.That(card, Is.Not.Null, "SinglePlayerPanel 缺少 Card 节点");
                Assert.That(card.GetComponent<RectTransform>().sizeDelta, Is.EqualTo(new Vector2(760f, 620f)));
                Assert.That(card.Find("DifficultyRow").gameObject.activeSelf, Is.False);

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

                Transform legacyDiffBridge = FindDescendantByName(singlePlayerPrefab.transform, "LegacyDifficultyBridge");
                if (legacyDiffBridge != null)
                    Assert.That(legacyDiffBridge.gameObject.activeSelf, Is.False, "纸艺单人面板的旧难度兼容容器应保持隐藏");

                Type axisViewType = Type.GetType("EachOneCoin.Gameplay.UI.PaperDifficultyAxisView, Assembly-CSharp", true);
                PropertyInfo optCountProp = axisViewType.GetProperty("OptionButtonCount", BindingFlags.Public | BindingFlags.Instance);
                Component aiView = dropdownSo.FindProperty("aiView")?.objectReferenceValue as Component;
                Component paintView = dropdownSo.FindProperty("paintView")?.objectReferenceValue as Component;
                Component coinView = dropdownSo.FindProperty("coinView")?.objectReferenceValue as Component;
                Component healthView = dropdownSo.FindProperty("healthView")?.objectReferenceValue as Component;
                Assert.That(aiView, Is.Not.Null, "SinglePlayerPanel.MatchDifficultyDropdownView 缺少 aiView");
                Assert.That(paintView, Is.Not.Null, "SinglePlayerPanel.MatchDifficultyDropdownView 缺少 paintView");
                Assert.That(coinView, Is.Not.Null, "SinglePlayerPanel.MatchDifficultyDropdownView 缺少 coinView");
                Assert.That(healthView, Is.Not.Null, "SinglePlayerPanel.MatchDifficultyDropdownView 缺少 healthView");
                Assert.That((int)optCountProp.GetValue(aiView), Is.EqualTo(3), "第 1 行 AI 难度应为 3 档印章");
                Assert.That((int)optCountProp.GetValue(paintView), Is.EqualTo(4), "第 2 行涂色与连通应为 4 档印章");
                Assert.That((int)optCountProp.GetValue(coinView), Is.EqualTo(3), "第 3 行金币生成应为 3 档印章");
                Assert.That((int)optCountProp.GetValue(healthView), Is.EqualTo(4), "第 4 行生命设置应为 4 档印章");

                Transform mapNameTr = FindDescendantByName(stageBox, "MapName");
                Transform startMatchTr = FindDescendantByName(stageBox, "StartMatchButton");
                Assert.That(mapNameTr, Is.Not.Null);
                Assert.That(startMatchTr, Is.Not.Null);
                Vector3 mapLocalInStage = stageBox.InverseTransformPoint(mapNameTr.position);
                Vector3 startLocalInStage = stageBox.InverseTransformPoint(startMatchTr.position);
                Assert.That(Mathf.Abs(startLocalInStage.y - mapLocalInStage.y), Is.LessThanOrEqualTo(1f),
                    "SinglePlayerPanel 的 StartMatchButton 应与左侧 MapName 保持同一中心高度");
                Assert.That(startMatchTr.GetComponent<RectTransform>().sizeDelta, Is.EqualTo(new Vector2(340f, 60f)));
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
            Assert.That(npcDiffBtn.gameObject.activeSelf, Is.False, "LanRoomPanel.NpcDifficultyButton 应默认隐藏（由四维难度下拉框接管）");
            Component lanDropdownView = lanPrefab.GetComponent(dropdownViewType);
            Assert.That(lanDropdownView, Is.Not.Null, "LanRoomPanel 应挂载 MatchDifficultyDropdownView");
            var lanDropdownSo = new SerializedObject(lanDropdownView);
            foreach (string field in new[] { "paintDropdown", "coinDropdown", "healthDropdown", "aiDropdown" })
                Assert.That(lanDropdownSo.FindProperty(field).objectReferenceValue, Is.Not.Null, field);
            var lanSettings = (MatchDifficultySettings)dropdownViewType.GetMethod("GetSettings").Invoke(lanDropdownView, null);
            Assert.That(lanSettings.paint, Is.EqualTo(PaintDifficulty.Easy));
            Assert.That(lanSettings.coins, Is.EqualTo(CoinDifficulty.Easy));
            Assert.That(lanSettings.health, Is.EqualTo(HealthDifficulty.Easy));
            Assert.That(lanSettings.npcDifficulty, Is.EqualTo(1));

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

                Transform paramsStrip = FindDescendantByName(lanStageBox, "LanParamsStrip");
                Assert.That(paramsStrip, Is.Not.Null, "LanRoomPanel 缺少 LanParamsStrip");
                Component lanAiView = lanDropdownSo.FindProperty("aiView")?.objectReferenceValue as Component;
                Component lanPaintView = lanDropdownSo.FindProperty("paintView")?.objectReferenceValue as Component;
                Component lanCoinView = lanDropdownSo.FindProperty("coinView")?.objectReferenceValue as Component;
                Component lanHealthView = lanDropdownSo.FindProperty("healthView")?.objectReferenceValue as Component;
                Assert.That(lanAiView, Is.Not.Null, "LanRoomPanel.MatchDifficultyDropdownView 缺少 aiView");
                Assert.That(lanPaintView, Is.Not.Null, "LanRoomPanel.MatchDifficultyDropdownView 缺少 paintView");
                Assert.That(lanCoinView, Is.Not.Null, "LanRoomPanel.MatchDifficultyDropdownView 缺少 coinView");
                Assert.That(lanHealthView, Is.Not.Null, "LanRoomPanel.MatchDifficultyDropdownView 缺少 healthView");
                Assert.That(paramsStrip.InverseTransformPoint(lanAiView.transform.position).y, Is.GreaterThan(0f),
                    "LanRoomPanel 的 AI 难度点击控件应上移至 LanParamsStrip 上排");
                Assert.That(paramsStrip.InverseTransformPoint(lanPaintView.transform.position).y, Is.LessThan(0f));
                Assert.That(paramsStrip.InverseTransformPoint(lanCoinView.transform.position).y, Is.LessThan(0f));
                Assert.That(paramsStrip.InverseTransformPoint(lanHealthView.transform.position).y, Is.LessThan(0f));
            }
        }

        [Test]
        public void PaperDifficultyAxisView_ColorsAndDiamondFormations_MatchThreeAndFourTierRules()
        {
            Type axisType = Type.GetType("EachOneCoin.Gameplay.UI.PaperDifficultyAxisView, Assembly-CSharp", true);
            MethodInfo resolveColor = axisType.GetMethod("ResolveTierColor", BindingFlags.Public | BindingFlags.Static);
            MethodInfo getFormation = axisType.GetMethod("GetDiamondFormation", BindingFlags.Public | BindingFlags.Static);
            Assert.That(resolveColor, Is.Not.Null);
            Assert.That(getFormation, Is.Not.Null);

            Color emerald = (Color)axisType.GetField("EmeraldColor", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            Color amber3 = (Color)axisType.GetField("Amber3Color", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            Color yellow4 = (Color)axisType.GetField("Yellow4Color", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            Color orange4 = (Color)axisType.GetField("Orange4Color", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            Color vermilion = (Color)axisType.GetField("VermilionColor", BindingFlags.Public | BindingFlags.Static).GetValue(null);

            // 3 档色板：绿 -> 黄（偏橙） -> 红
            Assert.That((Color)resolveColor.Invoke(null, new object[] { 0, 3 }), Is.EqualTo(emerald));
            Assert.That((Color)resolveColor.Invoke(null, new object[] { 1, 3 }), Is.EqualTo(amber3));
            Assert.That((Color)resolveColor.Invoke(null, new object[] { 2, 3 }), Is.EqualTo(vermilion));

            // 4 档色板：绿 -> 黄 -> 橙 -> 红（两两互异）
            Color c0 = (Color)resolveColor.Invoke(null, new object[] { 0, 4 });
            Color c1 = (Color)resolveColor.Invoke(null, new object[] { 1, 4 });
            Color c2 = (Color)resolveColor.Invoke(null, new object[] { 2, 4 });
            Color c3 = (Color)resolveColor.Invoke(null, new object[] { 3, 4 });
            Assert.That(c0, Is.EqualTo(emerald));
            Assert.That(c1, Is.EqualTo(yellow4));
            Assert.That(c2, Is.EqualTo(orange4));
            Assert.That(c3, Is.EqualTo(vermilion));
            Assert.That(c1, Is.Not.EqualTo(c2));

            // 1 居中 / 2 横排 / 3 三角 / 4 菱形（标准与紧凑两档均校验）
            var buf = new Vector2[4];
            foreach (bool compact in new[] { false, true })
            {
                object[] args1 = { 1, compact, buf, 0f };
                Assert.That((int)getFormation.Invoke(null, args1), Is.EqualTo(1));
                Assert.That(buf[0], Is.EqualTo(Vector2.zero));
                Assert.That((float)args1[3], Is.GreaterThan(0f));

                object[] args2 = { 2, compact, buf, 0f };
                Assert.That((int)getFormation.Invoke(null, args2), Is.EqualTo(2));
                Assert.That(buf[0].y, Is.EqualTo(0f).Within(0.001f));
                Assert.That(buf[1].y, Is.EqualTo(0f).Within(0.001f));
                Assert.That(buf[0].x, Is.LessThan(0f));
                Assert.That(buf[1].x, Is.EqualTo(-buf[0].x).Within(0.001f));

                object[] args3 = { 3, compact, buf, 0f };
                Assert.That((int)getFormation.Invoke(null, args3), Is.EqualTo(3));
                Assert.That(buf[0].x, Is.EqualTo(0f).Within(0.001f));
                Assert.That(buf[0].y, Is.GreaterThan(0f));
                Assert.That(buf[1].y, Is.LessThan(0f));
                Assert.That(buf[2].y, Is.EqualTo(buf[1].y).Within(0.001f));
                Assert.That(buf[1].x, Is.LessThan(0f));
                Assert.That(buf[2].x, Is.EqualTo(-buf[1].x).Within(0.001f));

                object[] args4 = { 4, compact, buf, 0f };
                Assert.That((int)getFormation.Invoke(null, args4), Is.EqualTo(4));
                Assert.That(buf[0].x, Is.EqualTo(0f).Within(0.001f));
                Assert.That(buf[0].y, Is.GreaterThan(0f));
                Assert.That(buf[3].x, Is.EqualTo(0f).Within(0.001f));
                Assert.That(buf[3].y, Is.EqualTo(-buf[0].y).Within(0.001f));
                Assert.That(buf[1].y, Is.EqualTo(0f).Within(0.001f));
                Assert.That(buf[1].x, Is.LessThan(0f));
                Assert.That(buf[2].y, Is.EqualTo(0f).Within(0.001f));
                Assert.That(buf[2].x, Is.EqualTo(-buf[1].x).Within(0.001f));
            }
        }

        [Test]
        public void PaperDifficultyAxisView_DirectOptionsAndCycleButton_DriveBackingDropdownAndDiamonds()
        {
            Type axisType = Type.GetType("EachOneCoin.Gameplay.UI.PaperDifficultyAxisView, Assembly-CSharp", true);
            Type dropdownType = Type.GetType("TMPro.TMP_Dropdown, Unity.TextMeshPro", true);
            Type optionDataType = Type.GetType("TMPro.TMP_Dropdown+OptionData, Unity.TextMeshPro", true);
            PropertyInfo valueProp = dropdownType.GetProperty("value", BindingFlags.Public | BindingFlags.Instance);
            PropertyInfo optionsProp = dropdownType.GetProperty("options", BindingFlags.Public | BindingFlags.Instance);
            Color emerald = (Color)axisType.GetField("EmeraldColor", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            Color orange4 = (Color)axisType.GetField("Orange4Color", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            Color vermilion = (Color)axisType.GetField("VermilionColor", BindingFlags.Public | BindingFlags.Static).GetValue(null);

            GameObject root = Track(new GameObject("TestPaperDifficultyAxisRoot", typeof(RectTransform)));
            GameObject dropGo = Track(new GameObject("BackingDrop", typeof(RectTransform), dropdownType));
            dropGo.transform.SetParent(root.transform, false);
            Component dropdown = dropGo.GetComponent(dropdownType);
            var optionsList = (System.Collections.IList)optionsProp.GetValue(dropdown);
            optionsList.Clear();
            foreach (string label in new[] { "轻松 0.2 秒", "简单 0.5 秒", "正常 1 秒", "困难 强制连通" })
                optionsList.Add(Activator.CreateInstance(optionDataType, new object[] { label }));
            valueProp.SetValue(dropdown, 1);

            // 1. DirectOptions 点选测试
            GameObject directGo = Track(new GameObject("DirectView", typeof(RectTransform), axisType));
            directGo.transform.SetParent(root.transform, false);
            Component directView = directGo.GetComponent(axisType);
            var directSo = new SerializedObject(directView);
            directSo.FindProperty("mode").enumValueIndex = 0;
            directSo.FindProperty("backingDropdown").objectReferenceValue = dropdown;
            directSo.ApplyModifiedPropertiesWithoutUndo();

            axisType.GetMethod("SelectOption", BindingFlags.Public | BindingFlags.Instance).Invoke(directView, new object[] { 3 });
            Assert.That((int)valueProp.GetValue(dropdown), Is.EqualTo(3));

            // 2. CycleButton 循环切换 + 菱形显隐与颜色测试
            valueProp.SetValue(dropdown, 1);
            GameObject cycleGo = Track(new GameObject("CycleView", typeof(RectTransform), axisType));
            cycleGo.transform.SetParent(root.transform, false);
            Component cycleView = cycleGo.GetComponent(axisType);
            var diamonds = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                var dGo = Track(new GameObject("D" + i, typeof(RectTransform), typeof(Image)));
                dGo.transform.SetParent(cycleGo.transform, false);
                diamonds[i] = dGo.GetComponent<Image>();
            }
            var cycleSo = new SerializedObject(cycleView);
            cycleSo.FindProperty("mode").enumValueIndex = 1;
            cycleSo.FindProperty("backingDropdown").objectReferenceValue = dropdown;
            cycleSo.FindProperty("compactLayout").boolValue = true;
            SerializedProperty dArr = cycleSo.FindProperty("diamondImages");
            dArr.arraySize = 4;
            for (int i = 0; i < 4; i++) dArr.GetArrayElementAtIndex(i).objectReferenceValue = diamonds[i];
            cycleSo.ApplyModifiedPropertiesWithoutUndo();

            MethodInfo cycleNext = axisType.GetMethod("CycleNext", BindingFlags.Public | BindingFlags.Instance);

            // 1 -> 2（3 枚三角 + 橙色）
            cycleNext.Invoke(cycleView, null);
            Assert.That((int)valueProp.GetValue(dropdown), Is.EqualTo(2));
            Assert.That(diamonds[0].gameObject.activeSelf, Is.True);
            Assert.That(diamonds[1].gameObject.activeSelf, Is.True);
            Assert.That(diamonds[2].gameObject.activeSelf, Is.True);
            Assert.That(diamonds[3].gameObject.activeSelf, Is.False);
            Assert.That(diamonds[0].color, Is.EqualTo(orange4));

            // 2 -> 3（4 枚菱形 + 红色）
            cycleNext.Invoke(cycleView, null);
            Assert.That((int)valueProp.GetValue(dropdown), Is.EqualTo(3));
            Assert.That(diamonds[3].gameObject.activeSelf, Is.True);
            Assert.That(diamonds[0].color, Is.EqualTo(vermilion));

            // 3 -> 0（回绕 1 枚居中 + 绿色）
            cycleNext.Invoke(cycleView, null);
            Assert.That((int)valueProp.GetValue(dropdown), Is.EqualTo(0));
            Assert.That(diamonds[0].gameObject.activeSelf, Is.True);
            Assert.That(diamonds[1].gameObject.activeSelf, Is.False);
            Assert.That(diamonds[0].rectTransform.anchoredPosition, Is.EqualTo(Vector2.zero));
            Assert.That(diamonds[0].color, Is.EqualTo(emerald));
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
