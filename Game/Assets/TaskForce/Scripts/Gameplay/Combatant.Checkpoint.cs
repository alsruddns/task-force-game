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
            int savedMaximumHealth = MaximumWithHealthEnhancement(ReadItemEffect(ItemEffect.HealthUp, now).Bonus);
            // Ordinary travel can keep its destination after the agent settles at the endpoint.
            bool arrived = OrdinaryTravelInProgress && squadMember.SkillOrders.Pending == 0 &&
                navigation.PathFinished(out bool reached) && reached && navigation.Agent.velocity.sqrMagnitude == 0;
            var state = new SquadMemberCheckpoint
            {
                balanceRevision = SquadMemberCheckpoint.CurrentBalanceRevision,
                baseRoleHealth = roleStats.GetValueOrDefault().Health,
                baseRoleEnergy = roleStats.GetValueOrDefault().Energy,
                baseRoleMove = roleStats.GetValueOrDefault().MoveStat,
                memberId = member?.Id ?? fallbackId, unitId = squadMember.UnitId,
                role = ClassRole, name = squadMember.name, label = member?.RoleLabel ?? squadMember.name,
                rank = member?.BaseRank ?? Rank.Unspecified, leader = squadMember.IsLeader,
                autoMedicalSkills = squadMember.AutoMedicalSkills, autoMedicalReserve = squadMember.AutoMedicalReserve,
                automaticRecoveryItems = squadMember.AutomaticRecoveryItems,
                automaticPickup = squadMember.AutomaticPickup,
                automaticFacilityRepair = squadMember.AutomaticFacilityRepair,
                life = squadMember.HasExtracted ? SquadLife.Extracted : health > 0 ? SquadLife.Active : SquadLife.Dead,
                floor = floor, position = transform.position, facing = transform.eulerAngles, generation = generation,
                order = arrived ? Order.Stop : Current, explicitlyStopped = explicitlyStopped,
                hasDestination = !arrived && navigation.HasDestination,
                destination = arrived ? default : navigation.Destination,
                automaticPickupTravel = !arrived && navigation.AutomaticPickupTravel,
                targetUnit = Target?.squadMember?.UnitId, targetGeneration = Target != null ? targetGeneration : 0,
                worldTargetId = Target?.Enemy == true ? Target.WorldEntityId.ToString("N") : null,
                worldTarget = Target != null && Target.squadMember == null, targetPoint = Target != null ? Target.transform.position : default,
                health = Math.Clamp(health, 0, savedMaximumHealth), energy = Energy, shield = Shield, maximumHealth = savedMaximumHealth,
                maximumEnergy = MaximumEnergy, maximumShield = MaximumShield, shieldDelay = shield.CaptureDelay(now),
                externalHealth = externalHealth, externalEnergy = externalEnergy,
                resonance = ResonanceEnabled,
                grenadierAcceleration = GrenadierAccelerationAt(now),
                mortarRecovery = MortarRecoveryAt(now),
                marksmanFocus = MarksmanFocusAt(now),
                marksmanAura = CanReceiveMatchEffects ? marksmanAura.Capture(marksmanAuraWindow, now) : default,
                plasmaShield = PlasmaShieldAt(now), plasmaRemaining = plasmaWindow.Remaining(now),
                plasmaTuning = plasmaWindow.IsActive(now) ? plasmaTuning : default,
                supplyShare = SupplyShareEnabled ? supplyShare.Capture(now) : default,
                bioRecoveryRate = bioRecoveryWindow.IsActive(now) ? bioRecoveryRate : 0,
                bioRecoveryRemaining = bioRecoveryWindow.Remaining(now),
                bioRecoveryDuration = bioRecoveryWindow.IsActive(now) ? bioRecoveryDuration : 0,
                bioProtection = BioProtectionActive, bioProtectionTuning = ActiveBioProtection,
                gameActionLockRemaining = CanReceiveMatchEffects ? GameActionLockRemaining(now) : 0,
                closeContactRemaining = CanReceiveMatchEffects ? CheckpointNumber.Remaining(closeContactReadyAt, now) : 0,
                stamina = navigation.CheckpointStamina, staminaCapacity = navigation.StaminaCapacity, sprint = navigation.SprintRequested,
                runStamina = navigation.CheckpointRunStamina,
                prone = IsProne, itemRadar = itemRadarEnabled, stealth = stealthRequested,
                ghillieRecovery = Math.Min(ClassSkills.SniperGhillieRecoverySeconds, GhillieRecoveryRemaining(now)),
                machineSecondaryHealth = MachineSecondaryHealthActive, marksmanRearEffect = MarksmanRearEffectActive,
                sniperMode = SniperMode,
                generalJumpRemaining = navigation.GeneralJumpRemaining(now),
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
                inventory = squadMember.Inventory.CaptureInventory(now),
                startingItemRecords = squadMember.Inventory.DevelopmentStartingItem is { } record ? new[] { record.CaptureItem(now) } : null
            };
            infection.Capture(state, now);
            return state;
        }

        internal bool RestoreSquadState(RestoredSquadMember restored, double now)
        {
            var saved = restored.State;
            var position = saved.position;
            if (saved.life == SquadLife.Active)
            {
                if (!navigation.TrySpawnPosition(position, .2f, out var landing) ||
                    !encounter.SameSupportFloor(position, landing) || !agent.Warp(landing)) return false;
                position = landing;
            }
            else gameObject.SetActive(false);
            transform.SetPositionAndRotation(position, Quaternion.Euler(saved.facing));
            if (restored.RoleBaseline is { } baseline) roleStats = baseline;
            squadMember.SetSightFloor(saved.floor);
            squadMember.HasExtracted = saved.life == SquadLife.Extracted;
            squadMember.AutoMedicalSkills = saved.autoMedicalSkills;
            squadMember.AutoMedicalReserve = saved.autoMedicalReserve;
            squadMember.AutomaticFacilityRepair = saved.automaticFacilityRepair;
            squadMember.AutomaticRecoveryItems = saved.automaticRecoveryItems;
            squadMember.AutomaticPickup = saved.automaticPickup;
            health = saved.health;
            Energy = saved.energy;
            plasmaShield = saved.plasmaShield;
            RestoreMarksmanBonuses(saved, now);
            resonanceRequested = saved.resonance;
            mortarRecovery = saved.mortarRecovery;
            mortarRecoveryWindow = SupportEffectWindow.Restore(now, mortarRecovery.remaining);
            mortarRecoveryObservedAt = now;
            grenadierAcceleration = saved.grenadierAcceleration;
            grenadierAccelerationWindow = SupportEffectWindow.Restore(now, grenadierAcceleration.remaining);
            plasmaWindow = SupportEffectWindow.Restore(now, saved.plasmaRemaining);
            plasmaTuning = saved.plasmaRemaining > 0 ? SavedPlasmaTuning(saved, ClassRank(GrowthSkill.W)) : default;
            bioRecoveryRate = saved.bioRecoveryRate;
            bioRecoveryDuration = saved.bioRecoveryDuration == 0 ? ClassSkills.LegacyBioRecoveryDuration : saved.bioRecoveryDuration;
            bioRecoveryWindow = SupportEffectWindow.Restore(now, saved.bioRecoveryRemaining);
            ActiveBioProtection = BioProtectionTuning.Restore(saved.bioProtection, saved.bioProtectionTuning, ClassRank(GrowthSkill.E));
            supplyShare = SupplyShareTimer.Restore(saved.supplyShare, now);
            gameActionLockUntil = CheckpointNumber.Deadline(saved.gameActionLockRemaining, now);
            closeContactReadyAt = CheckpointNumber.Deadline(saved.closeContactRemaining, now);
            shield = restored.Shield;
            traits = restored.Traits;
            ApplyTraitProgressionBonuses();
            injuries = restored.Injuries;
            infection = restored.Infection;
            wasInfected = IsInfected;
            externalHealth = saved.externalHealth;
            externalEnergy = saved.externalEnergy;
            generation = saved.generation;
            IsProne = saved.prone;
            ghillieRecovery = SupportEffectWindow.Restore(now, saved.ghillieRecovery);
            itemRadarEnabled = saved.itemRadar;
            stealthRequested = saved.stealth;
            machineSecondaryHealthEnabled = saved.machineSecondaryHealth && CanEnableMachineSecondaryHealth;
            marksmanRearEffectRequested = saved.marksmanRearEffect && CanEnableMarksmanRearEffect;
            SniperMode = saved.sniperMode;
            lastReconAttack = now + saved.stealthRecovery - ClassSkills.ReconStealthRecoverySeconds;
            nextHit = (float)(now + saved.attackRemaining);
            Current = saved.order;
            explicitlyStopped = saved.explicitlyStopped;
            CurrentMagazineAction = saved.magazineAction;
            magazineActionItem = saved.magazineAction == MagazineAction.None ? null : PrimaryItem;
            magazineActionCapacity = saved.magazineCapacity;
            magazineActionEndsAt = now + saved.magazineRemaining;
            foreach (var effect in saved.effects)
            {
                double until = now + effect.remaining;
                int medicIndex = MedicRecoveryEffect.IndexOf(effect.id);
                if (medicIndex >= 0)
                {
                    medicRecovery ??= new MedicRecoveryEffect[GrowthInvestment.Limit];
                    medicRecovery[medicIndex] = new MedicRecoveryEffect(until, effect.MedicTuning(medicIndex), effect.recoverySourceUnitId);
                    continue;
                }
                switch (effect.id)
                {
                    case "stimulant":
                        stimulant = new SkillRankData(0, 0, movementBonus: effect.magnitude, intervalReduction: effect.secondary);
                        stimulantWindow = new SupportEffectWindow(until);
                        break;
                    case "radio-network": radioNetworkReduction = effect.magnitude; radioNetworkUntil = until; break;
                    case "firepower": firepowerBonus = effect.magnitude; firepowerUntil = until; break;
                    case "suppression": suppression = effect.magnitude; suppressionUntil = until; break;
                    case TitanSlowEffectId: titanSlowUntil = until; break;
                    default:
                        if (!effect.id.StartsWith("item:", StringComparison.Ordinal) ||
                            !Enum.TryParse<ItemEffect>(effect.id.Substring(5), out var item) ||
                            item is not (ItemEffect.HealthUp or ItemEffect.Mobility or ItemEffect.Guard or ItemEffect.Medical)) return false;
                        double duration = effect.recoveryDuration;
                        if (item == ItemEffect.Medical)
                        {
                            if (!effect.TryMedicalKitTuning(out var tuning)) return false;
                            duration = tuning.duration;
                        }
                        // Older saves could capture an expired enhancement before the frame had removed it.
                        if (item is not (ItemEffect.HealthUp or ItemEffect.Mobility) || effect.remaining > 0)
                            itemBuffs.Add(item, (until, effect.magnitude, duration));
                        break;
                }
            }
            RefreshStaminaCapacity();
            navigation.RestoreMovementState(saved, now);
            RefreshInventoryWalkSpeed();
            squadMember.SkillOrders.RestoreRecharges(restored.Skills);
            return true;
        }

        internal void RestoreTarget(Combatant target, int savedGeneration)
        {
            Target = target != null && target.Alive && target.LifeGeneration == savedGeneration ? target : null;
            targetGeneration = Target != null ? savedGeneration : 0;
            if (Target == null && Current == Order.Attack) Current = Order.Stop;
        }

        private TimedSquadEffect[] CaptureSquadEffects(double now)
        {
            var result = new List<TimedSquadEffect>();
            Add("stimulant", stimulantWindow.ExpiresAt, stimulant.MovementBonus, stimulant.IntervalReduction);
            Add("radio-network", radioNetworkUntil, radioNetworkReduction);
            Add("firepower", firepowerUntil, firepowerBonus);
            Add("suppression", suppressionUntil, suppression);
            Add(TitanSlowEffectId, titanSlowUntil, Map01MonsterDesignCatalog.TitanSlowPenalty);
            if (medicRecovery != null)
                for (int index = 0; index < medicRecovery.Length; index++)
                {
                    var effect = medicRecovery[index];
                    if (effect.ExpiresAt <= now) continue;
                    result.Add(new TimedSquadEffect
                    {
                        id = MedicRecoveryEffect.IdAt(index), remaining = effect.ExpiresAt - now,
                        magnitude = (float)effect.Rate, recoveryDuration = effect.Tuning.duration,
                        recoverySourceUnitId = effect.SourceUnitId
                    });
                }
            foreach (var entry in itemBuffs)
            {
                if ((entry.Key is ItemEffect.HealthUp or ItemEffect.Mobility or ItemEffect.Medical) && entry.Value.Until <= now)
                    continue;
                result.Add(new TimedSquadEffect { id = "item:" + entry.Key,
                    remaining = CheckpointNumber.Remaining(entry.Value.Until, now), magnitude = entry.Value.Value,
                    recoveryDuration = entry.Key == ItemEffect.Medical ? entry.Value.Duration : 0 });
            }
            return result.ToArray();

            void Add(string id, double until, float magnitude, float secondary = 0)
            {
                if (until > now) result.Add(new TimedSquadEffect { id = id, remaining = until - now, magnitude = magnitude, secondary = secondary });
            }
        }
    }
}
