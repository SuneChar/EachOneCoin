using System;
using System.IO;
using EachOneCoin.Gameplay.Boot;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace EachOneCoin.Editor
{
    /// <summary>
    /// 主菜单及二级界面 Editor 装配工具共享路径、字体、切图与基础 UI 构建辅助。
    /// </summary>
    public static class BootSetupCommon
    {
        public const string SoDir = "Assets/Data/Boot";
        public const string BootUiDir = "Assets/Prefabs/UI/Boot";
        public const string ArtDir = "Assets/Art/UI/Boot";
        public const string MatDir = "Assets/Materials/UI/Boot";
        public const string FontDir = "Assets/Media/Font/SourceHanSans";
        public const string BootScenePath = "Assets/Scenes/BootScene.unity";
        public const string ArenaScenePath = "Assets/Scenes/ArenaScene.unity";

        public const string BoldOtfPath = FontDir + "/SourceHanSansSC-Bold.otf";
        public const string RegularOtfPath = FontDir + "/SourceHanSansSC-Regular.otf";
        public const string BoldSdfPath = FontDir + "/SourceHanSansSC-Bold SDF.asset";
        public const string RegularSdfPath = FontDir + "/SourceHanSansSC-Regular SDF.asset";

        public const string AchievementCatalogPath = SoDir + "/AchievementCatalog.asset";
        public const string CodexCatalogPath = SoDir + "/CodexCatalog.asset";
        public const string ThemeConfigPath = SoDir + "/BootMenuThemeConfig.asset";

        public const string StartPanelPath = BootUiDir + "/StartPanel.prefab";
        public const string WardrobePanelPath = BootUiDir + "/WardrobePanel.prefab";

        public const string PaperBackdropPrefabPath = BootUiDir + "/BootPaperBackdrop.prefab";
        public const string OrbitDiamondTagPrefabPath = BootUiDir + "/BootOrbitDiamondTag.prefab";
        public const string OrbitApparatusPrefabPath = BootUiDir + "/BootOrbitApparatus.prefab";
        public const string StartModeTogglePrefabPath = BootUiDir + "/BootStartModeToggle.prefab";
        public const string CornerFoldWardrobePrefabPath = BootUiDir + "/BootCornerFoldWardrobe.prefab";
        public const string CornerFoldCodexPrefabPath = BootUiDir + "/BootCornerFoldCodex.prefab";
        public const string CodexEntryCardPrefabPath = BootUiDir + "/CodexEntryCard.prefab";
        public const string CodexPanelPrefabPath = BootUiDir + "/CodexPanel.prefab";

        public static bool RejectIfPlaying(string operationName)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[BootMenuRedesignSetup] 请先退出 Play Mode 再执行：" + operationName);
                return true;
            }
            return false;
        }

        public static void ResolveBootFonts(out TMP_FontAsset boldFont, out TMP_FontAsset regularFont)
        {
            boldFont = EnsureDynamicTmpFontAsset(BoldOtfPath, BoldSdfPath);
            regularFont = EnsureDynamicTmpFontAsset(RegularOtfPath, RegularSdfPath);
            if (boldFont == null) boldFont = regularFont ?? ResolveFallbackFont();
            if (regularFont == null) regularFont = boldFont;
        }

        public static TMP_FontAsset EnsureDynamicTmpFontAsset(string sourceOtfPath, string targetSdfPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(targetSdfPath);
            if (existing != null && existing.material != null && existing.atlasTexture != null)
            {
                return existing;
            }

            var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(sourceOtfPath);
            if (sourceFont == null) return existing;

            if (existing != null)
            {
                AssetDatabase.DeleteAsset(targetSdfPath);
            }

            var fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                44,
                5,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                true);

            if (fontAsset == null) return null;

            fontAsset.name = Path.GetFileNameWithoutExtension(targetSdfPath);
            fontAsset.boldStyle = 0f;
            AssetDatabase.CreateAsset(fontAsset, targetSdfPath);

            if (fontAsset.atlasTexture != null)
            {
                fontAsset.atlasTexture.name = fontAsset.name + " Atlas";
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
            }
            if (fontAsset.material != null)
            {
                fontAsset.material.name = fontAsset.name + " Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            return fontAsset;
        }

        public static TMP_FontAsset ResolveFallbackFont()
        {
            var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Media/Font/SMILEYSANS-OBLIQUE SDF.asset");
            if (fallback != null) return fallback;
            string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            return guids != null && guids.Length > 0
                ? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]))
                : null;
        }

        public static Sprite LoadBootSprite(string fileName)
        {
            string path = ArtDir + "/" + fileName;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        public static Sprite LoadSlicedBootSprite(string fileName, Vector4 border)
        {
            string path = ArtDir + "/" + fileName;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                bool dirty = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    dirty = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    dirty = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    dirty = true;
                }
                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    dirty = true;
                }
                if (importer.filterMode != FilterMode.Bilinear)
                {
                    importer.filterMode = FilterMode.Bilinear;
                    dirty = true;
                }
                if (Mathf.Abs(importer.spritePixelsPerUnit - 100f) > 0.01f)
                {
                    importer.spritePixelsPerUnit = 100f;
                    dirty = true;
                }
                if (importer.spriteBorder != border)
                {
                    importer.spriteBorder = border;
                    dirty = true;
                }
                if (dirty)
                {
                    importer.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        public static void ApplySubCanvasToPrefab(string prefabPath, string childPath, bool needsRaycaster, bool needsTmpShaderChannels)
        {
            if (!File.Exists(prefabPath)) return;
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                Transform target = string.IsNullOrEmpty(childPath) ? root.transform : root.transform.Find(childPath);
                if (target != null)
                {
                    EnsureSubCanvas(target.gameObject, needsRaycaster, needsTmpShaderChannels);
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static void EnsureSubCanvas(GameObject go, bool needsRaycaster, bool needsTmpShaderChannels)
        {
            if (go == null) return;
            var subCanvas = go.GetComponent<Canvas>();
            if (subCanvas == null) subCanvas = go.AddComponent<Canvas>();
            subCanvas.overrideSorting = false;
            subCanvas.pixelPerfect = false;
            if (needsTmpShaderChannels)
            {
                subCanvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1
                    | AdditionalCanvasShaderChannels.Normal
                    | AdditionalCanvasShaderChannels.Tangent;
            }
            if (needsRaycaster && go.GetComponent<GraphicRaycaster>() == null)
            {
                go.AddComponent<GraphicRaycaster>();
            }
            EditorUtility.SetDirty(go);
        }

        public static BootCornerFoldView CreateInlineReturnDogEar(
            Transform parent,
            BootDogEarGraphic.CornerPlacement placement,
            Color paperColor,
            Color inkColor,
            TMP_FontAsset boldFont,
            TMP_FontAsset regularFont,
            string mainLabel,
            string subLabel,
            out TMP_Text subTextOut)
        {
            bool isTopLeft = placement == BootDogEarGraphic.CornerPlacement.TopLeft;
            var go = new GameObject("ReturnCornerFold", typeof(RectTransform), typeof(BootProportionalStageFitter), typeof(BootCornerFoldView));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            Vector2 cornerVec = isTopLeft ? new Vector2(0f, 1f) : new Vector2(1f, 0f);
            rt.anchorMin = cornerVec;
            rt.anchorMax = cornerVec;
            rt.pivot = cornerVec;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(164f, 164f);
            go.GetComponent<BootProportionalStageFitter>().Configure(BootProportionalStageFitter.FitMode.CornerProportional, new Vector2(1600f, 900f), 0.70f, 1.35f);

            var scaler = new GameObject("FoldScaler", typeof(RectTransform));
            scaler.transform.SetParent(go.transform, false);
            var scalerRt = scaler.GetComponent<RectTransform>();
            StretchFull(scalerRt);
            scalerRt.pivot = cornerVec;

            var dogEarGo = new GameObject("DogEarGraphic", typeof(RectTransform), typeof(CanvasRenderer), typeof(BootDogEarGraphic), typeof(Button));
            dogEarGo.transform.SetParent(scaler.transform, false);
            var dogEar = dogEarGo.GetComponent<BootDogEarGraphic>();
            dogEar.Configure(placement, paperColor, Color.clear, false, 0.76f, BootDogEarGraphic.RenderLayerMode.Combined);
            StretchFull(dogEar.rectTransform);
            var btn = dogEarGo.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = dogEar;

            var hintGo = new GameObject("HintLabel", typeof(RectTransform), typeof(CanvasGroup));
            hintGo.transform.SetParent(scaler.transform, false);
            var hintRt = hintGo.GetComponent<RectTransform>();
            hintRt.anchorMin = cornerVec;
            hintRt.anchorMax = cornerVec;
            hintRt.pivot = cornerVec;
            hintRt.sizeDelta = new Vector2(88f, 40f);
            hintRt.anchoredPosition = isTopLeft
                ? new Vector2(16f, -14f)
                : new Vector2(-16f, 14f);
            var hintCg = hintGo.GetComponent<CanvasGroup>();
            hintCg.alpha = 1f;
            hintCg.blocksRaycasts = false;

            TextAlignmentOptions align = isTopLeft ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.MidlineRight;
            var hintTxt = CreateTmpChild(hintGo.transform, "Text", mainLabel, boldFont, 14.5f, inkColor, align);
            hintTxt.characterSpacing = 10f;
            hintTxt.enableWordWrapping = false;
            hintTxt.rectTransform.anchorMin = new Vector2(0f, 0.44f);
            hintTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            hintTxt.rectTransform.offsetMin = Vector2.zero;
            hintTxt.rectTransform.offsetMax = Vector2.zero;

            var subFont = regularFont != null ? regularFont : boldFont;
            var subColor = new Color(inkColor.r, inkColor.g, inkColor.b, 0.58f);
            var subTxt = CreateTmpChild(hintGo.transform, "SubText", subLabel, subFont, 9.5f, subColor, align);
            subTxt.characterSpacing = 12f;
            subTxt.enableWordWrapping = false;
            subTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            subTxt.rectTransform.anchorMax = new Vector2(1f, 0.48f);
            subTxt.rectTransform.offsetMin = Vector2.zero;
            subTxt.rectTransform.offsetMax = Vector2.zero;
            subTextOut = subTxt;

            var view = go.GetComponent<BootCornerFoldView>();
            var so = new SerializedObject(view);
            AssignObject(so, "button", btn);
            AssignObject(so, "foldScaler", scalerRt);
            AssignObject(so, "dogEarGraphic", dogEar);
            AssignObject(so, "hintLabelGroup", hintCg);
            AssignObject(so, "hintLabelText", hintTxt);
            so.FindProperty("alwaysShowHint").boolValue = true;
            so.FindProperty("hoverScale").floatValue = 1.12f;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        public static Transform FindDeepChild(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                var c = parent.GetChild(i);
                if (c.name == name) return c;
                var found = FindDeepChild(c, name);
                if (found != null) return found;
            }
            return null;
        }

        public static void DestroyChildIfFound(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null) UnityEngine.Object.DestroyImmediate(child.gameObject);
        }

        public static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(parent.GetChild(i).gameObject);
            }
        }

        public static void SetChildActiveIfFound(Transform parent, string name, bool active)
        {
            Transform child = parent.Find(name);
            if (child != null) child.gameObject.SetActive(active);
        }

        public static GameObject SavePrefabAssetOrThrow(GameObject root, string prefabPath)
        {
            GameObject savedAsset = PrefabUtility.SaveAsPrefabAsset(root, prefabPath, out bool saved);
            if (!saved || savedAsset == null)
            {
                throw new InvalidOperationException("保存预制体失败，请检查 Unity Console 中的缺失脚本或序列化报错: " + prefabPath);
            }
            return savedAsset;
        }

        public static GameObject SaveAndDestroyTemp(GameObject root, string prefabPath)
        {
            try
            {
                return PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        public static Image CreateImageChild(Transform parent, string name, Color color, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.sprite = sprite;
            return img;
        }

        public static TMP_Text CreateTmpChild(Transform parent, string name, string text, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Normal; // 始终 Normal，避免 TMP 合成假粗体
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            if (font != null) tmp.font = font;
            return tmp;
        }

        public static Button CreateButtonChild(Transform parent, string name, string label, TMP_FontAsset font, float size, Color bgColor, Color txtColor, out Image bg, out TMP_Text txt)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            bg = go.GetComponent<Image>();
            bg.color = bgColor;
            txt = CreateTmpChild(go.transform, "Label", label, font, size, txtColor, TextAlignmentOptions.Center);
            StretchFull(txt.rectTransform);
            return go.GetComponent<Button>();
        }

        public static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public static void AssignObject(SerializedObject so, string propName, UnityEngine.Object value)
        {
            var prop = so.FindProperty(propName);
            if (prop != null) prop.objectReferenceValue = value;
        }

        public static void AssignArray<T>(SerializedObject so, string propName, T[] items) where T : UnityEngine.Object
        {
            var prop = so.FindProperty(propName);
            if (prop == null || items == null) return;
            prop.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }

        public static T FindFirstAsset<T>() where T : UnityEngine.Object
        {
            string[] guids = AssetDatabase.FindAssets("t:" + typeof(T).Name);
            if (guids == null || guids.Length == 0) return null;
            return AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        public static void EnsureDirectory(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string[] parts = assetPath.Split('/');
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
    }
}
