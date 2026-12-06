using EachOneCoin.Gameplay.Boot;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.UI
{
    public sealed class SinglePlayerPaperViewRefs : MonoBehaviour
    {
        [SerializeField] private RectTransform stageBox;
        [SerializeField] private BootProportionalStageFitter stageFitter;
        [SerializeField] private ArenaMapBlueprintView blueprintView;
        [SerializeField] private BootCornerFoldView returnCornerFold;
        [SerializeField] private Button[] difficultyOptionButtons = new Button[3];
        [SerializeField] private Image[] difficultyOptionBackgrounds = new Image[3];
        [SerializeField] private Image[] difficultyOptionOutlines = new Image[3];
        [SerializeField] private Image[] difficultyOptionAccentBars = new Image[3];
        [SerializeField] private TMP_Text[] difficultyOptionLabels = new TMP_Text[3];
        [SerializeField] private TMP_Text difficultyTacticTipText;

        public RectTransform StageBox => stageBox;
        public BootProportionalStageFitter StageFitter => stageFitter;
        public ArenaMapBlueprintView BlueprintView => blueprintView;
        public BootCornerFoldView ReturnCornerFold => returnCornerFold;
        public Button[] DifficultyOptionButtons => difficultyOptionButtons;
        public Image[] DifficultyOptionBackgrounds => difficultyOptionBackgrounds;
        public Image[] DifficultyOptionOutlines => difficultyOptionOutlines;
        public Image[] DifficultyOptionAccentBars => difficultyOptionAccentBars;
        public TMP_Text[] DifficultyOptionLabels => difficultyOptionLabels;
        public TMP_Text DifficultyTacticTipText => difficultyTacticTipText;
    }
}
