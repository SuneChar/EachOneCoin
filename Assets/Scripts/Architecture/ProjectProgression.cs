namespace EachOneCoin
{
    // Maps project events to counters; neither producers nor the achievement evaluator
    // need to know each other's concrete implementation.
    public static class ProjectProgression
    {
        public static void RecordMatch(IProgressionSink sink, MatchOutcomeRecord record)
        {
            if (sink == null || record == null || record.IsReplay) return;
            var changes = new ProgressionChangeSet();
            changes.Add(AchievementMetric.MatchesPlayed, 1);
            if (record.Won)
            {
                changes.Add(AchievementMetric.MatchesWon, 1);
                changes.Add(record.IsLan ? AchievementMetric.LanWins : AchievementMetric.SoloWins, 1);
                if (record.Flawless) changes.Add(AchievementMetric.FlawlessWins, 1);
                if (record.Comeback) changes.Add(AchievementMetric.ComebackWins, 1);
            }
            changes.Add(AchievementMetric.CoinsCollected, record.CoinsCollected);
            changes.Maximum(AchievementMetric.MaxCoinsSingleMatch, record.CoinsCollected);
            changes.Add(AchievementMetric.CoinsStolen, record.CoinsStolen);
            changes.Add(AchievementMetric.DashHits, record.DashHits);
            changes.Add(AchievementMetric.Eliminations, record.Eliminations);
            if (record.AchievedFiveCoinsInFiveSeconds) changes.Add(AchievementMetric.CoinStreakFiveInFiveSeconds, 1);
            changes.Add(AchievementMetric.SurviveSecondsTotal, record.SurvivedSeconds);
            changes.UniqueMap(record.MapId);
            sink.Apply(changes);
        }

        public static void RecordWardrobeChange(IProgressionSink sink) => RecordCounter(sink, AchievementMetric.WardrobeChanges);
        public static void RecordReplayWatched(IProgressionSink sink) => RecordCounter(sink, AchievementMetric.ReplaysWatched);

        public static void RecordCodexEntryViewed(IProgressionSink sink, string entryId)
        {
            if (sink == null) return;
            var changes = new ProgressionChangeSet();
            changes.UniqueCodexEntry(entryId);
            sink.Apply(changes);
        }

        private static void RecordCounter(IProgressionSink sink, AchievementMetric metric)
        {
            if (sink == null) return;
            var changes = new ProgressionChangeSet();
            changes.Add(metric, 1);
            sink.Apply(changes);
        }
    }
}
