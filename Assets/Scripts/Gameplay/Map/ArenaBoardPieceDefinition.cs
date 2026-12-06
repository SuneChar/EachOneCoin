using System;
using UnityEngine;

namespace EachOneCoin.Gameplay
{
    public enum ArenaBoardPieceMount { Floor, Ramp, Bridge, Obstacle, Mine, Edge, Decoration }

    // [维护铁律 / MAINTENANCE CONTRACT]
    // 每当创建新的 ArenaBoardPieceDefinition 拼板资产时，必须同步在 `Tools/generate_map_blueprint_icons.py`、
    // `MainMenu/map-blueprint-icons.js` 与 `Assets/Data/Maps/ArenaMapBlueprintIconCatalog.asset` 中
    // 设计并绑定同名独立图标（`MapIcon_<AssetName>.png`），严禁复用已有近似图标！
    // Whenever creating a new ArenaBoardPieceDefinition asset, you MUST design and register its
    // dedicated icon (`MapIcon_<AssetName>.png`) in `Tools/generate_map_blueprint_icons.py`,
    // `MainMenu/map-blueprint-icons.js`, and `ArenaMapBlueprintIconCatalog.asset`.
    [CreateAssetMenu(menuName = "EachOneCoin/Map/Board Piece", fileName = "BoardPiece")]
    public sealed class ArenaBoardPieceDefinition : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField] private GameObject prefab;
        [SerializeField] private ArenaBoardPieceMount mount;
        [SerializeField] private Vector2Int size = Vector2Int.one;
        [SerializeField] private ArenaTerrain floorTerrain;
        [SerializeField] private bool replaceFloor;

        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public GameObject Prefab => prefab;
        public ArenaBoardPieceMount Mount => mount;
        public Vector2Int Size => size;
        public ArenaTerrain FloorTerrain => floorTerrain;
        public bool ReplacesFloor => mount == ArenaBoardPieceMount.Ramp || mount == ArenaBoardPieceMount.Bridge ||
                                     (mount == ArenaBoardPieceMount.Floor && replaceFloor);
    }

    [Serializable]
    public struct ArenaBoardPiecePlacement
    {
        public ArenaBoardPieceDefinition piece;
        public Vector2Int origin;
        [Range(0, 3)] public int direction;

        public RectInt Footprint
        {
            get
            {
                Vector2Int size = piece != null ? piece.Size : Vector2Int.zero;
                return new RectInt(origin, (direction & 1) == 0 ? size : new Vector2Int(size.y, size.x));
            }
        }

        public Quaternion Rotation => Quaternion.Euler(0f, direction * 90f, 0f);

        public Vector2Int Forward => direction == 0 ? Vector2Int.up : direction == 1 ? Vector2Int.right :
                                     direction == 2 ? Vector2Int.down : Vector2Int.left;

        public bool Fits(int width, int height)
        {
            var area = Footprint;
            return area.width > 0 && area.height > 0 && origin.x >= 0 && origin.y >= 0 &&
                   origin.x <= width - area.width && origin.y <= height - area.height;
        }
    }
}
