using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.UI
{
    public sealed class ArenaResultPaperViewRefs : MonoBehaviour
    {
        public const int FooterModeSinglePlayer = 0;
        public const int FooterModeLanRanking = 1;
        public const int FooterModeLanWaiting = 2;

        private static readonly Color InkPrimary = new Color(0.122f, 0.133f, 0.157f, 1f);
        private static readonly Color InkSecondary = new Color(0.122f, 0.133f, 0.157f, 0.72f);
        private static readonly Color InkOnAccent = new Color(0.992f, 0.984f, 0.969f, 1f);
        private static readonly Color Vermilion = new Color(0.878f, 0.196f, 0.275f, 1f);
        private static readonly Color VermilionDeep = new Color(0.710f, 0.125f, 0.200f, 1f);
        private static readonly Color Emerald = new Color(0.078f, 0.651f, 0.451f, 1f);
        private static readonly Color InkMuted = new Color(0.122f, 0.133f, 0.157f, 0.46f);

        [SerializeField] private LetterpressModalViewRefs modalRefs;
        [SerializeField] private TMP_Text resultTitleText;
        [SerializeField] private TMP_Text resultSummaryText;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private TMP_Text mainMenuButtonLabel;
        [SerializeField] private GameObject lanRankingContainer;
        [SerializeField] private ArenaResultRankingRowView[] lanRankingRows;
        [SerializeField] private GameObject lanWaitingContainer;
        [SerializeField] private GameObject[] lanWaitingRowRoots;
        [SerializeField] private Image[] lanWaitingDots;
        [SerializeField] private TMP_Text[] lanWaitingNames;
        [SerializeField] private TMP_Text[] lanWaitingStatuses;
        [SerializeField] private GameObject mainMenuHexBgObject;
        [SerializeField] private TMP_Text mainMenuEnLabel;
        [SerializeField] private LayoutElement mainMenuLayoutElement;
        [SerializeField] private RectTransform footerSpacer;
        [SerializeField] private HorizontalLayoutGroup mainMenuContentRow;

        public LetterpressModalViewRefs ModalRefs => modalRefs;
        public TMP_Text ResultTitleText => resultTitleText;
        public TMP_Text ResultSummaryText => resultSummaryText;
        public Button RestartButton => restartButton;
        public Button MainMenuButton => mainMenuButton;
        public TMP_Text MainMenuButtonLabel => mainMenuButtonLabel;
        public GameObject LanRankingContainer => lanRankingContainer;
        public ArenaResultRankingRowView[] LanRankingRows => lanRankingRows;
        public GameObject LanWaitingContainer => lanWaitingContainer;

        public bool HasStructuredWaitingList => lanWaitingContainer != null && lanWaitingRowRoots != null && lanWaitingRowRoots.Length >= 4;

        public void SetLanWaitingRow(int index, bool visible, Color dotColor, string displayName, bool returned)
        {
            if (lanWaitingRowRoots == null || index < 0 || index >= lanWaitingRowRoots.Length) return;
            GameObject rowRoot = lanWaitingRowRoots[index];
            if (rowRoot != null) rowRoot.SetActive(visible);
            if (!visible) return;

            if (lanWaitingDots != null && index < lanWaitingDots.Length && lanWaitingDots[index] != null)
            {
                lanWaitingDots[index].color = dotColor;
            }
            if (lanWaitingNames != null && index < lanWaitingNames.Length && lanWaitingNames[index] != null)
            {
                lanWaitingNames[index].text = displayName ?? string.Empty;
            }
            if (lanWaitingStatuses != null && index < lanWaitingStatuses.Length && lanWaitingStatuses[index] != null)
            {
                lanWaitingStatuses[index].text = returned ? "已返回" : "结算中…";
                lanWaitingStatuses[index].color = returned ? Emerald : InkMuted;
            }
        }

        public void ApplyFooterMode(int mode)
        {
            if (mainMenuButton == null) return;
            Transform btnTr = mainMenuButton.transform;
            bool isLanHex = mode == FooterModeLanRanking;
            bool isLanWait = mode == FooterModeLanWaiting;

            if (footerSpacer != null && btnTr.parent == footerSpacer.parent)
            {
                if (mode == FooterModeSinglePlayer)
                {
                    btnTr.SetSiblingIndex(0);
                }
                else
                {
                    btnTr.SetAsLastSibling();
                }
            }

            if (mainMenuHexBgObject != null) mainMenuHexBgObject.SetActive(isLanHex);
            if (mainMenuEnLabel != null)
            {
                mainMenuEnLabel.text = "ROOM";
                mainMenuEnLabel.gameObject.SetActive(isLanHex);
            }

            if (mainMenuLayoutElement != null)
            {
                if (isLanHex)
                {
                    mainMenuLayoutElement.minWidth = 172f;
                    mainMenuLayoutElement.preferredWidth = 172f;
                    mainMenuLayoutElement.minHeight = 40f;
                    mainMenuLayoutElement.preferredHeight = 40f;
                }
                else
                {
                    mainMenuLayoutElement.minWidth = 96f;
                    mainMenuLayoutElement.preferredWidth = 112f;
                    mainMenuLayoutElement.minHeight = 36f;
                    mainMenuLayoutElement.preferredHeight = 36f;
                }
            }

            if (mainMenuContentRow != null)
            {
                if (isLanHex)
                {
                    mainMenuContentRow.childAlignment = TextAnchor.MiddleCenter;
                    mainMenuContentRow.padding = new RectOffset(18, 18, 0, 0);
                }
                else if (isLanWait)
                {
                    mainMenuContentRow.childAlignment = TextAnchor.MiddleRight;
                    mainMenuContentRow.padding = new RectOffset(0, 0, 0, 0);
                }
                else
                {
                    mainMenuContentRow.childAlignment = TextAnchor.MiddleLeft;
                    mainMenuContentRow.padding = new RectOffset(0, 0, 0, 0);
                }
            }

            if (mainMenuButtonLabel != null)
            {
                if (isLanHex)
                {
                    mainMenuButtonLabel.text = "返回房间";
                    mainMenuButtonLabel.color = InkOnAccent;
                    mainMenuButtonLabel.alignment = TextAlignmentOptions.Center;
                    mainMenuButton.transition = Selectable.Transition.None;
                }
                else if (isLanWait)
                {
                    mainMenuButtonLabel.text = "退出房间";
                    mainMenuButtonLabel.color = Color.white;
                    mainMenuButtonLabel.alignment = TextAlignmentOptions.MidlineRight;
                    ConfigureGhostColors(mainMenuButton, mainMenuButtonLabel, VermilionDeep, Vermilion);
                }
                else
                {
                    mainMenuButtonLabel.text = "返回主菜单";
                    mainMenuButtonLabel.color = Color.white;
                    mainMenuButtonLabel.alignment = TextAlignmentOptions.MidlineLeft;
                    ConfigureGhostColors(mainMenuButton, mainMenuButtonLabel, InkSecondary, InkPrimary);
                }
            }

            var hexFx = mainMenuButton.GetComponent<PaperHexButtonFxView>();
            if (hexFx != null) hexFx.enabled = isLanHex;

            if (mainMenuContentRow != null)
            {
                var rowRt = mainMenuContentRow.transform as RectTransform;
                if (rowRt != null) LayoutRebuilder.ForceRebuildLayoutImmediate(rowRt);
            }
        }

        private static void ConfigureGhostColors(Button btn, TMP_Text label, Color normal, Color hover)
        {
            btn.targetGraphic = label;
            btn.transition = Selectable.Transition.ColorTint;
            btn.colors = new ColorBlock
            {
                normalColor = normal,
                highlightedColor = hover,
                pressedColor = hover,
                selectedColor = hover,
                disabledColor = new Color(normal.r, normal.g, normal.b, 0.34f),
                colorMultiplier = 1f,
                fadeDuration = 0.08f
            };
        }
    }
}
