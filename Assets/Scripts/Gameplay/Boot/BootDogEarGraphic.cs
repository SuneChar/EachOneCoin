using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.Boot
{
    public sealed class BootDogEarGraphic : MaskableGraphic, ICanvasRaycastFilter
    {
        public enum CornerPlacement
        {
            TopLeft = 0,
            BottomRight = 1
        }

        public enum RenderLayerMode
        {
            Combined = 0,
            UnderpageOnly = 1,
            FlapOnly = 2
        }

        [SerializeField] private CornerPlacement corner = CornerPlacement.TopLeft;
        [SerializeField] private RenderLayerMode layerMode = RenderLayerMode.Combined;
        [SerializeField] private float foldLegRatio = 0.72f;
        [SerializeField] private Color underpageColor = new Color(0.878f, 0.196f, 0.275f, 1f);
        [SerializeField] private Color dotColor = new Color(1f, 0.91f, 0.93f, 0.18f);
        [SerializeField] private Color flapLightColor = new Color(0.980f, 0.973f, 0.949f, 1f);
        [SerializeField] private Color flapMidColor = new Color(0.910f, 0.890f, 0.839f, 1f);
        [SerializeField] private Color creaseShadowColor = new Color(0.18f, 0.11f, 0.07f, 0.38f);
        [SerializeField] private Color flapDropShadowColor = new Color(0.18f, 0.14f, 0.10f, 0.22f);
        [SerializeField] private bool drawHalftoneDots = true;

        public CornerPlacement Corner => corner;

        public void Configure(
            CornerPlacement placement,
            Color underColor,
            Color halftoneDotColor,
            bool withDots,
            float legRatio = 0.72f,
            RenderLayerMode renderLayer = RenderLayerMode.Combined)
        {
            corner = placement;
            layerMode = renderLayer;
            underpageColor = underColor;
            dotColor = halftoneDotColor;
            drawHalftoneDots = withDots;
            foldLegRatio = Mathf.Clamp(legRatio, 0.45f, 0.92f);
            SetVerticesDirty();
        }

        public bool IsRaycastLocationValid(Vector2 sp, Camera eventCamera)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, sp, eventCamera, out Vector2 local))
            {
                return false;
            }

            Rect r = rectTransform.rect;
            if (r.width <= 1f || r.height <= 1f) return false;
            float leg = Mathf.Min(r.width, r.height) * foldLegRatio;

            if (corner == CornerPlacement.TopLeft)
            {
                float u = local.x - r.xMin;
                float v = r.yMax - local.y;
                // 覆盖彩色内页与翻折纸背（含钢印图标）的完整折角热区
                return u >= 0f && v >= 0f && u <= leg && v <= leg;
            }
            else
            {
                float u = r.xMax - local.x;
                float v = local.y - r.yMin;
                return u >= 0f && v >= 0f && u <= leg && v <= leg;
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            if (r.width <= 2f || r.height <= 2f || color.a <= 0.001f) return;

            float leg = Mathf.Min(r.width, r.height) * foldLegRatio;

            Vector2 o, a, b, t;
            Vector2 shadowOffset;
            if (corner == CornerPlacement.TopLeft)
            {
                o = new Vector2(r.xMin, r.yMax);
                a = new Vector2(r.xMin + leg, r.yMax);
                b = new Vector2(r.xMin, r.yMax - leg);
                // 与 Demo SVG (166,0 -> 162,162 -> 0,166) 对齐：纸背三角从对角折痕翻卷出来
                t = new Vector2(r.xMin + leg * 0.96f, r.yMax - leg * 0.96f);
                shadowOffset = new Vector2(5f, -6f);
            }
            else
            {
                o = new Vector2(r.xMax, r.yMin);
                a = new Vector2(r.xMax - leg, r.yMin);
                b = new Vector2(r.xMax, r.yMin + leg);
                t = new Vector2(r.xMax - leg * 0.96f, r.yMin + leg * 0.96f);
                shadowOffset = new Vector2(-5f, 6f);
            }

            if (layerMode != RenderLayerMode.FlapOnly)
            {
                // 1. 底层 45° 彩色三角内页
                Color32 baseC = MultiplyAlpha(underpageColor);
                AddTriangle(vh, o, a, b, baseC, baseC, baseC);

                // 2. 内页印刷点阵
                if (drawHalftoneDots && dotColor.a > 0.005f)
                {
                    Color32 dc = MultiplyAlpha(dotColor);
                    float step = Mathf.Max(9f, leg / 15f);
                    float radius = step * 0.14f;
                    for (float u = step * 0.5f; u < leg - radius; u += step)
                    {
                        for (float v = step * 0.5f; u + v < leg - step * 0.35f; v += step)
                        {
                            Vector2 p = corner == CornerPlacement.TopLeft
                                ? new Vector2(r.xMin + u, r.yMax - v)
                                : new Vector2(r.xMax - u, r.yMin + v);
                            AddHexDot(vh, p, radius, dc);
                        }
                    }
                }
            }

            if (layerMode != RenderLayerMode.UnderpageOnly)
            {
                // 3. 折痕内投影（投向彩色内页，压在探头小人身体上方形成真实纸夹层阴影）
                Vector2 inward = (o - (a + b) * 0.5f).normalized * (leg * 0.16f);
                Color32 shadowStrong = MultiplyAlpha(creaseShadowColor);
                Color32 shadowZero = new Color32(shadowStrong.r, shadowStrong.g, shadowStrong.b, 0);
                AddQuad(vh, a, b, b + inward, a + inward, shadowStrong, shadowStrong, shadowZero, shadowZero);

                // 4. 翻折纸背外投影（双层柔和纸影）
                Color32 dropA = MultiplyAlpha(flapDropShadowColor);
                Color32 dropSoft = new Color32(dropA.r, dropA.g, dropA.b, (byte)(dropA.a * 0.42f));
                AddTriangle(vh, a + shadowOffset * 1.5f, b + shadowOffset * 1.5f, t + shadowOffset * 1.7f, dropSoft, dropSoft, dropSoft);
                AddTriangle(vh, a + shadowOffset * 0.6f, b + shadowOffset * 0.6f, t + shadowOffset * 0.75f, dropA, dropA, dropA);

                // 5. 翻折暖米白纸背三角（曲面明暗梯度）
                Color32 cLight = MultiplyAlpha(flapLightColor);
                Color32 cMid = MultiplyAlpha(flapMidColor);
                AddTriangle(vh, a, b, t, cLight, cLight, cMid);

                // 6. 折痕亮白细边线
                Vector2 dir = (b - a).normalized;
                Vector2 perp = new Vector2(-dir.y, dir.x) * 0.9f;
                Color32 creaseHighlight = MultiplyAlpha(new Color(1f, 0.996f, 0.98f, 0.88f));
                AddQuad(vh, a - perp, b - perp, b + perp, a + perp, creaseHighlight, creaseHighlight, creaseHighlight, creaseHighlight);
            }
        }

        private Color32 MultiplyAlpha(Color c)
        {
            c.a *= color.a;
            return c;
        }

        private static void AddTriangle(VertexHelper vh, Vector2 p0, Vector2 p1, Vector2 p2, Color32 c0, Color32 c1, Color32 c2)
        {
            int idx = vh.currentVertCount;
            vh.AddVert(p0, c0, Vector2.zero);
            vh.AddVert(p1, c1, Vector2.zero);
            vh.AddVert(p2, c2, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
        }

        private static void AddQuad(VertexHelper vh, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, Color32 c0, Color32 c1, Color32 c2, Color32 c3)
        {
            int idx = vh.currentVertCount;
            vh.AddVert(p0, c0, Vector2.zero);
            vh.AddVert(p1, c1, Vector2.zero);
            vh.AddVert(p2, c2, Vector2.zero);
            vh.AddVert(p3, c3, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }

        private static void AddHexDot(VertexHelper vh, Vector2 center, float radius, Color32 c)
        {
            int centerIdx = vh.currentVertCount;
            vh.AddVert(center, c, Vector2.zero);
            const int segs = 6;
            for (int i = 0; i < segs; i++)
            {
                float rad = i * (Mathf.PI * 2f / segs);
                vh.AddVert(center + new Vector2(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius), c, Vector2.zero);
            }
            for (int i = 0; i < segs; i++)
            {
                vh.AddTriangle(centerIdx, centerIdx + 1 + i, centerIdx + 1 + ((i + 1) % segs));
            }
        }
    }
}
