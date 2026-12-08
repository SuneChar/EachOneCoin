using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.Boot
{
    public sealed class BootPageFlipGraphic : MaskableGraphic
    {
        public enum FlipCorner
        {
            TopLeft = 0,
            BottomRight = 1
        }

        private const int CurveSteps = 8;
        private const float InvSqrt2 = 0.70710678f;

        // 温润厚卡纸背色板（克制不刺眼，带真实纸张弯曲明暗梯度）
        private static readonly Color32 PaperCreaseColor = new Color32(232, 225, 209, 255); // #E8E1D1
        private static readonly Color32 PaperBellyColor = new Color32(216, 207, 188, 255);  // #D8CFBC
        private static readonly Color32 PaperTipColor = new Color32(236, 230, 216, 255);    // #ECE6D8
        private static readonly Color32 FlapEdgeBorder = new Color32(138, 126, 108, 118);
        private static readonly Color32 CreaseSoftLine = new Color32(248, 244, 234, 132);
        private static readonly Color32 InnerCreaseShadow = new Color32(34, 24, 16, 92);
        private static readonly Color32 OuterShadowNear = new Color32(38, 28, 18, 68);
        private static readonly Color32 OuterShadowFar = new Color32(38, 28, 18, 28);

        private readonly Vector2[] _perimeterLocal = new Vector2[CurveSteps * 2 + 1];
        private readonly Color32[] _perimeterColors = new Color32[CurveSteps * 2 + 1];
        private readonly Vector2[] _revealPoly = new Vector2[6];

        private FlipCorner _corner = FlipCorner.TopLeft;
        private float _progress;
        private bool _visible;
        private Color _revealColor = new Color(0.937f, 0.925f, 0.886f, 1f);
        private Color _revealDotColor = new Color(1f, 1f, 1f, 0.14f);
        private bool _drawRevealDots;

#if UNITY_EDITOR
        protected override void Reset()
        {
            base.Reset();
            raycastTarget = false;
        }
#endif

        protected override void OnEnable()
        {
            base.OnEnable();
            raycastTarget = false;
            SetVerticesDirty();
        }

        public void SetRevealStyle(Color revealUnderpageColor, Color revealDotColor, bool drawDots)
        {
            _revealColor = revealUnderpageColor;
            _revealDotColor = revealDotColor;
            _drawRevealDots = drawDots;
            SetVerticesDirty();
        }

        public void SetFlipProgress(FlipCorner corner, float normalizedProgress, bool visible)
        {
            float clamped = Mathf.Clamp01(normalizedProgress);
            if (_corner == corner && Mathf.Approximately(_progress, clamped) && _visible == visible)
            {
                return;
            }

            _corner = corner;
            _progress = clamped;
            _visible = visible;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!_visible || _progress <= 0.0005f || _progress >= 0.9995f || color.a <= 0.001f)
            {
                return;
            }

            Rect rect = rectTransform.rect;
            float w = rect.width;
            float h = rect.height;
            if (w <= 1f || h <= 1f)
            {
                return;
            }

            // 对角截距 d 从 0 推进至 W + H：TopLeft 为左上->右下，BottomRight 为右下->左上
            float d = _progress * (w + h);
            float alphaScale = color.a;

            // 1. 已揭露的目标页面半平面（u + v <= d）+ 可选细腻印刷点阵
            DrawRevealedUnderpage(vh, rect, w, h, d, alphaScale);

            // 折痕两端点 p1 (顶/底边或侧边) 与 p2 (侧边或对边)
            Vector2 p1 = new Vector2(d <= w ? d : w, d <= w ? 0f : d - w);
            Vector2 p2 = new Vector2(d <= h ? 0f : d - h, d <= h ? d : h);

            float creaseLen = Vector2.Distance(p1, p2);
            if (creaseLen <= 0.5f)
            {
                return;
            }

            Vector2 mid = (p1 + p2) * 0.5f;
            // 翻折纸瓣长度随进度起落自然收放，最大不超过 230px，临近终点优雅滑出
            float endFade = Mathf.Clamp01((1f - _progress) / 0.14f);
            float startGrow = Mathf.Clamp01(_progress / 0.08f);
            float flapAlpha = alphaScale * Mathf.Min(1f, startGrow * 1.1f);
            float flapLen = Mathf.Min(230f, creaseLen * 0.36f) * Mathf.Lerp(0.45f, 1f, endFade);
            Vector2 tip = new Vector2(mid.x + flapLen * InvSqrt2, mid.y + flapLen * InvSqrt2);

            // 2. 折痕后侧投射在新页面上的内折暗带（增强翻开的纸层纵深感）
            DrawInnerCreaseShadowBand(vh, rect, p1, p2, flapAlpha * endFade);

            // 3. 折瓣前方投射在旧页面上的双层柔和暖褐落影
            DrawOuterFlapShadows(vh, rect, p1, p2, tip, flapAlpha * endFade);

            // 4. 温润厚卡纸背折瓣（10 段贝塞尔微曲边 + 柔和曲率暗部梯度）
            DrawFoldedPaperFlap(vh, rect, p1, p2, mid, tip, flapAlpha * endFade);

            // 5. 克制柔和的暖米折痕压线
            DrawCreaseSoftLine(vh, rect, p1, p2, flapAlpha * endFade);
        }

        private void DrawRevealedUnderpage(VertexHelper vh, Rect rect, float w, float h, float d, float alphaScale)
        {
            int count = 0;
            _revealPoly[count++] = new Vector2(0f, 0f);
            if (d <= w)
            {
                _revealPoly[count++] = new Vector2(d, 0f);
            }
            else
            {
                _revealPoly[count++] = new Vector2(w, 0f);
                _revealPoly[count++] = new Vector2(w, Mathf.Min(h, d - w));
            }

            if (d > h)
            {
                _revealPoly[count++] = new Vector2(Mathf.Min(w, d - h), h);
                _revealPoly[count++] = new Vector2(0f, h);
            }
            else
            {
                _revealPoly[count++] = new Vector2(0f, d);
            }

            if (count < 3) return;

            Color rc = _revealColor;
            rc.a *= alphaScale;
            Color32 col = rc;

            int baseIdx = vh.currentVertCount;
            for (int i = 0; i < count; i++)
            {
                Vector2 lp = CornerToLocal(rect, _revealPoly[i]);
                vh.AddVert(new Vector3(lp.x, lp.y, 0f), col, Vector4.zero);
            }
            for (int i = 1; i < count - 1; i++)
            {
                vh.AddTriangle(baseIdx, baseIdx + i, baseIdx + i + 1);
            }

            // 细腻点阵网屏（放宽网格步长大幅压低 CPU 顶点量，避免翻页期间顶点尖峰）
            if (_drawRevealDots && _revealDotColor.a > 0.004f)
            {
                Color dc = _revealDotColor;
                dc.a *= alphaScale;
                Color32 dotCol = dc;
                float step = Mathf.Max(96f, Mathf.Min(w, h) / 8f);
                float dotR = Mathf.Min(5.5f, step * 0.055f);
                float maxU = Mathf.Min(w, d - dotR);
                for (float u = step * 0.5f; u < maxU; u += step)
                {
                    float maxV = Mathf.Min(h, d - u - step * 0.35f);
                    for (float v = step * 0.5f; v < maxV; v += step)
                    {
                        Vector2 lp = CornerToLocal(rect, new Vector2(u, v));
                        AddDiamondDot(vh, lp, dotR, dotCol);
                    }
                }
            }
        }

        private void DrawInnerCreaseShadowBand(VertexHelper vh, Rect rect, Vector2 p1, Vector2 p2, float alphaScale)
        {
            if (alphaScale <= 0.005f) return;
            float bandWidth = Mathf.Clamp(Vector2.Distance(p1, p2) * 0.045f, 16f, 42f);
            Vector2 inward = new Vector2(-InvSqrt2, -InvSqrt2) * bandWidth;

            Vector2 lp1 = CornerToLocal(rect, p1);
            Vector2 lp2 = CornerToLocal(rect, p2);
            Vector2 lp1In = CornerToLocal(rect, p1 + inward);
            Vector2 lp2In = CornerToLocal(rect, p2 + inward);

            Color32 cStrong = ScaleAlpha(InnerCreaseShadow, alphaScale);
            Color32 cZero = new Color32(cStrong.r, cStrong.g, cStrong.b, 0);

            int idx = vh.currentVertCount;
            vh.AddVert(new Vector3(lp1.x, lp1.y, 0f), cStrong, Vector4.zero);
            vh.AddVert(new Vector3(lp2.x, lp2.y, 0f), cStrong, Vector4.zero);
            vh.AddVert(new Vector3(lp2In.x, lp2In.y, 0f), cZero, Vector4.zero);
            vh.AddVert(new Vector3(lp1In.x, lp1In.y, 0f), cZero, Vector4.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }

        private void DrawOuterFlapShadows(VertexHelper vh, Rect rect, Vector2 p1, Vector2 p2, Vector2 tip, float alphaScale)
        {
            if (alphaScale <= 0.005f) return;
            float len = Vector2.Distance(p1, p2);
            float nearOff = Mathf.Clamp(len * 0.024f, 6f, 16f);
            float farOff = nearOff * 2.15f;

            Vector2 lp1 = CornerToLocal(rect, p1);
            Vector2 lp2 = CornerToLocal(rect, p2);

            // 远层柔影
            Vector2 lTipFar = CornerToLocal(rect, new Vector2(tip.x + farOff, tip.y + farOff));
            Color32 farBase = ScaleAlpha(OuterShadowFar, alphaScale);
            Color32 farTip = new Color32(farBase.r, farBase.g, farBase.b, 0);
            AddTri(vh, lp1, lTipFar, lp2, farBase, farTip, farBase);

            // 近层实影
            Vector2 lTipNear = CornerToLocal(rect, new Vector2(tip.x + nearOff, tip.y + nearOff));
            Color32 nearBase = ScaleAlpha(OuterShadowNear, alphaScale);
            Color32 nearTip = ScaleAlpha(OuterShadowFar, alphaScale * 0.6f);
            AddTri(vh, lp1, lTipNear, lp2, nearBase, nearTip, nearBase);
        }

        private void DrawFoldedPaperFlap(
            VertexHelper vh,
            Rect rect,
            Vector2 p1,
            Vector2 p2,
            Vector2 mid,
            Vector2 tip,
            float alphaScale)
        {
            if (alphaScale <= 0.005f) return;

            Vector2 ctrl1 = Vector2.Lerp((p1 + tip) * 0.5f, mid, 0.11f);
            Vector2 ctrl2 = Vector2.Lerp((p2 + tip) * 0.5f, mid, 0.11f);

            int count = CurveSteps * 2 + 1;
            for (int i = 0; i <= CurveSteps; i++)
            {
                float t = i / (float)CurveSteps;
                float u = 1f - t;
                Vector2 pt = (u * u) * p1 + (2f * u * t) * ctrl1 + (t * t) * tip;
                _perimeterLocal[i] = CornerToLocal(rect, pt);
                // 折痕 -> 中腹微暗 -> 纸尖柔亮，模拟真实纸面受光弯曲
                Color32 c = t < 0.5f
                    ? LerpColor32(PaperCreaseColor, PaperBellyColor, t * 2f)
                    : LerpColor32(PaperBellyColor, PaperTipColor, (t - 0.5f) * 2f);
                _perimeterColors[i] = ScaleAlpha(c, alphaScale);
            }

            for (int i = 1; i <= CurveSteps; i++)
            {
                float t = i / (float)CurveSteps;
                float u = 1f - t;
                Vector2 pt = (u * u) * tip + (2f * u * t) * ctrl2 + (t * t) * p2;
                int dst = CurveSteps + i;
                _perimeterLocal[dst] = CornerToLocal(rect, pt);
                Color32 c = t < 0.5f
                    ? LerpColor32(PaperTipColor, PaperBellyColor, t * 2f)
                    : LerpColor32(PaperBellyColor, PaperCreaseColor, (t - 0.5f) * 2f);
                _perimeterColors[dst] = ScaleAlpha(c, alphaScale);
            }

            Vector2 lMid = CornerToLocal(rect, mid);
            Color32 midCol = ScaleAlpha(PaperBellyColor, alphaScale);

            int centerIdx = vh.currentVertCount;
            vh.AddVert(new Vector3(lMid.x, lMid.y, 0f), midCol, Vector4.zero);

            for (int i = 0; i < count; i++)
            {
                vh.AddVert(new Vector3(_perimeterLocal[i].x, _perimeterLocal[i].y, 0f), _perimeterColors[i], Vector4.zero);
            }

            for (int i = 0; i < count - 1; i++)
            {
                vh.AddTriangle(centerIdx, centerIdx + 1 + i, centerIdx + 2 + i);
            }

            Color32 edgeCol = ScaleAlpha(FlapEdgeBorder, alphaScale);
            for (int i = 0; i < count - 1; i++)
            {
                AddLineSegment(vh, _perimeterLocal[i], _perimeterLocal[i + 1], 1.0f, edgeCol);
            }
        }

        private void DrawCreaseSoftLine(VertexHelper vh, Rect rect, Vector2 p1, Vector2 p2, float alphaScale)
        {
            if (alphaScale <= 0.005f) return;
            Vector2 lp1 = CornerToLocal(rect, p1);
            Vector2 lp2 = CornerToLocal(rect, p2);
            AddLineSegment(vh, lp1, lp2, 1.25f, ScaleAlpha(CreaseSoftLine, alphaScale));
        }

        private Vector2 CornerToLocal(Rect rect, Vector2 uv)
        {
            if (_corner == FlipCorner.TopLeft)
            {
                return new Vector2(rect.xMin + uv.x, rect.yMax - uv.y);
            }
            return new Vector2(rect.xMax - uv.x, rect.yMin + uv.y);
        }

        private static void AddTri(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color32 ca, Color32 cb, Color32 cc)
        {
            int idx = vh.currentVertCount;
            vh.AddVert(new Vector3(a.x, a.y, 0f), ca, Vector4.zero);
            vh.AddVert(new Vector3(b.x, b.y, 0f), cb, Vector4.zero);
            vh.AddVert(new Vector3(c.x, c.y, 0f), cc, Vector4.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
        }

        private static void AddDiamondDot(VertexHelper vh, Vector2 c, float r, Color32 col)
        {
            int idx = vh.currentVertCount;
            vh.AddVert(new Vector3(c.x, c.y + r, 0f), col, Vector4.zero);
            vh.AddVert(new Vector3(c.x + r, c.y, 0f), col, Vector4.zero);
            vh.AddVert(new Vector3(c.x, c.y - r, 0f), col, Vector4.zero);
            vh.AddVert(new Vector3(c.x - r, c.y, 0f), col, Vector4.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }

        private static void AddLineSegment(VertexHelper vh, Vector2 p0, Vector2 p1, float width, Color32 col)
        {
            if (col.a == 0) return;
            Vector2 delta = p1 - p0;
            float len = delta.magnitude;
            if (len <= 0.01f) return;

            Vector2 n = new Vector2(-delta.y, delta.x) * (0.5f * width / len);
            int idx = vh.currentVertCount;
            vh.AddVert(new Vector3(p0.x - n.x, p0.y - n.y, 0f), col, Vector4.zero);
            vh.AddVert(new Vector3(p0.x + n.x, p0.y + n.y, 0f), col, Vector4.zero);
            vh.AddVert(new Vector3(p1.x + n.x, p1.y + n.y, 0f), col, Vector4.zero);
            vh.AddVert(new Vector3(p1.x - n.x, p1.y - n.y, 0f), col, Vector4.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }

        private static Color32 LerpColor32(Color32 a, Color32 b, float t)
        {
            float clamped = Mathf.Clamp01(t);
            return new Color32(
                (byte)Mathf.RoundToInt(Mathf.Lerp(a.r, b.r, clamped)),
                (byte)Mathf.RoundToInt(Mathf.Lerp(a.g, b.g, clamped)),
                (byte)Mathf.RoundToInt(Mathf.Lerp(a.b, b.b, clamped)),
                (byte)Mathf.RoundToInt(Mathf.Lerp(a.a, b.a, clamped))
            );
        }

        private static Color32 ScaleAlpha(Color32 c, float alphaScale)
        {
            byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(c.a * Mathf.Clamp01(alphaScale)), 0, 255);
            return new Color32(c.r, c.g, c.b, a);
        }
    }
}
