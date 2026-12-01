// 主菜单 UI 解耦架构、接口契约与协作交接详见：Docs/主菜单UI解耦与架构交接报告.md
using System;
using EachOneCoin.Gameplay.Boot;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EachOneCoin.Editor
{
    /// <summary>
    /// 主菜单与二级界面装配菜单统一入口门面（具体装配职责已拆分至 BootSetupCommon / BootMainMenuSetupUtility / BootWardrobeSetupUtility / BootCodexSetupUtility）。
    /// </summary>
    public static class BootMenuRedesignSetupUtility
    {
        [MenuItem("EachOneCoin/Setup/MainMenu/Apply All (MainMenu + Wardrobe + Audio)")]
        public static void ApplyAll()
        {
            if (BootSetupCommon.RejectIfPlaying("Apply Main Menu Paper-Craft Redesign")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            try
            {
                BootSetupCommon.EnsureDirectory(BootSetupCommon.SoDir);
                BootSetupCommon.EnsureDirectory(BootSetupCommon.BootUiDir);
                BootSetupCommon.ResolveBootFonts(out TMP_FontAsset boldFont, out TMP_FontAsset regularFont);

                var achievementCatalog = BootMainMenuSetupUtility.UpsertAchievementCatalog();
                var codexCatalog = BootMainMenuSetupUtility.UpsertCodexCatalog(achievementCatalog);
                var themeConfig = BootMainMenuSetupUtility.UpsertThemeConfig(boldFont);

                Sprite coinBaseSprite = BootSetupCommon.LoadBootSprite("Coin_Base.png");
                Sprite coinCrownSprite = BootSetupCommon.LoadBootSprite("Coin_Crown.png");
                Sprite beanRedSprite = BootSetupCommon.LoadBootSprite("Bean_Red.png");
                Sprite beanBlueSprite = BootSetupCommon.LoadBootSprite("Bean_BlueCoin.png");
                Sprite capsuleSprite = BootSetupCommon.LoadBootSprite("ModeCapsule_Base.png");
                Sprite wardrobeStampSprite = BootSetupCommon.LoadBootSprite("Icon_WardrobeLine.png");
                Sprite trophyStampSprite = BootSetupCommon.LoadBootSprite("Icon_TrophyLine.png");

                GameObject paperBackdropPrefab = BootMainMenuSetupUtility.UpsertPaperBackdropPrefab(themeConfig);
                GameObject diamondTagPrefab = BootMainMenuSetupUtility.UpsertOrbitDiamondTagPrefab(boldFont, themeConfig, capsuleSprite);
                GameObject orbitApparatusPrefab = BootMainMenuSetupUtility.UpsertOrbitApparatusPrefab(diamondTagPrefab, coinBaseSprite, coinCrownSprite);
                GameObject modeTogglePrefab = BootMainMenuSetupUtility.UpsertStartModeTogglePrefab(boldFont, themeConfig);

                GameObject cornerWardrobePrefab = BootMainMenuSetupUtility.UpsertCornerFoldPrefab(
                    BootSetupCommon.CornerFoldWardrobePrefabPath,
                    "BootCornerFoldWardrobe",
                    BootDogEarGraphic.CornerPlacement.TopLeft,
                    278f,
                    themeConfig.factionRed,
                    new Color(1f, 0.91f, 0.93f, 0.24f),
                    true,
                    beanRedSprite,
                    -135f,
                    wardrobeStampSprite,
                    "装扮",
                    themeConfig.inkPrimary,
                    false,
                    boldFont);

                GameObject cornerCodexPrefab = BootMainMenuSetupUtility.UpsertCornerFoldPrefab(
                    BootSetupCommon.CornerFoldCodexPrefabPath,
                    "BootCornerFoldCodex",
                    BootDogEarGraphic.CornerPlacement.BottomRight,
                    267f,
                    themeConfig.factionBlue,
                    new Color(1f, 1f, 1f, 0.24f),
                    true,
                    beanBlueSprite,
                    45f,
                    trophyStampSprite,
                    "图鉴",
                    themeConfig.inkPrimary,
                    false,
                    boldFont);

                GameObject codexCardPrefab = BootCodexSetupUtility.UpsertCodexEntryCardPrefab(boldFont, regularFont, themeConfig);
                GameObject codexPanelPrefab = BootCodexSetupUtility.UpsertCodexPanelPrefab(boldFont, regularFont, themeConfig, codexCardPrefab);

                BootMainMenuSetupUtility.UpdateStartPanelPrefab(boldFont, regularFont, themeConfig, orbitApparatusPrefab, modeTogglePrefab);
                BootWardrobeSetupUtility.UpdateWardrobePanelPrefab(boldFont, regularFont, themeConfig);

                BootMainMenuSetupUtility.WireBootScene(
                    boldFont,
                    regularFont,
                    themeConfig,
                    achievementCatalog,
                    codexCatalog,
                    paperBackdropPrefab,
                    cornerWardrobePrefab,
                    cornerCodexPrefab,
                    codexPanelPrefab);

                BootMainMenuSetupUtility.WireArenaSceneProgressionTracker();

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[BootMenuRedesignSetup] 主界面纸艺精修版全量装配完成。");
            }
            catch (Exception ex)
            {
                Debug.LogError("[BootMenuRedesignSetup] 装配失败: " + ex);
                throw;
            }
        }

        // 已整合进 ApplyAll() 全量流程，保留静态方法供代码与单测调用，不再单独占用顶层 Setup 菜单。
        public static void OptimizeBootUiCanvasLayering()
        {
            if (BootSetupCommon.RejectIfPlaying("Optimize Boot UI Canvas Layering")) return;

            try
            {
                var theme = AssetDatabase.LoadAssetAtPath<BootMenuThemeConfig>(BootSetupCommon.ThemeConfigPath);
                if (theme != null)
                {
                    var themeSo = new SerializedObject(theme);
                    var titleSpriteProp = themeSo.FindProperty("titleCardSprite");
                    if (titleSpriteProp != null && titleSpriteProp.objectReferenceValue != null)
                    {
                        titleSpriteProp.objectReferenceValue = null;
                        themeSo.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(theme);
                    }
                }

                BootSetupCommon.ApplySubCanvasToPrefab(BootSetupCommon.PaperBackdropPrefabPath, "DynamicExtras", false, false);
                BootSetupCommon.ApplySubCanvasToPrefab(BootSetupCommon.StartPanelPath, "StageBox/CoinSandboardZone", false, false);
                BootSetupCommon.ApplySubCanvasToPrefab(BootSetupCommon.OrbitApparatusPrefabPath, null, true, true);
                BootMainMenuSetupUtility.ApplySubCanvasToBootSceneOverlays();

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[BootMenuRedesignSetup] 主界面 UI Sub-Canvas 动静分层与废弃贴图清理完成。");
            }
            catch (Exception ex)
            {
                Debug.LogError("[BootMenuRedesignSetup] Sub-Canvas 分层优化失败: " + ex);
                throw;
            }
        }

        [MenuItem("EachOneCoin/Setup/MainMenu/Apply Wardrobe Only")]
        public static void ApplyWardrobeHtmlRedesign()
        {
            if (BootSetupCommon.RejectIfPlaying("Apply Wardrobe HTML Redesign")) return;

            try
            {
                BootSetupCommon.EnsureDirectory(BootSetupCommon.SoDir);
                BootSetupCommon.EnsureDirectory(BootSetupCommon.BootUiDir);
                BootSetupCommon.ResolveBootFonts(out TMP_FontAsset boldFont, out TMP_FontAsset regularFont);

                var themeConfig = AssetDatabase.LoadAssetAtPath<BootMenuThemeConfig>(BootSetupCommon.ThemeConfigPath)
                    ?? BootMainMenuSetupUtility.UpsertThemeConfig(boldFont);

                BootWardrobeSetupUtility.UpdateWardrobePanelPrefab(boldFont, regularFont, themeConfig);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[BootMenuRedesignSetup] 装扮工坊 HTML 纸艺双栏重塑完成（已同步 25% 头像放大、强引用 WardrobePaperViewRefs 与 WardrobePlayerNameView 序列化绑定，零改动 BootScene）。");
            }
            catch (Exception ex)
            {
                Debug.LogError("[BootMenuRedesignSetup] 装扮工坊重塑失败: " + ex);
                throw;
            }
        }
    }
}
