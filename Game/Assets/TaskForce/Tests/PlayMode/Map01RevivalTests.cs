using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01RevivalTests
    {
        [UnityTest]
        public IEnumerator OneMeterContactAndShiftApproachRespectCancellationAndCosts()
        {
            yield return Deploy();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var input = Object.FindFirstObjectByType<RtsInputController>();
            var medic = selection.Units[0];
            var member = selection.Units[1];
            var actor = medic.GetComponent<Combatant>();
            var target = member.GetComponent<Combatant>();
            Assert.That(medic.Navigation.Agent.Warp(new Vector3(-1050, 0, -1200)), Is.True);
            Assert.That(member.Navigation.Agent.Warp(new Vector3(-1050, 0, -1199)), Is.True);
            selection.SelectSingle(medic, false);
            yield return new WaitForSeconds(.15f);
            target.ReceiveDirectHealthDamage(115);
            Assert.That(target.TryApplyInjury(Injury.Critical, Time.timeAsDouble), Is.True);
            double mp = actor.Energy;
            double hp = target.CurrentHealth;
            Press("Skill Q");
            Assert.That(input.AimingSkill, Is.True);
            Assert.That(input.SubmitAimedSkill(new SkillTarget(default, target)), Is.EqualTo(SkillResult.Applied));
            Assert.That(target.CurrentHealth, Is.EqualTo(System.Math.Min(target.Maximum, hp + 150)).Within(.001));
            Assert.That(target.ActionBlocked, Is.False);
            Assert.That(actor.Energy, Is.EqualTo(mp - 60));

            Assert.That(member.Navigation.Agent.Warp(new Vector3(-1050, 0, -1198.95f)), Is.True);
            Assert.That(target.TryApplyInjury(Injury.AdvancedInfection, Time.timeAsDouble), Is.True);
            mp = actor.Energy;
            Press("Skill W");
            Assert.That(input.SubmitAimedSkill(new SkillTarget(default, target)), Is.EqualTo(SkillResult.Moving));
            command.Issue(Order.Stop);
            Assert.That(actor.Energy, Is.EqualTo(mp));
            Assert.That(target.IsInfected, Is.True);
            Assert.That(medic.SkillOrders.Read(ClassSkills.InfectionTreatment, Time.timeAsDouble).Seconds, Is.Zero);

            Assert.That(member.Navigation.Agent.Warp(new Vector3(-1050, 0, -1189)), Is.True);
            command.QueueSelectedMove(new Vector3(-1050, 0, -1196));
            input.PressSkill(GrowthSkill.W, append: true);
            input.SubmitAimedSkill(new SkillTarget(default, target));
            Assert.That(actor.Energy, Is.EqualTo(mp));
            yield return null;
            Assert.That(member.Navigation.Agent.Warp(new Vector3(-1050, 0, -1186)), Is.True);
            for (float end = Time.time + 8; medic.SkillOrders.Pending > 0 && Time.time < end;) yield return null;
            Assert.That(medic.SkillOrders.Result, Is.EqualTo(SkillResult.Applied),
                $"Medic {medic.transform.position}, target {member.transform.position}, range {Vector3.Distance(medic.transform.position, member.transform.position):F4}");
            Assert.That(Vector3.Distance(actor.transform.position, target.transform.position), Is.LessThanOrEqualTo(1));
            Assert.That(actor.Energy, Is.EqualTo(mp - 60).Within(3));
            Assert.That(target.IsInfected, Is.False);
        }

        [UnityTest]
        public IEnumerator CorpseKeepsIdentityAndOnlyRemainingInventoryAfterRevival()
        {
            yield return Deploy();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var input = Object.FindFirstObjectByType<RtsInputController>();
            var medic = selection.Units[0];
            var member = selection.Units[1];
            var doctor = medic.GetComponent<Combatant>();
            var target = member.GetComponent<Combatant>();
            var progression = member.Progression;
            var weapon = member.Inventory.At(UnitInventory.PrimarySlot);
            var box = new ItemInstance(ItemDefinition.MagazineBox);
            Assert.That(member.Inventory.TryStore(box), Is.True);
            Assert.That(medic.Navigation.Agent.Warp(new Vector3(-1050, 0, -1200)), Is.True);
            Assert.That(member.Navigation.Agent.Warp(new Vector3(-1050, 0, -1188)), Is.True);

            selection.SelectSingle(member, false);
            Assert.That(progression.InvestSkill(GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
            target.ReceiveDirectHealthDamage(60);
            Assert.That(command.UseSkill(member, SkillCatalog.SelfAid, default, false), Is.EqualTo(SkillResult.Applied));
            var readyAt = Time.timeAsDouble + member.SkillOrders.Read(SkillCatalog.SelfAid, Time.timeAsDouble).Seconds;
            double oldEnergy = target.Energy;
            target.ReceiveFixedAreaDamage(40);
            Map01ClassSkillTests.Inflict(target, Injury.AdvancedBleeding);
            Map01ClassSkillTests.Inflict(target, Injury.Infection);
            int supplyCount = command.ActiveEncounter.SupplyCrates.Count;
            target.Damage(10000);
            Assert.That(command.ActiveEncounter.SupplyCrates.Count, Is.EqualTo(supplyCount));
            Vector3 deathPoint = target.transform.position;
            Assert.That(target.IsSquadCorpse, Is.True);
            Assert.That(selection.Units.Contains(member), Is.True);
            Assert.That(target.Energy, Is.EqualTo(oldEnergy));
            Assert.That(target.Health, Is.Zero);
            var corpseGeneration = new SkillTarget(default, target);
            double pausedCooldown = member.SkillOrders.Read(SkillCatalog.SelfAid, Time.timeAsDouble).Seconds;
            float scale = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(member.SkillOrders.Read(SkillCatalog.SelfAid, Time.timeAsDouble).Seconds, Is.EqualTo(pausedCooldown));
                Assert.That(target.Energy, Is.EqualTo(oldEnergy));
            }
            finally { Time.timeScale = scale; }

            selection.SelectSingle(medic, false);
            yield return new WaitForSeconds(.15f);
            Assert.That(command.RecoverCorpse(target, false), Is.EqualTo(SkillResult.Moving));
            for (float end = Time.time + 8; medic.SkillOrders.Pending > 0 && Time.time < end;) yield return null;
            Assert.That(medic.SkillOrders.Result, Is.EqualTo(SkillResult.Applied),
                $"Medic {medic.transform.position}, target {member.transform.position}, range {Vector3.Distance(medic.transform.position, member.transform.position):F4}");
            Assert.That(medic.Inventory.At(0), Is.SameAs(box));
            Assert.That(member.Inventory.At(0), Is.Null);

            double mp = doctor.Energy;
            Press("Skill R");
            Assert.That(input.AimingSkill, Is.True);
            Assert.That(input.SubmitAimedSkill(corpseGeneration), Is.EqualTo(SkillResult.Moving));
            for (float end = Time.time + 8; medic.SkillOrders.Pending > 0 && Time.time < end;) yield return null;
            Assert.That(medic.SkillOrders.Result, Is.EqualTo(SkillResult.Applied),
                $"Medic {medic.transform.position}, target {member.transform.position}, range {Vector3.Distance(medic.transform.position, member.transform.position):F4}");
            Assert.That(target.Alive, Is.True);
            Assert.That(target.IsSquadCorpse, Is.False);
            Assert.That(Vector3.Distance(deathPoint, target.transform.position), Is.LessThan(.21f));
            Assert.That(target.CurrentHealth, Is.EqualTo(75).Within(.2));
            Assert.That(target.Energy, Is.LessThan(.15));
            Assert.That(target.Shield, Is.Zero);
            Assert.That(member.Navigation.SprintPercent, Is.EqualTo(100));
            Assert.That(target.IsInfected, Is.False);
            Assert.That(target.HasInjury(Injury.AdvancedBleeding), Is.False);
            Assert.That(member.Progression, Is.SameAs(progression));
            Assert.That(member.Inventory.At(UnitInventory.PrimarySlot), Is.SameAs(weapon));
            Assert.That(member.Inventory.At(0), Is.Null);
            Assert.That(medic.Inventory.At(0), Is.SameAs(box));
            Assert.That(doctor.Energy, Is.EqualTo(mp - 80).Within(3));
            Assert.That(medic.SkillOrders.Read(ClassSkills.Resurrection, Time.timeAsDouble).Seconds, Is.EqualTo(180).Within(.5));
            Assert.That(Time.timeAsDouble + member.SkillOrders.Read(SkillCatalog.SelfAid, Time.timeAsDouble).Seconds, Is.EqualTo(readyAt).Within(.02));
            double remaining = member.SkillOrders.Read(SkillCatalog.SelfAid, Time.timeAsDouble).Seconds;
            Assert.That(remaining, Is.LessThan(30).And.GreaterThan(0));
            Assert.That(command.UseSkill(medic, ClassSkills.Resurrection, corpseGeneration, false), Is.EqualTo(SkillResult.InvalidTarget));
        }

        [UnityTest]
        public IEnumerator SeparateFloorsAndUnnavigableCorpseNeverTriggerRemoteSkills()
        {
            yield return Deploy();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var medic = selection.Units[0];
            var member = selection.Units[1];
            var actor = medic.GetComponent<Combatant>();
            var target = member.GetComponent<Combatant>();
            Vector3 firstFloor = new(-1090, 0, -1165);
            Assert.That(medic.Navigation.Agent.Warp(firstFloor), Is.True);
            Assert.That(member.Navigation.Agent.Warp(firstFloor + Vector3.up * 5), Is.True);
            Assert.That(command.ActiveEncounter.SameSupportFloor(actor.transform.position, target.transform.position), Is.False);
            selection.SelectSingle(medic, false);
            target.ReceiveDirectHealthDamage(100);
            double mp = actor.Energy;
            Assert.That(command.UseSkill(medic, ClassSkills.FirstAid, new SkillTarget(default, target), false),
                Is.EqualTo(SkillResult.Moving));
            Assert.That(actor.Energy, Is.EqualTo(mp));
            command.Issue(Order.Stop);
            target.ReceiveDirectHealthDamage(target.CurrentHealth);
            target.transform.position += Vector3.up * 25;
            Assert.That(command.UseSkill(medic, ClassSkills.Resurrection, new SkillTarget(default, target), false),
                Is.EqualTo(SkillResult.NoBenefit));
            Assert.That(actor.Energy, Is.EqualTo(mp));
            Assert.That(medic.SkillOrders.Read(ClassSkills.Resurrection, Time.timeAsDouble).Seconds, Is.Zero);
        }

        [UnityTest]
        public IEnumerator InsufficientEnergyOrInvalidCorpseDoesNotStartCooldown()
        {
            yield return Deploy();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var medic = selection.Units[0];
            var member = selection.Units[1];
            var doctor = medic.GetComponent<Combatant>();
            var target = member.GetComponent<Combatant>();
            Assert.That(medic.Navigation.Agent.Warp(new Vector3(-1050, 0, -1200)), Is.True);
            Assert.That(member.Navigation.Agent.Warp(new Vector3(-1050, 0, -1199)), Is.True);
            selection.SelectSingle(medic, false);
            Assert.That(doctor.TrySpendEnergy(doctor.MaximumEnergy - 79), Is.True);
            target.Damage(10000);
            var corpse = new SkillTarget(default, target);
            Assert.That(command.UseSkill(medic, ClassSkills.Resurrection, corpse, false), Is.EqualTo(SkillResult.Energy));
            Assert.That(doctor.Energy, Is.EqualTo(79));
            Assert.That(medic.SkillOrders.Read(ClassSkills.Resurrection, Time.timeAsDouble).Seconds, Is.Zero);
            Assert.That(target.IsSquadCorpse, Is.True);
            member.HasExtracted = true;
            Assert.That(command.UseSkill(medic, ClassSkills.Resurrection, corpse, false), Is.EqualTo(SkillResult.InvalidTarget));
            Assert.That(doctor.Energy, Is.EqualTo(79));
            Assert.That(medic.SkillOrders.Read(ClassSkills.Resurrection, Time.timeAsDouble).Seconds, Is.Zero);
        }

        private static IEnumerator Deploy()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Revival Test";
            Press("Add Medic (2 max)");
            Press("Add Rifleman (3 max)");
            Press("Leader 1");
            Press("Start combat");
            yield return null;
            var progression = Object.FindFirstObjectByType<UnitSelection>().Units[0].Progression;
            progression.AwardExperience(1000);
            foreach (var slot in new[] { GrowthSkill.Q, GrowthSkill.W, GrowthSkill.E, GrowthSkill.R })
                Assert.That(progression.InvestSkill(slot, 0), Is.EqualTo(InvestmentResult.Applied));
        }

        private static void Press(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();
    }
}
