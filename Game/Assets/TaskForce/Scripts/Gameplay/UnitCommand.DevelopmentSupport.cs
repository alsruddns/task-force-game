using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace TaskForce.Rts
{
    public sealed partial class UnitCommand
    {
        private (DevelopmentRosterMember Owner, DevelopmentAction Action, GrowthSkill Slot)? supportAim;
        internal bool DevelopmentSupportAiming => supportAim.HasValue && supportAim.Value.Owner == DevelopmentSkillMember;
        internal IReadOnlyList<FlareVision.RevealArea> DevelopmentReveals => trainingRoster?.Reveals.Areas;
        internal bool HasDevelopmentReveal(Vector3 point) =>
            trainingRoster?.Reveals.Covers(point, trainingRoster.Clock) == true || DevelopmentInstallationLightCovers(point) ||
            trainingRoster?.UavSupportCovers(point) == true;

        internal (int Sources, double? Bonus) DevelopmentAura(DevelopmentRosterMember target)
        {
            if (!DevelopmentTrainingActive || target == null) return (0, 0);
            var recipient = trainingUnits.Find(unit => unit.DeploymentMember == target.Member);
            if (recipient == null) return (0, 0);
            int sources = 0;
            double bonus = 0;
            foreach (var unit in trainingUnits)
            {
                var source = trainingRoster.StateFor(unit.DeploymentMember);
                double effect = source.AuraAt(unit.transform.position, recipient.transform.position);
                if (effect <= 0) continue;
                sources++;
                bonus = effect;
            }
            return sources > 1 ? (sources, null) : (sources, bonus);
        }

        internal double? DevelopmentCriticalChance(DevelopmentRosterMember target) =>
            target?.BaseCriticalChance + DevelopmentAura(target).Bonus;

        internal bool BeginDevelopmentSupport(GrowthSkill slot)
        {
            var member = DevelopmentSkillMember;
            if (DevelopmentTrainingPaused || member == null) return false;
            var status = member.ReadSkill(slot);
            if (status.Block != SkillResult.None || status.Action is not (DevelopmentAction.MedicAid or DevelopmentAction.MedicRecovery or DevelopmentAction.MedicMovement or
                DevelopmentAction.Revival or DevelopmentAction.ScoutMarker or DevelopmentAction.ScoutLeap or DevelopmentAction.RadioNetwork or DevelopmentAction.Binoculars or DevelopmentAction.FloorMove or DevelopmentAction.PhaseExercise or DevelopmentAction.StormExercise or DevelopmentAction.InfiltrationExercise))
                return false;
            if (status.Action == DevelopmentAction.ScoutMarker &&
                DevelopmentScoutMarkers(member.Member.Id).Active >= Encounter.ReconRadarLimit) return false;
            ClearDevelopmentPointAim();
            member.Inventory.CancelAutomaticRecovery();
            supportAim = (member, status.Action, slot);
            return true;
        }

        internal void ClearDevelopmentPointAim()
        {
            supplyAim = null;
            supportAim = null;
            developmentRemoval = null;
            bioMarkerAim = null;
            installationAim = null;
            developmentJumpOwner = null;
            CancelDevelopmentRangeInspection();
        }

        internal bool CancelDevelopmentSupport()
        {
            if (!DevelopmentSupportAiming)
                return DevelopmentSkillMember is { PendingRadioSlot: GrowthSkill.W } member && member.CancelRadioPreparation();
            supportAim = null;
            return true;
        }

        internal bool ConfirmDevelopmentSupport(Vector3 point)
        {
            var floors = DevelopmentSupplyFloors;
            if (Time.timeScale <= 0 || !DevelopmentSupportAiming || floors == null || !floors.TryResolveAreaFloor(point, out int floor))
                return false;
            var (member, action, _) = supportAim.Value;
            var unit = selection.Selected[0];
            var origin = unit.transform.position;
            bool accepted = action switch
            {
                DevelopmentAction.RadioNetwork => PrepareDevelopmentRadioNetwork(member, unit, point),
                DevelopmentAction.ScoutMarker => TryPlaceDevelopmentScoutMarker(member, unit, point),
                DevelopmentAction.ScoutLeap => TryDevelopmentScoutLeap(member, unit, point),
                DevelopmentAction.Binoculars => member.UseBinoculars(origin, point, trainingRoster.Reveals, trainingRoster.Clock),
                DevelopmentAction.FloorMove => member.UseFloorMove(() => TryDevelopmentFloorMove(unit, point, floor, member.FloorMoveRange)),
                DevelopmentAction.PhaseExercise or DevelopmentAction.StormExercise or DevelopmentAction.InfiltrationExercise => TryDevelopmentAreaExercise(member, action, origin, point),
                _ => false
            };
            if (accepted)
            {
                supportAim = null;
                if (action is DevelopmentAction.Binoculars or DevelopmentAction.ScoutMarker) InspectLatestDevelopmentReveal();
            }
            return accepted;
        }

        private bool TryDevelopmentAreaExercise(DevelopmentRosterMember member, DevelopmentAction action, Vector3 origin, Vector3 point)
        {
            bool phase = action == DevelopmentAction.PhaseExercise;
            var slot = phase ? GrowthSkill.W : GrowthSkill.R;
            if (member.ReadSkill(slot).Block != SkillResult.None || member.SkillPreview(slot) is not SkillRankData data ||
                (point - origin).sqrMagnitude > data.Range * data.Range) return false;

            var markers = trainingRoster.BioExercises.InArea(point, data.AreaRadius).ToArray();
            // Overlap policy for repeated effects on the same exercise marker is not approved.
            if (markers.Length == 0 ||
                markers.Any(marker => phase ? marker.ActionLockRemaining > 0 : marker.StormTicksLeft > 0) ||
                !member.CommitAreaExercise(slot)) return false;
            foreach (var marker in markers)
            {
                if (phase) marker.ApplyPhase(data);
                else marker.ApplyStorm(data);
            }
            return true;
        }

        private bool TryDevelopmentFloorMove(SquadUnit unit, Vector3 point, int floor, float range)
        {
            var floors = DevelopmentSupplyFloors;
            var navigation = unit.Navigation;
            var origin = unit.transform.position;
            if (unit.HasExtracted || floors == null || floor < floors.FloorAt(origin) ||
                !navigation.TryResolveSkillDestination(floors, point, range, .3f, out var landing) ||
                (landing - origin).sqrMagnitude < .0001f) return false;

            var path = new NavMeshPath();
            // Use authored walkable links. Unconnected floors remain unavailable.
            if (!navigation.TryPlan(landing, path) || !navigation.TryApply(landing, path)) return false;
            OnDevelopmentMovementAccepted(unit);
            return true;
        }
    }
}
