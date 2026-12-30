using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    internal sealed class DevelopmentLegacySupportCheckpoint
    {
        internal double Health, Energy, Cooldown;
    }

    internal sealed partial class DevelopmentRosterMember
    {
        private double? legacyHealth, legacyEnergy;
        private double legacySupportReadyAt;
        internal bool HasLegacySupportResources => Member.RoleId is ClassSkills.Medic or ClassSkills.Scout or ClassSkills.Engineer or ClassSkills.Radio;
        internal SkillDefinition BinocularSkill => Member.RoleId == ClassSkills.Scout
            ? ClassSkills.ReconBinoculars : ClassSkills.TrainingBinoculars;

        private double LegacyEnergyRecovery => MatchCoreRules.RecoveryPerSecond +
            Progression.AttributeRank(GrowthAttribute.Energy) * GrowthInvestment.RecoveryPerRank +
            Inventory.Passive(ItemEffect.EnergyPack) +
            ClassSkills.RecoveryBonus(Member.RoleId, Progression.SkillRank(GrowthSkill.Training));

        private void AdvanceLegacySupport(double seconds)
        {
            if (!HasLegacySupportResources || Health <= 0) return;
            RestoreDevelopmentHealth(seconds * (MatchCoreRules.RecoveryPerSecond +
                Progression.AttributeRank(GrowthAttribute.Health) * GrowthInvestment.RecoveryPerRank));
            RestoreDevelopmentEnergy(seconds * LegacyEnergyRecovery);
        }

        private void SpendLegacySupport(SkillRankData rank)
        {
            RestoreDevelopmentEnergy(-rank.Energy);
            legacySupportReadyAt = clock + LegacySupportCooldownDuration(rank);
        }

        private double LegacySupportCooldownDuration(SkillRankData rank)
        {
            double reduction = Inventory.Passive(ItemEffect.Communications) +
                GrowthInvestment.CooldownReductionAt(Progression.AttributeRank(GrowthAttribute.Mastery));
            return rank.Cooldown * Math.Clamp(1 - reduction - RadioCooldownReduction, 0, 1);
        }

        private double LegacySupportCooldown => CheckpointNumber.Remaining(legacySupportReadyAt, clock);

        internal SkillResult UseDevelopmentFirstAid(DevelopmentRosterMember target)
        {
            var status = ReadSkill(GrowthSkill.Q);
            if (status.Action != DevelopmentAction.MedicAid) return SkillResult.Unsupported;
            if (status.Block != SkillResult.None) return status.Block;
            if (target == null || target.Health <= 0) return SkillResult.InvalidTarget;
            if (!ClassSkills.FirstAid.TryRank(Progression, out var rank)) return SkillResult.Locked;
            bool canTreat = target.developmentInjuries.CanTreat(InjuryTreatment.MedicAid);
            if (target.Health >= target.MaximumHealth && !canTreat) return SkillResult.NoBenefit;

            int healing = (int)Math.Round(rank.Healing *
                ClassSkills.HealingMultiplier(Member.RoleId, Progression.SkillRank(GrowthSkill.Training)));
            target.RestoreDevelopmentHealth(healing);
            target.developmentInjuries.Treat(InjuryTreatment.MedicAid);
            target.ApplyNavigationStats();
            SpendLegacySupport(rank);
            return SkillResult.Applied;
        }

        private DevelopmentLegacySupportCheckpoint CaptureLegacySupport() => !HasLegacySupportResources ? null : new()
        {
            Health = Health, Energy = Energy, Cooldown = LegacySupportCooldown
        };

        private bool RestoreLegacySupport(DevelopmentLegacySupportCheckpoint saved)
        {
            // Earlier files stored the growth data with full baseline resources and no support cooldown.
            if (saved == null) return true;
            var skill = Member.RoleId == ClassSkills.Medic ? ClassSkills.FirstAid :
                Member.RoleId == ClassSkills.Scout ? BinocularSkill : null;
            if (!HasLegacySupportResources || !CheckpointNumber.Time(saved.Health) || saved.Health > MaximumHealth ||
                !CheckpointNumber.Time(saved.Energy) || saved.Energy > MaximumEnergy ||
                !CheckpointNumber.Time(saved.Cooldown) ||
                (saved.Cooldown > 0 && (skill == null || !skill.TryRank(Progression, out var rank) || saved.Cooldown > rank.Cooldown))) return false;
            legacyHealth = saved.Health;
            legacyEnergy = saved.Energy;
            legacySupportReadyAt = clock + saved.Cooldown;
            return true;
        }
    }

    public sealed partial class UnitCommand
    {
        internal bool DevelopmentFirstAidAiming => DevelopmentSupportAiming && supportAim.Value.Action == DevelopmentAction.MedicAid;
        internal bool DevelopmentMedicSupportAiming => DevelopmentSupportAiming &&
            supportAim.Value.Action is DevelopmentAction.MedicAid or DevelopmentAction.MedicRecovery or DevelopmentAction.MedicMovement;

        internal SkillResult ConfirmDevelopmentFirstAid(int targetId) => DevelopmentFirstAidAiming
            ? ConfirmDevelopmentMedicSupport(targetId) : SkillResult.Blocked;

        internal SkillResult ConfirmDevelopmentMedicSupport(int targetId)
        {
            if (DevelopmentTrainingPaused || !DevelopmentMedicSupportAiming) return SkillResult.Blocked;
            var (caster, _, slot) = supportAim.Value;
            var unit = selection.Selected[0];
            var target = trainingUnits.Find(candidate => candidate.DeploymentMember.Id == targetId);
            if (target == null || target.HasExtracted || !target.isActiveAndEnabled ||
                !DevelopmentRosterMember.MedicSupportSkill(slot).TryRank(caster.Progression, out var rank))
                return SkillResult.InvalidTarget;
            Vector3 origin = unit.transform.position, point = target.transform.position;
            if ((point - origin).sqrMagnitude > rank.Range * rank.Range ||
                !SameDevelopmentInventoryFloor(origin, point) ||
                (target != unit && !unit.Navigation.CanReachDirectly(point)))
                return SkillResult.InvalidTarget;
            var recipient = trainingRoster.StateFor(target.DeploymentMember);
            var result = slot == GrowthSkill.Q ? caster.UseDevelopmentFirstAid(recipient)
                : caster.UseDevelopmentMedicEffect(slot, recipient);
            if (result == SkillResult.Applied) supportAim = null;
            return result;
        }
    }
}
