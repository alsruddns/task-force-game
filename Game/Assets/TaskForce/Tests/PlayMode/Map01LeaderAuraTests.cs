using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01LeaderAuraTests
    {
        private static readonly Vector3 Origin = new(-1050, 0, -1200);
        private UnitCommand command;
        private SquadUnit leader, member;
        private Combatant source, recipient;

        [UnityTest]
        public IEnumerator RifleAuraUsesHighestDamageAndRespondsToRangeDeathRevivalAndExtraction()
        {
            yield return Deploy("Rifleman (3 max)", "Machine Gunner (4 max)");
            double baseDamage = recipient.AttackProfile.Minimum;
            WarpLeader(200);
            Assert.That(recipient.AttackProfile.Minimum, Is.EqualTo(baseDamage * 1.2).Within(.01));
            Assert.That(source.ActiveLeaderAura.Role, Is.Null);

            member.Progression.AwardExperience(100000);
            for (int rank = 0; rank < 3; rank++)
                Assert.That(member.Progression.InvestSkill(GrowthSkill.E, rank), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(ClassSkills.Firepower.TryRank(member.Progression, out var firepower), Is.True);
            recipient.ApplyFirepower(firepower, Time.timeAsDouble);
            Assert.That(recipient.AttackProfile.Minimum, Is.EqualTo(baseDamage * 1.3).Within(.01));
            WarpLeader(201);
            Assert.That(recipient.AttackProfile.Minimum, Is.EqualTo(baseDamage * 1.3).Within(.01));
            WarpLeader(10);
            source.ReceiveDirectHealthDamage(source.CurrentHealth);
            Assert.That(recipient.ActiveLeaderAura.Role, Is.Null);
            Assert.That(source.Revive(25), Is.True);
            Assert.That(recipient.ActiveLeaderAura.Role, Is.EqualTo(ClassSkills.Rifleman));
            leader.HasExtracted = true;
            Assert.That(recipient.ActiveLeaderAura.Role, Is.Null);
        }

        [UnityTest]
        public IEnumerator HealthSightCriticalDefenseAndSkillDamageAurasUseLiveStats()
        {
            yield return Deploy("Medic (2 max)");
            double recovery = recipient.RecoveryRate(GrowthAttribute.Health);
            WarpLeader(10);
            Assert.That(recipient.RecoveryRate(GrowthAttribute.Health) - recovery, Is.EqualTo(1.5));
            recipient.ReceiveDirectHealthDamage(50);
            double hp = recipient.CurrentHealth;
            recipient.Recover(1);
            Assert.That(recipient.CurrentHealth - hp, Is.EqualTo(recovery + 1.5).Within(.01));

            yield return Deploy("Scout (4 max)");
            Map01WeatherTests.SetWeather(command.ActiveEncounter);
            command.ActiveEncounter.WorldTime.TryRestore(new WorldTimeState(0));
            Assert.That(recipient.SightRange(200), Is.EqualTo(200));
            WarpLeader(10);
            Assert.That(recipient.SightRange(200), Is.EqualTo(250));
            var candidate = Origin + Vector3.right * 240;
            Assert.That(command.ActiveEncounter.CanSquadSee(candidate), Is.True);
            WarpLeader(201);
            Assert.That(command.ActiveEncounter.CanSquadSee(candidate), Is.False);

            yield return Deploy("Sniper (4 max)");
            var attack = recipient.AttackProfile;
            WarpLeader(10);
            Assert.That(recipient.AttackProfile.CriticalChance - attack.CriticalChance, Is.EqualTo(.05).Within(.001));
            Assert.That(recipient.AttackProfile.CriticalMultiplier - attack.CriticalMultiplier, Is.EqualTo(.2).Within(.001));

            yield return Deploy("Riot Control (4 max)");
            double defense = recipient.Defense;
            WarpLeader(10);
            Assert.That(recipient.Defense - defense, Is.EqualTo(5));
            Assert.That(recipient.ApplyContent(EquipmentContent.Find("guard-up"), Time.timeAsDouble), Is.True);
            Assert.That(recipient.Defense - defense, Is.EqualTo(20));

            yield return Deploy("Javelin (4 max)");
            WarpLeader(10);
            Assert.That(recipient.LeadershipSkillDamageMultiplier, Is.EqualTo(1.2).Within(.001));
            WarpLeader(201);
            Assert.That(recipient.LeadershipSkillDamageMultiplier, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator RadioAndReloadCaptureStartingAuraWithoutResettingTimers()
        {
            yield return Deploy("Radio Operator (4 max)", "Radio Operator (4 max)");
            WarpLeader(10);
            double now = Time.timeAsDouble;
            Assert.That(recipient.SkillCooldownFactorAt(now), Is.EqualTo(.95).Within(.001));
            Assert.That(member.Progression.InvestSkill(GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
            recipient.ReceiveDirectHealthDamage(40);
            Assert.That(command.UseSkill(member, SkillCatalog.SelfAid, default, false), Is.EqualTo(SkillResult.Applied));
            Assert.That(member.SkillOrders.Read(SkillCatalog.SelfAid, now).Seconds, Is.EqualTo(28.5).Within(.001));
            WarpLeader(201);
            Assert.That(recipient.SkillCooldownFactorAt(now), Is.EqualTo(1));
            Assert.That(member.SkillOrders.Read(SkillCatalog.SelfAid, now).Seconds, Is.EqualTo(28.5).Within(.001));
            WarpLeader(10);
            member.Progression.AwardExperience(450);
            Assert.That(member.Progression.InvestSkill(GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(ClassSkills.RadioNetwork.TryRank(member.Progression, out var network), Is.True);
            recipient.ApplyRadioNetwork(network, now);
            Assert.That(recipient.SkillCooldownFactorAt(now), Is.EqualTo(.9).Within(.001));

            yield return Deploy("Machine Gunner (4 max)");
            WarpLeader(10);
            var primary = member.Inventory.At(UnitInventory.PrimarySlot);
            primary.SpendRound();
            now = Time.timeAsDouble;
            Assert.That(command.RequestMagazineAction(MagazineAction.Reload), Is.True);
            Assert.That(recipient.MagazineActionSeconds(now), Is.EqualTo(1.35).Within(.001));
            WarpLeader(201);
            Assert.That(recipient.MagazineActionSeconds(now), Is.EqualTo(1.35).Within(.001));
            recipient.AdvanceMagazineAction(now + 1.36);
            Assert.That(recipient.SpareMagazines, Is.EqualTo(7));
            primary.SpendRound();
            Assert.That(command.RequestMagazineAction(MagazineAction.Reload), Is.True);
            Assert.That(recipient.MagazineActionSeconds(now), Is.EqualTo(1.5).Within(.001));
        }

        [UnityTest]
        public IEnumerator EngineerAuraChangesCapWithoutHealingAndRecoveryDoesNotStoreTemporaryHealth()
        {
            yield return Deploy("Engineer (4 max)");
            var encounter = command.ActiveEncounter;
            var pad = new Vector3(-1096, 0, -1165);
            Assert.That(member.Navigation.Agent.Warp(pad + Vector3.back * .8f), Is.True);
            Assert.That(leader.Navigation.Agent.Warp(pad + Vector3.left * 225), Is.True);
            var item = new ItemInstance(InventoryCatalog.FindPickup("barricade"));
            Assert.That(member.Inventory.TryStore(item), Is.True);
            double now = Time.timeAsDouble;
            Assert.That(command.PlaceInventoryFlare(member, 0, item, pad), Is.EqualTo(SupplyActionResult.Installing));
            encounter.AdvanceInstallations(now + 2, .01f);
            var installed = encounter.Installations[0];
            Assert.That(installed.MaximumHealth, Is.EqualTo(500));
            Assert.That(leader.Navigation.Agent.Warp(pad + Vector3.left * 8), Is.True);
            Assert.That(installed.MaximumHealth, Is.EqualTo(550).Within(.001));
            Assert.That(installed.Health, Is.EqualTo(500));
            installed.Heal(50);
            Assert.That(installed.Health, Is.EqualTo(550).Within(.001));
            leader.HasExtracted = true;
            encounter.AdvanceInstallations(now + 3, .01f);
            Assert.That(installed.Health, Is.EqualTo(500));
            leader.HasExtracted = false;
            Assert.That(installed.Health, Is.EqualTo(500));
            installed.Heal(50);
            Assert.That(encounter.BeginRecovery(recipient, installed, now + 3), Is.True);
            encounter.AdvanceInstallations(now + 5, .01f);
            Assert.That(item.InstallationHealth, Is.EqualTo(500));
            Assert.That(item.InstallationMaximum, Is.EqualTo(500));
        }

        private IEnumerator Deploy(string leaderLabel, string memberLabel = "Rifleman (3 max)")
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Leader aura test";
            Press("Add " + leaderLabel);
            Press("Add " + memberLabel);
            Press("Leader 1");
            Press("Start combat");
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            leader = selection.Units[0];
            member = selection.Units[1];
            source = leader.GetComponent<Combatant>();
            recipient = member.GetComponent<Combatant>();
            Assert.That(member.Navigation.Agent.Warp(Origin), Is.True);
            WarpLeader(225);
            selection.SelectSingle(member, false);
        }

        private void WarpLeader(float distance) => Assert.That(leader.Navigation.Agent.Warp(Origin + Vector3.left * distance), Is.True);

        private static void Press(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();
    }
}
