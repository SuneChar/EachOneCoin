using EachOneCoin.Gameplay.Boot;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.UI
{
    public sealed class LetterpressModalViewRefs : MonoBehaviour
    {
        [SerializeField] private Image scrimImage;
        [SerializeField] private RectTransform stageBox;
        [SerializeField] private BootProportionalStageFitter stageFitter;
        [SerializeField] private RectTransform cardRoot;
        [SerializeField] private Image cardShadowImage;
        [SerializeField] private Image cardBackgroundImage;
        [SerializeField] private Image cardOutlineImage;
        [SerializeField] private Image topAccentStrip;
        [SerializeField] private Image bottomRightCornerFold;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text statusStampText;

        public Image ScrimImage => scrimImage;
        public RectTransform StageBox => stageBox;
        public BootProportionalStageFitter StageFitter => stageFitter;
        public RectTransform CardRoot => cardRoot;
        public Image CardShadowImage => cardShadowImage;
        public Image CardBackgroundImage => cardBackgroundImage;
        public Image CardOutlineImage => cardOutlineImage;
        public Image TopAccentStrip => topAccentStrip;
        public Image BottomRightCornerFold => bottomRightCornerFold;
        public TMP_Text TitleText => titleText;
        public TMP_Text StatusStampText => statusStampText;
    }
}
