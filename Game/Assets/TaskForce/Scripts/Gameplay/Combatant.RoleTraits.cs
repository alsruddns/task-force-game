using System;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Combatant
    {
        private double stunnedUntil;

        internal bool HasTrait(CommonTrait trait) => traits?.Equipped(trait) == true;

        internal bool IsStunned(double now) => Enemy && now < stunnedUntil;
        internal double GameStunRemaining(double now) => CheckpointNumber.Remaining(stunnedUntil, now);
        internal void RestoreGameStun(double now, double remaining) => stunnedUntil = now + remaining;

        private void ApplyRoleHitTraits(Combatant target, DamageResult result, double now)
        {
            if (!result.Hit || !target.Enemy || !EligibleForSupport) return;
            if (target.Alive && HasTrait(CommonTrait.RiotStun)) target.ApplyGameStun(now);
            else if (!target.Alive && result.HealthLoss > 0) traits?.RecordCombatInstinctDefeat(now);
        }

        private void ApplyGameStun(double now, double duration = .5)
        {
            stunnedUntil = Math.Max(stunnedUntil, now + duration);
            Halt();
            nextPath = 0;
        }

        internal int EffectiveSkillEnergy(int amount)
        {
            int cost = ClassSkills.TrainingSkillEnergyCost(ClassRole, ClassRank(GrowthSkill.Training), amount);
            return HasTrait(CommonTrait.JavelinEfficiency) ? Math.Max(0, cost - 20) : cost;
        }
        internal double EffectiveSkillCooldown(double seconds) =>
            HasTrait(CommonTrait.JavelinEfficiency) ? Math.Max(0, seconds - 10) : seconds;
        internal int EffectiveCharges(SkillDefinition skill, int charges) =>
            (skill.IsHealing && HasTrait(CommonTrait.HealingCharges) ? Math.Max(2, charges) : charges) +
            ClassSkills.AdditionalTrainingCharges(skill, ClassRank(GrowthSkill.Training));
        internal double ItemRadarEnergyRate => ClassSkills.RadarEnergyPerSecond * (HasTrait(CommonTrait.EfficientRadar) ? .5 : 1);
    }
}
