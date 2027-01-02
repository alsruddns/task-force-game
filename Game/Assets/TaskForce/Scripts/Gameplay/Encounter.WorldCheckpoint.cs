using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        private const int FarmPositionSeedSalt = 0x59ea31;

        private void EnsurePlacementRules()
        {
            if (supportFloors != null || supportMap == null) return;
            supportFloors = gameObject.AddComponent<MapFloorRules>();
            supportFloors.BindLayout(supportMap, checkpointSelection);
        }

        private WorldCheckpoint CaptureWorld()
        {
            double now = Time.timeAsDouble;
            var installedRadars = installations.Where(value => value.Kind == InstallationKind.ReconRadar)
                .Select(value => value.EntityId).ToHashSet();
            var monsters = Actors.Where(actor => actor != null && actor.Enemy && actor.Alive &&
                    actor.Monster?.CanSpawnFixedTree != true)
                .Select(actor => actor.CaptureMonster(now, CheckpointFloor(actor.UsesDirectCreatureMovement
                    ? actor.GetComponent<CreatureNavigation>().Snapshot.anchor : actor.transform.position)))
                .Concat(neutralCreatures.Values.Select(creature => creature.CaptureDirectMonster())).ToArray();
            return new WorldCheckpoint
            {
                version = monsters.Any(monster => monster.UsesDirectWaveMovement) ? WorldCheckpoint.DirectWaveVersion :
                    neutralCreatures.Count == 0 ? WorldCheckpoint.LegacyVersion : WorldCheckpoint.CurrentVersion,
                monsters = monsters,
                supplies = supplyCrates.Where(crate => !crate.IsEmpty)
                    .Select(crate => crate.CaptureSupply(now, CheckpointFloor(crate.Position))).ToArray(),
                installations = installations.Where(value => value != null && value.Active && !value.WasDestroyed &&
                        (!value.Timed || value.ExpiresAt > now))
                    .Select(value =>
                    {
                        value.SyncTankSeatPosition();
                        return value.CaptureInstallation(now, CheckpointFloor(value.transform.position));
                    }).ToArray(),
                flares = FlareVision.CaptureReveal(now), radar = reconRadar.CaptureReveal(now, installedRadars),
                repairCompanions = repairCompanions.Count == 0 ? null :
                    repairCompanions.Values.Select(companion => companion.Capture()).ToArray(),
                cargoCompanions = cargoCompanions.Count == 0 ? null :
                    cargoCompanions.Values.Select(companion => companion.Capture(now)).ToArray(),
                radioNetworks = CaptureRadioNetworks(now),
                radioSurveys = radioSurveys.CaptureReveal(now),
                staticSupport = CaptureStaticSupport(now),
                manaPractice = CaptureManaPractice(),
                demolitionPlacements = demolitionPlacements.Count == 0 ? null : demolitionPlacements.Values.Select(marker => marker.State).ToArray(),
                supplyScans = supplyScans.Areas.Count == 0 ? null : supplyScans.CaptureReveal(now),
                environmentParts = CaptureEnvironmentParts(),
                treeVariants = CaptureTreeVariants(),
                monsterDefeatFields = CaptureMonsterDefeatFields(now),
                terrainContamination = terrainContamination?.Capture() ?? default,
                pyroBurns = CapturePyroBurns(now),
                creatureLinks = CaptureCreatureLinks(),
                infiltrationFields = CaptureTimedCreatureAreas(now),
                silenceAura = silenceAura,
                farm = Farming.Capture(positionRandom), scheduledLoot = CaptureScheduledLoot()
            };
        }

        private int CheckpointFloor(Vector3 point) => supportFloors?.FloorAt(point) ?? 1;

        private bool TryRestoreWorld(MapMatchCheckpoint checkpoint, IReadOnlyList<RestoredSquadMember> squadMembers, out RestoredWorld restored)
        {
            restored = null;
            if (!checkpoint.includesWorld) return true;
            var saved = checkpoint.entities;
            if (!MatchesEnvironmentParts(saved.environmentParts) || !MatchesTreeVariants(saved.treeVariants) ||
                !ValidSilenceAura(saved.silenceAura) ||
                (saved.silenceEntity.Present && !CheckpointPoint(saved.silenceEntity.position, saved.silenceEntity.floor))) return false;
            if (saved.monsterDefeatFields != null &&
                saved.monsterDefeatFields.Any(field => !CheckpointPoint(field.position, field.floor))) return false;
            if (Farming == null || saved.farm.choice.seed != checkpoint.matchSeed ||
                saved.farm.position.seed != (checkpoint.matchSeed ^ FarmPositionSeedSalt)) return false;
            var result = new RestoredWorld
            {
                Farm = Farming.RestorePreview(saved.farm), FarmPosition = CheckpointRandom.FromCheckpoint(saved.farm.position)
            };
            if (!TerrainContamination.TryRestore(saved.terrainContamination, supportMap, checkpoint.elapsed,
                out result.TerrainContamination)) return false;
            if (result.Farm == null || result.FarmPosition == null || (saved.scheduledLoot != null) != (ScheduledLoot != null))
                return false;
            if (saved.scheduledLoot != null)
            {
                result.ScheduledLoot = RestoreScheduledLoot(checkpoint, farmLayout.farming ?? new FarmPolicy());
                if (result.ScheduledLoot == null) return false;
            }

            var owners = squadMembers.ToDictionary(member => member.State.unitId, StringComparer.Ordinal);
            var itemIds = new HashSet<Guid>();
            if (!checkpoint.squad.RegisterItemIds(itemIds)) return false;
            var resolve = CheckpointItemLookup();
            double now = Time.timeAsDouble;
            if (!SurvivalWaves.ValidSavedSpawnPoints(checkpoint.waves, saved.monsters)) return false;
            foreach (var monster in saved.monsters)
            {
                if (!TryRestoreMonster(monster, result, checkpoint.waves, now)) return false;
            }
            // Older checkpoints represented Silence as a separate marker with no HP state.
            if (saved.silenceEntity.Present)
            {
                var marker = saved.silenceEntity;
                if (!TryResolveSpawnPoint(marker.position, out var resolved) || !CheckpointPoint(resolved, marker.floor))
                    return false;
                marker.position = resolved;
                if (!TryRestoreMonster(SilenceMonsterCheckpoint(marker), result, checkpoint.waves, now)) return false;
            }

            // v2 used a separate list. Normalize it into the same validated loader as current monster records.
            if (saved.neutralCreatures != null)
                foreach (var move in saved.neutralCreatures)
                {
                    if (!NeutralCreatureCheckpoint.TryDefinition(move.definition, out var definition) ||
                        !TryRestoreMonster(MonsterCheckpoint.FromDirectMovement(move, definition, definition.Health, definition.Health),
                            result, checkpoint.waves, now)) return false;
                }
            var survivingScheduled = new Dictionary<string, int>(StringComparer.Ordinal);
            var survivingInitial = new Dictionary<string, int>(StringComparer.Ordinal);
            var survivingGear = new Dictionary<string, int>(StringComparer.Ordinal);
            if ((!IsolatedRoleRoster || saved.scheduledLoot != null) && saved.farm.deliveredGearTierThree is { Length: > 0 })
                return false;
            int initialRecipients = IsolatedRoleRoster
                ? squadMembers.Count(member => member.Traits.Equipped(CommonTrait.InitialSupplies)) : 0;
            foreach (var supply in saved.supplies)
            {
                if (!CheckpointPoint(supply.position, supply.floor)) return false;
                if (supply.source == SupplySource.InitialSuppliesQa && initialRecipients == 0) return false;
                if (supply.source == SupplySource.ScheduledFarmQa)
                {
                    if (result.ScheduledLoot == null || !ValidScheduledGroundBundle(supply, result.ScheduledLoot)) return false;
                    string id = supply.items[0].definition;
                    survivingScheduled.TryGetValue(id, out int remaining);
                    if (supply.items.Length > result.ScheduledLoot.SuccessfulItems(id) - remaining) return false;
                    survivingScheduled[id] = remaining + supply.items.Length;
                }
                var items = new ItemInstance[supply.items.Length];
                for (int i = 0; i < items.Length; i++)
                {
                    // An ownerless primary keeps its rounds until the next equip can apply that owner's limit.
                    int heldBonus = supply.storage == SupplyStorage.Equipment ? 50 : 0;
                    var item = items[i] = ItemInstance.FromCheckpoint(supply.items[i], resolve, itemIds, now, heldBonus);
                    if (item == null || (i > 0 && !items[0].Definition.SameDefinition(item.Definition))) return false;
                }
                if (supply.source == SupplySource.InitialSuppliesQa)
                {
                    if (!InitialSupplyReward.ValidCrate(supply, items)) return false;
                    var id = items[0].Definition.Id;
                    survivingInitial.TryGetValue(id, out int remaining);
                    if (remaining >= initialRecipients) return false;
                    survivingInitial[id] = remaining + 1;
                }

                if (supply.source == SupplySource.LuckyDrawQa &&
                    (!IsolatedRoleRoster || !LuckyDrawReward.ValidCrate(checkpoint.runId, supply, items, squadMembers))) return false;

                if (supply.source == SupplySource.LogisticsGear)
                {
                    var definition = items[0].Definition;
                    if (!IsolatedRoleRoster || items.Length != 1 || supply.generatedQuantity != 1 ||
                        !DevelopmentSupplySchedule.AllowsGearRequest(definition.Id, checkpoint.elapsed,
                            result.ScheduledLoot?.TierPolicy ?? result.Farm.TierPolicy, result.Farm.CatalogWeights.HasValue) ||
                        (definition.Kind is not (ItemKind.Armor or ItemKind.Part) &&
                            !DevelopmentSupplySchedule.IsCatalogSupplyRecord(definition))) return false;
                    if (definition.Level == 3)
                    {
                        int delivered = result.ScheduledLoot?.DeliveredTierThree(definition.Id) ??
                            result.Farm.DeliveredGearTierThree(definition.Id);
                        int ground = survivingGear.GetValueOrDefault(definition.Id) + 1;
                        if (ground > delivered) return false;
                        survivingGear[definition.Id] = ground;
                    }
                }

                var kind = items[0].Definition.Kind;
                if (supply.storage == SupplyStorage.Equipment ? kind is not (ItemKind.Primary or ItemKind.Armor) :
                    supply.storage == SupplyStorage.Treatment ? !items[0].Definition.IsSupply :
                    kind is ItemKind.Primary or ItemKind.Armor) return false;
                result.Supplies.Add(supply.id, SupplyCrate.RestorePreview(supply, items));
            }

            var occupied = new List<(int Floor, Rect Footprint)>();
            var seated = new HashSet<string>(StringComparer.Ordinal);
            var facilityCounts = new Dictionary<(string Owner, InstallationKind Kind), int>();
            foreach (var placed in saved.installations)
            {
                if (!CheckpointPoint(placed.position, placed.floor) ||
                    (!placed.tankWalkingPosition && !ReservePreview(placed.position, placed.floor, occupied, placed.kind == InstallationKind.Barricade)) ||
                    placed.charging.Any(unit => !owners.ContainsKey(unit)) ||
                    (placed.kind == InstallationKind.OccupiedStation &&
                        (!SupportsOccupiedStation || (placed.stationRunning && !StationResourceQaEnabled)))) return false;
                if (!string.IsNullOrEmpty(placed.occupant))
                {
                    if (!seated.Add(placed.occupant) || !owners.TryGetValue(placed.occupant, out var seatedMember)) return false;
                    var row = seatedMember.State;
                    if (row.life != SquadLife.Active || row.floor != placed.floor) return false;
                    if (placed.kind == InstallationKind.TrainingTankSupport &&
                        row.role != DevelopmentRoleCatalog.TankSupportRoleId) return false;
                    if (placed.tankWalkingPosition)
                    {
                        if ((row.position - placed.position).sqrMagnitude > .0001f || row.sprint || row.automaticPickupTravel ||
                            (row.hasDestination && row.order != Order.Move) || row.DeferredOrders.Any(order => order.kind != "move"))
                            return false;
                    }
                    else if (row.hasDestination || row.DeferredOrders.Length != 0 ||
                        (row.position - placed.position).sqrMagnitude > PlacementReach * PlacementReach) return false;
                }
                var owner = owners[placed.owner];
                if (placed.kind == InstallationKind.TrainingTankSupport &&
                    (!IsolatedRoleRoster || owner.State.role != DevelopmentRoleCatalog.TankSupportRoleId ||
                        owner.Progress.SkillRank(GrowthSkill.W) == 0 ||
                        !placed.ValidTrainingTankSupport(ClassSkills.TankSupportRules, owner.Progress.SkillRank(GrowthSkill.E)) ||
                        !facilityCounts.TryAdd((placed.owner, placed.kind), 1))) return false;
                if (placed.kind == InstallationKind.ReconRadar &&
                    (owner.State.role != ClassSkills.Scout || owner.Progress.SkillRank(GrowthSkill.W) == 0)) return false;
                if (placed.kind == InstallationKind.SurveyFacility &&
                    (!IsolatedRoleRoster || owner.State.role != DevelopmentRoleCatalog.ElectronicWarfareRoleId ||
                        owner.Progress.SkillRank(GrowthSkill.W) == 0 ||
                        !facilityCounts.TryAdd((placed.owner, placed.kind), 1))) return false;

                var facilitySkill = ClassSkills.EngineerFacilitySkill(placed.kind);
                if (facilitySkill != null)
                {
                    if (owner.State.role != ClassSkills.Engineer || !facilitySkill.TryRank(owner.Progress, out var rank) ||
                        rank.InstallationPreview is not { } rules) return false;
                    var key = (placed.owner, placed.kind);
                    facilityCounts.TryGetValue(key, out int existing);
                    if (existing >= rules.SimultaneousLimit) return false;
                    facilityCounts[key] = existing + 1;
                }
                var item = placed.usesItem ? ItemInstance.FromCheckpoint(placed.item, resolve, itemIds, now, 0) : null;
                if (placed.usesItem && item?.Definition.Installation != placed.kind) return false;
                var storage = placed.kind == InstallationKind.SupplyStorage
                    ? UnitInventory.RestoreStorage(placed.storage, resolve, itemIds, now) : null;
                if (placed.kind == InstallationKind.SupplyStorage && storage == null) return false;
                result.Installations.Add(placed.id, new RestoredInstallation(placed, owner, item, storage));
            }
            foreach (var area in saved.radar)
                if (!area.planar || !ReservePreview(area.point, CheckpointFloor(area.point), occupied)) return false;
            if (saved.radioNetworks != null)
            {
                var networkOwners = new HashSet<string>(StringComparer.Ordinal);
                foreach (var network in saved.radioNetworks)
                    if (!owners.TryGetValue(network.owner, out var owner) || owner.State.role != ClassSkills.Radio ||
                        !networkOwners.Add(network.owner) || network.rank > owner.Progress.SkillRank(GrowthSkill.W) ||
                        !CheckpointPoint(network.position, network.floor) ||
                        !ReservePreview(network.position, network.floor, occupied)) return false;
            }
            foreach (var area in saved.flares)
                if (!supportMap.Bounds.Contains(MapRoute.Flat(area.point))) return false;

            if (saved.radioSurveys != null)
                foreach (var area in saved.radioSurveys)
                    if (!supportMap.Bounds.Contains(MapRoute.Flat(area.point)) ||
                        !owners.TryGetValue(area.owner, out var owner) || owner.State.role != ClassSkills.Radio ||
                        !ValidRadioSurveyRadius(area.radius, owner.Progress.SkillRank(GrowthSkill.E))) return false;

            if (saved.supplyScans != null)
                foreach (var area in saved.supplyScans)
                    if (!IsolatedRoleRoster || !supportMap.Bounds.Contains(MapRoute.Flat(area.point)) ||
                        !owners.TryGetValue(area.owner, out var owner) || owner.State.role != DevelopmentRoleCatalog.SupplyScanRoleId ||
                        !ValidSupplyScan(area, owner.Progress)) return false;

            if (saved.pyroBurns != null)
                foreach (var burn in saved.pyroBurns)
                    if (!IsolatedRoleRoster || !owners.TryGetValue(burn.owner, out var owner) ||
                        owner.State.role != MatchCoreRules.PyroSpecialistId || owner.Progress.SkillRank(GrowthSkill.Q) == 0 ||
                        (!(result.Monsters.TryGetValue(burn.target, out var target) &&
                            target.State.source != MonsterSpawnSource.IndependentDirect) && saved.treeVariants?.Any(tree =>
                            tree.id == burn.target && tree.variant == TreeVariant.Infected && !tree.removed) != true))
                        return false;

            if (saved.creatureLinks != null)
                foreach (var link in saved.creatureLinks)
                    if (!owners.TryGetValue(link.owner, out var owner) || owner.State.role != DevelopmentDemolition.RoleId ||
                        link.rank > owner.Progress.SkillRank(GrowthSkill.R) ||
                        (!result.Monsters.ContainsKey(link.creature) && saved.treeVariants?.Any(tree =>
                            tree.id == link.creature && tree.variant == TreeVariant.Infected && !tree.removed) != true)) return false;

            if (saved.demolitionPlacements != null)
                foreach (var marker in saved.demolitionPlacements)
                    if (!owners.TryGetValue(marker.owner, out var owner) || owner.State.role != DevelopmentDemolition.RoleId ||
                        owner.Progress.SkillRank(ClassSkills.DemolitionPlacementSlot(marker.skill)) < Math.Max(1, marker.rank) ||
                        supportFloors?.TryResolveAreaFloor(marker.position, out int floor) != true || floor != marker.floor)
                        return false;

            if (saved.infiltrationFields != null)
                foreach (var field in saved.infiltrationFields)
                    if (!owners.TryGetValue(field.owner, out var owner) ||
                        (!field.InventorySmoke && (!IsolatedRoleRoster ||
                            owner.State.role != ClassSkills.TimedCreatureAreaRole(field.SkillId) ||
                            owner.Progress.SkillRank(ClassSkills.TimedCreatureAreaSlot(field.SkillId)) == 0)) ||
                        supportFloors?.TryResolveAreaFloor(field.position, out int floor) != true || floor != field.floor)
                        return false;

            if (saved.manaPractice != null)
                foreach (var marker in saved.manaPractice)
                    if (!IsolatedRoleRoster || !IsManaPracticePoint(marker.position)) return false;

            if (saved.staticSupport != null)
                foreach (var marker in saved.staticSupport)
                    if (!IsolatedRoleRoster || !supportMap.Bounds.Contains(MapRoute.Flat(marker.position)) ||
                        (marker.hasDestination && (!supportMap.Bounds.Contains(MapRoute.Flat(marker.destination)) ||
                            supportFloors?.TryResolveAreaFloor(marker.destination, out int destinationFloor) != true ||
                            destinationFloor != marker.floor)) ||
                        !owners.TryGetValue(marker.owner, out var owner) || owner.State.role != DevelopmentRoleCatalog.SupplyScanRoleId ||
                        owner.Progress.SkillRank(GrowthSkill.W) == 0 ||
                        (marker.endsOnArrival && owner.Progress.SkillRank(GrowthSkill.R) != GrowthInvestment.Limit) ||
                        (marker.LegacyTuning && marker.remaining >
                            ClassSkills.StaticSupportRules.DurationAtSkillRank(owner.Progress.SkillRank(GrowthSkill.Q)) + .000001) ||
                        owner.State.skills.Any(skill => skill.id == ClassSkills.StaticSupportId && skill.count < skill.maximum))
                        return false;

            var companions = (saved.repairCompanions ?? Array.Empty<RepairCompanionCheckpoint>())
                .Select(row => (row.owner, row.position))
                .Concat((saved.cargoCompanions ?? Array.Empty<CargoCompanionCheckpoint>())
                    .Select(row => (row.owner, row.position)));
            foreach (var group in companions.GroupBy(row => row.owner, StringComparer.Ordinal))
            {
                if (!owners.TryGetValue(group.Key, out var owner) || owner.State.role != ClassSkills.Engineer ||
                    group.Count() > owner.Progress.SkillRank(GrowthSkill.R) ||
                    group.Any(row => !supportMap.Bounds.Contains(MapRoute.Flat(row.position)))) return false;
            }
            if (saved.cargoCompanions != null)
                foreach (var row in saved.cargoCompanions)
                {
                    var inventory = UnitInventory.RestoreCargoPack(row.slots, resolve, itemIds, now);
                    if (inventory == null) return false;
                    result.CargoCompanions.Add((row, inventory));
                }

            result.RadioSurveys = FlareVision.RestorePreview(saved.radioSurveys ?? Array.Empty<RevealCheckpoint>(), now);
            result.SupplyScans = FlareVision.RestorePreview(saved.supplyScans ?? Array.Empty<RevealCheckpoint>(), now);
            result.Flares = FlareVision.RestorePreview(saved.flares, now);
            result.Radar = FlareVision.RestorePreview(saved.radar, now);
            restored = result;
            return true;
        }

        private bool TryRestoreMonster(MonsterCheckpoint row, RestoredWorld restored, SurvivalWaveState waves, double now)
        {
            var definition = row.source == MonsterSpawnSource.SilenceEvent ? MonsterDefinition.SilenceEventCreature :
                row.usesCatalog ? MonsterCatalog.Live.Find(row.definition) : null;
            if (row.source == MonsterSpawnSource.IndependentDirect)
            {
                if (!row.DirectMovement.Fits(supportMap.Bounds)) return false;
                restored.Monsters.Add(row.id, new RestoredMonster(row, definition, now));
                return true;
            }

            if (!CheckpointPoint(row.position, row.floor) ||
                (row.hasDestination && !supportMap.Bounds.Contains(MapRoute.Flat(row.destination)))) return false;
            if (row.usesCatalog ? definition == null || definition.Grade != row.grade ||
                (row.UsesDirectWaveMovement ? !SurvivalWaves.AllowsDirectWaveCreature(waves, row.wave, definition) ||
                    !row.DirectMovement.Fits(supportMap.Bounds) :
                    row.source == MonsterSpawnSource.SilenceEvent ? !definition.CanSpawnSpecialEvent : !definition.CanSpawn) :
                row.definition != Config.infected.id || row.grade != Config.infected.monsterGrade ||
                row.source != MonsterSpawnSource.Independent) return false;
            double maximum = row.miniBossHealth > 0 ? row.miniBossHealth : definition?.Health ?? Config.infected.health;
            double shieldMaximum = definition != null ? 0 : Config.infected.armor?.shield ?? 0;
            bool knownMaximum = row.miniBossHealth == 0 && definition != null
                ? row.resources.Present || definition.AcceptsCheckpointMaximum(row.maximum)
                : row.maximum == maximum;
            if (!knownMaximum || row.shieldMaximum != shieldMaximum ||
                (row.hiveSummonArmed && !(definition?.SummonCount > 0)) ||
                row.healthLossMoveRemaining > (definition?.HealthLossMoveDuration ?? 0) ||
                row.creatureIdleSeconds > (definition?.IdleConcealmentDelay ?? 0)) return false;
            if (row.source == MonsterSpawnSource.Roaming &&
                (!roamingRegions.TryGetValue(row.region, out var region) || region != row.regionBounds)) return false;
            restored.Monsters.Add(row.id, new RestoredMonster(row, definition, now));
            return true;
        }

        private bool CheckpointPoint(Vector3 point, int floor) =>
            supportMap.Bounds.Contains(MapRoute.Flat(point)) && CheckpointFloor(point) == floor;

        private bool ReservePreview(Vector3 point, int floor, List<(int Floor, Rect Footprint)> occupied, bool barricade = false)
        {
            float width = supportMap.previewPlacementWidth;
            var footprint = new Rect(point.x - width / 2, point.z - width / 2, width, width);
            if (!supportMap.Bounds.Contains(footprint.min) || !supportMap.Bounds.Contains(footprint.max) ||
                !MapFloorRules.AllowsPlacement(supportMap, floor, footprint, barricade) ||
                occupied.Any(other => other.Floor == floor && other.Footprint.Overlaps(footprint))) return false;
            occupied.Add((floor, footprint));
            return true;
        }
    }
}
