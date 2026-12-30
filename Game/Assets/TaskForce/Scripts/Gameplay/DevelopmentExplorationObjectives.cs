using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRoster
    {
        internal SurvivalObjectives ExplorationObjectives { get; private set; }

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
            (DevelopmentSupplyFloors == null || site.Floor <= DevelopmentSupplyFloors.DisplayedFloor) &&
            (HasDevelopmentReveal(site.Point) || CanSeeDevelopmentRegion(site.Point));

        internal bool CanRecordDevelopmentObjective(SurvivalObjectives.Site site)
        {
            if (DevelopmentTrainingPaused || TrainingExpedition?.Rescue.Result != null || !DevelopmentObjectiveVisible(site) ||
                DevelopmentSkillMember is not { Health: > 0, DevelopmentActionLocked: false, Inventory: { IsUsing: false } })
                return false;
            var unit = selection.Selected[0];
            float range = settings.supplies.pickupDistance;
            var origin = unit.transform.position;
            return !unit.HasExtracted && unit.isActiveAndEnabled &&
                (origin - site.Point).sqrMagnitude <= range * range &&
                SameDevelopmentInventoryFloor(origin, site.Point) && unit.Navigation.CanReachDirectly(site.Point);
        }

        internal bool RecordDevelopmentObjective(SurvivalObjectives.Site site)
        {
            if (!CanRecordDevelopmentObjective(site) || !site.Complete(TrainingEnvironment.Elapsed)) return false;
            trainingRoster.DiscoveredRegions.Add(site.Region);
            return true;
        }
    }
}
