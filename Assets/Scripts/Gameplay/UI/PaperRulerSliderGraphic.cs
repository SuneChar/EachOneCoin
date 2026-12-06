using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.UI
{
    /// <summary>
    /// 1:1 复刻 HTML .mech-ruler-ticks：在滑条轨道区域程序化绘制等距垂直标尺刻度线，
    /// 任意宽度与缩放下始终锐利清晰，无贴图拉伸畸变。
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PaperRulerSliderGraphic : MaskableGraphic
    {
        [SerializeField] private int tickCount = 11;
        [SerializeField] private float tickWidth = 1.2f;
        [SerializeField] private float tickHeight = 10f;

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        public void Configure(int count, float width, float height, Color tickColor)
        {
            tickCount = Mathf.Max(2, count);
            tickWidth = Mathf.Max(0.5f, width);
            tickHeight = Mathf.Max(2f, height);
            color = tickColor;
            raycastTarget = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            if (r.width <= 2f || r.height <= 1f || color.a <= 0.001f) return;

            int count = Mathf.Max(2, tickCount);
            float halfW = tickWidth * 0.5f;
            float halfH = Mathf.Min(tickHeight, r.height) * 0.5f;
            float cy = r.center.y;
            float usableW = Mathf.Max(1f, r.width - tickWidth);
            float startX = r.xMin + halfW;
            Color32 col = color;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / (count - 1);
                float x = startX + usableW * t;
                AddQuad(
                    vh,
                    new Vector2(x - halfW, cy - halfH),
                    new Vector2(x - halfW, cy + halfH),
                    new Vector2(x + halfW, cy + halfH),
                    new Vector2(x + halfW, cy - halfH),
                    col);
            }
        }

        private static void AddQuad(VertexHelper vh, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, Color32 c)
        {
            int idx = vh.currentVertCount;
            vh.AddVert(p0, c, Vector2.zero);
            vh.AddVert(p1, c, Vector2.zero);
            vh.AddVert(p2, c, Vector2.zero);
            vh.AddVert(p3, c, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }
    }
}
