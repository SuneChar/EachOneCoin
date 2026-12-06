using System;
using UnityEngine;

// ============================================================================
// [维护铁律 / MAINTENANCE CONTRACT]
// 每当 Unity 地图系统新增任何场景布置（ArenaTerrain / ArenaMapObject /
// ArenaBoardPieceDefinition）时，必须同步在本图标目录（ArenaMapBlueprintIconCatalog）、
// `Assets/Data/Maps/ArenaMapBlueprintIconCatalog.asset`、`Tools/generate_map_blueprint_icons.py`
// 与 `MainMenu/map-blueprint-icons.js` 中设计并注册对应独立图标，严禁复用近似图标蒙混过关。
// 未注册的布置将在蓝图渲染时自动降级为 `unknownPlacementIcon`（UnknownPlacement）。
//
// Whenever a new terrain (ArenaTerrain), map object (ArenaMapObject), or board piece
// (ArenaBoardPieceDefinition) is added in Unity, you MUST design and register a dedicated
// icon entry across this catalog, `ArenaMapBlueprintIconCatalog.asset`,
// `Tools/generate_map_blueprint_icons.py`, and `MainMenu/map-blueprint-icons.js`.
// Reusing an existing approximate icon is strictly forbidden; unregistered placements
// automatically fall back to `unknownPlacementIcon` (`UnknownPlacement`).
// ============================================================================

namespace EachOneCoin.Gameplay
{
    // [维护铁律 / MAINTENANCE CONTRACT]
    // 新增关卡对象视觉分类时，须同步在 `ObjectIconEntry`、`ArenaMapBlueprintIconCatalog.asset`
    // 与 `ResolveObjectKind` 中补充独立图标映射，严禁借用已有对象图标。
    // Adding a new visual kind requires a dedicated icon entry and `ResolveObjectKind` branch.
    public enum ArenaMapObjectVisualKind
    {
        StaticObstacle = 0,
        StaticHazard = 1,
        MovingObstacle = 2,
        SpikeTrap = 3
    }

    // [维护铁律 / MAINTENANCE CONTRACT]
    // 地形枚举条目：每项 `ArenaTerrain` 须在此注册唯一独立图标（平地仅保留内部高程浮雕且不入图例）。
    // Terrain icon entry: every `ArenaTerrain` value must have its own dedicated sprite.
    [Serializable]
    public struct TerrainIconEntry
    {
        public ArenaTerrain terrain;
        public Sprite icon;
        public string legendLabel;
        public bool showInLegend;
    }

    // [维护铁律 / MAINTENANCE CONTRACT]
    // 关卡对象条目：每项 `ArenaMapObjectVisualKind` 须在此注册唯一独立图标。
    // Map object icon entry: every `ArenaMapObjectVisualKind` must have its own dedicated sprite.
    [Serializable]
    public struct ObjectIconEntry
    {
        public ArenaMapObjectVisualKind kind;
        public Sprite icon;
        public string legendLabel;
        public bool showInLegend;
    }

    // [维护铁律 / MAINTENANCE CONTRACT]
    // 纸艺拼板条目：每份 `ArenaBoardPieceDefinition` 资产须绑定其同名独立图标，严禁共用。
    // Board piece icon entry: every `ArenaBoardPieceDefinition` asset must bind its own dedicated sprite.
    [Serializable]
    public struct BoardPieceIconEntry
    {
        public ArenaBoardPieceDefinition piece;
        public Sprite icon;
        public string legendLabel;
        public bool showInLegend;
    }

    [CreateAssetMenu(menuName = "EachOneCoin/Map/Blueprint Icon Catalog", fileName = "ArenaMapBlueprintIconCatalog")]
    public sealed class ArenaMapBlueprintIconCatalog : ScriptableObject
    {
        [SerializeField] private TerrainIconEntry[] terrainIcons = Array.Empty<TerrainIconEntry>();
        [SerializeField] private ObjectIconEntry[] objectIcons = Array.Empty<ObjectIconEntry>();
        [SerializeField] private BoardPieceIconEntry[] boardPieceIcons = Array.Empty<BoardPieceIconEntry>();

        [Header("Rule Markers & Fallback")]
        [SerializeField] private Sprite spawnIcon;
        [SerializeField] private string spawnLegendLabel = "出生点";
        [SerializeField] private Sprite mineIcon;
        [SerializeField] private string mineLegendLabel = "金币矿点";
        [SerializeField] private Sprite unknownPlacementIcon;
        [SerializeField] private string unknownLegendLabel = "未知设施";

        public Sprite SpawnIcon => spawnIcon;
        public string SpawnLegendLabel => string.IsNullOrWhiteSpace(spawnLegendLabel) ? "出生点" : spawnLegendLabel;
        public Sprite MineIcon => mineIcon;
        public string MineLegendLabel => string.IsNullOrWhiteSpace(mineLegendLabel) ? "金币矿点" : mineLegendLabel;
        public Sprite UnknownPlacementIcon => unknownPlacementIcon;
        public string UnknownLegendLabel => string.IsNullOrWhiteSpace(unknownLegendLabel) ? "未知设施" : unknownLegendLabel;

        public bool TryResolveTerrain(ArenaTerrain terrain, out Sprite icon, out string label, out bool showInLegend)
        {
            if (terrainIcons != null)
            {
                for (int i = 0; i < terrainIcons.Length; i++)
                {
                    TerrainIconEntry entry = terrainIcons[i];
                    if (entry.terrain == terrain && entry.icon != null)
                    {
                        icon = entry.icon;
                        label = string.IsNullOrWhiteSpace(entry.legendLabel) ? DefaultTerrainLabel(terrain) : entry.legendLabel;
                        showInLegend = entry.showInLegend;
                        return true;
                    }
                }
            }

            icon = null;
            label = string.Empty;
            showInLegend = false;
            return false;
        }

        public bool TryResolveObject(ArenaMapObjectVisualKind kind, out Sprite icon, out string label, out bool showInLegend)
        {
            if (objectIcons != null)
            {
                for (int i = 0; i < objectIcons.Length; i++)
                {
                    ObjectIconEntry entry = objectIcons[i];
                    if (entry.kind == kind && entry.icon != null)
                    {
                        icon = entry.icon;
                        label = string.IsNullOrWhiteSpace(entry.legendLabel) ? DefaultObjectLabel(kind) : entry.legendLabel;
                        showInLegend = entry.showInLegend;
                        return true;
                    }
                }
            }

            icon = null;
            label = string.Empty;
            showInLegend = false;
            return false;
        }

        public bool TryResolveBoardPiece(ArenaBoardPieceDefinition piece, out Sprite icon, out string label, out bool showInLegend)
        {
            if (piece != null && boardPieceIcons != null)
            {
                for (int i = 0; i < boardPieceIcons.Length; i++)
                {
                    BoardPieceIconEntry entry = boardPieceIcons[i];
                    if (entry.piece == piece && entry.icon != null)
                    {
                        icon = entry.icon;
                        label = string.IsNullOrWhiteSpace(entry.legendLabel) ? piece.DisplayName : entry.legendLabel;
                        showInLegend = entry.showInLegend;
                        return true;
                    }
                }
            }

            icon = null;
            label = string.Empty;
            showInLegend = false;
            return false;
        }

        public Sprite ResolveFallback(out string label)
        {
            label = UnknownLegendLabel;
            return unknownPlacementIcon;
        }

        public static ArenaMapObjectVisualKind ResolveObjectKind(GameObject prefab, ArenaMapObjectGroup group)
        {
            if (group == ArenaMapObjectGroup.Moving)
            {
                return ArenaMapObjectVisualKind.MovingObstacle;
            }

            if (group == ArenaMapObjectGroup.Spike)
            {
                return ArenaMapObjectVisualKind.SpikeTrap;
            }

            if (prefab != null &&
                (prefab.GetComponent<LethalObstacle>() != null ||
                 prefab.name.IndexOf("Hazard", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                return ArenaMapObjectVisualKind.StaticHazard;
            }

            return ArenaMapObjectVisualKind.StaticObstacle;
        }

        private static string DefaultTerrainLabel(ArenaTerrain terrain)
        {
            switch (terrain)
            {
                case ArenaTerrain.Ground: return "平地";
                case ArenaTerrain.Hole: return "深渊";
                case ArenaTerrain.Slow: return "减速带";
                case ArenaTerrain.Wall: return "墙体";
                case ArenaTerrain.Ramp: return "斜坡";
                case ArenaTerrain.Step: return "高台台阶";
                default: return terrain.ToString();
            }
        }

        private static string DefaultObjectLabel(ArenaMapObjectVisualKind kind)
        {
            switch (kind)
            {
                case ArenaMapObjectVisualKind.StaticObstacle: return "固定石障";
                case ArenaMapObjectVisualKind.StaticHazard: return "致命障";
                case ArenaMapObjectVisualKind.MovingObstacle: return "巡逻障";
                case ArenaMapObjectVisualKind.SpikeTrap: return "尖刺陷阱";
                default: return kind.ToString();
            }
        }
    }
}
