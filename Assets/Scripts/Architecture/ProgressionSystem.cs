using System.Collections.Generic;
using QFramework;

namespace EachOneCoin
{
    public sealed class ProgressionSystem : AbstractSystem
    {
        private ProgressionModel model;
        private IProgressionStorage storage;

        protected override void OnInit()
        {
            model = this.GetModel<ProgressionModel>();
        }

        public void Configure(IProgressionStorage progressionStorage, IReadOnlyList<AchievementRuleSpec> rules)
        {
            storage = progressionStorage;
            if (rules != null)
            {
                model.SetRules(rules);
            }

            if (storage != null && storage.TryLoad(out var loaded))
            {
                model.LoadData(loaded);
            }
            else if (!model.IsLoaded)
            {
                model.LoadData(new ProgressionSaveData());
            }

            EvaluateUnlocks(saveIfChanged: true);
        }

        public void RecordMatchOutcome(MatchOutcomeRecord record)
        {
            if (record == null) return;
            // 回放对局不计入任何成就或生涯统计
            if (record.IsReplay) return;

            var data = model.Data;
            data.AddCounter(AchievementMetric.MatchesPlayed, 1);
            if (record.Won)
            {
                data.AddCounter(AchievementMetric.MatchesWon, 1);
                data.AddCounter(record.IsLan ? AchievementMetric.LanWins : AchievementMetric.SoloWins, 1);
                if (record.Flawless) data.AddCounter(AchievementMetric.FlawlessWins, 1);
                if (record.Comeback) data.AddCounter(AchievementMetric.ComebackWins, 1);
            }

            if (record.CoinsCollected > 0)
            {
                data.AddCounter(AchievementMetric.CoinsCollected, record.CoinsCollected);
                data.MaxCounter(AchievementMetric.MaxCoinsSingleMatch, record.CoinsCollected);
            }
            if (record.CoinsStolen > 0) data.AddCounter(AchievementMetric.CoinsStolen, record.CoinsStolen);
            if (record.DashHits > 0) data.AddCounter(AchievementMetric.DashHits, record.DashHits);
            if (record.Eliminations > 0) data.AddCounter(AchievementMetric.Eliminations, record.Eliminations);
            if (record.AchievedFiveCoinsInFiveSeconds) data.AddCounter(AchievementMetric.CoinStreakFiveInFiveSeconds, 1);
            if (record.SurvivedSeconds > 0) data.AddCounter(AchievementMetric.SurviveSecondsTotal, record.SurvivedSeconds);
            if (!string.IsNullOrWhiteSpace(record.MapId)) data.RecordPlayedMap(record.MapId);

            EvaluateUnlocks(saveIfChanged: false);
            PersistAndNotify();
        }

        public void RecordWardrobeChange()
        {
            model.Data.AddCounter(AchievementMetric.WardrobeChanges, 1);
            EvaluateUnlocks(saveIfChanged: false);
            PersistAndNotify();
        }

        public void RecordReplayWatched()
        {
            model.Data.AddCounter(AchievementMetric.ReplaysWatched, 1);
            EvaluateUnlocks(saveIfChanged: false);
            PersistAndNotify();
        }

        public void RecordCodexEntryViewed(string entryId)
        {
            if (!model.Data.RecordViewedCodex(entryId)) return;
            EvaluateUnlocks(saveIfChanged: false);
            PersistAndNotify();
        }

        public void ClearAllProgress()
        {
            storage?.Clear();
            model.ResetAll();
        }

        private void EvaluateUnlocks(bool saveIfChanged)
        {
            var data = model.Data;
            var rules = model.Rules;
            bool anyUnlocked = false;
            for (int i = 0; i < rules.Count; i++)
            {
                var rule = rules[i];
                if (rule == null || string.IsNullOrEmpty(rule.id)) continue;
                if (data.IsUnlocked(rule.id)) continue;
                int current = data.GetCounter(rule.metric);
                int target = rule.target < 1 ? 1 : rule.target;
                if (current >= target && data.Unlock(rule.id))
                {
                    anyUnlocked = true;
                    model.NotifyAchievementUnlocked(rule.id);
                }
            }

            if (anyUnlocked && saveIfChanged)
            {
                PersistAndNotify();
            }
        }

        private void PersistAndNotify()
        {
            storage?.Save(model.Data);
            model.NotifyChanged();
        }

        protected override void OnDeinit()
        {
            storage = null;
            model = null;
        }
    }
}
