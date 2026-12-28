using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01MedicBalanceTests
    {
        [UnityTest]
        public IEnumerator RecoveryUsesStrongestRateRefreshesAndRespectsReinfection()
        {
            yield return Deploy();
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var units = command.SquadMembers;
            var caster = units[0].GetComponent<Combatant>();
            var patient = units[1].GetComponent<Combatant>();
            Assert.That(ClassSkills.InfectionTreatment.TryGetRank(4, out var strong), Is.True);
            Assert.That(ClassSkills.InfectionTreatment.TryGetRank(1, out var weak), Is.True);
            double now = Time.timeAsDouble;
            patient.ReceiveDirectHealthDamage(65);
            Assert.That(patient.TryApplyInjury(Injury.AdvancedInfection, now), Is.True);
            double hp = patient.CurrentHealth;
            Assert.That(caster.ApplyMedicRecovery(patient, strong, now), Is.True);
            Assert.That(patient.IsInfected, Is.False);
            Assert.That(patient.CurrentHealth, Is.EqualTo(hp));
            Assert.That(caster.ApplyMedicRecovery(patient, weak, now + 40), Is.True);
            var matching = patient.MedicRecoveryAt(now + 40);
            Assert.That(matching.Rate, Is.EqualTo(5));
            Assert.That(matching.Remaining, Is.EqualTo(50).Within(.00001));
            Assert.That(caster.ApplyMedicRecovery(patient, strong, now + 5), Is.True);
            Assert.That(patient.MedicRecoveryAt(now + 90).Rate, Is.EqualTo(5));
            Assert.That(patient.MedicRecoveryAt(now + 90).Remaining, Is.EqualTo(5).Within(.00001));
            Assert.That(patient.MedicRecoveryAt(now + 95.01).Rate, Is.EqualTo(2));
            Assert.That(patient.MedicRecoveryAt(now + 100.01).Rate, Is.Zero);

            double expectedRate = patient.RecoveryRate(GrowthAttribute.Health);
            patient.Recover(1);
            Assert.That(patient.CurrentHealth, Is.EqualTo(hp + expectedRate).Within(.001));
            Assert.That(patient.TryApplyInjury(Injury.AdvancedInfection, now), Is.True);
            hp = patient.CurrentHealth;
            patient.Recover(1);
            Assert.That(patient.CurrentHealth, Is.EqualTo(hp));
            Assert.That(patient.MedicRecoveryAt(now).Rate, Is.EqualTo(5));
            Assert.That(caster.ApplyMedicRecovery(patient, weak, now + 6), Is.True);
            Assert.That(patient.IsInfected, Is.False);
            Assert.That(patient.MedicRecoveryAt(now + 6).Rate, Is.EqualTo(5));
        }

        [UnityTest]
        public IEnumerator SavesActiveRecoveryAndUnpaidRevivalCastThenCompletesOnce()
        {
            yield return Deploy();
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var medic = command.SquadMembers[0];
            var fallen = command.SquadMembers[2];
            var healer = medic.GetComponent<Combatant>();
            var corpse = fallen.GetComponent<Combatant>();
            medic.Progression.AwardExperience(100000);
            Assert.That(medic.Progression.InvestSkill(GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(medic.Progression.InvestSkill(GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
            double energy = healer.Energy;
            for (int step = 0; step < 3; step++)
                Assert.That(medic.Progression.InvestSkill(GrowthSkill.Training, step), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(healer.MaximumEnergy, Is.EqualTo(350));
            Assert.That(healer.Energy, Is.EqualTo(energy));

            var origin = new Vector3(-1050, 0, -1200);
            Assert.That(medic.Navigation.TrySpawnPosition(origin, 3, out var casterPoint), Is.True);
            Assert.That(fallen.Navigation.TrySpawnPosition(origin + Vector3.forward * 1.2f, 3, out var corpsePoint), Is.True);
            Assert.That(medic.Navigation.Agent.Warp(casterPoint), Is.True);
            Assert.That(fallen.Navigation.Agent.Warp(corpsePoint), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(medic, false);
            healer.ReceiveDirectHealthDamage(15);
            Assert.That(healer.TryApplyInjury(Injury.Infection, Time.timeAsDouble), Is.True);
            Assert.That(command.UseSkill(medic, ClassSkills.InfectionTreatment, default, false),
                Is.EqualTo(SkillResult.Applied));
            corpse.ReceiveDirectHealthDamage(corpse.CurrentHealth);
            Assert.That(corpse.CanRevive, Is.True, corpse.transform.position.ToString("F4"));
            var request = new SkillTarget(default, corpse);
            Assert.That(command.UseSkill(medic, ClassSkills.Resurrection, request, false), Is.EqualTo(SkillResult.Moving));
            for (double until = Time.realtimeSinceStartupAsDouble + 5;
                 medic.SkillOrders.Result == SkillResult.Moving && Time.realtimeSinceStartupAsDouble < until;)
                yield return null;
            Assert.That(medic.SkillOrders.Result, Is.EqualTo(SkillResult.Preparing));
            energy = healer.Energy;
            command.Issue(Order.Stop);
            Assert.That(medic.SkillOrders.Pending, Is.Zero);
            Assert.That(healer.Energy, Is.EqualTo(energy));
            Assert.That(medic.SkillOrders.Read(ClassSkills.Resurrection, Time.timeAsDouble).Seconds, Is.Zero);
            Assert.That(command.UseSkill(medic, ClassSkills.Resurrection, request, false), Is.EqualTo(SkillResult.Preparing));
            yield return new WaitForSecondsRealtime(.2f);

            var active = command.ActiveEncounter;
            Assert.That(active.CaptureCheckpoint(out var saved), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(saved.squad.members[0].deferred.Single().stage, Is.EqualTo(2));
            Assert.That(saved.squad.members[0].deferred[0].remaining, Is.InRange(0.01, 4));
            Assert.That(saved.squad.members[0].deferred[0].skill, Is.EqualTo("medic-resurrection"));
            Assert.That(saved.squad.members[0].skills.Single(row => row.id == "medic-infection-aid").remaining, Is.Positive);
            Assert.That(saved.squad.members[0].effects.Single().id, Is.EqualTo("medic-recovery-2"));
            string unitId = fallen.UnitId;
            var itemId = fallen.Inventory.At(UnitInventory.ArmorSlot).InstanceId;
            var priorBalance = JsonUtility.FromJson<MapMatchCheckpoint>(JsonUtility.ToJson(saved));
            priorBalance.squad.members[0].balanceRevision = 1;
            priorBalance.squad.members[0].maximumEnergy -= 100;
            Assert.That(active.PreviewCheckpoint(priorBalance, out _), Is.EqualTo(CheckpointStatus.Ok));
            saved.kind = MapMatchCheckpoint.PlayerKind;
            saved.slotName = "Medic test";
            saved = JsonUtility.FromJson<MapMatchCheckpoint>(JsonUtility.ToJson(saved));

            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(Path.Combine(Path.GetTempPath(), "TaskForce-09B-" + Guid.NewGuid().ToString("N")));
            Assert.That(command.ResumePlayerCheckpoint(saved, new TraitProfile()), Is.EqualTo(CheckpointStatus.Ok));
            medic = command.SquadMembers[0];
            fallen = command.SquadMembers[2];
            corpse = fallen.GetComponent<Combatant>();
            healer = medic.GetComponent<Combatant>();
            double now = Time.timeAsDouble;
            double remaining = saved.squad.members[0].deferred[0].remaining;
            Assert.That(healer.MedicRecoveryAt(now).Remaining, Is.EqualTo(saved.squad.members[0].effects[0].remaining).Within(.001));
            Assert.That(healer.MedicRecoveryAt(now).Rate, Is.EqualTo(2));
            Assert.That(healer.MaximumEnergy, Is.EqualTo(350));
            Assert.That(healer.Energy, Is.EqualTo(saved.squad.members[0].energy));
            Assert.That(corpse.IsSquadCorpse, Is.True);
            medic.SkillOrders.Advance(now + remaining - .01);
            Assert.That(corpse.IsSquadCorpse, Is.True);

            medic.SkillOrders.Advance(now + remaining + .01);
            Assert.That(corpse.Alive, Is.True);
            Assert.That(corpse.CurrentHealth, Is.EqualTo(corpse.Maximum * .25));
            Assert.That(corpse.Energy, Is.Zero);
            Assert.That(corpse.Shield, Is.Zero);
            Assert.That(fallen.UnitId, Is.EqualTo(unitId));
            Assert.That(fallen.Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(itemId));
            Assert.That(healer.Energy, Is.EqualTo(saved.squad.members[0].energy - 80));
            medic.SkillOrders.Advance(now + remaining + 1);
            Assert.That(healer.Energy, Is.EqualTo(saved.squad.members[0].energy - 80));
            var detail = MatchStatistics.Read(command.ActiveEncounter.Statistics.Capture(command.ActiveEncounter.StatisticsTime));
            Assert.That(detail.members[0].revivedOthers, Is.EqualTo(1));
        }

        private static IEnumerator Deploy()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Medic balance";
            foreach (string button in new[] { "Add Medic (2 max)", "Add Rifleman (3 max)", "Add Rifleman (3 max)", "Leader 1", "Start combat" })
                GameObject.Find(button).GetComponent<Button>().onClick.Invoke();
            yield return null;
        }
    }
}
