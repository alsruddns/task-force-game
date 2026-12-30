using System;
using System.Linq;

namespace TaskForce.Rts
{
    [Serializable]
    internal struct SilenceEventState
    {
        internal const int Threshold = 400;
        private const int CurrentVersion = 1;
        public int version;
        public bool aboveThreshold;
        public long requests;

        internal static SilenceEventState Start(long active = 0) =>
            new() { version = CurrentVersion, aboveThreshold = active > Threshold };

        internal bool Valid => version == 0 ? !aboveThreshold && requests == 0 :
            version == CurrentVersion && requests >= 0;

        internal (string DefinitionId, long Sequence)? LastRequest =>
            requests == 0 ? null : (Map01MonsterDesignCatalog.SilenceId, requests);

        internal bool Observe(long active, bool finalWave, bool hasActiveSilence)
        {
            if (active < 0) throw new ArgumentOutOfRangeException(nameof(active));
            bool crossed = !aboveThreshold && active > Threshold;
            aboveThreshold = active > Threshold;
            // A blocked crossing is consumed. Clearing the blocker alone never creates a request.
            if (!crossed || finalWave || hasActiveSilence || requests == long.MaxValue) return false;
            requests++;
            return true;
        }
    }

    public sealed partial class Encounter
    {
        private SilenceEventState silenceEvent = SilenceEventState.Start();
        internal (string DefinitionId, long Sequence)? LastSilenceEventRequest => silenceEvent.LastRequest;
        private (int Created, int Defeated) observedRoamingCounts = (-1, -1);
        private int activeHigherGradeRoaming;

        private long CountActiveForSilence()
        {
            if (Roaming == null) return 0;
            var counts = (Roaming.Created, Roaming.Defeated);
            if (counts != observedRoamingCounts)
            {
                observedRoamingCounts = counts;
                // Roaming totals include LV1. Filter only after their population changes.
                activeHigherGradeRoaming = Actors.Count(actor => actor != null && actor.Alive &&
                    actor.IsRoaming && actor.MonsterGrade >= 2);
            }
            var waves = SurvivalWaves.Active;
            return (long)waves.level2 + waves.level3 + waves.level4 + activeHigherGradeRoaming;
        }

        private void ObserveSilenceEvent()
        {
            if (SurvivalWaves == null || Roaming == null) return;
            long active = CountActiveForSilence();
            bool finalWave = SurvivalWaves.Wave == SurvivalWaves.WaveCount;
            bool hasActiveSilence = !silenceEvent.aboveThreshold && active > SilenceEventState.Threshold &&
                Actors.Any(actor => actor != null && actor.Alive && actor.Monster?.Id == Map01MonsterDesignCatalog.SilenceId);
            silenceEvent.Observe(active, finalWave, hasActiveSilence);
        }

        private void RestoreSilenceEvent(SilenceEventState saved)
        {
            // Saves before this field have no recorded crossing. Use the restored population as their baseline.
            silenceEvent = saved.version == 0 ? SilenceEventState.Start(CountActiveForSilence()) : saved;
        }
    }
}
