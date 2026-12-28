using System;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Combatant
    {
        private double stimulantUntil;
        private SkillRankData stimulant;
        private bool itemRadarEnabled;
        internal string ClassRole => squadMember?.DeploymentMember?.RoleId ?? MatchCoreRules.DefaultRoleId;
        private int ClassRank(GrowthSkill skill) => progression?.SkillRank(skill) ?? 0;

        internal bool StimulantActive => stimulantUntil > 0;
        private bool EligibleForSupport => Alive && !Enemy && squadMember != null && !squadMember.HasExtracted;
        internal bool ItemRadarActive => itemRadarEnabled && EligibleForSupport && CanUseSkill &&
            ClassRole == ClassSkills.Scout && ClassRank(GrowthSkill.E) > 0 && Energy > 0;

        internal bool NeedsSkillTreatment(InjuryTreatment treatment) => EligibleForSupport &&
            (CanTreat(treatment) || (treatment != InjuryTreatment.InfectionCure && CurrentHealth < Maximum));

        // The effect supports valid allies; the skill command owns the approved targeting/range restriction.
        internal bool ApplySkillTreatment(Combatant recipient, InjuryTreatment treatment, int healing)
        {
            if (!EligibleForSupport || !CanUseSkill || recipient == null || !recipient.NeedsSkillTreatment(treatment))
                return false;
            int amount = (int)Math.Round(healing * ClassSkills.HealingMultiplier(ClassRole, ClassRank(GrowthSkill.Training)));
            bool changed = recipient.TryHeal(amount);
            return recipient.TreatInjuries(treatment) || changed;
        }

        internal bool CanApplyStimulant(SkillRankData rank) => EligibleForSupport &&
            (!StimulantActive || (rank.MovementBonus >= stimulant.MovementBonus && rank.IntervalReduction >= stimulant.IntervalReduction));

        internal bool ApplyStimulant(SkillRankData rank, double now)
        {
            if (!CanApplyStimulant(rank)) return false;
            stimulant = rank;
            stimulantUntil = now + rank.Duration;
            RefreshInventoryWalkSpeed();
            return true;
        }

        internal void ToggleItemRadar()
        {
            if (itemRadarEnabled) itemRadarEnabled = false;
            else if (EligibleForSupport && CanUseSkill && ClassRole == ClassSkills.Scout &&
                ClassRank(GrowthSkill.E) > 0 && Energy > 0)
                itemRadarEnabled = true;
        }

        internal bool DetectsItem(Vector3 point) => ItemRadarActive &&
            (transform.position - point).sqrMagnitude <= Mathf.Pow(ClassSkills.RadarRadius(ClassRank(GrowthSkill.E)), 2);

        internal void AdvanceClassSkills(double now, float delta)
        {
            if (StimulantActive && (!EligibleForSupport || now >= stimulantUntil))
            {
                ClearStimulant();
                RefreshInventoryWalkSpeed();
            }
            if (!ItemRadarActive)
            {
                itemRadarEnabled = false;
                return;
            }
            if (delta <= 0) return;
            double visibleEnergy = Math.Ceiling(Energy);
            Energy = Math.Max(0, Energy - delta * ClassSkills.RadarEnergyPerSecond);
            if (Energy == 0) itemRadarEnabled = false;
            if (Math.Ceiling(Energy) != visibleEnergy) HealthChanged?.Invoke();
        }

        private void ClearStimulant()
        {
            stimulantUntil = 0;
            stimulant = default;
        }
    }
}
