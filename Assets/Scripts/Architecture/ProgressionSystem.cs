using System.Collections.Generic;
using QFramework;

namespace EachOneCoin
{
    public sealed class ProgressionSystem : AbstractSystem, IProgressionSink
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

        public void Apply(ProgressionChangeSet changes)
        {
            if (changes == null) return;
            var data = model.Data;
            bool changed = false;
            foreach (var change in changes.Changes)
            {
                switch (change.Kind)
                {
                    case ProgressionChangeKind.Add:
                        if (change.Value > 0) { data.AddCounter(change.Metric, change.Value); changed = true; }
                        break;
                    case ProgressionChangeKind.Maximum:
                        if (change.Value > data.GetCounter(change.Metric)) { data.MaxCounter(change.Metric, change.Value); changed = true; }
                        break;
                    case ProgressionChangeKind.UniqueMap:
                        changed |= data.RecordPlayedMap(change.Key);
                        break;
                    case ProgressionChangeKind.UniqueCodexEntry:
                        changed |= data.RecordViewedCodex(change.Key);
                        break;
                }
            }
            if (!changed) return;
            EvaluateUnlocks(saveIfChanged: false);
            PersistAndNotify();
        }

        public void MarkAchievementRevealed(string achievementId)
        {
            if (model.Data.MarkAchievementRevealed(achievementId)) PersistAndNotify();
        }

        public void ClearAllProgress()
        {
            TryClearAllProgress(out _);
        }

        public bool TryClearAllProgress(out string error)
        {
            if (storage == null) { error = "成就存档尚未初始化，请返回主菜单后重试。"; return false; }
            try
            {
                if (!storage.TryClear(out error)) return false;
            }
            catch (System.Exception)
            {
                error = "清除成就存档时发生错误，请重试。";
                return false;
            }
            model.ResetAll();
            return true;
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
