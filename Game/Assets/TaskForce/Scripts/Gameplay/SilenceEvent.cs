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

    [Serializable]
    internal struct SilenceEntityCheckpoint
    {
        public string id, definition;
        public long sequence;
        public int floor;
        public Vector3 position;

        internal bool Present => !string.IsNullOrEmpty(id);
        internal bool Valid => Present
            ? definition == Map01MonsterDesignCatalog.SilenceId && sequence > 0 && floor > 0 && CheckpointNumber.Vector(position)
            : string.IsNullOrEmpty(definition) && sequence == 0 && floor == 0 && position.Equals(Vector3.zero);
    }

    public sealed partial class Encounter
    {
        private SilenceEventState silenceEvent = SilenceEventState.Start();
        private SilenceAuraMarker silenceAura;
        private GameObject silenceEntity;
        private Guid silenceEntityId;
        private long silenceEntitySequence;
        internal Transform SilenceEntity => silenceEntity != null ? silenceEntity.transform : null;
        internal Guid SilenceEntityId => silenceEntity != null ? silenceEntityId : Guid.Empty;

        internal bool ActiveSkillSuppressedAt(Vector3 point)
        {
            if (silenceEntity == null) return silenceAura.Covers(point);
            return silenceEntity.activeInHierarchy &&
                new SilenceAuraMarker { active = true, center = silenceEntity.transform.position }.Covers(point);
        }

        internal bool SetSilenceAuraMarker(Vector3? center)
        {
            if (silenceEntity != null) return false;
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

        internal long CountActiveForSilence()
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
            return (long)waves.level2 + waves.level3 + waves.level4 + activeHigherGradeRoaming + CreatureLives.ActiveHiveSummons;
        }

        private void ObserveSilenceEvent()
        {
            if (SurvivalWaves == null || Roaming == null) return;
            ObserveSilencePopulation(CountActiveForSilence(), SurvivalWaves.Wave == SurvivalWaves.WaveCount);
        }

        internal void ObserveSilencePopulation(long active, bool finalWave)
        {
            if (MatchEnded || !silenceEvent.Observe(active, finalWave, hasActiveSilence: silenceEntity != null)) return;
            // Use existing authored ground anchors without enqueuing a regular wave or creating a combat actor.
            if (supportMap == null) return;
            foreach (var anchor in supportMap.wavePoints)
            {
                if (!supportMap.Bounds.Contains(MapRoute.Flat(anchor)) || !MapRoute.TryGround(anchor, out var point) ||
                    !supportMap.Bounds.Contains(MapRoute.Flat(point))) continue;
                CreateSilenceEntity(Guid.NewGuid(), silenceEvent.requests, point);
                break;
            }
        }

        private void CreateSilenceEntity(Guid id, long sequence, Vector3 point)
        {
            var design = Map01MonsterDesignCatalog.Silence;
            silenceEntity = NeutralCreaturePlacement.CreateMarker(transform, design.DisplayName, point, design);
            silenceEntityId = id;
            silenceEntitySequence = sequence;
            silenceAura = default;
        }

        internal bool RemoveSilenceEntity(Guid id)
        {
            if (silenceEntity == null || id != silenceEntityId) return false;
            silenceEntity.SetActive(false);
            Destroy(silenceEntity);
            silenceEntity = null;
            silenceEntityId = Guid.Empty;
            silenceEntitySequence = 0;
            return true;
        }

        private SilenceEntityCheckpoint CaptureSilenceEntity()
        {
            if (silenceEntity == null) return default;
            var position = silenceEntity.transform.position;
            return new SilenceEntityCheckpoint
            {
                id = silenceEntityId.ToString("N"), definition = Map01MonsterDesignCatalog.SilenceId,
                sequence = silenceEntitySequence, position = position, floor = CheckpointFloor(position)
            };
        }

        private void RestoreSilenceEntity(SilenceEntityCheckpoint saved)
        {
            if (saved.Present) CreateSilenceEntity(Guid.ParseExact(saved.id, "N"), saved.sequence, saved.position);
        }

        private void RestoreSilenceEvent(SilenceEventState saved)
        {
            // Saves before this field have no recorded crossing. Use the restored population as their baseline.
            silenceEvent = saved.version == 0 ? SilenceEventState.Start(CountActiveForSilence()) : saved;
        }
    }
}
