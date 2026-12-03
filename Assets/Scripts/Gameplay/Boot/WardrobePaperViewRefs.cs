using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.Boot
{
    /// <summary>
    /// 挂载在 WardrobePanel.prefab 根节点的强引用视图绑定组件，
    /// 供 WardrobeUI 直接读取纸艺视觉节点，彻底消除运行时 Find / FindDeepChild 字符串查找，且不触碰 BootScene.unity。
    /// </summary>
    [System.Serializable]
    public struct WardrobeAccessoryPreview
    {
        public EachOneCoin.Gameplay.CharacterAppearanceProfile profile;
        public Image image;
    }

    public sealed class WardrobePaperViewRefs : MonoBehaviour
    {
        [Header("背景与返回折角")]
        [SerializeField] private Image halftoneBackground;
        [SerializeField] private BootCornerFoldView returnCornerFold;
        [SerializeField] private TMP_Text returnFoldSubText;

        [Header("标题、提示与页码")]
        [SerializeField] private TMP_Text headerSubtitleText;
        [SerializeField] private TMP_Text escHintText;
        [SerializeField] private TMP_Text sectionHeaderText;
        [SerializeField] private TMP_Text pageIndicatorText;

        [Header("装扮卡片辅助层与阵营悬停")]
        [SerializeField] private Image[] presetBorders;
        [SerializeField] private Image extraAccessoryPreview;
        [SerializeField] private WardrobeAccessoryPreview[] accessoryPreviews;
        [SerializeField] private Shadow[] presetShadows;
        [SerializeField] private TMP_Text[] presetTagLabels;
        [SerializeField] private BootWardrobeOptionHoverView[] colorHoverViews;

        [Header("翻页与兜底返回按钮外观")]
        [SerializeField] private Image prevBtnBg;
        [SerializeField] private Image prevBtnBorder;
        [SerializeField] private TMP_Text prevBtnLabel;
        [SerializeField] private Image nextBtnBg;
        [SerializeField] private Image nextBtnBorder;
        [SerializeField] private TMP_Text nextBtnLabel;
        [SerializeField] private Image backBtnBg;
        [SerializeField] private TMP_Text backBtnLabel;

        public Image HalftoneBackground => halftoneBackground;
        public BootCornerFoldView ReturnCornerFold => returnCornerFold;
        public TMP_Text ReturnFoldSubText => returnFoldSubText;
        public TMP_Text HeaderSubtitleText => headerSubtitleText;
        public TMP_Text EscHintText => escHintText;
        public TMP_Text SectionHeaderText => sectionHeaderText;
        public TMP_Text PageIndicatorText => pageIndicatorText;
        public Image[] PresetBorders => presetBorders;
        public Image ExtraAccessoryPreview => extraAccessoryPreview;
        public WardrobeAccessoryPreview[] AccessoryPreviews => accessoryPreviews;
        public Shadow[] PresetShadows => presetShadows;
        public TMP_Text[] PresetTagLabels => presetTagLabels;
        public BootWardrobeOptionHoverView[] ColorHoverViews => colorHoverViews;
        public Image PrevBtnBg => prevBtnBg;
        public Image PrevBtnBorder => prevBtnBorder;
        public TMP_Text PrevBtnLabel => prevBtnLabel;
        public Image NextBtnBg => nextBtnBg;
        public Image NextBtnBorder => nextBtnBorder;
        public TMP_Text NextBtnLabel => nextBtnLabel;
        public Image BackBtnBg => backBtnBg;
        public TMP_Text BackBtnLabel => backBtnLabel;
    }
}
