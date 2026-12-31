using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    internal sealed class DevelopmentLegacySupportCheckpoint
    {
        internal double Health, Energy, Cooldown;
        [System.Runtime.Serialization.OptionalField] internal double SelfAidRemaining, RifleMovementCooldown;
    }

    internal sealed partial class DevelopmentRosterMember
    {
        private double? legacyHealth, legacyEnergy;
        private double legacySupportReadyAt, legacySelfAidReadyAt, rifleMovementReadyAt;
        internal bool HasLegacySupportResources => MatchCoreRules.HasRole(Member.RoleId);
        internal bool UsesBasicResources => HasLegacySupportResources || Design?.Qa21SourceOnly == true;
        internal bool HasBasicSelfAid => Design?.Qa21SourceOnly == true || (HasLegacySupportResources &&
            SkillCatalog.Resolve(Member.RoleId, GrowthSkill.Q, auxiliary: true)?.Id == SkillCatalog.SelfAid.Id);
        internal static SkillDefinition RifleMovementSkill => ClassSkills.Resolve(ClassSkills.Rifleman, GrowthSkill.E);
        private double LegacySelfAidRemaining => CheckpointNumber.Remaining(legacySelfAidReadyAt, clock);
        private double RifleMovementCooldown => CheckpointNumber.Remaining(rifleMovementReadyAt, clock);
        private double LegacyHealthRecovery => (Design?.Resources?.healthRecovery ?? MatchCoreRules.RecoveryPerSecond) +
            Progression.AttributeRank(GrowthAttribute.Health) * GrowthInvestment.RecoveryPerRank;
        internal SkillDefinition BinocularSkill => Member.RoleId == ClassSkills.Scout
            ? ClassSkills.ReconBinoculars : ClassSkills.TrainingBinoculars;

        private double LegacyEnergyRecovery => (Design?.Resources?.energyRecovery ?? MatchCoreRules.RecoveryPerSecond) +
            Progression.AttributeRank(GrowthAttribute.Energy) * GrowthInvestment.RecoveryPerRank +
            Inventory.EnergyPackBonuses.Recovery + (ActiveQa21TrainingBonus?.energyRecovery ?? 0) +
            ClassSkills.RecoveryBonus(Member.RoleId, Progression.SkillRank(GrowthSkill.Training));

        private void AdvanceLegacySupport(double seconds, double energyRecoveryBonus)
        {
            if (!UsesBasicResources || Health <= 0) return;
            RestoreDevelopmentHealth(seconds * LegacyHealthRecovery);
            RestoreDevelopmentEnergy(seconds * (LegacyEnergyRecovery + energyRecoveryBonus));
        }

        private void SpendLegacySupport(SkillRankData rank)
        {
            SpendDevelopmentSupport(rank.Energy);
            legacySupportReadyAt = clock + LegacySupportCooldownDuration(rank);
        }

        private double LegacySupportCooldownDuration(SkillRankData rank) => rank.Cooldown * SupportCooldownFactor;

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

        private InjuryTreatment SelfAidTreatment => ApprovedCommonTraits.SelfAid(HasDevelopmentTrait(CommonTrait.FieldMedic)).Treatment;
        internal int? SelfAidHealingOverride => ApprovedCommonTraits.SelfAid(HasDevelopmentTrait(CommonTrait.FieldMedic)).Healing;
        private bool NeedsLegacySelfAid => Health < MaximumHealth || developmentInjuries.CanTreat(SelfAidTreatment);

        private bool UseLegacySelfAid()
        {
            if (!HasBasicSelfAid || !SkillCatalog.SelfAid.TryRank(Progression, out var rank) || !NeedsLegacySelfAid) return false;
            double healing = SelfAidHealingOverride ??
                (int)Math.Round(rank.Healing * ClassSkills.HealingMultiplier(Member.RoleId, Progression.SkillRank(GrowthSkill.Training)));
            RestoreDevelopmentHealth(healing);
            developmentInjuries.Treat(SelfAidTreatment);
            SpendDevelopmentSupport(rank.Energy);
            legacySelfAidReadyAt = clock + LegacySupportCooldownDuration(rank);
            return true;
        }

        private bool UseRifleMovement()
        {
            if (!RifleMovementSkill.TryRank(Progression, out var rank) ||
                ReceiveDevelopmentMovementBoost(Progression.SkillRank(GrowthSkill.E), rank) != SkillResult.Applied) return false;
            SpendDevelopmentSupport(rank.Energy);
            rifleMovementReadyAt = clock + LegacySupportCooldownDuration(rank);
            return true;
        }

        private DevelopmentLegacySupportCheckpoint CaptureLegacySupport() => !UsesBasicResources ? null : new()
        {
            Health = Health, Energy = Energy, Cooldown = LegacySupportCooldown,
            SelfAidRemaining = LegacySelfAidRemaining, RifleMovementCooldown = RifleMovementCooldown
        };

        private bool RestoreLegacySupport(DevelopmentLegacySupportCheckpoint saved)
        {
            // Earlier files stored the growth data with full baseline resources and no support cooldown.
            if (saved == null) return true;
            var skill = Member.RoleId == ClassSkills.Medic ? ClassSkills.FirstAid :
                Member.RoleId == ClassSkills.Scout ? BinocularSkill : null;
            if (!UsesBasicResources || !CheckpointNumber.Time(saved.Health) || saved.Health > MaximumHealth ||
                !CheckpointNumber.Time(saved.Energy) || saved.Energy > MaximumEnergy ||
                !ValidLegacyCooldown(skill, saved.Cooldown) ||
                !ValidLegacyCooldown(HasBasicSelfAid ? SkillCatalog.SelfAid : null, saved.SelfAidRemaining) ||
                !ValidLegacyCooldown(Member.RoleId == ClassSkills.Rifleman ? RifleMovementSkill : null, saved.RifleMovementCooldown)) return false;
            legacyHealth = saved.Health;
            legacyEnergy = saved.Energy;
            legacySupportReadyAt = clock + saved.Cooldown;
            legacySelfAidReadyAt = clock + saved.SelfAidRemaining;
            rifleMovementReadyAt = clock + saved.RifleMovementCooldown;
            return true;
        }

        private bool ValidLegacyCooldown(SkillDefinition skill, double remaining) => CheckpointNumber.Time(remaining) &&
            (remaining == 0 || (skill != null && skill.TryRank(Progression, out var rank) && remaining <= rank.Cooldown));

        private bool RifleMovementOverlapPending => Member.RoleId == ClassSkills.Rifleman && MobilityEnhancementRemaining > 0;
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
