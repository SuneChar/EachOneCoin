using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.UI
{
    public sealed class ArenaMapBlueprintOverlayGraphic : MaskableGraphic
    {
        private static readonly Color32 WarmPaperFill = new Color32(0xF2, 0xEF, 0xE6, 0xFF);
        private static readonly Color32 GridLineColor = new Color32(0x1F, 0x22, 0x28, 28);
        private static readonly Color32 OuterInkColor = new Color32(0x1F, 0x22, 0x28, 107);
        private static readonly Color32 PatrolTrackColor = new Color32(0x1C, 0x5E, 0xE3, 0xFF);
        private static readonly Color32 AnchorInnerFill = new Color32(0xFA, 0xF8, 0xF2, 0xFF);

        private readonly List<BlueprintPatrolTrack> patrolTracks = new List<BlueprintPatrolTrack>();
        private int gridWidth;
        private int gridHeight;
        private float cellSize;

#if UNITY_EDITOR
        protected override void Reset()
        {
            base.Reset();
            raycastTarget = false;
        }
#endif

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        public void SetBlueprintData(int width, int height, float cellSizePx, IReadOnlyList<BlueprintPatrolTrack> tracks)
        {
            gridWidth = Mathf.Max(0, width);
            gridHeight = Mathf.Max(0, height);
            cellSize = Mathf.Max(0f, cellSizePx);
            patrolTracks.Clear();
            if (tracks != null)
            {
                for (int i = 0; i < tracks.Count; i++)
                {
                    patrolTracks.Add(tracks[i]);
                }
            }

            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            if (rect.width <= 1f || rect.height <= 1f || color.a <= 0.001f)
            {
                return;
            }

            // 1. Warm paper baseplate (#F2EFE6)
            Color32 paperColor = MultiplyColor(WarmPaperFill);
            AddQuad(
                vh,
                new Vector2(rect.xMin, rect.yMin),
                new Vector2(rect.xMin, rect.yMax),
                new Vector2(rect.xMax, rect.yMax),
                new Vector2(rect.xMax, rect.yMin),
                paperColor);

            // 2. W x H fine grid lines (rgba(31,34,40,0.11))
            if (gridWidth > 1 || gridHeight > 1)
            {
                Color32 gridColor = MultiplyColor(GridLineColor);
                float halfGridW = 0.45f;
                float stepX = gridWidth > 0 ? rect.width / gridWidth : cellSize;
                float stepY = gridHeight > 0 ? rect.height / gridHeight : cellSize;

                for (int gx = 1; gx < gridWidth; gx++)
                {
                    float x = rect.xMin + gx * stepX;
                    AddQuad(
                        vh,
                        new Vector2(x - halfGridW, rect.yMin),
                        new Vector2(x - halfGridW, rect.yMax),
                        new Vector2(x + halfGridW, rect.yMax),
                        new Vector2(x + halfGridW, rect.yMin),
                        gridColor);
                }

                for (int gy = 1; gy < gridHeight; gy++)
                {
                    float y = rect.yMin + gy * stepY;
                    AddQuad(
                        vh,
                        new Vector2(rect.xMin, y - halfGridW),
                        new Vector2(rect.xMin, y + halfGridW),
                        new Vector2(rect.xMax, y + halfGridW),
                        new Vector2(rect.xMax, y - halfGridW),
                        gridColor);
                }
            }

            // 3. Cobalt blue dashed patrol tracks + hollow endpoint anchor circles
            if (patrolTracks.Count > 0)
            {
                Vector2 origin = rect.center;
                Color32 trackCol = MultiplyColor(PatrolTrackColor);
                Color32 anchorFillCol = MultiplyColor(AnchorInnerFill);

                for (int i = 0; i < patrolTracks.Count; i++)
                {
                    BlueprintPatrolTrack track = patrolTracks[i];
                    Vector2 start = origin + track.StartLocal;
                    Vector2 end = origin + track.EndLocal;
                    AddDashedSegment(vh, start, end, 4.2f, 2.8f, 0.85f, trackCol);

                    float outerR = Mathf.Max(2.2f, track.AnchorRadius);
                    float innerR = Mathf.Max(0.8f, outerR - 1.35f);
                    AddDisc(vh, end, innerR, anchorFillCol, 14);
                    AddRing(vh, end, innerR, outerR, trackCol, 14);
                }
            }

            // 4. Outer charcoal ink frame (rgba(31,34,40,0.42))
            Color32 frameColor = MultiplyColor(OuterInkColor);
            float t = 1.4f;
            // Bottom
            AddQuad(vh, new Vector2(rect.xMin, rect.yMin), new Vector2(rect.xMin, rect.yMin + t), new Vector2(rect.xMax, rect.yMin + t), new Vector2(rect.xMax, rect.yMin), frameColor);
            // Top
            AddQuad(vh, new Vector2(rect.xMin, rect.yMax - t), new Vector2(rect.xMin, rect.yMax), new Vector2(rect.xMax, rect.yMax), new Vector2(rect.xMax, rect.yMax - t), frameColor);
            // Left
            AddQuad(vh, new Vector2(rect.xMin, rect.yMin + t), new Vector2(rect.xMin, rect.yMax - t), new Vector2(rect.xMin + t, rect.yMax - t), new Vector2(rect.xMin + t, rect.yMin + t), frameColor);
            // Right
            AddQuad(vh, new Vector2(rect.xMax - t, rect.yMin + t), new Vector2(rect.xMax - t, rect.yMax - t), new Vector2(rect.xMax, rect.yMax - t), new Vector2(rect.xMax, rect.yMin + t), frameColor);
        }

        private Color32 MultiplyColor(Color32 c)
        {
            return new Color32(
                (byte)Mathf.RoundToInt(c.r * color.r),
                (byte)Mathf.RoundToInt(c.g * color.g),
                (byte)Mathf.RoundToInt(c.b * color.b),
                (byte)Mathf.RoundToInt(c.a * color.a));
        }

        private static void AddDashedSegment(
            VertexHelper vh,
            Vector2 start,
            Vector2 end,
            float dashLen,
            float gapLen,
            float halfWidth,
            Color32 col)
        {
            Vector2 delta = end - start;
            float dist = delta.magnitude;
            if (dist <= 0.05f)
            {
                return;
            }

            Vector2 dir = delta / dist;
            Vector2 perp = new Vector2(-dir.y, dir.x) * halfWidth;
            float cursor = 0f;
            float step = dashLen + gapLen;

            while (cursor < dist)
            {
                float segEnd = Mathf.Min(dist, cursor + dashLen);
                Vector2 p0 = start + dir * cursor;
                Vector2 p1 = start + dir * segEnd;
                AddQuad(vh, p0 - perp, p0 + perp, p1 + perp, p1 - perp, col);
                cursor += step;
            }
        }

        private static void AddDisc(VertexHelper vh, Vector2 center, float radius, Color32 col, int segments)
        {
            if (radius <= 0.05f)
            {
                return;
            }

            int centerIdx = vh.currentVertCount;
            vh.AddVert(center, col, Vector2.zero);
            float step = (Mathf.PI * 2f) / segments;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * step;
                vh.AddVert(center + new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius), col, Vector2.zero);
            }

            for (int i = 0; i < segments; i++)
            {
                vh.AddTriangle(centerIdx, centerIdx + 1 + i, centerIdx + 1 + ((i + 1) % segments));
            }
        }

        private static void AddRing(VertexHelper vh, Vector2 center, float innerR, float outerR, Color32 col, int segments)
        {
            if (outerR <= innerR + 0.05f)
            {
                return;
            }

            int baseIdx = vh.currentVertCount;
            float step = (Mathf.PI * 2f) / segments;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * step;
                Vector2 normal = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                vh.AddVert(center + normal * innerR, col, Vector2.zero);
                vh.AddVert(center + normal * outerR, col, Vector2.zero);
            }

            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                int i0 = baseIdx + i * 2;
                int o0 = i0 + 1;
                int i1 = baseIdx + next * 2;
                int o1 = i1 + 1;
                vh.AddTriangle(i0, o0, o1);
                vh.AddTriangle(i0, o1, i1);
            }
        }

        private static void AddQuad(VertexHelper vh, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, Color32 col)
        {
            int idx = vh.currentVertCount;
            vh.AddVert(p0, col, Vector2.zero);
            vh.AddVert(p1, col, Vector2.zero);
            vh.AddVert(p2, col, Vector2.zero);
            vh.AddVert(p3, col, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }
    }
}
