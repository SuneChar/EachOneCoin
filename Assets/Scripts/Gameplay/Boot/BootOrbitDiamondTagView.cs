using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.Boot
{
    public sealed class BootOrbitDiamondTagView : MonoBehaviour
    {
        [SerializeField] private RectTransform rootRect;
        [SerializeField] private Image pillBorderImage;
        [SerializeField] private Image pillFillImage;
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private CanvasGroup canvasGroup;

        private float targetAlpha;
        private float currentWidth = 72f;
        private bool hasCachedInfo;
        private bool cachedVisible;
        private bool cachedOccupied;
        private int cachedFactionIndex = -1;
        private string cachedRole;
        private string cachedName;
        private BootMenuThemeConfig cachedTheme;

        public RectTransform RectTransform => rootRect != null ? rootRect : (transform as RectTransform);

        private void Awake()
        {
            if (rootRect == null) rootRect = transform as RectTransform;
        }

        private void Update()
        {
            if (canvasGroup == null) return;
            float diff = Mathf.Abs(canvasGroup.alpha - targetAlpha);
            if (diff <= 0.001f)
            {
                if (canvasGroup.alpha != targetAlpha) canvasGroup.alpha = targetAlpha;
                return;
            }
            canvasGroup.alpha = Mathf.Lerp(canvasGroup.alpha, targetAlpha, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
        }

        public void SetNodeInfo(BootOrbitNodeInfo info, BootPlayMode mode, BootMenuThemeConfig theme, bool immediate = false)
        {
            // 单机模式彻底取消名字框；仅联机模式显示 P1·名字
            bool visible = mode == BootPlayMode.Lan;
            targetAlpha = visible ? (info.IsOccupied ? 1f : 0.78f) : 0f;
            if (immediate && canvasGroup != null) canvasGroup.alpha = targetAlpha;

            string role = string.IsNullOrEmpty(info.RoleTag) ? ("P" + (info.SlotIndex + 1)) : info.RoleTag;
            string namePart = string.IsNullOrEmpty(info.DisplayName) ? "等待加入" : info.DisplayName;

            if (hasCachedInfo
                && cachedVisible == visible
                && cachedOccupied == info.IsOccupied
                && cachedFactionIndex == info.FactionIndex
                && cachedTheme == theme
                && string.Equals(cachedRole, role, System.StringComparison.Ordinal)
                && string.Equals(cachedName, namePart, System.StringComparison.Ordinal))
            {
                return;
            }

            hasCachedInfo = true;
            cachedVisible = visible;
            cachedOccupied = info.IsOccupied;
            cachedFactionIndex = info.FactionIndex;
            cachedTheme = theme;
            cachedRole = role;
            cachedName = namePart;

            Color accent = theme != null ? theme.GetFactionColor(info.FactionIndex) : new Color(0.878f, 0.196f, 0.275f, 1f);
            if (pillBorderImage != null) pillBorderImage.color = accent;
            if (pillFillImage != null) pillFillImage.color = new Color(0.953f, 0.941f, 0.906f, 0.96f);

            if (labelText != null && visible)
            {
                labelText.text = role + "·" + namePart;
                labelText.overflowMode = TextOverflowModes.Ellipsis;
                labelText.enableWordWrapping = false;
                if (theme != null) labelText.color = info.IsOccupied ? theme.inkPrimary : theme.inkSecondary;

                // 针对最长 12 字中文昵称自适应宽度，超出平滑省略号
                float prefW = Mathf.Clamp(labelText.preferredWidth + 18f, 62f, 166f);
                currentWidth = prefW;
                if (rootRect != null)
                {
                    rootRect.sizeDelta = new Vector2(prefW, 21f);
                }
            }
        }

        public void SetAnchoredPositionOutward(Vector2 orbitNodePos)
        {
            var rt = RectTransform;
            if (rt == null) return;

            // 根据胶囊实时半宽动态沿法线外推，确保长昵称既清晰又不遮挡菱形与金币
            Vector2 dir = orbitNodePos.sqrMagnitude > 1f ? orbitNodePos.normalized : Vector2.right;
            float pushX = currentWidth * 0.5f + 16f;
            float pushY = 23f;
            rt.anchoredPosition = orbitNodePos + new Vector2(dir.x * pushX, dir.y * pushY);
            if (rt.localRotation != Quaternion.identity)
            {
                rt.localRotation = Quaternion.identity;
            }
        }
    }
}
