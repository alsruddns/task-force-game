using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01InjuryTests
    {
        private static void Inflict(Combatant actor, Injury injury)
        {
            float[] weights = new float[InjuryRules.Count];
            weights[(int)injury] = 1;
            actor.ReceiveAttack(new AttackProfile(1, 1), 1, 0, 0, 1, 0, true,
                injuryProfile: new InjuryProfile { overrideChance = true, chance = 1, weights = weights });
        }

        [UnityTest]
        public IEnumerator InjuriesChangeMovementAndSightAndOnlyTheMatchingTreatmentIsConsumed()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            Map01WeatherTests.SetWeather(command.ActiveEncounter);
            command.ActiveEncounter.WorldTime.TryRestore(new WorldTimeState(0));
            var unit = selection.Units[0];
            selection.SelectSingle(unit, false);
            var actor = unit.GetComponent<Combatant>();
            Assert.That(command.InvestAttribute(unit, GrowthAttribute.Mobility, 0), Is.EqualTo(InvestmentResult.Applied));
            for (int i = selection.Units.Count - 1; i > 0; i--) selection.Units[i].gameObject.SetActive(false);
            var vision = new SquadVision(selection, command.ActiveEncounter.VisionSettings);
            Vector3? distantPoint = null;
            foreach (Vector3 direction in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            {
                Vector3 point = unit.transform.position + direction * 60;
                if (vision.CanSee(point, Time.timeAsDouble)) { distantPoint = point; break; }
            }
            Assert.That(distantPoint.HasValue, Is.True);
            double starts = Time.timeAsDouble;
            Inflict(actor, Injury.Infection);
            Assert.That(actor.IsInfected, Is.False);
            actor.ReceiveFixedAreaDamage(40);
            actor.ReceiveAttack(new AttackProfile(80, 80, 0), 1, 0, 0, 0, 0, true);
            Assert.That(actor.IsInfected, Is.False);
            Inflict(actor, Injury.ArmFracture);
            Inflict(actor, Injury.LegFracture);
            Inflict(actor, Injury.Concussion);
            Inflict(actor, Injury.Minor);
            Inflict(actor, Injury.AdvancedInfection);
            Assert.That(unit.Navigation.Agent.speed, Is.EqualTo(27.45).Within(.001));
            Assert.That(actor.CanSprintOrJump, Is.False);
            Assert.That(actor.SprintCost, Is.EqualTo(1.15).Within(.001));
            Assert.That(actor.AttackRange, Is.EqualTo(150));
            Assert.That(actor.AttackInterval, Is.EqualTo(.52).Within(.001));
            Assert.That(actor.AttackProfile.Accuracy, Is.EqualTo(.45).Within(.001));
            Assert.That(actor.SightRange(200), Is.EqualTo(50));
            Assert.That(vision.CanSee(distantPoint.Value, Time.timeAsDouble), Is.False);
            command.ActiveEncounter.WorldTime.TryRestore(new WorldTimeState(180));
            Assert.That(actor.AttackProfile.Accuracy, Is.EqualTo(.40).Within(.001));
            Assert.That(actor.SightRange(150), Is.EqualTo(50));
            Assert.That(vision.CanSee(distantPoint.Value, Time.timeAsDouble, isNight: true), Is.False);

            double hp = actor.CurrentHealth;
            actor.Recover(10);
            Assert.That(actor.CurrentHealth, Is.EqualTo(hp));
            actor.AdvanceInjuries(starts + 1.1);
            Assert.That(actor.CurrentHealth, Is.EqualTo(hp - 1));

            var treatment = new TreatmentDefinition { id = command.TreatmentId, healthRestored = 200 };
            var cure = new InfectionCureDefinition { id = command.InfectionCureId };
            Assert.That(unit.Inventory.TryStore(treatment), Is.True);
            Assert.That(unit.Inventory.TryStore(cure), Is.True);
            Assert.That(command.UseTreatment(), Is.EqualTo(SupplyActionResult.Treating));
            Assert.That(command.MoveSelected(unit.transform.position + Vector3.forward * 12).Status, Is.EqualTo(MoveCommandStatus.Success));
            unit.Inventory.AdvanceUse(actor, starts + 2);
            Assert.That(unit.Inventory.Count(treatment.id), Is.EqualTo(1));

            actor.ReceiveDirectHealthDamage(180);
            double before = actor.CurrentHealth;
            Assert.That(command.UseTreatment(), Is.EqualTo(SupplyActionResult.Treating));
            double useStarted = Time.timeAsDouble;
            unit.Inventory.AdvanceUse(actor, useStarted + .49);
            Assert.That(unit.Inventory.Count(treatment.id), Is.EqualTo(1));
            float oldScale = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                double remaining = actor.InjuryRemaining(Injury.AdvancedInfection);
                yield return new WaitForSecondsRealtime(.1f);
                Assert.That(actor.InjuryRemaining(Injury.AdvancedInfection), Is.EqualTo(remaining));
                Assert.That(unit.Inventory.IsUsing, Is.True);
            }
            finally { Time.timeScale = oldScale; }
            unit.Inventory.AdvanceUse(actor, useStarted + .65);
            Assert.That(actor.CurrentHealth, Is.EqualTo(System.Math.Min(actor.Maximum, before + 200)));
            Assert.That(actor.HasInjury(Injury.Concussion), Is.False);
            Assert.That(actor.IsInfected, Is.True);
            Assert.That(unit.Navigation.Agent.speed, Is.EqualTo(30.5).Within(.001));
            Assert.That(vision.CanSee(distantPoint.Value, Time.timeAsDouble), Is.True);
            Assert.That(unit.Inventory.Count(treatment.id), Is.Zero);

            Assert.That(command.UseInfectionCure(), Is.EqualTo(SupplyActionResult.Treating));
            unit.Inventory.AdvanceUse(actor, Time.timeAsDouble + 1.1);
            Assert.That(actor.IsInfected, Is.False);
            Assert.That(unit.Inventory.Count(cure.id), Is.Zero);
        }

        [UnityTest]
        public IEnumerator CriticalCannotActAndOnlyMedicAidCanPreventExpiryDeath()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var unit = selection.Units[0];
            selection.SelectSingle(unit, false);
            var actor = unit.GetComponent<Combatant>();
            actor.ReceiveFixedAreaDamage(40);
            double now = Time.timeAsDouble;
            Inflict(actor, Injury.Critical);
            Inflict(actor, Injury.AdvancedBleeding);
            Assert.That(actor.CanUseSkill, Is.False);
            Assert.That(actor.Current, Is.EqualTo(Order.Stop));
            Assert.That(command.MoveSelected(unit.transform.position + Vector3.forward * 12).MovedCount, Is.Zero);
            Assert.That(command.UseTreatment(), Is.EqualTo(SupplyActionResult.ActionBlocked));
            Assert.That(actor.TreatInjuries(InjuryTreatment.FirstAidItem), Is.True);
            Assert.That(actor.ActionBlocked, Is.True);
            Assert.That(actor.TreatInjuries(InjuryTreatment.MedicAid), Is.True);
            Assert.That(actor.ActionBlocked, Is.False);

            Inflict(actor, Injury.Critical);
            Inflict(actor, Injury.Infection);
            var hud = GameObject.Find("Injury Timers").GetComponent<Text>();
            Assert.That(hud.text, Does.Contain("180"));
            Inflict(actor, Injury.Critical);
            actor.AdvanceInjuries(now + 179.99);
            Assert.That(actor.Alive, Is.True);
            actor.AdvanceInjuries(now + 180);
            Assert.That(actor.Alive, Is.False);
        }
    }
}
