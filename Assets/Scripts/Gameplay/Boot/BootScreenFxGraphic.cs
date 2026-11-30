using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.Boot
{
    public sealed class BootScreenFxGraphic : MaskableGraphic
    {
        private struct Shard
        {
            public Vector2 Pos;
            public Vector2 Vel;
            public float Size;
            public float Rot;
            public float VRot;
            public Color32 Color;
            public bool IsStar;
        }

        private struct ClickBurst
        {
            public Vector2 Origin;
            public float Radius;
            public float MaxRadius;
            public bool Dashed;
            public Color32 RingColor;
            public float Life;
            public float MaxLife;
            public Shard[] Shards;
        }

        private struct Shockwave
        {
            public Vector2 Origin;
            public float Radius;
            public float MaxRadius;
            public float Speed;
            public float Alpha;
        }

        private static readonly Color32[] FactionPalette =
        {
            new Color32(224, 50, 70, 255),
            new Color32(28, 94, 227, 255),
            new Color32(236, 160, 20, 255),
            new Color32(20, 166, 115, 255)
        };
        private static readonly Color32 GoldOuter = new Color32(232, 166, 34, 255);
        private static readonly Color32 GoldInner = new Color32(250, 217, 112, 255);
        private static readonly Color32[] CodexFoldPalette =
        {
            new Color32(28, 94, 227, 255),
            GoldInner,
            new Color32(68, 133, 255, 255),
            GoldOuter
        };
        private static readonly Color32[] WardrobeFoldPalette = { GoldOuter };

        private readonly List<ClickBurst> _bursts = new List<ClickBurst>(12);
        private readonly List<Shockwave> _shockwaves = new List<Shockwave>(4);
        private Canvas _cachedCanvas;

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
            _cachedCanvas = GetComponentInParent<Canvas>();
        }

        protected override void OnTransformParentChanged()
        {
            base.OnTransformParentChanged();
            _cachedCanvas = GetComponentInParent<Canvas>();
        }

        public void SpawnEmptyPaperClickBurst(Vector2 screenPosition)
        {
            if (!TryScreenToLocal(screenPosition, out Vector2 local)) return;
            int count = Random.Range(4, 7);
            SpawnBurstInternal(local, FactionPalette, count, 52f, true, new Color32(31, 34, 40, 110), false);
        }

        public void SpawnFoldBurst(Vector2 screenPosition, bool isCodex)
        {
            if (!TryScreenToLocal(screenPosition, out Vector2 local)) return;
            if (isCodex)
            {
                SpawnBurstInternal(local, CodexFoldPalette, 6, 42f, false, new Color32(28, 94, 227, 185), false);
            }
            else
            {
                SpawnBurstInternal(local, WardrobeFoldPalette, 5, 42f, false, new Color32(236, 160, 20, 195), true);
            }
        }

        public void SpawnMenuClickRing(Vector2 screenPosition, Color32 ringColor)
        {
            if (!TryScreenToLocal(screenPosition, out Vector2 local)) return;
            SpawnBurstInternal(local, FactionPalette, 0, 44f, false, ringColor, false);
        }

        public void SpawnStartGoldShockwave(Vector2 screenPosition)
        {
            if (!TryScreenToLocal(screenPosition, out Vector2 local)) return;
            Rect r = rectTransform.rect;
            float maxR = Mathf.Sqrt(r.width * r.width + r.height * r.height) * 0.85f + 60f;
            _shockwaves.Add(new Shockwave
            {
                Origin = local,
                Radius = 56f,
                MaxRadius = maxR,
                Speed = maxR * 1.48f,
                Alpha = 0.94f
            });
            SpawnBurstInternal(local, FactionPalette, 10, 66f, false, GoldOuter, true);
            SetVerticesDirty();
        }

        private void SpawnBurstInternal(Vector2 local, Color32[] palette, int count, float maxR, bool dashed, Color32 ringColor, bool stars)
        {
            var shards = count > 0 ? new Shard[count] : System.Array.Empty<Shard>();
            for (int i = 0; i < count; i++)
            {
                float ang = (Mathf.PI * 2f * i) / Mathf.Max(1, count) + Random.Range(-0.3f, 0.3f);
                float spd = Random.Range(68f, 132f);
                shards[i] = new Shard
                {
                    Pos = local,
                    Vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd + 18f),
                    Size = Random.Range(4.2f, 6.8f),
                    Rot = Random.Range(0f, Mathf.PI * 2f),
                    VRot = Random.Range(-8f, 8f),
                    Color = palette[i % palette.Length],
                    IsStar = stars || (i % 2 == 0 && count >= 10)
                };
            }

            _bursts.Add(new ClickBurst
            {
                Origin = local,
                Radius = 5f,
                MaxRadius = maxR,
                Dashed = dashed,
                RingColor = ringColor,
                Life = 0.64f,
                MaxLife = 0.64f,
                Shards = shards
            });
            SetVerticesDirty();
        }

        private bool TryScreenToLocal(Vector2 screenPos, out Vector2 local)
        {
            if (_cachedCanvas == null) _cachedCanvas = GetComponentInParent<Canvas>();
            Camera cam = _cachedCanvas != null && _cachedCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? _cachedCanvas.worldCamera : null;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPos, cam, out local);
        }

        private void Update()
        {
            if (_bursts.Count == 0 && _shockwaves.Count == 0) return;
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
            float dragX = Mathf.Exp(-1.7148f * dt);

            for (int i = _shockwaves.Count - 1; i >= 0; i--)
            {
                var sw = _shockwaves[i];
                sw.Radius += sw.Speed * dt;
                float p = (sw.Radius - 56f) / Mathf.Max(1f, sw.MaxRadius - 56f);
                sw.Alpha = Mathf.Max(0f, 0.94f * (1f - p));
                if (p >= 1f) _shockwaves.RemoveAt(i);
                else _shockwaves[i] = sw;
            }

            for (int i = _bursts.Count - 1; i >= 0; i--)
            {
                var b = _bursts[i];
                b.Life -= dt;
                if (b.Life <= 0f)
                {
                    _bursts.RemoveAt(i);
                    continue;
                }
                for (int s = 0; s < b.Shards.Length; s++)
                {
                    var sh = b.Shards[s];
                    sh.Pos += sh.Vel * dt;
                    sh.Vel.y -= 130f * dt;
                    sh.Vel.x *= dragX;
                    sh.Rot += sh.VRot * dt;
                    b.Shards[s] = sh;
                }
                _bursts[i] = b;
            }

            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_bursts.Count == 0 && _shockwaves.Count == 0) return;

            for (int i = 0; i < _shockwaves.Count; i++)
            {
                var sw = _shockwaves[i];
                AddRing(vh, sw.Origin, sw.Radius, 1.8f, 64, false, WithAlpha(GoldOuter, sw.Alpha));
                if (sw.Radius > 92f)
                {
                    AddRing(vh, sw.Origin, sw.Radius - 28f, 1.0f, 64, false, WithAlpha(GoldInner, sw.Alpha * 0.58f));
                }
            }

            for (int i = 0; i < _bursts.Count; i++)
            {
                var b = _bursts[i];
                float u = 1f - b.Life / b.MaxLife;
                float invU = 1f - u;
                float r = b.Radius + (b.MaxRadius - b.Radius) * (1f - invU * invU);
                AddRing(vh, b.Origin, r, 1.2f, 36, b.Dashed, WithAlpha(b.RingColor, (1f - u) * 0.8f));

                for (int s = 0; s < b.Shards.Length; s++)
                {
                    var sh = b.Shards[s];
                    float a = Mathf.Clamp01((1f - u) * 1.15f);
                    float sz = sh.Size * (0.55f + 0.45f * (1f - u));
                    Color32 col = WithAlpha(sh.Color, a);
                    if (sh.IsStar) AddFourStar(vh, sh.Pos, sz * 1.2f, sh.Rot, col);
                    else AddRotTri(vh, sh.Pos, sz, sh.Rot, col);
                }
            }
        }

        private static Color32 WithAlpha(Color32 c, float a01) => new Color32(c.r, c.g, c.b, (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(a01) * 255f), 0, 255));

        private static void AddRotTri(VertexHelper vh, Vector2 c, float s, float rot, Color32 col)
        {
            float cs = Mathf.Cos(rot), sn = Mathf.Sin(rot);
            Vector2 Xf(float x, float y) => new Vector2(c.x + x * cs - y * sn, c.y + x * sn + y * cs);
            int idx = vh.currentVertCount;
            vh.AddVert(Xf(0f, s), col, Vector2.zero);
            vh.AddVert(Xf(s * 0.9f, -s * 0.8f), col, Vector2.zero);
            vh.AddVert(Xf(-s * 0.9f, -s * 0.8f), col, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
        }

        private static void AddFourStar(VertexHelper vh, Vector2 c, float r, float rot, Color32 col)
        {
            float rIn = r * 0.28f;
            int cIdx = vh.currentVertCount;
            vh.AddVert(c, col, Vector2.zero);
            for (int k = 0; k < 8; k++)
            {
                float a = rot + k * (Mathf.PI * 0.25f);
                float rad = (k % 2 == 0) ? r : rIn;
                vh.AddVert(c + new Vector2(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad), col, Vector2.zero);
            }
            for (int k = 0; k < 8; k++) vh.AddTriangle(cIdx, cIdx + 1 + k, cIdx + 1 + ((k + 1) % 8));
        }

        private static void AddRing(VertexHelper vh, Vector2 center, float radius, float width, int segs, bool dashed, Color32 col)
        {
            if (col.a == 0 || radius <= 0.6f) return;
            float rOut = radius + width * 0.5f;
            float rIn = Mathf.Max(0.1f, radius - width * 0.5f);
            for (int i = 0; i < segs; i++)
            {
                if (dashed && (i & 1) == 1) continue;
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
