using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.Boot
{
    [ExecuteAlways]
    public sealed class BootStartOrnamentGraphic : MaskableGraphic
    {
        public enum Placement
        {
            Top = 0,
            Bottom = 1
        }

        [SerializeField] private Placement placement = Placement.Top;
        [SerializeField] private Color lineColor = new Color(0.122f, 0.133f, 0.157f, 0.56f);
        [SerializeField] private Color softLineColor = new Color(0.122f, 0.133f, 0.157f, 0.36f);
        [SerializeField] private Color accentDotColor = new Color(0.878f, 0.196f, 0.275f, 1f);
        [SerializeField] private Color accentDiamondColor = new Color(0.925f, 0.627f, 0.078f, 1f);

        public void Configure(Placement place)
        {
            placement = place;
            raycastTarget = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            if (r.width <= 10f || r.height <= 2f || color.a <= 0.001f) return;

            float sx = r.width / 256f;
            float sy = r.height / 10f;
            Vector2 P(float x, float ySvg) => new Vector2(r.xMin + x * sx, r.yMax - ySvg * sy);

            Color32 cStrong = MulAlpha(lineColor);
            Color32 cSoft = MulAlpha(softLineColor);
            float wMain = 1.35f;
            float wSoft = 1.15f;

            if (placement == Placement.Top)
            {
                // 参照原型：左折角起笔 -> 细灰线 -> 朱红圆点 -> 短细灰线（止于模式胶囊左侧）
                AddSegment(vh, P(17f, 8.5f), P(26f, 2.5f), wMain, cStrong);
                AddSegment(vh, P(26f, 2.5f), P(111f, 2.5f), wMain, cStrong);
                AddCircle(vh, P(119f, 2.5f), 2.4f, 12, MulAlpha(accentDotColor));
                AddSegment(vh, P(128f, 2.5f), P(154f, 2.5f), wSoft, cSoft);
            }
            else
            {
                // 参照原型：左折角 -> 细灰线 -> 暖金 45° 小菱形 -> 右段细灰线 -> 右折角收尾
                AddSegment(vh, P(17f, 1.5f), P(26f, 7.5f), wSoft, cSoft);
                AddSegment(vh, P(26f, 7.5f), P(137f, 7.5f), wSoft, cSoft);
                AddDiamond(vh, P(145.5f, 7.5f), 3.1f, MulAlpha(accentDiamondColor));
                AddSegment(vh, P(154f, 7.5f), P(230f, 7.5f), wMain, cStrong);
                AddSegment(vh, P(230f, 7.5f), P(239f, 1.5f), wMain, cStrong);
            }
        }

        private Color32 MulAlpha(Color c)
        {
            c.a *= color.a;
            return c;
        }

        private static void AddSegment(VertexHelper vh, Vector2 p0, Vector2 p1, float width, Color32 col)
        {
            Vector2 d = p1 - p0;
            float len = d.magnitude;
            if (len < 0.05f) return;
            Vector2 n = new Vector2(-d.y, d.x) * (0.5f * width / len);
            int idx = vh.currentVertCount;
            vh.AddVert(p0 - n, col, Vector2.zero);
            vh.AddVert(p0 + n, col, Vector2.zero);
            vh.AddVert(p1 + n, col, Vector2.zero);
            vh.AddVert(p1 - n, col, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }

        private static void AddCircle(VertexHelper vh, Vector2 c, float r, int segs, Color32 col)
        {
            int cIdx = vh.currentVertCount;
            vh.AddVert(c, col, Vector2.zero);
            for (int i = 0; i < segs; i++)
            {
                float a = i * (Mathf.PI * 2f / segs);
                vh.AddVert(c + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r), col, Vector2.zero);
            }
            for (int i = 0; i < segs; i++)
            {
                vh.AddTriangle(cIdx, cIdx + 1 + i, cIdx + 1 + ((i + 1) % segs));
            }
        }

        private static void AddDiamond(VertexHelper vh, Vector2 c, float r, Color32 col)
        {
            int idx = vh.currentVertCount;
            vh.AddVert(c + new Vector2(0f, r), col, Vector2.zero);
            vh.AddVert(c + new Vector2(r, 0f), col, Vector2.zero);
            vh.AddVert(c + new Vector2(0f, -r), col, Vector2.zero);
            vh.AddVert(c + new Vector2(-r, 0f), col, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }
    }
}
