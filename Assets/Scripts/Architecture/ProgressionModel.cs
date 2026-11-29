using System;
using System.Collections.Generic;
using QFramework;

namespace EachOneCoin
{
    public sealed class ProgressionModel : AbstractModel
    {
        private ProgressionSaveData data = new ProgressionSaveData();
        private readonly List<AchievementRuleSpec> rules = new List<AchievementRuleSpec>();

        public event Action Changed;
        public event Action<string> AchievementUnlocked;

        public ProgressionSaveData Data => data;
        public IReadOnlyList<AchievementRuleSpec> Rules => rules;
        public bool IsLoaded { get; private set; }

        protected override void OnInit()
        {
            data = new ProgressionSaveData();
            rules.Clear();
            IsLoaded = false;
        }

        public void SetRules(IReadOnlyList<AchievementRuleSpec> ruleSpecs)
        {
            rules.Clear();
            if (ruleSpecs != null)
            {
                for (int i = 0; i < ruleSpecs.Count; i++)
                {
                    var spec = ruleSpecs[i];
                    if (spec != null && !string.IsNullOrEmpty(spec.id))
                    {
                        rules.Add(spec);
                    }
                }
            }
        }

        public void LoadData(ProgressionSaveData loaded)
        {
            data = loaded != null ? loaded.Clone() : new ProgressionSaveData();
            IsLoaded = true;
            Changed?.Invoke();
        }

        public void ResetAll()
        {
            data = new ProgressionSaveData();
            IsLoaded = true;
            Changed?.Invoke();
        }

        public int GetMetricValue(AchievementMetric metric)
        {
            return data != null ? data.GetCounter(metric) : 0;
        }

        public bool IsAchievementUnlocked(string achievementId)
        {
            return data != null && data.IsUnlocked(achievementId);
        }

        public int UnlockedCount => data != null && data.unlockedAchievementIds != null ? data.unlockedAchievementIds.Count : 0;

        internal void NotifyChanged()
        {
            Changed?.Invoke();
        }

        internal void NotifyAchievementUnlocked(string achievementId)
        {
            AchievementUnlocked?.Invoke(achievementId);
        }

        protected override void OnDeinit()
        {
            data = new ProgressionSaveData();
            rules.Clear();
            IsLoaded = false;
            Changed = null;
            AchievementUnlocked = null;
        }
    }
}
