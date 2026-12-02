using System;
using System.Collections.Generic;

namespace EachOneCoin
{
    public enum AchievementVisibility { Visible = 0, NameOnly = 1, Hidden = 2 }

    [Serializable]
    public sealed class AchievementRuleSpec
    {
        public string id = string.Empty;
        public string title = string.Empty;
        public string description = string.Empty;
        public AchievementMetric metric = AchievementMetric.MatchesPlayed;
        public int target = 1;
        public bool hidden;
        public AchievementVisibility visibility;
        public UnityEngine.Sprite image;
        [UnityEngine.TextArea(2, 5)] public string lore = string.Empty;

        public AchievementRuleSpec() { }

        public AchievementRuleSpec(string id, string title, string description, AchievementMetric metric, int target, bool hidden = false)
        {
            this.id = id ?? string.Empty;
            this.title = title ?? string.Empty;
            this.description = description ?? string.Empty;
            this.metric = metric;
            this.target = target < 1 ? 1 : target;
            this.hidden = hidden;
        }
    }

    [Serializable]
    public sealed class MatchOutcomeRecord
    {
        public bool IsReplay;
        public bool IsLan;
        public bool Won;
        public int CoinsCollected;
        public int CoinsStolen;
        public int DashHits;
        public int Eliminations;
        public bool Flawless;
        public bool Comeback;
        public bool AchievedFiveCoinsInFiveSeconds;
        public int SurvivedSeconds;
        public string MapId = string.Empty;
    }

    [Serializable]
    public sealed class MetricCounterEntry
    {
        public AchievementMetric metric;
        public int value;
    }

    [Serializable]
    public sealed class AchievementUnlockTime
    {
        public string id = string.Empty;
        public string utc = string.Empty;
    }

    [Serializable]
    public sealed class ProgressionSaveData
    {
        public int schemaVersion = 1;
        public List<MetricCounterEntry> counters = new List<MetricCounterEntry>();
        public List<string> unlockedAchievementIds = new List<string>();
        // Only new unlocks are added here; saves predating this field are already viewed.
        public List<string> pendingAchievementRevealIds = new List<string>();
        public List<AchievementUnlockTime> achievementUnlockTimes = new List<AchievementUnlockTime>();
        public List<string> playedMapIds = new List<string>();
        public List<string> viewedCodexIds = new List<string>();

        public int GetCounter(AchievementMetric metric)
        {
            if (counters == null) return 0;
            for (int i = 0; i < counters.Count; i++)
            {
                var entry = counters[i];
                if (entry != null && entry.metric == metric) return entry.value;
            }
            return 0;
        }

        public void SetCounter(AchievementMetric metric, int value)
        {
            if (counters == null) counters = new List<MetricCounterEntry>();
            int clamped = value < 0 ? 0 : value;
            for (int i = 0; i < counters.Count; i++)
            {
                var entry = counters[i];
                if (entry != null && entry.metric == metric)
                {
                    entry.value = clamped;
                    return;
                }
            }
            counters.Add(new MetricCounterEntry { metric = metric, value = clamped });
        }

        public void AddCounter(AchievementMetric metric, int delta)
        {
            if (delta <= 0) return;
            SetCounter(metric, GetCounter(metric) + delta);
        }

        public void MaxCounter(AchievementMetric metric, int candidate)
        {
            if (candidate <= GetCounter(metric)) return;
            SetCounter(metric, candidate);
        }

        public bool IsUnlocked(string achievementId)
        {
            if (string.IsNullOrEmpty(achievementId) || unlockedAchievementIds == null) return false;
            return unlockedAchievementIds.Contains(achievementId);
        }

        public bool Unlock(string achievementId)
        {
            if (string.IsNullOrEmpty(achievementId)) return false;
            if (unlockedAchievementIds == null) unlockedAchievementIds = new List<string>();
            if (unlockedAchievementIds.Contains(achievementId)) return false;
            unlockedAchievementIds.Add(achievementId);
            if (pendingAchievementRevealIds == null) pendingAchievementRevealIds = new List<string>();
            if (!pendingAchievementRevealIds.Contains(achievementId)) pendingAchievementRevealIds.Add(achievementId);
            if (achievementUnlockTimes == null) achievementUnlockTimes = new List<AchievementUnlockTime>();
            achievementUnlockTimes.Add(new AchievementUnlockTime { id = achievementId, utc = DateTime.UtcNow.ToString("O") });
            return true;
        }

        public bool IsAchievementRevealPending(string id)
        {
            return IsUnlocked(id) && pendingAchievementRevealIds != null && pendingAchievementRevealIds.Contains(id);
        }

        public bool MarkAchievementRevealed(string id)
        {
            return IsUnlocked(id) && pendingAchievementRevealIds != null && pendingAchievementRevealIds.Remove(id);
        }

        public string GetUnlockTime(string achievementId)
        {
            if (achievementUnlockTimes == null) return string.Empty;
            foreach (var entry in achievementUnlockTimes)
                if (entry != null && entry.id == achievementId) return entry.utc ?? string.Empty;
            return string.Empty;
        }

        public bool RecordPlayedMap(string mapId)
        {
            if (string.IsNullOrWhiteSpace(mapId)) return false;
            string trimmed = mapId.Trim();
            if (playedMapIds == null) playedMapIds = new List<string>();
            if (playedMapIds.Contains(trimmed)) return false;
            playedMapIds.Add(trimmed);
            SetCounter(AchievementMetric.UniqueMapsPlayed, playedMapIds.Count);
            return true;
        }

        public bool RecordViewedCodex(string entryId)
        {
            if (string.IsNullOrWhiteSpace(entryId)) return false;
            string trimmed = entryId.Trim();
            if (viewedCodexIds == null) viewedCodexIds = new List<string>();
            if (viewedCodexIds.Contains(trimmed)) return false;
            viewedCodexIds.Add(trimmed);
            SetCounter(AchievementMetric.CodexEntriesViewed, viewedCodexIds.Count);
            return true;
        }

        public ProgressionSaveData Clone()
        {
            var copy = new ProgressionSaveData { schemaVersion = schemaVersion };
            if (counters != null)
            {
                for (int i = 0; i < counters.Count; i++)
                {
                    var e = counters[i];
                    if (e != null) copy.counters.Add(new MetricCounterEntry { metric = e.metric, value = e.value });
                }
            }
            if (unlockedAchievementIds != null) copy.unlockedAchievementIds.AddRange(unlockedAchievementIds);
            if (pendingAchievementRevealIds != null) copy.pendingAchievementRevealIds.AddRange(pendingAchievementRevealIds);
            if (achievementUnlockTimes != null)
                foreach (var entry in achievementUnlockTimes)
                    if (entry != null) copy.achievementUnlockTimes.Add(new AchievementUnlockTime { id = entry.id, utc = entry.utc });
            if (playedMapIds != null) copy.playedMapIds.AddRange(playedMapIds);
            if (viewedCodexIds != null) copy.viewedCodexIds.AddRange(viewedCodexIds);
            return copy;
        }
    }
}
