using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.Boot
{
    [ExecuteAlways]
    public sealed class BootCoinSheenGraphic : MaskableGraphic
    {
        // 严格收紧到金币内盘金属区，绝不压脏外圈深棕描边
        [SerializeField] private float coinRadiusRatio = 0.382f;

        private static readonly float[] RadialRFracs = { 0f, 0.34f, 0.68f, 1.0f };
        private static readonly float[] RadialAFracs = { 1f, 0.58f, 0.22f, 0f };
        private static readonly float[] BandVFracs = { -1f, -0.72f, 0f, 0.72f, 1f };
        private static readonly float[] BandVFeather = { 0f, 0.78f, 1f, 0.78f, 0f };
        private static readonly Vector2[] UnitCircle16 = BuildUnitCircle(16);

        private readonly int[] _ringStarts = new int[4];

        private static Vector2[] BuildUnitCircle(int segs)
        {
            var pts = new Vector2[segs];
            for (int i = 0; i < segs; i++)
            {
                float ang = (i / (float)segs) * Mathf.PI * 2f;
                pts[i] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            }
            return pts;
        }
        private Vector2 _parallaxOffset;
        private float _autoSweepT = -1f; // [0..1] during 4s sweep, <0 when idle

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        public void SetLightingState(Vector2 parallaxOffset, float autoSweepProgress)
        {
            bool wasSweeping = _autoSweepT >= 0f && _autoSweepT <= 1f;
            bool isSweeping = autoSweepProgress >= 0f && autoSweepProgress <= 1f;
            bool parallaxUnchanged = (_parallaxOffset - parallaxOffset).sqrMagnitude < 2.5e-4f;
            if (!wasSweeping && !isSweeping && parallaxUnchanged)
            {
                return;
            }
            if (wasSweeping == isSweeping && Mathf.Abs(_autoSweepT - autoSweepProgress) < 5e-3f && parallaxUnchanged)
            {
                return;
            }

            _parallaxOffset = parallaxOffset;
            _autoSweepT = autoSweepProgress;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            float radius = Mathf.Min(r.width, r.height) * coinRadiusRatio;
            if (radius <= 2f || color.a <= 0.001f) return;

            Vector2 center = r.center;
            float masterA = color.a;

            // 第一重光照：随鼠标倾转在金币金属表面真实滑行的暖金径向镜面高光团
            // 基准点位于原画左上受光区 (-0.24r, +0.26r)，随鼠标平滑滑动
            Vector2 spotOffset = new Vector2(
                -radius * 0.24f + _parallaxOffset.x * radius * 0.42f,
                radius * 0.26f - _parallaxOffset.y * radius * 0.38f);
            DrawClippedRadialSpecular(
                vh,
                center,
                radius,
                center + spotOffset,
                spotRadius: radius * 0.72f,
                peakColor: new Color(1f, 0.978f, 0.865f, 0.28f * masterA));

            // 紧贴受光侧的内边缘细弧反光（随鼠标微转角度）
            float rimAngleDeg = 132f - _parallaxOffset.x * 26f - _parallaxOffset.y * 14f;
            DrawInnerRimSpecularArc(
                vh,
                center,
                radius * 0.92f,
                rimAngleDeg,
                arcSpanDeg: 62f,
                thickness: 2.1f,
                peakColor: new Color(1f, 0.985f, 0.90f, 0.42f * masterA));

            // 第二重光照：每 4 秒顺受光角 (+32°) 掠过的双轨高斯金属扫面（主光带 + 细折射伴随光）
            if (_autoSweepT >= 0f && _autoSweepT <= 1f)
            {
                float env = Mathf.Sin(_autoSweepT * Mathf.PI);
                float fade = Mathf.Clamp01(env * 1.35f) * masterA;
                float angleRad = 32f * Mathf.Deg2Rad;
                float mainU = Mathf.Lerp(-radius * 1.45f, radius * 1.45f, _autoSweepT);

                // 主宽柔高斯金属高光带
                DrawSmoothClippedBand(
                    vh,
                    center,
                    radius,
                    angleRad,
                    mainU,
                    halfWidth: radius * 0.38f,
                    peakColor: new Color(1f, 0.988f, 0.91f, 0.56f * fade));

                // 伴随细锐镜面线（滞后 0.48r，增强金属层次感）
                DrawSmoothClippedBand(
                    vh,
                    center,
                    radius,
                    angleRad,
                    mainU - radius * 0.48f,
                    halfWidth: radius * 0.13f,
                    peakColor: new Color(1f, 0.996f, 0.96f, 0.38f * fade));
            }
        }

        private void DrawClippedRadialSpecular(
            VertexHelper vh,
            Vector2 diskCenter,
            float diskRadius,
            Vector2 spotCenter,
            float spotRadius,
            Color peakColor)
        {
            if (peakColor.a <= 0.003f || spotRadius <= 1f) return;

            const int rings = 4;
            const int segs = 16;

            int centerIdx = vh.currentVertCount;
            Vector2 clampedCenter = ClampToDisk(spotCenter, diskCenter, diskRadius * 0.96f);
            float centerEdgeAtten = EvaluateDiskFeather(clampedCenter, diskCenter, diskRadius);
            Color c0 = peakColor;
            c0.a *= RadialAFracs[0] * centerEdgeAtten;
            vh.AddVert(clampedCenter, (Color32)c0, Vector2.zero);

            _ringStarts[0] = centerIdx;

            for (int ri = 1; ri < rings; ri++)
            {
                _ringStarts[ri] = vh.currentVertCount;
                float rad = spotRadius * RadialRFracs[ri];
                for (int si = 0; si < segs; si++)
                {
                    Vector2 rawPt = spotCenter + UnitCircle16[si] * rad;
                    Vector2 pt = ClampToDisk(rawPt, diskCenter, diskRadius);
                    float edgeAtten = EvaluateDiskFeather(pt, diskCenter, diskRadius);
                    Color c = peakColor;
                    c.a *= RadialAFracs[ri] * edgeAtten;
                    vh.AddVert(pt, (Color32)c, Vector2.zero);
                }
            }

            // 中心扇形
            for (int si = 0; si < segs; si++)
            {
                int next = (si + 1) % segs;
                vh.AddTriangle(centerIdx, _ringStarts[1] + si, _ringStarts[1] + next);
            }

            // 外层平滑渐变环
            for (int ri = 1; ri < rings - 1; ri++)
            {
                int inner = _ringStarts[ri];
                int outer = _ringStarts[ri + 1];
                for (int si = 0; si < segs; si++)
                {
                    int next = (si + 1) % segs;
                    vh.AddTriangle(inner + si, outer + si, outer + next);
                    vh.AddTriangle(inner + si, outer + next, inner + next);
                }
            }
        }

        private static void DrawInnerRimSpecularArc(
            VertexHelper vh,
            Vector2 center,
            float radius,
            float centerDeg,
            float arcSpanDeg,
            float thickness,
            Color peakColor)
        {
            if (peakColor.a <= 0.003f) return;
            const int segs = 12;
            float rOut = radius + thickness * 0.5f;
            float rIn = Mathf.Max(0.5f, radius - thickness * 0.5f);
            float startDeg = centerDeg - arcSpanDeg * 0.5f;

            int baseIdx = vh.currentVertCount;
            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                float deg = startDeg + t * arcSpanDeg;
                float rad = deg * Mathf.Deg2Rad;
                float env = Mathf.Sin(t * Mathf.PI);
                env *= env;
                Color c = peakColor;
                c.a *= env;
                Color32 col = c;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                vh.AddVert(center + dir * rOut, col, Vector2.zero);
                vh.AddVert(center + dir * rIn, col, Vector2.zero);
            }

            for (int i = 0; i < segs; i++)
            {
                int v0 = baseIdx + i * 2;
                vh.AddTriangle(v0, v0 + 2, v0 + 3);
                vh.AddTriangle(v0, v0 + 3, v0 + 1);
            }
        }

        /// <summary>
        /// 15 阶横向高斯 + 5 阶纵向圆盘羽化裁剪扫光带，彻底消除硬切边与多边形折痕。
        /// </summary>
        private static void DrawSmoothClippedBand(
            VertexHelper vh,
            Vector2 center,
            float radius,
            float angleRad,
            float bandCenterU,
            float halfWidth,
            Color peakColor)
        {
            if (peakColor.a <= 0.003f || halfWidth <= 0.5f) return;

            Vector2 axisU = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad));
            Vector2 axisV = new Vector2(-axisU.y, axisU.x);

            const int uSlices = 15;
            const int vSlices = 5;

            int baseIdx = vh.currentVertCount;
            bool anyInside = false;

            for (int ui = 0; ui < uSlices; ui++)
            {
                float s = (ui / (float)(uSlices - 1)) * 2f - 1f; // [-1..1]
                float gauss = Mathf.Exp(-3.6f * s * s);
                if (ui == 0 || ui == uSlices - 1) gauss = 0f;

                float rawU = bandCenterU + s * halfWidth;
                float clampedU = Mathf.Clamp(rawU, -radius, radius);
                float chordHalf = Mathf.Sqrt(Mathf.Max(0f, radius * radius - clampedU * clampedU));
                float uDiskFade = Mathf.Clamp01(chordHalf / (radius * 0.28f));
                if (Mathf.Abs(rawU) < radius) anyInside = true;

                for (int vi = 0; vi < vSlices; vi++)
                {
                    float v = BandVFracs[vi] * chordHalf;
                    Vector2 pt = center + axisU * clampedU + axisV * v;
                    Color c = peakColor;
                    c.a *= gauss * BandVFeather[vi] * uDiskFade;
                    vh.AddVert(pt, (Color32)c, Vector2.zero);
                }
            }

            if (!anyInside)
            {
                return;
            }

            for (int ui = 0; ui < uSlices - 1; ui++)
            {
                for (int vi = 0; vi < vSlices - 1; vi++)
                {
                    int i00 = baseIdx + ui * vSlices + vi;
                    int i01 = i00 + 1;
                    int i10 = baseIdx + (ui + 1) * vSlices + vi;
                    int i11 = i10 + 1;
                    vh.AddTriangle(i00, i01, i11);
                    vh.AddTriangle(i00, i11, i10);
                }
            }
        }

        private static Vector2 ClampToDisk(Vector2 pt, Vector2 center, float radius)
        {
            Vector2 d = pt - center;
            float sq = d.sqrMagnitude;
            if (sq <= radius * radius) return pt;
            return center + d * (radius / Mathf.Sqrt(sq));
        }

        private static float EvaluateDiskFeather(Vector2 pt, Vector2 center, float radius)
        {
            float dist = (pt - center).magnitude / Mathf.Max(radius, 0.001f);
            float t = Mathf.Clamp01((1f - dist) / 0.16f);
            return t * t * (3f - 2f * t);
        }
    }
}
