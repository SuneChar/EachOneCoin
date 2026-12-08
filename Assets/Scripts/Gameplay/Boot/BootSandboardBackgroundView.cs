using System;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.Boot
{
    public sealed class BootSandboardBackgroundView : MaskableGraphic
    {
        private struct GridCell
        {
            public int FactionIndex;
            public float Life;
            public float MaxLife;
            public float PeakAlpha;
        }

        private struct RunnerState
        {
            public int GridX;
            public int GridY;
            public int DirIndex;
            public float StepTimer;
            public float BaseInterval;
            public float WakeDelay;
            public float CheerTimer;
        }

        private struct MiniCoinState
        {
            public bool Active;
            public int GridX;
            public int GridY;
            public float Age;
        }

        private struct StarburstState
        {
            public bool Active;
            public int GridX;
            public int GridY;
            public int FactionIndex;
            public float Age;
            public float MaxAge;
        }

        private struct WaveState
        {
            public bool Active;
            public Vector2 LocalOrigin;
            public float Radius;
            public float MaxRadius;
            public float Speed;
            public bool CobaltBlue;
        }

        private const int FactionCount = 4;
        private const int MaxCols = 64;
        private const int MaxRows = 38;
        private const int GridLineSubdivisions = 4;
        private const int MaxCoins = 3;
        private const int MaxBursts = 8;
        private const int MaxWaves = 4;
        private const int CoinRingSegments = 16;
        private const int WaveRingSegments = 48;

        private static readonly Color32[] FactionColors = new Color32[]
        {
            new Color32(224, 50, 70, 255),   // 朱砂红 #E03246
            new Color32(28, 94, 227, 255),   // 钴蓝   #1C5EE3
            new Color32(236, 160, 20, 255),  // 暖金   #ECA014
            new Color32(20, 166, 115, 255)   // 翠绿   #14A673
        };

        private static readonly int[] DirX = new int[] { 1, 0, -1, 0 };
        private static readonly int[] DirY = new int[] { 0, 1, 0, -1 };

        private static readonly Color32 PencilGray = new Color32(38, 42, 48, 255);
        private static readonly Color32 CoinFillGold = new Color32(250, 217, 112, 72);
        private static readonly Color32 CoinStrokeGold = new Color32(212, 136, 16, 255);
        private static readonly Color32 BurstGold = new Color32(232, 166, 34, 255);

        [SerializeField] private float _gridStep = 32f;
        [SerializeField] private float _gridLineWidth = 1.25f;
        [SerializeField] private float _gridMaxAlpha = 0.135f;

        private readonly GridCell[] _cells = new GridCell[MaxCols * MaxRows];
        private readonly RunnerState[] _runners = new RunnerState[FactionCount];
        private readonly MiniCoinState[] _coins = new MiniCoinState[MaxCoins];
        private readonly StarburstState[] _bursts = new StarburstState[MaxBursts];
        private readonly WaveState[] _waves = new WaveState[MaxWaves];
        private readonly int[] _candidateDirs = new int[4];
        private readonly Vector2[] _ringOuterScratch = new Vector2[WaveRingSegments];
        private readonly Vector2[] _ringInnerScratch = new Vector2[WaveRingSegments];
        private readonly float[] _cellMaskCache = new float[MaxCols * MaxRows];
        private readonly float[] _vLineMaskCache = new float[(MaxCols + 1) * (GridLineSubdivisions + 1)];
        private readonly float[] _hLineMaskCache = new float[(MaxRows + 1) * (GridLineSubdivisions + 1)];
        private float _cachedGridStep = -1f;

        private bool _initialized;
        private bool _paused;
        private float _elapsedTime;
        private float _silenceTimer;
        private float _coinSpawnTimer;
        private float _rewindFlashTimer;
        private Vector2 _cheerTargetLocal;
        private uint _rngState = 0x5EED2026u;

        private int _activeCols;
        private int _activeRows;
        private float _originX;
        private float _originY;
        private float _cachedWidth;
        private float _cachedHeight;
        private const float MinRedrawIntervalSeconds = 1f / 60f;
        private Vector2 _parallaxOffset;
        private bool _parallaxDirty;
        private float _redrawAccumulator;

        public void SetParallaxOffset(Vector2 offset)
        {
            if ((_parallaxOffset - offset).sqrMagnitude < 0.0025f) return;
            _parallaxOffset = offset;
            _parallaxDirty = true;
        }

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
            EnsureInitialized();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            EnsureInitialized();
            SetVerticesDirty();
        }

        public void SetPaused(bool paused)
        {
            _paused = paused;
        }

        public void SilenceRunners(float seconds)
        {
            EnsureInitialized();
            float clamped = Mathf.Max(0f, seconds);
            if (clamped > _silenceTimer)
            {
                _silenceTimer = clamped;
            }

            for (int i = 0; i < FactionCount; i++)
            {
                _runners[i].CheerTimer = 0f;
                _runners[i].WakeDelay = i * 0.08f;
            }
        }

        public void TriggerWave(bool cobaltBlue, Vector2 normalizedOrigin)
        {
            EnsureInitialized();
            SyncGridMetrics(rectTransform.rect);

            Rect r = rectTransform.rect;
            Vector2 localOrigin = NormalizedToLocal(r, normalizedOrigin);
            float diag = Mathf.Sqrt(r.width * r.width + r.height * r.height);

            int slot = 0;
            float maxR = -1f;
            for (int i = 0; i < MaxWaves; i++)
            {
                if (!_waves[i].Active)
                {
                    slot = i;
                    break;
                }
                if (_waves[i].Radius > maxR)
                {
                    maxR = _waves[i].Radius;
                    slot = i;
                }
            }

            _waves[slot] = new WaveState
            {
                Active = true,
                LocalOrigin = localOrigin,
                Radius = 20f,
                MaxRadius = Mathf.Max(diag * 0.58f, 680f),
                Speed = 620f,
                CobaltBlue = cobaltBlue
            };

            SetVerticesDirty();
        }

        public void TriggerRewindFlash()
        {
            EnsureInitialized();
            _rewindFlashTimer = 0.62f;

            for (int i = 0; i < FactionCount; i++)
            {
                _runners[i].DirIndex = (_runners[i].DirIndex + 2) & 3;
            }

            SetVerticesDirty();
        }

        public void TriggerCheerAt(Vector2 normalizedOrigin)
        {
            EnsureInitialized();
            _silenceTimer = 0f;
            _cheerTargetLocal = NormalizedToLocal(rectTransform.rect, normalizedOrigin);

            for (int i = 0; i < FactionCount; i++)
            {
                _runners[i].WakeDelay = 0f;
                _runners[i].CheerTimer = 0.98f;
                _runners[i].StepTimer = 0f;
            }

            SetVerticesDirty();
        }

        private void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            SyncGridMetrics(rectTransform.rect);
            _coinSpawnTimer = 0.7f;

            int cx = _activeCols / 2;
            int cy = _activeRows / 2;
            int[] startDx = new int[] { -6, 6, -5, 5 };
            int[] startDy = new int[] { 4, 4, -4, -4 };

            for (int i = 0; i < FactionCount; i++)
            {
                int gx = Mathf.Clamp(cx + startDx[i], 1, Mathf.Max(1, _activeCols - 2));
                int gy = Mathf.Clamp(cy + startDy[i], 1, Mathf.Max(1, _activeRows - 2));
                _runners[i] = new RunnerState
                {
                    GridX = gx,
                    GridY = gy,
                    DirIndex = i & 3,
                    StepTimer = i * 0.05f,
                    BaseInterval = 0.19f + i * 0.02f,
                    WakeDelay = 0f,
                    CheerTimer = 0f
                };
                StampCell(gx, gy, i, 2.2f, 0.26f);
            }

            TrySpawnMiniCoin();
            TrySpawnMiniCoin();
        }

        private void SyncGridMetrics(Rect rect)
        {
            float w = Mathf.Max(rect.width, 64f);
            float h = Mathf.Max(rect.height, 64f);
            float step = Mathf.Max(_gridStep, 12f);
            if (Mathf.Abs(w - _cachedWidth) < 0.5f && Mathf.Abs(h - _cachedHeight) < 0.5f && Mathf.Abs(step - _cachedGridStep) < 0.01f && _activeCols > 0)
            {
                return;
            }

            _cachedWidth = w;
            _cachedHeight = h;
            _cachedGridStep = step;

            _activeCols = Mathf.Clamp(Mathf.CeilToInt(w / step), 8, MaxCols);
            _activeRows = Mathf.Clamp(Mathf.CeilToInt(h / step), 6, MaxRows);

            Vector2 center = rect.center;
            _originX = center.x - _activeCols * step * 0.5f;
            _originY = center.y - _activeRows * step * 0.5f;

            // 预计算格子与网格线椭圆羽化遮罩，消除每帧数百次 Sqrt
            for (int gy = 0; gy < _activeRows; gy++)
            {
                float cy = _originY + (gy + 0.5f) * step;
                int rowOffset = gy * _activeCols;
                for (int gx = 0; gx < _activeCols; gx++)
                {
                    float cx = _originX + (gx + 0.5f) * step;
                    _cellMaskCache[rowOffset + gx] = EvaluateCellMask(rect, cx, cy);
                }
            }

            float xStart = _originX;
            float xEnd = _originX + _activeCols * step;
            float yStart = _originY;
            float yEnd = _originY + _activeRows * step;
            int stride = GridLineSubdivisions + 1;
            for (int c = 0; c <= _activeCols; c++)
            {
                float x = xStart + c * step;
                int row = c * stride;
                for (int s = 0; s <= GridLineSubdivisions; s++)
                {
                    float y = Mathf.Lerp(yStart, yEnd, s / (float)GridLineSubdivisions);
                    _vLineMaskCache[row + s] = EvaluateCellMask(rect, x, y);
                }
            }
            for (int r = 0; r <= _activeRows; r++)
            {
                float y = yStart + r * step;
                int row = r * stride;
                for (int s = 0; s <= GridLineSubdivisions; s++)
                {
                    float x = Mathf.Lerp(xStart, xEnd, s / (float)GridLineSubdivisions);
                    _hLineMaskCache[row + s] = EvaluateCellMask(rect, x, y);
                }
            }

            for (int i = 0; i < FactionCount; i++)
            {
                _runners[i].GridX = Mathf.Clamp(_runners[i].GridX, 1, _activeCols - 2);
                _runners[i].GridY = Mathf.Clamp(_runners[i].GridY, 1, _activeRows - 2);
            }
        }

        private void Update()
        {
            if (_paused)
            {
                return;
            }

            EnsureInitialized();
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
            if (dt <= 0f)
            {
                return;
            }

            _elapsedTime += dt;
            Rect rect = rectTransform.rect;
            SyncGridMetrics(rect);

            bool dirty = false;

            if (_rewindFlashTimer > 0f)
            {
                _rewindFlashTimer = Mathf.Max(0f, _rewindFlashTimer - dt);
                dirty = true;
            }

            // 1. 衰减已染色格子的渐隐寿命
            int totalCells = _activeCols * _activeRows;
            for (int i = 0; i < totalCells; i++)
            {
                if (_cells[i].Life > 0f)
                {
                    _cells[i].Life = Mathf.Max(0f, _cells[i].Life - dt);
                    dirty = true;
                }
            }

            // 2. 更新 4 向星芒拾取特效
            for (int i = 0; i < MaxBursts; i++)
            {
                if (!_bursts[i].Active)
                {
                    continue;
                }

                _bursts[i].Age += dt;
                if (_bursts[i].Age >= _bursts[i].MaxAge)
                {
                    _bursts[i].Active = false;
                }
                dirty = true;
            }

            // 3. 更新径向扫格波纹（单机四色浪 / 联机钴蓝雷达扫描）
            bool anyWaveActive = false;
            float step = Mathf.Max(_gridStep, 12f);
            for (int w = 0; w < MaxWaves; w++)
            {
                if (!_waves[w].Active)
                {
                    continue;
                }

                anyWaveActive = true;
                float prevR = _waves[w].Radius;
                float nextR = prevR + _waves[w].Speed * dt;
                _waves[w].Radius = nextR;

                Vector2 origin = _waves[w].LocalOrigin;
                bool cobalt = _waves[w].CobaltBlue;
                float prevRSq = prevR * prevR;
                float nextRSq = nextR * nextR;

                for (int gy = 0; gy < _activeRows; gy++)
                {
                    float cy = _originY + (gy + 0.5f) * step;
                    float dy = cy - origin.y;
                    float dySq = dy * dy;
                    int rowOffset = gy * _activeCols;
                    for (int gx = 0; gx < _activeCols; gx++)
                    {
                        float cx = _originX + (gx + 0.5f) * step;
                        float dx = cx - origin.x;
                        float distSq = dx * dx + dySq;
                        if (distSq >= prevRSq && distSq < nextRSq)
                        {
                            float mask = _cellMaskCache[rowOffset + gx];
                            if (mask > 0.08f)
                            {
                                int fi = cobalt ? 1 : ((gx + gy) & 3);
                                StampCell(gx, gy, fi, 0.72f, 0.28f);
                            }
                        }
                    }
                }

                if (nextR >= _waves[w].MaxRadius)
                {
                    _waves[w].Active = false;
                }
                dirty = true;
            }

            // 4. 更新金币呼吸计时
            for (int i = 0; i < MaxCoins; i++)
            {
                if (_coins[i].Active)
                {
                    _coins[i].Age += dt;
                    dirty = true;
                }
            }

            // 5. 静默期检查（静默或波纹扫过时暂停单位与金币刷新）
            if (_silenceTimer > 0f)
            {
                _silenceTimer = Mathf.Max(0f, _silenceTimer - dt);
            }

            bool silenced = _silenceTimer > 0f || anyWaveActive;
            if (!silenced)
            {
                _coinSpawnTimer -= dt;
                if (_coinSpawnTimer <= 0f)
                {
                    _coinSpawnTimer = NextRange(1.5f, 2.5f);
                    TrySpawnMiniCoin();
                    dirty = true;
                }

                int cheerGx = Mathf.Clamp(Mathf.RoundToInt((_cheerTargetLocal.x - _originX) / step - 0.5f), 0, _activeCols - 1);
                int cheerGy = Mathf.Clamp(Mathf.RoundToInt((_cheerTargetLocal.y - _originY) / step - 0.5f), 0, _activeRows - 1);

                for (int i = 0; i < FactionCount; i++)
                {
                    if (_runners[i].WakeDelay > 0f)
                    {
                        _runners[i].WakeDelay = Mathf.Max(0f, _runners[i].WakeDelay - dt);
                        continue;
                    }

                    if (_runners[i].CheerTimer > 0f)
                    {
                        _runners[i].CheerTimer = Mathf.Max(0f, _runners[i].CheerTimer - dt);
                    }

                    float stepDur = _runners[i].CheerTimer > 0f
                        ? _runners[i].BaseInterval * 0.52f
                        : _runners[i].BaseInterval;

                    _runners[i].StepTimer += dt;
                    if (_runners[i].StepTimer >= stepDur)
                    {
                        _runners[i].StepTimer -= stepDur;
                        StepRunner(i, rect, step, cheerGx, cheerGy);
                        dirty = true;
                    }
                }
            }

            if (_parallaxDirty)
            {
                _parallaxDirty = false;
                dirty = true;
            }

            if (dirty)
            {
                _redrawAccumulator += dt;
                if (_redrawAccumulator >= MinRedrawIntervalSeconds)
                {
                    _redrawAccumulator = 0f;
                    SetVerticesDirty();
                }
            }
        }

        private void StepRunner(int index, Rect rect, float step, int cheerGx, int cheerGy)
        {
            RunnerState rn = _runners[index];
            bool hasTarget = false;
            int targetX = 0;
            int targetY = 0;

            if (rn.CheerTimer > 0f)
            {
                hasTarget = true;
                targetX = cheerGx;
                targetY = cheerGy;
            }
            else
            {
                int bestDist = int.MaxValue;
                for (int c = 0; c < MaxCoins; c++)
                {
                    if (!_coins[c].Active)
                    {
                        continue;
                    }

                    int d = Mathf.Abs(_coins[c].GridX - rn.GridX) + Mathf.Abs(_coins[c].GridY - rn.GridY);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        targetX = _coins[c].GridX;
                        targetY = _coins[c].GridY;
                        hasTarget = true;
                    }
                }

                if (hasTarget && bestDist > 12 && NextInt(100) < 40)
                {
                    hasTarget = false;
                }
            }

            // 正交候选方向（优先直行/左转/右转，仅绝路掉头）
            _candidateDirs[0] = rn.DirIndex;
            _candidateDirs[1] = (rn.DirIndex + 1) & 3;
            _candidateDirs[2] = (rn.DirIndex + 3) & 3;
            _candidateDirs[3] = (rn.DirIndex + 2) & 3;

            int chosen = -1;
            if (hasTarget)
            {
                float bestScore = 99999f;
                for (int k = 0; k < 3; k++)
                {
                    int d = _candidateDirs[k];
                    int nx = rn.GridX + DirX[d];
                    int ny = rn.GridY + DirY[d];
                    if (nx < 1 || ny < 1 || nx >= _activeCols - 1 || ny >= _activeRows - 1)
                    {
                        continue;
                    }

                    float cx = _originX + (nx + 0.5f) * step;
                    float cy = _originY + (ny + 0.5f) * step;
                    if (EvaluateCellMask(rect, cx, cy) < 0.14f)
                    {
                        continue;
                    }

                    float score = Mathf.Abs(targetX - nx) + Mathf.Abs(targetY - ny) + NextRange(0f, 0.35f);
                    if (score < bestScore)
                    {
                        bestScore = score;
                        chosen = d;
                    }
                }
            }

            if (chosen < 0)
            {
                // 轻快 90° 巡游
                int startOffset = NextInt(100) < 55 ? 0 : (1 + NextInt(2));
                for (int stepTry = 0; stepTry < 4; stepTry++)
                {
                    int d = _candidateDirs[(startOffset + stepTry) & 3];
                    int nx = rn.GridX + DirX[d];
                    int ny = rn.GridY + DirY[d];
                    if (nx < 1 || ny < 1 || nx >= _activeCols - 1 || ny >= _activeRows - 1)
                    {
                        continue;
                    }

                    float cx = _originX + (nx + 0.5f) * step;
                    float cy = _originY + (ny + 0.5f) * step;
                    if (EvaluateCellMask(rect, cx, cy) >= 0.16f)
                    {
                        chosen = d;
                        break;
                    }
                }
            }

            if (chosen >= 0)
            {
                rn.DirIndex = chosen;
                rn.GridX += DirX[chosen];
                rn.GridY += DirY[chosen];
                _runners[index] = rn;

                StampCell(rn.GridX, rn.GridY, index, NextRange(2.0f, 2.6f), 0.26f);

                // 检查是否抢到迷你金币
                for (int c = 0; c < MaxCoins; c++)
                {
                    if (_coins[c].Active && _coins[c].GridX == rn.GridX && _coins[c].GridY == rn.GridY)
                    {
                        _coins[c].Active = false;
                        SpawnStarburst(rn.GridX, rn.GridY, index);
                        break;
                    }
                }
            }
        }

        private void StampCell(int gx, int gy, int factionIndex, float duration, float peakAlpha)
        {
            if (gx < 0 || gy < 0 || gx >= _activeCols || gy >= _activeRows)
            {
                return;
            }

            int idx = gy * _activeCols + gx;
            _cells[idx].FactionIndex = factionIndex & 3;
            _cells[idx].MaxLife = duration;
            _cells[idx].Life = duration;
            _cells[idx].PeakAlpha = peakAlpha;
        }

        private void TrySpawnMiniCoin()
        {
            int slot = -1;
            for (int i = 0; i < MaxCoins; i++)
            {
                if (!_coins[i].Active)
                {
                    slot = i;
                    break;
                }
            }

            if (slot < 0)
            {
                return;
            }

            Rect rect = rectTransform.rect;
            float step = Mathf.Max(_gridStep, 12f);
            Vector2 center = rect.center;

            for (int attempt = 0; attempt < 24; attempt++)
            {
                int gx = 1 + NextInt(Mathf.Max(1, _activeCols - 2));
                int gy = 1 + NextInt(Mathf.Max(1, _activeRows - 2));

                float cx = _originX + (gx + 0.5f) * step;
                float cy = _originY + (gy + 0.5f) * step;

                if (EvaluateCellMask(rect, cx, cy) < 0.45f)
                {
                    continue;
                }

                // 避开中心大金币装置区域
                float dx = cx - center.x;
                float dy = cy - center.y;
                if (dx * dx + dy * dy < 76f * 76f)
                {
                    continue;
                }

                bool overlap = false;
                for (int c = 0; c < MaxCoins; c++)
                {
                    if (_coins[c].Active && _coins[c].GridX == gx && _coins[c].GridY == gy)
                    {
                        overlap = true;
                        break;
                    }
                }

                if (!overlap)
                {
                    _coins[slot] = new MiniCoinState
                    {
                        Active = true,
                        GridX = gx,
                        GridY = gy,
                        Age = 0f
                    };
                    return;
                }
            }
        }

        private void SpawnStarburst(int gx, int gy, int factionIndex)
        {
            int slot = 0;
            float oldest = -1f;
            for (int i = 0; i < MaxBursts; i++)
            {
                if (!_bursts[i].Active)
                {
                    slot = i;
                    break;
                }
                if (_bursts[i].Age > oldest)
                {
                    oldest = _bursts[i].Age;
                    slot = i;
                }
            }

            _bursts[slot] = new StarburstState
            {
                Active = true,
                GridX = gx,
                GridY = gy,
                FactionIndex = factionIndex & 3,
                Age = 0f,
                MaxAge = 0.52f
            };
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            EnsureInitialized();

            Rect rect = rectTransform.rect;
            if (rect.width <= 1f || rect.height <= 1f || color.a <= 0.001f)
            {
                return;
            }

            SyncGridMetrics(rect);
            float step = Mathf.Max(_gridStep, 12f);
            float masterAlpha = color.a;
            float savedOriginX = _originX;
            float savedOriginY = _originY;
            _originX += _parallaxOffset.x;
            _originY += _parallaxOffset.y;

            DrawEllipticalFeatheredGrid(vh, rect, step, masterAlpha);
            DrawStampedTrailCells(vh, rect, step, masterAlpha);
            DrawMiniCoins(vh, rect, step, masterAlpha);
            DrawStarbursts(vh, rect, step, masterAlpha);
            DrawWaveRings(vh, masterAlpha);

            _originX = savedOriginX;
            _originY = savedOriginY;
        }

        private void DrawEllipticalFeatheredGrid(VertexHelper vh, Rect rect, float step, float masterAlpha)
        {
            float halfW = _gridLineWidth * 0.5f;
            float baseAlpha = _gridMaxAlpha * masterAlpha * 255f;
            float xStart = _originX;
            float xEnd = _originX + _activeCols * step;
            float yStart = _originY;
            float yEnd = _originY + _activeRows * step;
            int stride = GridLineSubdivisions + 1;

            // 垂直线（直接查缓存羽化系数，零每帧 Sqrt）
            for (int c = 0; c <= _activeCols; c++)
            {
                float x = xStart + c * step;
                int baseIdx = vh.currentVertCount;
                int row = c * stride;
                for (int s = 0; s <= GridLineSubdivisions; s++)
                {
                    float y = Mathf.Lerp(yStart, yEnd, s / (float)GridLineSubdivisions);
                    byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(baseAlpha * _vLineMaskCache[row + s]), 0, 255);
                    Color32 col = new Color32(PencilGray.r, PencilGray.g, PencilGray.b, a);
                    vh.AddVert(new Vector3(x - halfW, y, 0f), col, Vector4.zero);
                    vh.AddVert(new Vector3(x + halfW, y, 0f), col, Vector4.zero);
                }

                for (int s = 0; s < GridLineSubdivisions; s++)
                {
                    int v0 = baseIdx + s * 2;
                    vh.AddTriangle(v0, v0 + 2, v0 + 3);
                    vh.AddTriangle(v0, v0 + 3, v0 + 1);
                }
            }

            // 水平线
            for (int r = 0; r <= _activeRows; r++)
            {
                float y = yStart + r * step;
                int baseIdx = vh.currentVertCount;
                int row = r * stride;
                for (int s = 0; s <= GridLineSubdivisions; s++)
                {
                    float x = Mathf.Lerp(xStart, xEnd, s / (float)GridLineSubdivisions);
                    byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(baseAlpha * _hLineMaskCache[row + s]), 0, 255);
                    Color32 col = new Color32(PencilGray.r, PencilGray.g, PencilGray.b, a);
                    vh.AddVert(new Vector3(x, y - halfW, 0f), col, Vector4.zero);
                    vh.AddVert(new Vector3(x, y + halfW, 0f), col, Vector4.zero);
                }

                for (int s = 0; s < GridLineSubdivisions; s++)
                {
                    int v0 = baseIdx + s * 2;
                    vh.AddTriangle(v0, v0 + 1, v0 + 3);
                    vh.AddTriangle(v0, v0 + 3, v0 + 2);
                }
            }
        }

        private void DrawStampedTrailCells(VertexHelper vh, Rect rect, float step, float masterAlpha)
        {
            float flashStrength = _rewindFlashTimer > 0f ? Mathf.Clamp01(_rewindFlashTimer / 0.62f) : 0f;

            for (int gy = 0; gy < _activeRows; gy++)
            {
                float y0 = _originY + gy * step;
                int rowOffset = gy * _activeCols;

                for (int gx = 0; gx < _activeCols; gx++)
                {
                    GridCell cell = _cells[rowOffset + gx];
                    if (cell.Life <= 0f)
                    {
                        continue;
                    }

                    float mask = _cellMaskCache[rowOffset + gx];
                    if (mask <= 0.02f)
                    {
                        continue;
                    }

                    float x0 = _originX + gx * step;
                    float norm = Mathf.Clamp01(cell.Life / Mathf.Max(cell.MaxLife, 0.01f));
                    float flash = flashStrength > 0f
                        ? 0.14f * Mathf.Abs(Mathf.Sin(_elapsedTime * 28f + (gx + gy) * 0.9f)) * flashStrength
                        : 0f;

                    float normFill = norm * Mathf.Lerp(norm, Mathf.Sqrt(norm), 0.36f);
                    float normStroke = norm * Mathf.Lerp(1f, norm, 0.15f);
                    float fillAlpha = Mathf.Min(0.32f, (cell.PeakAlpha * normFill + flash) * mask * masterAlpha);
                    float strokeAlpha = Mathf.Min(0.56f, (0.48f * normStroke + flash) * mask * masterAlpha);

                    Color32 fc = FactionColors[cell.FactionIndex & 3];
                    byte aFill = (byte)Mathf.Clamp(Mathf.RoundToInt(fillAlpha * 255f), 0, 255);
                    byte aStroke = (byte)Mathf.Clamp(Mathf.RoundToInt(strokeAlpha * 255f), 0, 255);

                    // 半透明方格填充（不画圆点）
                    if (aFill > 0)
                    {
                        AddSolidRect(vh, x0 + 2f, y0 + 2f, x0 + step - 2f, y0 + step - 2f, new Color32(fc.r, fc.g, fc.b, aFill));
                    }

                    // 1px 锐利方格细描边
                    if (aStroke > 0)
                    {
                        AddRectOutline(vh, x0 + 1.5f, y0 + 1.5f, x0 + step - 1.5f, y0 + step - 1.5f, 1.0f, new Color32(fc.r, fc.g, fc.b, aStroke));
                    }
                }
            }
        }

        private void DrawMiniCoins(VertexHelper vh, Rect rect, float step, float masterAlpha)
        {
            for (int i = 0; i < MaxCoins; i++)
            {
                if (!_coins[i].Active)
                {
                    continue;
                }

                float cx = _originX + (_coins[i].GridX + 0.5f) * step;
                float cy = _originY + (_coins[i].GridY + 0.5f) * step;
                float mask = EvaluateCellMask(rect, cx, cy);
                if (mask <= 0.10f)
                {
                    continue;
                }

                float age = Mathf.Max(0.01f, _coins[i].Age);
                float popScale = age < 0.28f
                    ? Mathf.Sin((age / 0.28f) * Mathf.PI * 0.68f) * 1.12f
                    : (1f + Mathf.Sin(_elapsedTime * 4f + _coins[i].GridX) * 0.06f);
                float r = Mathf.Max(1.0f, 6.4f * Mathf.Min(1.12f, popScale));

                float alphaFactor = 0.92f * mask * masterAlpha;
                byte aFill = (byte)Mathf.Clamp(Mathf.RoundToInt(CoinFillGold.a * alphaFactor), 0, 255);
                byte aStroke = (byte)Mathf.Clamp(Mathf.RoundToInt(255f * alphaFactor), 0, 255);

                Vector2 center = new Vector2(cx, cy);
                AddFilledCircle(vh, center, r, CoinRingSegments, new Color32(CoinFillGold.r, CoinFillGold.g, CoinFillGold.b, aFill));
                AddRing(vh, center, r, 1.3f, CoinRingSegments, new Color32(CoinStrokeGold.r, CoinStrokeGold.g, CoinStrokeGold.b, aStroke));
                // 居中极简竖线
                AddSolidRect(vh, cx - 0.65f, cy - r * 0.48f, cx + 0.65f, cy + r * 0.48f, new Color32(CoinStrokeGold.r, CoinStrokeGold.g, CoinStrokeGold.b, aStroke));
            }
        }

        private void DrawStarbursts(VertexHelper vh, Rect rect, float step, float masterAlpha)
        {
            for (int i = 0; i < MaxBursts; i++)
            {
                if (!_bursts[i].Active)
                {
                    continue;
                }

                float cx = _originX + (_bursts[i].GridX + 0.5f) * step;
                float cy = _originY + (_bursts[i].GridY + 0.5f) * step;
                float mask = EvaluateCellMask(rect, cx, cy);
                if (mask <= 0.05f)
                {
                    continue;
                }

                float u = Mathf.Clamp01(_bursts[i].Age / Mathf.Max(_bursts[i].MaxAge, 0.01f));
                float dist = 5f + u * 16f;
                byte a = (byte)Mathf.Clamp(Mathf.RoundToInt((1f - u) * 0.92f * mask * masterAlpha * 255f), 0, 255);
                if (a == 0)
                {
                    continue;
                }

                Color32 col = new Color32(BurstGold.r, BurstGold.g, BurstGold.b, a);
                Vector2 center = new Vector2(cx, cy);

                for (int d = 0; d < 4; d++)
                {
                    float ang = d * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                    Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    AddLineSegment(vh, center + dir * (dist * 0.48f), center + dir * dist, 1.3f, col);
                }
            }
        }

        private void DrawWaveRings(VertexHelper vh, float masterAlpha)
        {
            for (int i = 0; i < MaxWaves; i++)
            {
                if (!_waves[i].Active)
                {
                    continue;
                }

                float p = Mathf.Clamp01(_waves[i].Radius / Mathf.Max(_waves[i].MaxRadius, 1f));
                float fade = (1f - p) * Mathf.Clamp01(p * 12f);
                byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(0.28f * fade * masterAlpha * 255f), 0, 255);
                if (a == 0)
                {
                    continue;
                }

                Color32 baseCol = _waves[i].CobaltBlue ? FactionColors[1] : BurstGold;
                AddRing(vh, _waves[i].LocalOrigin + _parallaxOffset, _waves[i].Radius, 1.6f, WaveRingSegments, new Color32(baseCol.r, baseCol.g, baseCol.b, a));
            }
        }

        private static float EvaluateCellMask(Rect rect, float x, float y)
        {
            Vector2 c = rect.center;
            float rx = Mathf.Max(rect.width * 0.48f, 1f);
            float ry = Mathf.Max(rect.height * 0.48f, 1f);
            float nx = (x - c.x) / rx;
            float ny = (y - c.y) / ry;
            float ellDist = Mathf.Sqrt(nx * nx + ny * ny);
            return 1f - SmoothRange(0.46f, 1.02f, ellDist);
        }

        private static float SmoothRange(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / Mathf.Max(edge1 - edge0, 1e-5f));
            return t * t * (3f - 2f * t);
        }

        private void AddRing(VertexHelper vh, Vector2 center, float radius, float thickness, int segments, Color32 col)
        {
            if (col.a == 0 || radius <= thickness * 0.5f || segments < 3)
            {
                return;
            }

            int seg = Mathf.Min(segments, WaveRingSegments);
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

        private static void AddSolidRect(VertexHelper vh, float xMin, float yMin, float xMax, float yMax, Color32 col)
        {
            int idx = vh.currentVertCount;
            vh.AddVert(new Vector3(xMin, yMin, 0f), col, Vector4.zero);
            vh.AddVert(new Vector3(xMin, yMax, 0f), col, Vector4.zero);
            vh.AddVert(new Vector3(xMax, yMax, 0f), col, Vector4.zero);
            vh.AddVert(new Vector3(xMax, yMin, 0f), col, Vector4.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }

        private static void AddRectOutline(VertexHelper vh, float xMin, float yMin, float xMax, float yMax, float width, Color32 col)
        {
            AddSolidRect(vh, xMin, yMax - width, xMax, yMax, col);
            AddSolidRect(vh, xMin, yMin, xMax, yMin + width, col);
            AddSolidRect(vh, xMin, yMin + width, xMin + width, yMax - width, col);
            AddSolidRect(vh, xMax - width, yMin + width, xMax, yMax - width, col);
        }

        private static void AddLineSegment(VertexHelper vh, Vector2 p0, Vector2 p1, float width, Color32 col)
        {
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

        private static Vector2 NormalizedToLocal(Rect rect, Vector2 normalized)
        {
            float x = Mathf.Lerp(rect.xMin, rect.xMax, Mathf.Clamp01(normalized.x));
            float y = Mathf.Lerp(rect.yMin, rect.yMax, Mathf.Clamp01(normalized.y));
            return new Vector2(x, y);
        }

        private int NextInt(int maxExclusive)
        {
            _rngState ^= _rngState << 13;
            _rngState ^= _rngState >> 17;
            _rngState ^= _rngState << 5;
            return (int)(_rngState % (uint)Mathf.Max(maxExclusive, 1));
        }

        private float NextRange(float min, float max)
        {
            _rngState ^= _rngState << 13;
            _rngState ^= _rngState >> 17;
            _rngState ^= _rngState << 5;
            float u = (_rngState & 0x00FFFFFFu) / 16777216f;
            return Mathf.Lerp(min, max, u);
        }
    }
}