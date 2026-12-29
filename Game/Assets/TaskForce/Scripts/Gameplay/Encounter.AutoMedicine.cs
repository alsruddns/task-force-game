using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    [Flags]
    internal enum AutoMedicalSkill { None = 0, FirstAid = 1, InfectionCare = 2, SelfAid = 4, All = 7 }

    internal enum MedicalReserve { Unset, Zero, Quarter, Half, ThreeQuarters }

    internal static class AutoMedicineRules
    {
        internal static (int Tier, double HealthRatio) FirstAidPriority(bool critical, bool injury, double healthRatio) =>
            (critical ? 0 : injury ? 1 : 2, healthRatio);

        internal static int ReservePercent(MedicalReserve reserve) => reserve == MedicalReserve.Unset ? -1 : ((int)reserve - 1) * 25;

        internal static bool CanSpend(MedicalReserve reserve, double energy, int maximumEnergy, int cost)
        {
            if (energy < cost) return false;
            int percent = ReservePercent(reserve);
            return percent < 0 || (energy - cost) * 100 > maximumEnergy * percent;
        }
    }

    public sealed partial class Encounter
    {
        private const double AutoMedicineInterval = .2;
        private double nextAutoMedicine;
        private readonly HashSet<Combatant> treatedThisPass = new();
        private readonly HashSet<Combatant> curedThisPass = new();

        internal void AdvanceAutoMedicine(double now)
        {
            if (Evacuation == null || MatchEnded || Time.timeScale <= 0 || now < nextAutoMedicine) return;
            nextAutoMedicine = now + AutoMedicineInterval;
            treatedThisPass.Clear();
            curedThisPass.Clear();
            var input = GetComponent<RtsInputController>();
            foreach (var caster in squadCombatants)
            {
                var unit = caster.InstallationOwner;
                if (unit.AutoMedicalSkills == AutoMedicalSkill.None || !caster.CanUseSkill ||
                    unit.SkillOrders.Pending != 0 || unit.SkillOrders.HandledManualOrderThisFrame ||
                    unit.Inventory.IsUsing || caster.CurrentMagazineAction != MagazineAction.None ||
                    installationOrders.ContainsKey(caster) || input?.HasManualAimFor(unit) == true ||
                    caster.Current is Order.Hunt or Order.Attack ||
                    (unit.Navigation.HasDestination && !unit.Navigation.PathFinished(out _))) continue;

                if (caster.ClassRole == ClassSkills.Medic)
                {
                    if ((unit.AutoMedicalSkills & AutoMedicalSkill.FirstAid) != 0 &&
                        TryAutoMedicalTarget(caster, ClassSkills.FirstAid, treatedThisPass, now)) continue;
                    if ((unit.AutoMedicalSkills & AutoMedicalSkill.InfectionCare) != 0 &&
                        TryAutoMedicalTarget(caster, ClassSkills.InfectionTreatment, curedThisPass, now)) continue;
                }

                var selfAid = SkillCatalog.Resolve(caster.ClassRole, GrowthSkill.Q, true);
                if ((unit.AutoMedicalSkills & AutoMedicalSkill.SelfAid) != 0 && selfAid == SkillCatalog.SelfAid &&
                    selfAid != null && !treatedThisPass.Contains(caster) &&
                    (caster.CurrentHealth * 100 <= caster.Maximum * 70 || caster.CanTreat(InjuryTreatment.SelfAid)) &&
                    !IsMedicalTargetReserved(ClassSkills.FirstAid, caster) &&
                    unit.SkillOrders.TryApplyAutomaticMedicine(selfAid, default, unit.AutoMedicalReserve, now))
                    treatedThisPass.Add(caster);
            }
        }

        private bool TryAutoMedicalTarget(Combatant caster, SkillDefinition skill, HashSet<Combatant> treated, double now)
        {
            var unit = caster.InstallationOwner;
            if (!skill.TryRank(unit.Progression, out var rank) ||
                unit.SkillOrders.Read(skill, now).Status != SkillResult.None) return false;

            bool infection = skill == ClassSkills.InfectionTreatment;
            Combatant best = null;
            (int Tier, double Ratio) bestPriority = (int.MaxValue, double.PositiveInfinity);
            foreach (var patient in squadCombatants)
            {
                if (!patient.isActiveAndEnabled || treated.Contains(patient) || (infection && !patient.IsInfected)) continue;
                var target = new SkillTarget(default, patient);
                if (!unit.SkillOrders.CanReachSkillNow(skill, target, rank) ||
                    skill.HasBenefit(caster, target, rank) == false || IsMedicalTargetReserved(skill, patient)) continue;

                double healthRatio = patient.CurrentHealth / patient.Maximum;
                var priority = infection ? (0, healthRatio) :
                    AutoMedicineRules.FirstAidPriority(patient.ActionBlocked, patient.CanTreat(InjuryTreatment.MedicAid), healthRatio);
                if (priority.CompareTo(bestPriority) >= 0) continue;
                best = patient;
                bestPriority = priority;
            }

            if (best == null || (infection && !best.IsInfected) ||
                !unit.SkillOrders.TryApplyAutomaticMedicine(skill, new SkillTarget(default, best), unit.AutoMedicalReserve, now))
                return false;
            treated.Add(best);
            return true;
        }

        private bool IsMedicalTargetReserved(SkillDefinition skill, Combatant patient)
        {
            foreach (var caster in squadCombatants)
                if (caster.CanUseSkill && caster.InstallationOwner.SkillOrders.HasReservedTreatment(skill, patient))
                    return true;
            return false;
        }
    }
}
