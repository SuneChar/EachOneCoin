using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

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
            Assert.IsNotNull(dogEarType.GetMethod("SetPeelState", BindingFlags.Public | BindingFlags.Instance));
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

        [Test]
        public void BootCornerFoldView_PagePeelHover_KeepsBackgroundUnscaledAndMovesFlapChildrenSynchronously()
        {
            Type foldViewType = Type.GetType("EachOneCoin.Gameplay.Boot.BootCornerFoldView, Assembly-CSharp", true);
            Type dogEarType = Type.GetType("EachOneCoin.Gameplay.Boot.BootDogEarGraphic, Assembly-CSharp", true);
            Type cornerEnumType = dogEarType.GetNestedType("CornerPlacement", BindingFlags.Public);
            Type layerEnumType = dogEarType.GetNestedType("RenderLayerMode", BindingFlags.Public);
            MethodInfo configure = dogEarType.GetMethod("Configure", BindingFlags.Public | BindingFlags.Instance);
            PropertyInfo expandProp = dogEarType.GetProperty("ExpandScale", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo applyImmediate = foldViewType.GetMethod("ApplyImmediate", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.That(applyImmediate, Is.Not.Null);

            object topLeft = Enum.Parse(cornerEnumType, "TopLeft");
            object underOnly = Enum.Parse(layerEnumType, "UnderpageOnly");
            object flapOnly = Enum.Parse(layerEnumType, "FlapOnly");
            object combined = Enum.Parse(layerEnumType, "Combined");

            var created = new List<GameObject>();
            try
            {
                // 1. 主菜单分离层页角（刻意不手动绑定 flapGraphic，验证兼容既有预制体自动发现）
                var splitRoot = new GameObject("TestSplitFold", typeof(RectTransform));
                created.Add(splitRoot);
                var splitScaler = new GameObject("FoldScaler", typeof(RectTransform)).GetComponent<RectTransform>();
                splitScaler.SetParent(splitRoot.transform, false);

                var underGo = new GameObject("Underpage", typeof(RectTransform), typeof(CanvasRenderer));
                underGo.transform.SetParent(splitScaler, false);
                Component underGraphic = underGo.AddComponent(dogEarType);
                configure.Invoke(underGraphic, new object[] { topLeft, Color.red, Color.white, true, 0.72f, underOnly });

                var flapGo = new GameObject("FlapTop", typeof(RectTransform), typeof(CanvasRenderer));
                flapGo.transform.SetParent(splitScaler, false);
                Component flapGraphic = flapGo.AddComponent(dogEarType);
                configure.Invoke(flapGraphic, new object[] { topLeft, Color.red, Color.white, false, 0.72f, flapOnly });

                var stampImg = new GameObject("StampIcon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                stampImg.transform.SetParent(flapGo.transform, false);
                stampImg.rectTransform.anchoredPosition = new Vector2(141f, -131f);

                var stampHiImg = new GameObject("StampHighlight", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                stampHiImg.transform.SetParent(flapGo.transform, false);
                stampHiImg.rectTransform.anchoredPosition = new Vector2(142.4f, -132.4f);

                var flapHintGo = new GameObject("HintLabel", typeof(RectTransform), typeof(CanvasGroup));
                flapHintGo.transform.SetParent(flapGo.transform, false);
                var flapHintRt = flapHintGo.GetComponent<RectTransform>();
                flapHintRt.anchoredPosition = new Vector2(141f, -162f);

                Component splitView = splitRoot.AddComponent(foldViewType);
                var splitSo = new SerializedObject(splitView);
                splitSo.FindProperty("foldScaler").objectReferenceValue = splitScaler;
                splitSo.FindProperty("dogEarGraphic").objectReferenceValue = underGraphic;
                splitSo.FindProperty("stampIconImage").objectReferenceValue = stampImg;
                splitSo.FindProperty("stampHighlightImage").objectReferenceValue = stampHiImg;
                splitSo.FindProperty("hintLabelGroup").objectReferenceValue = flapHintGo.GetComponent<CanvasGroup>();
                splitSo.FindProperty("restScale").floatValue = 1f;
                splitSo.FindProperty("hoverScale").floatValue = 1.2f;
                splitSo.ApplyModifiedPropertiesWithoutUndo();

                applyImmediate.Invoke(splitView, new object[] { 1f });

                Assert.That(splitScaler.localScale, Is.EqualTo(Vector3.one), "背景容器不应做几何缩放");
                Assert.That((float)expandProp.GetValue(underGraphic), Is.EqualTo(1.2f).Within(0.001f));
                Assert.That((float)expandProp.GetValue(flapGraphic), Is.EqualTo(1.2f).Within(0.001f));
                Assert.That(Vector2.Distance(stampImg.rectTransform.anchoredPosition, new Vector2(141f, -131f) * 1.2f), Is.LessThan(0.05f));
                Assert.That(stampImg.rectTransform.localScale.x, Is.EqualTo(1.2f).Within(0.001f));
                Assert.That(Vector2.Distance(flapHintRt.anchoredPosition, new Vector2(141f, -162f) * 1.2f), Is.LessThan(0.05f));
                Assert.That(flapHintRt.localScale.x, Is.EqualTo(1.2f).Within(0.001f));

                // 2. 二级界面合并层返回页角（底页文字应保持静止且不缩放）
                var returnRoot = new GameObject("TestReturnFold", typeof(RectTransform));
                created.Add(returnRoot);
                var returnScaler = new GameObject("FoldScaler", typeof(RectTransform)).GetComponent<RectTransform>();
                returnScaler.SetParent(returnRoot.transform, false);

                var dogEarGo = new GameObject("DogEarGraphic", typeof(RectTransform), typeof(CanvasRenderer));
                dogEarGo.transform.SetParent(returnScaler, false);
                Component combinedGraphic = dogEarGo.AddComponent(dogEarType);
                configure.Invoke(combinedGraphic, new object[] { topLeft, Color.blue, Color.white, true, 0.766f, combined });

                var underHintGo = new GameObject("HintLabel", typeof(RectTransform), typeof(CanvasGroup));
                underHintGo.transform.SetParent(returnScaler, false);
                var underHintRt = underHintGo.GetComponent<RectTransform>();
                underHintRt.anchoredPosition = new Vector2(16f, -14f);

                Component returnView = returnRoot.AddComponent(foldViewType);
                var returnSo = new SerializedObject(returnView);
                returnSo.FindProperty("foldScaler").objectReferenceValue = returnScaler;
                returnSo.FindProperty("dogEarGraphic").objectReferenceValue = combinedGraphic;
                returnSo.FindProperty("hintLabelGroup").objectReferenceValue = underHintGo.GetComponent<CanvasGroup>();
                returnSo.FindProperty("alwaysShowHint").boolValue = true;
                returnSo.FindProperty("restScale").floatValue = 1f;
                returnSo.FindProperty("hoverScale").floatValue = 1.13f;
                returnSo.ApplyModifiedPropertiesWithoutUndo();

                applyImmediate.Invoke(returnView, new object[] { 1f });

                Assert.That(returnScaler.localScale, Is.EqualTo(Vector3.one), "返回折角容器不应做几何缩放");
                Assert.That((float)expandProp.GetValue(combinedGraphic), Is.EqualTo(1.13f).Within(0.001f));
                Assert.That(underHintRt.anchoredPosition, Is.EqualTo(new Vector2(16f, -14f)), "底页返回文字应保持原位不动");
                Assert.That(underHintRt.localScale, Is.EqualTo(Vector3.one), "底页返回文字不应被几何缩放");
            }
            finally
            {
                for (int i = created.Count - 1; i >= 0; i--)
                {
                    if (created[i] != null) UnityEngine.Object.DestroyImmediate(created[i]);
                }
            }
        }

        [Test]
        public void BootDogEarGraphic_PeelExpand_ExpandsUnderpageAreaWithStationaryHalftoneDots()
        {
            Type dogEarType = Type.GetType("EachOneCoin.Gameplay.Boot.BootDogEarGraphic, Assembly-CSharp", true);
            Type cornerEnumType = dogEarType.GetNestedType("CornerPlacement", BindingFlags.Public);
            Type layerEnumType = dogEarType.GetNestedType("RenderLayerMode", BindingFlags.Public);
            MethodInfo configure = dogEarType.GetMethod("Configure", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo setPeelState = dogEarType.GetMethod("SetPeelState", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo populate = dogEarType.GetMethod("OnPopulateMesh", BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(VertexHelper) }, null);
            Assert.That(populate, Is.Not.Null);

            var go = new GameObject("TestDogEarMesh", typeof(RectTransform), typeof(CanvasRenderer));
            Mesh meshRest = new Mesh();
            Mesh meshExpanded = new Mesh();
            try
            {
                RectTransform rt = go.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(200f, 200f);

                Component dogEar = go.AddComponent(dogEarType);
                configure.Invoke(dogEar, new object[]
                {
                    Enum.Parse(cornerEnumType, "TopLeft"),
                    new Color(0.878f, 0.196f, 0.275f, 1f),
                    new Color(1f, 1f, 1f, 0.22f),
                    true,
                    0.72f,
                    Enum.Parse(layerEnumType, "UnderpageOnly")
                });

                setPeelState.Invoke(dogEar, new object[] { 1f, 0f });
                using (var vhRest = new VertexHelper())
                {
                    populate.Invoke(dogEar, new object[] { vhRest });
                    vhRest.FillMesh(meshRest);
                }

                setPeelState.Invoke(dogEar, new object[] { 1.25f, 1f });
                using (var vhExpanded = new VertexHelper())
                {
                    populate.Invoke(dogEar, new object[] { vhExpanded });
                    vhExpanded.FillMesh(meshExpanded);
                }

                Vector3[] vRest = meshRest.vertices;
                Vector3[] vExp = meshExpanded.vertices;
                Assert.That(vRest.Length, Is.GreaterThan(10));
                Assert.That(vExp.Length, Is.GreaterThan(vRest.Length), "区域扩大后应露出更多背景半调点阵");

                float legRest = vRest[1].x - vRest[0].x;
                float legExp = vExp[1].x - vExp[0].x;
                Assert.That(legExp, Is.EqualTo(legRest * 1.25f).Within(0.05f), "底页彩色三角边长应随区域扩大至 1.25x");

                // 收集展开后的所有点阵 (center, radius)，确认静止态每个点均保持原位与原半径
                var expandedDots = new List<Vector3>();
                for (int i = 3; i + 1 < vExp.Length; i += 7)
                {
                    float r = Vector2.Distance(vExp[i], vExp[i + 1]);
                    expandedDots.Add(new Vector3(vExp[i].x, vExp[i].y, r));
                }

                int checkedDots = 0;
                for (int i = 3; i + 1 < vRest.Length; i += 7)
                {
                    Vector2 c = vRest[i];
                    float r = Vector2.Distance(vRest[i], vRest[i + 1]);
                    bool matched = false;
                    for (int j = 0; j < expandedDots.Count; j++)
                    {
                        if (Vector2.Distance(c, new Vector2(expandedDots[j].x, expandedDots[j].y)) < 0.001f
                            && Mathf.Abs(r - expandedDots[j].z) < 0.001f)
                        {
                            matched = true;
                            break;
                        }
                    }
                    Assert.That(matched, Is.True, "既有半调点阵在悬停区域扩张时不得发生位移或半径缩放");
                    checkedDots++;
                }
                Assert.That(checkedDots, Is.GreaterThan(10));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(meshRest);
                UnityEngine.Object.DestroyImmediate(meshExpanded);
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
