using System;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.Boot
{
    public sealed class BootOrbitLinesGraphic : MaskableGraphic
    {
        private struct PulseRing
        {
            public bool Active;
            public float Radius;
            public float MaxRadius;
            public float Speed;
            public float StartAlpha;
            public float Width;
            public bool CobaltBlue;
        }

        private const int MaxPulses = 10;
        private const int MaxNodes = 4;
        private const int PulseSegments = 56;
        private const int SmallCircleSegments = 14;

        private static readonly Color32 InkColor = new Color32(31, 34, 40, 255);
        private static readonly Color32 PaperBgColor = new Color32(239, 236, 226, 255);
        private static readonly Color32 RedColor = new Color32(224, 50, 70, 255);
        private static readonly Color32 BlueColor = new Color32(28, 94, 227, 255);
        private static readonly Color32 GoldColor = new Color32(232, 166, 34, 255);

        private static readonly Color32[] SwatchPalette = new Color32[]
        {
            new Color32(224, 50, 70, 255),   // 朱砂红 #E03246
            new Color32(28, 94, 227, 255),   // 钴蓝   #1C5EE3
            new Color32(236, 160, 20, 255),  // 暖金   #ECA014
            new Color32(20, 166, 115, 255)   // 翠绿   #14A673
        };

        private readonly PulseRing[] _pulses = new PulseRing[MaxPulses];
        private readonly Vector2[] _nodePositions = new Vector2[MaxNodes];
        private readonly Vector2[] _sortedNodes = new Vector2[MaxNodes];
        private readonly float[] _sortedAngles = new float[MaxNodes];
        private readonly Vector2[] _ringOuterScratch = new Vector2[PulseSegments];
        private readonly Vector2[] _ringInnerScratch = new Vector2[PulseSegments];

        private static readonly float[] DefaultNodeRadii = { 98f, 130f, 130f, 162f };
        private static readonly float[] DefaultNodeAnglesRad = { 0.45f, 2.15f, 5.20f, 3.72f };
        private static readonly float[] NodeDiamondSizes = { 7.35f, 7.05f, 7.35f, 6.90f };

        private float _orbitScale = 1f;
        private float _speedMult = 1f;
        private float _lanAlpha;
        private float _lanBoost;
        private float _swatchReveal;
        private float _replayTicksAlpha;
        private float _settingsDialAngle;
        private float _settingsActive;
        private float _rewindOffsetDeg;
        private float _exitFade;
        private float _soloBadgeAlpha = 1f;
        private float _pulseTime;
        private Vector2 _parallaxMid;
        private Vector2 _parallaxOut;
        private int _nodeCount;

        private float _rotInner = 14f;
        private float _rotMid = -26f;
        private int _pulseCursor;
        private int _lastDirtyFrame = -1;
        private bool _paused;

        public void SetPaused(bool paused) => _paused = paused;

        private void MarkVerticesDirtyOnce()
        {
            if (Application.isPlaying)
            {
                int frame = Time.frameCount;
                if (_lastDirtyFrame == frame) return;
                _lastDirtyFrame = frame;
            }
            SetVerticesDirty();
        }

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
            SetVerticesDirty();
        }

        /// <summary>
        /// 更新轨道视觉参数；settingsDialAngle 使用角度制（Degrees）。
        /// </summary>
        public void SetState(
            float orbitScale,
            float speedMult,
            float lanAlpha,
            float lanBoost,
            float swatchReveal,
            float replayTicksAlpha,
            float settingsDialAngle,
            float exitFade,
            Vector2[] nodeLocalPositions)
        {
            _orbitScale = Mathf.Max(0.05f, orbitScale);
            _speedMult = speedMult;
            _lanAlpha = Mathf.Clamp01(lanAlpha);
            _lanBoost = Mathf.Max(0f, lanBoost);
            _swatchReveal = Mathf.Clamp01(swatchReveal);
            _replayTicksAlpha = Mathf.Clamp01(replayTicksAlpha);
            _settingsDialAngle = settingsDialAngle;
            _exitFade = Mathf.Clamp01(exitFade);

            if (nodeLocalPositions != null)
            {
                _nodeCount = Mathf.Min(nodeLocalPositions.Length, MaxNodes);
                for (int i = 0; i < _nodeCount; i++)
                {
                    _nodePositions[i] = nodeLocalPositions[i];
                }
            }
            else
            {
                _nodeCount = 0;
            }

            MarkVerticesDirtyOnce();
        }

        public void SetDisplayContext(float soloBadgeAlpha, float pulseTime, Vector2 parallaxMid, Vector2 parallaxOut)
        {
            _soloBadgeAlpha = Mathf.Clamp01(soloBadgeAlpha);
            _pulseTime = pulseTime;
            _parallaxMid = parallaxMid;
            _parallaxOut = parallaxOut;
            MarkVerticesDirtyOnce();
        }

        public void SetExtendedVisualState(float settingsActive, float rewindOffsetDeg)
        {
            _settingsActive = Mathf.Clamp01(settingsActive);
            _rewindOffsetDeg = rewindOffsetDeg;
            MarkVerticesDirtyOnce();
        }

        public void SpawnRadarPulse()
        {
            _pulses[_pulseCursor] = new PulseRing
            {
                Active = true,
                Radius = 62f,
                MaxRadius = 236f,
                Speed = 265f,
                StartAlpha = 0.88f,
                Width = 1.35f,
                CobaltBlue = true
            };
            _pulseCursor = (_pulseCursor + 1) % MaxPulses;
            MarkVerticesDirtyOnce();
        }

        public void SpawnGoldRipple()
        {
            _pulses[_pulseCursor] = new PulseRing
            {
                Active = true,
                Radius = 64f,
                MaxRadius = 212f,
                Speed = 215f,
                StartAlpha = 0.86f,
                Width = 1.25f,
                CobaltBlue = false
            };
            _pulseCursor = (_pulseCursor + 1) % MaxPulses;
            MarkVerticesDirtyOnce();
        }

        private void Update()
        {
            if (_paused)
            {
                return;
            }

            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
            if (dt <= 0f)
            {
                return;
            }

            bool dirty = false;

            if (Mathf.Abs(_speedMult) > 0.001f)
            {
                _rotInner += dt * 8.0f * _speedMult;
                _rotMid -= dt * 5.2f * _speedMult;
                if (_rotInner > 3600f || _rotInner < -3600f)
                {
                    _rotInner %= 360f;
                }
                if (_rotMid > 3600f || _rotMid < -3600f)
                {
                    _rotMid %= 360f;
                }
                dirty = true;
            }

            for (int i = 0; i < MaxPulses; i++)
            {
                if (!_pulses[i].Active)
                {
                    continue;
                }

                _pulses[i].Radius += _pulses[i].Speed * dt;
                if (_pulses[i].Radius >= _pulses[i].MaxRadius)
                {
                    _pulses[i].Active = false;
                }
                dirty = true;
            }

            if (dirty)
            {
                MarkVerticesDirtyOnce();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float globalDim = color.a * (1f - _exitFade * 0.72f);
            if (globalDim <= 0.001f)
            {
                return;
            }

            Vector2 center = rectTransform.rect.center;
            Vector2 midCenter = center + _parallaxMid;
            Vector2 outCenter = center + _parallaxOut;

            if (_nodeCount <= 0)
            {
                _nodeCount = MaxNodes;
                for (int i = 0; i < MaxNodes; i++)
                {
                    float r = DefaultNodeRadii[i] * _orbitScale;
                    float a = DefaultNodeAnglesRad[i];
                    _nodePositions[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                }
            }

            DrawConcentricOrbitsAndLeaders(vh, midCenter, outCenter, globalDim);
            DrawOuterMechanicalScale(vh, outCenter, globalDim);
            DrawReplayTimelineTicks(vh, outCenter, globalDim);
            DrawStyleSwatchArc(vh, midCenter, globalDim);
            DrawLanTopology(vh, midCenter, globalDim);
            DrawOrbitFactionDiamonds(vh, midCenter, outCenter, globalDim);
            DrawPulses(vh, midCenter, globalDim);
        }

        private void DrawOrbitFactionDiamonds(VertexHelper vh, Vector2 midCenter, Vector2 outCenter, float globalDim)
        {
            int count = Mathf.Min(_nodeCount, MaxNodes);
            float pulse = 0.5f + 0.5f * Mathf.Sin(_pulseTime * 3.4f);

            for (int i = 0; i < count; i++)
            {
                Vector2 origin = (i == 3) ? outCenter : midCenter;
                Vector2 pos = origin + _nodePositions[i];
                Color32 col = SwatchPalette[i & 3];
                float size = NodeDiamondSizes[i & 3];

                // 单机模式下槽 0 红菱形获得专属双层呼吸光环
                if (i == 0 && _soloBadgeAlpha > 0.04f)
                {
                    float outerAlpha = (0.34f + pulse * 0.30f) * _soloBadgeAlpha * globalDim;
                    AddFullRing(vh, pos, Mathf.Max(1f, size + 8.5f + pulse * 3.8f), 1.3f, SmallCircleSegments + 4, WithAlpha(col, outerAlpha));
                }

                // 4 枚菱形常驻细外光环
                float ringAlpha = (_lanBoost > 0.1f ? 0.56f : 0.32f) * globalDim;
                AddFullRing(vh, pos, Mathf.Max(1f, size + 5.2f + _lanBoost * 2.4f), 0.95f, SmallCircleSegments + 2, WithAlpha(col, ringAlpha));

                // 4 枚阵营实心菱形本体
                AddDiamond(vh, pos, size, WithAlpha(col, 0.96f * globalDim));
            }
        }

        private void DrawConcentricOrbitsAndLeaders(VertexHelper vh, Vector2 midCenter, Vector2 outCenter, float globalDim)
        {
            // 四个同心圆环等距 32px：金币外缘 ~66 -> 内轨 98 -> 中轨 130 -> 外轨 162
            float r1 = 98f * _orbitScale;
            float r2 = 130f * _orbitScale;
            float r3 = 162f * _orbitScale;

            Color32 inkStrong = WithAlpha(InkColor, 0.42f * globalDim);
            Color32 inkMid = WithAlpha(InkColor, 0.36f * globalDim);
            Color32 inkSoft = WithAlpha(InkColor, 0.26f * globalDim);

            // 内轨 r=98：实弧 + 虚弧（加深加粗）
            float innerRot = _rotInner + _rewindOffsetDeg;
            float midRot = _rotMid + _rewindOffsetDeg;
            AddArcStroke(vh, midCenter, r1, innerRot, innerRot + 212f, 1.55f, 34, inkStrong);
            AddDashedArc(vh, midCenter, r1, innerRot + 226f, innerRot + 345f, 3.6f, 5.0f, 1.25f, inkSoft);

            // 中轨 r=130：双段非对称实弧
            AddArcStroke(vh, midCenter, r2, midRot, midRot + 166f, 1.45f, 30, inkMid);
            AddArcStroke(vh, midCenter, r2, midRot + 202f, midRot + 310f, 1.30f, 20, inkSoft);

            // 外轨 r=162：主机械刻度弧（悬停设置时加粗加深）+ 反向虚线弧
            float dialDeg = _settingsDialAngle + _rewindOffsetDeg;
            float outerAlpha = Mathf.Lerp(0.36f, 0.72f, _settingsActive) * globalDim;
            float outerWidth = Mathf.Lerp(1.45f, 2.20f, _settingsActive);
            AddArcStroke(vh, outCenter, r3, dialDeg - 37f, dialDeg + 130f, outerWidth, 36, WithAlpha(InkColor, outerAlpha));
            AddDashedArc(vh, outCenter, r3, dialDeg + 162f, dialDeg + 292f, 4.0f, 6.0f, 1.25f, inkSoft);

            // 两条轨道切线引出标（左下菱形端 + 左上空心环端）
            DrawTangentLeader(vh, outCenter, r3, -136f, 28f, 30f, -1f, false, inkMid, WithAlpha(InkColor, 0.62f * globalDim));
            DrawTangentLeader(vh, midCenter, r2, 146f, 26f, 28f, 1f, true, inkMid, inkMid);
        }

        private void DrawOuterMechanicalScale(VertexHelper vh, Vector2 center, float globalDim)
        {
            // 外圈 19 格机械刻度弧（悬停设置/点击棘轮时主刻度朱红高亮伸长 + 外缘游标指针显影）
            const int tickCount = 19;
            float r3 = 162f * _orbitScale;
            float startDeg = _settingsDialAngle + _rewindOffsetDeg - 31.5f;
            float spanDeg = 115.2f;
            float sAct = _settingsActive;

            Color32 majorBase = WithAlpha(InkColor, 0.52f * globalDim);
            Color32 majorHot = WithAlpha(RedColor, 0.94f * globalDim);
            Color32 majorCol = Color32.Lerp(majorBase, majorHot, sAct);
            Color32 minorCol = WithAlpha(InkColor, Mathf.Lerp(0.30f, 0.58f, sAct) * globalDim);

            float majorLen = Mathf.Lerp(8.8f, 13.8f, sAct);
            float minorLen = Mathf.Lerp(4.4f, 6.8f, sAct);
            float majorW = Mathf.Lerp(1.50f, 2.15f, sAct);
            float minorW = Mathf.Lerp(1.15f, 1.45f, sAct);

            for (int i = 0; i < tickCount; i++)
            {
                float t = i / (float)(tickCount - 1);
                float deg = startDeg + t * spanDeg;
                bool isMajor = (i % 6 == 0);
                DrawRadialTick(vh, center, r3, r3 + (isMajor ? majorLen : minorLen), deg, isMajor ? majorW : minorW, isMajor ? majorCol : minorCol);
            }

            // 悬停设置时，在外圈刻度弧中点外缘浮现朱砂红三角游标指针
            if (sAct > 0.02f)
            {
                float ptrDeg = startDeg + spanDeg * 0.5f;
                float ptrRad = ptrDeg * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(ptrRad), Mathf.Sin(ptrRad));
                Vector2 perp = new Vector2(-dir.y, dir.x);
                float tipR = r3 + majorLen + Mathf.Lerp(6f, 3.2f, sAct);
                float baseR = tipR + 7.2f;
                Vector2 tip = center + dir * tipR;
                Vector2 b0 = center + dir * baseR + perp * 4.4f;
                Vector2 b1 = center + dir * baseR - perp * 4.4f;
                Color32 ptrCol = WithAlpha(RedColor, 0.92f * sAct * globalDim);
                int idx = vh.currentVertCount;
                vh.AddVert(new Vector3(tip.x, tip.y, 0f), ptrCol, Vector4.zero);
                vh.AddVert(new Vector3(b0.x, b0.y, 0f), ptrCol, Vector4.zero);
                vh.AddVert(new Vector3(b1.x, b1.y, 0f), ptrCol, Vector4.zero);
                vh.AddTriangle(idx, idx + 1, idx + 2);
            }
        }

        private void DrawReplayTimelineTicks(VertexHelper vh, Vector2 center, float globalDim)
        {
            if (_replayTicksAlpha <= 0.01f)
            {
                return;
            }

            // 12 格录像时间轴刻度点（绕外轨 r3 + 12 均布，随回卷偏转）
            float r = 162f * _orbitScale + 12f;
            float alpha = _replayTicksAlpha * globalDim;
            float rotOffsetRad = _rewindOffsetDeg * Mathf.Deg2Rad;
            Color32 redDot = WithAlpha(RedColor, alpha);
            Color32 inkDot = WithAlpha(InkColor, 0.40f * alpha);

            for (int i = 0; i < 12; i++)
            {
                float rad = (i / 12f) * Mathf.PI * 2f + rotOffsetRad;
                Vector2 pt = new Vector2(center.x + Mathf.Cos(rad) * r, center.y + Mathf.Sin(rad) * r);
                bool major = (i % 3 == 0);
                AddFilledCircle(vh, pt, major ? 2.4f : 1.5f, 10, major ? redDot : inkDot);
            }
        }

        private void DrawStyleSwatchArc(VertexHelper vh, Vector2 center, float globalDim)
        {
            if (_swatchReveal <= 0.01f)
            {
                return;
            }

            // 45° 四色风格色标弧（居中于中轨 130 与外轨 162 之间：r=146）
            float sR = 146f * _orbitScale;
            float arcStartDeg = 25f;
            float arcSpanDeg = 45f * _swatchReveal;
            Color32 arcInk = WithAlpha(InkColor, 0.36f * _swatchReveal * globalDim);

            AddArcStroke(vh, center, sR, arcStartDeg - 3.5f, arcStartDeg + arcSpanDeg + 3.5f, 1.0f, 16, arcInk);
            DrawRadialTick(vh, center, sR - 4f, sR + 4f, arcStartDeg - 3.5f, 1.0f, arcInk);
            DrawRadialTick(vh, center, sR - 4f, sR + 4f, arcStartDeg + arcSpanDeg + 3.5f, 1.0f, arcInk);

            for (int i = 0; i < 4; i++)
            {
                float frac = i / 3f;
                float dotReveal = Mathf.Clamp01((_swatchReveal - frac * 0.25f) / 0.75f);
                if (dotReveal <= 0.01f)
                {
                    continue;
                }

                float deg = arcStartDeg + frac * 45f;
                float rad = deg * Mathf.Deg2Rad;
                Vector2 pos = new Vector2(center.x + Mathf.Cos(rad) * sR, center.y + Mathf.Sin(rad) * sR);
                bool isTop = (i == 0);
                float a = dotReveal * globalDim;

                Color32 swatchCol = SwatchPalette[i];
                AddFilledCircle(vh, pos, isTop ? 8.4f : 6.4f, SmallCircleSegments, WithAlpha(PaperBgColor, a));
                AddFullRing(
                    vh,
                    pos,
                    isTop ? 7.3f : 5.4f,
                    isTop ? 1.35f : 0.95f,
                    SmallCircleSegments,
                    isTop ? WithAlpha(swatchCol, a) : WithAlpha(InkColor, 0.36f * a)
                );
                AddFilledCircle(vh, pos, (isTop ? 4.1f : 3.2f) * dotReveal, SmallCircleSegments, WithAlpha(swatchCol, a));
            }
        }

        private void DrawLanTopology(VertexHelper vh, Vector2 center, float globalDim)
        {
            if (_lanAlpha <= 0.01f || _nodeCount < 2)
            {
                return;
            }

            // 按相对中心极角排序（原位插入排序，零 GC），防止四边形连线自交
            for (int i = 0; i < _nodeCount; i++)
            {
                Vector2 p = _nodePositions[i];
                float ang = Mathf.Atan2(p.y, p.x);
                int j = i - 1;
                while (j >= 0 && _sortedAngles[j] > ang)
                {
                    _sortedAngles[j + 1] = _sortedAngles[j];
                    _sortedNodes[j + 1] = _sortedNodes[j];
                    j--;
                }
                _sortedAngles[j + 1] = ang;
                _sortedNodes[j + 1] = p;
            }

            float boost = Mathf.Clamp01(_lanBoost);
            bool solidMode = boost >= 0.12f;

            float perimeterAlpha = (solidMode ? (0.72f + boost * 0.24f) : 0.62f) * _lanAlpha * globalDim;
            float perimeterWidth = solidMode ? (1.40f + boost * 0.50f) : 1.35f;
            Color32 perimeterCol = WithAlpha(BlueColor, perimeterAlpha);

            for (int i = 0; i < _nodeCount; i++)
            {
                int next = (i + 1) % _nodeCount;
                if (_nodeCount == 2 && i == 1)
                {
                    break;
                }

                Vector2 p0 = center + _sortedNodes[i];
                Vector2 p1 = center + _sortedNodes[next];
                if (solidMode)
                {
                    AddLineSegment(vh, p0, p1, perimeterWidth, perimeterCol);
                }
                else
                {
                    AddDashedLine(vh, p0, p1, 5.5f, 4.5f, perimeterWidth, perimeterCol);
                }
            }

            // 4 节点对角线
            if (_nodeCount == 4)
            {
                Color32 diagCol = solidMode
                    ? WithAlpha(BlueColor, 0.62f * _lanAlpha * globalDim)
                    : WithAlpha(BlueColor, 0.34f * _lanAlpha * globalDim);
                float diagWidth = solidMode ? 1.25f : 1.0f;

                Vector2 d0 = center + _sortedNodes[0];
                Vector2 d1 = center + _sortedNodes[1];
                Vector2 d2 = center + _sortedNodes[2];
                Vector2 d3 = center + _sortedNodes[3];

                if (solidMode)
                {
                    AddLineSegment(vh, d0, d2, diagWidth, diagCol);
                    AddLineSegment(vh, d1, d3, diagWidth, diagCol);
                }
                else
                {
                    AddDashedLine(vh, d0, d2, 4.0f, 5.0f, diagWidth, diagCol);
                    AddDashedLine(vh, d1, d3, 4.0f, 5.0f, diagWidth, diagCol);
                }
            }
        }

        private void DrawPulses(VertexHelper vh, Vector2 center, float globalDim)
        {
            for (int i = 0; i < MaxPulses; i++)
            {
                if (!_pulses[i].Active)
                {
                    continue;
                }

                PulseRing p = _pulses[i];
                float startR = p.CobaltBlue ? 48f : 52f;
                float t = Mathf.Clamp01((p.Radius - startR) / Mathf.Max(p.MaxRadius - startR, 1f));
                float a = p.StartAlpha * (1f - t) * globalDim;
                if (a <= 0.005f)
                {
                    continue;
                }

                Color32 col = WithAlpha(p.CobaltBlue ? BlueColor : GoldColor, a);
                AddFullRing(vh, center, p.Radius * _orbitScale, p.Width, PulseSegments, col);
            }
        }

        private void DrawTangentLeader(
            VertexHelper vh,
            Vector2 center,
            float radius,
            float angleDeg,
            float bendLen,
            float tailLen,
            float flipDir,
            bool endRing,
            Color32 lineCol,
            Color32 endCol)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            Vector2 s = new Vector2(center.x + Mathf.Cos(rad) * radius, center.y + Mathf.Sin(rad) * radius);
            Vector2 tangent = new Vector2(-Mathf.Sin(rad) * flipDir, Mathf.Cos(rad) * flipDir);
            Vector2 m = s + tangent * bendLen;
            Vector2 ctrl = s + tangent * (bendLen * 0.72f);
            Vector2 e = new Vector2(m.x + (m.x >= center.x ? tailLen : -tailLen), m.y);

            const int curveSteps = 6;
            Vector2 prev = s;
            for (int i = 1; i <= curveSteps; i++)
            {
                float t = i / (float)curveSteps;
                float u = 1f - t;
                Vector2 pt = (u * u) * s + (2f * u * t) * ctrl + (t * t) * m;
                AddLineSegment(vh, prev, pt, 0.9f, lineCol);
                prev = pt;
            }
            AddLineSegment(vh, m, e, 0.9f, lineCol);

            float dirSign = e.x >= m.x ? 1f : -1f;
            if (endRing)
            {
                AddFullRing(vh, new Vector2(e.x + dirSign * 3.5f, e.y), 2.8f, 0.9f, 12, endCol);
            }
            else
            {
                AddDiamond(vh, new Vector2(e.x + dirSign * 4.0f, e.y), 3.2f, endCol);
            }
        }

        private void AddFullRing(VertexHelper vh, Vector2 center, float radius, float thickness, int segments, Color32 col)
        {
            if (col.a == 0 || radius <= thickness * 0.5f)
            {
                return;
            }

            int seg = Mathf.Clamp(segments, 6, PulseSegments);
            float rOut = radius + thickness * 0.5f;
            float rIn = Mathf.Max(0f, radius - thickness * 0.5f);

            for (int i = 0; i < seg; i++)
            {
                float ang = (i / (float)seg) * Mathf.PI * 2f;
                float cs = Mathf.Cos(ang);
                float sn = Mathf.Sin(ang);
                _ringOuterScratch[i] = new Vector2(center.x + cs * rOut, center.y + sn * rOut);
                _ringInnerScratch[i] = new Vector2(center.x + cs * rIn, center.y + sn * rIn);
            }

            int baseIdx = vh.currentVertCount;
            for (int i = 0; i < seg; i++)
            {
                vh.AddVert(_ringOuterScratch[i], col, Vector4.zero);
                vh.AddVert(_ringInnerScratch[i], col, Vector4.zero);
            }

            for (int i = 0; i < seg; i++)
            {
                int next = (i + 1) % seg;
                int o0 = baseIdx + i * 2;
                int i0 = o0 + 1;
                int o1 = baseIdx + next * 2;
                int i1 = o1 + 1;
                vh.AddTriangle(o0, o1, i1);
                vh.AddTriangle(o0, i1, i0);
            }
        }

        private static void AddArcStroke(
            VertexHelper vh,
            Vector2 center,
            float radius,
            float startDeg,
            float endDeg,
            float thickness,
            int segments,
            Color32 col)
        {
            if (col.a == 0 || segments < 1 || radius <= thickness * 0.5f)
            {
                return;
            }

            float rOut = radius + thickness * 0.5f;
            float rIn = Mathf.Max(0f, radius - thickness * 0.5f);
            int baseIdx = vh.currentVertCount;

            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float rad = Mathf.Lerp(startDeg, endDeg, t) * Mathf.Deg2Rad;
                float cs = Mathf.Cos(rad);
                float sn = Mathf.Sin(rad);
                vh.AddVert(new Vector3(center.x + cs * rOut, center.y + sn * rOut, 0f), col, Vector4.zero);
                vh.AddVert(new Vector3(center.x + cs * rIn, center.y + sn * rIn, 0f), col, Vector4.zero);
            }

            for (int i = 0; i < segments; i++)
            {
                int o0 = baseIdx + i * 2;
                vh.AddTriangle(o0, o0 + 2, o0 + 3);
                vh.AddTriangle(o0, o0 + 3, o0 + 1);
            }
        }

        private static void AddDashedArc(
            VertexHelper vh,
            Vector2 center,
            float radius,
            float startDeg,
            float endDeg,
            float dashDeg,
            float gapDeg,
            float thickness,
            Color32 col)
        {
            if (col.a == 0 || endDeg <= startDeg)
            {
                return;
            }

            float cursor = startDeg;
            float step = Mathf.Max(dashDeg + gapDeg, 0.5f);
            while (cursor < endDeg)
            {
                float segEnd = Mathf.Min(cursor + dashDeg, endDeg);
                AddArcStroke(vh, center, radius, cursor, segEnd, thickness, 2, col);
                cursor += step;
            }
        }

        private static void DrawRadialTick(
            VertexHelper vh,
            Vector2 center,
            float rInner,
            float rOuter,
            float angleDeg,
            float width,
            Color32 col)
        {
            if (col.a == 0)
            {
                return;
            }

            float rad = angleDeg * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            AddLineSegment(vh, center + dir * rInner, center + dir * rOuter, width, col);
        }

        private static void AddDashedLine(
            VertexHelper vh,
            Vector2 p0,
            Vector2 p1,
            float dashLen,
            float gapLen,
            float width,
            Color32 col)
        {
            if (col.a == 0)
            {
                return;
            }

            Vector2 delta = p1 - p0;
            float totalLen = delta.magnitude;
            if (totalLen <= 0.1f)
            {
                return;
            }

            Vector2 dir = delta / totalLen;
            float cursor = 0f;
            float stride = Mathf.Max(dashLen + gapLen, 0.5f);
            while (cursor < totalLen)
            {
                float segEnd = Mathf.Min(cursor + dashLen, totalLen);
                AddLineSegment(vh, p0 + dir * cursor, p0 + dir * segEnd, width, col);
                cursor += stride;
            }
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

        private static void AddFilledCircle(VertexHelper vh, Vector2 center, float radius, int segments, Color32 col)
        {
            if (col.a == 0 || radius <= 0.1f)
            {
                return;
            }

            int centerIdx = vh.currentVertCount;
            vh.AddVert(new Vector3(center.x, center.y, 0f), col, Vector4.zero);

            for (int i = 0; i < segments; i++)
            {
                float ang = (i / (float)segments) * Mathf.PI * 2f;
                vh.AddVert(new Vector3(center.x + Mathf.Cos(ang) * radius, center.y + Mathf.Sin(ang) * radius, 0f), col, Vector4.zero);
            }

            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                vh.AddTriangle(centerIdx, centerIdx + 1 + i, centerIdx + 1 + next);
            }
        }

        private static void AddDiamond(VertexHelper vh, Vector2 center, float radius, Color32 col)
        {
            if (col.a == 0)
            {
                return;
            }

            float rx = radius * 0.76f;
            int idx = vh.currentVertCount;
            vh.AddVert(new Vector3(center.x, center.y + radius, 0f), col, Vector4.zero);
            vh.AddVert(new Vector3(center.x + rx, center.y, 0f), col, Vector4.zero);
            vh.AddVert(new Vector3(center.x, center.y - radius, 0f), col, Vector4.zero);
            vh.AddVert(new Vector3(center.x - rx, center.y, 0f), col, Vector4.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }

        private static Color32 WithAlpha(Color32 c, float alpha01)
        {
            byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(alpha01) * 255f), 0, 255);
            return new Color32(c.r, c.g, c.b, a);
        }
    }
}