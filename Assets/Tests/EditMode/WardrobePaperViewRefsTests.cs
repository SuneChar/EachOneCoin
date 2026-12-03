using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Tests.EditMode
{
    public sealed class WardrobePaperViewRefsTests
    {
        private readonly List<GameObject> createdObjects = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) UnityEngine.Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();
        }

        private GameObject Track(GameObject go)
        {
            createdObjects.Add(go);
            return go;
        }

        [Test]
        public void WardrobeUI_PrefersSerializedPaperViewRefs_WithoutNameLookup()
        {
            Type wardrobeType = Type.GetType("WardrobeUI, Assembly-CSharp", true);
            Type viewRefsType = Type.GetType("EachOneCoin.Gameplay.Boot.WardrobePaperViewRefs, Assembly-CSharp", true);
            Type tmpUguiType = Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro", true);

            GameObject root = Track(new GameObject("TestWardrobeHost"));
            GameObject panel = new GameObject("ArbitraryPanelName", typeof(RectTransform));
            panel.transform.SetParent(root.transform, false);

            // 刻意使用完全非标准节点名，验证 WardrobeUI 不再依赖 Find / FindDeepChild
            Image backdrop = new GameObject("CustomBg_X", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            backdrop.transform.SetParent(panel.transform, false);
            Component subtitle = new GameObject("CustomSub_X", typeof(RectTransform), tmpUguiType).GetComponent(tmpUguiType);
            subtitle.transform.SetParent(panel.transform, false);
            Component escHint = new GameObject("CustomEsc_X", typeof(RectTransform), tmpUguiType).GetComponent(tmpUguiType);
            escHint.transform.SetParent(panel.transform, false);
            Component secHeader = new GameObject("CustomSec_X", typeof(RectTransform), tmpUguiType).GetComponent(tmpUguiType);
            secHeader.transform.SetParent(panel.transform, false);
            Component pageText = new GameObject("CustomPage_X", typeof(RectTransform), tmpUguiType).GetComponent(tmpUguiType);
            pageText.transform.SetParent(panel.transform, false);

            var presetButtons = new Button[5];
            var presetBgs = new Image[5];
            var presetLabels = Array.CreateInstance(Type.GetType("TMPro.TMP_Text, Unity.TextMeshPro", true), 5);
            var presetBorders = new Image[5];
            var presetShadows = new Shadow[5];
            var presetTags = new Component[5];

            for (int i = 0; i < 5; i++)
            {
                var btnGo = new GameObject("Card_Custom_" + i, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Shadow));
                btnGo.transform.SetParent(panel.transform, false);
                presetButtons[i] = btnGo.GetComponent<Button>();
                presetBgs[i] = btnGo.GetComponent<Image>();
                presetShadows[i] = btnGo.GetComponent<Shadow>();

                var lbl = new GameObject("Lbl_Custom_" + i, typeof(RectTransform), tmpUguiType).GetComponent(tmpUguiType);
                lbl.transform.SetParent(btnGo.transform, false);
                presetLabels.SetValue(lbl, i);

                var border = new GameObject("Brd_Custom_" + i, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                border.transform.SetParent(btnGo.transform, false);
                presetBorders[i] = border;

                var tag = new GameObject("Tag_Custom_" + i, typeof(RectTransform), tmpUguiType).GetComponent(tmpUguiType);
                tag.transform.SetParent(btnGo.transform, false);
                presetTags[i] = tag;
            }

            Component viewRefs = panel.AddComponent(viewRefsType);
            var refsSo = new SerializedObject(viewRefs);
            refsSo.FindProperty("halftoneBackground").objectReferenceValue = backdrop;
            refsSo.FindProperty("headerSubtitleText").objectReferenceValue = subtitle;
            refsSo.FindProperty("escHintText").objectReferenceValue = escHint;
            refsSo.FindProperty("sectionHeaderText").objectReferenceValue = secHeader;
            refsSo.FindProperty("pageIndicatorText").objectReferenceValue = pageText;
            AssignArray(refsSo, "presetBorders", presetBorders);
            AssignArray(refsSo, "presetShadows", presetShadows);
            AssignArray(refsSo, "presetTagLabels", presetTags);
            refsSo.ApplyModifiedPropertiesWithoutUndo();

            Component wardrobe = root.AddComponent(wardrobeType);
            SetPrivateField(wardrobe, "panel", panel);
            SetPrivateField(wardrobe, "presetButtons", presetButtons);
            SetPrivateField(wardrobe, "presetBackgrounds", presetBgs);
            SetPrivateField(wardrobe, "presetLabels", presetLabels);

            wardrobeType.GetMethod("Open", BindingFlags.Public | BindingFlags.Instance).Invoke(wardrobe, new object[] { false });

            PropertyInfo textProp = tmpUguiType.GetProperty("text", BindingFlags.Public | BindingFlags.Instance);
            PropertyInfo colorProp = tmpUguiType.GetProperty("color", BindingFlags.Public | BindingFlags.Instance);

            // 即使全部节点改名，仍能精准写入页码、Esc 提示与卡片标签
            Assert.That((string)textProp.GetValue(pageText), Is.EqualTo("1 / 1"));
            Assert.That((string)textProp.GetValue(escHint), Does.Contain("翻回主界面"));
            Assert.That((string)textProp.GetValue(presetTags[0]), Does.Contain("SPORT CAP"));

            // 切换到暖金阵营（索引 3）时，副标与页码均切为炭黑高对比色
            wardrobeType.GetMethod("SelectPreviewColor", BindingFlags.Public | BindingFlags.Instance).Invoke(wardrobe, new object[] { 3 });
            Color goldSubColor = (Color)colorProp.GetValue(subtitle);
            Assert.That(goldSubColor.r + goldSubColor.g + goldSubColor.b, Is.LessThan(0.8f));
        }

        [Test]
        public void WardrobePrefab_AdditionalCostumesUseExclusiveStaticPreviews()
        {
            Type wardrobeType = Type.GetType("WardrobeUI, Assembly-CSharp", true);
            Type viewRefsType = Type.GetType("EachOneCoin.Gameplay.Boot.WardrobePaperViewRefs, Assembly-CSharp", true);
            Type catalogType = Type.GetType("EachOneCoin.Gameplay.CharacterAppearanceCatalog, Assembly-CSharp", true);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Boot/WardrobePanel.prefab");
            var catalog = AssetDatabase.LoadAssetAtPath("Assets/Data/Characters/Appearances/DefaultAppearanceCatalog.asset", catalogType);
            Assert.That(prefab, Is.Not.Null);
            GameObject panel = Track(UnityEngine.Object.Instantiate(prefab));
            Component refs = panel.GetComponent(viewRefsType);
            var bindings = new SerializedObject(refs).FindProperty("accessoryPreviews");
            Assert.That(bindings.arraySize, Is.EqualTo(7));
            var host = Track(new GameObject("WardrobeStaticPreviewTest"));
            Component wardrobe = host.AddComponent(wardrobeType);
            SetPrivateField(wardrobe, "catalog", catalog);
            SetPrivateField(wardrobe, "paperViewRefs", refs);
            var update = wardrobeType.GetMethod("UpdateAccessoryLayers", BindingFlags.Instance | BindingFlags.NonPublic);
            for (int i = 0; i < 7; i++)
            {
                SetPrivateField(wardrobe, "selectedIndex", i + 4);
                update.Invoke(wardrobe, new object[] { "Slot " + (i + 4) });
                for (int j = 0; j < 7; j++)
                {
                    var entry = bindings.GetArrayElementAtIndex(j);
                    Assert.That(entry.FindPropertyRelative("profile").objectReferenceValue, Is.Not.Null);
                    var image = (Image)entry.FindPropertyRelative("image").objectReferenceValue;
                    Assert.That(image, Is.Not.Null);
                    Assert.That(image.sprite, Is.Not.Null);
                    Assert.That(image.gameObject.activeSelf, Is.EqualTo(i == j));
                    if (j >= 5) Assert.That(image.rectTransform.localScale.x, Is.LessThan(0f));
                }
            }
            SetPrivateField(wardrobe, "selectedIndex", 0);
            update.Invoke(wardrobe, new object[] { "Slot 0" });
            for (int i = 0; i < 7; i++)
                Assert.That(((Image)bindings.GetArrayElementAtIndex(i).FindPropertyRelative("image").objectReferenceValue).gameObject.activeSelf, Is.False);
        }

        [Test]
        public void WardrobePlayerNameView_UsesSerializedThemeFields_WithoutNameLookup()
        {
            Type nameViewType = Type.GetType("WardrobePlayerNameView, Assembly-CSharp", true);
            Type inputFieldType = Type.GetType("TMPro.TMP_InputField, Unity.TextMeshPro", true);
            Type tmpUguiType = Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro", true);

            GameObject row = Track(new GameObject("CustomNameRow", typeof(RectTransform)));
            Component nameView = row.AddComponent(nameViewType);

            Component nameLabel = new GameObject("RenamedLabel", typeof(RectTransform), tmpUguiType).GetComponent(tmpUguiType);
            nameLabel.transform.SetParent(row.transform, false);

            GameObject inputGo = new GameObject("RenamedInput", typeof(RectTransform), typeof(Image));
            inputGo.transform.SetParent(row.transform, false);
            Image inputBg = inputGo.GetComponent<Image>();
            Component inputField = inputGo.AddComponent(inputFieldType);

            Image inputBorder = new GameObject("RenamedBorder", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            inputBorder.transform.SetParent(inputGo.transform, false);

            GameObject saveGo = new GameObject("RenamedSave", typeof(RectTransform), typeof(Image), typeof(Button));
            saveGo.transform.SetParent(row.transform, false);
            Image saveBg = saveGo.GetComponent<Image>();
            Button saveBtn = saveGo.GetComponent<Button>();
            Component saveLbl = new GameObject("RenamedSaveTxt", typeof(RectTransform), tmpUguiType).GetComponent(tmpUguiType);
            saveLbl.transform.SetParent(saveGo.transform, false);

            var so = new SerializedObject(nameView);
            so.FindProperty("playerNameInput").objectReferenceValue = inputField;
            so.FindProperty("savePlayerNameButton").objectReferenceValue = saveBtn;
            so.FindProperty("nameLabelText").objectReferenceValue = nameLabel;
            so.FindProperty("inputBgImage").objectReferenceValue = inputBg;
            so.FindProperty("inputBorderImage").objectReferenceValue = inputBorder;
            so.FindProperty("saveButtonBgImage").objectReferenceValue = saveBg;
            so.FindProperty("saveButtonLabelText").objectReferenceValue = saveLbl;
            so.ApplyModifiedPropertiesWithoutUndo();

            Color ink = new Color(0.122f, 0.133f, 0.157f, 1f);
            Color muted = new Color(0.122f, 0.133f, 0.157f, 0.72f);
            Color cardBg = new Color(0.122f, 0.133f, 0.157f, 0.08f);
            Color cardBorder = new Color(0.122f, 0.133f, 0.157f, 0.24f);
            Color paper = new Color(0.937f, 0.925f, 0.886f, 1f);

            nameViewType.GetMethod("ApplyPaperTheme", BindingFlags.Public | BindingFlags.Instance)
                .Invoke(nameView, new object[] { true, ink, muted, cardBg, cardBorder, paper });

            PropertyInfo colorProp = tmpUguiType.GetProperty("color", BindingFlags.Public | BindingFlags.Instance);
            Assert.That((Color)colorProp.GetValue(nameLabel), Is.EqualTo(muted));
            Assert.That(inputBg.color, Is.EqualTo(cardBg));
            Assert.That(inputBorder.color, Is.EqualTo(cardBorder));
            Assert.That(saveBg.color, Is.EqualTo(ink));
            Assert.That((Color)colorProp.GetValue(saveLbl), Is.EqualTo(paper));
        }

        [Test]
        public void BootSetupUtilities_SplitTypesExistAndPreservePublicEntryPoints()
        {
            Type facade = Type.GetType("EachOneCoin.Editor.BootMenuRedesignSetupUtility, Assembly-CSharp-Editor", true);
            Type common = Type.GetType("EachOneCoin.Editor.BootSetupCommon, Assembly-CSharp-Editor", true);
            Type mainUtil = Type.GetType("EachOneCoin.Editor.BootMainMenuSetupUtility, Assembly-CSharp-Editor", true);
            Type wardrobeUtil = Type.GetType("EachOneCoin.Editor.BootWardrobeSetupUtility, Assembly-CSharp-Editor", true);
            Type codexUtil = Type.GetType("EachOneCoin.Editor.BootCodexSetupUtility, Assembly-CSharp-Editor", true);

            Assert.That(facade.GetMethod("ApplyAll", BindingFlags.Public | BindingFlags.Static), Is.Not.Null);
            Assert.That(facade.GetMethod("OptimizeBootUiCanvasLayering", BindingFlags.Public | BindingFlags.Static), Is.Not.Null);
            Assert.That(facade.GetMethod("ApplyWardrobeHtmlRedesign", BindingFlags.Public | BindingFlags.Static), Is.Not.Null);

            Assert.That(common.GetMethod("ResolveBootFonts", BindingFlags.Public | BindingFlags.Static), Is.Not.Null);
            Assert.That(common.GetMethod("RejectIfPlaying", BindingFlags.Public | BindingFlags.Static), Is.Not.Null);
            Assert.That(mainUtil.GetMethod("UpdateStartPanelPrefab", BindingFlags.Public | BindingFlags.Static), Is.Not.Null);
            Assert.That(wardrobeUtil.GetMethod("UpdateWardrobePanelPrefab", BindingFlags.Public | BindingFlags.Static), Is.Not.Null);
            Assert.That(codexUtil.GetMethod("UpsertCodexPanelPrefab", BindingFlags.Public | BindingFlags.Static), Is.Not.Null);
        }

        private static void SetPrivateField(object target, string name, object value)
        {
            FieldInfo f = target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.That(f, Is.Not.Null, "Missing field: " + name);
            f.SetValue(target, value);
        }

        private static void AssignArray(SerializedObject so, string propName, UnityEngine.Object[] items)
        {
            SerializedProperty prop = so.FindProperty(propName);
            Assert.That(prop, Is.Not.Null, "Missing serialized array: " + propName);
            prop.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }
    }
}
