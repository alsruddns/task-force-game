using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    internal sealed class DevelopmentResearchApproach
    {
        internal int OwnerId;
        internal string ObjectiveId;
        internal Vector3 Destination;
    }

    internal sealed partial class DevelopmentRoster
    {
        internal SurvivalObjectives ExplorationObjectives { get; private set; }
        internal DevelopmentResearchApproach ResearchApproach { get; set; }
        internal SkillResult? ResearchStatus { get; set; }

        internal void InitializeExplorationObjectives(Map01Layout map)
        {
            // Keep the authored placement and schedule selection for supported contact records.
            ExplorationObjectives ??= new SurvivalObjectives(SurvivalObjectives.FromMap(map, Environment.Capture().Seed)
                .Sites.Where(site => site.Id is SurvivalObjectiveRules.Research or SurvivalObjectiveRules.Rescue));
        }
    }

    public sealed partial class UnitCommand
    {
        internal IReadOnlyList<SurvivalObjectives.Site> DevelopmentExplorationObjectives =>
            trainingRoster?.ExplorationObjectives?.Sites ?? Array.Empty<SurvivalObjectives.Site>();

        internal bool DevelopmentObjectiveVisible(SurvivalObjectives.Site site) =>
            site != null && DevelopmentExplorationObjectives.Contains(site) &&
            site.Available(TrainingEnvironment.Elapsed) &&
            CanExploreDevelopmentMapPoint(site.Point) &&
            (DevelopmentSupplyFloors == null || DevelopmentSupplyFloors.IsExplorationFloorDisplayed(site.Point, site.Floor));

        internal SkillResult? DevelopmentResearchStatus => trainingRoster?.ResearchStatus;

        internal bool CanRecordDevelopmentObjective(SurvivalObjectives.Site site) =>
            CanRequestDevelopmentObjective(site) && HasDevelopmentObjectiveContact(selection.Selected[0], site);

        internal bool RecordDevelopmentObjective(SurvivalObjectives.Site site) =>
            CanRecordDevelopmentObjective(site) && CompleteDevelopmentObjective(site);

        internal bool CanRequestDevelopmentObjective(SurvivalObjectives.Site site) =>
            !DevelopmentTrainingPaused && selection.Selected.Count > 0 && DevelopmentObjectiveVisible(site) &&
            CanApproachDevelopmentObjective(selection.Selected[0]) &&
            (site.Id != SurvivalObjectiveRules.Research || trainingRoster.ResearchApproach == null);

        internal bool RequestDevelopmentResearch(SurvivalObjectives.Site site)
        {
            if (site?.Id != SurvivalObjectiveRules.Research || !CanRequestDevelopmentObjective(site)) return false;
            var unit = selection.Selected[0];
            if (HasDevelopmentObjectiveContact(unit, site))
            {
                if (!CompleteDevelopmentObjective(site)) return false;
                unit.Navigation.Stop();
                OnDevelopmentMovementAccepted(unit);
                trainingRoster.ResearchStatus = SkillResult.Applied;
                return true;
            }

            if (!TryQueuedMove(unit.Navigation, site.Point, settings.supplies.pickupDistance, requireContact: true,
                    movementFloors: DevelopmentSupplyFloors))
            {
                trainingRoster.ResearchStatus = SkillResult.NoPath;
                return false;
            }

            OnDevelopmentMovementAccepted(unit);
            trainingRoster.ResearchApproach = new DevelopmentResearchApproach
            {
                OwnerId = unit.DeploymentMember.Id, ObjectiveId = site.Id, Destination = unit.Navigation.Destination
            };
            trainingRoster.ResearchStatus = SkillResult.Moving;
            return true;
        }

        internal void AdvanceDevelopmentResearch()
        {
            if (DevelopmentTrainingPaused || trainingRoster?.ResearchApproach is not { } order) return;
            var unit = trainingUnits.Find(candidate => candidate.DeploymentMember.Id == order.OwnerId);
            var site = DevelopmentExplorationObjectives.FirstOrDefault(candidate => candidate.Id == order.ObjectiveId);
            if (!CanApproachDevelopmentObjective(unit) || site?.Available(TrainingEnvironment.Elapsed) != true ||
                (unit.Navigation.HasDestination && unit.Navigation.Destination != order.Destination))
            {
                EndDevelopmentResearch(unit, SkillResult.Cancelled, stop: true);
                return;
            }

            if (HasDevelopmentObjectiveContact(unit, site) && CompleteDevelopmentObjective(site))
                EndDevelopmentResearch(unit, SkillResult.Applied, stop: true);
            else if (unit.Navigation.PathFinished(out _))
                EndDevelopmentResearch(unit, SkillResult.NoPath, stop: true);
        }

        internal bool CancelSelectedDevelopmentResearch()
        {
            if (trainingRoster?.ResearchApproach is not { } order) return false;
            var owner = selection.Selected.FirstOrDefault(unit => unit.DeploymentMember.Id == order.OwnerId);
            return owner != null && CancelDevelopmentResearch(owner, stop: true);
        }

        private bool CancelDevelopmentResearch(SquadUnit unit, bool stop)
        {
            if (trainingRoster?.ResearchApproach?.OwnerId != unit.DeploymentMember.Id) return false;
            EndDevelopmentResearch(unit, SkillResult.Cancelled, stop);
            return true;
        }

        private void EndDevelopmentResearch(SquadUnit unit, SkillResult result, bool stop)
        {
            if (stop && unit != null && unit.Navigation.HasDestination &&
                unit.Navigation.Destination == trainingRoster.ResearchApproach.Destination)
                unit.Navigation.Stop();
            trainingRoster.ResearchApproach = null;
            trainingRoster.ResearchStatus = result;
        }

        private bool CanApproachDevelopmentObjective(SquadUnit unit) =>
            unit != null && unit.isActiveAndEnabled && !unit.HasExtracted && TrainingExpedition?.Rescue.Result == null &&
            trainingRoster.StateFor(unit.DeploymentMember) is
                { Health: > 0, DevelopmentActionLocked: false, Inventory: { IsUsing: false } };

        private bool HasDevelopmentObjectiveContact(SquadUnit unit, SurvivalObjectives.Site site) =>
            IsDevelopmentObjectiveContactPoint(unit.transform.position, site) && unit.Navigation.CanReachDirectly(site.Point);

        private bool IsDevelopmentObjectiveContactPoint(Vector3 point, SurvivalObjectives.Site site)
        {
            float range = settings.supplies.pickupDistance;
            return (point - site.Point).sqrMagnitude <= range * range && SameDevelopmentInventoryFloor(point, site.Point);
        }

        private bool CompleteDevelopmentObjective(SurvivalObjectives.Site site)
        {
            if (!site.Complete(TrainingEnvironment.Elapsed)) return false;
            trainingRoster.DiscoveredRegions.Add(site.Region);
            return true;
        }
    }
}
