using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.UI
{
    public sealed class ArenaResultRankingRowView : MonoBehaviour
    {
        private static readonly Color TransparentPaper = new Color(0.980f, 0.973f, 0.949f, 0f);
        private static readonly Color LocalPaperHighlight = new Color(0.980f, 0.973f, 0.949f, 1f); // #FAF8F2

        [SerializeField] private Image accentBar;
        [SerializeField] private TMP_Text rankText;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Image rowBackgroundImage;
        [SerializeField] private Image rowShadowImage;
        [SerializeField] private Image bottomDividerImage;

        public Image AccentBar => accentBar;
        public TMP_Text RankText => rankText;
        public TMP_Text NameText => nameText;
        public TMP_Text CoinsText => coinsText;
        public TMP_Text StatusText => statusText;

        public void Bind(Color factionColor, int rank, string displayName, int coins, string statusLabel)
        {
            Bind(factionColor, rank, displayName, coins, statusLabel, false);
        }

        public void Bind(Color factionColor, int rank, string displayName, int coins, string statusLabel, bool isLocalPlayer)
        {
            if (accentBar != null) accentBar.color = factionColor;
            if (rankText != null)
            {
                rankText.text = string.Empty;
                rankText.gameObject.SetActive(false);
            }
            if (nameText != null)
            {
                string safeName = displayName ?? string.Empty;
                nameText.text = rank > 0 ? rank + ". " + safeName : safeName;
            }
            if (coinsText != null) coinsText.text = coins + " 币";
            if (statusText != null) statusText.text = statusLabel ?? string.Empty;

            if (rowBackgroundImage != null)
            {
                rowBackgroundImage.color = isLocalPlayer ? LocalPaperHighlight : TransparentPaper;
            }
            if (rowShadowImage != null)
            {
                rowShadowImage.enabled = isLocalPlayer;
            }
            if (bottomDividerImage != null)
            {
                bottomDividerImage.enabled = !isLocalPlayer;
            }
        }
    }
}
