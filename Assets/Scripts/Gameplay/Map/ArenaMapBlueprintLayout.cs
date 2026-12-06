using System;
using System.Collections.Generic;
using UnityEngine;

namespace EachOneCoin.Gameplay
{
    public struct BlueprintLayoutResult
    {
        public int Width;
        public int Height;
        public float CellSize;
        public Vector2 BoardSize;
        public List<BlueprintIconPlacement> Placements;
        public List<BlueprintPatrolTrack> PatrolTracks;
        public List<BlueprintLegendItem> LegendItems;
    }

    public struct BlueprintIconPlacement
    {
        public string Key;
        public int LayerOrder;
        public Vector2 LocalPosition;
        public Vector2 Size;
        public float RotationZ;
        public Sprite Icon;
        public Color Tint;
        public bool IsFallback;
    }

    public struct BlueprintPatrolTrack
    {
        public Vector2 StartLocal;
        public Vector2 EndLocal;
        public float AnchorRadius;
    }

    public struct BlueprintLegendItem
    {
        public string Key;
        public string Label;
        public Sprite Icon;
        public Color Tint;
    }

    public static class ArenaMapBlueprintLayout
    {
        private const string GroundKey = "Terrain_Ground";
        private const string SpawnKey = "SpawnPoint";
        private const string MineKey = "GoldMine";
        private const string FallbackKey = "UnknownPlacement";

        private static readonly Color Height1Tint = new Color32(0xE8, 0xE2, 0xD4, 0xFF);
        private static readonly Color Height2Tint = new Color32(0xDD, 0xD3, 0xBC, 0xFF);

        private static readonly Color[] DefaultPlayerColors =
        {
            new Color32(0xE0, 0x32, 0x46, 0xFF),
            new Color32(0x1C, 0x5E, 0xE3, 0xFF),
            new Color32(0x14, 0xA6, 0x73, 0xFF),
            new Color32(0xE5, 0x9A, 0x12, 0xFF)
        };

        private static readonly string[] LegendOrder =
        {
            "SpawnPoint",
            "GoldMine",
            "Terrain_Hole",
            "Terrain_Slow",
            "Terrain_Wall",
            "Terrain_Ramp",
            "Terrain_Step",
            "CollageFloor",
            "FiberTractionMat",
            "HighPlatformCorner",
            "JunctionIsland",
            "FoldedRamp",
            "NarrowBridge",
            "BufferWall",
            "FoldedCover",
            "ForkDivider",
            "StaggeredScreens",
            "CoinTray",
            "TornEdge",
            "FoldedWaymarker",
            "OpeningTrim",
            "StaticObstacle",
            "StaticHazard",
            "MovingObstacle",
            "SpikeTrap",
            "UnknownPlacement"
        };

        public static BlueprintLayoutResult Build(
            ArenaMapDefinition map,
            ArenaMapBlueprintIconCatalog catalog,
            Vector2 maxBoardArea,
            float maxCellSize = 22f)
        {
            var placements = new List<BlueprintIconPlacement>();
            var patrolTracks = new List<BlueprintPatrolTrack>();
            var legendItems = new List<BlueprintLegendItem>();

            if (map == null)
            {
                return new BlueprintLayoutResult
                {
                    Width = 0,
                    Height = 0,
                    CellSize = 0f,
                    BoardSize = Vector2.zero,
                    Placements = placements,
                    PatrolTracks = patrolTracks,
                    LegendItems = legendItems
                };
            }

            int width = Mathf.Max(1, map.Width);
            int height = Mathf.Max(1, map.Height);
            float availW = Mathf.Max(2f, maxBoardArea.x);
            float availH = Mathf.Max(2f, maxBoardArea.y);
            float cap = maxCellSize > 0f ? maxCellSize : 22f;
            float cellSize = Mathf.Max(2f, Mathf.Min(availW / width, Mathf.Min(availH / height, cap)));
            float boardW = width * cellSize;
            float boardH = height * cellSize;
            Vector2 unitSize = new Vector2(cellSize, cellSize);

            var presentLegend = new Dictionary<string, BlueprintLegendItem>(StringComparer.Ordinal);
            var extraLegendKeys = new List<string>();

            // L0: Terrain + Elevation Relief (Column-Major cells[gx * height + gy], Unity UI +Y = North)
            ArenaMapCell[] cells = map.Cells;
            if (cells != null)
            {
                for (int gx = 0; gx < width; gx++)
                {
                    for (int gy = 0; gy < height; gy++)
                    {
                        int index = gx * height + gy;
                        if (index < 0 || index >= cells.Length)
                        {
                            continue;
                        }

                        ArenaMapCell cell = cells[index];
                        float localX = (gx + 0.5f) * cellSize - boardW * 0.5f;
                        float localY = (gy + 0.5f) * cellSize - boardH * 0.5f;

                        if (cell.terrain == ArenaTerrain.Ground)
                        {
                            if (cell.height >= 1)
                            {
                                Sprite groundIcon = null;
                                if (catalog != null)
                                {
                                    catalog.TryResolveTerrain(ArenaTerrain.Ground, out groundIcon, out _, out _);
                                }

                                placements.Add(new BlueprintIconPlacement
                                {
                                    Key = GroundKey,
                                    LayerOrder = 0,
                                    LocalPosition = new Vector2(localX, localY),
                                    Size = unitSize,
                                    RotationZ = 0f,
                                    Icon = groundIcon,
                                    Tint = cell.height >= 2 ? Height2Tint : Height1Tint,
                                    IsFallback = false
                                });
                            }
                            continue;
                        }

                        string terrainKey = "Terrain_" + cell.terrain.ToString();
                        int normDir = NormalizeDirection(cell.direction);
                        float rotZ = cell.terrain == ArenaTerrain.Ramp ? -(normDir * 90f) : 0f;

                        if (catalog != null &&
                            catalog.TryResolveTerrain(cell.terrain, out Sprite terrainIcon, out string terrainLabel, out bool showTerrainLegend))
                        {
                            placements.Add(new BlueprintIconPlacement
                            {
                                Key = terrainKey,
                                LayerOrder = 0,
                                LocalPosition = new Vector2(localX, localY),
                                Size = unitSize,
                                RotationZ = rotZ,
                                Icon = terrainIcon,
                                Tint = Color.white,
                                IsFallback = false
                            });

                            if (showTerrainLegend)
                            {
                                RegisterLegend(presentLegend, extraLegendKeys, terrainKey, terrainLabel, terrainIcon, Color.white);
                            }
                        }
                        else
                        {
                            AddFallbackPlacement(
                                placements,
                                presentLegend,
                                extraLegendKeys,
                                catalog,
                                0,
                                new Vector2(localX, localY),
                                unitSize,
                                rotZ);
                        }
                    }
                }
            }

            // L1: Board Pieces (ReplacesFloor first, then overlay/decorations)
            ArenaBoardPiecePlacement[] boardPieces = map.BoardPieces;
            if (boardPieces != null && boardPieces.Length > 0)
            {
                for (int pass = 0; pass < 2; pass++)
                {
                    bool wantReplacesFloor = pass == 0;
                    for (int i = 0; i < boardPieces.Length; i++)
                    {
                        ArenaBoardPiecePlacement entry = boardPieces[i];
                        bool replacesFloor = entry.piece != null && entry.piece.ReplacesFloor;
                        if (replacesFloor != wantReplacesFloor)
                        {
                            continue;
                        }

                        int normDir = NormalizeDirection(entry.direction);
                        float rotZ = -(normDir * 90f);

                        if (entry.piece == null)
                        {
                            Vector2 fallbackPos = new Vector2(
                                (entry.origin.x + 0.5f) * cellSize - boardW * 0.5f,
                                (entry.origin.y + 0.5f) * cellSize - boardH * 0.5f);
                            AddFallbackPlacement(
                                placements,
                                presentLegend,
                                extraLegendKeys,
                                catalog,
                                1,
                                fallbackPos,
                                unitSize,
                                rotZ);
                            continue;
                        }

                        RectInt area = entry.Footprint;
                        Vector2 centerPos = new Vector2(
                            area.center.x * cellSize - boardW * 0.5f,
                            area.center.y * cellSize - boardH * 0.5f);
                        Vector2 pieceSize = new Vector2(
                            Mathf.Max(1, entry.piece.Size.x) * cellSize,
                            Mathf.Max(1, entry.piece.Size.y) * cellSize);

                        if (catalog != null &&
                            catalog.TryResolveBoardPiece(entry.piece, out Sprite pieceIcon, out string pieceLabel, out bool showPieceLegend))
                        {
                            string pieceKey = !string.IsNullOrWhiteSpace(entry.piece.name)
                                ? entry.piece.name
                                : entry.piece.DisplayName;

                            placements.Add(new BlueprintIconPlacement
                            {
                                Key = pieceKey,
                                LayerOrder = 1,
                                LocalPosition = centerPos,
                                Size = pieceSize,
                                RotationZ = rotZ,
                                Icon = pieceIcon,
                                Tint = Color.white,
                                IsFallback = false
                            });

                            if (showPieceLegend)
                            {
                                RegisterLegend(presentLegend, extraLegendKeys, pieceKey, pieceLabel, pieceIcon, Color.white);
                            }
                        }
                        else
                        {
                            AddFallbackPlacement(
                                placements,
                                presentLegend,
                                extraLegendKeys,
                                catalog,
                                1,
                                centerPos,
                                pieceSize,
                                rotZ);
                        }
                    }
                }
            }

            // L2: Gold Mines & 4-Faction Spawns
            Vector2Int[] mines = map.Mines;
            if (mines != null)
            {
                for (int i = 0; i < mines.Length; i++)
                {
                    Vector2Int mine = mines[i];
                    Vector2 pos = new Vector2(
                        (mine.x + 0.5f) * cellSize - boardW * 0.5f,
                        (mine.y + 0.5f) * cellSize - boardH * 0.5f);

                    Sprite mineIcon = catalog != null ? catalog.MineIcon : null;
                    if (mineIcon != null)
                    {
                        placements.Add(new BlueprintIconPlacement
                        {
                            Key = MineKey,
                            LayerOrder = 2,
                            LocalPosition = pos,
                            Size = unitSize,
                            RotationZ = 0f,
                            Icon = mineIcon,
                            Tint = Color.white,
                            IsFallback = false
                        });
                        RegisterLegend(presentLegend, extraLegendKeys, MineKey, catalog.MineLegendLabel, mineIcon, Color.white);
                    }
                    else
                    {
                        AddFallbackPlacement(placements, presentLegend, extraLegendKeys, catalog, 2, pos, unitSize, 0f);
                    }
                }
            }

            Vector2Int[] spawns = map.Spawns;
            if (spawns != null)
            {
                Color legendSpawnTint = map.TryGetPlayerColor(0, out Color p0Color) ? p0Color : DefaultPlayerColors[0];
                for (int i = 0; i < spawns.Length; i++)
                {
                    Vector2Int spawn = spawns[i];
                    Vector2 pos = new Vector2(
                        (spawn.x + 0.5f) * cellSize - boardW * 0.5f,
                        (spawn.y + 0.5f) * cellSize - boardH * 0.5f);
                    Color tint = map.TryGetPlayerColor(i, out Color customColor)
                        ? customColor
                        : DefaultPlayerColors[i % DefaultPlayerColors.Length];

                    Sprite spawnIcon = catalog != null ? catalog.SpawnIcon : null;
                    if (spawnIcon != null)
                    {
                        placements.Add(new BlueprintIconPlacement
                        {
                            Key = SpawnKey,
                            LayerOrder = 2,
                            LocalPosition = pos,
                            Size = unitSize,
                            RotationZ = 0f,
                            Icon = spawnIcon,
                            Tint = tint,
                            IsFallback = false
                        });
                        RegisterLegend(presentLegend, extraLegendKeys, SpawnKey, catalog.SpawnLegendLabel, spawnIcon, legendSpawnTint);
                    }
                    else
                    {
                        AddFallbackPlacement(placements, presentLegend, extraLegendKeys, catalog, 2, pos, unitSize, 0f);
                    }
                }
            }

            // L3: Level Objects & Patrol Tracks
            ArenaMapObject[] objects = map.Objects;
            if (objects != null)
            {
                for (int i = 0; i < objects.Length; i++)
                {
                    ArenaMapObject entry = objects[i];
                    Vector2 startLocal = new Vector2(entry.position.x * cellSize, entry.position.z * cellSize);
                    ArenaMapObjectVisualKind kind = ArenaMapBlueprintIconCatalog.ResolveObjectKind(entry.prefab, entry.group);
                    float rotZ = -entry.rotation.y;

                    if (kind == ArenaMapObjectVisualKind.MovingObstacle)
                    {
                        Vector3 endOffset = entry.overridePatrolEndOffset
                            ? entry.patrolEndOffset
                            : (entry.prefab != null && entry.prefab.TryGetComponent<LinearPatrolObstacle>(out LinearPatrolObstacle patrol)
                                ? patrol.ConfiguredEndOffset
                                : Vector3.zero);

                        Vector2 endLocal = new Vector2(
                            (entry.position.x + endOffset.x) * cellSize,
                            (entry.position.z + endOffset.z) * cellSize);
                        Vector2 delta = endLocal - startLocal;
                        float horizontalDist = Mathf.Sqrt(endOffset.x * endOffset.x + endOffset.z * endOffset.z);

                        if (horizontalDist > 0.01f && delta.sqrMagnitude > 0.0001f)
                        {
                            patrolTracks.Add(new BlueprintPatrolTrack
                            {
                                StartLocal = startLocal,
                                EndLocal = endLocal,
                                AnchorRadius = Mathf.Max(2.3f, cellSize * 0.17f)
                            });
                            rotZ = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
                        }
                    }

                    string objKey = kind.ToString();
                    if (catalog != null &&
                        catalog.TryResolveObject(kind, out Sprite objIcon, out string objLabel, out bool showObjLegend))
                    {
                        placements.Add(new BlueprintIconPlacement
                        {
                            Key = objKey,
                            LayerOrder = 3,
                            LocalPosition = startLocal,
                            Size = unitSize,
                            RotationZ = rotZ,
                            Icon = objIcon,
                            Tint = Color.white,
                            IsFallback = false
                        });

                        if (showObjLegend)
                        {
                            RegisterLegend(presentLegend, extraLegendKeys, objKey, objLabel, objIcon, Color.white);
                        }
                    }
                    else
                    {
                        AddFallbackPlacement(placements, presentLegend, extraLegendKeys, catalog, 3, startLocal, unitSize, rotZ);
                    }
                }
            }

            // Build deduplicated legend in fixed LEGEND_ORDER (excluding Terrain_Ground)
            for (int i = 0; i < LegendOrder.Length; i++)
            {
                string key = LegendOrder[i];
                if (string.Equals(key, GroundKey, StringComparison.Ordinal) ||
                    string.Equals(key, FallbackKey, StringComparison.Ordinal))
                {
                    continue;
                }

                if (presentLegend.TryGetValue(key, out BlueprintLegendItem item))
                {
                    legendItems.Add(item);
                }
            }

            for (int i = 0; i < extraLegendKeys.Count; i++)
            {
                string key = extraLegendKeys[i];
                if (!string.Equals(key, GroundKey, StringComparison.Ordinal) &&
                    !string.Equals(key, FallbackKey, StringComparison.Ordinal) &&
                    presentLegend.TryGetValue(key, out BlueprintLegendItem item))
                {
                    legendItems.Add(item);
                }
            }

            if (presentLegend.TryGetValue(FallbackKey, out BlueprintLegendItem fallbackItem))
            {
                legendItems.Add(fallbackItem);
            }

            return new BlueprintLayoutResult
            {
                Width = width,
                Height = height,
                CellSize = cellSize,
                BoardSize = new Vector2(boardW, boardH),
                Placements = placements,
                PatrolTracks = patrolTracks,
                LegendItems = legendItems
            };
        }

        private static int NormalizeDirection(int dir)
        {
            int d = dir % 4;
            return d < 0 ? d + 4 : d;
        }

        private static void AddFallbackPlacement(
            List<BlueprintIconPlacement> placements,
            Dictionary<string, BlueprintLegendItem> presentLegend,
            List<string> extraLegendKeys,
            ArenaMapBlueprintIconCatalog catalog,
            int layerOrder,
            Vector2 localPosition,
            Vector2 size,
            float rotationZ)
        {
            string fallbackLabel = "未知设施";
            Sprite fallbackIcon = catalog != null ? catalog.ResolveFallback(out fallbackLabel) : null;

            placements.Add(new BlueprintIconPlacement
            {
                Key = FallbackKey,
                LayerOrder = layerOrder,
                LocalPosition = localPosition,
                Size = size,
                RotationZ = rotationZ,
                Icon = fallbackIcon,
                Tint = Color.white,
                IsFallback = true
            });

            RegisterLegend(presentLegend, extraLegendKeys, FallbackKey, fallbackLabel, fallbackIcon, Color.white);
        }

        private static void RegisterLegend(
            Dictionary<string, BlueprintLegendItem> presentLegend,
            List<string> extraLegendKeys,
            string key,
            string label,
            Sprite icon,
            Color tint)
        {
            if (string.IsNullOrEmpty(key) ||
                string.Equals(key, GroundKey, StringComparison.Ordinal) ||
                presentLegend.ContainsKey(key))
            {
                return;
            }

            presentLegend.Add(key, new BlueprintLegendItem
            {
                Key = key,
                Label = label,
                Icon = icon,
                Tint = tint
            });

            bool known = false;
            for (int i = 0; i < LegendOrder.Length; i++)
            {
                if (string.Equals(LegendOrder[i], key, StringComparison.Ordinal))
                {
                    known = true;
                    break;
                }
            }

            if (!known)
            {
                extraLegendKeys.Add(key);
            }
        }
    }
}
