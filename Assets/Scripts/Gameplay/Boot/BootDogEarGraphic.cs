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

        private const int FlapCurveSteps = 6;
        private static readonly Vector2[] HexUnitOffsets =
        {
            new Vector2(1f, 0f),
            new Vector2(0.5f, 0.8660254f),
            new Vector2(-0.5f, 0.8660254f),
            new Vector2(-1f, 0f),
            new Vector2(-0.5f, -0.8660254f),
            new Vector2(0.5f, -0.8660254f)
        };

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

        private float expandScale = 1f;
        private float liftProgress;
        private readonly Vector2[] flapCurvePts = new Vector2[FlapCurveSteps * 2 + 1];
        private readonly Color32[] flapCurveCols = new Color32[FlapCurveSteps * 2 + 1];

        public CornerPlacement Corner => corner;
        public RenderLayerMode LayerMode => layerMode;
        public float ExpandScale => expandScale;
        public float LiftProgress => liftProgress;

        public void SetPeelState(float expand, float lift)
        {
            float clampedExpand = Mathf.Clamp(expand, 0.5f, 1.6f);
            float clampedLift = Mathf.Clamp01(lift);
            if (Mathf.Approximately(expandScale, clampedExpand) && Mathf.Approximately(liftProgress, clampedLift))
            {
                return;
            }

            expandScale = clampedExpand;
            liftProgress = clampedLift;
            SetVerticesDirty();
        }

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
            float leg = Mathf.Min(r.width, r.height) * foldLegRatio * expandScale;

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

            float baseLeg = Mathf.Min(r.width, r.height) * foldLegRatio;
            float leg = baseLeg * expandScale;
            float tipRatio = Mathf.Lerp(0.96f, 0.985f, liftProgress);
            float shadowScale = Mathf.Lerp(1f, 1.55f, liftProgress);

            Vector2 o, a, b, t;
            Vector2 shadowOffset;
            if (corner == CornerPlacement.TopLeft)
            {
                o = new Vector2(r.xMin, r.yMax);
                a = new Vector2(r.xMin + leg, r.yMax);
                b = new Vector2(r.xMin, r.yMax - leg);
                // 与 Demo SVG (166,0 -> 162,162 -> 0,166) 对齐：纸背三角随折痕推进放大并同步向页内翻卷
                t = new Vector2(r.xMin + leg * tipRatio, r.yMax - leg * tipRatio);
                shadowOffset = new Vector2(5f, -6f) * shadowScale;
            }
            else
            {
                o = new Vector2(r.xMax, r.yMin);
                a = new Vector2(r.xMax - leg, r.yMin);
                b = new Vector2(r.xMax, r.yMin + leg);
                t = new Vector2(r.xMax - leg * tipRatio, r.yMin + leg * tipRatio);
                shadowOffset = new Vector2(-5f, 6f) * shadowScale;
            }

            if (layerMode != RenderLayerMode.FlapOnly)
            {
                // 1. 底层 45° 彩色三角内页（随 leg 扩大覆盖区域，遮挡下方纸质背景）
                Color32 baseC = MultiplyAlpha(underpageColor);
                AddTriangle(vh, o, a, b, baseC, baseC, baseC);

                // 2. 内页印刷点阵（步长与点径严格锁定基准 baseLeg，采用奇偶行交错半调排布，悬停扩张时背景点阵静止不缩放）
                if (drawHalftoneDots && dotColor.a > 0.005f)
                {
                    Color32 dc = MultiplyAlpha(dotColor);
                    float step = Mathf.Max(5.5f, baseLeg / 25f);
                    float radius = step * 0.185f;
                    float fadeBand = step * 0.75f;
                    float limit = leg - radius;
                    for (int row = 0; ; row++)
                    {
                        float u = (row + 0.5f) * step;
                        if (u >= limit) break;
                        float rowOffset = (row & 1) != 0 ? step * 0.5f : 0f;
                        for (int col = 0; ; col++)
                        {
                            float v = (col + 0.5f) * step + rowOffset;
                            float distFromCrease = leg - (u + v);
                            if (distFromCrease <= radius) break;
                            float revealAlpha = Mathf.Clamp01((distFromCrease - radius) / fadeBand);
                            byte aByte = (byte)Mathf.RoundToInt(dc.a * revealAlpha);
                            if (aByte == 0) continue;
                            Color32 dotC = new Color32(dc.r, dc.g, dc.b, aByte);
                            Vector2 p = corner == CornerPlacement.TopLeft
                                ? new Vector2(r.xMin + u, r.yMax - v)
                                : new Vector2(r.xMax - u, r.yMin + v);
                            AddHexDot(vh, p, radius, dotC);
                        }
                    }
                }
            }

            if (layerMode != RenderLayerMode.UnderpageOnly)
            {
                Vector2 mid = (a + b) * 0.5f;

                // 3. 折痕内投影（投向彩色内页，随折痕推进同步加宽，压在探头小人身体上方形成真实纸夹层阴影）
                float innerShadowRatio = Mathf.Lerp(0.16f, 0.21f, liftProgress);
                Vector2 inward = (o - mid).normalized * (leg * innerShadowRatio);
                Color32 shadowStrong = MultiplyAlpha(creaseShadowColor);
                Color32 shadowZero = new Color32(shadowStrong.r, shadowStrong.g, shadowStrong.b, 0);
                AddQuad(vh, a, b, b + inward, a + inward, shadowStrong, shadowStrong, shadowZero, shadowZero);

                // 4. 翻折纸背外投影（以折痕为铰链、纸尖抬升最深的双层柔和纸影）
                Color32 dropA = MultiplyAlpha(flapDropShadowColor);
                Color32 dropSoft = new Color32(dropA.r, dropA.g, dropA.b, (byte)(dropA.a * Mathf.Lerp(0.42f, 0.36f, liftProgress)));
                Color32 dropSoftTip = new Color32(dropA.r, dropA.g, dropA.b, (byte)(dropSoft.a * 0.55f));
                AddTriangle(vh, a + shadowOffset * 0.55f, b + shadowOffset * 0.55f, t + shadowOffset * 1.75f, dropSoft, dropSoft, dropSoftTip);
                AddTriangle(vh, a + shadowOffset * 0.25f, b + shadowOffset * 0.25f, t + shadowOffset * 0.85f, dropA, dropA, dropA);

                // 5. 翻折暖米白纸背（静止利落三角，悬停抬升叠加柔和二次贝塞尔纸页微卷与曲面明暗）
                Color32 cLight = MultiplyAlpha(flapLightColor);
                Color32 cMid = MultiplyAlpha(flapMidColor);
                if (liftProgress <= 0.001f)
                {
                    AddTriangle(vh, a, b, t, cLight, cLight, cMid);
                }
                else
                {
                    AddCurvedPaperFlap(vh, a, b, mid, t, cLight, cMid, liftProgress);
                }

                // 6. 折痕亮白细边线（保持恒定锐利线宽，不随翻折拉伸发虚）
                Vector2 dir = (b - a).normalized;
                Vector2 perp = new Vector2(-dir.y, dir.x) * 0.9f;
                Color32 creaseHighlight = MultiplyAlpha(new Color(1f, 0.996f, 0.98f, 0.88f));
                AddQuad(vh, a - perp, b - perp, b + perp, a + perp, creaseHighlight, creaseHighlight, creaseHighlight, creaseHighlight);
            }
        }

        private void AddCurvedPaperFlap(
            VertexHelper vh,
            Vector2 a,
            Vector2 b,
            Vector2 mid,
            Vector2 t,
            Color32 cLight,
            Color32 cMid,
            float lift)
        {
            float curl = 0.045f * lift;
            Vector2 ctrlA = Vector2.Lerp((a + t) * 0.5f, mid, curl);
            Vector2 ctrlB = Vector2.Lerp((b + t) * 0.5f, mid, curl);
            Color32 cBelly = LerpColor32(cLight, cMid, 0.62f);
            Color32 cTip = LerpColor32(cMid, cLight, 0.22f * lift);

            int totalPts = FlapCurveSteps * 2 + 1;
            for (int i = 0; i <= FlapCurveSteps; i++)
            {
                float s = i / (float)FlapCurveSteps;
                float u = 1f - s;
                flapCurvePts[i] = (u * u) * a + (2f * u * s) * ctrlA + (s * s) * t;
                flapCurveCols[i] = s < 0.5f
                    ? LerpColor32(cLight, cBelly, s * 2f)
                    : LerpColor32(cBelly, cTip, (s - 0.5f) * 2f);
            }

            for (int i = 1; i <= FlapCurveSteps; i++)
            {
                float s = i / (float)FlapCurveSteps;
                float u = 1f - s;
                int dst = FlapCurveSteps + i;
                flapCurvePts[dst] = (u * u) * t + (2f * u * s) * ctrlB + (s * s) * b;
                flapCurveCols[dst] = s < 0.5f
                    ? LerpColor32(cTip, cBelly, s * 2f)
                    : LerpColor32(cBelly, cLight, (s - 0.5f) * 2f);
            }

            int centerIdx = vh.currentVertCount;
            vh.AddVert(mid, cLight, Vector2.zero);
            for (int i = 0; i < totalPts; i++)
            {
                vh.AddVert(flapCurvePts[i], flapCurveCols[i], Vector2.zero);
            }
            for (int i = 0; i < totalPts - 1; i++)
            {
                vh.AddTriangle(centerIdx, centerIdx + 1 + i, centerIdx + 2 + i);
            }
        }

        private static Color32 LerpColor32(Color32 c0, Color32 c1, float t)
        {
            float clamped = Mathf.Clamp01(t);
            return new Color32(
                (byte)Mathf.RoundToInt(Mathf.Lerp(c0.r, c1.r, clamped)),
                (byte)Mathf.RoundToInt(Mathf.Lerp(c0.g, c1.g, clamped)),
                (byte)Mathf.RoundToInt(Mathf.Lerp(c0.b, c1.b, clamped)),
                (byte)Mathf.RoundToInt(Mathf.Lerp(c0.a, c1.a, clamped)));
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
            for (int i = 0; i < 6; i++)
            {
                Vector2 dir = HexUnitOffsets[i];
                vh.AddVert(new Vector3(center.x + dir.x * radius, center.y + dir.y * radius, 0f), c, Vector2.zero);
            }
            for (int i = 0; i < 6; i++)
            {
                vh.AddTriangle(centerIdx, centerIdx + 1 + i, centerIdx + 1 + ((i + 1) % 6));
            }
        }
    }
}
