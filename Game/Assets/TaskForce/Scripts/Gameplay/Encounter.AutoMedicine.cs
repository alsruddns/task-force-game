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

    [Flags]
    internal enum RecoveryItem { None = 0, Hp = 1, Mp = 2, Stamina = 4, All = Hp | Mp | Stamina }

    internal enum RecoveryThreshold { Unset = 0, Quarter = 25, Half = 50, ThreeQuarters = 75 }

    [Serializable]
    internal struct AutomaticRecoveryItems
    {
        public RecoveryItem enabled;
        public RecoveryThreshold hp, mp, stamina;

        internal static readonly RecoveryItem[] Options = { RecoveryItem.Hp, RecoveryItem.Mp, RecoveryItem.Stamina };

        internal RecoveryThreshold Threshold(RecoveryItem item) => item switch
        {
            RecoveryItem.Hp => hp,
            RecoveryItem.Mp => mp,
            RecoveryItem.Stamina => stamina,
            _ => RecoveryThreshold.Unset
        };

        internal void SetThreshold(RecoveryItem item, RecoveryThreshold threshold)
        {
            switch (item)
            {
                case RecoveryItem.Hp: hp = threshold; break;
                case RecoveryItem.Mp: mp = threshold; break;
                case RecoveryItem.Stamina: stamina = threshold; break;
            }
            if (threshold == RecoveryThreshold.Unset) enabled &= ~item;
        }

        internal void ChangeOption(RecoveryItem item, bool changeThreshold)
        {
            var threshold = Threshold(item);
            if (changeThreshold)
                SetThreshold(item, threshold switch
                {
                    RecoveryThreshold.Quarter => RecoveryThreshold.Half,
                    RecoveryThreshold.Half => RecoveryThreshold.ThreeQuarters,
                    RecoveryThreshold.ThreeQuarters => RecoveryThreshold.Unset,
                    _ => RecoveryThreshold.Quarter
                });
            else if (threshold != RecoveryThreshold.Unset)
                enabled ^= item;
        }

        internal bool Valid => (enabled & ~RecoveryItem.All) == 0 &&
            ValidOption(RecoveryItem.Hp) && ValidOption(RecoveryItem.Mp) && ValidOption(RecoveryItem.Stamina);

        private bool ValidOption(RecoveryItem item) => IsThreshold(Threshold(item)) ||
            (Threshold(item) == RecoveryThreshold.Unset && (enabled & item) == 0);

        private static bool IsThreshold(RecoveryThreshold value) =>
            value is RecoveryThreshold.Quarter or RecoveryThreshold.Half or RecoveryThreshold.ThreeQuarters;

        internal static bool Reached(double current, double maximum, RecoveryThreshold threshold) =>
            IsThreshold(threshold) && maximum > 0 && current * 100 <= maximum * (int)threshold;

        internal static RecoveryItem Classify(ItemDefinition definition) => definition == null ? RecoveryItem.None :
            definition.Kind == ItemKind.Treatment ? RecoveryItem.Hp : definition.Effect switch
            {
                ItemEffect.Energy => RecoveryItem.Mp,
                ItemEffect.Stamina => RecoveryItem.Stamina,
                _ => RecoveryItem.None
            };
    }

    public sealed partial class Encounter
    {
        private const double AutoMedicineInterval = .2;
        private double nextAutoMedicine, nextRecoveryItemScan;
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

        internal void AdvanceAutomaticRecoveryItems(double now)
        {
            if (!IsProductionSurvival || MatchEnded || Time.timeScale <= 0 || now < nextRecoveryItemScan) return;
            nextRecoveryItemScan = now + AutoMedicineInterval;
            var command = GetComponent<UnitCommand>();
            if (command == null || !command.AcceptsWorldInput || command.QaRolePreview ||
                GetComponent<FormationPanel>()?.BlocksWorldInput == true) return;
            var input = GetComponent<RtsInputController>();
            foreach (var actor in squadCombatants)
            {
                var unit = actor.InstallationOwner;
                var preferences = unit.AutomaticRecoveryItems;
                if (preferences.enabled == RecoveryItem.None || !actor.CanUseSkill ||
                    !CanHandleInventory(unit)) continue;

                var eligible = RecoveryItem.None;
                foreach (var item in AutomaticRecoveryItems.Options)
                {
                    if ((preferences.enabled & item) == 0) continue;
                    bool reached = item switch
                    {
                        RecoveryItem.Hp => AutomaticRecoveryItems.Reached(actor.CurrentHealth, actor.Maximum, preferences.hp),
                        RecoveryItem.Mp => AutomaticRecoveryItems.Reached(actor.Energy, actor.MaximumEnergy, preferences.mp),
                        _ => AutomaticRecoveryItems.Reached(unit.Navigation.CheckpointStamina, unit.Navigation.StaminaCapacity, preferences.stamina)
                    };
                    if (reached) eligible |= item;
                    else unit.Inventory.ResetRecoverySuppression(item);
                }

                if ((eligible & RecoveryItem.Hp) != 0 && command.HasReservedManualAid(unit, infectionCare: false))
                    eligible &= ~RecoveryItem.Hp;

                if (eligible == RecoveryItem.None || unit.Inventory.IsUsing || unit.SkillOrders.Pending != 0 ||
                    unit.SkillOrders.HandledManualOrderThisFrame || InstallationActionLabel(actor) != null ||
                    actor.CurrentMagazineAction != MagazineAction.None ||
                    unit.Navigation.OccupiedStation != null || input?.HasManualAimFor(unit) == true ||
                    !(actor.Current == Order.Stop ||
                      actor.Current == Order.Move && unit.Navigation.PathFinished(out bool arrived) && arrived)) continue;

                unit.Inventory.TryUseAutomaticRecovery(actor, eligible);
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
                    AutoMedicineRules.FirstAidPriority(patient.HasInjury(Injury.Critical), patient.CanTreat(InjuryTreatment.MedicAid), healthRatio);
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
            if (GetComponent<UnitCommand>()?.HasReservedManualAid(patient.InstallationOwner,
                skill == ClassSkills.InfectionTreatment) == true) return true;

            foreach (var caster in squadCombatants)
                if (caster.CanUseSkill && caster.InstallationOwner.SkillOrders.HasReservedTreatment(skill, patient))
                    return true;
            return false;
        }
    }
}
