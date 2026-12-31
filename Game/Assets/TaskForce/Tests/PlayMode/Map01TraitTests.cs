using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01TraitTests
    {
        private Combatant actor;
        private SquadUnit unit;
        private UnitCommand command;

        [UnityTest]
        public IEnumerator LastStandRecoveryAndWalkBonusResumeOnTheSameMemberAndExpire()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var panel = Object.FindFirstObjectByType<FormationPanel>();
            var profile = new TraitProfile(1000);
            panel.UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Last stand status";
            Press("Add Rifleman (3 max)");
            Press("Formation Traits 1");
            Press("Unlock last-stand");
            Press("Equip last-stand");
            Press("Close Traits");
            Press("Leader 1");
            Press("Start combat");
            yield return null;

            var original = Object.FindFirstObjectByType<UnitCommand>();
            var member = original.ActiveEncounter.SquadCombatants[0];
            float walk = member.InstallationOwner.Navigation.WalkSpeed;
            double baseRecovery = member.RecoveryRate(GrowthAttribute.Health);
            member.ReceiveDirectHealthDamage(member.CurrentHealth);
            Assert.That(member.CurrentHealth, Is.EqualTo(1));
            Assert.That(member.InstallationOwner.Navigation.WalkSpeed,
                Is.EqualTo(walk + .5f * Map01Layout.MetersPerSecondPerStat).Within(.001));
            Assert.That(member.RecoveryRate(GrowthAttribute.Health), Is.EqualTo(baseRecovery + 5).Within(.001));
            Assert.That(original.ActiveEncounter.CaptureCheckpoint(out var saved), Is.EqualTo(CheckpointStatus.Ok));
            string unitId = saved.squad.members[0].unitId;
            double remaining = saved.squad.members[0].traits.developmentLastStandRemaining;
            Assert.That(remaining, Is.EqualTo(30).Within(.001));

            Time.timeScale = 0;
            yield return new WaitForSecondsRealtime(.08f);
            Assert.That(original.ActiveEncounter.CaptureCheckpoint(out var paused), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(paused.squad.members[0].traits.developmentLastStandRemaining, Is.EqualTo(remaining).Within(.001));
            Time.timeScale = 1;
            var savedMember = saved.squad.members[0];
            savedMember.traits = JsonUtility.FromJson<TraitCheckpoint>(JsonUtility.ToJson(savedMember.traits));

            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var loaded = Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(loaded.ResumeDiagnostic(saved, profile), Is.EqualTo(CheckpointStatus.Ok));
            member = loaded.ActiveEncounter.SquadCombatants[0];
            Assert.That(member.InstallationOwner.UnitId, Is.EqualTo(unitId));
            Assert.That(member.InstallationOwner.Navigation.WalkSpeed,
                Is.EqualTo(walk + .5f * Map01Layout.MetersPerSecondPerStat).Within(.001));
            double now = Time.timeAsDouble;
            member.AdvanceRecoveryFrame(now + 2, 2);
            Assert.That(member.CurrentHealth, Is.EqualTo(1 + 2 * (baseRecovery + 5)).Within(.001));

            double before = member.CurrentHealth;
            member.AdvanceRecoveryFrame(now + remaining + 1, 2);
            Assert.That(member.CurrentHealth, Is.EqualTo(before + 2 * baseRecovery + 5).Within(.001));
            Assert.That(member.InstallationOwner.Navigation.WalkSpeed, Is.EqualTo(walk).Within(.001));
            Assert.That(member.RunTraits.LastStandUsed, Is.True);
            Assert.That(member.RunTraits.TrySaveLife(now + remaining + 1), Is.False);
        }

        [UnityTest]
        public IEnumerator LastStandSurvivesOnceIncludingAfterRevivalAndInstinctBlocksOnlyAppliedStatus()
        {
            yield return Deploy(CommonTrait.LastStand, CommonTrait.SurvivalInstinct);
            actor.ReceiveFixedAreaDamage(actor.Shield);
            double now = Time.timeAsDouble;
            Inflict(Injury.Critical);
            Assert.That(actor.HasInjury(Injury.Critical), Is.False);
            Assert.That(actor.RunTraits.Seconds(CommonTrait.SurvivalInstinct, now), Is.EqualTo(90).Within(.001));
            Inflict(Injury.Critical);
            Assert.That(actor.HasInjury(Injury.Critical), Is.True);

            actor.ReceiveDirectHealthDamage(actor.CurrentHealth);
            Assert.That(actor.CurrentHealth, Is.EqualTo(1));
            Assert.That(actor.RunTraits.LastStandUsed, Is.True);
            actor.ReceiveDirectHealthDamage(1);
            Assert.That(actor.Alive, Is.False);
            Assert.That(actor.Revive(25), Is.True);
            Assert.That(actor.RunTraits.LastStandUsed, Is.True);
            Assert.That(actor.RunTraits.Ready(CommonTrait.SurvivalInstinct, now + 89), Is.False);
            Assert.That(actor.RunTraits.Ready(CommonTrait.SurvivalInstinct, now + 90), Is.True);
            actor.ReceiveDirectHealthDamage(actor.CurrentHealth);
            Assert.That(actor.Alive, Is.False);
        }

        [UnityTest]
        public IEnumerator AutoReloadAndCommittedSkillSpendTheirOwnTraitCooldownOnlyOnSuccess()
        {
            yield return Deploy(CommonTrait.QuickHands, CommonTrait.EnergyCycle);
            double now = Time.timeAsDouble;
            Assert.That(actor.SkillEnergyCost(25, now), Is.EqualTo(13));
            Assert.That(actor.BeginMagazineAction(MagazineAction.Reload, now, manual: true), Is.False);
            Assert.That(actor.RunTraits.Ready(CommonTrait.QuickHands, now), Is.True);
            var target = command.ActiveEncounter.SpawnResolved(unit.transform.position + Vector3.right * 12, 10000);
            target.SetOrder(Order.Stop);
            var weapon = unit.Inventory.At(UnitInventory.PrimarySlot);
            while (weapon.LoadedRounds > 1) weapon.SpendRound();
            actor.Strike(target, 0, 0, 1, 1, 1);
            Assert.That(actor.LoadedRounds, Is.EqualTo(40));
            Assert.That(actor.SpareMagazines, Is.EqualTo(7));
            Assert.That(actor.RunTraits.Seconds(CommonTrait.QuickHands, now), Is.EqualTo(60).Within(.001));
            weapon.SpendRound();
            Assert.That(command.RequestMagazineAction(MagazineAction.Reload), Is.True);
            Assert.That(actor.MagazineActionSeconds(now), Is.EqualTo(1.5).Within(.001));
            Assert.That(command.CancelSelectedTreatment(), Is.True);
            Assert.That(actor.SpareMagazines, Is.EqualTo(7));

            Assert.That(unit.Progression.InvestSkill(GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(command.UseSkill(unit, SkillCatalog.SelfAid, default, false), Is.EqualTo(SkillResult.NoBenefit));
            Assert.That(actor.RunTraits.Ready(CommonTrait.EnergyCycle, now), Is.True);
            var prepared = new SkillDefinition("trait-fixture", GrowthSkill.Training, 1,
                SkillDelivery.Instant, SkillTargetKind.Self, new[] { new SkillRankData(25, 0, preparation: 3) },
                (_, _, _) => { });
            Assert.That(command.UseSkill(unit, prepared, default, false), Is.EqualTo(SkillResult.Preparing));
            Assert.That(command.CancelSelectedSkills(), Is.True);
            Assert.That(actor.RunTraits.Ready(CommonTrait.EnergyCycle, now), Is.True);

            actor.ReceiveDirectHealthDamage(40);
            double energy = actor.Energy;
            Assert.That(command.UseSkill(unit, SkillCatalog.SelfAid, default, false), Is.EqualTo(SkillResult.Applied));
            Assert.That(actor.Energy, Is.EqualTo(energy - 10));
            Assert.That(actor.SkillEnergyCost(25, now), Is.EqualTo(25));
            Assert.That(actor.RunTraits.Ready(CommonTrait.EnergyCycle, now + 60), Is.True);
        }

        [UnityTest]
        public IEnumerator EscapeRequiresThresholdCrossingAndBoxesDoNotRepeatBonusOnPickup()
        {
            yield return Deploy(CommonTrait.Escape, CommonTrait.ResourceRecovery);
            double now = Time.timeAsDouble;
            unit.Navigation.RestoreStamina(-40);
            actor.ReceiveDirectHealthDamage(actor.CurrentHealth - actor.Maximum * .2);
            Assert.That(unit.Navigation.SprintPercent, Is.EqualTo(100));
            Assert.That(actor.RunTraits.Seconds(CommonTrait.Escape, now), Is.EqualTo(120));
            unit.Navigation.RestoreStamina(-40);
            actor.ObserveTraitHealth(now + 120);
            Assert.That(unit.Navigation.SprintPercent, Is.LessThan(100));
            Assert.That(actor.TryHeal(50), Is.True);
            actor.ObserveTraitHealth(now);
            actor.ReceiveDirectHealthDamage(actor.CurrentHealth - actor.Maximum * .2);
            Assert.That(unit.Navigation.SprintPercent, Is.LessThan(100), "Re-entry before the cooldown cannot grant another refill.");

            var box = new ItemInstance(ItemDefinition.MagazineBox);
            Assert.That(unit.Inventory.TryReceiveLoose(new[] { box }), Is.True);
            Assert.That(box.BoxCount, Is.EqualTo(6));
            var dropped = unit.Inventory.Drop(0, 1);
            Assert.That(unit.Inventory.TryReceiveLoose(dropped), Is.True);
            Assert.That(box.BoxCount, Is.EqualTo(6));
            Assert.That(actor.SpareMagazines, Is.EqualTo(8));
        }

        private IEnumerator Deploy(CommonTrait first, CommonTrait second)
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            var panel = Object.FindFirstObjectByType<FormationPanel>();
            var profile = new TraitProfile(1000);
            panel.UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Trait test";
            Press("Add Rifleman (3 max)");
            Press("Formation Traits 1");
            Press("Unlock " + CommonTraits.Id(first));
            Press("Equip " + CommonTraits.Id(first));
            Press("Unlock " + CommonTraits.Id(second));
            Press("Equip " + CommonTraits.Id(second));
            Press("Close Traits");
            Press("Leader 1");
            Press("Start combat");
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            unit = selection.Units[0];
            actor = unit.GetComponent<Combatant>();
            selection.SelectSingle(unit, false);
            Assert.That(unit.Navigation.Agent.Warp(new Vector3(-1050, 0, -1200)), Is.True);
            Assert.That(actor.RunTraits.Equipped(first) && actor.RunTraits.Equipped(second), Is.True);
            yield return new WaitForSeconds(.15f);
        }

        private void Inflict(Injury injury)
        {
            var weights = new float[InjuryRules.Count];
            weights[(int)injury] = 1;
            actor.ReceiveAttack(new AttackProfile(1, 1), 1, 0, 0, 1, 0, true,
                injuryProfile: new InjuryProfile { overrideChance = true, chance = 1, weights = weights });
        }

        private static void Press(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();
    }
}
