using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EachOneCoin.Tests.EditMode
{
    public sealed class BootMenuRedesignContractTests
    {
        [Test]
        public void BootMenuThemeConfig_ProvidesFourFactionColorsAndCharcoalInkOnGold()
        {
            var themeType = Type.GetType("EachOneCoin.Gameplay.Boot.BootMenuThemeConfig, Assembly-CSharp", true);
            var theme = ScriptableObject.CreateInstance(themeType);
            try
            {
                var getFaction = themeType.GetMethod("GetFactionColor", BindingFlags.Public | BindingFlags.Instance);
                var getInk = themeType.GetMethod("GetInkForFaction", BindingFlags.Public | BindingFlags.Instance);
                Assert.IsNotNull(getFaction);
                Assert.IsNotNull(getInk);

                Color red = (Color)getFaction.Invoke(theme, new object[] { 0 });
                Color gold = (Color)getFaction.Invoke(theme, new object[] { 3 });
                Color inkRed = (Color)getInk.Invoke(theme, new object[] { 0 });
                Color inkGold = (Color)getInk.Invoke(theme, new object[] { 3 });

                Assert.AreNotEqual(red, gold);
                Assert.Greater(inkRed.r + inkRed.g + inkRed.b, 2.5f);
                Assert.Less(inkGold.r + inkGold.g + inkGold.b, 0.8f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(theme);
            }
        }

        [Test]
        public void WebGraphicAndPaperCraftScripts_ExposeLockedPublicApiSignatures()
        {
            var pageFlipType = Type.GetType("EachOneCoin.Gameplay.Boot.BootPageFlipGraphic, Assembly-CSharp", true);
            Assert.IsNotNull(pageFlipType.GetMethod("SetFlipProgress", BindingFlags.Public | BindingFlags.Instance));

            var orbitType = Type.GetType("EachOneCoin.Gameplay.Boot.BootOrbitLinesGraphic, Assembly-CSharp", true);
            Assert.IsNotNull(orbitType.GetMethod("SetState", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(orbitType.GetMethod("SetDisplayContext", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(orbitType.GetMethod("SpawnRadarPulse", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(orbitType.GetMethod("SpawnGoldRipple", BindingFlags.Public | BindingFlags.Instance));

            var sandboardType = Type.GetType("EachOneCoin.Gameplay.Boot.BootSandboardBackgroundView, Assembly-CSharp", true);
            Assert.IsNotNull(sandboardType.GetMethod("SetPaused", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(sandboardType.GetMethod("SetParallaxOffset", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(sandboardType.GetMethod("TriggerWave", BindingFlags.Public | BindingFlags.Instance));

            var extrasType = Type.GetType("EachOneCoin.Gameplay.Boot.BootDynamicBackdropExtrasGraphic, Assembly-CSharp", true);
            Assert.IsNotNull(extrasType.GetMethod("SetPointer", BindingFlags.Public | BindingFlags.Instance));

            var fxType = Type.GetType("EachOneCoin.Gameplay.Boot.BootScreenFxGraphic, Assembly-CSharp", true);
            Assert.IsNotNull(fxType.GetMethod("SpawnEmptyPaperClickBurst", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(fxType.GetMethod("SpawnStartGoldShockwave", BindingFlags.Public | BindingFlags.Instance));

            var parallaxType = Type.GetType("EachOneCoin.Gameplay.Boot.BootPointerParallaxController, Assembly-CSharp", true);
            Assert.IsNotNull(parallaxType.GetMethod("SetMainVisible", BindingFlags.Public | BindingFlags.Instance));

            var dogEarType = Type.GetType("EachOneCoin.Gameplay.Boot.BootDogEarGraphic, Assembly-CSharp", true);
            Assert.IsNotNull(dogEarType.GetMethod("Configure", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(dogEarType.GetMethod("IsRaycastLocationValid", BindingFlags.Public | BindingFlags.Instance));

            var fitterType = Type.GetType("EachOneCoin.Gameplay.Boot.BootProportionalStageFitter, Assembly-CSharp", true);
            Assert.IsNotNull(fitterType.GetMethod("Apply", BindingFlags.Public | BindingFlags.Instance));
        }

        [Test]
        public void StartPanelAndControlPromptsPrefabs_KeepExistingTestContracts()
        {
            var startPanel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Boot/StartPanel.prefab");
            Assert.IsNotNull(startPanel);
            Assert.IsNotNull(startPanel.transform.Find("ReplayButton"), "StartPanel.prefab 必须保留 ReplayButton 为直接子节点");

            var controlPrompts = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Common/ControlPrompts.prefab");
            Assert.IsNotNull(controlPrompts);
            var promptRow = controlPrompts.transform.Find("Prompt Row");
            Assert.IsNotNull(promptRow);
            Assert.AreEqual(19, promptRow.childCount, "ControlPrompts.prefab 源资源不得被修改");
        }
    }
}
