using EachOneCoin.Gameplay.Boot;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.UI
{
    public sealed class ArenaVictoryBarPaperViewRefs : MonoBehaviour
    {
        [SerializeField] private RectTransform stageBox;
        [SerializeField] private BootProportionalStageFitter stageFitter;
        [SerializeField] private RectTransform cardRoot;
        [SerializeField] private Image topAccentStrip;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text subtitleText;
        [SerializeField] private Button spectateButton;
        [SerializeField] private Button exitButton;
        [SerializeField] private TMP_Text exitButtonLabel;

        public RectTransform StageBox => stageBox;
        public BootProportionalStageFitter StageFitter => stageFitter;
        public RectTransform CardRoot => cardRoot;
        public Image TopAccentStrip => topAccentStrip;
        public TMP_Text TitleText => titleText;
        public TMP_Text SubtitleText => subtitleText;
        public Button SpectateButton => spectateButton;
        public Button ExitButton => exitButton;
        public TMP_Text ExitButtonLabel => exitButtonLabel;
    }
}
