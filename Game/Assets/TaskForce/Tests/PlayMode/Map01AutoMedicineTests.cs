using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01AutoMedicineTests
    {
        [UnityTest]
        public IEnumerator TwoMedicsTreatDifferentTargetsAndInfectionRequiresItsOwnToggle()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            Assert.That(Map01Probe.DeployAutoMedicalProbe(8), Is.True);
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var encounter = command.ActiveEncounter;
            Assert.That(command.SquadMembers.Count, Is.EqualTo(8));
            Assert.That(Map01Probe.PlaceAutoMedicalPatients(command), Is.True);
            var actors = encounter.SquadCombatants;
            var first = actors[0];
            var second = actors[1];
            var critical = actors[2];
            var injury = actors[3];
            foreach (var actor in new[] { first, second })
            {
                var unit = actor.InstallationOwner;
                Assert.That(unit.AutoMedicalSkills, Is.EqualTo(AutoMedicalSkill.None));
                unit.Progression.AwardExperience(100);
                Assert.That(unit.Progression.InvestSkill(GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(unit.Progression.InvestSkill(GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
                unit.AutoMedicalSkills = AutoMedicalSkill.FirstAid;
            }

            double now = Time.timeAsDouble;
            critical.ReceiveDirectHealthDamage(220);
            Assert.That(critical.TryApplyInjury(Injury.Critical, now), Is.True);
            Assert.That(critical.TryApplyInjury(Injury.AdvancedInfection, now), Is.True);
            Assert.That(injury.TryApplyInjury(Injury.Minor, now), Is.True);
            double firstMp = first.Energy, secondMp = second.Energy, criticalHp = critical.CurrentHealth;
            encounter.AdvanceAutoMedicine(now + 1);
            Assert.That(critical.ActionBlocked, Is.False);
            Assert.That(critical.CurrentHealth, Is.EqualTo(criticalHp + 150));
            Assert.That(critical.IsInfected, Is.True);
            Assert.That(injury.HasInjury(Injury.Minor), Is.False);
            Assert.That(first.Energy, Is.EqualTo(firstMp - 60));
            Assert.That(second.Energy, Is.EqualTo(secondMp - 60));

            first.InstallationOwner.AutoMedicalSkills = AutoMedicalSkill.InfectionCare;
            second.InstallationOwner.AutoMedicalSkills = AutoMedicalSkill.InfectionCare;
            encounter.AdvanceAutoMedicine(now + 2);
            Assert.That(critical.IsInfected, Is.False);
            Assert.That(first.Energy, Is.EqualTo(firstMp - 120));
            Assert.That(second.Energy, Is.EqualTo(secondMp - 60));
            Assert.That(critical.MedicRecoveryAt(now).Rate, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator ManualAimMovementAndShiftReservationKeepPriority()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            Assert.That(Map01Probe.DeployAutoMedicalProbe(8), Is.True);
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var encounter = command.ActiveEncounter;
            Assert.That(Map01Probe.PlaceAutoMedicalPatients(command), Is.True);
            var caster = encounter.SquadCombatants[0];
            var patient = encounter.SquadCombatants[2];
            var unit = caster.InstallationOwner;
            double now = Time.timeAsDouble;
            patient.TryApplyInjury(Injury.Critical, now);
            unit.Progression.InvestSkill(GrowthSkill.Q, 0);
            unit.AutoMedicalSkills = AutoMedicalSkill.FirstAid;
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            var input = command.GetComponent<RtsInputController>();
            input.PressSkill(GrowthSkill.Q, true);
            encounter.AdvanceAutoMedicine(now + 1);
            Assert.That(patient.ActionBlocked && input.AimingSkill, Is.True);
            input.HandleEscape();

            Vector3 destination = unit.transform.position + Vector3.right * 12;
            Assert.That(command.MoveSelected(destination).MovedCount, Is.EqualTo(1));
            Assert.That(command.UseSkill(unit, ClassSkills.FirstAid, new SkillTarget(default, patient), true),
                Is.EqualTo(SkillResult.Queued));
            yield return null;
            var order = unit.SkillOrders.CaptureDeferred(now);
            double energy = caster.Energy;
            encounter.AdvanceAutoMedicine(now + 2);
            Assert.That(unit.SkillOrders.Pending, Is.EqualTo(1));
            Assert.That(unit.SkillOrders.CaptureDeferred(now)[0].targetUnit, Is.EqualTo(order[0].targetUnit));
            Assert.That(unit.Navigation.HasDestination, Is.True);
            Assert.That(caster.Energy, Is.EqualTo(energy));
            Assert.That(patient.ActionBlocked, Is.True);
        }

        [UnityTest]
        public IEnumerator ContactAndReserveBlockAutomationButNotValidManualTreatment()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            Assert.That(Map01Probe.DeployAutoMedicalProbe(8), Is.True);
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var encounter = command.ActiveEncounter;
            var caster = encounter.SquadCombatants[0];
            var unit = caster.InstallationOwner;
            var patient = encounter.SquadCombatants[3];
            var point = caster.transform.position;
            double now = Time.timeAsDouble;
            patient.TryApplyInjury(Injury.Critical, now);
            unit.Progression.InvestSkill(GrowthSkill.Q, 0);
            unit.AutoMedicalSkills = AutoMedicalSkill.FirstAid;
            Assert.That(patient.InstallationOwner.Navigation.Agent.Warp(point + Vector3.back * 1.1f), Is.True);
            double energy = caster.Energy;
            encounter.AdvanceAutoMedicine(now + 1);
            Assert.That(patient.ActionBlocked, Is.True);
            Assert.That(caster.Energy, Is.EqualTo(energy));
            Assert.That(patient.InstallationOwner.Navigation.Agent.Warp(point + Vector3.back * .99f), Is.True);
            Assert.That(caster.TrySpendEnergy(caster.Energy - 100), Is.True);
            unit.AutoMedicalReserve = MedicalReserve.Half;
            encounter.AdvanceAutoMedicine(now + 2);
            Assert.That(patient.ActionBlocked, Is.True);
            Assert.That(caster.Energy, Is.EqualTo(100));
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            Assert.That(command.UseSkill(unit, ClassSkills.FirstAid, new SkillTarget(default, patient), false),
                Is.EqualTo(SkillResult.Applied));
            Assert.That(patient.ActionBlocked, Is.False);
            Assert.That(caster.Energy, Is.EqualTo(40));
        }
    }
}
