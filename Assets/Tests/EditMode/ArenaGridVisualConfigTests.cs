using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EachOneCoin.Tests
{
    public class ArenaGridVisualConfigTests
    {
        private GameObject root;
        private UnityEngine.Object temporaryConfig;
        private ScriptableObject temporaryMap;

        [TearDown]
        public void TearDown()
        {
            if (root != null) UnityEngine.Object.DestroyImmediate(root);
            if (temporaryConfig != null) UnityEngine.Object.DestroyImmediate(temporaryConfig);
            if (temporaryMap != null) UnityEngine.Object.DestroyImmediate(temporaryMap);
        }

        [Test]
        public void DefaultConfig_PreservesExistingSceneAppearance()
        {
            var config = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/Grid/DefaultArenaGridVisualConfig.asset");
            Assert.That(config, Is.Not.Null);
            var so = new SerializedObject(config);
            Assert.That(so.FindProperty("tileBrightness").floatValue, Is.EqualTo(0.85f).Within(0.0001f));
            Assert.That(so.FindProperty("disconnectedBrightness").floatValue, Is.EqualTo(0.65f).Within(0.0001f));
            Assert.That(so.FindProperty("paintOpacity").floatValue, Is.EqualTo(0.8f).Within(0.0001f));
            Assert.That(so.FindProperty("playerColors").arraySize, Is.EqualTo(4));
        }

        [Test]
        public void PlayerColor_UsesConfigAndFallsBackWhenConfigOrEntryMissing()
        {
            root = new GameObject("GridView");
            var gridType = Type.GetType("EachOneCoin.Gameplay.ArenaGridView, Assembly-CSharp", true);
            var configType = Type.GetType("EachOneCoin.Gameplay.ArenaGridVisualConfig, Assembly-CSharp", true);
            var grid = root.AddComponent(gridType);
            var method = gridType.GetMethod("PlayerColor");
            var original = (Color)method.Invoke(grid, new object[] { 0 });
            Assert.That(original, Is.EqualTo(new Color(0.94f, 0.27f, 0.28f)));
            temporaryConfig = ScriptableObject.CreateInstance(configType);
            var configSo = new SerializedObject(temporaryConfig);
            var colors = configSo.FindProperty("playerColors");
            colors.arraySize = 1;
            colors.GetArrayElementAtIndex(0).colorValue = Color.magenta;
            configSo.ApplyModifiedPropertiesWithoutUndo();
            gridType.GetField("visualConfig", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(grid, temporaryConfig);
            Assert.That((Color)method.Invoke(grid, new object[] { 0 }), Is.EqualTo(Color.magenta));
            Assert.That((Color)method.Invoke(grid, new object[] { 1 }), Is.EqualTo(new Color(0.25f, 0.51f, 0.95f)));
        }

        [TestCase("TidalHarborMap")]
        [TestCase("OchreQuarryMap")]
        [TestCase("NightPrintworksMap")]
        public void PlayerColor_UsesTheMapPaletteAndRestoresDefaultsOnMapSwitch(string mapName)
        {
            root = new GameObject("GridView");
            var gridType = Type.GetType("EachOneCoin.Gameplay.ArenaGridView, Assembly-CSharp", true);
            var grid = root.AddComponent(gridType);
            var playerColor = gridType.GetMethod("PlayerColor");
            var configureMap = gridType.GetMethod("ConfigureMap");
            var map = AssetDatabase.LoadAssetAtPath<ScriptableObject>($"Assets/Data/Maps/{mapName}.asset");
            var defaultMap = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/Maps/DefaultArenaMap.asset");
            Assert.That(map, Is.Not.Null);
            Assert.That(defaultMap, Is.Not.Null);
            var palette = new SerializedObject(map).FindProperty("playerColors");
            Assert.That(palette.arraySize, Is.EqualTo(4));
            var defaultColors = new Color[4];
            configureMap.Invoke(grid, new object[] { defaultMap });
            for (int i = 0; i < defaultColors.Length; i++)
                defaultColors[i] = (Color)playerColor.Invoke(grid, new object[] { i });

            configureMap.Invoke(grid, new object[] { map });
            for (int i = 0; i < defaultColors.Length; i++)
                Assert.That((Color)playerColor.Invoke(grid, new object[] { i }),
                    Is.EqualTo(palette.GetArrayElementAtIndex(i).colorValue), $"Slot {i + 1}");

            configureMap.Invoke(grid, new object[] { defaultMap });
            for (int i = 0; i < defaultColors.Length; i++)
                Assert.That((Color)playerColor.Invoke(grid, new object[] { i }), Is.EqualTo(defaultColors[i]));
        }

        [Test]
        public void PlayerColor_IncompleteMapPaletteFallsBackToVisualConfig()
        {
            root = new GameObject("GridView");
            var gridType = Type.GetType("EachOneCoin.Gameplay.ArenaGridView, Assembly-CSharp", true);
            var grid = root.AddComponent(gridType);
            var config = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/Grid/DefaultArenaGridVisualConfig.asset");
            Assert.That(config, Is.Not.Null);
            gridType.GetField("visualConfig", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(grid, config);
            var mapType = Type.GetType("EachOneCoin.Gameplay.ArenaMapDefinition, Assembly-CSharp", true);
            temporaryMap = ScriptableObject.CreateInstance(mapType);
            var data = new SerializedObject(temporaryMap);
            var palette = data.FindProperty("playerColors");
            palette.arraySize = 1;
            palette.GetArrayElementAtIndex(0).colorValue = Color.magenta;
            data.ApplyModifiedPropertiesWithoutUndo();
            gridType.GetMethod("ConfigureMap").Invoke(grid, new object[] { temporaryMap });

            var expected = new SerializedObject(config).FindProperty("playerColors").GetArrayElementAtIndex(0).colorValue;
            Assert.That((Color)gridType.GetMethod("PlayerColor").Invoke(grid, new object[] { 0 }), Is.EqualTo(expected));
        }

        [Test]
        public void MapFingerprint_AllowsReplayAndNetworkResolutionAfterPaletteChanges()
        {
            var map = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/Maps/TidalHarborMap.asset");
            Assert.That(map, Is.Not.Null);
            temporaryMap = UnityEngine.Object.Instantiate(map);
            var data = new SerializedObject(temporaryMap);
            data.FindProperty("playerColors").GetArrayElementAtIndex(0).colorValue = Color.white;
            data.ApplyModifiedPropertiesWithoutUndo();

            var fingerprint = Type.GetType("EachOneCoin.Gameplay.ArenaMapFingerprint, Assembly-CSharp", true).GetMethod("Compute");
            Assert.That(fingerprint.Invoke(null, new object[] { temporaryMap }),
                Is.EqualTo(fingerprint.Invoke(null, new object[] { map })));
        }
    }
}
