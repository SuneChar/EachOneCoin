using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Tests.EditMode
{
    public sealed class SecondaryUiModalContractTests
    {
        private const string SettingsPanelPrefabPath = "Assets/Prefabs/UI/Boot/SettingsPanel.prefab";
        private const string QuitConfirmPanelPrefabPath = "Assets/Prefabs/UI/Boot/QuitConfirmPanel.prefab";
        private const string KeyboardBindingsPanelPrefabPath = "Assets/Prefabs/UI/Common/KeyboardBindingsPanel.prefab";
        private const string ExpectedMenuPath = "EachOneCoin/Setup/MainMenu/Apply Phase 2 Modals (Settings + Quit + KeyBindings)";

        private static Type ResolveRuntimeType(string fullName)
        {
            return Type.GetType(fullName + ", Assembly-CSharp", true);
        }

        private static Type ResolveEditorType(string fullName)
        {
            return Type.GetType(fullName + ", Assembly-CSharp-Editor", true);
        }

        private static Type ResolveTmpTextType()
        {
            return Type.GetType("TMPro.TMP_Text, Unity.TextMeshPro", true);
        }

        private static Type ResolveTmpUguiType()
        {
            return Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro", true);
        }

        [Test]
        public void BootProportionalStageFitter_DefaultSafeAreaDisabled_PreservesCenteredBaseline()
        {
            Type fitterType = ResolveRuntimeType("EachOneCoin.Gameplay.Boot.BootProportionalStageFitter");
            Type fitModeType = ResolveRuntimeType("EachOneCoin.Gameplay.Boot.BootProportionalStageFitter+FitMode");

            GameObject parentGo = new GameObject("TestSafeAreaParent", typeof(RectTransform));
            GameObject stageGo = new GameObject("TestStageBox", typeof(RectTransform));
            try
            {
                RectTransform parentRt = parentGo.GetComponent<RectTransform>();
                parentRt.anchorMin = new Vector2(0.5f, 0.5f);
                parentRt.anchorMax = new Vector2(0.5f, 0.5f);
                parentRt.pivot = new Vector2(0.5f, 0.5f);
                parentRt.sizeDelta = new Vector2(1280f, 720f);

                RectTransform stageRt = stageGo.GetComponent<RectTransform>();
                stageRt.SetParent(parentRt, false);

                Component fitter = stageGo.AddComponent(fitterType);
                PropertyInfo applySafeAreaProp = fitterType.GetProperty("ApplySafeArea", BindingFlags.Public | BindingFlags.Instance);
                PropertyInfo currentScaleProp = fitterType.GetProperty("CurrentScale", BindingFlags.Public | BindingFlags.Instance);
                MethodInfo configureMethod = fitterType.GetMethod("Configure", BindingFlags.Public | BindingFlags.Instance);
                MethodInfo configureSafeAreaMethod = fitterType.GetMethod("ConfigureSafeArea", BindingFlags.Public | BindingFlags.Instance);

                Assert.That(applySafeAreaProp, Is.Not.Null);
                Assert.That(currentScaleProp, Is.Not.Null);
                Assert.That(configureMethod, Is.Not.Null);
                Assert.That(configureSafeAreaMethod, Is.Not.Null);

                Assert.That((bool)applySafeAreaProp.GetValue(fitter), Is.False, "默认必须关闭 applySafeArea 以保持主菜单/衣柜/图鉴基线零偏移");

                object stageBoxMode = Enum.Parse(fitModeType, "StageBox");
                configureMethod.Invoke(fitter, new object[] { stageBoxMode, new Vector2(1280f, 720f), 0.55f, 2.0f });

                Assert.That(stageRt.anchoredPosition.x, Is.EqualTo(0f).Within(0.001f));
                Assert.That(stageRt.anchoredPosition.y, Is.EqualTo(0f).Within(0.001f));
                Assert.That(stageRt.sizeDelta.x, Is.EqualTo(1280f).Within(0.001f));
                Assert.That(stageRt.sizeDelta.y, Is.EqualTo(720f).Within(0.001f));
                Assert.That((float)currentScaleProp.GetValue(fitter), Is.EqualTo(1f).Within(0.001f));

                configureSafeAreaMethod.Invoke(fitter, new object[] { true });
                Assert.That((bool)applySafeAreaProp.GetValue(fitter), Is.True);

                configureSafeAreaMethod.Invoke(fitter, new object[] { false });
                Assert.That((bool)applySafeAreaProp.GetValue(fitter), Is.False);
                Assert.That(stageRt.anchoredPosition.x, Is.EqualTo(0f).Within(0.001f));
                Assert.That(stageRt.anchoredPosition.y, Is.EqualTo(0f).Within(0.001f));
            }
            finally
            {
                if (stageGo != null) UnityEngine.Object.DestroyImmediate(stageGo);
                if (parentGo != null) UnityEngine.Object.DestroyImmediate(parentGo);
            }
        }

        [Test]
        public void BootProportionalStageFitter_ComputeSafeAreaInsets_HandlesAsymmetricAndInvalidInputs()
        {
            Type fitterType = ResolveRuntimeType("EachOneCoin.Gameplay.Boot.BootProportionalStageFitter");
            MethodInfo computeMethod = fitterType.GetMethod("ComputeSafeAreaInsets", BindingFlags.Public | BindingFlags.Static);
            Assert.That(computeMethod, Is.Not.Null);

            // 非对称安全区：左 5%、右 10%、下 5%、上 10%
            object[] asymArgs =
            {
                new Vector2(1280f, 720f),
                new Rect(128f, 72f, 2176f, 1224f),
                2560f,
                1440f,
                0f, 0f, 0f, 0f
            };
            computeMethod.Invoke(null, asymArgs);
            Assert.That((float)asymArgs[4], Is.EqualTo(64f).Within(0.01f), "insetLeft");
            Assert.That((float)asymArgs[5], Is.EqualTo(128f).Within(0.01f), "insetRight");
            Assert.That((float)asymArgs[6], Is.EqualTo(36f).Within(0.01f), "insetBottom");
            Assert.That((float)asymArgs[7], Is.EqualTo(72f).Within(0.01f), "insetTop");

            // 满屏安全区：四边内缩均为 0
            object[] fullArgs =
            {
                new Vector2(1280f, 720f),
                new Rect(0f, 0f, 1920f, 1080f),
                1920f,
                1080f,
                0f, 0f, 0f, 0f
            };
            computeMethod.Invoke(null, fullArgs);
            Assert.That((float)fullArgs[4], Is.EqualTo(0f).Within(0.001f));
            Assert.That((float)fullArgs[5], Is.EqualTo(0f).Within(0.001f));
            Assert.That((float)fullArgs[6], Is.EqualTo(0f).Within(0.001f));
            Assert.That((float)fullArgs[7], Is.EqualTo(0f).Within(0.001f));

            // 零尺寸屏幕或越界退化 safeArea：必须安全归零
            Rect[] invalidRects =
            {
                Rect.zero,
                new Rect(2000f, 0f, 100f, 100f),
                new Rect(0f, 0f, -10f, 100f)
            };
            for (int i = 0; i < invalidRects.Length; i++)
            {
                object[] invalidArgs =
                {
                    new Vector2(1280f, 720f),
                    invalidRects[i],
                    1920f,
                    1080f,
                    0f, 0f, 0f, 0f
                };
                computeMethod.Invoke(null, invalidArgs);
                Assert.That((float)invalidArgs[4], Is.EqualTo(0f).Within(0.001f));
                Assert.That((float)invalidArgs[5], Is.EqualTo(0f).Within(0.001f));
                Assert.That((float)invalidArgs[6], Is.EqualTo(0f).Within(0.001f));
                Assert.That((float)invalidArgs[7], Is.EqualTo(0f).Within(0.001f));
            }

            object[] zeroScreenArgs =
            {
                new Vector2(1280f, 720f),
                new Rect(10f, 10f, 100f, 100f),
                0f,
                1080f,
                0f, 0f, 0f, 0f
            };
            computeMethod.Invoke(null, zeroScreenArgs);
            Assert.That((float)zeroScreenArgs[4], Is.EqualTo(0f).Within(0.001f));
            Assert.That((float)zeroScreenArgs[5], Is.EqualTo(0f).Within(0.001f));
            Assert.That((float)zeroScreenArgs[6], Is.EqualTo(0f).Within(0.001f));
            Assert.That((float)zeroScreenArgs[7], Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void PlayerHistorySettingsView_DecoupledViaIBootHistoryHost_WithSingleInitializeOverload()
        {
            Type historyViewType = ResolveRuntimeType("EachOneCoin.Gameplay.Boot.PlayerHistorySettingsView");
            Type historyHostType = ResolveRuntimeType("EachOneCoin.Gameplay.Boot.IBootHistoryHost");
            Type bootMenuType = ResolveRuntimeType("BootMenu");
            Type bootPageType = ResolveRuntimeType("EachOneCoin.Gameplay.Boot.BootMenuPage");

            Assert.That(historyHostType.IsInterface, Is.True);
            Assert.That(historyHostType.IsAssignableFrom(bootMenuType), Is.True, "BootMenu 必须实现 IBootHistoryHost");

            PropertyInfo currentPageProp = historyHostType.GetProperty("CurrentPage");
            PropertyInfo usingGamepadProp = historyHostType.GetProperty("UsingGamepad");
            MethodInfo refreshMethod = historyHostType.GetMethod("RefreshHistoryNavigation", Type.EmptyTypes);
            Assert.That(currentPageProp, Is.Not.Null);
            Assert.That(currentPageProp.PropertyType, Is.EqualTo(bootPageType));
            Assert.That(usingGamepadProp, Is.Not.Null);
            Assert.That(usingGamepadProp.PropertyType, Is.EqualTo(typeof(bool)));
            Assert.That(refreshMethod, Is.Not.Null);

            const BindingFlags allInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            FieldInfo[] fields = historyViewType.GetFields(allInstance);
            for (int i = 0; i < fields.Length; i++)
            {
                Assert.That(fields[i].FieldType, Is.Not.EqualTo(bootMenuType),
                    "PlayerHistorySettingsView 不得反向持有 BootMenu 具体字段: " + fields[i].Name);
            }

            FieldInfo ownerField = historyViewType.GetField("owner", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(ownerField, Is.Not.Null);
            Assert.That(ownerField.FieldType, Is.EqualTo(historyHostType));

            MethodInfo[] allInitOverloads = Array.FindAll(
                historyViewType.GetMethods(allInstance | BindingFlags.DeclaredOnly),
                m => m.Name == "Initialize");
            Assert.That(allInitOverloads.Length, Is.EqualTo(1), "Initialize 必须保持单一重载以避免反射歧义");

            MethodInfo singleInit = historyViewType.GetMethod("Initialize", BindingFlags.Public | BindingFlags.Instance);
            Assert.That(singleInit, Is.Not.Null);
            ParameterInfo[] parameters = singleInit.GetParameters();
            Assert.That(parameters.Length, Is.EqualTo(1));
            Assert.That(parameters[0].ParameterType, Is.EqualTo(historyHostType));

            AssertSerializedFieldType(historyViewType, "normalStatusColor", typeof(Color));
            AssertSerializedFieldType(historyViewType, "errorStatusColor", typeof(Color));
        }

        [Test]
        public void SecondaryModalViewRefs_AndKeyboardBindingsPanel_ExposeOptionalPaperRefsContract()
        {
            Type modalRefsType = ResolveRuntimeType("EachOneCoin.Gameplay.UI.LetterpressModalViewRefs");
            Type kbPaperRefsType = ResolveRuntimeType("EachOneCoin.Gameplay.KeyboardBindingsPaperViewRefs");
            Type kbPanelType = ResolveRuntimeType("EachOneCoin.Gameplay.KeyboardBindingsPanel");
            Type fitterType = ResolveRuntimeType("EachOneCoin.Gameplay.Boot.BootProportionalStageFitter");
            Type tmpTextType = ResolveTmpTextType();
            Type tmpUguiType = ResolveTmpUguiType();

            Assert.That(typeof(MonoBehaviour).IsAssignableFrom(modalRefsType), Is.True);
            AssertSerializedFieldAndProperty(modalRefsType, "scrimImage", "ScrimImage", typeof(Image));
            AssertSerializedFieldAndProperty(modalRefsType, "stageBox", "StageBox", typeof(RectTransform));
            AssertSerializedFieldAndProperty(modalRefsType, "stageFitter", "StageFitter", fitterType);
            AssertSerializedFieldAndProperty(modalRefsType, "cardRoot", "CardRoot", typeof(RectTransform));
            AssertSerializedFieldAndProperty(modalRefsType, "cardShadowImage", "CardShadowImage", typeof(Image));
            AssertSerializedFieldAndProperty(modalRefsType, "cardBackgroundImage", "CardBackgroundImage", typeof(Image));
            AssertSerializedFieldAndProperty(modalRefsType, "cardOutlineImage", "CardOutlineImage", typeof(Image));
            AssertSerializedFieldAndProperty(modalRefsType, "topAccentStrip", "TopAccentStrip", typeof(Image));
            AssertSerializedFieldAndProperty(modalRefsType, "bottomRightCornerFold", "BottomRightCornerFold", typeof(Image));
            AssertSerializedFieldAndProperty(modalRefsType, "titleText", "TitleText", tmpTextType);
            AssertSerializedFieldAndProperty(modalRefsType, "statusStampText", "StatusStampText", tmpTextType);

            Assert.That(typeof(MonoBehaviour).IsAssignableFrom(kbPaperRefsType), Is.True);
            AssertSerializedFieldAndProperty(kbPaperRefsType, "bindingRowBackgrounds", "BindingRowBackgrounds", typeof(Image[]));
            AssertSerializedFieldAndProperty(kbPaperRefsType, "bindingRowLabels", "BindingRowLabels", tmpTextType.MakeArrayType());
            AssertSerializedFieldAndProperty(kbPaperRefsType, "deviceTabUnderline", "DeviceTabUnderline", typeof(Image));
            AssertSerializedFieldAndProperty(kbPaperRefsType, "normalKeycapColor", "NormalKeycapColor", typeof(Color));
            AssertSerializedFieldAndProperty(kbPaperRefsType, "capturingKeycapColor", "CapturingKeycapColor", typeof(Color));
            AssertSerializedFieldAndProperty(kbPaperRefsType, "normalTextColor", "NormalTextColor", typeof(Color));
            AssertSerializedFieldAndProperty(kbPaperRefsType, "capturingTextColor", "CapturingTextColor", typeof(Color));
            AssertSerializedFieldAndProperty(kbPaperRefsType, "normalMessageColor", "NormalMessageColor", typeof(Color));
            AssertSerializedFieldAndProperty(kbPaperRefsType, "successMessageColor", "SuccessMessageColor", typeof(Color));
            AssertSerializedFieldAndProperty(kbPaperRefsType, "errorMessageColor", "ErrorMessageColor", typeof(Color));

            AssertSerializedFieldType(kbPanelType, "paperRefs", kbPaperRefsType);

            MethodInfo applyRowStates = kbPaperRefsType.GetMethod("ApplyRowStates", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo applyMsgTone = kbPaperRefsType.GetMethod("ApplyMessageTone", BindingFlags.Public | BindingFlags.Instance);
            Assert.That(applyRowStates, Is.Not.Null);
            Assert.That(applyMsgTone, Is.Not.Null);

            GameObject host = new GameObject("TestKbPaperRefs", typeof(RectTransform));
            try
            {
                Component refs = host.AddComponent(kbPaperRefsType);
                Image[] bgs = new Image[2];
                Array labels = Array.CreateInstance(tmpTextType, 2);
                for (int i = 0; i < 2; i++)
                {
                    GameObject rowGo = new GameObject("Row" + i, typeof(RectTransform), typeof(Image));
                    rowGo.transform.SetParent(host.transform, false);
                    bgs[i] = rowGo.GetComponent<Image>();
                    GameObject lblGo = new GameObject("Lbl" + i, typeof(RectTransform), tmpUguiType);
                    lblGo.transform.SetParent(rowGo.transform, false);
                    labels.SetValue(lblGo.GetComponent(tmpUguiType), i);
                }

                GameObject msgGo = new GameObject("Msg", typeof(RectTransform), tmpUguiType);
                msgGo.transform.SetParent(host.transform, false);
                Component msgTmp = msgGo.GetComponent(tmpUguiType);

                var so = new SerializedObject(refs);
                SerializedProperty bgProp = so.FindProperty("bindingRowBackgrounds");
                bgProp.arraySize = 2;
                bgProp.GetArrayElementAtIndex(0).objectReferenceValue = bgs[0];
                bgProp.GetArrayElementAtIndex(1).objectReferenceValue = bgs[1];
                SerializedProperty lblProp = so.FindProperty("bindingRowLabels");
                lblProp.arraySize = 2;
                lblProp.GetArrayElementAtIndex(0).objectReferenceValue = (UnityEngine.Object)labels.GetValue(0);
                lblProp.GetArrayElementAtIndex(1).objectReferenceValue = (UnityEngine.Object)labels.GetValue(1);
                so.ApplyModifiedPropertiesWithoutUndo();

                Color normalBg = (Color)kbPaperRefsType.GetProperty("NormalKeycapColor").GetValue(refs);
                Color capBg = (Color)kbPaperRefsType.GetProperty("CapturingKeycapColor").GetValue(refs);
                Color errCol = (Color)kbPaperRefsType.GetProperty("ErrorMessageColor").GetValue(refs);
                Color okCol = (Color)kbPaperRefsType.GetProperty("SuccessMessageColor").GetValue(refs);
                Color normCol = (Color)kbPaperRefsType.GetProperty("NormalMessageColor").GetValue(refs);

                applyRowStates.Invoke(refs, new object[] { 1, 2 });
                Assert.That(bgs[0].color, Is.EqualTo(normalBg));
                Assert.That(bgs[1].color, Is.EqualTo(capBg));

                applyRowStates.Invoke(refs, new object[] { -1, 2 });
                Assert.That(bgs[1].color, Is.EqualTo(normalBg));

                PropertyInfo tmpColorProp = tmpTextType.GetProperty("color", BindingFlags.Public | BindingFlags.Instance);
                applyMsgTone.Invoke(refs, new object[] { msgTmp, true, false });
                Assert.That((Color)tmpColorProp.GetValue(msgTmp), Is.EqualTo(errCol));
                applyMsgTone.Invoke(refs, new object[] { msgTmp, false, true });
                Assert.That((Color)tmpColorProp.GetValue(msgTmp), Is.EqualTo(okCol));
                applyMsgTone.Invoke(refs, new object[] { msgTmp, false, false });
                Assert.That((Color)tmpColorProp.GetValue(msgTmp), Is.EqualTo(normCol));
                Assert.DoesNotThrow(() => applyMsgTone.Invoke(refs, new object[] { null, true, false }));
            }
            finally
            {
                if (host != null) UnityEngine.Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void BootSetupCommon_SoDir_UsesCanonicalAssetsDataBootPath()
        {
            Type commonType = ResolveEditorType("EachOneCoin.Editor.BootSetupCommon");
            const BindingFlags constFlags = BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy;

            FieldInfo soDirField = commonType.GetField("SoDir", constFlags);
            FieldInfo achField = commonType.GetField("AchievementCatalogPath", constFlags);
            FieldInfo codexField = commonType.GetField("CodexCatalogPath", constFlags);
            FieldInfo themeField = commonType.GetField("ThemeConfigPath", constFlags);

            Assert.That(soDirField, Is.Not.Null);
            Assert.That((string)soDirField.GetValue(null), Is.EqualTo("Assets/Data/Boot"));
            Assert.That((string)achField.GetValue(null), Is.EqualTo("Assets/Data/Boot/AchievementCatalog.asset"));
            Assert.That((string)codexField.GetValue(null), Is.EqualTo("Assets/Data/Boot/CodexCatalog.asset"));
            Assert.That((string)themeField.GetValue(null), Is.EqualTo("Assets/Data/Boot/BootMenuThemeConfig.asset"));
            Assert.That(AssetDatabase.IsValidFolder("Assets/Data/Boot"), Is.True);
        }

        [Test]
        public void SecondaryModalsSetupUtility_ExposesExpectedMenuPathAndMethods()
        {
            Type utilityType = ResolveEditorType("EachOneCoin.Editor.BootSecondaryModalsSetupUtility");
            Type paperKitType = ResolveEditorType("EachOneCoin.Editor.UiPaperKitCommon");

            FieldInfo menuPathField = utilityType.GetField("MenuPath", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
            Assert.That(menuPathField, Is.Not.Null);
            Assert.That((string)menuPathField.GetValue(null), Is.EqualTo(ExpectedMenuPath));

            MethodInfo applyAll = utilityType.GetMethod("ApplyAllPhase2Modals", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
            Assert.That(applyAll, Is.Not.Null);
            MenuItem menuAttr = Attribute.GetCustomAttribute(applyAll, typeof(MenuItem)) as MenuItem;
            Assert.That(menuAttr, Is.Not.Null, "ApplyAllPhase2Modals 必须挂载 [MenuItem]");
            Assert.That(menuAttr.menuItem, Is.EqualTo(ExpectedMenuPath));

            Assert.That(utilityType.GetMethod("ApplyBootSettingsPanel", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null), Is.Not.Null);
            Assert.That(utilityType.GetMethod("ApplyBootQuitConfirmPanel", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null), Is.Not.Null);
            Assert.That(utilityType.GetMethod("ApplyKeyboardBindingsPanel", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null), Is.Not.Null);
            Assert.That(utilityType.GetMethod("UpdateSettingsPanelPrefab", BindingFlags.Public | BindingFlags.Static), Is.Not.Null);
            Assert.That(utilityType.GetMethod("UpdateQuitConfirmPanelPrefab", BindingFlags.Public | BindingFlags.Static), Is.Not.Null);
            Assert.That(utilityType.GetMethod("UpdateKeyboardBindingsPanelPrefab", BindingFlags.Public | BindingFlags.Static), Is.Not.Null);

            Assert.That(paperKitType.GetMethod("EnsurePaperKitSprites", BindingFlags.Public | BindingFlags.Static), Is.Not.Null);
            Assert.That(paperKitType.GetMethod("EnsureLetterpressModalShell", BindingFlags.Public | BindingFlags.Static), Is.Not.Null);
            Assert.That(paperKitType.GetMethod("StylePaperToggle", BindingFlags.Public | BindingFlags.Static), Is.Not.Null);
            Assert.That(paperKitType.GetMethod("StylePaperDropdown", BindingFlags.Public | BindingFlags.Static), Is.Not.Null);
            Assert.That(paperKitType.GetMethod("StylePaperSlider", BindingFlags.Public | BindingFlags.Static), Is.Not.Null);
        }

        [Test]
        public void Phase2ModalPrefabs_PreserveCoreBindingsInactiveRootsAndOptionalPaperShell()
        {
            Type modalRefsType = ResolveRuntimeType("EachOneCoin.Gameplay.UI.LetterpressModalViewRefs");
            Type fitterType = ResolveRuntimeType("EachOneCoin.Gameplay.Boot.BootProportionalStageFitter");
            Type displayViewType = ResolveRuntimeType("EachOneCoin.Gameplay.DisplaySettingsView");
            Type aimAssistViewType = ResolveRuntimeType("EachOneCoin.Gameplay.AimAssistSettingsView");
            Type historyViewType = ResolveRuntimeType("EachOneCoin.Gameplay.Boot.PlayerHistorySettingsView");
            Type kbPanelType = ResolveRuntimeType("EachOneCoin.Gameplay.KeyboardBindingsPanel");
            Type kbPaperRefsType = ResolveRuntimeType("EachOneCoin.Gameplay.KeyboardBindingsPaperViewRefs");

            // 1. SettingsPanel.prefab
            GameObject settingsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SettingsPanelPrefabPath);
            Assert.That(settingsPrefab, Is.Not.Null, SettingsPanelPrefabPath);
            Assert.That(settingsPrefab.activeSelf, Is.False, "SettingsPanel 根必须保持 inactive");

            Component displayView = settingsPrefab.GetComponent(displayViewType);
            Assert.That(displayView, Is.Not.Null, "SettingsPanel 必须保留 DisplaySettingsView");
            var displaySo = new SerializedObject(displayView);
            Assert.That(displaySo.FindProperty("fullScreenToggle").objectReferenceValue, Is.Not.Null);
            UnityEngine.Object fpsDropdown = displaySo.FindProperty("frameRateDropdown").objectReferenceValue;
            UnityEngine.Object resDropdown = displaySo.FindProperty("resolutionDropdown").objectReferenceValue;
            AssertDropdownBindings(fpsDropdown, "frameRateDropdown");
            AssertDropdownBindings(resDropdown, "resolutionDropdown");

            Component aimAssistView = settingsPrefab.GetComponentInChildren(aimAssistViewType, true);
            Assert.That(aimAssistView, Is.Not.Null, "SettingsPanel 必须保留 AimAssistSettingsView");
            UnityEngine.Object aimDropdown = aimAssistView.GetComponent(Type.GetType("TMPro.TMP_Dropdown, Unity.TextMeshPro", true));
            AssertDropdownBindings(aimDropdown, "AimAssistDropdown");

            Component historyView = settingsPrefab.GetComponent(historyViewType);
            Assert.That(historyView, Is.Not.Null, "SettingsPanel 必须保留 PlayerHistorySettingsView");
            var historySo = new SerializedObject(historyView);
            Assert.That(historySo.FindProperty("clearButton").objectReferenceValue, Is.Not.Null);
            GameObject confirmPanel = historySo.FindProperty("confirmationPanel").objectReferenceValue as GameObject;
            Assert.That(confirmPanel, Is.Not.Null, "PlayerHistorySettingsView.confirmationPanel 不得为空");
            Assert.That(confirmPanel.activeSelf, Is.False, "HistoryConfirmation 初始必须保持 inactive");
            Assert.That(historySo.FindProperty("cancelButton").objectReferenceValue, Is.Not.Null);
            Assert.That(historySo.FindProperty("confirmButton").objectReferenceValue, Is.Not.Null);
            Assert.That(historySo.FindProperty("statusText").objectReferenceValue, Is.Not.Null);

            Component settingsPaperRefs = settingsPrefab.GetComponent(modalRefsType);
            if (settingsPaperRefs != null)
            {
                AssertModalPaperShell(settingsPaperRefs, modalRefsType, fitterType, "SettingsPanel");
                AssertDropdownTemplateInactive(fpsDropdown, "SettingsPanel/FrameRateDropdown");
                AssertDropdownTemplateInactive(resDropdown, "SettingsPanel/ResolutionDropdown");
                AssertDropdownTemplateInactive(aimDropdown, "SettingsPanel/AimAssistDropdown");

                Component confirmPaperRefs = confirmPanel.GetComponent(modalRefsType);
                Assert.That(confirmPaperRefs, Is.Not.Null, "HistoryConfirmation 已装配时必须挂载 LetterpressModalViewRefs");
                AssertModalPaperShell(confirmPaperRefs, modalRefsType, fitterType, "SettingsPanel/HistoryConfirmation");

                // Patch-1 校验：ConfirmStageBox 与 Card 分离，Card 对齐 HTML .lp-confirm (440x240)
                var stageBox = (RectTransform)modalRefsType.GetProperty("StageBox").GetValue(confirmPaperRefs);
                var cardRoot = (RectTransform)modalRefsType.GetProperty("CardRoot").GetValue(confirmPaperRefs);
                Assert.That(cardRoot, Is.Not.EqualTo(stageBox), "Patch-1: StageBox 不得直接挂在 Card 本体上");
                Assert.That(cardRoot.IsChildOf(stageBox), Is.True, "Patch-1: Card 必须位于 ConfirmStageBox 下");
                Assert.That(cardRoot.sizeDelta.x, Is.EqualTo(440f).Within(0.5f));
                Assert.That(cardRoot.sizeDelta.y, Is.EqualTo(240f).Within(0.5f));
            }

            // 2. QuitConfirmPanel.prefab
            GameObject quitPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(QuitConfirmPanelPrefabPath);
            Assert.That(quitPrefab, Is.Not.Null, QuitConfirmPanelPrefabPath);
            Assert.That(quitPrefab.activeSelf, Is.False, "QuitConfirmPanel 根必须保持 inactive");
            Assert.That(FindChildByName(quitPrefab.transform, "Title"), Is.Not.Null);
            Assert.That(FindChildByName(quitPrefab.transform, "CancelButton"), Is.Not.Null);
            Assert.That(FindChildByName(quitPrefab.transform, "ConfirmButton"), Is.Not.Null);

            Component quitPaperRefs = quitPrefab.GetComponent(modalRefsType);
            if (quitPaperRefs != null)
            {
                AssertModalPaperShell(quitPaperRefs, modalRefsType, fitterType, "QuitConfirmPanel");
            }

            // 3. KeyboardBindingsPanel.prefab
            GameObject kbPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(KeyboardBindingsPanelPrefabPath);
            Assert.That(kbPrefab, Is.Not.Null, KeyboardBindingsPanelPrefabPath);
            Assert.That(kbPrefab.activeSelf, Is.False, "KeyboardBindingsPanel 根必须保持 inactive");

            Component kbPanel = kbPrefab.GetComponent(kbPanelType);
            Assert.That(kbPanel, Is.Not.Null, "KeyboardBindingsPanel 必须保留 KeyboardBindingsPanel 组件");
            var kbSo = new SerializedObject(kbPanel);
            string[] rowArrays = { "bindingButtons", "bindingLabels" };
            for (int a = 0; a < rowArrays.Length; a++)
            {
                SerializedProperty arr = kbSo.FindProperty(rowArrays[a]);
                Assert.That(arr, Is.Not.Null);
                Assert.That(arr.arraySize, Is.EqualTo(9), rowArrays[a]);
                for (int i = 0; i < 9; i++)
                {
                    Assert.That(arr.GetArrayElementAtIndex(i).objectReferenceValue, Is.Not.Null, rowArrays[a] + "[" + i + "]");
                }
            }
            string[] singleProps = { "message", "resetButton", "closeButton", "deviceButton", "title" };
            for (int i = 0; i < singleProps.Length; i++)
            {
                Assert.That(kbSo.FindProperty(singleProps[i]).objectReferenceValue, Is.Not.Null, singleProps[i]);
            }

            Component kbModalRefs = kbPrefab.GetComponent(modalRefsType);
            if (kbModalRefs != null)
            {
                AssertModalPaperShell(kbModalRefs, modalRefsType, fitterType, "KeyboardBindingsPanel");

                UnityEngine.Object kbPaperRefsObj = kbSo.FindProperty("paperRefs").objectReferenceValue;
                Assert.That(kbPaperRefsObj, Is.Not.Null, "KeyboardBindingsPanel.paperRefs 不得为空");
                Assert.That(kbPaperRefsType.IsInstanceOfType(kbPaperRefsObj), Is.True);

                var kbPaperSo = new SerializedObject(kbPaperRefsObj);
                SerializedProperty rowBgs = kbPaperSo.FindProperty("bindingRowBackgrounds");
                SerializedProperty rowLbls = kbPaperSo.FindProperty("bindingRowLabels");
                Assert.That(rowBgs.arraySize, Is.EqualTo(9), "bindingRowBackgrounds 必须为 9 行");
                Assert.That(rowLbls.arraySize, Is.EqualTo(9), "bindingRowLabels 必须为 9 行");
                for (int i = 0; i < 9; i++)
                {
                    Assert.That(rowBgs.GetArrayElementAtIndex(i).objectReferenceValue as Image, Is.Not.Null, "bindingRowBackgrounds[" + i + "]");
                    Assert.That(rowLbls.GetArrayElementAtIndex(i).objectReferenceValue, Is.Not.Null, "bindingRowLabels[" + i + "]");
                }
                Assert.That(kbPaperSo.FindProperty("deviceTabUnderline").objectReferenceValue as Image, Is.Not.Null, "deviceTabUnderline");
            }
        }

        private static void AssertSerializedFieldType(Type ownerType, string fieldName, Type expectedType)
        {
            FieldInfo field = ownerType.GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, ownerType.Name + " 缺少字段 " + fieldName);
            Assert.That(field.FieldType, Is.EqualTo(expectedType), ownerType.Name + "." + fieldName + " 类型不匹配");
            if (!field.IsPublic)
            {
                Assert.That(Attribute.IsDefined(field, typeof(SerializeField)), Is.True,
                    ownerType.Name + "." + fieldName + " 必须标记 [SerializeField]");
            }
        }

        private static void AssertSerializedFieldAndProperty(Type ownerType, string fieldName, string propertyName, Type expectedType)
        {
            AssertSerializedFieldType(ownerType, fieldName, expectedType);
            PropertyInfo prop = ownerType.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
            Assert.That(prop, Is.Not.Null, ownerType.Name + " 缺少公开属性 " + propertyName);
            Assert.That(prop.PropertyType, Is.EqualTo(expectedType), ownerType.Name + "." + propertyName + " 属性类型不匹配");
        }

        private static void AssertDropdownBindings(UnityEngine.Object dropdown, string label)
        {
            Assert.That(dropdown, Is.Not.Null, label + " 不得为空");
            var so = new SerializedObject(dropdown);
            Assert.That(so.FindProperty("m_Template").objectReferenceValue, Is.Not.Null, label + ".m_Template");
            Assert.That(so.FindProperty("m_CaptionText").objectReferenceValue, Is.Not.Null, label + ".m_CaptionText");
            Assert.That(so.FindProperty("m_ItemText").objectReferenceValue, Is.Not.Null, label + ".m_ItemText");
        }

        private static void AssertDropdownTemplateInactive(UnityEngine.Object dropdown, string label)
        {
            var so = new SerializedObject(dropdown);
            var template = so.FindProperty("m_Template").objectReferenceValue as Component;
            Assert.That(template, Is.Not.Null, label + ".m_Template");
            Assert.That(template.gameObject.activeSelf, Is.False, label + " 的 Template 必须保持 inactive");
        }

        private static void AssertModalPaperShell(Component modalRefs, Type modalRefsType, Type fitterType, string context)
        {
            Assert.That(modalRefsType.GetProperty("ScrimImage").GetValue(modalRefs), Is.Not.Null, context + ".ScrimImage");
            var stageBox = modalRefsType.GetProperty("StageBox").GetValue(modalRefs) as RectTransform;
            Assert.That(stageBox, Is.Not.Null, context + ".StageBox");

            var stageFitter = modalRefsType.GetProperty("StageFitter").GetValue(modalRefs) as Component;
            Assert.That(stageFitter, Is.Not.Null, context + ".StageFitter");
            Assert.That((bool)fitterType.GetProperty("ApplySafeArea").GetValue(stageFitter), Is.True,
                context + ".StageFitter.ApplySafeArea 必须为 true");

            Assert.That(modalRefsType.GetProperty("CardRoot").GetValue(modalRefs), Is.Not.Null, context + ".CardRoot");
            Assert.That(modalRefsType.GetProperty("CardShadowImage").GetValue(modalRefs), Is.Not.Null, context + ".CardShadowImage");
            Assert.That(modalRefsType.GetProperty("CardBackgroundImage").GetValue(modalRefs), Is.Not.Null, context + ".CardBackgroundImage");
            Assert.That(modalRefsType.GetProperty("CardOutlineImage").GetValue(modalRefs), Is.Not.Null, context + ".CardOutlineImage");
            Assert.That(modalRefsType.GetProperty("TopAccentStrip").GetValue(modalRefs), Is.Not.Null, context + ".TopAccentStrip");
            Assert.That(modalRefsType.GetProperty("BottomRightCornerFold").GetValue(modalRefs), Is.Not.Null, context + ".BottomRightCornerFold");
        }

        private static Transform FindChildByName(Transform parent, string targetName)
        {
            if (parent == null) return null;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name == targetName) return child;
                Transform found = FindChildByName(child, targetName);
                if (found != null) return found;
            }
            return null;
        }
    }
}
