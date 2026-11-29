#if UNITY_EDITOR
using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Editor
{
    public static class WardrobePlayerNameSetupUtility
    {
        private const string WardrobePanelPrefabPath = "Assets/Prefabs/UI/Boot/WardrobePanel.prefab";
        private const string FontAssetPath = "Assets/Media/Font/SMILEYSANS-OBLIQUE SDF.asset";

        private static readonly Color ButtonBlue = new Color(0.19f, 0.46f, 0.62f, 1f);
        private static readonly Color InputBgDark = new Color(0.08f, 0.12f, 0.18f, 0.96f);
        private static readonly Color PlaceholderColor = new Color(0.62f, 0.70f, 0.78f, 0.85f);

        [MenuItem("EachOneCoin/Setup/Apply Wardrobe Player Name Input")]
        public static void RunSetup()
        {
            RunSetupInternal();
        }

        internal static bool RunSetupInternal()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[WardrobePlayerNameSetup] Cannot run setup while Unity is in Play Mode. Please exit Play Mode first.");
                if (!Application.isBatchMode)
                {
                    EditorUtility.DisplayDialog("无法在运行模式下装配资产", "请先退出 Unity Play Mode，再执行配装页面昵称控件装配。", "确定");
                }
                return false;
            }

            try
            {
                TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
                if (font == null)
                    throw new InvalidOperationException("Missing required TMP font asset at: " + FontAssetPath);

                UpdateWardrobePanelPrefab(font);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                Debug.Log("[WardrobePlayerNameSetup] Completed Prefab-only WardrobePanel player name input setup (BootScene.unity untouched).");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError("[WardrobePlayerNameSetup] Setup failed: " + ex);
                throw;
            }
        }

        private static void UpdateWardrobePanelPrefab(TMP_FontAsset font)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(WardrobePanelPrefabPath);
            if (root == null)
                throw new InvalidOperationException("Missing WardrobePanel prefab at: " + WardrobePanelPrefabPath);

            try
            {
                RectTransform row = EnsureRect(root.transform, "PlayerNameRow");
                ConfigureCenteredRect(row, new Vector2(0f, 330f), new Vector2(680f, 44f));

                // 1. NameLabel
                RectTransform labelRect = EnsureRect(row, "NameLabel");
                ConfigureCenteredRect(labelRect, new Vector2(-285f, 0f), new Vector2(110f, 44f));
                TextMeshProUGUI label = EnsureComponent<TextMeshProUGUI>(labelRect.gameObject);
                label.font = font;
                label.text = "玩家昵称";
                label.fontSize = 24f;
                label.color = Color.white;
                label.alignment = TextAlignmentOptions.MidlineRight;
                label.raycastTarget = false;

                // 2. PlayerNameInput (TMP_InputField, characterLimit = 0 for mobile/desktop IME compatibility)
                RectTransform inputRect = EnsureRect(row, "PlayerNameInput");
                ConfigureCenteredRect(inputRect, new Vector2(-5f, 0f), new Vector2(430f, 42f));
                Image inputBg = EnsureComponent<Image>(inputRect.gameObject);
                inputBg.color = InputBgDark;
                inputBg.raycastTarget = true;

                TMP_InputField inputField = EnsureComponent<TMP_InputField>(inputRect.gameObject);

                RectTransform textArea = EnsureRect(inputRect, "Text Area");
                ConfigureStretchRect(textArea, new Vector2(12f, 4f), new Vector2(-12f, -4f));
                EnsureComponent<RectMask2D>(textArea.gameObject);

                RectTransform placeholderRect = EnsureRect(textArea, "Placeholder");
                ConfigureStretchRect(placeholderRect, Vector2.zero, Vector2.zero);
                TextMeshProUGUI placeholderText = EnsureComponent<TextMeshProUGUI>(placeholderRect.gameObject);
                placeholderText.font = font;
                placeholderText.text = "输入昵称（留空默认）";
                placeholderText.fontSize = 22f;
                placeholderText.color = PlaceholderColor;
                placeholderText.alignment = TextAlignmentOptions.MidlineLeft;
                placeholderText.richText = false;
                placeholderText.raycastTarget = false;

                RectTransform textRect = EnsureRect(textArea, "Text");
                ConfigureStretchRect(textRect, Vector2.zero, Vector2.zero);
                TextMeshProUGUI valueText = EnsureComponent<TextMeshProUGUI>(textRect.gameObject);
                valueText.font = font;
                valueText.text = string.Empty;
                valueText.fontSize = 22f;
                valueText.color = Color.white;
                valueText.alignment = TextAlignmentOptions.MidlineLeft;
                valueText.richText = false;
                valueText.raycastTarget = false;

                inputField.targetGraphic = inputBg;
                inputField.textViewport = textArea;
                inputField.textComponent = valueText;
                inputField.placeholder = placeholderText;
                inputField.fontAsset = font;
                inputField.pointSize = 22f;
                inputField.characterLimit = 0;
                inputField.lineType = TMP_InputField.LineType.SingleLine;
                inputField.richText = false;
                inputField.resetOnDeActivation = false;

                // 3. SaveNameButton
                RectTransform saveBtnRect = EnsureRect(row, "SaveNameButton");
                ConfigureCenteredRect(saveBtnRect, new Vector2(280f, 0f), new Vector2(110f, 42f));
                Image saveBtnBg = EnsureComponent<Image>(saveBtnRect.gameObject);
                saveBtnBg.color = ButtonBlue;
                saveBtnBg.raycastTarget = true;
                Button saveBtn = EnsureComponent<Button>(saveBtnRect.gameObject);
                saveBtn.targetGraphic = saveBtnBg;

                RectTransform saveLabelRect = EnsureRect(saveBtnRect, "Text");
                ConfigureStretchRect(saveLabelRect, Vector2.zero, Vector2.zero);
                TextMeshProUGUI saveLabel = EnsureComponent<TextMeshProUGUI>(saveLabelRect.gameObject);
                saveLabel.font = font;
                saveLabel.text = "保存";
                saveLabel.fontSize = 24f;
                saveLabel.color = Color.white;
                saveLabel.alignment = TextAlignmentOptions.Center;
                saveLabel.raycastTarget = false;

                // 4. PlayerNameStatusText (placed in the clean gap between PlayerNameRow and cards)
                RectTransform statusRect = EnsureRect(root.transform, "PlayerNameStatusText");
                ConfigureCenteredRect(statusRect, new Vector2(0f, 294f), new Vector2(680f, 24f));
                TextMeshProUGUI statusText = EnsureComponent<TextMeshProUGUI>(statusRect.gameObject);
                statusText.font = font;
                statusText.text = string.Empty;
                statusText.fontSize = 18f;
                statusText.color = Color.white;
                statusText.alignment = TextAlignmentOptions.Center;
                statusText.raycastTarget = false;

                // 5. Prefab-owned WardrobePlayerNameView binding (keeps BootScene.unity untouched)
                WardrobePlayerNameView view = EnsureComponent<WardrobePlayerNameView>(row.gameObject);
                SerializedObject viewSo = new SerializedObject(view);
                viewSo.FindProperty("playerNameInput").objectReferenceValue = inputField;
                viewSo.FindProperty("savePlayerNameButton").objectReferenceValue = saveBtn;
                viewSo.FindProperty("playerNameStatusText").objectReferenceValue = statusText;
                viewSo.ApplyModifiedPropertiesWithoutUndo();

                ValidateNoLegacyOrMissing(root, WardrobePanelPrefabPath);
                PrefabUtility.SaveAsPrefabAsset(root, WardrobePanelPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static RectTransform EnsureRect(Transform parent, string name)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform));
            if (existing == null)
                go.transform.SetParent(parent, false);
            return EnsureComponent<RectTransform>(go);
        }

        private static T EnsureComponent<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            return comp != null ? comp : go.AddComponent<T>();
        }

        private static void ConfigureCenteredRect(RectTransform rect, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
        }

        private static void ConfigureStretchRect(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
        }

        private static void ValidateNoLegacyOrMissing(GameObject root, string label)
        {
            int missing = 0;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
            if (missing > 0)
                throw new InvalidOperationException($"Found {missing} missing scripts in {label}.");

            Text[] legacyTexts = root.GetComponentsInChildren<Text>(true);
            if (legacyTexts.Length > 0)
                throw new InvalidOperationException($"Found {legacyTexts.Length} legacy UnityEngine.UI.Text components in {label}.");

            InputField[] legacyInputs = root.GetComponentsInChildren<InputField>(true);
            if (legacyInputs.Length > 0)
                throw new InvalidOperationException($"Found {legacyInputs.Length} legacy UnityEngine.UI.InputField components in {label}.");
        }
    }
}
#endif
