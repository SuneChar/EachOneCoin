using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.Boot
{
    /// <summary>
    /// 1:1 复刻 HTML .table-deboss-svg 低对比桌面盲压几何线（viewBox 1600x900, preserveAspectRatio xMidYMid slice）。
    /// 纯静态 UI 网格，raycastTarget = false，零运行态每帧开销。
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BootTableDebossGraphic : MaskableGraphic
    {
        [SerializeField] private float strokeWidth = 1.2f;

        private const float RefWidth = 1600f;
        private const float RefHeight = 900f;

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        public void Configure(Color lineColor, float width = 1.2f)
        {
            color = lineColor;
            strokeWidth = Mathf.Max(0.5f, width);
            raycastTarget = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            if (r.width <= 4f || r.height <= 4f || color.a <= 0.001f) return;

            // 模拟 SVG preserveAspectRatio="xMidYMid slice"
            float scale = Mathf.Max(r.width / RefWidth, r.height / RefHeight);
            float halfW = RefWidth * 0.5f;
            float halfH = RefHeight * 0.5f;
            Vector2 center = r.center;
            float hw = Mathf.Max(0.5f, strokeWidth * scale * 0.5f);
            Color32 col = color;

            // 1. 左下大圆: cx=230, cy=760, r=235
            AddCircle(vh, 230f, 760f, 235f, 80, false, center, halfW, halfH, scale, hw, col);

            // 2. 左下虚线内环: cx=230, cy=760, r=182, dash=5 gap=10
            AddCircle(vh, 230f, 760f, 182f, 76, true, center, halfW, halfH, scale, hw, col);

            // 3. 右上大圆: cx=1400, cy=145, r=200
            AddCircle(vh, 1400f, 145f, 200f, 72, false, center, halfW, halfH, scale, hw, col);

            // 4. 上方柔缓双段二次贝塞尔曲线: M -40 165 Q 430 65 890 175 T 1660 120
            //    T 反射控制点 = 2*(890,175) - (430,65) = (1350, 285)
            AddQuadBezier(vh, new Vector2(-40f, 165f), new Vector2(430f, 65f), new Vector2(890f, 175f), 40, center, halfW, halfH, scale, hw, col);
            AddQuadBezier(vh, new Vector2(890f, 175f), new Vector2(1350f, 285f), new Vector2(1660f, 120f), 40, center, halfW, halfH, scale, hw, col);

            // 5. 下方柔缓双段二次贝塞尔曲线: M -40 775 Q 560 855 1120 745 T 1660 815
            //    T 反射控制点 = 2*(1120,745) - (560,855) = (1680, 635)
            AddQuadBezier(vh, new Vector2(-40f, 775f), new Vector2(560f, 855f), new Vector2(1120f, 745f), 44, center, halfW, halfH, scale, hw, col);
            AddQuadBezier(vh, new Vector2(1120f, 745f), new Vector2(1680f, 635f), new Vector2(1660f, 815f), 32, center, halfW, halfH, scale, hw, col);
        }

        private static Vector2 SvgToLocal(float svgX, float svgY, Vector2 center, float halfW, float halfH, float scale)
        {
            return new Vector2(
                center.x + (svgX - halfW) * scale,
                center.y + (halfH - svgY) * scale);
        }

        private static void AddCircle(
            VertexHelper vh,
            float cx,
            float cy,
            float radius,
            int segments,
            bool dashed,
            Vector2 center,
            float halfW,
            float halfH,
            float scale,
            float halfStroke,
            Color32 col)
        {
            float step = Mathf.PI * 2f / segments;
            for (int i = 0; i < segments; i++)
            {
                // 虚线按约 1:2 实/空比跳过，贴合 stroke-dasharray="5 10"
                if (dashed && (i % 3 != 0)) continue;

                float a0 = i * step;
                float a1 = (i + 1) * step;
                Vector2 p0 = SvgToLocal(cx + Mathf.Cos(a0) * radius, cy + Mathf.Sin(a0) * radius, center, halfW, halfH, scale);
                Vector2 p1 = SvgToLocal(cx + Mathf.Cos(a1) * radius, cy + Mathf.Sin(a1) * radius, center, halfW, halfH, scale);
                AddSegment(vh, p0, p1, halfStroke, col);
            }
        }

        private static void AddQuadBezier(
            VertexHelper vh,
            Vector2 s0,
            Vector2 s1,
            Vector2 s2,
            int steps,
            Vector2 center,
            float halfW,
            float halfH,
            float scale,
            float halfStroke,
            Color32 col)
        {
            Vector2 prev = SvgToLocal(s0.x, s0.y, center, halfW, halfH, scale);
            for (int i = 1; i <= steps; i++)
            {
                float t = (float)i / steps;
                float mt = 1f - t;
                float x = mt * mt * s0.x + 2f * mt * t * s1.x + t * t * s2.x;
                float y = mt * mt * s0.y + 2f * mt * t * s1.y + t * t * s2.y;
                Vector2 cur = SvgToLocal(x, y, center, halfW, halfH, scale);
                AddSegment(vh, prev, cur, halfStroke, col);
                prev = cur;
            }
        }

        private static void AddSegment(VertexHelper vh, Vector2 a, Vector2 b, float halfStroke, Color32 col)
        {
            Vector2 dir = b - a;
            float len = dir.magnitude;
            if (len < 0.001f) return;
            Vector2 perp = new Vector2(-dir.y, dir.x) * (halfStroke / len);

            int idx = vh.currentVertCount;
            vh.AddVert(a - perp, col, Vector2.zero);
            vh.AddVert(a + perp, col, Vector2.zero);
            vh.AddVert(b + perp, col, Vector2.zero);
            vh.AddVert(b - perp, col, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }
    }
}
