using System;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    internal readonly struct WorldRangePreview
    {
        internal readonly Vector3 Origin;
        internal readonly float Distance, Radius;
        internal readonly Vector3? EffectCenter;
        internal readonly string DistanceLabel, EffectLabel;

        internal static float SupportInstallationRadius(Map01Layout map, InstallationKind? kind) => kind switch
        {
            InstallationKind.SupplyStorage => UnitInventory.TransferDistance,
            InstallationKind.RestSite or InstallationKind.FieldInfirmary =>
                FacilityRecoverySettings.Read(map, kind.Value).Radius,
            _ => 0
        };

        internal WorldRangePreview(Vector3 origin, float distance, Vector3? effectCenter, float radius,
            string distanceLabel = "RangePreviewSkill", string effectLabel = "RangePreviewRadius")
        {
            Origin = origin;
            Distance = distance;
            EffectCenter = effectCenter;
            Radius = radius;
            DistanceLabel = distanceLabel;
            EffectLabel = effectLabel;
        }
    }

    public sealed partial class UnitCommand
    {
        private InstalledStructure developmentRangeSite;
        private Guid? developmentRangeReveal;

        internal bool InspectDevelopmentInstallationRange(InstalledStructure site)
        {
            if (!CanInteractDevelopmentInstallation(site) || site.Kind == InstallationKind.Light) return false;
            ClearDevelopmentPointAim();
            developmentRangeSite = site;
            return true;
        }

        internal bool CancelDevelopmentRangeInspection()
        {
            if (developmentRangeSite == null && !developmentRangeReveal.HasValue) return false;
            developmentRangeSite = null;
            developmentRangeReveal = null;
            return true;
        }

        internal WorldRangePreview? ReadDevelopmentRangePreview(Vector3? cursor = null)
        {
            var member = DevelopmentSkillMember;
            if (!DevelopmentTrainingActive || DevelopmentTrainingPaused || developmentPanel?.InvestmentOpen == true ||
                member is not { Health: > 0, DevelopmentActionLocked: false } || selection.Selected[0].HasExtracted) return null;

            Vector3 origin = selection.Selected[0].transform.position;
            if (DevelopmentSupplyFloors is { } floors && floors.FloorAt(origin) > floors.DisplayedFloor) return null;

            if (DevelopmentSupplyAiming)
            {
                if (DevelopmentGearRequestChoosing) return null;
                var slot = supplyAim.Value.Slot;
                return member.ReadSkill(slot).Block == SkillResult.None && member.SkillPreview(slot) is SkillRankData supply
                    ? new WorldRangePreview(origin, supply.Range, null, 0) : null;
            }
            if (DevelopmentInstallationAiming)
            {
                var (_, slot, item) = installationAim.Value;
                if (member.Inventory.IsUsing || (item != null && member.Inventory.At(slot) != item)) return null;
                if (IsTrainingSignalSlot(slot))
                {
                    var rules = member.Design.Signal;
                    int rank = member.Progression.SkillRank(GrowthSkill.W);
                    Vector3? center = cursor is Vector3 signalPoint &&
                        CanPlaceDevelopmentTrainingSignal(member, selection.Selected[0], signalPoint, trainingRoster.Clock)
                        ? signalPoint : null;
                    return new WorldRangePreview(origin, rules.reach, center, rules.radius[rank - 1]);
                }
                if (!DevelopmentInventoryLightAiming)
                {
                    var kind = item?.Definition.Installation;
                    float radius = WorldRangePreview.SupportInstallationRadius(mapPreview, kind);
                    Vector3? center = radius > 0 && cursor is Vector3 point &&
                        CanPlaceDevelopmentInstallation(selection.Selected[0], point, trainingRoster.Clock, kind)
                        ? point : null;
                    return new WorldRangePreview(origin, Encounter.PlacementReach, center, radius);
                }
                return MapPointPreview(origin, cursor, Encounter.InventoryLightRange, item.Definition.Magnitude, planar: true);
            }
            if (DevelopmentSupportAiming)
            {
                var (_, action, slot) = supportAim.Value;
                if (member.ReadSkill(slot).Block != SkillResult.None) return null;
                if (action is DevelopmentAction.ScoutMarker or DevelopmentAction.ScoutLeap &&
                    DevelopmentRosterMember.ScoutSupportSkill(slot).TryRank(member.Progression, out var scout))
                    return action == DevelopmentAction.ScoutMarker
                        ? MapPointPreview(origin, cursor, scout.Range, scout.AreaRadius, requireFloor: true)
                        : new WorldRangePreview(origin, scout.Range, null, 0, "RangePreviewTravel");
                if (action == DevelopmentAction.RadioNetwork &&
                    ClassSkills.RadioNetwork.TryRank(member.Progression, out var radio))
                    return MapPointPreview(origin, cursor, radio.Range, radio.AreaRadius, requireFloor: true);
                if (action == DevelopmentAction.Binoculars)
                    return member.BinocularSkill.TryRank(member.Progression, out var binoculars)
                        ? MapPointPreview(origin, cursor, binoculars.Range, binoculars.AreaRadius, planar: true, requireFloor: true)
                        : null;
                return member.SkillPreview(slot) is SkillRankData data
                    ? MapPointPreview(origin, cursor, data.Range, data.AreaRadius, requireFloor: true,
                        distanceLabel: action == DevelopmentAction.FloorMove ? "RangePreviewTravel" : "RangePreviewSkill")
                    : null;
            }
            if (DevelopmentBioMarkerAiming) return null;
            if (developmentRangeSite is { } site && CanInteractDevelopmentInstallation(site))
            {
                var point = site.transform.position;
                if (site.Kind == InstallationKind.ReconRadar)
                    return new WorldRangePreview(point, 0, point, site.RevealRadius);
                if (site.Kind is InstallationKind.Generator or InstallationKind.SupplyStorage)
                    return new WorldRangePreview(point, UnitInventory.TransferDistance, null, 0, "RangePreviewInteraction");
                float radius = site.RecoveryArea.Radius;
                if (radius > 0 && (site.Kind != InstallationKind.Campfire || TrainingEnvironment.Weather.ActiveKind == WeatherKind.Snow))
                    return new WorldRangePreview(point, 0, point, radius);
                return null;
            }
            if (developmentRangeReveal is Guid id)
            {
                foreach (var area in DevelopmentReveals)
                    if (area.Id == id && area.ExpiresAt > trainingRoster.Clock)
                        return new WorldRangePreview(origin, 0, area.Center, area.Radius);
            }

            if (member.ActiveRadioNetwork is { } network)
                return new WorldRangePreview(origin, 0, network.Center, network.Rank.AreaRadius);
            var ultimate = member.ReadSkill(GrowthSkill.R);
            if (ultimate.Action == DevelopmentAction.MarksmanAura && ultimate.Active)
                return new WorldRangePreview(origin, 0, origin, DevelopmentSupportState.AuraRadius);
            if (DevelopmentBioSelectedCount > 0 && ultimate.Block == SkillResult.None &&
                (ultimate.Action is DevelopmentAction.BioExercise or DevelopmentAction.PyroExercise) &&
                member.SkillPreview(GrowthSkill.R) is SkillRankData exercise)
                return new WorldRangePreview(origin, exercise.Range, null, 0);
            return null;
        }

        private WorldRangePreview MapPointPreview(Vector3 origin, Vector3? cursor, float distance, float radius,
            bool planar = false, bool requireFloor = false, string distanceLabel = "RangePreviewSkill")
        {
            Vector3? center = null;
            if (radius > 0 && cursor is Vector3 point && DevelopmentPointInMap(point) &&
                (!requireFloor || DevelopmentSupplyFloors?.TryResolveAreaFloor(point, out _) == true))
            {
                Vector3 offset = point - origin;
                if (planar) offset.y = 0;
                if (offset.sqrMagnitude <= distance * distance) center = point;
            }
            return new WorldRangePreview(origin, distance, center, radius, distanceLabel);
        }

        private void InspectLatestDevelopmentReveal() => developmentRangeReveal = trainingRoster.Reveals.Areas.Last().Id;
    }
}
