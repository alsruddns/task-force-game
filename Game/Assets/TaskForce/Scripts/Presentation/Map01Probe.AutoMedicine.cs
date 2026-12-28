using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool AutoMedicineSmokeRequested =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore10D") >= 0;

        internal static bool DeployAutoMedicalProbe(int count)
        {
            var name = GameObject.Find("Team Name")?.GetComponent<InputField>();
            if (name == null) return false;
            name.text = "Medical support";
            for (int index = 0; index < count; index++)
            {
                string role = index <= 1 ? "Medic (2 max)" : index <= 5 ? "Rifleman (3 max)" : "Scout (4 max)";
                if (!Press("Add " + role)) return false;
            }
            return Press("Leader 1") && Press("Start combat");
        }

        internal static bool PlaceAutoMedicalPatients(UnitCommand command)
        {
            var units = command.SquadMembers;
            Vector3 origin = units[0].transform.position;
            return units[1].Navigation.Agent.Warp(origin + Vector3.right * .5f) &&
                units[2].Navigation.Agent.Warp(origin + Vector3.forward * .5f) &&
                units[3].Navigation.Agent.Warp(origin + Vector3.back * .5f);
        }

        private IEnumerator VerifyAutoMedicinePlayer()
        {
            yield return null;
            bool solo = Array.IndexOf(Environment.GetCommandLineArgs(), "-tfAutoMedicSolo") >= 0;
            var command = GetComponent<UnitCommand>();
            bool deployed = DeployAutoMedicalProbe(solo ? 1 : 8);
            yield return null;
            yield return null;
            if (!deployed || command.ActiveEncounter == null)
            {
                Debug.LogError("TFCORE10D: deployment failed.");
                Application.Quit(2);
                yield break;
            }

            var unit = command.SquadMembers[0];
            var caster = unit.GetComponent<Combatant>();
            var encounter = command.ActiveEncounter;
            unit.Progression.AwardExperience(100);
            unit.Progression.InvestSkill(solo ? GrowthSkill.Training : GrowthSkill.Q, 0);
            if (!solo) unit.Progression.InvestSkill(GrowthSkill.W, 0);
            if (GameObject.Find("Select member 1") == null) Press("Toggle squad roster");
            bool ui = Press("Select member 1") && Press("Unit Details Button") &&
                unit.AutoMedicalSkills == AutoMedicalSkill.None;
            bool treated = false, separate = solo, preserved = false;
            double now = Time.timeAsDouble + 1;
            if (ui && solo)
            {
                caster.ReceiveDirectHealthDamage(120);
                double health = caster.CurrentHealth;
                double energy = caster.Energy;
                ui = Press("Auto self aid");
                caster.SetOrder(Order.Hold);
                encounter.AdvanceAutoMedicine(now);
                preserved = caster.CurrentHealth == health && caster.Energy == energy && caster.Current == Order.Hold;
                yield return null;
                encounter.AdvanceAutoMedicine(now + 1);
                treated = caster.CurrentHealth > health && caster.Energy < energy && caster.Current == Order.Hold;
            }
            else if (ui && PlaceAutoMedicalPatients(command))
            {
                var priority = command.SquadMembers[2].GetComponent<Combatant>();
                var lowerHealth = command.SquadMembers[3].GetComponent<Combatant>();
                priority.TryApplyInjury(Injury.Critical, Time.timeAsDouble);
                priority.TryApplyInjury(Injury.Infection, Time.timeAsDouble);
                lowerHealth.ReceiveDirectHealthDamage(210);
                ui = Press("Auto first aid");
                double energy = caster.Energy;
                var input = GetComponent<RtsInputController>();
                input.PressSkill(GrowthSkill.Q, true);
                encounter.AdvanceAutoMedicine(now);
                preserved = input.AimingSkill && priority.HasInjury(Injury.Critical) && caster.Energy == energy;
                input.HandleEscape();
                encounter.AdvanceAutoMedicine(now + 1);
                treated = !priority.HasInjury(Injury.Critical) && priority.IsInfected &&
                    lowerHealth.CurrentHealth < lowerHealth.Maximum * .5 && caster.Energy == energy - 60;
                ui &= Press("Auto infection care");
                encounter.AdvanceAutoMedicine(now + 2);
                separate = !priority.IsInfected && caster.Energy == energy - 120;
            }
            bool pass = ui && treated && separate && preserved;
            Debug.Log($"TFCORE10D: count={command.SquadMembers.Count}; UI={ui}; treatment={treated}; " +
                $"infectionSeparate={separate}; manualPriority={preserved}; pass={pass}.");
            Application.Quit(pass ? 0 : 2);
        }
    }
}
