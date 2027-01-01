using System;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class UnitCommand
    {
        internal DevelopmentTrainingCheckpoint CaptureDevelopmentCheckpoint()
        {
            if (!DevelopmentTrainingActive) return null;
            var checkpoint = trainingRoster.CaptureTraining(trainingUnits, selection.Selected,
                point => DevelopmentSupplyFloors?.FloorAt(point) ?? 1, DevelopmentTrainingPaused,
                developmentEnvironmentParts.Capture(),
                selection.CaptureGroups(unit => DevelopmentRoster.DevelopmentMemberKey(unit.DeploymentMember.Id)));
            checkpoint.ManualAid = CaptureManualAid();
            if (trainingRoster.ResearchApproach is { } research &&
                checkpoint.Members.Any(row => row.Id == research.OwnerId &&
                    (!row.Moving || row.Destination == research.Destination)))
                checkpoint.ResearchApproach = research;
            checkpoint.PickupApproaches = developmentPickupApproaches.Values.Where(approach =>
                checkpoint.Members.Any(row => row.Id == approach.OwnerId &&
                    (!row.Moving || row.Destination == approach.Destination))).ToArray();
            return checkpoint;
        }

        internal bool CanResumeDevelopmentCheckpoint(DevelopmentTrainingCheckpoint saved) =>
            ReadDevelopmentCheckpoint(saved) != null;

        private DevelopmentRoster ReadDevelopmentCheckpoint(DevelopmentTrainingCheckpoint saved)
        {
            if (!HasDevelopmentMap || ActiveEncounter != null || (saved?.ManualAid != null && !saved.ManualAid.Valid)) return null;
            var parts = developmentEnvironmentParts ?? new DevelopmentEnvironmentPartSession(gameObject.scene);
            if (!parts.Matches(saved?.EnvironmentParts, saved?.IncludesPassageStates == true)) return null;
            var restored = DevelopmentRoster.RestoreTraining(saved, settings.formation, DevelopmentStaminaPolicy,
                ResolveDevelopmentItem, DevelopmentPointInMap, mapPreview, settings.supplies.pickupDistance,
                developmentPanel?.ExpandedRoster ?? ExpandedDevelopmentQaRequested);
            var template = selection.Units.FirstOrDefault();
            if (restored == null || template == null || saved.Members.Any(row =>
                !template.Navigation.TrySpawnPosition(row.Position, .35f, out _))) return null;
            if (saved.PickupApproaches is { } orders &&
                (orders.Length > saved.Members.Length || orders.Any(order => order == null ||
                    order.Revision < 0 || order.SupplyId == Guid.Empty || !CheckpointNumber.Vector(order.Destination) ||
                    !saved.Members.Any(row => row.Id == order.OwnerId) || saved.ResearchApproach?.OwnerId == order.OwnerId) ||
                    orders.Select(order => order.OwnerId).Distinct().Count() != orders.Length))
                return null;
            return restored;
        }

        internal DevelopmentRoster RestoreDevelopmentCheckpoint(DevelopmentTrainingCheckpoint saved)
        {
            var restored = ReadDevelopmentCheckpoint(saved);
            if (restored == null) return null;
            var previous = trainingRoster;
            var previousSnapshot = CaptureDevelopmentCheckpoint();
            if (previous != null)
            {
                previous.InstallationRestore = previous.Installations.Select((site, index) =>
                    (previousSnapshot.Installations[index], site.Item, site.Storage)).ToArray();
                previous.InstallationOrderRestore = previousSnapshot.InstallationOrders;
            }
            EndDevelopmentTraining();
            if (BeginDevelopmentTraining(restored) && developmentEnvironmentParts.Restore(saved.EnvironmentParts, saved.IncludesPassageStates) &&
                ApplyDevelopmentPose(saved) && ApplyDevelopmentInstallations() && RestoreDevelopmentScoutMarkers())
            {
                RestoreDevelopmentMovement(saved);
                RestoreManualAid(saved.ManualAid);
                return restored;
            }

            EndDevelopmentTraining();
            if (previous != null && BeginDevelopmentTraining(previous) &&
                developmentEnvironmentParts.Restore(previousSnapshot.EnvironmentParts, previousSnapshot.IncludesPassageStates) && ApplyDevelopmentPose(previousSnapshot) &&
                ApplyDevelopmentInstallations())
            {
                RestoreDevelopmentScoutMarkers();
                RestoreDevelopmentMovement(previousSnapshot);
                RestoreManualAid(previousSnapshot.ManualAid);
            }
            return null;
        }

        private ItemDefinition ResolveDevelopmentItem(string id) => id switch
        {
            "treatment" => ItemDefinition.ForSupply(settings.supplies.treatment),
            "infection-cure" => ItemDefinition.ForSupply(settings.supplies.infectionCure),
            InventoryCatalog.StartingArmorId => DevelopmentStartingArmor,
            _ => DevelopmentSupplySchedule.ResolveSavedCatalogRecord(id) ??
                DevelopmentSupplySchedule.CatalogSupplyRecord(id) ?? InventoryCatalog.FindPickup(id)
        };

        private bool DevelopmentPointInMap(Vector3 point) =>
            CheckpointNumber.Vector(point) && mapPreview.Bounds.Contains(MapRoute.Flat(point));

        private bool ApplyDevelopmentPose(DevelopmentTrainingCheckpoint saved)
        {
            for (int i = 0; i < trainingUnits.Count; i++)
            {
                var unit = trainingUnits[i];
                var movement = unit.Navigation;
                var row = saved.Members[i];
                movement.Stop();
                if (!movement.TrySpawnPosition(row.Position, .35f, out var position) || !movement.Agent.Warp(position))
                    return false;
                unit.SetSightFloor(DevelopmentSupplyFloors?.FloorAt(position) ?? 1);
                movement.RestoreMovementState(new SquadMemberCheckpoint
                {
                    stamina = row.Stamina, sprint = row.Sprint, generalJumpRemaining = row.GeneralJumpRemaining
                }, 0);
                if (TrainingExpedition?.HasBoarded(row.Id) == true) HideBoardedDevelopmentUnit(unit);
                else if (row.PracticeInactive) unit.gameObject.SetActive(false);
            }

            // Recompute proximity-dependent stats from the restored poses before replaying movement.
            RefreshDevelopmentNavigationStats();

            selection.RestoreGroups(saved.Groups, id => trainingUnits.Find(unit =>
                DevelopmentRoster.DevelopmentMemberKey(unit.DeploymentMember.Id) == id));
            selection.Clear();
            foreach (var id in saved.Selected)
                selection.SelectSingle(trainingUnits.Find(unit => unit.DeploymentMember.Id == id), true);
            trainingRoster.Select(trainingUnits.Find(unit => unit.DeploymentMember.Id == saved.Inspected).DeploymentMember);
            if (trainingRoster.Selected != null)
            {
                var inspected = trainingUnits.Find(unit => unit.DeploymentMember == trainingRoster.Selected.Member);
                FindFirstObjectByType<RtsCameraController>()?.FocusMapPoint(inspected.transform.position);
            }
            SetDevelopmentTrainingPaused(saved.Paused);
            return true;
        }

        private void RestoreDevelopmentMovement(DevelopmentTrainingCheckpoint saved)
        {
            skippedCheckpointMoves.Clear();
            trainingRoster.ResearchApproach = null;
            trainingRoster.ResearchStatus = null;
            for (int i = 0; i < trainingUnits.Count; i++)
            {
                var row = saved.Members[i];
                if (saved.ResearchApproach is { } research && research.OwnerId == row.Id)
                {
                    RestoreDevelopmentResearch(trainingUnits[i], row, research);
                    continue;
                }
                var unit = trainingUnits[i];
                var pickup = saved.PickupApproaches?.FirstOrDefault(order => order.OwnerId == row.Id);
                if (pickup != null)
                {
                    RestoreDevelopmentPickup(unit, row, pickup);
                    continue;
                }
                if (!row.Moving) continue;
                var issue = RestoreCheckpointMove(unit.Navigation, row.Destination, DevelopmentSupplyFloors,
                    row.AutomaticPickupTravel, closeContact: TrainingExpedition?.IsApproaching(row.Id) == true);
                if (issue != CheckpointMoveIssue.None) ReportSkippedCheckpointMove(unit, issue);
            }
        }

        private void RestoreDevelopmentResearch(SquadUnit unit, DevelopmentMemberSnapshot row, DevelopmentResearchApproach research)
        {
            var site = DevelopmentExplorationObjectives.FirstOrDefault(candidate =>
                candidate.Id == SurvivalObjectiveRules.Research && candidate.Id == research.ObjectiveId);
            if (!CanApproachDevelopmentObjective(unit) || site?.Available(TrainingEnvironment.Elapsed) != true)
            {
                trainingRoster.ResearchStatus = SkillResult.Cancelled;
                return;
            }

            if (!HasDevelopmentObjectiveContact(unit, site))
            {
                var issue = row.Moving && row.Destination == research.Destination &&
                    IsDevelopmentObjectiveContactPoint(row.Destination, site)
                    ? RestoreCheckpointMove(unit.Navigation, row.Destination, DevelopmentSupplyFloors,
                        ordinaryTravel: false, closeContact: true)
                    : CheckpointMoveIssue.InvalidDestination;
                if (issue != CheckpointMoveIssue.None)
                {
                    ReportSkippedCheckpointMove(unit, issue);
                    trainingRoster.ResearchStatus = SkillResult.NoPath;
                    return;
                }
            }
            trainingRoster.ResearchApproach = new DevelopmentResearchApproach
            {
                OwnerId = row.Id, ObjectiveId = site.Id, Destination = unit.Navigation.Destination
            };
            trainingRoster.ResearchStatus = SkillResult.Moving;
        }
    }
}
