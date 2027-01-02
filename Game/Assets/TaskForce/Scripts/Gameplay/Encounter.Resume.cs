using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        internal CheckpointStatus Resume(MapMatchCheckpoint saved, UnitCommand command, FormationSettings formation)
        {
            var status = PreviewCheckpoint(saved, out var resume);
            if (status != CheckpointStatus.Ok) return status;

            var existing = checkpointSelection.Units.ToDictionary(unit => unit.UnitId, StringComparer.Ordinal);
            foreach (var member in resume.Squad)
            {
                bool temporary = member.State == saved.squad.TemporaryMember;
                if ((!temporary && (!existing.ContainsKey(member.State.unitId) ||
                    (formation.FindRole(member.State.role) == null && !(IsolatedRoleRoster &&
                        MatchCoreRules.FindPreReleaseRole(member.State.role)?.ApprovedBaseStats.HasValue == true)))) ||
                    member.State.DeferredOrders.Skip(1).Any(order => order.stage != 0)) return CheckpointStatus.Corrupt;
            }

            saved.facilityRetrieval.TryRestore(out var retrieval);
            FacilityRetrieval = retrieval;
            ApplyEnvironmentParts(saved.entities.environmentParts);
            silenceAura = saved.entities.silenceAura;
            // Squad restoration reads the current weather when it initializes NavMesh walking speed.
            environmentTime.Weather = resume.Weather;
            double now = Time.timeAsDouble;
            var allies = new Dictionary<string, Combatant>(StringComparer.Ordinal);
            foreach (var restored in resume.Squad)
            {
                var row = restored.State;
                bool temporary = row == saved.squad.TemporaryMember;
                var unit = temporary ? OpenRescueMemberSlot(row.unitId, row.position, row.floor) : existing[row.unitId];
                if (unit == null) return ResumeGeometryError("temporary member", row.unitId, row.position);
                unit.DeploymentMember = new SquadFormation.Member(row.memberId, row.role, row.label, row.rank,
                    developmentTraits: IsolatedRoleRoster) { Growth = row.plan.Copy(), RecoveryOptions = row.automaticRecoveryItems };
                unit.name = row.name;
                unit.DeploymentMember.TryRename(row.name);
                unit.IsLeader = row.leader;
                unit.Progression = restored.Progress;
                unit.Inventory = restored.Inventory;
                if (!temporary) squad.Add(unit);
                var actor = unit.gameObject.AddComponent<Combatant>();
                // This initial Stop must not cancel the checkpoint's validated recovery timer.
                actor.Initialize(this, unit.Navigation,
                    restoringAutomaticRecovery: restored.Inventory.AutomaticRecoveryPending != RecoveryItem.None,
                    isolatedRoleFixture: IsolatedRoleRoster);
                squadCombatants.Add(actor);
                Actors.Add(actor);
                allies.Add(row.unitId, actor);
                if (!actor.RestoreSquadState(restored, now) || !unit.DeploymentMember.TryRestoreTraits(restored.Traits))
                    return ResumeGeometryError("squad member", row.unitId, row.position);
                if (row.leader) SetSquadLeader(actor);
                unit.AutoGrowth = actor.CreateAutoGrowth(row.plan, row);
            }
            foreach (var pair in existing)
            {
                if (allies.ContainsKey(pair.Key)) continue;
                checkpointSelection.Unregister(pair.Value);
                pair.Value.gameObject.SetActive(false);
            }

            terrainContamination = resume.Entities.TerrainContamination;
            if (terrainContamination.HasCells) ApplyTerrainContamination(0);
            environmentTime.World = resume.World;
            RegionalWeather = resume.Regional;
            SurvivalWaves = resume.Waves;
            Roaming = resume.Roaming;
            Evacuation = resume.Evacuation;
            AutosaveBaseline = (Evacuation.Elapsed, SurvivalWaves.Wave);
            rescueAnnouncementHandled = Evacuation.Phase == EvacuationPhase.Boarding;
            SideObjectives = resume.Objectives;
            productionTimeline = saved.IsSurvivalEvacuation;
            Statistics = new MatchStatistics(squad);
            Statistics.Restore(resume.Statistics, resume.Squad, saved.elapsed);

            Farming = resume.Entities.Farm;
            ScheduledLoot = resume.Entities.ScheduledLoot;
            positionRandom = resume.Entities.FarmPosition;
            farmStarted = now - saved.farmElapsed;
            supplyCrates.AddRange(resume.Entities.Supplies.Values);
            FlareVision.RestoreFrom(resume.Entities.Flares);
            reconRadar.RestoreFrom(resume.Entities.Radar);
            radioSurveys.RestoreFrom(resume.Entities.RadioSurveys);
            supplyScans.RestoreFrom(resume.Entities.SupplyScans);
            if (saved.entities.manaPractice != null)
                foreach (var row in saved.entities.manaPractice)
                {
                    var marker = new NeutralManaPractice(Guid.ParseExact(row.id, "N"), row.position, row.profile);
                    if (!marker.Restore(row.current)) return CheckpointStatus.Corrupt;
                    manaPractice.Add(marker);
                }
            var structures = new Dictionary<string, InstalledStructure>(StringComparer.Ordinal);
            if (saved.entities.staticSupport != null)
                foreach (var marker in saved.entities.staticSupport)
                {
                    var owner = allies[marker.owner].InstallationOwner;
                    float radius = marker.radius;
                    double duration = marker.duration;
                    if (marker.LegacyTuning)
                    {
                        ClassSkills.StaticSupport.TryRank(owner.Progression, out var rank);
                        radius = rank.AreaRadius;
                        duration = ClassSkills.StaticSupportRules.DurationAtSkillRank(owner.Progression.SkillRank(GrowthSkill.Q));
                    }
                    var site = AddStaticSupport(Guid.ParseExact(marker.id, "N"), owner, marker.position, radius, duration,
                        now + marker.remaining, marker);
                    structures.Add(marker.id, site);
                }
            foreach (var entry in resume.Entities.Installations.Values)
            {
                var row = entry.State;
                if (supportFloors == null || !CreateInstallation(allies[row.owner], row.kind, row.position, row.yaw,
                    row.baseMaximum, entry.Item, row, storage: entry.Storage)) return ResumeGeometryError("installation", row.id, row.position);
                var structure = installations[^1];
                structures.Add(row.id, structure);
                if (!string.IsNullOrEmpty(row.occupant))
                {
                    var occupant = allies[row.occupant];
                    if (!TryStationLanding(occupant, structure, out _))
                        return ResumeGeometryError("installation seat", row.occupant, occupant.transform.position);
                    structure.AssignSeat(occupant);
                    structure.SetStationRunning(row.stationRunning);
                }
                foreach (var charger in row.charging)
                    if (structure.Energy > 0 && CanContinueCharging(allies[charger], structure))
                        structure.Charging.Add(allies[charger]);
            }
            if (saved.entities.repairCompanions != null)
                foreach (var row in saved.entities.repairCompanions)
                    CreateRepairCompanion(row, allies[row.owner].InstallationOwner,
                        string.IsNullOrEmpty(row.installation) ? null : structures[row.installation]);

            foreach (var (row, inventory) in resume.Entities.CargoCompanions)
                CreateCargoCompanion(row, allies[row.owner].InstallationOwner, inventory);

            foreach (var area in saved.entities.radar)
                if (supportFloors == null || supportFloors.ReservePlacement(area.point, now, now + area.remaining) !=
                    MapPlacementResult.Placed) return ResumeGeometryError("legacy reveal", area.id, area.point);

            if (saved.entities.radioNetworks != null)
                foreach (var network in saved.entities.radioNetworks)
                    if (!CreateRadioNetwork(network, now))
                        return ResumeGeometryError("radio network marker", network.id, network.position);

            if (saved.entities.demolitionPlacements != null)
                foreach (var marker in saved.entities.demolitionPlacements)
                    if (!CreateDemolitionMarker(marker, now, restoring: true))
                        return ResumeGeometryError("placement marker", marker.id, marker.position);

            var monsters = new Dictionary<string, Combatant>(StringComparer.Ordinal);
            foreach (var entry in resume.Entities.Monsters.Values)
            {
                var row = entry.State;
                if (row.source == MonsterSpawnSource.IndependentDirect)
                {
                    if (CreateDirectCreature(row, entry.Definition) == null)
                        return ResumeGeometryError("creature identity", row.id, row.position);
                    continue;
                }
                var actor = row.UsesDirectWaveMovement
                    ? SpawnDirectWaveCreature(row.position, entry.Definition)
                    : SpawnResolved(row.position, row.miniBossHealth, entry.Definition,
                        specialEvent: row.source == MonsterSpawnSource.SilenceEvent, restoring: true);
                if (actor == null || !actor.RestoreMonster(entry, now))
                    return ResumeGeometryError("monster", row.id, row.position);
                if (row.source is MonsterSpawnSource.Wave or MonsterSpawnSource.Roaming or MonsterSpawnSource.HiveSummon &&
                    !CreatureLives.TryRegister(actor.WorldEntityId, row.grade, row.health, row.source))
                    return ResumeGeometryError("creature identity", row.id, row.position);
                if (row.source == MonsterSpawnSource.SilenceEvent && !RegisterSilenceActor(actor, row.silenceSequence))
                    return ResumeGeometryError("Silence", row.id, row.position);
                monsters.Add(row.id, actor);
                actor.RestoreTarget(Find(allies, row.targetUnit), row.targetGeneration);
            }
            foreach (var restored in resume.Squad)
            {
                var row = restored.State;
                var actor = allies[row.unitId];
                actor.RestoreTarget(row.worldTarget ? Find(monsters, row.worldTargetId) :
                    Find(allies, row.targetUnit), row.targetGeneration);
                if (row.life != SquadLife.Active) continue;
                command.RestoreOrders(this, actor.InstallationOwner, row, allies, monsters, structures, resume.Entities.Supplies, now);
            }

            if (saved.installationOrders != null)
                foreach (var row in saved.installationOrders)
                    if (!RestoreInstallationOrder(row, allies[row.unit], structures, now))
                        command.ReportSkippedCheckpointOrder(row.unit, row.repair ? "installation repair" : row.recover ? "installation recovery" : "installation placement");

            RestoreTimedCreatureAreas(saved.entities.infiltrationFields, allies, now);
            if (monsterAuraSources.Count > 0 || timedCreatureAreas.Any(field => field.IsMovementArea) ||
                FlareVision.Areas.Any(area => area.MovementSlow > 0))
                foreach (var monster in monsters.Values) monster.AdvanceEnemyMovementStatuses(now);

            foreach (var monster in monsters.Values)
                if (monster.IsAbyssWorm) monster.RefreshAbyssWormPresentation(now);

            RefreshIsolatedLeaderMovement();
            checkpointSelection.RestoreGroups(saved.squad.groups, allies);
            checkpointSelection.Clear();
            foreach (var id in saved.squad.selection) checkpointSelection.SelectSingle(allies[id].InstallationOwner, true);
            if (checkpointSelection.Selected.Count > 0)
                Subtitles.ObserveSelection(checkpointSelection.Selected[0].UnitId, null, null, null, now, allow: false);
            ApplyTreeVariants(saved.entities.treeVariants);
            RestorePyroBurns(saved.entities.pyroBurns, monsters, now);
            if (!RestoreCreatureLinks(saved.entities.creatureLinks, allies)) return CheckpointStatus.Corrupt;
            if (TemporaryRescueMember == null && SideObjectives.Completed(SurvivalObjectiveRules.Rescue))
            {
                var site = SideObjectives.Sites.First(value => value.Id == SurvivalObjectiveRules.Rescue);
                JoinRescueMember(site, site.Point);
            }
            RestoreSilenceEvent(saved.silenceEvent);
            RestoreMonsterDefeatFields(saved.entities.monsterDefeatFields, now);
            RegionalWeatherVisible = true;
            SyncRegionalWeather();
            // Rebuild passive exposure from the restored positions without applying another environmental tick.
            AdvanceWyvernEnvironment(0);
            return CheckpointStatus.Ok;
        }

        private static CheckpointStatus ResumeGeometryError(string kind, string id, Vector3 position)
        {
            Debug.LogWarning($"Map01 could not restore {kind} {id} at {position:F3}.");
            return CheckpointStatus.Corrupt;
        }

        internal static T Find<T>(IReadOnlyDictionary<string, T> byId, string id) where T : class =>
            !string.IsNullOrEmpty(id) && byId.TryGetValue(id, out var target) ? target : null;

        internal void DisableFailedResume()
        {
            enabled = false;
            foreach (var actor in Actors) if (actor != null) actor.gameObject.SetActive(false);
            foreach (var installation in installations) if (installation != null) installation.gameObject.SetActive(false);
        }
    }
}
