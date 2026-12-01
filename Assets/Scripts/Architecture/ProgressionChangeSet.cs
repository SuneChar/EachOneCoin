using System.Collections.Generic;

namespace EachOneCoin
{
    public interface IProgressionSink
    {
        void Apply(ProgressionChangeSet changes);
    }

    public enum ProgressionChangeKind { Add, Maximum, UniqueMap, UniqueCodexEntry }

    public struct ProgressionChange
    {
        public ProgressionChangeKind Kind;
        public AchievementMetric Metric;
        public int Value;
        public string Key;
    }

    // A batch is evaluated and saved once, even when an action updates several metrics.
    public sealed class ProgressionChangeSet
    {
        private readonly List<ProgressionChange> changes = new List<ProgressionChange>();
        public IReadOnlyList<ProgressionChange> Changes => changes;

        public void Add(AchievementMetric metric, int amount)
        {
            if (amount > 0) changes.Add(new ProgressionChange { Kind = ProgressionChangeKind.Add, Metric = metric, Value = amount });
        }

        public void Maximum(AchievementMetric metric, int value)
        {
            if (value > 0) changes.Add(new ProgressionChange { Kind = ProgressionChangeKind.Maximum, Metric = metric, Value = value });
        }

        public void UniqueMap(string id)
        {
            if (!string.IsNullOrWhiteSpace(id)) changes.Add(new ProgressionChange { Kind = ProgressionChangeKind.UniqueMap, Key = id });
        }

        public void UniqueCodexEntry(string id)
        {
            if (!string.IsNullOrWhiteSpace(id)) changes.Add(new ProgressionChange { Kind = ProgressionChangeKind.UniqueCodexEntry, Key = id });
        }
    }
}
