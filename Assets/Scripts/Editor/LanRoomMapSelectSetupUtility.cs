#if UNITY_EDITOR
using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Editor
{
    public static class LanRoomMapSelectSetupUtility
    {
        private const string LanRoomPanelPrefabPath = "Assets/Prefabs/UI/Boot/LanRoomPanel.prefab";
        private const string FontAssetPath = "Assets/Media/Font/SMILEYSANS-OBLIQUE SDF.asset";
        private static readonly Color ButtonBlue = new Color(0.19f, 0.46f, 0.62f, 1f);

        [MenuItem("EachOneCoin/Setup/Apply LAN Room Map Select Button")]
        public static void RunSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[LanRoomMapSelectSetup] Cannot run setup while Unity is in Play Mode. Please exit Play Mode first.");
                if (!Application.isBatchMode)
                    EditorUtility.DisplayDialog("无法在运行模式下装配资产", "请先退出 Unity Play Mode，再执行联机大厅选图控件装配。", "确定");
                return;
            }

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (font == null)
                throw new InvalidOperationException("Missing required TMP font asset at: " + FontAssetPath);

            GameObject root = PrefabUtility.LoadPrefabContents(LanRoomPanelPrefabPath);
            if (root == null)
                throw new InvalidOperationException("Missing LanRoomPanel prefab at: " + LanRoomPanelPrefabPath);

            try
            {
                RectTransform btnRect = EnsureRect(root.transform, "MapSelectButton");
                ConfigureCenteredRect(btnRect, new Vector2(-521f, -320f), new Vector2(280f, 65f));

                Image bg = EnsureComponent<Image>(btnRect.gameObject);
                bg.color = ButtonBlue;
                bg.raycastTarget = true;

                Button button = EnsureComponent<Button>(btnRect.gameObject);
                button.targetGraphic = bg;

                RectTransform labelRect = EnsureRect(btnRect, "Label");
                ConfigureStretchRect(labelRect, new Vector2(10f, 4f), new Vector2(-10f, -4f));
                TextMeshProUGUI label = EnsureComponent<TextMeshProUGUI>(labelRect.gameObject);
                label.font = font;
                label.text = "地图：默认竞技场";
                label.fontSize = 24f;
                label.color = Color.white;
                label.alignment = TextAlignmentOptions.Center;
                label.raycastTarget = false;

                // Prefab-owned view binding keeps BootScene.unity untouched.
                LanRoomMapSelectView view = EnsureComponent<LanRoomMapSelectView>(btnRect.gameObject);
                SerializedObject viewSo = new SerializedObject(view);
                viewSo.FindProperty("mapSelectButton").objectReferenceValue = button;
                viewSo.FindProperty("mapSelectLabel").objectReferenceValue = label;
                viewSo.ApplyModifiedPropertiesWithoutUndo();

                ValidateNoLegacyOrMissing(root, LanRoomPanelPrefabPath);
                PrefabUtility.SaveAsPrefabAsset(root, LanRoomPanelPrefabPath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                Debug.Log("[LanRoomMapSelectSetup] Completed Prefab-only LanRoomPanel map select button setup (BootScene.unity untouched).");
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
            if (existing == null) go.transform.SetParent(parent, false);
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
