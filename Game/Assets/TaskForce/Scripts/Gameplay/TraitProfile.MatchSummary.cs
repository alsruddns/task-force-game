namespace TaskForce.Rts
{
    internal readonly struct DifficultyResults
    {
        internal readonly int All, Partial, Failed;

        internal DifficultyResults(int all, int partial, int failed)
        {
            All = all;
            Partial = partial;
            Failed = failed;
        }

        internal DifficultyResults With(EvacuationOutcome outcome) => outcome switch
        {
            EvacuationOutcome.All => new DifficultyResults(All + 1, Partial, Failed),
            EvacuationOutcome.Partial => new DifficultyResults(All, Partial + 1, Failed),
            EvacuationOutcome.Failed => new DifficultyResults(All, Partial, Failed + 1),
            _ => this
        };
    }

    internal sealed partial class TraitProfile
    {
        internal DifficultyResults[] Map01DifficultyResults()
        {
            var rows = new DifficultyResults[(int)WeatherDifficulty.Impossible + 1];
            foreach (var entry in history)
            {
                var match = entry.match;
                if (match.map != SurvivalMatchRecord.MapId) continue;
                int index = (int)match.difficulty;
                rows[index] = rows[index].With(match.outcome);
            }
            return rows;
        }
    }
}
