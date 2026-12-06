using EachOneCoin.Gameplay.Boot;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.UI
{
    public sealed class ReplayPaperViewRefs : MonoBehaviour
    {
        [SerializeField] private RectTransform stageBox;
        [SerializeField] private BootProportionalStageFitter stageFitter;
        [SerializeField] private BootCornerFoldView returnCornerFold;
        [SerializeField] private TMP_Text metaSummaryText;
        [SerializeField] private TMP_Text pageIndicatorText;
        [SerializeField] private TMP_Text emptyStateText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private TMP_Text[] rowLabels = new TMP_Text[6];
        [SerializeField] private TMP_Text[] rowModeLabels = new TMP_Text[6];
        [SerializeField] private TMP_Text[] rowScoreLabels = new TMP_Text[6];
        [SerializeField] private TMP_Text[] rowDateLabels = new TMP_Text[6];
        [SerializeField] private Button[] rowPlayButtons = new Button[6];
        [SerializeField] private Button[] rowFavoriteButtons = new Button[6];
        [SerializeField] private TMP_Text[] rowFavoriteLabels = new TMP_Text[6];
        [SerializeField] private Button[] rowDeleteButtons = new Button[6];
        [SerializeField] private Image[] rowAccentBars = new Image[6];
        [SerializeField] private GameObject deleteConfirmationRoot;
        [SerializeField] private TMP_Text deleteConfirmationMessage;
        [SerializeField] private Button confirmDeleteButton;
        [SerializeField] private Button cancelDeleteButton;

        public RectTransform StageBox => stageBox;
        public BootProportionalStageFitter StageFitter => stageFitter;
        public BootCornerFoldView ReturnCornerFold => returnCornerFold;
        public TMP_Text MetaSummaryText => metaSummaryText;
        public TMP_Text PageIndicatorText => pageIndicatorText;
        public TMP_Text EmptyStateText => emptyStateText;
        public TMP_Text MessageText => messageText;
        public TMP_Text[] RowLabels => rowLabels;
        public TMP_Text[] RowModeLabels => rowModeLabels;
        public TMP_Text[] RowScoreLabels => rowScoreLabels;
        public TMP_Text[] RowDateLabels => rowDateLabels;
        public Button[] RowPlayButtons => rowPlayButtons;
        public Button[] RowFavoriteButtons => rowFavoriteButtons;
        public TMP_Text[] RowFavoriteLabels => rowFavoriteLabels;
        public Button[] RowDeleteButtons => rowDeleteButtons;
        public Image[] RowAccentBars => rowAccentBars;
        public GameObject DeleteConfirmationRoot => deleteConfirmationRoot;
        public TMP_Text DeleteConfirmationMessage => deleteConfirmationMessage;
        public Button ConfirmDeleteButton => confirmDeleteButton;
        public Button CancelDeleteButton => cancelDeleteButton;
    }
}
