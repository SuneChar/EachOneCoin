using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.UI
{
    public sealed class TouchLayoutToolbarPaperViewRefs : MonoBehaviour
    {
        [SerializeField] private RectTransform toolbarCard;
        [SerializeField] private Image[] selectorBackgrounds;
        [SerializeField] private Image[] selectorAccentBars;
        [SerializeField] private TMP_Text[] selectorLabels;
        [SerializeField] private Image[] handleBorders;
        [SerializeField] private TMP_Text selectedLabel;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private RectTransform toolbarStageBox;
        [SerializeField] private Image moveRingBorderImage;
        [SerializeField] private Sprite ringBorderSolidSprite;
        [SerializeField] private Sprite ringBorderDashedSprite;
        [SerializeField] private float toolbarTopMargin = 16f;

        public RectTransform ToolbarCard => toolbarCard;
        public Image[] SelectorBackgrounds => selectorBackgrounds;
        public Image[] SelectorAccentBars => selectorAccentBars;
        public TMP_Text[] SelectorLabels => selectorLabels;
        public Image[] HandleBorders => handleBorders;
        public TMP_Text SelectedLabel => selectedLabel;
        public TMP_Text StatusLabel => statusLabel;
        public RectTransform ToolbarStageBox => toolbarStageBox;
        public Image MoveRingBorderImage => moveRingBorderImage;
        public Sprite RingBorderSolidSprite => ringBorderSolidSprite;
        public Sprite RingBorderDashedSprite => ringBorderDashedSprite;
        public float ToolbarTopMargin => toolbarTopMargin;
    }
}
