using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Combatant
    {
        private bool resonanceRequested;

        internal bool ResonanceEnabled => resonanceRequested && Energy > 0 && CanReceiveMatchEffects;
        internal bool CanToggleResonance => CanUseIsolatedVitalSkill(MatchCoreRules.EnergySpecialistId) &&
            ClassRank(GrowthSkill.W) > 0 && (ResonanceEnabled || Energy > 0);
        internal double ResonanceFraction => SkillCatalog.Resonance.FractionAt(ClassRank(GrowthSkill.Training));

        internal bool TryToggleResonance()
        {
            if (!CanToggleResonance) return false;
            resonanceRequested = !resonanceRequested;
            return true;
        }

        internal void ConsumeResonanceResult(HealthEffectResult result, Guid creatureId, Vector3 point)
        {
            if (result.EventId == Guid.Empty || result.IsSecondary || result.Blocked || result.IsPeriodic ||
                result.Classification.Source != GameDamageSource.BasicAttack ||
                result.SourceEntityId != squadMember?.UnitId) return;
            ApplyResonanceHealthResult(creatureId, point, -result.HealthDelta, result.EventId);
        }

        private void ApplyResonanceHealthResult(Guid primaryId, Vector3 primaryPoint, double healthLoss,
            Guid? primaryEventId = null)
        {
            if (!ResonanceEnabled || !CanUseIsolatedVitalSkill(MatchCoreRules.EnergySpecialistId) ||
                ActiveSkillSuppressed || Time.timeScale <= 0 || primaryId == Guid.Empty ||
                !double.IsFinite(healthLoss) || healthLoss <= 0 ||
                !ClassSkills.IsolatedSupportSkill(ClassRole, GrowthSkill.W).TryRank(progression, out var rank)) return;

            var visited = new HashSet<Guid> { primaryId };
            float radius = SkillCatalog.Resonance.radius;
            double amount = healthLoss * ResonanceFraction;
            var point = primaryPoint;
            var classification = new GameDamageClassification(GameDamageType.Energy, GameDamageSource.Skill);
            for (int hop = 0; hop < rank.AreaEventCount; hop++)
            {
                var next = FindResonanceNeighbor(point, radius, visited);
                if (next == null) break;
                visited.Add(next.WorldEntityId);
                point = next.transform.position;
                double before = next.Health;
                next.ReceiveDirectHealthDamage(amount, origin: MatchDamageOrigin.Status, classification: classification);
                if (primaryEventId.HasValue)
                    encounter.PublishHealthEffectResult(squadMember.UnitId, next.WorldEntityId.ToString("N"),
                        ClassSkills.ResonanceId, classification, next.Health - before,
                        primaryEventId: primaryEventId, activationId: primaryEventId);
            }
        }

        private Combatant FindResonanceNeighbor(Vector3 point, float radius, HashSet<Guid> visited)
        {
            var origin = MapRoute.Flat(point);
            float nearestDistance = radius * radius;
            Combatant nearest = null;
            foreach (var creature in encounter.Actors)
            {
                if (!IsValidMonsterStatusTarget(creature) || creature.IsBuriedAbyssWorm ||
                    creature.WorldEntityId == Guid.Empty || visited.Contains(creature.WorldEntityId)) continue;
                var position = creature.transform.position;
                float distance = (MapRoute.Flat(position) - origin).sqrMagnitude;
                // For equal distances, keep the first creature in encounter order.
                if (distance > nearestDistance || (nearest != null && distance == nearestDistance) ||
                    !encounter.SameSupportFloor(point, position)) continue;
                nearest = creature;
                nearestDistance = distance;
            }
            return nearest;
        }
    }
}
