#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EachOneCoin.Editor
{
    public static class SinglePlayerMenuSetupUtility
    {
        private const string BootUiDir = "Assets/Prefabs/UI/Boot";
        private const string SinglePlayerPanelPrefabPath = BootUiDir + "/SinglePlayerPanel.prefab";
        private const string StartPanelPrefabPath = BootUiDir + "/StartPanel.prefab";
        private const string LanRoomPanelPrefabPath = BootUiDir + "/LanRoomPanel.prefab";
        private const string BootScenePath = "Assets/Scenes/BootScene.unity";
        private const string FontAssetPath = "Assets/Media/Font/SMILEYSANS-OBLIQUE SDF.asset";

        private static readonly Color ButtonBlue = new Color(0.19f, 0.46f, 0.62f, 1f);
        private static readonly Color PanelDark = new Color(0.02f, 0.05f, 0.09f, 0.92f);
        private static readonly Color CardDark = new Color(0.07f, 0.11f, 0.17f, 0.95f);
        private static readonly Color MutedText = new Color(0.76f, 0.83f, 0.90f, 1f);
        private static readonly Color FocusGold = new Color(1f, 0.8f, 0.25f, 1f);

        private static readonly string[] StartPanelLegacyMapNodes =
        {
            "PreviousMapButton",
            "MapName",
            "NextMapButton"
        };

        [MenuItem("EachOneCoin/Setup/Apply SinglePlayer & AI Difficulty Menu")]
        public static void RunSetup()
        {
            RunSetupInternal(true, true);
        }

        internal static bool RunSetupInternal(bool promptSaveCurrentScene, bool restorePreviousScene)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[SinglePlayerMenuSetup] Cannot run setup while Unity is in Play Mode. Please exit Play Mode first.");
                if (!Application.isBatchMode)
                {
                    EditorUtility.DisplayDialog("无法在运行模式下装配资产", "请先退出 Unity Play Mode，再执行单机与 AI 难度菜单装配。", "确定");
                }
                return false;
            }

            Scene activeScene = SceneManager.GetActiveScene();
            string previousScenePath = activeScene.IsValid() ? activeScene.path : string.Empty;
            if (promptSaveCurrentScene && !Application.isBatchMode && activeScene.IsValid() && activeScene.isDirty)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    Debug.LogWarning("[SinglePlayerMenuSetup] Setup cancelled by user because the current scene has unsaved changes.");
                    return false;
                }
            }

            Debug.Log("[SinglePlayerMenuSetup] Starting idempotent setup for SinglePlayerPanel, StartPanel, LanRoomPanel & BootScene...");

            try
            {
                EnsureFolderExists(BootUiDir);

                TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
                if (font == null)
                {
                    throw new InvalidOperationException("Missing required TMP font asset at: " + FontAssetPath);
                }

                // Step A: Idempotently create/update SinglePlayerPanel.prefab
                GameObject singlePlayerPrefab = UpsertSinglePlayerPanelPrefab(font);

                // Step B: Idempotently clean legacy map selection nodes from StartPanel.prefab
                CleanStartPanelPrefab();

                // Step C: Idempotently add/update NpcDifficultyButton in LanRoomPanel.prefab
                UpdateLanRoomPanelPrefab(font);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                // Step D: Update BootScene.unity, wire references, validate, and save
                UpdateBootScene(singlePlayerPrefab);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("<color=#32CD32>[SinglePlayerMenuSetup] Completed successfully: SinglePlayerPanel.prefab, StartPanel.prefab, LanRoomPanel.prefab & BootScene.unity verified (0 Missing Scripts, 0 Legacy Text, 0 Missing Refs).</color>");
                return true;
            }
            finally
            {
                if (restorePreviousScene)
                {
                    RestoreSceneIfSaved(previousScenePath);
                }
            }
        }

        internal static void RestoreSceneIfSaved(string scenePath)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || string.IsNullOrEmpty(scenePath))
            {
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
            {
                return;
            }

            Scene current = SceneManager.GetActiveScene();
            if (!current.IsValid() || !string.Equals(current.path, scenePath, StringComparison.Ordinal))
            {
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            }
        }

        private static GameObject UpsertSinglePlayerPanelPrefab(TMP_FontAsset font)
        {
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(SinglePlayerPanelPrefabPath) != null;
            GameObject root = exists
                ? PrefabUtility.LoadPrefabContents(SinglePlayerPanelPrefabPath)
                : new GameObject("SinglePlayerPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));

            try
            {
                root.name = "SinglePlayerPanel";
                int uiLayer = LayerMask.NameToLayer("UI");
                if (uiLayer >= 0) root.layer = uiLayer;

                RectTransform rootRect = EnsureRectTransform(root);
                SetStretch(rootRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

                Image rootBg = EnsureComponent<Image>(root);
                rootBg.sprite = null;
                rootBg.color = PanelDark;
                rootBg.raycastTarget = true;

                // Card (680x480)
                GameObject card = FindOrCreateChild(root.transform, "Card");
                RectTransform cardRect = EnsureRectTransform(card);
                SetCentered(cardRect, Vector2.zero, new Vector2(680f, 480f));
                Image cardBg = EnsureComponent<Image>(card);
                cardBg.sprite = null;
                cardBg.color = CardDark;
                cardBg.raycastTarget = false;

                // Title
                TMP_Text title = EnsureLabel(card.transform, "Title", "单机模式", font, 38f, new Vector2(0f, 175f), new Vector2(560f, 56f));
                title.alignment = TextAlignmentOptions.Center;

                // MapRow -> PreviousMapButton, MapName, NextMapButton
                GameObject mapRow = FindOrCreateChild(card.transform, "MapRow");
                RectTransform mapRowRect = EnsureRectTransform(mapRow);
                SetCentered(mapRowRect, new Vector2(0f, 85f), new Vector2(580f, 72f));
                EnsureStyledButton(mapRow.transform, "PreviousMapButton", "<", font, 28f, new Vector2(-220f, 0f), new Vector2(64f, 56f));
                TMP_Text mapName = EnsureLabel(mapRow.transform, "MapName", "默认竞技场", font, 28f, Vector2.zero, new Vector2(340f, 56f));
                mapName.alignment = TextAlignmentOptions.Center;
                EnsureStyledButton(mapRow.transform, "NextMapButton", ">", font, 28f, new Vector2(220f, 0f), new Vector2(64f, 56f));

                // DifficultyRow -> PreviousDifficultyButton, DifficultyName, NextDifficultyButton
                GameObject difficultyRow = FindOrCreateChild(card.transform, "DifficultyRow");
                RectTransform diffRowRect = EnsureRectTransform(difficultyRow);
                SetCentered(diffRowRect, Vector2.zero, new Vector2(580f, 72f));
                EnsureStyledButton(difficultyRow.transform, "PreviousDifficultyButton", "<", font, 28f, new Vector2(-220f, 0f), new Vector2(64f, 56f));
                TMP_Text difficultyName = EnsureLabel(difficultyRow.transform, "DifficultyName", "普通", font, 28f, Vector2.zero, new Vector2(340f, 56f));
                difficultyName.alignment = TextAlignmentOptions.Center;
                EnsureStyledButton(difficultyRow.transform, "NextDifficultyButton", ">", font, 28f, new Vector2(220f, 0f), new Vector2(64f, 56f));

                // StatusText
                TMP_Text statusText = EnsureLabel(card.transform, "StatusText", "21×21 · 4 人竞技", font, 22f, new Vector2(0f, -78f), new Vector2(580f, 44f));
                statusText.color = MutedText;
                statusText.alignment = TextAlignmentOptions.Center;

                // ActionsRow -> StartMatchButton, BackButton
                GameObject actionsRow = FindOrCreateChild(card.transform, "ActionsRow");
                RectTransform actionsRect = EnsureRectTransform(actionsRow);
                SetCentered(actionsRect, new Vector2(0f, -162f), new Vector2(580f, 72f));
                EnsureStyledButton(actionsRow.transform, "StartMatchButton", "进入对局", font, 26f, new Vector2(-135f, 0f), new Vector2(230f, 62f));
                EnsureStyledButton(actionsRow.transform, "BackButton", "返回", font, 26f, new Vector2(135f, 0f), new Vector2(230f, 62f));

                // Preserve the newer four-dropdown layout when refreshing an existing panel.
                var difficultyView = root.GetComponent<MatchDifficultyDropdownView>();
                if (difficultyView != null && difficultyView.IsConfigured)
                {
                    SetCentered(cardRect, Vector2.zero, new Vector2(760f, 620f));
                    SetCentered((RectTransform)title.transform, new Vector2(0f, 250f), new Vector2(560f, 56f));
                    SetCentered(mapRowRect, new Vector2(0f, 180f), new Vector2(580f, 72f));
                    difficultyRow.SetActive(false);
                    SetCentered((RectTransform)statusText.transform, new Vector2(0f, -158f), new Vector2(580f, 44f));
                    SetCentered(actionsRect, new Vector2(0f, -240f), new Vector2(580f, 72f));
                }

                if (root.GetComponentsInChildren<Text>(true).Length > 0)
                {
                    throw new InvalidOperationException("SinglePlayerPanel.prefab must not contain legacy UnityEngine.UI.Text components.");
                }

                root.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, SinglePlayerPanelPrefabPath);
            }
            finally
            {
                if (exists) PrefabUtility.UnloadPrefabContents(root);
                else UnityEngine.Object.DestroyImmediate(root);
            }

            return AssetDatabase.LoadAssetAtPath<GameObject>(SinglePlayerPanelPrefabPath);
        }

        private static void CleanStartPanelPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(StartPanelPrefabPath) == null)
            {
                throw new InvalidOperationException("Missing StartPanel prefab at: " + StartPanelPrefabPath);
            }

            GameObject root = PrefabUtility.LoadPrefabContents(StartPanelPrefabPath);
            try
            {
                for (int i = 0; i < StartPanelLegacyMapNodes.Length; i++)
                {
                    Transform legacy = root.transform.Find(StartPanelLegacyMapNodes[i]);
                    if (legacy != null)
                    {
                        UnityEngine.Object.DestroyImmediate(legacy.gameObject);
                    }
                }

                string[] preservedButtons =
                {
                    "StartButton",
                    "LanRoomButton",
                    "WardrobeButton",
                    "ReplayButton",
                    "SettingsButton",
                    "QuitButton"
                };
                for (int i = 0; i < preservedButtons.Length; i++)
                {
                    Transform child = root.transform.Find(preservedButtons[i]);
                    if (child == null || child.GetComponent<Button>() == null)
                    {
                        throw new InvalidOperationException("StartPanel.prefab is missing preserved button: " + preservedButtons[i]);
                    }
                }

                if (root.GetComponentsInChildren<Text>(true).Length > 0)
                {
                    throw new InvalidOperationException("StartPanel.prefab contains legacy UnityEngine.UI.Text components.");
                }

                PrefabUtility.SaveAsPrefabAsset(root, StartPanelPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpdateLanRoomPanelPrefab(TMP_FontAsset font)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(LanRoomPanelPrefabPath) == null)
            {
                throw new InvalidOperationException("Missing LanRoomPanel prefab at: " + LanRoomPanelPrefabPath);
            }

            GameObject root = PrefabUtility.LoadPrefabContents(LanRoomPanelPrefabPath);
            try
            {
                Button diffButton = EnsureStyledButton(
                    root.transform,
                    "NpcDifficultyButton",
                    "AI 难度：普通",
                    font,
                    26f,
                    new Vector2(649f, -245f),
                    new Vector2(250f, 65f));

                TMP_Text label = FindComponent<TMP_Text>(diffButton.transform, "Label");
                if (label != null)
                {
                    label.enableAutoSizing = true;
                    label.fontSizeMin = 18f;
                    label.fontSizeMax = 26f;
                }

                if (root.GetComponentsInChildren<Text>(true).Length > 0)
                {
                    throw new InvalidOperationException("LanRoomPanel.prefab contains legacy UnityEngine.UI.Text components.");
                }

                PrefabUtility.SaveAsPrefabAsset(root, LanRoomPanelPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpdateBootScene(GameObject singlePlayerPrefab)
        {
            if (singlePlayerPrefab == null)
            {
                throw new InvalidOperationException("SinglePlayerPanel prefab failed to load.");
            }

            Scene scene = EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Single);
            BootMenu bootMenu = FindInScene<BootMenu>(scene);
            if (bootMenu == null)
            {
                throw new InvalidOperationException("BootMenu not found in " + BootScenePath);
            }

            LanRoomUI lanRoom = FindInScene<LanRoomUI>(scene);
            if (lanRoom == null)
            {
                throw new InvalidOperationException("LanRoomUI not found in " + BootScenePath);
            }

            Transform bootCanvas = bootMenu.transform;

            // Find or instantiate SinglePlayerPanel under BootCanvas
            Transform spTransform = bootCanvas.Find("SinglePlayerPanel");
            GameObject spInstance;
            if (spTransform == null)
            {
                spInstance = (GameObject)PrefabUtility.InstantiatePrefab(singlePlayerPrefab, bootCanvas);
                spInstance.name = "SinglePlayerPanel";
            }
            else
            {
                spInstance = spTransform.gameObject;
            }

            RectTransform spRect = EnsureRectTransform(spInstance);
            SetStretch(spRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            Transform controlPrompts = bootCanvas.Find("ControlPrompts");
            if (controlPrompts != null)
            {
                int targetIndex = controlPrompts.GetSiblingIndex();
                if (spInstance.transform.GetSiblingIndex() > targetIndex)
                {
                    spInstance.transform.SetSiblingIndex(targetIndex);
                }
            }
            spInstance.SetActive(false);

            // Ensure SinglePlayerMenuUI on BootCanvas
            SinglePlayerMenuUI singlePlayerUi = bootCanvas.GetComponent<SinglePlayerMenuUI>();
            if (singlePlayerUi == null)
            {
                singlePlayerUi = bootCanvas.gameObject.AddComponent<SinglePlayerMenuUI>();
            }

            WireSinglePlayerMenuUi(singlePlayerUi, spInstance);

            // Wire BootMenu
            Button startButton = FindComponent<Button>(bootCanvas, "StartPanel/StartButton");
            if (startButton == null)
            {
                throw new InvalidOperationException("StartPanel/StartButton not found in " + BootScenePath);
            }

            var bootSo = new SerializedObject(bootMenu);
            AssignObjectProperty(bootSo, "singlePlayerMenu", singlePlayerUi);
            AssignObjectProperty(bootSo, "startButton", startButton);
            bootSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bootMenu);

            // Wire LanRoomUI
            Button npcDiffButton = FindComponent<Button>(bootCanvas, "LanRoomPanel/NpcDifficultyButton");
            TMP_Text npcDiffLabel = FindComponent<TMP_Text>(bootCanvas, "LanRoomPanel/NpcDifficultyButton/Label");
            if (npcDiffButton == null || npcDiffLabel == null)
            {
                throw new InvalidOperationException("LanRoomPanel/NpcDifficultyButton or its Label not found in " + BootScenePath);
            }

            var lanSo = new SerializedObject(lanRoom);
            AssignObjectProperty(lanSo, "npcDifficultyButton", npcDiffButton);
            AssignObjectProperty(lanSo, "npcDifficultyLabel", npcDiffLabel);
            lanSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(lanRoom);

            ValidateBootScene(scene, bootCanvas, singlePlayerUi, bootMenu, lanRoom);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                throw new InvalidOperationException("Failed to save " + BootScenePath);
            }
        }

        private static void WireSinglePlayerMenuUi(SinglePlayerMenuUI singlePlayerUi, GameObject singlePlayerPanel)
        {
            Transform root = singlePlayerPanel.transform;
            var so = new SerializedObject(singlePlayerUi);

            AssignRequiredObjectProperty(so, "panel", singlePlayerPanel);
            AssignRequiredObjectProperty(so, "mapNameText", FindComponent<TMP_Text>(root, "Card/MapRow/MapName"));
            AssignRequiredObjectProperty(so, "difficultyText", FindComponent<TMP_Text>(root, "Card/DifficultyRow/DifficultyName"));
            AssignRequiredObjectProperty(so, "statusText", FindComponent<TMP_Text>(root, "Card/StatusText"));
            AssignRequiredObjectProperty(so, "previousMapButton", FindComponent<Button>(root, "Card/MapRow/PreviousMapButton"));
            AssignRequiredObjectProperty(so, "nextMapButton", FindComponent<Button>(root, "Card/MapRow/NextMapButton"));
            AssignRequiredObjectProperty(so, "previousDifficultyButton", FindComponent<Button>(root, "Card/DifficultyRow/PreviousDifficultyButton"));
            AssignRequiredObjectProperty(so, "nextDifficultyButton", FindComponent<Button>(root, "Card/DifficultyRow/NextDifficultyButton"));
            AssignRequiredObjectProperty(so, "startMatchButton", FindComponent<Button>(root, "Card/ActionsRow/StartMatchButton"));
            AssignRequiredObjectProperty(so, "backButton", FindComponent<Button>(root, "Card/ActionsRow/BackButton"));

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(singlePlayerUi);
        }

        private static void ValidateBootScene(
            Scene scene,
            Transform bootCanvas,
            SinglePlayerMenuUI singlePlayerUi,
            BootMenu bootMenu,
            LanRoomUI lanRoom)
        {
            var issues = new List<string>();

            // 1. 0 Missing MonoBehaviour across entire scene
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Transform[] allTransforms = roots[i].GetComponentsInChildren<Transform>(true);
                for (int j = 0; j < allTransforms.Length; j++)
                {
                    int missingCount = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(allTransforms[j].gameObject);
                    if (missingCount > 0)
                    {
                        issues.Add($"Missing MonoBehaviour ({missingCount}) on '{allTransforms[j].name}'");
                    }
                }
            }

            // 2. 0 legacy UnityEngine.UI.Text on BootCanvas
            Text[] legacyTexts = bootCanvas.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < legacyTexts.Length; i++)
            {
                issues.Add($"Legacy UnityEngine.UI.Text found on '{legacyTexts[i].gameObject.name}'");
            }

            // 3. 0 null key references
            string[] spFields =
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
            };
            var spSo = new SerializedObject(singlePlayerUi);
            for (int i = 0; i < spFields.Length; i++)
            {
                SerializedProperty prop = spSo.FindProperty(spFields[i]);
                if (prop == null || prop.objectReferenceValue == null)
                {
                    issues.Add("SinglePlayerMenuUI missing reference: " + spFields[i]);
                }
            }

            var bootSo = new SerializedObject(bootMenu);
            if (bootSo.FindProperty("singlePlayerMenu")?.objectReferenceValue == null)
            {
                issues.Add("BootMenu missing reference: singlePlayerMenu");
            }
            if (bootSo.FindProperty("startButton")?.objectReferenceValue == null)
            {
                issues.Add("BootMenu missing reference: startButton");
            }

            var lanSo = new SerializedObject(lanRoom);
            if (lanSo.FindProperty("npcDifficultyButton")?.objectReferenceValue == null)
            {
                issues.Add("LanRoomUI missing reference: npcDifficultyButton");
            }
            if (lanSo.FindProperty("npcDifficultyLabel")?.objectReferenceValue == null)
            {
                issues.Add("LanRoomUI missing reference: npcDifficultyLabel");
            }

            if (issues.Count > 0)
            {
                throw new InvalidOperationException("[SinglePlayerMenuSetup] Validation failed:\n- " + string.Join("\n- ", issues));
            }
        }

        private static Button EnsureStyledButton(
            Transform parent,
            string name,
            string text,
            TMP_FontAsset font,
            float fontSize,
            Vector2 position,
            Vector2 size)
        {
            GameObject obj = FindOrCreateChild(parent, name);
            RectTransform rt = EnsureRectTransform(obj);
            SetCentered(rt, position, size);

            Image img = EnsureComponent<Image>(obj);
            img.sprite = null;
            img.color = ButtonBlue;
            img.raycastTarget = true;

            Button btn = EnsureComponent<Button>(obj);
            ConfigureButtonStyle(btn, img);
            EnsureFocusHighlight(obj);

            TMP_Text label = EnsureLabel(
                obj.transform,
                "Label",
                text,
                font,
                fontSize,
                Vector2.zero,
                new Vector2(Mathf.Max(40f, size.x - 10f), Mathf.Max(30f, size.y - 5f)));
            label.alignment = TextAlignmentOptions.Center;
            return btn;
        }

        private static TMP_Text EnsureLabel(
            Transform parent,
            string name,
            string text,
            TMP_FontAsset font,
            float fontSize,
            Vector2 position,
            Vector2 size)
        {
            GameObject obj = FindOrCreateChild(parent, name);
            RectTransform rt = EnsureRectTransform(obj);
            SetCentered(rt, position, size);

            TextMeshProUGUI tmp = EnsureComponent<TextMeshProUGUI>(obj);
            tmp.font = font;
            if (font != null && font.material != null)
            {
                tmp.fontSharedMaterial = font.material;
            }
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableWordWrapping = false;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void ConfigureButtonStyle(Button button, Image targetGraphic)
        {
            button.transition = Selectable.Transition.ColorTint;
            button.targetGraphic = targetGraphic;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.8f, 0.9f, 1f, 1f);
            colors.pressedColor = new Color(0.78431374f, 0.78431374f, 0.78431374f, 1f);
            colors.selectedColor = new Color(1f, 0.85f, 0.45f, 1f);
            colors.disabledColor = new Color(0.78431374f, 0.78431374f, 0.78431374f, 0.5019608f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
        }

        private static void EnsureFocusHighlight(GameObject target)
        {
            UIFocusHighlight highlight = EnsureComponent<UIFocusHighlight>(target);
            var so = new SerializedObject(highlight);
            so.FindProperty("borderColor").colorValue = FocusGold;
            so.FindProperty("borderWidth").floatValue = 4f;
            so.FindProperty("padding").floatValue = 6f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject FindOrCreateChild(Transform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null)
            {
                existing.gameObject.layer = parent.gameObject.layer;
                return existing.gameObject;
            }
            var obj = new GameObject(name, typeof(RectTransform));
            obj.layer = parent.gameObject.layer;
            obj.transform.SetParent(parent, false);
            return obj;
        }

        private static void EnsureFolderExists(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath)) return;
            string[] parts = assetFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }

        private static void AssignObjectProperty(SerializedObject serialized, string propertyName, UnityEngine.Object value)
        {
            SerializedProperty prop = serialized.FindProperty(propertyName);
            if (prop == null)
            {
                throw new InvalidOperationException("Missing serialized property: " + propertyName);
            }
            prop.objectReferenceValue = value;
        }

        private static void AssignRequiredObjectProperty(SerializedObject serialized, string propertyName, UnityEngine.Object value)
        {
            if (value == null)
            {
                throw new InvalidOperationException("Missing required target object for property: " + propertyName);
            }
            AssignObjectProperty(serialized, propertyName, value);
        }

        private static RectTransform EnsureRectTransform(GameObject obj)
        {
            RectTransform rt = obj.GetComponent<RectTransform>();
            return rt != null ? rt : obj.AddComponent<RectTransform>();
        }

        private static T EnsureComponent<T>(GameObject obj) where T : Component
        {
            T existing = obj.GetComponent<T>();
            return existing != null ? existing : obj.AddComponent<T>();
        }

        private static T FindComponent<T>(Transform root, string path) where T : Component
        {
            Transform target = root.Find(path);
            return target != null ? target.GetComponent<T>() : null;
        }

        private static T FindInScene<T>(Scene scene) where T : Component
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                T found = roots[i].GetComponentInChildren<T>(true);
                if (found != null) return found;
            }
            return null;
        }

        private static void SetCentered(RectTransform rt, Vector2 position, Vector2 size)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
        }

        private static void SetStretch(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
        }
    }
}
#endif
