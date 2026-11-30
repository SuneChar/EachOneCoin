using TMPro;
using UnityEngine;

namespace EachOneCoin.Gameplay.Boot
{
    [CreateAssetMenu(menuName = "EachOneCoin/Boot/Boot Menu Theme Config", fileName = "BootMenuThemeConfig")]
    public sealed class BootMenuThemeConfig : ScriptableObject
    {
        [Header("主界面纸张与墨水色板")]
        public Color paperBackground = new Color(0.937f, 0.925f, 0.886f, 1f); // #EFECE2
        public Color inkPrimary = new Color(0.122f, 0.133f, 0.157f, 1f);      // #1F2228
        public Color inkSecondary = new Color(0.365f, 0.384f, 0.427f, 1f);    // #5D626D
        public Color inkOnLightAccent = new Color(0.122f, 0.133f, 0.157f, 1f); // 金色阵营用炭黑字
        public Color inkOnDarkAccent = new Color(0.980f, 0.973f, 0.949f, 1f);  // 红/蓝/绿阵营用米白字

        [Header("四角翻页与 4 阵营网点主题色")]
        public Color factionRed = new Color(0.878f, 0.196f, 0.275f, 1f);      // #E03246
        public Color factionBlue = new Color(0.110f, 0.369f, 0.890f, 1f);     // #1C5EE3
        public Color factionGreen = new Color(0.078f, 0.651f, 0.451f, 1f);    // #14A673
        public Color factionGold = new Color(0.925f, 0.627f, 0.078f, 1f);     // #ECA014

        [Header("动效与交互参数")]
        public float pageFlipDuration = 0.62f;
        public float modeTransitionDuration = 0.92f;
        public float colorLerpSpeed = 8f;
        public bool showControlPromptsOnMainMenu = false;

        [Header("字体（优先思源黑体 SDF，缺省回退现有字体）")]
        public TMP_FontAsset primaryFont;

        [Header("材质资源（Assets/Materials/UI/Boot/）")]
        public Material paperReliefMaterial;
        public Material halftoneWardrobeMaterial;
        public Material halftoneCodexMaterial;

        [Header("纸艺预渲染贴图（Assets/Art/UI/Boot/）")]
        public Sprite paperGrainSprite;
        public Sprite titleCardSprite;
        public Sprite startButtonSprite;
        public Sprite secondaryPillSprite;
        public Sprite diamondBadgeSprite;
        public Sprite modeCapsuleSprite;
        public Sprite cornerFoldRedSprite;
        public Sprite cornerFoldBlueSprite;
        public Sprite coinSealSprite;

        [Header("主界面纸艺音效（Assets/Media/Audio/Boot/）")]
        public AudioClip sfxPaperRustle;
        public AudioClip sfxPaperPop;
        public AudioClip sfxFoldHop;
        public AudioClip sfxCoin;
        public AudioClip sfxStartSolo;
        public AudioClip sfxStartLan;
        public AudioClip sfxWardrobeFaction;
        public AudioClip sfxReplay;
        public AudioClip sfxSettings;
        public AudioClip sfxExit;
        public AudioClip sfxModeToLan;
        public AudioClip sfxModeToSolo;
        public AudioClip sfxPageTurnOpen;
        public AudioClip sfxPageTurnClose;
        public AudioClip sfxTabSwitch;

        public Color GetFactionColor(int factionIndex)
        {
            int idx = ((factionIndex % 4) + 4) % 4;
            switch (idx)
            {
                case 0: return factionRed;
                case 1: return factionBlue;
                case 2: return factionGreen;
                default: return factionGold;
            }
        }

        public Color GetInkForFaction(int factionIndex)
        {
            int idx = ((factionIndex % 4) + 4) % 4;
            return idx == 3 ? inkOnLightAccent : inkOnDarkAccent;
        }
    }
}
