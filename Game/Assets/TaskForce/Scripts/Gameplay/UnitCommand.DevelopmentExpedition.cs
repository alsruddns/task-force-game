using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class UnitCommand
    {
        internal DevelopmentExpedition TrainingExpedition => trainingRoster?.Expedition;
        internal SkillResult? DevelopmentBoardingStatus { get; private set; }

        internal bool BoardSelectedDevelopmentRescue()
        {
            var expedition = TrainingExpedition;
            if (DevelopmentTrainingPaused || expedition?.Rescue.CanBoard != true) return false;

            bool accepted = false;
            DevelopmentBoardingStatus = SkillResult.Blocked;
            foreach (var unit in selection.Selected.ToArray())
            {
                if (!CanApproachDevelopmentRescue(unit)) continue;
                trainingRoster.StateFor(unit.DeploymentMember).CancelDevelopmentItem();
                if (TryBoardDevelopmentUnit(unit))
                {
                    accepted = true;
                    DevelopmentBoardingStatus = SkillResult.Applied;
                }
                else if (TryQueuedMove(unit.Navigation, expedition.Rescue.VisibleSite.Value,
                    expedition.Rescue.BoardingRadius, requireContact: true, ordinaryTravel: true,
                    movementFloors: DevelopmentSupplyFloors))
                {
                    CancelDevelopmentResearch(unit, stop: false);
                    expedition.TrackApproach(unit.DeploymentMember.Id);
                    accepted = true;
                    DevelopmentBoardingStatus = SkillResult.Moving;
                }
            }
            return accepted;
        }

        internal void AdvanceDevelopmentExpedition()
        {
            var expedition = TrainingExpedition;
            if (expedition == null) return;
            if (expedition.Rescue.Result != null)
            {
                if (Time.timeScale > 0)
                {
                    foreach (var unit in trainingUnits)
                        if (unit.isActiveAndEnabled) unit.Navigation.Stop();
                    ClearDevelopmentPointAim();
                    SetDevelopmentTrainingPaused(true);
                }
                return;
            }

            foreach (var unit in trainingUnits)
            {
                int id = unit.DeploymentMember.Id;
                if (!expedition.IsApproaching(id)) continue;
                if (CanApproachDevelopmentRescue(unit) && TryBoardDevelopmentUnit(unit))
                    DevelopmentBoardingStatus = SkillResult.Applied;
                else if (!unit.Navigation.HasDestination)
                    expedition.CancelApproach(id);
            }
        }

        private void OnDevelopmentMovementAccepted(SquadUnit unit, bool keepQueuedMoves = false)
        {
            if (!keepQueuedMoves) trainingRoster.StateFor(unit.DeploymentMember).QueuedMoves.Clear();
            CancelDevelopmentItems(unit);
            CancelDevelopmentResearch(unit, stop: false);
            EndDevelopmentPickup(unit, SupplyActionResult.PickupCancelled, stop: false);
            if (TrainingExpedition?.CancelApproach(unit.DeploymentMember.Id) == true)
                DevelopmentBoardingStatus = SkillResult.Cancelled;
        }

        internal bool CancelDevelopmentBoarding(bool stop)
        {
            if (TrainingExpedition == null) return false;
            bool cancelled = false;
            foreach (var unit in selection.Selected)
            {
                if (!TrainingExpedition.CancelApproach(unit.DeploymentMember.Id)) continue;
                if (stop) unit.Navigation.Stop();
                cancelled = true;
            }
            if (cancelled) DevelopmentBoardingStatus = SkillResult.Cancelled;
            return cancelled;
        }

        private bool CanApproachDevelopmentRescue(SquadUnit unit) =>
            unit.isActiveAndEnabled && !unit.HasExtracted && trainingUnits.Contains(unit) &&
            trainingRoster.StateFor(unit.DeploymentMember).Health > 0;

        private bool TryBoardDevelopmentUnit(SquadUnit unit)
        {
            var expedition = TrainingExpedition;
            if (!expedition.Rescue.CanBoard || expedition.Rescue.VisibleSite is not Vector3 site ||
                !ExtractionProgress.IsInside(unit.transform.position, site, expedition.Rescue.BoardingRadius) ||
                !SameDevelopmentInventoryFloor(unit.transform.position, site) || !unit.Navigation.CanReachDirectly(site) ||
                !expedition.Board(unit.DeploymentMember.Id)) return false;

            trainingRoster.StateFor(unit.DeploymentMember).QueuedMoves.Clear();
            CancelDevelopmentResearch(unit, stop: false);
            HideBoardedDevelopmentUnit(unit);
            expedition.Resolve(trainingRoster);
            if (expedition.Rescue.Result != null) AdvanceDevelopmentExpedition();
            else if (selection.Selected.Count == 0 && trainingUnits.FirstOrDefault(CanApproachDevelopmentRescue) is { } next)
                SelectDevelopmentMember(next.DeploymentMember, focusCamera: false);
            return true;
        }

        private static void HideBoardedDevelopmentUnit(SquadUnit unit)
        {
            var movement = unit.Navigation;
            float stamina = movement.CheckpointStamina;
            movement.Stop();
            movement.CancelSprint();
            unit.HasExtracted = true;
            unit.gameObject.SetActive(false);
            movement.RestoreMovementState(new SquadMemberCheckpoint { stamina = stamina }, 0);
        }
    }
}
