using System;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterMember
    {
        private double signalReadyAt;
        private double SignalCooldown => CheckpointNumber.Remaining(signalReadyAt, clock);
        internal double SignalCooldownDuration => (Design.Signal.cooldown -
            (Progression.SkillRank(GrowthSkill.Training) >= 3 ? Design.Signal.b3CooldownReduction : 0)) * SupportCooldownFactor;

        internal int SignalBaseEnergy => ElectronicSupportBaseEnergy(Design.Signal.energy);

        private int ElectronicSupportBaseEnergy(int baseEnergy)
        {
            int rank = Progression.SkillRank(GrowthSkill.Q);
            int discount = rank == 0 ? 0 : Design.Signal.discountPercent[rank - 1];
            return (int)Math.Ceiling(baseEnergy * (100 - discount) / 100d);
        }

        private DevelopmentSkillStatus ReadTrainingSignal()
        {
            var action = DevelopmentAction.TrainingSignal;
            if (Progression.SkillRank(GrowthSkill.W) < 1) return new(action, SkillResult.Locked);
            var block = Health <= 0 || PracticeInactive || DevelopmentActionLocked || Inventory.IsUsing ? SkillResult.Blocked :
                NewSkillsSuppressed ? SkillResult.Silenced : SignalCooldown > 0 ? SkillResult.Cooldown :
                Energy < QuoteDevelopmentSupport(SignalBaseEnergy).Cost ? SkillResult.Energy : SkillResult.None;
            return new(action, block, SignalCooldown);
        }

        internal void CompleteTrainingSignal()
        {
            SpendDevelopmentSupport(SignalBaseEnergy);
            signalReadyAt = clock + SignalCooldownDuration;
        }

        private bool RestoreSignalCooldown(double remaining)
        {
            if (!CheckpointNumber.Time(remaining) || (remaining > 0 && (Design?.Signal is not { } rules ||
                Progression.SkillRank(GrowthSkill.W) == 0 || remaining > rules.cooldown))) return false;
            signalReadyAt = clock + remaining;
            return true;
        }
    }

    public sealed partial class UnitCommand
    {
        // Inventory slots are nonnegative and the four barricade ranks occupy -1 through -4.
        private const int TrainingSignalAim = -GrowthInvestment.Limit - 1;

        internal bool DevelopmentSignalAiming => DevelopmentInstallationAiming && IsTrainingSignalSlot(installationAim.Value.Slot);

        internal static bool IsTrainingSignalSlot(int slot) => slot <= TrainingSignalAim &&
            slot >= -2 * GrowthInvestment.Limit;

        private static int TrainingSignalRank(int slot) => -slot - GrowthInvestment.Limit;

        internal bool AimDevelopmentTrainingSignal()
        {
            var member = DevelopmentSkillMember;
            if (DevelopmentTrainingPaused || member?.Design?.Signal == null || selection.Selected[0].HasExtracted ||
                member.ReadSkill(GrowthSkill.W).Block != SkillResult.None ||
                trainingRoster.InstallationOrders.ContainsKey(member.Member.Id) || HasActiveTrainingSignal(member.Member.Id)) return false;

            ClearDevelopmentPointAim();
            member.Inventory.CancelAutomaticRecovery();
            installationAim = (member.Member.Id, TrainingSignalAim, null);
            return true;
        }

        private bool HasActiveTrainingSignal(int owner)
        {
            foreach (var site in DevelopmentInstallations)
                if (site.Active && site.Kind == InstallationKind.ReconRadar && site.Owner.DeploymentMember.Id == owner) return true;
            return false;
        }

        private bool CanPlaceDevelopmentTrainingSignal(DevelopmentRosterMember member, SquadUnit unit, Vector3 point, double now)
        {
            var rules = member.Design?.Signal;
            var floors = DevelopmentSupplyFloors;
            var origin = unit.transform.position;
            return rules != null && floors != null && !HasActiveTrainingSignal(member.Member.Id) &&
                (point - origin).sqrMagnitude <= rules.reach * rules.reach && DevelopmentPointInMap(point) &&
                floors.TryResolveAreaFloor(origin, out int originFloor) &&
                floors.TryResolveAreaFloor(point, out int floor) && originFloor == floor &&
                floors.CheckTrainingLandSupportPlacement(point, now) == MapPlacementResult.Placed;
        }

        private bool PrepareDevelopmentTrainingSignal(SquadUnit unit, Vector3 point, float yaw, double now)
        {
            var member = DevelopmentSkillMember;
            if (member.ReadSkill(GrowthSkill.W).Block != SkillResult.None ||
                !CanPlaceDevelopmentTrainingSignal(member, unit, point, now)) return false;

            installationAim = null;
            unit.Navigation.Stop();
            int owner = member.Member.Id;
            trainingRoster.InstallationCharging.Remove(owner);
            int slot = -GrowthInvestment.Limit - member.Progression.SkillRank(GrowthSkill.W);
            trainingRoster.InstallationOrders.Add(owner, TrainingSignalOrder(slot, point, yaw, now + member.Design.Signal.preparation));
            return true;
        }

        private static Encounter.InstallationOrder TrainingSignalOrder(int slot, Vector3 point, float yaw, double endsAt) =>
            new() { Action = Encounter.InstallationAction.Place, Slot = slot, Point = point, Yaw = yaw, EndsAt = endsAt };

        private void CompleteDevelopmentTrainingSignal(DevelopmentRosterMember member, SquadUnit unit,
            Encounter.InstallationOrder order, double now)
        {
            if (member.ReadSkill(GrowthSkill.W).Block != SkillResult.None ||
                !CanPlaceDevelopmentTrainingSignal(member, unit, order.Point, now)) return;
            float radius = member.Design.Signal.radius[TrainingSignalRank(order.Slot) - 1];
            if (CreateDevelopmentInstallation(unit, null, order.Point, order.Yaw, signalRadius: radius))
                member.CompleteTrainingSignal();
        }

        internal bool DevelopmentSignalShowsMarker(DevelopmentBioMarker marker)
        {
            if (!DevelopmentTrainingActive || !marker.SignalPractice) return false;
            foreach (var site in DevelopmentInstallations)
                if (site.Active && site.Kind == InstallationKind.ReconRadar && site.ExpiresAt > trainingRoster.Clock &&
                    (MapRoute.Flat(site.transform.position) - MapRoute.Flat(marker.Point)).sqrMagnitude <= site.RevealRadius * site.RevealRadius)
                    return true;
            return false;
        }

        internal bool RemoveDevelopmentTrainingSignal(InstalledStructure site) =>
            DevelopmentTrainingActive && !DevelopmentTrainingPaused && site != null &&
            site.Kind == InstallationKind.ReconRadar && DevelopmentSkillMember?.Member == site.Owner.DeploymentMember &&
            trainingRoster.Installations.Contains(site) && site.SetDevelopmentSignalRemoved();
    }
}
