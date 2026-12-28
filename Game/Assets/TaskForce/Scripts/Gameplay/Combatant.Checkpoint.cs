using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Combatant
    {
        internal SquadMemberCheckpoint CaptureSquadMember(int fallbackId, int floor, double now)
        {
            var member = squadMember.DeploymentMember;
            var state = new SquadMemberCheckpoint
            {
                memberId = member?.Id ?? fallbackId, unitId = squadMember.UnitId,
                role = ClassRole, name = squadMember.name, label = member?.RoleLabel ?? squadMember.name,
                rank = member?.BaseRank ?? Rank.Unspecified, leader = squadMember.IsLeader,
                life = squadMember.HasExtracted ? SquadLife.Extracted : health > 0 ? SquadLife.Active : SquadLife.Dead,
                floor = floor, position = transform.position, facing = transform.eulerAngles, generation = generation,
                order = Current, hasDestination = navigation.HasDestination, destination = navigation.Destination,
                targetUnit = Target?.squadMember?.UnitId, targetGeneration = Target != null ? targetGeneration : 0,
                worldTarget = Target != null && Target.squadMember == null, targetPoint = Target != null ? Target.transform.position : default,
                health = Math.Max(0, health), energy = Energy, shield = Shield, maximumHealth = Maximum,
                maximumEnergy = MaximumEnergy, maximumShield = MaximumShield, shieldDelay = shield.CaptureDelay(now),
                externalHealth = externalHealth, externalEnergy = externalEnergy,
                stamina = navigation.CheckpointStamina, staminaCapacity = navigation.StaminaCapacity, sprint = navigation.SprintRequested,
                prone = IsProne, itemRadar = itemRadarEnabled, stealth = stealthRequested,
                stealthRecovery = CheckpointNumber.Remaining(lastReconAttack + ClassSkills.ReconStealthRecoverySeconds, now),
                attackRemaining = CheckpointNumber.Remaining(nextHit, now),
                progress = progression.CaptureProgress(), plan = squadMember.AutoGrowth.Plan.Copy(),
                spentAp = squadMember.AutoGrowth.CaptureSpent(false), spentSp = squadMember.AutoGrowth.CaptureSpent(true),
                traits = traits.CaptureTraits(now), skills = squadMember.SkillOrders.CaptureRecharges(now),
                deferred = squadMember.SkillOrders.CaptureDeferred(now),
                injuries = injuries.CaptureInjuries(now), effects = CaptureSquadEffects(now),
                magazineAction = CurrentMagazineAction, magazineItem = magazineActionItem?.InstanceId.ToString("N"),
                magazineCapacity = CurrentMagazineAction == MagazineAction.None ? 0 : magazineActionCapacity,
                magazineRemaining = MagazineActionSeconds(now),
                inventory = squadMember.Inventory.CaptureInventory(now)
            };
            infection.Capture(state, now);
            return state;
        }

        private TimedSquadEffect[] CaptureSquadEffects(double now)
        {
            var result = new List<TimedSquadEffect>();
            Add("stimulant", stimulantUntil, stimulant.MovementBonus, stimulant.IntervalReduction);
            Add("radio-network", radioNetworkUntil, radioNetworkReduction);
            Add("firepower", firepowerUntil, firepowerBonus);
            Add("suppression", suppressionUntil, suppression);
            foreach (var entry in itemBuffs)
                result.Add(new TimedSquadEffect { id = "item:" + entry.Key,
                    remaining = CheckpointNumber.Remaining(entry.Value.Until, now), magnitude = entry.Value.Value });
            return result.ToArray();

            void Add(string id, double until, float magnitude, float secondary = 0)
            {
                if (until > now) result.Add(new TimedSquadEffect { id = id, remaining = until - now, magnitude = magnitude, secondary = secondary });
            }
        }
    }
}
