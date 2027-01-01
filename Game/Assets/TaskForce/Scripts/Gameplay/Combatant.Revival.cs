using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Combatant
    {
        internal int LifeGeneration => generation;
        internal bool IsSquadCorpse => !Enemy && roleStats.HasValue && squadMember != null &&
            !squadMember.HasExtracted && health <= 0 && !gameObject.activeSelf;

        internal bool CanRevive => IsSquadCorpse && !squadMember.IsTemporaryRescueMember && !encounter.MatchEnded &&
            navigation.TrySpawnPosition(transform.position, .2f, out var point) &&
            encounter.SameSupportFloor(transform.position, point);

        internal bool Revive(int healthPercent, Combatant source = null)
        {
            if (!CanRevive || healthPercent is <= 0 or > 100)
                return false;

            var position = transform.position;
            if (!navigation.TrySpawnPosition(position, .2f, out var point)) return false;
            transform.position = point;
            gameObject.SetActive(true);
            if (!navigation.IsReady)
            {
                gameObject.SetActive(false);
                transform.position = position;
                return false;
            }

            injuries?.Clear();
            ClearInfection();
            itemBuffs.Clear();
            ClearStimulant();
            ClearIsolatedVitalEffects();
            medicRecovery = null;
            itemRadarEnabled = machineSecondaryHealthEnabled = false;
            IsProne = false;
            health = Maximum * (double)healthPercent / 100;
            traits?.ClearLastStandBuff();
            traits?.ResetHealthThreshold();
            Energy = 0;
            double now = Time.timeAsDouble;
            shield.Reset(TrainedShieldCapacity);
            shield.Reduce(shield.Current, now);
            var armorItem = squadMember.Inventory?.At(UnitInventory.ArmorSlot);
            if (armorItem != null)
            {
                armorItem.ShieldRemaining = 0;
                armorItem.ShieldExpiresAt = 0;
            }
            generation++;
            nextHit = nextPath = nextHoldScan = 0;
            navigation.ResetStamina();
            SetOrder(Order.Stop);
            squadMember.SkillOrders?.AdvanceCooldowns(now);
            // The terrain can decay while this member is inactive and misses exposure updates.
            terrainContaminationSlow = encounter.TerrainContaminationAt(transform.position).MovementSlow;
            RefreshInventoryWalkSpeed();
            encounter.Statistics?.Revive(source?.squadMember, squadMember, encounter.StatisticsTime);
            return true;
        }

        internal bool HasRevivalReservation(SkillDefinition skill, Combatant corpse, bool includeOwnOrders)
        {
            foreach (var member in encounter.SquadCombatants)
                if (member.Alive && (member != this || includeOwnOrders) &&
                    member.squadMember?.SkillOrders?.HasReservedTreatment(skill, corpse) == true)
                    return true;
            return false;
        }

        internal bool CanReachUnitSupport(Vector3 point) => encounter.CanReachSupport(navigation, point);

        internal bool IsValidSupportTarget(Combatant target) => target != null && target.encounter == encounter &&
            !target.Enemy && target.squadMember != null && !target.squadMember.HasExtracted;
    }
}
