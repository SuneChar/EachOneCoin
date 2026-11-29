using System;
using System.Collections.Generic;
using UnityEngine;

namespace EachOneCoin.Gameplay.Codex
{
    [CreateAssetMenu(menuName = "EachOneCoin/Codex/Achievement Catalog", fileName = "AchievementCatalog")]
    public sealed class AchievementCatalog : ScriptableObject
    {
        [SerializeField] private AchievementRuleSpec[] achievements = Array.Empty<AchievementRuleSpec>();

        public IReadOnlyList<AchievementRuleSpec> Achievements => achievements ?? Array.Empty<AchievementRuleSpec>();
        public int Count => achievements != null ? achievements.Length : 0;

        public AchievementRuleSpec GetAt(int index)
        {
            if (achievements == null || index < 0 || index >= achievements.Length) return null;
            return achievements[index];
        }

        public void SetDefaultAchievements()
        {
            achievements = CreateDefaultSpecs();
        }

        public static AchievementRuleSpec[] CreateDefaultSpecs()
        {
            return new AchievementRuleSpec[]
            {
                new AchievementRuleSpec("first_match", "初次登台", "完成 1 场任意对局（不含回放）。", AchievementMetric.MatchesPlayed, 1),
                new AchievementRuleSpec("first_win", "小试牛刀", "赢得 1 场任意对局胜利。", AchievementMetric.MatchesWon, 1),
                new AchievementRuleSpec("long_coin_chain", "长一串金币", "在 5 秒内连续收集到 5 枚金币。", AchievementMetric.CoinStreakFiveInFiveSeconds, 1),
                new AchievementRuleSpec("solo_champion", "独行赢家", "在单人对局中累计获胜 3 场。", AchievementMetric.SoloWins, 3),
                new AchievementRuleSpec("lan_victor", "局域网霸主", "在联机对局中赢得 1 场胜利。", AchievementMetric.LanWins, 1),
                new AchievementRuleSpec("coin_hoarder", "金币大亨", "累计收集 50 枚金币。", AchievementMetric.CoinsCollected, 50),
                new AchievementRuleSpec("coin_thief", "顺手牵币", "累计从对手身上抢夺 10 枚金币。", AchievementMetric.CoinsStolen, 10),
                new AchievementRuleSpec("flawless_run", "滴水不漏", "完成 1 场无伤胜利。", AchievementMetric.FlawlessWins, 1),
                new AchievementRuleSpec("wardrobe_stylist", "百变纸偶", "在更衣室更换 3 次装扮。", AchievementMetric.WardrobeChanges, 3),
                new AchievementRuleSpec("replay_analyst", "复盘达人", "观看 1 次对局回放。", AchievementMetric.ReplaysWatched, 1),
                new AchievementRuleSpec("codex_scholar", "图鉴收藏家", "查阅 5 条图鉴条目。", AchievementMetric.CodexEntriesViewed, 5)
            };
        }
    }
}
