using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01MagazineTests
    {
        private SquadUnit unit;
        private Combatant actor, target;
        private UnitCommand command;
        private ItemInstance primary;

        [UnitySetUp]
        public IEnumerator Deploy()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Magazine test";
            Press("Add Machine Gunner (4 max)");
            Press("Leader 1");
            Press("Start combat");
            yield return null;

            command = Object.FindFirstObjectByType<UnitCommand>();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            unit = selection.Units[0];
            actor = unit.GetComponent<Combatant>();
            primary = unit.Inventory.At(UnitInventory.PrimarySlot);
            selection.SelectSingle(unit, false);
            var point = new Vector3(-1050, 0, -1200);
            Assert.That(unit.Navigation.Agent.Warp(point), Is.True);
            target = command.ActiveEncounter.SpawnResolved(point + Vector3.right * 20, 10000);
            target.SetOrder(Order.Stop);
            yield return new WaitForSeconds(.15f);
        }

        [UnityTest]
        public IEnumerator MalfunctionBlocksDamageAndRepairNeedsTwoGameSeconds()
        {
            int rounds = actor.LoadedRounds;
            Assert.That(actor.Strike(target, 1, 0, 1, 1, 1, malfunctionRoll: .03).Hit, Is.False);
            Assert.That(actor.LoadedRounds, Is.EqualTo(rounds - 1), "An ordinary miss spends a round.");
            double health = target.CurrentHealth;
            Assert.That(actor.Strike(target, 0, 0, 1, 1, 1, malfunctionRoll: .029).Hit, Is.False);
            Assert.That(actor.HasGameMalfunction, Is.True);
            Assert.That(actor.LoadedRounds, Is.EqualTo(rounds - 1));
            Assert.That(target.CurrentHealth, Is.EqualTo(health));
            Assert.That(actor.Strike(target, 0, 0, 1, 1, 1).Hit, Is.False);
            Assert.That(command.RequestMagazineAction(MagazineAction.Reload), Is.False);

            yield return new WaitForSeconds(.15f);
            Press("Clear Malfunction");
            double started = Time.timeAsDouble;
            Assert.That(actor.CurrentMagazineAction, Is.EqualTo(MagazineAction.Repair));
            Assert.That(command.RequestMagazineAction(MagazineAction.Repair), Is.False);
            Assert.That(actor.MagazineActionSeconds(started), Is.EqualTo(2).Within(.001));
            Assert.That(command.CancelSelectedTreatment(), Is.True);
            Assert.That(actor.HasGameMalfunction, Is.True);
            Press("Clear Malfunction");
            started = Time.timeAsDouble;

            float scale = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                yield return new WaitForSecondsRealtime(.12f);
                actor.AdvanceMagazineAction(started + 10);
                Assert.That(Time.timeAsDouble, Is.EqualTo(started));
                Assert.That(actor.HasGameMalfunction, Is.True);
            }
            finally { Time.timeScale = scale; }

            actor.AdvanceMagazineAction(started + 1.99);
            Assert.That(actor.HasGameMalfunction, Is.True);
            actor.AdvanceMagazineAction(started + 2);
            Assert.That(actor.HasGameMalfunction, Is.False);
            Assert.That(actor.SpareMagazines, Is.EqualTo(8));
            Assert.That(actor.Strike(target, 0, 0, 1, 1, 1).Hit, Is.True);
            Assert.That(actor.LoadedRounds, Is.EqualTo(rounds - 2));
        }

        [Test]
        public void LastRoundStartsAutomaticReloadUsingInvestedRankAndSpendsOnlyAtCompletion()
        {
            unit.Progression.AwardExperience(100000);
            for (int i = 0; i < 2; i++)
                Assert.That(unit.Progression.InvestSkill(GrowthSkill.Training, i), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(actor.LoadedRounds, Is.EqualTo(100));
            while (primary.LoadedRounds > 1) primary.SpendRound();
            double now = Time.timeAsDouble;
            Assert.That(actor.Strike(target, 0, 0, 1, 1, 1).Hit, Is.True);
            Assert.That(actor.LoadedRounds, Is.Zero);
            Assert.That(actor.CurrentMagazineAction, Is.EqualTo(MagazineAction.Reload));
            Assert.That(actor.MagazineActionSeconds(now), Is.EqualTo(2.1).Within(.001));
            actor.AdvanceMagazineAction(now + 2.09);
            Assert.That(actor.SpareMagazines, Is.EqualTo(8));
            Assert.That(actor.LoadedRounds, Is.Zero);
            actor.AdvanceMagazineAction(now + 2.11);
            Assert.That(actor.LoadedRounds, Is.EqualTo(100));
            Assert.That(actor.SpareMagazines, Is.EqualTo(7));

            Assert.That(unit.Inventory.Drop(UnitInventory.ReserveSlot, 7).Length, Is.EqualTo(7));
            while (primary.LoadedRounds > 0) primary.SpendRound();
            Assert.That(actor.Strike(target, 0, 0, 1, 1, 1).Hit, Is.False);
            Assert.That(actor.CurrentMagazineAction, Is.EqualTo(MagazineAction.None));
            Assert.That(command.RequestMagazineAction(MagazineAction.Reload), Is.False);
        }

        [Test]
        public void ManualReloadDiscardsRemainderOnlyWhenCommittedAndCannotSurviveOwnerStateChanges()
        {
            Press("Toggle Skills");
            Press("Skill R");
            Assert.That(actor.CurrentMagazineAction, Is.EqualTo(MagazineAction.None), "Full magazine.");
            primary.SpendRound();
            int remaining = primary.LoadedRounds;
            Press("Skill R");
            Assert.That(actor.CurrentMagazineAction, Is.EqualTo(MagazineAction.Reload));
            Assert.That(command.RequestMagazineAction(MagazineAction.Reload), Is.False);

            actor.SetOrder(Order.Hold);
            Assert.That(actor.CurrentMagazineAction, Is.EqualTo(MagazineAction.None));
            Assert.That(actor.LoadedRounds, Is.EqualTo(remaining));
            Assert.That(actor.SpareMagazines, Is.EqualTo(8));
            Press("Skill R");
            actor.AdvanceMagazineAction(Time.timeAsDouble + 3);
            Assert.That(actor.LoadedRounds, Is.EqualTo(100));
            Assert.That(actor.SpareMagazines, Is.EqualTo(7));

            primary.SpendRound();
            Press("Skill R");
            unit.HasExtracted = true;
            actor.AdvanceMagazineAction(Time.timeAsDouble + 3);
            Assert.That(actor.SpareMagazines, Is.EqualTo(7));
            Assert.That(actor.CurrentMagazineAction, Is.EqualTo(MagazineAction.None));
            unit.HasExtracted = false;
            Press("Skill R");
            actor.ReceiveDirectHealthDamage(actor.CurrentHealth);
            Assert.That(actor.CurrentMagazineAction, Is.EqualTo(MagazineAction.None));
            Assert.That(unit.Inventory.ReserveCount, Is.EqualTo(7));
            Assert.That(primary.LoadedRounds, Is.EqualTo(remaining));
        }

        [Test]
        public void EquipmentSwapReserveWithdrawalAndCriticalInjuryPreventCompletion()
        {
            primary.SpendRound();
            double now = Time.timeAsDouble;
            Assert.That(command.RequestMagazineAction(MagazineAction.Reload), Is.True);
            var other = new ItemInstance(primary.Definition, loadedMagazines: 1);
            Assert.That(unit.Inventory.TryEquip(other, out var displaced), Is.True);
            Assert.That(displaced, Is.SameAs(primary));
            Assert.That(actor.CurrentMagazineAction, Is.EqualTo(MagazineAction.None));
            Assert.That(unit.Inventory.TryEquip(primary, out _), Is.True);
            Assert.That(actor.LoadedRounds, Is.EqualTo(99));

            Assert.That(command.RequestMagazineAction(MagazineAction.Reload), Is.True);
            var withdrawn = unit.Inventory.Drop(UnitInventory.ReserveSlot, 8);
            Assert.That(withdrawn.Length, Is.EqualTo(8));
            actor.AdvanceMagazineAction(now + 3);
            Assert.That(actor.LoadedRounds, Is.EqualTo(99));
            Assert.That(actor.SpareMagazines, Is.Zero);

            Assert.That(unit.Inventory.TryStore(withdrawn[0]), Is.True);
            Assert.That(command.RequestMagazineAction(MagazineAction.Reload), Is.True);
            actor.ReceiveFixedAreaDamage(actor.Shield);
            var weights = new float[InjuryRules.Count];
            weights[(int)Injury.Critical] = 1;
            actor.ReceiveAttack(new AttackProfile(1, 1), 1, 0, 0, 1, 0, true,
                injuryProfile: new InjuryProfile { overrideChance = true, chance = 1, weights = weights });
            Assert.That(actor.ActionBlocked, Is.True);
            actor.AdvanceMagazineAction(now + 3);
            Assert.That(actor.CurrentMagazineAction, Is.EqualTo(MagazineAction.None));
            Assert.That(actor.LoadedRounds, Is.EqualTo(99));
            Assert.That(actor.SpareMagazines, Is.EqualTo(1));
        }

        private static void Press(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();
    }
}
