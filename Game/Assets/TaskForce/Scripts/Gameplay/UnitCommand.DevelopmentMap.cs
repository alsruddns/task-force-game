using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class UnitCommand
    {
        private SightOcclusion developmentMapOcclusion;
        private readonly List<(Map01Layout.Region Region, Vector3 Point)> developmentMapRegions = new();
        internal IReadOnlyList<(Map01Layout.Region Region, Vector3 Point)> DevelopmentMapRegions => developmentMapRegions;
        internal Vector3? DevelopmentPublicRescuePoint => TrainingExpedition?.Rescue.VisibleSite;
        internal bool DevelopmentRegionDiscovered(string id) => trainingRoster?.DiscoveredRegions.Contains(id) == true;
        internal bool DevelopmentMapOrdersAvailable => DevelopmentTrainingActive && !DevelopmentTrainingPaused &&
            !DevelopmentExperienceFocused && developmentPanel?.InvestmentOpen != true &&
            !DevelopmentJumpAiming && !DevelopmentBioMarkerAiming && !DevelopmentInstallationAiming &&
            !DevelopmentSupportAiming && !DevelopmentSupplyAiming;

        private void InitializeDevelopmentMap()
        {
            developmentMapOcclusion ??= new SightOcclusion();
            developmentMapRegions.Clear();
            foreach (var region in mapPreview.regions ?? Array.Empty<Map01Layout.Region>())
            {
                if (!mapPreview.TryGetRegion(region.id, out _)) continue;
                var point = MapRoute.TryGround(region.center, out var ground) ? ground
                    : new Vector3(region.center.x, 0, region.center.y);
                developmentMapRegions.Add((region, point));
            }
        }

        internal void UpdateDevelopmentDiscovery()
        {
            if (!DevelopmentTrainingActive || DevelopmentTrainingPaused) return;
            foreach (var site in DevelopmentExplorationObjectives)
                if (!DevelopmentRegionDiscovered(site.Region) && DevelopmentObjectiveVisible(site))
                    trainingRoster.DiscoveredRegions.Add(site.Region);

            foreach (var (region, point) in developmentMapRegions)
            {
                if (DevelopmentRegionDiscovered(region.id)) continue;
                if (CanExploreDevelopmentMapPoint(point))
                    trainingRoster.DiscoveredRegions.Add(region.id);
            }
        }

        internal bool CanExploreDevelopmentMapPoint(Vector3 point) => DevelopmentTrainingActive &&
            (HasDevelopmentReveal(point) || CanSeeDevelopmentRegion(point));

        private bool CanSeeDevelopmentRegion(Vector3 point)
        {
            var floors = DevelopmentSupplyFloors;
            int floor = floors?.FloorAt(point) ?? 1;
            foreach (var unit in trainingUnits)
            {
                if (!unit.isActiveAndEnabled || unit.HasExtracted ||
                    trainingRoster.StateFor(unit.DeploymentMember) is not { Health: > 0 } member) continue;
                Vector3 origin = unit.transform.position;
                int observerFloor = floors?.FloorAt(origin) ?? unit.SightFloor;
                float range = TrainingEnvironment.ExplorationRange(observerFloor, member.NightSightBonus,
                    member.DevelopmentLeaderAura.Sight, member.Design?.Resources?.daySight);
                if (floor <= observerFloor && (point - origin).sqrMagnitude <= range * range &&
                    !DevelopmentExplorationBlocked(origin, point)) return true;
            }
            return false;
        }

        internal bool DevelopmentExplorationBlocked(Vector3 origin, Vector3 point) =>
            developmentMapOcclusion.Blocks(origin, point, includeGround: DevelopmentSupplyFloors != null,
                additionalBlocker: developmentEnvironmentParts?.PassageBlocker) ||
            DevelopmentSupplyFloors?.BlocksSight(origin, point) == true;

        internal bool MoveFromDevelopmentMap(Vector2 world, bool queued = false)
        {
            if (!DevelopmentMapOrdersAvailable || selection.Selected.Count == 0) return false;
            if (!MapRoute.TryGround(world, out var point) || !DevelopmentPointInMap(point))
            {
                RejectInvalidDestination();
                return false;
            }
            return (queued ? QueueSelectedMove(point) : MoveSelected(point)).MovedCount > 0;
        }
    }
}
