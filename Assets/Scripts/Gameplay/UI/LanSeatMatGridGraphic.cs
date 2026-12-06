using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.UI
{
    public sealed class LanSeatMatGridGraphic : MaskableGraphic
    {
        [SerializeField] private float cellSize = 24f;
        [SerializeField] private float crosshairInset = 16f;
        [SerializeField] private Color32 backdropColor = new Color32(250, 248, 242, 107);
        [SerializeField] private Color32 gridLineColor = new Color32(31, 34, 40, 12);
        [SerializeField] private Color32 crosshairColor = new Color32(31, 34, 40, 28);

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

#if UNITY_EDITOR
        protected override void Reset()
        {
            base.Reset();
            raycastTarget = false;
        }
#endif

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            if (rect.width <= 0f || rect.height <= 0f) return;

            float step = Mathf.Max(4f, cellSize);
            Color32 bgCol = MultiplyColor(backdropColor, color);
            Color32 gridCol = MultiplyColor(gridLineColor, color);
            Color32 crossCol = MultiplyColor(crosshairColor, color);

            // Translucent warm paper mat backdrop (.seat-mat)
            if (bgCol.a > 0)
            {
                AddQuad(vh, rect.xMin, rect.yMin, rect.xMax, rect.yMax, bgCol);
            }

            float cx = rect.x + rect.width * 0.5f;
            float cy = rect.y + rect.height * 0.5f;
            const float gridHalfThickness = 0.5f;
            const float crossHalfThickness = 0.5f;

            // Vertical grid lines radiating from center
            for (float x = cx + step; x < rect.xMax; x += step)
            {
                AddQuad(vh, x - gridHalfThickness, rect.yMin, x + gridHalfThickness, rect.yMax, gridCol);
            }
            for (float x = cx - step; x > rect.xMin; x -= step)
            {
                AddQuad(vh, x - gridHalfThickness, rect.yMin, x + gridHalfThickness, rect.yMax, gridCol);
            }

            // Horizontal grid lines radiating from center
            for (float y = cy + step; y < rect.yMax; y += step)
            {
                AddQuad(vh, rect.xMin, y - gridHalfThickness, rect.xMax, y + gridHalfThickness, gridCol);
            }
            for (float y = cy - step; y > rect.yMin; y -= step)
            {
                AddQuad(vh, rect.xMin, y - gridHalfThickness, rect.xMax, y + gridHalfThickness, gridCol);
            }

            // Centered 1px crosshair lines inset from edges (.seat-mat::before / ::after)
            float insetX = Mathf.Min(Mathf.Max(0f, crosshairInset), rect.width * 0.45f);
            float insetY = Mathf.Min(Mathf.Max(0f, crosshairInset), rect.height * 0.45f);
            AddQuad(vh, cx - crossHalfThickness, rect.yMin + insetY, cx + crossHalfThickness, rect.yMax - insetY, crossCol);
            AddQuad(vh, rect.xMin + insetX, cy - crossHalfThickness, rect.xMax - insetX, cy + crossHalfThickness, crossCol);
        }

        private static Color32 MultiplyColor(Color32 baseColor, Color tint)
        {
            byte r = (byte)Mathf.Clamp(Mathf.RoundToInt(baseColor.r * tint.r), 0, 255);
            byte g = (byte)Mathf.Clamp(Mathf.RoundToInt(baseColor.g * tint.g), 0, 255);
            byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(baseColor.b * tint.b), 0, 255);
            byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(baseColor.a * tint.a), 0, 255);
            return new Color32(r, g, b, a);
        }

        private static void AddQuad(VertexHelper vh, float x0, float y0, float x1, float y1, Color32 c)
        {
            int start = vh.currentVertCount;
            vh.AddVert(new Vector3(x0, y0, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(x0, y1, 0f), c, Vector2.up);
            vh.AddVert(new Vector3(x1, y1, 0f), c, Vector2.one);
            vh.AddVert(new Vector3(x1, y0, 0f), c, Vector2.right);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
