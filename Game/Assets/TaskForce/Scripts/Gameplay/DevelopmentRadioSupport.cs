using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    internal sealed class DevelopmentRadioCheckpoint
    {
        internal double NetworkCooldown, SupplyCooldown;
        internal DevelopmentRadioPoint Pending, Network;
    }

    [Serializable]
    internal sealed class DevelopmentRadioPoint
    {
        internal GrowthSkill Slot;
        internal int Rank;
        internal Vector3 Point;
        internal double Remaining;
        [System.Runtime.Serialization.OptionalField] internal LogisticsSupplyBundle[] SupplyBundles;
    }

    internal sealed partial class DevelopmentRosterMember
    {
        private double radioNetworkReadyAt, radioSupplyReadyAt;
        private (GrowthSkill Slot, int Rank, Vector3 Point, double EndsAt, LogisticsSupplyBundle[] SupplyBundles)? radioPending, radioNetwork;
        private Func<float> radioReductionAtMember;
        internal float RadioCooldownReduction => radioReductionAtMember?.Invoke() ?? 0;
        internal double SupportCooldownFactor => GrowthInvestment.SkillCooldownFactor(
            Progression.AttributeRank(GrowthAttribute.Mastery), Inventory.Passive(ItemEffect.Communications),
            RadioCooldownReduction, DevelopmentLeaderAura.CooldownReduction) *
            (developmentTraits?.SupportCooldownMultiplier ?? 1);
        internal GrowthSkill? PendingRadioSlot => radioPending?.Slot;
        internal double RadioPreparationRemaining => radioPending is { } pending
            ? CheckpointNumber.Remaining(pending.EndsAt, clock) : 0;
        internal (Vector3 Center, SkillRankData Rank, double Remaining)? ActiveRadioNetwork =>
            radioNetwork is { } network && network.EndsAt > clock &&
                ClassSkills.RadioNetwork.TryGetRank(network.Rank, out var rank)
                ? (network.Point, rank, network.EndsAt - clock) : null;

        internal static SkillDefinition RadioSkill(GrowthSkill slot) => slot == GrowthSkill.W
            ? ClassSkills.RadioNetwork : slot == GrowthSkill.Training ? ClassSkills.RadioSupply : null;

        private DevelopmentSkillStatus ReadRadioSkill(GrowthSkill slot, DevelopmentAction action)
        {
            if (!RadioSkill(slot).TryRank(Progression, out var rank)) return new(action, SkillResult.Locked);
            double cooldown = CheckpointNumber.Remaining(slot == GrowthSkill.W ? radioNetworkReadyAt : radioSupplyReadyAt, clock);
            SkillResult state = PendingRadioSlot == slot ? SkillResult.Preparing :
                Health <= 0 || DevelopmentActionLocked || PendingRadioSlot.HasValue ? SkillResult.Blocked :
                NewSkillsSuppressed ? SkillResult.Silenced :
                cooldown > 0 ? SkillResult.Cooldown :
                Energy < QuoteDevelopmentSupport(rank.Energy).Cost ? SkillResult.Energy :
                slot == GrowthSkill.W && ActiveRadioNetwork.HasValue ? SkillResult.Blocked : SkillResult.None;
            return new(action, state, cooldown);
        }

        internal bool BeginRadioPreparation(GrowthSkill slot, Vector3 point, FarmPolicy supplyPolicy = null)
        {
            if (RadioSkill(slot) is not { } skill || ReadSkill(slot).Block != SkillResult.None ||
                !skill.TryRank(Progression, out var rank)) return false;
            var bundles = slot == GrowthSkill.Training ? RadioSupplyManifest.Capture(supplyPolicy, training: true) : null;
            if (slot == GrowthSkill.Training && bundles == null) return false;
            radioPending = (slot, Progression.SkillRank(slot), point, clock + rank.Preparation, bundles);
            return true;
        }

        internal bool CancelRadioPreparation()
        {
            if (!radioPending.HasValue) return false;
            radioPending = null;
            return true;
        }

        internal bool AdvanceRadioPreparation(Func<Vector3, bool> place, Func<Vector3, LogisticsSupplyBundle[], bool> deliver)
        {
            if (radioPending is not { } pending || RadioPreparationRemaining > 0) return false;
            radioPending = null;
            if (!RadioSkill(pending.Slot).TryGetRank(pending.Rank, out var rank)) return false;
            var quote = QuoteDevelopmentSupport(rank.Energy);
            if (Energy < quote.Cost || !(pending.Slot == GrowthSkill.W ? place(pending.Point) :
                deliver(pending.Point, pending.SupplyBundles))) return false;

            RestoreDevelopmentEnergy(-quote.Cost);
            quote.Commit();
            double readyAt = clock + LegacySupportCooldownDuration(rank);
            if (pending.Slot == GrowthSkill.W)
            {
                radioNetworkReadyAt = readyAt;
                radioNetwork = (GrowthSkill.W, pending.Rank, pending.Point, clock + rank.Duration, null);
            }
            else radioSupplyReadyAt = readyAt;
            return true;
        }

        internal void BindRadioCooldown(Func<float> reduction)
        {
            radioReductionAtMember = reduction;
            if (vitals != null)
            {
                vitals.RadioCooldownReduction = reduction;
                vitals.SupportCooldownFactor = ReadSupportCooldownFactor;
            }
            if (support != null)
            {
                support.RadioCooldownReduction = reduction;
                support.SupportCooldownFactor = ReadSupportCooldownFactor;
            }
            if (logistics != null) logistics.SupportCooldownFactor = ReadSupportCooldownFactor;
            if (demolition != null) demolition.SupportCooldownFactor = ReadSupportCooldownFactor;
        }

        private double ReadSupportCooldownFactor() => SupportCooldownFactor;

        private DevelopmentRadioCheckpoint CaptureRadio() => Member.RoleId != ClassSkills.Radio ? null : new()
        {
            NetworkCooldown = CheckpointNumber.Remaining(radioNetworkReadyAt, clock),
            SupplyCooldown = CheckpointNumber.Remaining(radioSupplyReadyAt, clock),
            Pending = CaptureRadioPoint(radioPending),
            Network = ActiveRadioNetwork.HasValue ? CaptureRadioPoint(radioNetwork) : null
        };

        private DevelopmentRadioPoint CaptureRadioPoint(
            (GrowthSkill Slot, int Rank, Vector3 Point, double EndsAt, LogisticsSupplyBundle[] SupplyBundles)? order) =>
            order is { } value ? new DevelopmentRadioPoint
            {
                Slot = value.Slot, Rank = value.Rank, Point = value.Point, Remaining = CheckpointNumber.Remaining(value.EndsAt, clock),
                SupplyBundles = (LogisticsSupplyBundle[])value.SupplyBundles?.Clone()
            } : null;

        private bool RestoreRadio(DevelopmentRadioCheckpoint saved, Func<Vector3, bool> validPoint)
        {
            if (saved == null) return true;
            if (Member.RoleId != ClassSkills.Radio ||
                !ValidCooldown(GrowthSkill.W, saved.NetworkCooldown) || !ValidCooldown(GrowthSkill.Training, saved.SupplyCooldown) ||
                !ValidPoint(saved.Pending, network: false) || !ValidPoint(saved.Network, network: true) ||
                (saved.Pending?.Slot == GrowthSkill.W && (saved.Network != null || saved.NetworkCooldown > 0)) ||
                (saved.Pending?.Slot == GrowthSkill.Training && saved.SupplyCooldown > 0) ||
                (saved.Pending != null && (Health <= 0 || Inventory.IsUsing))) return false;
            radioNetworkReadyAt = clock + saved.NetworkCooldown;
            radioSupplyReadyAt = clock + saved.SupplyCooldown;
            radioPending = RestorePoint(saved.Pending);
            radioNetwork = RestorePoint(saved.Network);
            return true;

            bool ValidCooldown(GrowthSkill slot, double value) => CheckpointNumber.Time(value) &&
                (value == 0 || (RadioSkill(slot).TryRank(Progression, out var rank) && value <= rank.Cooldown));

            bool ValidPoint(DevelopmentRadioPoint point, bool network)
            {
                if (point == null) return true;
                return (!network || point.Slot == GrowthSkill.W) && validPoint(point.Point) &&
                    RadioSkill(point.Slot) is { } skill && point.Rank <= Progression.SkillRank(point.Slot) &&
                    skill.TryGetRank(point.Rank, out var rank) && CheckpointNumber.Time(point.Remaining) &&
                    (point.Slot == GrowthSkill.Training ? RadioSupplyManifest.AllowsLegacy(point.SupplyBundles, training: true) :
                        point.SupplyBundles == null || point.SupplyBundles.Length == 0) &&
                    (network ? point.Remaining > 0 && point.Remaining <= rank.Duration : point.Remaining <= rank.Preparation);
            }

            (GrowthSkill, int, Vector3, double, LogisticsSupplyBundle[])? RestorePoint(DevelopmentRadioPoint point) => point == null
                ? null : (point.Slot, point.Rank, point.Point, clock + point.Remaining,
                    point.Slot == GrowthSkill.Training ? RadioSupplyManifest.Restore(point.SupplyBundles, training: true) : null);
        }
    }

    public sealed partial class UnitCommand
    {
        internal float DevelopmentRadioReductionAt(Vector3 point)
        {
            float reduction = 0;
            if (!DevelopmentTrainingActive) return reduction;
            foreach (var unit in trainingUnits)
                if (trainingRoster.StateFor(unit.DeploymentMember).ActiveRadioNetwork is { } area &&
                    (area.Center - point).sqrMagnitude <= area.Rank.AreaRadius * area.Rank.AreaRadius)
                    reduction = Mathf.Max(reduction, area.Rank.CooldownReduction);
            return reduction;
        }

        internal bool PrepareDevelopmentRadioNetwork(DevelopmentRosterMember member, SquadUnit unit, Vector3 point)
        {
            if (!CanPlaceDevelopmentInstallation(unit, point, trainingRoster.Clock) ||
                !member.BeginRadioPreparation(GrowthSkill.W, point)) return false;
            unit.Navigation.Stop();
            unit.Navigation.CancelSprint();
            return true;
        }

        internal void AdvanceDevelopmentRadio()
        {
            if (!DevelopmentTrainingActive || DevelopmentTrainingPaused) return;
            foreach (var unit in trainingUnits)
            {
                var member = trainingRoster.StateFor(unit.DeploymentMember);
                if (!member.PendingRadioSlot.HasValue) continue;
                if (!unit.isActiveAndEnabled || unit.HasExtracted || member.Health <= 0 || member.DevelopmentActionLocked ||
                    unit.Inventory.IsUsing || unit.Navigation.HasDestination)
                {
                    member.CancelRadioPreparation();
                    continue;
                }
                member.AdvanceRadioPreparation(
                    point => CanPlaceDevelopmentInstallation(unit, point, trainingRoster.Clock),
                    (point, bundles) => RadioSupplyManifest.Valid(bundles, training: true) &&
                        ResolveDevelopmentSupplyLanding(unit, point).HasValue &&
                        AddDevelopmentSupply(point, Array.ConvertAll(bundles, bundle => (bundle.id, bundle.quantity))));
            }
        }
    }
}
