using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        private UnitSelection checkpointSelection;

        private SquadCheckpoint CaptureSquad()
        {
            double now = Time.timeAsDouble;
            return new SquadCheckpoint
            {
                version = SquadCheckpoint.CurrentVersion,
                teamName = GetComponent<UnitCommand>()?.TeamName ?? "",
                selection = checkpointSelection.Selected.Select(unit => unit.UnitId).ToArray(),
                groups = checkpointSelection.CaptureGroups(),
                members = squadCombatants.Take(squad.Count).Select((actor, i) => actor.CaptureSquadMember(i + 1,
                    supportFloors?.FloorAt(actor.transform.position) ?? 1, now)).ToArray(),
                temporaryMembers = TemporaryRescueMember != null ? new[]
                {
                    TemporaryRescueMember.GetComponent<Combatant>().CaptureSquadMember(squad.Count + 1,
                        supportFloors?.FloorAt(TemporaryRescueMember.transform.position) ?? 1, now)
                } : null
            };
        }

        private bool TryRestoreSquad(SquadCheckpoint saved, bool isolatedRoster, out IReadOnlyList<RestoredSquadMember> restored)
        {
            restored = Array.Empty<RestoredSquadMember>();
            // 08A files remain readable and have no squad payload.
            if (saved == null) return true;
            if (!saved.ValidForRoster(isolatedRoster)) return false;
            var ids = new HashSet<Guid>();
            var members = new List<RestoredSquadMember>(saved.members.Length);
            var resolve = CheckpointItemLookup();
            double now = Time.timeAsDouble;
            foreach (var row in saved.AllMembers)
            {
                if (!supportMap.Bounds.Contains(MapRoute.Flat(row.position)) ||
                    (supportFloors != null && supportFloors.FloorAt(row.position) != row.floor) ||
                    !KnownUnit(row.targetUnit) || row.DeferredOrders.Any(request => !KnownUnit(request.targetUnit)))
                    return false;
                if (!TryReadSquadMember(row, resolve, ids, now, isolatedFixture: isolatedRoster, out var member)) return false;
                members.Add(member);
            }
            restored = members.AsReadOnly();
            return true;

            bool KnownUnit(string id) => string.IsNullOrEmpty(id) || saved.AllMembers.Any(member => member.unitId == id);
        }

        internal bool TryReadIsolatedSquadMember(SquadMemberCheckpoint row, out RestoredSquadMember member)
        {
            member = null;
            if (!AllowsIsolatedRoleFixtures || row?.ValidForRuntimeRole(isolatedFixture: true) != true ||
                !string.IsNullOrEmpty(row.targetUnit) || row.worldTarget || row.DeferredOrders.Length != 0 ||
                !supportMap.Bounds.Contains(MapRoute.Flat(row.position)) ||
                (supportFloors != null && supportFloors.FloorAt(row.position) != row.floor)) return false;

            return TryReadSquadMember(row, CheckpointItemLookup(), new HashSet<Guid>(), Time.timeAsDouble,
                isolatedFixture: true, out member);
        }

        private bool TryReadSquadMember(SquadMemberCheckpoint row, Func<string, ItemDefinition> resolve,
            HashSet<Guid> ids, double now, bool isolatedFixture, out RestoredSquadMember member)
        {
            member = null;
            var progress = UnitProgression.FromCheckpoint(row.progress, matchGrowth);
            bool AllowedIsolatedTrait(CommonTrait trait) => trait == CommonTrait.None ||
                CommonTraits.Find(trait)?.RuntimeAvailable == true || (isolatedFixture && CommonTraits.IsIsolatedMatchTrait(trait));
            if (!Enum.IsDefined(typeof(SniperSpecialMode), row.sniperMode) ||
                (row.sniperMode != SniperSpecialMode.Off && (row.role != ClassSkills.Sniper ||
                    (progress?.SkillRank(GrowthSkill.E) ?? 0) == 0))) return false;
            var traitRun = TraitRun.FromCheckpoint(row.traits, row.role, now, development: isolatedFixture);
            var injuries = InjuryState.FromCheckpoint(row.injuries, now);
            if (progress == null || traitRun == null || injuries == null ||
                !Combatant.ValidIsolatedVitalEffects(row, progress, isolatedFixture) || !row.supplyShare.Valid ||
                (row.stealth && (!ClassSkills.SupportsReconStealth(row.role, isolatedFixture) ||
                    progress.SkillRank(GrowthSkill.Training) < ClassSkills.ReconStealthTrainingRank)) ||
                (row.supplyShare.enabled && (!isolatedFixture || row.role != DevelopmentRoleCatalog.LogisticsRoleId ||
                    row.life != SquadLife.Active || progress.SkillRank(GrowthSkill.Training) < SupplyShareRules.RequiredRank)) ||
                !AllowedIsolatedTrait(traitRun.At(0)) || !AllowedIsolatedTrait(traitRun.At(1)) ||
                row.spentAp.Skip((int)progress.Level).Any(value => value) ||
                row.spentSp.Skip((int)progress.Level).Any(value => value)) return false;
            if (row.life != SquadLife.Active) traitRun.ClearLastStandBuff();
            if (row.DeferredOrders.Any(request => request.skill == ClassSkills.ResurrectionId && request.stage >= 2 &&
                (request.stage != 2 || request.preparedRank > progress.SkillRank(GrowthSkill.R) ||
                 !ClassSkills.Resurrection.TryGetRank(request.preparedRank, out var rank) ||
                 request.remaining > rank.Preparation + .000001)))
                return false;
            if (row.DeferredOrders.Any(request => request.skill == ClassSkills.SurveyFacilityId &&
                (!isolatedFixture || row.role != DevelopmentRoleCatalog.ElectronicWarfareRoleId ||
                    progress.SkillRank(GrowthSkill.W) == 0 || request.stage is not (0 or 1 or 2) ||
                    (request.stage == 2 && (request.preparedRank < 1 || request.preparedRank > progress.SkillRank(GrowthSkill.W))) ||
                    request.remaining > ClassSkills.SurveyFacilityRules.preparation + .000001))) return false;

            var inventory = UnitInventory.FromCheckpoint(row.inventory, row.role, traitRun.Equipped(CommonTrait.ResourceRecovery),
                traitRun.Equipped(CommonTrait.Bandolier), resolve, ids, now, developmentLogistics: isolatedFixture && row.role == DevelopmentRoleCatalog.LogisticsRoleId ? progress : null,
                supplyManagementStackBonus: traitRun.SupplyStackBonus);
            if (inventory == null) return false;
            if (row.StartingItemRecord != null)
            {
                var design = MatchCoreRules.FindPreReleaseRole(row.role);
                var starter = ItemInstance.FromCheckpoint(row.StartingItemRecord,
                    id => UnitInventory.StartingItemRecordDefinition(design, id), ids, now, 0);
                if (!inventory.RecordDevelopmentStartingItem(starter)) return false;
            }
            if (!isolatedFixture && inventory.DisplayEquipment?.Definition.Kind == ItemKind.InventoryOnly)
                return false;
            if (isolatedFixture && !MatchCoreRules.HasRole(row.role) && inventory.At(UnitInventory.PrimarySlot) != null)
                return false;
            var magazines = inventory.At(UnitInventory.PrimarySlot);
            if (row.magazineAction != MagazineAction.None &&
                (magazines == null || magazines.InstanceId.ToString("N") != row.magazineItem || magazines.MagazineCapacity != row.magazineCapacity))
                return false;

            var recharges = new Dictionary<string, SkillRecharge>(StringComparer.Ordinal);
            foreach (var charge in row.skills)
            {
                var skill = SkillCatalog.Assigned(row.role, charge?.id);
                if (skill?.Implemented != true || skill.Passive || !skill.TryRank(progress, out var rank)) return false;
                var recharge = SkillRecharge.FromCheckpoint(charge, now);
                int max = (traitRun.Equipped(CommonTrait.HealingCharges) && skill.IsHealing ? Math.Max(rank.Charges, 2) : rank.Charges) +
                    ClassSkills.AdditionalTrainingCharges(skill, progress.SkillRank(GrowthSkill.Training));
                if (recharge == null || recharge.Maximum > max ||
                    (charge.useLockRemaining > 0 && (skill.UseLock == 0 || charge.useLockRemaining > skill.UseLock + 1e-9)) ||
                    !recharges.TryAdd(skill.Id, recharge)) return false;
            }
            var stats = MatchCoreRules.ForRuntimeRole(row.role, isolatedFixture);
            // Validate 08C saves against the original baseline before applying the current caps.
            var previous = row.balanceRevision == 0 ? row.role switch
            {
                ClassSkills.Medic => (Health: 0, Energy: 50),
                ClassSkills.Engineer => (Health: 0, Energy: -30),
                "javelin" => (Health: 30, Energy: -70),
                _ => (Health: 0, Energy: 0)
            } : default;
            float healthBuff = row.effects.FirstOrDefault(effect => effect.id == "item:HealthUp").magnitude;
            long hp = (long)stats.Health + progress.CapacityBonus(GrowthAttribute.Health) +
                row.externalHealth + traitRun.HealthCapacityBonus + (int)(healthBuff + inventory.Passive(ItemEffect.VitalModule));
            long mp = (long)stats.Energy + progress.CapacityBonus(GrowthAttribute.Energy) +
                row.externalEnergy + traitRun.EnergyCapacityBonus + (int)inventory.Passive(ItemEffect.VitalModule);
            if (row.balanceRevision >= 2)
                mp += MatchCoreRules.RuntimeTrainingEnergyCapacity(row.role, progress.SkillRank(GrowthSkill.Q),
                    progress.SkillRank(GrowthSkill.Training));
            if (row.balanceRevision >= 3) mp += inventory.EnergyPackBonuses.Capacity;
            if (row.balanceRevision >= SquadMemberCheckpoint.CatalogPassiveBalanceRevision)
                mp += inventory.CatalogPassives.EnergyCapacity;
            double shield = MatchCoreRules.RuntimeShieldCapacity(row.role, progress.SkillRank(GrowthSkill.Training),
                inventory.At(UnitInventory.ArmorSlot)?.Definition.Armor.Shield ?? 0) + traitRun.ShieldCapacityBonus;
            if (row.maximumHealth != Math.Clamp(hp + previous.Health, 1, int.MaxValue) ||
                row.maximumEnergy != Math.Clamp(mp + previous.Energy, 0, int.MaxValue) ||
                row.maximumShield != shield) return false;

            member = new RestoredSquadMember(row, inventory, progress, traitRun, CombatShield.FromCheckpoint(row, now),
                injuries, InfectionState.FromCheckpoint(row, now), recharges);
            return true;
        }

        private Func<string, ItemDefinition> CheckpointItemLookup()
        {
            var basicArmor = InventoryCatalog.StartingArmor(Config.coreStartingArmor);
            var aid = ItemDefinition.ForSupply(farmSupplies?.treatment);
            var infectionCure = ItemDefinition.ForSupply(farmSupplies?.infectionCure);
            return id => id == aid?.Id ? aid : id == infectionCure?.Id ? infectionCure :
                id == basicArmor.Id ? basicArmor : InventoryCatalog.FindPickup(id) ??
                    (IsolatedRoleRoster ? DevelopmentSupplySchedule.ResolveSavedCatalogRecord(id) ??
                        LuckyDrawReward.ResolveExclusiveRecord(id) : null) ??
                    (scheduledGearQa ? InventoryCatalog.FindQaPreview(id) : null);
        }
    }
}
