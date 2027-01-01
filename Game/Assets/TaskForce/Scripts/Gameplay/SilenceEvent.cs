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
        private Combatant silenceActor;
        private bool HasLiveSilence => silenceActor != null && silenceActor.Alive;
        internal Transform SilenceEntity => HasLiveSilence ? silenceActor.transform : null;
        internal Guid SilenceEntityId => HasLiveSilence ? silenceActor.WorldEntityId : Guid.Empty;

        internal bool ActiveSkillSuppressedAt(Vector3 point)
        {
            if (!HasLiveSilence) return silenceAura.Covers(point);
            return new SilenceAuraMarker { active = true, center = silenceActor.transform.position }.Covers(point);
        }

        internal bool SetSilenceAuraMarker(Vector3? center)
        {
            if (HasLiveSilence) return false;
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
            return (long)waves.level2 + waves.level3 + waves.level4 + activeHigherGradeRoaming +
                CreatureLives.ActiveHiveSummons + (HasLiveSilence ? 1 : 0);
        }

        private void RearmSilenceBeforePopulationGrowth()
        {
            // A defeat can lower the count between ticks. Sample it before the next spawn batch can hide that drop.
            if (silenceEvent.aboveThreshold && SurvivalWaves != null && Roaming != null &&
                CountActiveForSilence() <= SilenceEventState.Threshold)
                silenceEvent.aboveThreshold = false;
        }

        private void ObserveSilenceEvent()
        {
            if (SurvivalWaves == null || Roaming == null) return;
            ObserveSilencePopulation(CountActiveForSilence(), SurvivalWaves.Wave == SurvivalWaves.WaveCount);
        }

        internal void ObserveSilencePopulation(long active, bool finalWave)
        {
            if (MatchEnded || !silenceEvent.Observe(active, finalWave, hasActiveSilence: HasLiveSilence)) return;
            // Reuse the existing event anchors and ground factory without consuming a regular wave slot.
            if (supportMap == null) return;
            foreach (var anchor in supportMap.wavePoints)
            {
                if (!supportMap.Bounds.Contains(MapRoute.Flat(anchor)) || !MapRoute.TryGround(anchor, out var point) ||
                    !TryResolveSpawnPoint(point, out var resolved) ||
                    !supportMap.Bounds.Contains(MapRoute.Flat(resolved))) continue;
                var creature = SpawnResolved(resolved, monster: MonsterDefinition.SilenceEventCreature, specialEvent: true);
                if (creature != null) RegisterSilenceActor(creature, silenceEvent.requests);
                break;
            }
        }

        private bool RegisterSilenceActor(Combatant actor, long sequence)
        {
            if (HasLiveSilence || actor.Monster?.CanSpawnSpecialEvent != true || sequence <= 0 ||
                !CreatureLives.TryRegister(actor.WorldEntityId, actor.MonsterGrade, actor.CurrentHealth, MonsterSpawnSource.SilenceEvent))
                return false;

            actor.SilenceEventSequence = sequence;
            silenceActor = actor;
            silenceAura = default;
            return true;
        }

        internal bool RemoveSilenceEntity(Guid id)
        {
            if (!HasLiveSilence || id != silenceActor.WorldEntityId) return false;
            var creature = silenceActor;
            creature.gameObject.SetActive(false);
            Recycle(creature);
            return true;
        }

        private static MonsterCheckpoint SilenceMonsterCheckpoint(SilenceEntityCheckpoint marker)
        {
            var definition = MonsterDefinition.SilenceEventCreature;
            return new MonsterCheckpoint
            {
                id = marker.id, definition = definition.Id, silenceSequence = marker.sequence,
                source = MonsterSpawnSource.SilenceEvent, usesCatalog = true,
                habitat = definition.Habitat, floor = marker.floor, position = marker.position,
                generation = 1, grade = definition.Grade, order = Order.Stop,
                health = definition.Health, maximum = definition.Health
            };
        }


        private void RestoreSilenceEvent(SilenceEventState saved)
        {
            // Saves before this field have no recorded crossing. Use the restored population as their baseline.
            silenceEvent = saved.version == 0 ? SilenceEventState.Start(CountActiveForSilence()) : saved;
        }
    }
}
