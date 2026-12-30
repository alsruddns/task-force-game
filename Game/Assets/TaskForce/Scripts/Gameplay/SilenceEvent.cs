using System;
using System.Linq;
using UnityEngine;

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

    [Serializable]
    internal struct SilenceAuraMarker
    {
        internal const float Radius = 150f;
        public bool active;
        public Vector3 center;

        internal bool Valid => active ? CheckpointNumber.Vector(center) : center.Equals(Vector3.zero);

        internal bool Covers(Vector3 point) => active && (point - center).sqrMagnitude <= Radius * Radius;
    }

    public sealed partial class Encounter
    {
        private SilenceEventState silenceEvent = SilenceEventState.Start();
        private SilenceAuraMarker silenceAura;

        internal bool ActiveSkillSuppressedAt(Vector3 point) => silenceAura.Covers(point);

        internal bool SetSilenceAuraMarker(Vector3? center)
        {
            var marker = center.HasValue ? new SilenceAuraMarker { active = true, center = center.Value } : default;
            if (!ValidSilenceAura(marker)) return false;
            silenceAura = marker;
            return true;
        }

        private bool ValidSilenceAura(SilenceAuraMarker marker) => marker.Valid &&
            (!marker.active || (supportMap != null && supportMap.Bounds.Contains(new Vector2(marker.center.x, marker.center.z))));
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
