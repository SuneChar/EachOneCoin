using System.Collections.Generic;
using UnityEngine;

namespace EachOneCoin.Gameplay
{
    public sealed class ArenaGridView : MonoBehaviour
    {
        [SerializeField] private Transform tileRoot;
        [SerializeField] private Transform overlayRoot;
        [SerializeField] private ArenaGridVisualConfig visualConfig;
        [SerializeField, Range(0.2f, 1f)] private float disconnectedBrightness = 0.65f;
        [SerializeField, Range(0.1f, 1f)] private float tileBrightness = 0.55f;
        [SerializeField, Range(0f, 1f)] private float paintOpacity = 0.55f;
        public const int Size = 21;
        private static readonly int SpawnStampVisible = Shader.PropertyToID("_SpawnStampVisible");
        private readonly HashSet<GridPosition> spawnCells = new HashSet<GridPosition>();
        private Renderer[,] tiles = new Renderer[Size, Size];
        private int[,] displayedState = new int[Size, Size];
        private Mesh overlayMesh;
        private Material fallbackOverlayMaterial;
        private bool[][,] connected = { new bool[Size, Size], new bool[Size, Size], new bool[Size, Size], new bool[Size, Size] };
        private ArenaMapDefinition map;
        private bool drawsSpawnStamp;
        public int Width { get; private set; } = Size;
        public int Height { get; private set; } = Size;

        public void ConfigureSize(int width, int height)
        {
            if (width <= 0 || height <= 0) throw new System.ArgumentOutOfRangeException(nameof(width));
            map = null;
            spawnCells.Clear();
            Width = width; Height = height;
            tiles = new Renderer[width, height];
            displayedState = new int[width, height];
            connected = new[] { new bool[width, height], new bool[width, height], new bool[width, height], new bool[width, height] };
        }
        private readonly Color[] colors = { new Color(0.94f, 0.27f, 0.28f), new Color(0.25f, 0.51f, 0.95f), new Color(0.26f, 0.79f, 0.43f), new Color(0.94f, 0.7f, 0.19f) };
        private MaterialPropertyBlock block;

        public void ConfigureMap(ArenaMapDefinition definition)
        {
            if (definition == null) throw new System.ArgumentNullException(nameof(definition));
            ConfigureSize(definition.Width, definition.Height);
            map = definition;
            if (definition.Spawns != null)
                foreach (var spawn in definition.Spawns)
                    spawnCells.Add(new GridPosition(spawn.x, spawn.y));
        }

        public float SurfaceHeightAt(Vector3 world) => map != null ? ArenaMapTopology.SurfaceHeight(map, world) : 0f;

        public void Initialize() => Initialize(null);

        internal void Initialize(Material paperOverlayMaterial)
        {
            block = new MaterialPropertyBlock();
            drawsSpawnStamp = paperOverlayMaterial != null && paperOverlayMaterial.HasProperty(SpawnStampVisible);
            var overlayMaterial = paperOverlayMaterial != null ? paperOverlayMaterial : CreateFallbackOverlayMaterial();
            overlayMesh = new Mesh { name = "Arena Color Overlay" };
            overlayMesh.vertices = new[] { new Vector3(-0.48f, 0, -0.48f), new Vector3(-0.48f, 0, 0.48f), new Vector3(0.48f, 0, 0.48f), new Vector3(0.48f, 0, -0.48f) };
            overlayMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            overlayMesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            overlayMesh.RecalculateNormals();
            var boardSurfaces = new Dictionary<GridPosition, ArenaBoardPiecePlacement>();
            if (map != null)
                foreach (var entry in map.BoardPieces)
                    if (entry.piece.ReplacesFloor)
                        foreach (var point in entry.Footprint.allPositionsWithin)
                            boardSurfaces.Add(new GridPosition(point.x, point.y), entry);
            foreach (Transform tile in tileRoot)
            {
                var cell = WorldToCell(tile.position);
                var original = tile.GetComponentInChildren<Renderer>();
                if (original == null) continue;
                var overlay = new GameObject("Color Overlay " + cell.X + "," + cell.Y, typeof(MeshFilter), typeof(MeshRenderer));
                overlay.transform.SetParent(overlayRoot, false);
                bool ramp = map != null && map.Cells[cell.X * map.Height + cell.Y].terrain == ArenaTerrain.Ramp;
                bool hasBoardSurface = boardSurfaces.TryGetValue(cell, out var boardSurface);
                float surface = ramp || hasBoardSurface ? SurfaceHeightAt(tile.position) : original.bounds.max.y;
                overlay.transform.position = new Vector3(tile.position.x, surface + (hasBoardSurface ? 0.022f : 0.015f), tile.position.z);
                if (ramp) overlay.transform.rotation = tile.rotation;
                if (hasBoardSurface && boardSurface.piece.Mount == ArenaBoardPieceMount.Bridge)
                {
                    overlay.transform.rotation = boardSurface.Rotation;
                    overlay.transform.localScale = new Vector3(0.94f, 1f, 1f);
                }
                overlay.GetComponent<MeshFilter>().sharedMesh = overlayMesh;
                var renderer = overlay.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = overlayMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.enabled = false;
                tiles[cell.X, cell.Y] = renderer;
                displayedState[cell.X, cell.Y] = -1;
            }
        }

        private Material CreateFallbackOverlayMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            fallbackOverlayMaterial = new Material(shader);
            if (fallbackOverlayMaterial.HasProperty("_Surface")) fallbackOverlayMaterial.SetFloat("_Surface", 1f);
            fallbackOverlayMaterial.SetOverrideTag("RenderType", "Transparent");
            fallbackOverlayMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            fallbackOverlayMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            fallbackOverlayMaterial.SetInt("_ZWrite", 0);
            fallbackOverlayMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            fallbackOverlayMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return fallbackOverlayMaterial;
        }

        private void OnDestroy()
        {
            if (overlayMesh != null) Destroy(overlayMesh);
            if (fallbackOverlayMaterial != null) Destroy(fallbackOverlayMaterial);
        }

        public GridPosition WorldToCellUnclamped(Vector3 world) => new GridPosition(Mathf.FloorToInt(world.x + Width / 2f), Mathf.FloorToInt(world.z + Height / 2f));
        public GridPosition WorldToCell(Vector3 world)
        {
            var cell = WorldToCellUnclamped(world);
            return new GridPosition(Mathf.Clamp(cell.X, 0, Width - 1), Mathf.Clamp(cell.Y, 0, Height - 1));
        }
        public Vector3 CellToWorld(GridPosition cell)
        {
            var result = new Vector3(cell.X - Width / 2f + 0.5f, 0f, cell.Y - Height / 2f + 0.5f);
            result.y = SurfaceHeightAt(result);
            return result;
        }
        public Color PlayerColor(int id)
        {
            if (map != null && map.TryGetPlayerColor(id, out var mapColor)) return mapColor;
            return visualConfig != null ? visualConfig.PlayerColor(id, colors[id]) : colors[id];
        }
        public bool IsConnected(int id, GridPosition cell) => connected[id][cell.X, cell.Y];

        public void Refresh(GridModel grid)
        {
            for (int i = 0; i < colors.Length; i++) grid.CopyConnectedTo(i, connected[i]);
            float brightness = visualConfig != null ? visualConfig.TileBrightness : tileBrightness;
            float disconnected = visualConfig != null ? visualConfig.DisconnectedBrightness : disconnectedBrightness;
            float opacity = visualConfig != null ? visualConfig.PaintOpacity : paintOpacity;
            for (int x = 0; x < Width; x++) for (int y = 0; y < Height; y++)
            {
                var renderer = tiles[x, y];
                if (renderer == null) continue;
                var cell = new GridPosition(x, y);
                int? owner = grid.IsBlocked(cell) ? null : grid.OwnerAt(cell);
                int state = owner.HasValue ? owner.Value * 2 + (connected[owner.Value][x, y] ? 1 : 0) : -1;
                if (state == displayedState[x, y]) continue;
                displayedState[x, y] = state;
                renderer.enabled = owner.HasValue;
                Color color = owner.HasValue ? PlayerColor(owner.Value) * brightness : Color.white;
                if (owner.HasValue && !connected[owner.Value][x, y]) color *= disconnected;
                color.a = Mathf.Clamp01(opacity);
                block.Clear();
                block.SetColor("_BaseColor", color);
                block.SetColor("_Color", color);
                if (drawsSpawnStamp && spawnCells.Contains(cell))
                    block.SetFloat(SpawnStampVisible, 1f);
                renderer.SetPropertyBlock(block);
            }
        }
    }
}
