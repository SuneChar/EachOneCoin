using System;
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

        private const int CurveSteps = 6;
        private const float InvSqrt2 = 0.70710678f;

        private static readonly Color32 CreasePaperColor = new Color32(250, 248, 242, 255); // #FAF8F2
        private static readonly Color32 TipPaperColor = new Color32(231, 225, 211, 255);    // #E7E1D3
        private static readonly Color32 FlapEdgeBorder = new Color32(148, 138, 120, 115);
        private static readonly Color32 CreaseWhiteLine = new Color32(255, 254, 248, 232);
        private static readonly Color32 ShadowDarkBrown = new Color32(34, 24, 15, 72);
        private static readonly Color32 ShadowFadeBrown = new Color32(34, 24, 15, 16);

        private readonly Vector2[] _perimeterLocal = new Vector2[CurveSteps * 2 + 1];
        private readonly Color32[] _perimeterColors = new Color32[CurveSteps * 2 + 1];

        private FlipCorner _corner = FlipCorner.TopLeft;
        private float _progress;
        private bool _visible;

        protected override void Reset()
        {
            base.Reset();
            raycastTarget = false;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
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

            // 对角截距 d 从 0 扫过全屏 W + H
            float d = _progress * (w + h);

            // 在统一角落局部坐标系 (u in [0, W], v in [0, H]) 计算 45° 折痕两端点
            Vector2 p1 = new Vector2(d <= w ? d : w, d <= w ? 0f : d - w);
            Vector2 p2 = new Vector2(d <= h ? 0f : d - h, d <= h ? d : h);

            float creaseLen = Vector2.Distance(p1, p2);
            if (creaseLen <= 0.5f)
            {
                return;
            }

            Vector2 mid = (p1 + p2) * 0.5f;
            float flapLen = Mathf.Min(240f, creaseLen * 0.38f);
            Vector2 tip = new Vector2(mid.x + flapLen * InvSqrt2, mid.y + flapLen * InvSqrt2);

            float alphaScale = color.a;

            // 1. 折瓣下方偏移投影暗三角（半透明深褐，位于未翻折一侧）
            DrawUnderFlapShadowTriangle(vh, rect, p1, p2, tip, alphaScale);

            // 2. 翻折纸背暖米渐变三角形（#FAF8F2 -> #E7E1D3，带微弧纸边）
            DrawFoldedPaperFlap(vh, rect, p1, p2, mid, tip, alphaScale);

            // 3. 沿 45° 折痕的一道锐利亮白折痕线
            DrawCreaseHighlightLine(vh, rect, p1, p2, alphaScale);
        }

        private void DrawUnderFlapShadowTriangle(
            VertexHelper vh,
            Rect rect,
            Vector2 p1,
            Vector2 p2,
            Vector2 tip,
            float alphaScale)
        {
            float offset = Mathf.Clamp(Vector2.Distance(p1, p2) * 0.032f, 6f, 18f);
            Vector2 shadowTip = new Vector2(tip.x + offset, tip.y + offset);

            Vector2 lp1 = CornerToLocal(rect, p1);
            Vector2 lp2 = CornerToLocal(rect, p2);
            Vector2 lTip = CornerToLocal(rect, shadowTip);

            Color32 cBase = ScaleAlpha(ShadowDarkBrown, alphaScale);
            Color32 cTip = ScaleAlpha(ShadowFadeBrown, alphaScale);

            int idx = vh.currentVertCount;
            vh.AddVert(new Vector3(lp1.x, lp1.y, 0f), cBase, Vector4.zero);
            vh.AddVert(new Vector3(lTip.x, lTip.y, 0f), cTip, Vector4.zero);
            vh.AddVert(new Vector3(lp2.x, lp2.y, 0f), cBase, Vector4.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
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
            // 轻微向折痕内敛的二次贝塞尔控制点，还原真实特种纸张弯折张力
            Vector2 ctrl1 = Vector2.Lerp((p1 + tip) * 0.5f, mid, 0.08f);
            Vector2 ctrl2 = Vector2.Lerp((p2 + tip) * 0.5f, mid, 0.08f);

            int count = CurveSteps * 2 + 1;
            for (int i = 0; i <= CurveSteps; i++)
            {
                float t = i / (float)CurveSteps;
                float u = 1f - t;
                Vector2 pt = (u * u) * p1 + (2f * u * t) * ctrl1 + (t * t) * tip;
                _perimeterLocal[i] = CornerToLocal(rect, pt);
                _perimeterColors[i] = ScaleAlpha(LerpColor32(CreasePaperColor, TipPaperColor, t), alphaScale);
            }

            for (int i = 1; i <= CurveSteps; i++)
            {
                float t = i / (float)CurveSteps;
                float u = 1f - t;
                Vector2 pt = (u * u) * tip + (2f * u * t) * ctrl2 + (t * t) * p2;
                int dst = CurveSteps + i;
                _perimeterLocal[dst] = CornerToLocal(rect, pt);
                _perimeterColors[dst] = ScaleAlpha(LerpColor32(TipPaperColor, CreasePaperColor, t), alphaScale);
            }

            Vector2 lMid = CornerToLocal(rect, mid);
            Color32 midCol = ScaleAlpha(CreasePaperColor, alphaScale);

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

            // 纸瓣外切边极细描边
            Color32 edgeCol = ScaleAlpha(FlapEdgeBorder, alphaScale);
            for (int i = 0; i < count - 1; i++)
            {
                AddLineSegment(vh, _perimeterLocal[i], _perimeterLocal[i + 1], 1.1f, edgeCol);
            }
        }

        private void DrawCreaseHighlightLine(
            VertexHelper vh,
            Rect rect,
            Vector2 p1,
            Vector2 p2,
            float alphaScale)
        {
            Vector2 lp1 = CornerToLocal(rect, p1);
            Vector2 lp2 = CornerToLocal(rect, p2);
            AddLineSegment(vh, lp1, lp2, 2.0f, ScaleAlpha(CreaseWhiteLine, alphaScale));
        }

        private Vector2 CornerToLocal(Rect rect, Vector2 uv)
        {
            if (_corner == FlipCorner.TopLeft)
            {
                return new Vector2(rect.xMin + uv.x, rect.yMax - uv.y);
            }

            return new Vector2(rect.xMax - uv.x, rect.yMin + uv.y);
        }

        private static void AddLineSegment(VertexHelper vh, Vector2 p0, Vector2 p1, float width, Color32 col)
        {
            if (col.a == 0)
            {
                return;
            }

            Vector2 delta = p1 - p0;
            float len = delta.magnitude;
            if (len <= 0.01f)
            {
                return;
            }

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