using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.Boot
{
    [ExecuteAlways]
    public sealed class BootDynamicBackdropExtrasGraphic : MaskableGraphic
    {
        private enum ConfettiKind
        {
            Capsule = 0,
            CoinRing = 1,
            Squiggle = 2,
            Tri = 3,
            Diamond = 4,
            Ring = 5,
            Star = 6
        }

        private struct ConfettiSpec
        {
            public float NormX;
            public float NormY;
            public ConfettiKind Kind;
            public Color32 Color;
            public float Depth;
            public float BaseRotDeg;
            public float Period;
            public float Phase;
            public float DriftAmp;
        }

        private struct CurveChaser
        {
            public int PathIndex;
            public float T;
            public float Speed;
            public Color32 Color;
            public Vector2[] Trail;
            public int TrailCount;
        }

        private const int TrailLen = 14;
        private static readonly Color32 Red = new Color32(224, 50, 70, 255);
        private static readonly Color32 Blue = new Color32(28, 94, 227, 255);
        private static readonly Color32 Gold = new Color32(236, 160, 20, 255);
        private static readonly Color32 Green = new Color32(20, 166, 115, 255);
        private static readonly Color32 WarmStone = new Color32(182, 174, 158, 255);
        private static readonly Color32 InkGray = new Color32(31, 34, 40, 255);
        private static readonly Color32 SealBrown = new Color32(46, 40, 32, 255);
        private static readonly Color32 PaperWhite = new Color32(250, 248, 242, 255);
        private static readonly Color32 PaperBg = new Color32(239, 236, 226, 255);
        private static readonly Color32 SoftShadow = new Color32(42, 36, 26, 48);
        private static readonly Vector2[] CrownLocalPoints =
        {
            new Vector2(-20f, -12f), new Vector2(-24f, 10f), new Vector2(-9f, -2f),
            new Vector2(0f, 16f), new Vector2(9f, -2f), new Vector2(24f, 10f), new Vector2(20f, -12f)
        };
        private static readonly Vector2[] TargetCrossOffsets =
        {
            new Vector2(-43f, 32f), new Vector2(43f, 32f), new Vector2(-43f, -32f), new Vector2(43f, -32f)
        };

        private static readonly ConfettiSpec[] ConfettiSpecs =
        {
            MakeSpec(0.065f, 0.34f, ConfettiKind.Capsule,  Red,       1.15f, -14f, 0),
            MakeSpec(0.115f, 0.46f, ConfettiKind.Squiggle, Gold,      0.90f,  22f, 1),
            MakeSpec(0.052f, 0.58f, ConfettiKind.Star,     Blue,      0.70f,   8f, 2),
            MakeSpec(0.145f, 0.66f, ConfettiKind.Tri,      Green,     1.05f, -28f, 3),
            MakeSpec(0.084f, 0.78f, ConfettiKind.CoinRing, Gold,      0.85f,  12f, 4),
            MakeSpec(0.180f, 0.84f, ConfettiKind.Diamond,  WarmStone, 0.65f,  16f, 5),

            MakeSpec(0.225f, 0.15f, ConfettiKind.Star,     Gold,      0.95f,  -8f, 6),
            MakeSpec(0.285f, 0.24f, ConfettiKind.Ring,     Blue,      0.60f,   0f, 7),
            MakeSpec(0.165f, 0.26f, ConfettiKind.Tri,      Red,       0.80f,  35f, 8),
            MakeSpec(0.695f, 0.14f, ConfettiKind.Squiggle, Green,     1.00f, -18f, 9),
            MakeSpec(0.755f, 0.23f, ConfettiKind.Diamond,  Red,       0.75f,  14f, 10),
            MakeSpec(0.640f, 0.24f, ConfettiKind.Ring,     WarmStone, 0.55f,   0f, 11),

            MakeSpec(0.855f, 0.12f, ConfettiKind.Capsule,  Blue,      1.20f,  16f, 12),
            MakeSpec(0.915f, 0.26f, ConfettiKind.Star,     Gold,      0.90f,  24f, 13),
            MakeSpec(0.820f, 0.34f, ConfettiKind.Tri,      Green,     0.85f, -20f, 14),
            MakeSpec(0.932f, 0.42f, ConfettiKind.Squiggle, Red,       1.10f,  32f, 15),
            MakeSpec(0.865f, 0.54f, ConfettiKind.CoinRing, Gold,      0.75f, -10f, 16),
            MakeSpec(0.920f, 0.65f, ConfettiKind.Diamond,  Blue,      0.95f,  18f, 17),
            MakeSpec(0.815f, 0.74f, ConfettiKind.Ring,     Red,       0.65f,   0f, 18),

            MakeSpec(0.300f, 0.88f, ConfettiKind.Squiggle, Blue,      0.85f, -12f, 19),
            MakeSpec(0.430f, 0.90f, ConfettiKind.Star,     Green,     0.70f,  15f, 20),
            MakeSpec(0.545f, 0.86f, ConfettiKind.Tri,      Gold,      1.00f,  28f, 21),
            MakeSpec(0.675f, 0.89f, ConfettiKind.Capsule,  Green,     1.15f, -18f, 22),
            MakeSpec(0.740f, 0.83f, ConfettiKind.Diamond,  WarmStone, 0.60f,   8f, 23)
        };

        private CurveChaser[] _chasers;
        private readonly Vector2[] _crownScratch = new Vector2[7];
        private readonly Vector2[] _starScratch = new Vector2[8];
        private readonly Vector2[] _curve0Full = new Vector2[89];
        private readonly Vector2[] _curve0Blue = new Vector2[37];
        private readonly Vector2[] _curve1Full = new Vector2[65];
        private readonly Vector2[] _curve1Red = new Vector2[19];
        private readonly Vector2[] _curve2Full = new Vector2[57];
        private readonly Vector2[] _curve2Gold = new Vector2[17];
        private Vector2 _cachedRedPrev;
        private Rect _cachedCurveRect;
        private bool _curvesCached;
        private Vector2 _pointer;
        private float _time;
        private float _speedScale = 1f;
        private bool _paused;
        private float _redrawAccumulator;
        private const float MinRedrawIntervalSeconds = 1f / 60f;

        private static ConfettiSpec MakeSpec(float nx, float ny, ConfettiKind k, Color32 c, float depth, float rot, int idx)
        {
            return new ConfettiSpec
            {
                NormX = nx,
                NormY = ny,
                Kind = k,
                Color = c,
                Depth = depth,
                BaseRotDeg = rot,
                Period = 5.8f + (idx % 5) * 1.15f,
                Phase = idx * 0.7f,
                DriftAmp = 5f + (idx % 4) * 2.2f
            };
        }

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
            EnsureChasers();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            raycastTarget = false;
            EnsureChasers();
            _redrawAccumulator = 0f;
            SetVerticesDirty();
        }

        public void SetPaused(bool paused) => _paused = paused;
        public void SetSlowdown(bool exitHovered) => _speedScale = exitHovered ? 0.32f : 1f;
        public void SetPointer(Vector2 normalizedPointer) => _pointer = normalizedPointer;

        private void EnsureChasers()
        {
            if (_chasers != null && _chasers.Length == 4) return;
            _chasers = new CurveChaser[]
            {
                new CurveChaser { PathIndex = 0, T = 0.12f, Speed = 0.042f, Color = Red,   Trail = new Vector2[TrailLen] },
                new CurveChaser { PathIndex = 0, T = 0.62f, Speed = 0.048f, Color = Blue,  Trail = new Vector2[TrailLen] },
                new CurveChaser { PathIndex = 1, T = 0.28f, Speed = 0.036f, Color = Gold,  Trail = new Vector2[TrailLen] },
                new CurveChaser { PathIndex = 2, T = 0.54f, Speed = 0.039f, Color = Green, Trail = new Vector2[TrailLen] }
            };
        }

        private void Update()
        {
            if (!Application.isPlaying || _paused) return;
            EnsureChasers();

            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
            _time += dt * _speedScale;

            Rect rect = rectTransform.rect;
            if (rect.width > 2f && rect.height > 2f)
            {
                Vector2 bgShift = new Vector2(-_pointer.x * 5f, _pointer.y * 4f);
                for (int i = 0; i < _chasers.Length; i++)
                {
                    _chasers[i].T = (_chasers[i].T + _chasers[i].Speed * dt * _speedScale) % 1f;
                    Vector2 pt = SampleCurveLocal(rect, _chasers[i].PathIndex, _chasers[i].T) + bgShift;

                    var trail = _chasers[i].Trail;
                    if (_chasers[i].TrailCount < TrailLen)
                    {
                        trail[_chasers[i].TrailCount++] = pt;
                    }
                    else
                    {
                        for (int k = 1; k < TrailLen; k++) trail[k - 1] = trail[k];
                        trail[TrailLen - 1] = pt;
                    }
                }
            }

            _redrawAccumulator += dt;
            if (_redrawAccumulator >= MinRedrawIntervalSeconds)
            {
                _redrawAccumulator = 0f;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            if (r.width <= 2f || r.height <= 2f || color.a <= 0.001f) return;
            EnsureChasers();

            float masterA = color.a;
            float scaleRef = Mathf.Clamp(Mathf.Min(r.width / 1600f, r.height / 900f), 0.65f, 1.55f);
            Vector2 bgShift = new Vector2(-_pointer.x * 5f, _pointer.y * 4f);

            // 1. 加深加粗的 2 组桌游盲压印暗纹（右上皇冠印章 + 左下靶心准星印章）
            DrawCrownSeal(vh, r, bgShift, scaleRef, masterA);
            DrawTargetSeal(vh, r, bgShift, scaleRef, masterA);

            // 2. 加深加粗的 3 条跨屏贝塞尔曲线 + 彩色高亮段（与追逐珠轨迹 100% 重合，复用预采样缓存）
            EnsureCurvesCached(r);
            DrawSweepingCurves(vh, r, bgShift, scaleRef, masterA);

            // 3. 4 颗背景曲线追逐珠 + 14 节渐隐细线尾迹
            for (int i = 0; i < _chasers.Length; i++)
            {
                var ch = _chasers[i];
                Vector2 head = ch.TrailCount > 0 ? ch.Trail[ch.TrailCount - 1] : (SampleCurveLocal(r, ch.PathIndex, ch.T) + bgShift);
                for (int ti = 1; ti < ch.TrailCount; ti++)
                {
                    float frac = ti / (float)ch.TrailCount;
                    Color32 tc = WithAlpha(ch.Color, frac * 0.52f * masterA);
                    AddSegment(vh, ch.Trail[ti - 1], ch.Trail[ti], 1.5f * frac * scaleRef, tc);
                }
                AddCircle(vh, head, 4.8f * scaleRef, 12, WithAlpha(PaperWhite, 0.94f * masterA));
                AddCircle(vh, head, 3.5f * scaleRef, 12, WithAlpha(ch.Color, 0.94f * masterA));
            }

            // 4. 24 枚剪纸派对彩屑（带实体软影与分层鼠标视差）
            Vector2 shadowOff = new Vector2(1.5f * scaleRef, -2.3f * scaleRef);
            for (int i = 0; i < ConfettiSpecs.Length; i++)
            {
                var sp = ConfettiSpecs[i];
                float wave = Mathf.Sin((_time + sp.Phase) * (Mathf.PI * 2f / sp.Period));
                float dy = wave * sp.DriftAmp * scaleRef;
                float rot = (sp.BaseRotDeg + wave * (i % 2 == 0 ? 7f : -7f)) * Mathf.Deg2Rad;

                float px = Mathf.Lerp(r.xMin, r.xMax, sp.NormX) - _pointer.x * 11f * sp.Depth * scaleRef;
                float py = Mathf.Lerp(r.yMax, r.yMin, sp.NormY) + _pointer.y * 8f * sp.Depth * scaleRef + dy;
                Vector2 pos = new Vector2(px, py);

                Color32 shCol = WithAlpha(SoftShadow, 0.19f * masterA);
                Color32 mainCol = WithAlpha(sp.Color, 0.95f * masterA);

                DrawConfettiShape(vh, sp.Kind, pos + shadowOff, rot, scaleRef, shCol, false);
                DrawConfettiShape(vh, sp.Kind, pos, rot, scaleRef, mainCol, true);
            }
        }

        private void DrawCrownSeal(VertexHelper vh, Rect r, Vector2 shift, float s, float masterA)
        {
            Vector2 c = SvgToLocal(r, new Vector2(1335f, 218f)) + shift;
            float rot = -11f * Mathf.Deg2Rad;
            float cs = Mathf.Cos(rot), sn = Mathf.Sin(rot);
            Vector2 Pt(float lx, float ly) => c + new Vector2(lx * cs - ly * sn, lx * sn + ly * cs) * s;

            Color32 mainCol = WithAlpha(SealBrown, 0.28f * masterA);
            Color32 dashCol = WithAlpha(SealBrown, 0.25f * masterA);
            Color32 hiCol = WithAlpha(PaperWhite, 0.52f * masterA);

            AddDashedRing(vh, c, 66f * s, 1.55f * s, 32, dashCol);
            AddRing(vh, c + new Vector2(1.2f * s, -1.2f * s), 54f * s, 1.25f * s, 40, hiCol);
            AddRing(vh, c, 54f * s, 1.5f * s, 40, mainCol);

            // 皇冠折线（零 GC 复用缓存数组）
            for (int i = 0; i < CrownLocalPoints.Length; i++)
            {
                Vector2 lp = CrownLocalPoints[i];
                _crownScratch[i] = Pt(lp.x, lp.y);
            }
            for (int i = 0; i < _crownScratch.Length; i++)
            {
                AddSegment(vh, _crownScratch[i], _crownScratch[(i + 1) % _crownScratch.Length], 1.85f * s, mainCol);
            }
            AddSegment(vh, Pt(-19f, -18f), Pt(19f, -18f), 1.65f * s, mainCol);
            AddCircle(vh, Pt(-38f, 0f), 2.8f * s, 10, mainCol);
            AddCircle(vh, Pt(38f, 0f), 2.8f * s, 10, mainCol);
        }

        private static void DrawTargetSeal(VertexHelper vh, Rect r, Vector2 shift, float s, float masterA)
        {
            Vector2 c = SvgToLocal(r, new Vector2(236f, 688f)) + shift;
            Color32 mainCol = WithAlpha(SealBrown, 0.27f * masterA);
            Color32 softCol = WithAlpha(SealBrown, 0.22f * masterA);

            AddRing(vh, c, 56f * s, 1.5f * s, 40, mainCol);
            AddDashedRing(vh, c, 36f * s, 1.45f * s, 26, mainCol);
            AddRing(vh, c, 16f * s, 1.5f * s, 24, mainCol);
            AddSegment(vh, c + new Vector2(-72f * s, 0f), c + new Vector2(72f * s, 0f), 1.3f * s, softCol);
            AddSegment(vh, c + new Vector2(0f, -72f * s), c + new Vector2(0f, 72f * s), 1.3f * s, softCol);

            // 四角小十字准星
            for (int i = 0; i < TargetCrossOffsets.Length; i++)
            {
                Vector2 p = c + TargetCrossOffsets[i] * s;
                AddSegment(vh, p + new Vector2(-4f * s, 0f), p + new Vector2(4f * s, 0f), 1.35f * s, mainCol);
                AddSegment(vh, p + new Vector2(0f, -4f * s), p + new Vector2(0f, 4f * s), 1.35f * s, mainCol);
            }
        }

        private void EnsureCurvesCached(Rect r)
        {
            if (_curvesCached
                && Mathf.Abs(r.width - _cachedCurveRect.width) < 0.5f
                && Mathf.Abs(r.height - _cachedCurveRect.height) < 0.5f
                && Mathf.Abs(r.xMin - _cachedCurveRect.xMin) < 0.5f
                && Mathf.Abs(r.yMax - _cachedCurveRect.yMax) < 0.5f)
            {
                return;
            }

            _cachedCurveRect = r;
            _curvesCached = true;
            FillSampledCurve(r, 0, 0f, 1f, _curve0Full);
            FillSampledCurve(r, 0, 0.40f, 0.72f, _curve0Blue);
            FillSampledCurve(r, 1, 0f, 1f, _curve1Full);
            FillSampledCurve(r, 1, 0.12f, 0.30f, _curve1Red);
            FillSampledCurve(r, 2, 0f, 1f, _curve2Full);
            FillSampledCurve(r, 2, 0.36f, 0.50f, _curve2Gold);
            _cachedRedPrev = SampleCurveLocal(r, 1, 0.285f);
        }

        private static void FillSampledCurve(Rect r, int pathIdx, float tStart, float tEnd, Vector2[] dst)
        {
            int steps = dst.Length - 1;
            for (int i = 0; i <= steps; i++)
            {
                float t = Mathf.Lerp(tStart, tEnd, i / (float)steps);
                dst[i] = SampleCurveLocal(r, pathIdx, t);
            }
        }

        private void DrawSweepingCurves(VertexHelper vh, Rect r, Vector2 shift, float s, float masterA)
        {
            Color32 gray1 = WithAlpha(InkGray, 0.30f * masterA);
            Color32 gray2 = WithAlpha(InkGray, 0.26f * masterA);
            Color32 gray3 = WithAlpha(InkGray, 0.22f * masterA);

            // 曲线 1（含右上 Loop-de-Loop）
            DrawCachedCurve(vh, _curve0Full, 1.45f * s, false, shift, gray1);
            // 钴蓝高亮环段
            DrawCachedCurve(vh, _curve0Blue, 2.0f * s, false, shift, WithAlpha(Blue, 0.82f * masterA));
            Vector2 blueDot1 = SvgToLocal(r, new Vector2(1275f, 190f)) + shift;
            Vector2 blueDot2 = SvgToLocal(r, new Vector2(1248f, 214f)) + shift;
            AddCircle(vh, blueDot1, 3.8f * s, 12, WithAlpha(PaperBg, masterA));
            AddRing(vh, blueDot1, 3.8f * s, 1.5f * s, 12, WithAlpha(Blue, 0.85f * masterA));
            AddRing(vh, blueDot2, 3.2f * s, 1.4f * s, 12, WithAlpha(Blue, 0.85f * masterA));

            // 曲线 2（虚线）+ 左上朱红高亮段与箭头
            DrawCachedCurve(vh, _curve1Full, 1.35f * s, true, shift, gray2);
            DrawCachedCurve(vh, _curve1Red, 1.95f * s, false, shift, WithAlpha(Red, 0.82f * masterA));
            Vector2 redStart = _curve1Red[0] + shift;
            Vector2 redEnd = _curve1Red[_curve1Red.Length - 1] + shift;
            Vector2 redPrev = _cachedRedPrev + shift;
            Vector2 redDir = (redEnd - redPrev).normalized;
            Vector2 redPerp = new Vector2(-redDir.y, redDir.x);
            AddCircle(vh, redStart, 3.4f * s, 12, WithAlpha(PaperBg, masterA));
            AddRing(vh, redStart, 3.4f * s, 1.45f * s, 12, WithAlpha(Red, 0.85f * masterA));
            AddSegment(vh, redEnd, redEnd - redDir * (9f * s) + redPerp * (4.5f * s), 1.8f * s, WithAlpha(Red, 0.85f * masterA));
            AddSegment(vh, redEnd, redEnd - redDir * (9f * s) - redPerp * (4.5f * s), 1.8f * s, WithAlpha(Red, 0.85f * masterA));

            // 曲线 3 + 右下暖金高亮段
            DrawCachedCurve(vh, _curve2Full, 1.30f * s, false, shift, gray3);
            DrawCachedCurve(vh, _curve2Gold, 1.95f * s, false, shift, WithAlpha(Gold, 0.84f * masterA));
            Vector2 goldDot = _curve2Gold[_curve2Gold.Length - 1] + shift;
            AddCircle(vh, goldDot, 3.6f * s, 12, WithAlpha(PaperBg, masterA));
            AddRing(vh, goldDot, 3.6f * s, 1.45f * s, 12, WithAlpha(Gold, 0.86f * masterA));
        }

        private static void DrawCachedCurve(VertexHelper vh, Vector2[] pts, float width, bool dashed, Vector2 shift, Color32 col)
        {
            Vector2 prev = pts[0] + shift;
            for (int i = 1; i < pts.Length; i++)
            {
                Vector2 cur = pts[i] + shift;
                if (!dashed || (i & 1) == 1)
                {
                    AddSegment(vh, prev, cur, width, col);
                }
                prev = cur;
            }
        }

        private void DrawConfettiShape(VertexHelper vh, ConfettiKind kind, Vector2 center, float rotRad, float s, Color32 col, bool withAccent)
        {
            float cs = Mathf.Cos(rotRad);
            float sn = Mathf.Sin(rotRad);
            Vector2 Xform(float lx, float ly) => new Vector2(center.x + (lx * cs - ly * sn) * s, center.y + (lx * sn + ly * cs) * s);

            switch (kind)
            {
                case ConfettiKind.Capsule:
                {
                    Vector2 a = Xform(0f, -5.2f);
                    Vector2 b = Xform(0f, 5.2f);
                    AddSegment(vh, a, b, 10.5f * s, col);
                    AddCircle(vh, a, 5.25f * s, 10, col);
                    AddCircle(vh, b, 5.25f * s, 10, col);
                    if (withAccent) AddCircle(vh, Xform(2.0f, 3.2f), 1.6f * s, 8, PaperWhite);
                    break;
                }
                case ConfettiKind.CoinRing:
                {
                    AddRing(vh, center, 5.8f * s, 1.9f * s, 14, col);
                    AddSegment(vh, Xform(0f, -2.8f), Xform(0f, 2.8f), 1.4f * s, col);
                    break;
                }
                case ConfettiKind.Squiggle:
                {
                    Vector2 p0 = Xform(-10f, -2f);
                    Vector2 p1 = Xform(-5f, 3.5f);
                    Vector2 p2 = Xform(0f, -2.5f);
                    Vector2 p3 = Xform(5f, 3f);
                    Vector2 p4 = Xform(10f, -1f);
                    float w = 2.1f * s;
                    AddSegment(vh, p0, p1, w, col);
                    AddSegment(vh, p1, p2, w, col);
                    AddSegment(vh, p2, p3, w, col);
                    AddSegment(vh, p3, p4, w, col);
                    break;
                }
                case ConfettiKind.Tri:
                {
                    AddTri(vh, Xform(0f, 6.2f), Xform(5.8f, -4.8f), Xform(-5.8f, -4.8f), col);
                    break;
                }
                case ConfettiKind.Diamond:
                {
                    Vector2 top = Xform(0f, 6.4f);
                    Vector2 right = Xform(4.8f, 0f);
                    Vector2 bot = Xform(0f, -6.4f);
                    Vector2 left = Xform(-4.8f, 0f);
                    AddTri(vh, top, right, bot, col);
                    AddTri(vh, top, bot, left, col);
                    break;
                }
                case ConfettiKind.Ring:
                {
                    AddRing(vh, center, 4.8f * s, 1.8f * s, 14, col);
                    break;
                }
                default:
                {
                    float rOut = 6.5f * s;
                    float rIn = 1.9f * s;
                    for (int k = 0; k < 8; k++)
                    {
                        float a = rotRad + k * (Mathf.PI * 0.25f);
                        float rad = (k % 2 == 0) ? rOut : rIn;
                        _starScratch[k] = center + new Vector2(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad);
                    }
                    for (int k = 0; k < 8; k++)
                    {
                        AddTri(vh, center, _starScratch[k], _starScratch[(k + 1) % 8], col);
                    }
                    break;
                }
            }
        }

        private static Vector2 SvgToLocal(Rect r, Vector2 svgPt)
        {
            float scale = Mathf.Max(r.width / 1600f, r.height / 900f);
            float ox = r.xMin + (r.width - 1600f * scale) * 0.5f;
            float oyTop = r.yMax - (r.height - 900f * scale) * 0.5f;
            return new Vector2(ox + svgPt.x * scale, oyTop - svgPt.y * scale);
        }

        private static Vector2 SampleCurveLocal(Rect r, int pathIndex, float t)
        {
            Vector2 svgPt;
            if (pathIndex == 0)
            {
                float seg = t * 5f;
                int s = Mathf.Clamp(Mathf.FloorToInt(seg), 0, 4);
                float u = seg - s;
                switch (s)
                {
                    case 0: svgPt = Cubic(new Vector2(-60, 760), new Vector2(210, 680), new Vector2(410, 470), new Vector2(680, 390), u); break;
                    case 1: svgPt = Cubic(new Vector2(680, 390), new Vector2(920, 320), new Vector2(1180, 280), new Vector2(1275, 190), u); break;
                    case 2: svgPt = Cubic(new Vector2(1275, 190), new Vector2(1345, 124), new Vector2(1280, 54), new Vector2(1218, 98), u); break;
                    case 3: svgPt = Cubic(new Vector2(1218, 98), new Vector2(1156, 142), new Vector2(1216, 250), new Vector2(1365, 215), u); break;
                    default: svgPt = Cubic(new Vector2(1365, 215), new Vector2(1465, 192), new Vector2(1555, 152), new Vector2(1660, 112), u); break;
                }
            }
            else if (pathIndex == 1)
            {
                float seg = t * 2f;
                int s = Mathf.Clamp(Mathf.FloorToInt(seg), 0, 1);
                float u = seg - s;
                svgPt = s == 0
                    ? Cubic(new Vector2(-40, 245), new Vector2(220, 305), new Vector2(360, 540), new Vector2(670, 675), u)
                    : Cubic(new Vector2(670, 675), new Vector2(960, 802), new Vector2(1280, 740), new Vector2(1650, 565), u);
            }
            else
            {
                float seg = t * 2f;
                int s = Mathf.Clamp(Mathf.FloorToInt(seg), 0, 1);
                float u = seg - s;
                svgPt = s == 0
                    ? Cubic(new Vector2(140, 930), new Vector2(440, 790), new Vector2(990, 830), new Vector2(1460, 390), u)
                    : Cubic(new Vector2(1460, 390), new Vector2(1545, 310), new Vector2(1605, 268), new Vector2(1665, 246), u);
            }

            return SvgToLocal(r, svgPt);
        }

        private static Vector2 Cubic(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float u = 1f - t;
            return u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3;
        }

        private static Color32 WithAlpha(Color32 c, float a01)
        {
            return new Color32(c.r, c.g, c.b, (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(a01) * 255f), 0, 255));
        }

        private static void AddTri(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color32 col)
        {
            int idx = vh.currentVertCount;
            vh.AddVert(a, col, Vector2.zero);
            vh.AddVert(b, col, Vector2.zero);
            vh.AddVert(c, col, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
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

        private static void AddCircle(VertexHelper vh, Vector2 center, float radius, int segs, Color32 col)
        {
            if (radius <= 0.1f) return;
            int cIdx = vh.currentVertCount;
            vh.AddVert(center, col, Vector2.zero);
            for (int i = 0; i < segs; i++)
            {
                float a = i * (Mathf.PI * 2f / segs);
                vh.AddVert(center + new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius), col, Vector2.zero);
            }
            for (int i = 0; i < segs; i++)
            {
                vh.AddTriangle(cIdx, cIdx + 1 + i, cIdx + 1 + ((i + 1) % segs));
            }
        }

        private static void AddRing(VertexHelper vh, Vector2 center, float radius, float width, int segs, Color32 col)
        {
            float rOut = radius + width * 0.5f;
            float rIn = Mathf.Max(0.1f, radius - width * 0.5f);
            int baseIdx = vh.currentVertCount;
            for (int i = 0; i < segs; i++)
            {
                float a = i * (Mathf.PI * 2f / segs);
                float cs = Mathf.Cos(a);
                float sn = Mathf.Sin(a);
                vh.AddVert(center + new Vector2(cs * rOut, sn * rOut), col, Vector2.zero);
                vh.AddVert(center + new Vector2(cs * rIn, sn * rIn), col, Vector2.zero);
            }
            for (int i = 0; i < segs; i++)
            {
                int n = (i + 1) % segs;
                int v0 = baseIdx + i * 2;
                int v1 = baseIdx + n * 2;
                vh.AddTriangle(v0, v1, v1 + 1);
                vh.AddTriangle(v0, v1 + 1, v0 + 1);
            }
        }

        private static void AddDashedRing(VertexHelper vh, Vector2 center, float radius, float width, int segs, Color32 col)
        {
            float rOut = radius + width * 0.5f;
            float rIn = Mathf.Max(0.1f, radius - width * 0.5f);
            for (int i = 0; i < segs; i += 2)
            {
                float a0 = i * (Mathf.PI * 2f / segs);
                float a1 = (i + 1) * (Mathf.PI * 2f / segs);
                int idx = vh.currentVertCount;
                vh.AddVert(center + new Vector2(Mathf.Cos(a0) * rOut, Mathf.Sin(a0) * rOut), col, Vector2.zero);
                vh.AddVert(center + new Vector2(Mathf.Cos(a0) * rIn, Mathf.Sin(a0) * rIn), col, Vector2.zero);
                vh.AddVert(center + new Vector2(Mathf.Cos(a1) * rOut, Mathf.Sin(a1) * rOut), col, Vector2.zero);
                vh.AddVert(center + new Vector2(Mathf.Cos(a1) * rIn, Mathf.Sin(a1) * rIn), col, Vector2.zero);
                vh.AddTriangle(idx, idx + 2, idx + 3);
                vh.AddTriangle(idx, idx + 3, idx + 1);
            }
        }
    }
}
