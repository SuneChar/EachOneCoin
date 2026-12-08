using System;
using System.Collections.Generic;
using UnityEngine;

namespace EachOneCoin.Gameplay.Codex
{
    [Serializable]
    public sealed class CodexHazardEntry
    {
        public string id = string.Empty;
        public string title = string.Empty;
        public string subtitle = string.Empty;
        [TextArea(2, 4)] public string description = string.Empty;
        public Sprite icon;
        [TextArea(2, 5)] public string lore = string.Empty;
        public Color accentColor = new Color(0.878f, 0.196f, 0.275f, 1f);
    }

    [CreateAssetMenu(menuName = "EachOneCoin/Codex/Codex Catalog", fileName = "CodexCatalog")]
    public sealed class CodexCatalog : ScriptableObject
    {
        [Header("权威目录引用")]
        [SerializeField] private AchievementCatalog achievementCatalog;
        [SerializeField] private CharacterAppearanceCatalog appearanceCatalog;
        [SerializeField] private ArenaMapCatalog mapCatalog;
        [SerializeField] private Sprite lockedImage;
        [SerializeField] private Sprite missingArtImage;

        [Header("机关与障碍图鉴（10 类）")]
        [SerializeField] private CodexHazardEntry[] hazards = Array.Empty<CodexHazardEntry>();

        public AchievementCatalog AchievementCatalog => achievementCatalog;
        public CharacterAppearanceCatalog AppearanceCatalog => appearanceCatalog;
        public ArenaMapCatalog MapCatalog => mapCatalog;
        public Sprite LockedImage => lockedImage;
        public Sprite MissingArtImage => missingArtImage;
        public IReadOnlyList<CodexHazardEntry> Hazards => hazards ?? Array.Empty<CodexHazardEntry>();

        public void SetReferences(AchievementCatalog achievements, CharacterAppearanceCatalog appearances, ArenaMapCatalog maps)
        {
            achievementCatalog = achievements;
            appearanceCatalog = appearances;
            mapCatalog = maps;
        }

        public void SetDefaultHazards()
        {
            var defaults = CreateDefaultHazards();
            foreach (var entry in defaults)
            {
                if (hazards == null) break;
                foreach (var existing in hazards)
                {
                    if (existing == null || existing.id != entry.id) continue;
                    entry.icon = existing.icon;
                    entry.lore = existing.lore;
                    break;
                }
            }
            hazards = defaults;
        }

        public static CodexHazardEntry[] CreateDefaultHazards()
        {
            return new CodexHazardEntry[]
            {
                new CodexHazardEntry
                {
                    id = "hazard_spike_trap",
                    title = "定时尖刺陷阱",
                    subtitle = "周期升降 · 削减上限",
                    description = "按固定节拍在地面升降的折纸尖刺。伸出超过警戒高度后具备杀伤力，触碰会削减最大生命上限，注意观察地面倒计时边框。",
                    accentColor = new Color(0.878f, 0.196f, 0.275f, 1f)
                },
                new CodexHazardEntry
                {
                    id = "hazard_static_hazard",
                    title = "常驻致命尖刺",
                    subtitle = "固定机关 · 永续致伤",
                    description = "顶部尖刺常年外露的红色危险基座，不会随周期缩回地面。触碰即扣除最大生命上限，生命上限归零将直接淘汰，走位与冲刺务必绕行。",
                    accentColor = new Color(0.769f, 0.145f, 0.227f, 1f)
                },
                new CodexHazardEntry
                {
                    id = "hazard_moving_obstacle",
                    title = "巡航危险块",
                    subtitle = "往返巡逻 · 阻挡致伤",
                    description = "沿固定轨道往返移动的硬质立体纸块，兼具实体阻挡与致伤效果。可借位封锁追击路线，也能把走位失误的对手逼入死角。",
                    accentColor = new Color(0.110f, 0.369f, 0.890f, 1f)
                },
                new CodexHazardEntry
                {
                    id = "hazard_static_wall",
                    title = "折纸掩体墙",
                    subtitle = "固定阻挡 · 掩体隔断",
                    description = "不可穿越的立体折纸掩体，本身不会造成伤害，可用于阻断路线、遮挡挥击判定与拐角博弈，并会在对手冲撞击退时截停位移。",
                    accentColor = new Color(0.243f, 0.259f, 0.294f, 1f)
                },
                new CodexHazardEntry
                {
                    id = "hazard_hole_abyss",
                    title = "撕纸断边深渊",
                    subtitle = "悬空缺口 · 坠落掉币",
                    description = "板面撕裂形成的悬空缺口与窄桥边缘。失足坠落或被冲撞推下深渊会立即倒地等待复活，并在安全地面掉落最多 1 枚持有金币（不扣最大生命上限）。",
                    accentColor = new Color(0.322f, 0.247f, 0.431f, 1f)
                },
                new CodexHazardEntry
                {
                    id = "hazard_slow_mat",
                    title = "粗纤维减速垫",
                    subtitle = "高阻地表 · 移速减半",
                    description = "铺设于局部通道的粗糙纤维纸垫，踏入期间移动速度降至 50%。虽不直接造成伤害，但极易陷入对手的冲撞追击或抢币截胡。",
                    accentColor = new Color(0.231f, 0.510f, 0.769f, 1f)
                },
                new CodexHazardEntry
                {
                    id = "hazard_folded_ramp",
                    title = "折纸斜坡",
                    subtitle = "跨层通道 · 侧面阻隔",
                    description = "连接不同高度板面的折叠纸坡，可顺坡平滑通行高低层区域。斜坡两侧受高度落差限制，无法从侧方直接横穿切入。",
                    accentColor = new Color(0.796f, 0.494f, 0.200f, 1f)
                },
                new CodexHazardEntry
                {
                    id = "hazard_high_step",
                    title = "高台台阶",
                    subtitle = "单级攀爬 · 高差阻断",
                    description = "构成多层立体赛场的高台角块与阶梯地形。角色可直接跨越 1 级高度差；垂直落差超过 1 级时无法通行，需绕行斜坡或逐级攀登。",
                    accentColor = new Color(0.569f, 0.427f, 0.267f, 1f)
                },
                new CodexHazardEntry
                {
                    id = "hazard_coin_crate",
                    title = "金币矿点",
                    subtitle = "预警刷新 · 核心争夺",
                    description = "地图中周期投放金币的高价值矿点与托盘。刷新前地面会提前给出预警提示，率先抢占或趁对手拾币后冲撞截胡均可建立优势。",
                    accentColor = new Color(0.925f, 0.627f, 0.078f, 1f)
                },
                new CodexHazardEntry
                {
                    id = "hazard_arena_edge",
                    title = "赛场围栏边界",
                    subtitle = "外周限位 · 边角博弈",
                    description = "环绕赛场四周的纸艺围栏，限定有效作战空间并阻挡冲出板面，本身不会造成伤害。被压制到角落时活动空间受限，需注意借位脱身。",
                    accentColor = new Color(0.078f, 0.651f, 0.451f, 1f)
                }
            };
        }
    }
}
