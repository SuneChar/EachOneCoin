using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Tests
{
    public class LanRoomMapSelectTests
    {
        private const string SetupMenuHint = "请先在 Unity 执行菜单 EachOneCoin/Setup/Apply LAN Room Map Select Button";
        private const string LanRoomPrefabPath = "Assets/Prefabs/UI/Boot/LanRoomPanel.prefab";
        private const string MapCatalogPath = "Assets/Data/Maps/ArenaMapCatalog.asset";

        [Test]
        public void BootMenu_DoesNotExposeSelectedMap_KeepsMainMenuDecoupled()
        {
            Type bootMenuType = Type.GetType("BootMenu, Assembly-CSharp", true);
            PropertyInfo selectedMapProp = bootMenuType.GetProperty("SelectedMap", BindingFlags.Public | BindingFlags.Instance);
            Assert.That(selectedMapProp, Is.Null, "BootMenu 不应持有或代理 SelectedMap，应与单机/联机选图解耦。");
        }

        [Test]
        public void RoomState_SelectedMapId_StoresTrimmedMapId()
        {
            Type roomStateType = Type.GetType("EachOneCoin.Networking.RoomState, Assembly-CSharp", true);
            object room = Activator.CreateInstance(roomStateType);
            PropertyInfo prop = roomStateType.GetProperty("SelectedMapId", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo set = roomStateType.GetMethod("SetSelectedMapId", BindingFlags.Public | BindingFlags.Instance);

            Assert.That(prop.GetValue(room), Is.EqualTo(string.Empty));
            set.Invoke(room, new object[] { "  arena_default  " });
            Assert.That(prop.GetValue(room), Is.EqualTo("arena_default"));
            set.Invoke(room, new object[] { "   " });
            Assert.That(prop.GetValue(room), Is.EqualTo(string.Empty));
        }

        [Test]
        public void LanRoomUI_CollectCompatibleMaps_SkipsIncompatibleMaps()
        {
            Type lanRoomUiType = Type.GetType("LanRoomUI, Assembly-CSharp", true);
            Type fingerprintType = Type.GetType("EachOneCoin.Gameplay.ArenaMapFingerprint, Assembly-CSharp", true);
            UnityEngine.Object catalog = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(MapCatalogPath);
            Assert.That(catalog, Is.Not.Null, "Missing ArenaMapCatalog.asset.");

            MethodInfo collect = lanRoomUiType.GetMethod("CollectCompatibleMaps", BindingFlags.Public | BindingFlags.Static);
            MethodInfo isCompatible = fingerprintType.GetMethod("IsFixedProtocolCompatible", BindingFlags.Public | BindingFlags.Static);

            Array maps = (Array)collect.Invoke(null, new object[] { catalog });
            Assert.That(maps.Length, Is.GreaterThan(0), "ArenaMapCatalog 中至少应包含 1 张兼容联机的地图。");
            foreach (object map in maps)
            {
                Assert.That((bool)isCompatible.Invoke(null, new[] { map }), Is.True, "CollectCompatibleMaps 必须自动过滤不支持联机的地图。");
            }
        }

        [Test]
        public void LanRoomUI_CollectCompatibleMaps_IncludesShippedDefaultAndHollowArena()
        {
            Type uiType = Type.GetType("LanRoomUI, Assembly-CSharp", true);
            UnityEngine.Object catalog = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(MapCatalogPath);
            var defaultMap = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/Data/Maps/DefaultArenaMap.asset");
            var hollowMap = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/Data/Maps/ArenaMap2.asset");
            var maps = (Array)uiType.GetMethod("CollectCompatibleMaps").Invoke(null, new object[] { catalog });
            CollectionAssert.Contains(maps, defaultMap);
            CollectionAssert.Contains(maps, hollowMap);
        }

        [Test]
        public void LanRoomPanelPrefab_SelfContainsMapSelectViewWithoutLegacyComponents()
        {
            Type mapViewType = Type.GetType("LanRoomMapSelectView, Assembly-CSharp", true);
            Type tmpTextType = Type.GetType("TMPro.TMP_Text, Unity.TextMeshPro", true);

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(LanRoomPrefabPath);
            Assert.That(prefab, Is.Not.Null, "Missing LanRoomPanel.prefab.");

            Transform btnTransform = prefab.transform.Find("MapSelectButton");
            Assert.That(btnTransform, Is.Not.Null, SetupMenuHint);
            Assert.That(btnTransform.GetComponent<Button>(), Is.Not.Null);

            Component mapView = btnTransform.GetComponent(mapViewType);
            Assert.That(mapView, Is.Not.Null, SetupMenuHint);

            SerializedObject viewSo = new SerializedObject(mapView);
            Assert.That(viewSo.FindProperty("mapSelectButton").objectReferenceValue, Is.Not.Null, SetupMenuHint);
            UnityEngine.Object labelObj = viewSo.FindProperty("mapSelectLabel").objectReferenceValue;
            Assert.That(labelObj, Is.Not.Null, SetupMenuHint);
            Assert.That(tmpTextType.IsInstanceOfType(labelObj), Is.True, "mapSelectLabel 必须使用 TMP_Text。");

            Assert.That(prefab.GetComponentsInChildren<Text>(true).Length, Is.EqualTo(0), "LanRoomPanel.prefab 不应包含旧版 UI.Text。");
            Assert.That(prefab.GetComponentsInChildren<InputField>(true).Length, Is.EqualTo(0), "LanRoomPanel.prefab 不应包含旧版 UI.InputField。");
        }
    }
}
