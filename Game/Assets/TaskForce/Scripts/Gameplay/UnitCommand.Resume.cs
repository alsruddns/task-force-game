using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class UnitCommand
    {
        private bool restoreAttempted;
        private bool skippedPickupDuringRestore;
        private readonly List<string> skippedCheckpointOrders = new();
        internal IReadOnlyList<string> SkippedCheckpointOrders => skippedCheckpointOrders;

        internal void ReportSkippedCheckpointOrder(string unit, string kind) =>
            skippedCheckpointOrders.Add($"{unit}: {kind}: InvalidTarget");

        internal bool RestoreAttempted => restoreAttempted;

        internal CheckpointStatus ResumeDiagnostic(MapMatchCheckpoint saved, TraitProfile profile) =>
            saved?.kind == MapMatchCheckpoint.DevelopmentKind &&
            (!TraitProfile.RegularProfileAllowed && profile is { IsRegularProfile: false })
                ? ResumeCheckpoint(saved, profile, isolated: true) : CheckpointStatus.Unavailable;

        internal CheckpointStatus ResumePlayerCheckpoint(MapMatchCheckpoint saved, TraitProfile profile) =>
            PlayerSaves != null && profile != null && saved?.CanResume == true &&
            !PlayerSaves.IsClosed(saved.runId, profile)
                ? ResumeCheckpoint(saved, profile, isolated: !profile.IsRegularProfile) : CheckpointStatus.Unavailable;

        internal CheckpointStatus ResumeIsolatedRoleRoster(MapMatchCheckpoint saved, TraitProfile profile) =>
            CanUseIsolatedRoleRoster(profile) && saved?.kind == MapMatchCheckpoint.IsolatedRosterKind
                ? ResumeCheckpoint(saved, profile, isolated: true, isolatedRoster: true) : CheckpointStatus.Unavailable;

        private CheckpointStatus ResumeCheckpoint(MapMatchCheckpoint saved, TraitProfile profile, bool isolated,
            bool isolatedRoster = false)
        {
            if (!HasMapSettlement || encounterStarted || restoreAttempted || SandboxMember != null) return CheckpointStatus.Unavailable;
            var status = saved?.Validate(isolatedRoster) ?? CheckpointStatus.Unavailable;
            if (status != CheckpointStatus.Ok) return status;
            if (!saved.HasResumeState || (saved.entities?.scheduledLoot != null) != scheduledLootQa ||
                (saved.entities?.scheduledLoot?.splitEquipment == true) != scheduledGearQa ||
                (saved.entities?.scheduledLoot?.occupiedSeatQa == true) != scheduledSeatQa)
                return CheckpointStatus.Incompatible;
            if (!MatchMapNotes.Valid(saved.mapNotes, mapPreview.Bounds)) return CheckpointStatus.Corrupt;
            if (!EnsureDeploymentSlots(saved.squad.members.Length))
                return CheckpointStatus.Unavailable;

            float previousScale = Time.timeScale;
            Time.timeScale = 0;
            var staged = gameObject.AddComponent<Encounter>();
            staged.enabled = false;
            restoreAttempted = true;
            EnvironmentPartCheckpoint[] previousParts = null;
            try
            {
                staged.Begin(selection, settings.combat, settings.progression, settings.vision, settings.supplies,
                    settings.infection, settings.MovementSettings.Stamina, FloorRules, coreMatch: true, map: mapPreview,
                    enableRoaming: settings.enableRoaming, enableEvacuation: settings.enableEvacuation,
                    profile: profile, isolatedSettlement: isolated, restoring: saved, scheduledLootQa: scheduledLootQa,
                    scheduledGearQa: scheduledGearQa, scheduledSeatQa: scheduledSeatQa, isolatedRoleRoster: isolatedRoster);
                previousParts = staged.CaptureEnvironmentParts();
                status = staged.Resume(saved, this, settings.formation);
                if (status != CheckpointStatus.Ok) return status;
                staged.CameraBookmarks.Restore(saved.cameraBookmarks);
                staged.MapNotes.Restore(saved.mapNotes);
                TeamName = saved.squad.teamName;
                ActiveEncounter = staged;
                staged.BindExplorationCamera(GetComponent<RtsInputController>()?.CameraController?.ViewCamera);
                staged.AttachEncyclopedia(profile, settings.supplies);
                GetComponent<RtsInputController>()?.CameraController?.RestoreMatchPose(saved.cameraPose);
                encounterStarted = true;
                deploymentFrame = Time.frameCount;
                GetComponent<FormationPanel>()?.CloseDeploymentPanel();
                staged.enabled = true;
                RestoreManualAid(saved.manualAid);
                if (skippedPickupDuringRestore)
                    TargetedSupplyChanged?.Invoke(SupplyActionResult.PickupRestoreSkipped);
                return CheckpointStatus.Ok;
            }
            catch (InvalidOperationException error)
            {
                Debug.LogWarning($"Map01 checkpoint rejected: {error.Message}");
                return CheckpointStatus.Corrupt;
            }
            finally
            {
                if (!encounterStarted)
                {
                    if (previousParts != null) staged.ApplyEnvironmentParts(previousParts);
                    staged.DisableFailedResume();
                }
                Time.timeScale = previousScale;
            }
        }

        private static bool CanResumeAllyApproach(Encounter encounter, SquadUnit unit, SkillDefinition skill,
            Combatant ally, Vector3 approach)
        {
            Vector3 target = ally.transform.position;
            return skill.TryRank(unit.Progression, out var rank) &&
                (approach - target).sqrMagnitude <= rank.Range * rank.Range &&
                encounter.SameSupportFloor(approach, target) &&
                unit.Navigation.CanReachDirectlyFrom(approach, target);
        }

        internal void RestoreOrders(Encounter encounter, SquadUnit unit, SquadMemberCheckpoint saved,
            IReadOnlyDictionary<string, Combatant> allies, IReadOnlyDictionary<string, Combatant> monsters,
            IReadOnlyDictionary<string, InstalledStructure> structures,
            IReadOnlyDictionary<string, SupplyCrate> supplies, double now)
        {
            var queue = unit.SkillOrders;
            var movementFloors = FloorRules ?? encounter.PlacementFloors;
            var deferred = saved.DeferredOrders;
            if (saved.hasDestination && (deferred.Length == 0 || deferred[0].stage != 1) &&
                !RestorePath(unit.Navigation, saved.destination, ordinaryTravel: saved.automaticPickupTravel,
                    validateMovePoint: saved.order == Order.Move))
            {
                unit.GetComponent<Combatant>().ApplyOrder(Order.Stop, null);
                skippedCheckpointOrders.Add($"{unit.UnitId}: move: NoPath");
            }
            foreach (var row in deferred)
            {
                if (row.kind == "move" && !TryResolveMovePoint(unit.Navigation, row.point, out _))
                {
                    if (row.stage == 1) unit.GetComponent<Combatant>().ApplyOrder(Order.Stop, null);
                    ReportSkippedCheckpointOrder(unit.UnitId, row.kind);
                    continue;
                }
                var skill = SkillCatalog.Assigned(saved.role, row.skill);
                if (row.kind == "skill" && skill == null)
                    throw new InvalidOperationException("Saved skill is not assigned to its caster.");
                var ally = Encounter.Find(allies, row.targetUnit);
                var monster = skill?.Target == SkillTargetKind.Monster ? Encounter.Find(monsters, row.targetWorld) : null;
                var structure = Encounter.Find(structures, row.targetWorld);
                var supply = Encounter.Find(supplies, row.targetWorld);
                var evacuation = encounter.Evacuation;
                bool validBoard = row.kind == "boarding" && evacuation.CanBoard &&
                    evacuation.VisibleSite == row.point;
                var objective = row.kind == "objective" ? encounter.ResolveObjectiveOrder(row.targetObjective, row.point) : null;
                Func<SkillResult> pointContact = validBoard ? () => encounter.BoardRescue(unit) :
                    objective != null ? () => encounter.TryObjectiveContact(unit, objective) : null;
                bool clearGroundSupply = row.kind == "clear-supply";
                bool groundPickupContact = supply != null && (clearGroundSupply ||
                    row.kind == "world" && supply.RequiresGroundContact);
                bool allySupportContact = row.kind == "skill" && skill?.RequiresContact == true && ally != null;
                bool contact = row.kind is "boarding" or "recovery" or "objective" || skill?.RequiresContact == true ||
                    groundPickupContact;
                float pointContactRadius = objective != null ? encounter.ObjectiveContactRange : evacuation.BoardingRadius;
                bool pointApproach = row.kind is "boarding" or "objective";
                bool resumedPath = row.stage == 1 && saved.hasDestination &&
                    (!pointApproach || (pointContact != null &&
                        (saved.destination - row.point).sqrMagnitude <= pointContactRadius * pointContactRadius &&
                        encounter.SameSupportFloor(saved.destination, row.point) &&
                        unit.Navigation.CanReachDirectlyFrom(saved.destination, row.point))) &&
                    (!groundPickupContact || unit.Navigation.CanReachDirectlyFrom(saved.destination, supply.Position)) &&
                    (!allySupportContact || CanResumeAllyApproach(encounter, unit, skill, ally, saved.destination)) &&
                    RestorePath(unit.Navigation, saved.destination, contact, row.kind == "move" && saved.automaticPickupTravel,
                        validateMovePoint: row.kind == "move");
                if (!queue.RestoreRequest(row, now, ally, monster, structure, supply,
                    (point, radius) => TryQueuedMove(unit.Navigation, point, radius, contact, ordinaryTravel: row.kind == "move",
                        movementFloors: row.kind == "move" ? movementFloors : null),
                    row.kind == "recovery" ? target => encounter.RecoverCorpseItem(unit, target) == SupplyActionResult.ItemsTransferred : null,
                    pointContact, pointContactRadius,
                    supply == null ? null : clearGroundSupply
                        ? () => encounter.CompleteGroundSupplyClear(unit, supply, row.targetRevision)
                        : () => encounter.TakeTargetedSupply(unit, supply, row.targetRevision),
                    result => TargetedSupplyChanged?.Invoke(result), resumedPath,
                    objective != null ? result => ReportObjectiveResult(objective.Id, result) :
                        validBoard ? ReportRescueApproach : null))
                {
                    if (resumedPath) unit.GetComponent<Combatant>().ApplyOrder(Order.Stop, null);
                    ReportSkippedCheckpointOrder(unit.UnitId, row.kind);
                    skippedPickupDuringRestore |= row.kind == "world";
                }
            }

            bool TryResolveMovePoint(UnitNavigation navigation, Vector3 requested, out Vector3 destination)
            {
                destination = default;
                return mapPreview.Bounds.Contains(MapRoute.Flat(requested)) &&
                    navigation.TrySpawnPosition(requested, settings.MovementSettings.sampleRadius, out destination) &&
                    mapPreview.Bounds.Contains(MapRoute.Flat(destination)) &&
                    (movementFloors == null || movementFloors.AllowsMoveSnap(requested, destination));
            }

            bool RestorePath(UnitNavigation navigation, Vector3 destination, bool contact = false,
                bool ordinaryTravel = false, bool validateMovePoint = false)
            {
                if (validateMovePoint && !TryResolveMovePoint(navigation, destination, out destination)) return false;
                var path = new UnityEngine.AI.NavMeshPath();
                return navigation.TryPlan(destination, path) &&
                    navigation.TryApply(destination, path, fromQueue: true, closeContact: contact,
                        restoring: true, ordinaryTravel: ordinaryTravel);
            }
        }
    }
}
