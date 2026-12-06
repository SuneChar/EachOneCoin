using System;
using UnityEngine;

namespace EachOneCoin.Gameplay
{
    // [维护铁律 / MAINTENANCE CONTRACT]
    // 新增任何 ArenaTerrain 枚举值时，必须同步在 `ArenaMapBlueprintIconCatalog`、
    // `Assets/Data/Maps/ArenaMapBlueprintIconCatalog.asset`、`Tools/generate_map_blueprint_icons.py`
    // 与 `MainMenu/map-blueprint-icons.js` 中注册对应独立图标，严禁借用近似图标！
    // Whenever adding a new ArenaTerrain value, you MUST register a dedicated icon across
    // `ArenaMapBlueprintIconCatalog`, `ArenaMapBlueprintIconCatalog.asset`,
    // `Tools/generate_map_blueprint_icons.py`, and `MainMenu/map-blueprint-icons.js`.
    public enum ArenaTerrain { Ground, Hole, Slow, Wall, Ramp, Step }

    [Serializable]
    public struct ArenaMapCell
    {
        public ArenaTerrain terrain;
        public int height;
        [Range(0, 3)] public int direction;
        public GameObject tilePrefabOverride;
        public Mesh meshOverride;
    }

    // [维护铁律 / MAINTENANCE CONTRACT]
    // 新增关卡对象分类（ArenaMapObjectGroup）或新的障碍物视觉类型时，必须同步扩展
    // `ArenaMapObjectVisualKind`、`ArenaMapBlueprintIconCatalog.ResolveObjectKind`、
    // `Tools/generate_map_blueprint_icons.py` 与 `MainMenu/map-blueprint-icons.js` 的独立图标，严禁复用近似图标！
    // Whenever adding a new ArenaMapObjectGroup or distinct obstacle visual type, you MUST update
    // `ArenaMapObjectVisualKind`, `ArenaMapBlueprintIconCatalog.ResolveObjectKind`,
    // `Tools/generate_map_blueprint_icons.py`, and `MainMenu/map-blueprint-icons.js` with a dedicated icon.
    public enum ArenaMapObjectGroup { Static, Moving, Spike }

    [Serializable]
    public struct ArenaMapObject
    {
        public string id;
        public ArenaMapObjectGroup group;
        public GameObject prefab;
        public Vector3 position;
        public Vector3 rotation;
        public bool overridePatrolSpeed;
        public float patrolSpeed;
        public bool overridePatrolEndOffset;
        public Vector3 patrolEndOffset;
        public bool overridePatrolPhase;
        [Range(0f, 1f)] public float patrolPhase;
        public bool overrideInitiallyVisible;
        public bool initiallyVisible;
    }

    [Serializable]
    public struct ArenaIntroShot
    {
        public Vector3 position;
        public Vector3 rotation;
        public Vector3 travel;
    }

    [CreateAssetMenu(menuName = "EachOneCoin/Map/Arena Map", fileName = "ArenaMap")]
    public sealed class ArenaMapDefinition : ScriptableObject
    {
        [SerializeField] private string mapId;
        [SerializeField] private string displayName;
        [SerializeField] private Sprite codexImage;
        [SerializeField, Tooltip("Legacy match music, used when Match Music is not set.")] private AudioDefinition backgroundMusic;
        [SerializeField, Tooltip("Played once when the start countdown appears.")] private AudioDefinition countdownMusic;
        [SerializeField, Tooltip("Looped during the match; falls back to Background Music when unset.")] private AudioDefinition matchMusic;
        [SerializeField, Tooltip("Looped after the match ends.")] private AudioDefinition resultMusic;
        [SerializeField, TextArea(2, 5)] private string codexLore;
        [SerializeField, Tooltip("Optional colors for slots P1–P4. Leave empty to use the default palette.")]
        private Color[] playerColors = Array.Empty<Color>();
        [SerializeField, Min(1)] private int width = 21;
        [SerializeField, Min(1)] private int height = 21;
        [SerializeField] private GameObject defaultTilePrefab;
        [SerializeField] private GameObject wallPrefab;
        [SerializeField, Tooltip("Optional visual-only environment prefab. Do not include gameplay tiles, colliders, rigidbodies, or scripts.")]
        private GameObject environmentPrefab;
        [SerializeField] private ArenaMapCell[] cells = new ArenaMapCell[21 * 21];
        [SerializeField] private Vector2Int[] spawns = { new Vector2Int(1, 1), new Vector2Int(19, 1), new Vector2Int(1, 19), new Vector2Int(19, 19) };
        [SerializeField] private Vector2Int[] mines = { new Vector2Int(10, 5), new Vector2Int(10, 15), new Vector2Int(5, 10), new Vector2Int(15, 10) };
        [SerializeField] private string[] mineDisplayNames = new string[4];
        [SerializeField] private string[] mineAnnouncementNames = new string[4];
        [SerializeField] private ArenaMapObject[] objects = Array.Empty<ArenaMapObject>();
        [SerializeField] private ArenaBoardPiecePlacement[] boardPieces = Array.Empty<ArenaBoardPiecePlacement>();
        [SerializeField] private bool enableIntroShots;
        [SerializeField] private ArenaIntroShot introShot3;
        [SerializeField] private ArenaIntroShot introShot2;
        [SerializeField, Min(0.01f)] private float heightUnit = ArenaMapTopology.DefaultHeightUnit;
        [SerializeField, Range(0.01f, 1f)] private float slowMultiplier = 0.5f;

        public string MapId => mapId;
        public string DisplayName => displayName;
        public Sprite CodexImage => codexImage;
        public AudioDefinition BackgroundMusic => backgroundMusic;
        public AudioDefinition CountdownMusic => countdownMusic;
        public AudioDefinition MatchMusic => matchMusic != null ? matchMusic : backgroundMusic;
        public AudioDefinition ResultMusic => resultMusic;
        public string CodexLore => codexLore;
        public int Width => width;
        public int Height => height;
        public GameObject DefaultTilePrefab => defaultTilePrefab;
        public GameObject WallPrefab => wallPrefab;
        public GameObject EnvironmentPrefab => environmentPrefab;
        public ArenaMapCell[] Cells => cells;
        public Vector2Int[] Spawns => spawns;
        public Vector2Int[] Mines => mines;
        public string MineDisplayName(int index) => ResolveMineName(mineDisplayNames, index);
        public string MineAnnouncementName(int index) => ResolveMineName(mineAnnouncementNames, index);
        private static string ResolveMineName(string[] names, int index)
        {
            if (index < 0 || index >= 4) return "矿点";
            return names != null && index < names.Length && !string.IsNullOrWhiteSpace(names[index]) ? names[index] : "矿点" + (index + 1);
        }
        public ArenaMapObject[] Objects => objects;
        public ArenaBoardPiecePlacement[] BoardPieces => boardPieces ?? Array.Empty<ArenaBoardPiecePlacement>();
        public bool EnableIntroShots => enableIntroShots;
        public ArenaIntroShot IntroShot3 => introShot3;
        public ArenaIntroShot IntroShot2 => introShot2;
        public float HeightUnit => heightUnit;
        public float SlowMultiplier => slowMultiplier;

        public bool TryGetPlayerColor(int slot, out Color color)
        {
            if (playerColors != null && playerColors.Length == 4 && slot >= 0 && slot < playerColors.Length)
            {
                color = playerColors[slot];
                return true;
            }
            color = default;
            return false;
        }
    }
}
