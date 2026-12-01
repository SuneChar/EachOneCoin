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

        [Header("机关与障碍图鉴（5 类）")]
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
                    title = "尖刺陷阱",
                    subtitle = "周期升降 · 接触扣血",
                    description = "按节拍弹出金属尖刺，踩踏后会损失生命并掉落部分持有金币，注意观察地面预警。",
                    accentColor = new Color(0.878f, 0.196f, 0.275f, 1f)
                },
                new CodexHazardEntry
                {
                    id = "hazard_moving_obstacle",
                    title = "巡航推板",
                    subtitle = "往返位移 · 撞击击退",
                    description = "沿固定轨道往返移动的硬质滑块，可阻断追击路线，也能把走位失误的对手逼入死角。",
                    accentColor = new Color(0.110f, 0.369f, 0.890f, 1f)
                },
                new CodexHazardEntry
                {
                    id = "hazard_static_wall",
                    title = "折纸掩体",
                    subtitle = "固定阻挡 · 拐角博弈",
                    description = "不可穿越的立体纸墙，用于隔断冲刺路径与制造视野盲区。",
                    accentColor = new Color(0.122f, 0.133f, 0.157f, 1f)
                },
                new CodexHazardEntry
                {
                    id = "hazard_coin_crate",
                    title = "金币刷新点",
                    subtitle = "周期投放 · 核心争夺",
                    description = "地图定时投放金币的高价值区域，率先抵达或趁对手抢币后冲撞截胡均可建立优势。",
                    accentColor = new Color(0.925f, 0.627f, 0.078f, 1f)
                },
                new CodexHazardEntry
                {
                    id = "hazard_arena_edge",
                    title = "赛场边界",
                    subtitle = "围栏限位 · 防出界",
                    description = "限定对局空间的四周边框，被连续冲撞压制到角落时极易丢失身位。",
                    accentColor = new Color(0.078f, 0.651f, 0.451f, 1f)
                }
            };
        }
    }
}
