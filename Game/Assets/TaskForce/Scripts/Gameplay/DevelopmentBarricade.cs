using UnityEngine;
using UnityEngine.AI;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterMember
    {
        private SkillRecharge barricadeRecharge;
        private static SkillDefinition BarricadeSkill => ClassSkills.EngineerBarricade;

        private DevelopmentSkillStatus ReadBarricadeSkill()
        {
            const DevelopmentAction action = DevelopmentAction.Barricade;
            if (!BarricadeSkill.TryRank(Progression, out var rank)) return new(action, SkillResult.Locked);
            var charges = ReadDevelopmentBarricadeCharges().Value;
            var block = Health <= 0 || DevelopmentActionLocked || Inventory.IsUsing ? SkillResult.Blocked :
                NewSkillsSuppressed ? SkillResult.Silenced :
                charges.Count == 0 ? SkillResult.Cooldown : Energy < rank.Energy ? SkillResult.Energy : SkillResult.None;
            return new(action, block, charges.Seconds);
        }

        internal (int Count, int Maximum, double Seconds)? ReadDevelopmentBarricadeCharges()
        {
            if (Member.RoleId != ClassSkills.Engineer || !BarricadeSkill.TryRank(Progression, out var rank)) return null;
            barricadeRecharge ??= new SkillRecharge();
            barricadeRecharge.Update(clock, rank.Charges, LegacySupportCooldownDuration(rank));
            return (barricadeRecharge.Count, barricadeRecharge.Maximum, CheckpointNumber.Remaining(barricadeRecharge.ReadyAt, clock));
        }

        internal bool CanFinishBarricade(SkillRankData rank) =>
            ReadDevelopmentBarricadeCharges() is { Count: > 0 } && Energy >= rank.Energy;

        internal void SpendDevelopmentBarricade(SkillRankData rank)
        {
            RestoreDevelopmentEnergy(-rank.Energy);
            barricadeRecharge.Spend(clock, LegacySupportCooldownDuration(rank));
        }

        internal bool ValidPendingBarricade(int slot, double remaining) =>
            Member.RoleId == ClassSkills.Engineer && slot >= -Progression.SkillRank(GrowthSkill.Q) && slot < 0 &&
            BarricadeSkill.TryGetRank(-slot, out var rank) && remaining <= rank.Preparation &&
            !DevelopmentActionLocked && CanFinishBarricade(rank);

        internal double DevelopmentBarricadeHealth(SkillRankData rank) => rank.InstallationHealth *
            (Progression.SkillRank(GrowthSkill.Training) >= 3 ? ClassSkills.EngineerInstallationHealthMultiplier : 1);

        internal bool ValidBuiltBarricadeHealth(double health)
        {
            if (Member.RoleId != ClassSkills.Engineer) return false;
            for (int rank = 1; rank <= Progression.SkillRank(GrowthSkill.Q); rank++)
                if (BarricadeSkill.TryGetRank(rank, out var data) &&
                    (health == data.InstallationHealth || health == DevelopmentBarricadeHealth(data)))
                    return true;
            return false;
        }

        private RechargeCheckpoint CaptureBarricadeRecharge() => ReadDevelopmentBarricadeCharges().HasValue
            ? barricadeRecharge.Capture(BarricadeSkill.Id, clock) : null;

        private bool RestoreBarricadeRecharge(RechargeCheckpoint saved)
        {
            if (saved == null) return true;
            if (Member.RoleId != ClassSkills.Engineer || !BarricadeSkill.TryRank(Progression, out var rank) ||
                saved.id != BarricadeSkill.Id || saved.maximum != rank.Charges ||
                saved.remaining > rank.Cooldown || saved.useLockRemaining != 0) return false;
            barricadeRecharge = SkillRecharge.FromCheckpoint(saved, clock);
            return barricadeRecharge != null;
        }
    }

    public sealed partial class UnitCommand
    {
        internal static bool IsDevelopmentSkillBarricade(InstalledStructure site) =>
            site.Kind == InstallationKind.Barricade && site.Item == null;

        internal int DevelopmentBarricadesOwned(int owner)
        {
            int count = 0;
            foreach (var site in DevelopmentInstallations)
                if (site.Active && IsDevelopmentSkillBarricade(site) && site.Owner.DeploymentMember.Id == owner)
                    count++;
            return count;
        }

        internal bool AimDevelopmentBarricade()
        {
            var member = DevelopmentSkillMember;
            if (DevelopmentTrainingPaused || member?.Member.RoleId != ClassSkills.Engineer ||
                selection.Selected[0].HasExtracted || member.ReadSkill(GrowthSkill.Q).Block != SkillResult.None ||
                trainingRoster.InstallationOrders.ContainsKey(member.Member.Id) ||
                DevelopmentBarricadesOwned(member.Member.Id) >= Encounter.BarricadeLimit) return false;
            ClearDevelopmentPointAim();
            installationAim = (member.Member.Id, -1, null);
            return true;
        }

        private bool PrepareDevelopmentBarricade(SquadUnit unit, Vector3 point, float yaw, double now)
        {
            var state = DevelopmentSkillMember;
            if (state.ReadSkill(GrowthSkill.Q).Block != SkillResult.None ||
                !ClassSkills.EngineerBarricade.TryRank(state.Progression, out var rank) ||
                !CanPlaceDevelopmentBarricade(unit, point, yaw, now)) return false;
            installationAim = null;
            unit.Navigation.Stop();
            int owner = state.Member.Id;
            trainingRoster.InstallationCharging.Remove(owner);
            // A negative installation slot stores the selected skill rank. Inventory orders use nonnegative slots.
            int slot = -state.Progression.SkillRank(GrowthSkill.Q);
            trainingRoster.InstallationOrders.Add(owner, DevelopmentBarricadeOrder(slot, point, yaw, now + rank.Preparation));
            return true;
        }

        private static Encounter.InstallationOrder DevelopmentBarricadeOrder(int slot, Vector3 point, float yaw, double endsAt) =>
            new() { Action = Encounter.InstallationAction.Place, Slot = slot, Point = point, Yaw = yaw, EndsAt = endsAt };

        private bool CanPlaceDevelopmentBarricade(SquadUnit unit, Vector3 point, float yaw, double now) =>
            DevelopmentBarricadesOwned(unit.DeploymentMember.Id) < Encounter.BarricadeLimit &&
            Encounter.CanPlaceInstallationAt(DevelopmentSupplyFloors, unit.transform.position, point, now, InstallationKind.Barricade, yaw);

        private void CompleteDevelopmentBarricade(DevelopmentRosterMember state, SquadUnit unit, Encounter.InstallationOrder order, double now)
        {
            if (ClassSkills.EngineerBarricade.TryGetRank(-order.Slot, out var rank) && state.CanFinishBarricade(rank) &&
                CanPlaceDevelopmentBarricade(unit, order.Point, order.Yaw, now) &&
                CreateDevelopmentInstallation(unit, null, order.Point, order.Yaw, barricadeHealth: state.DevelopmentBarricadeHealth(rank)))
                state.SpendDevelopmentBarricade(rank);
        }

        private static void AttachDevelopmentBarricadeBody(GameObject root, float width)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(width * .9f, 1, width * .4f);
            body.transform.localPosition = Vector3.up * .5f;

            var obstacle = root.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = body.transform.localPosition;
            obstacle.size = body.transform.localScale;
            obstacle.carving = true;
        }
    }
}
