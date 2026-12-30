using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentUpperFloorTests
    {
        [UnityTest]
        public IEnumerator FloorMovementCancelsOnlyAfterAcceptanceAndResumesThePaidRoute()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;
            var panel = command.OpenDevelopmentRoster();

            try
            {
                Assert.That(panel.Roster.Add("infiltration-specialist"), Is.EqualTo(FormationIssue.None));
                var member = panel.Roster.Selected;
                Assert.That(member.Invest(GrowthSkill.E), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(panel.TryStartTraining(), Is.True);
                var unit = command.DevelopmentTrainingUnits[0];
                var ramp = GameObject.Find("F1 to F2").GetComponent<BoxCollider>();
                Vector3 a = RampEnd(ramp, -1), b = RampEnd(ramp, 1);
                var deck = GameObject.Find("F2 Deck").GetComponent<Collider>();
                var upper = new Vector3(deck.bounds.center.x, deck.bounds.max.y, deck.bounds.center.z);
                Assert.That(unit.Navigation.TrySpawnPosition(a.y < b.y ? a : b, 2, out var origin), Is.True);
                Assert.That(unit.Navigation.Agent.Warp(origin), Is.True);
                Assert.That(command.FloorRules.FloorAt(origin), Is.EqualTo(1));
                Assert.That(command.FloorRules.FloorAt(upper), Is.EqualTo(2));

                var item = new ItemInstance(InventoryCatalog.FindPickup("mobility-up"));
                Assert.That(member.Inventory.TryStore(item), Is.True);
                Assert.That(command.UseDevelopmentItem(0), Is.EqualTo(SupplyActionResult.Treating));
                double energy = member.Energy;
                Assert.That(command.BeginDevelopmentSupport(GrowthSkill.E), Is.True);
                Assert.That(command.ConfirmDevelopmentSupport(upper + Vector3.right * 500), Is.False);
                Assert.That(command.CancelDevelopmentSupport(), Is.True);
                Assert.That(member.Inventory.IsUsing, Is.True);
                Assert.That(member.Energy, Is.EqualTo(energy));
                Assert.That(member.ReadSkill(GrowthSkill.E).Cooldown, Is.Zero);

                Assert.That(command.BeginDevelopmentSupport(GrowthSkill.E), Is.True);
                Assert.That(command.ConfirmDevelopmentSupport(upper), Is.True);
                Assert.That(member.Inventory.IsUsing, Is.False);
                Assert.That(member.Inventory.At(0), Is.SameAs(item));
                Assert.That(member.Energy, Is.EqualTo(energy - 40));
                Assert.That(member.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(45).Within(.001));
                Assert.That(unit.transform.position, Is.EqualTo(origin));
                Vector3 destination = unit.Navigation.Destination;
                Assert.That(unit.Navigation.HasDestination, Is.True);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);

                unit = command.DevelopmentTrainingUnits[0];
                member = command.DevelopmentSkillMember;
                Assert.That(command.FloorRules.FloorAt(unit.transform.position), Is.EqualTo(1));
                Assert.That(unit.Navigation.HasDestination, Is.True);
                Assert.That(unit.Navigation.Destination, Is.EqualTo(destination));
                Assert.That(member.Energy, Is.EqualTo(energy - 40));
                Assert.That(member.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(45).Within(.001));
                Assert.That(member.Inventory.IsUsing, Is.False);
                Assert.That(member.Inventory.At(0).InstanceId, Is.EqualTo(item.InstanceId));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }
        }

        [UnityTest]
        public IEnumerator AnnexTrainingUsesAuthoredUpperRouteAndSharedSelfAid()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            Assert.That(panel.Roster.Add("infiltration-specialist"), Is.EqualTo(FormationIssue.None));
            var traveler = panel.Roster.Selected;
            Assert.That(traveler.Invest(GrowthSkill.E), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
            var logistics = panel.Roster.Selected;
            Assert.That(logistics.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(panel.TryStartTraining(), Is.True);
            Assert.That(command.ActiveEncounter, Is.Null);

            Assert.That(logistics.ReadSkill(GrowthSkill.Training).Block, Is.EqualTo(SkillResult.NoBenefit));
            Assert.That(SkillCatalog.SelfAid.TryRank(logistics.Progression, out var aid), Is.True);
            Assert.That(logistics.ExerciseRecovery(), Is.True);
            double health = logistics.Health;
            double energy = logistics.Energy;
            Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.Training), Is.True);
            Assert.That(logistics.Health, Is.EqualTo(System.Math.Min(logistics.MaximumHealth, health + aid.Healing)));
            Assert.That(logistics.Energy, Is.EqualTo(energy - aid.Energy));
            Assert.That(logistics.ReadSkill(GrowthSkill.Training).Block, Is.EqualTo(SkillResult.Cooldown));

            command.SelectDevelopmentMember(traveler.Member);
            var unit = command.DevelopmentTrainingUnits[0];
            var ramp = GameObject.Find("F1 to F2").GetComponent<BoxCollider>();
            Vector3 a = RampEnd(ramp, -1);
            Vector3 b = RampEnd(ramp, 1);
            Vector3 start = a.y < b.y ? a : b;
            var deck = GameObject.Find("F2 Deck").GetComponent<Collider>();
            Vector3 upper = new(deck.bounds.center.x, deck.bounds.max.y, deck.bounds.center.z);
            Assert.That(unit.Navigation.TrySpawnPosition(start, 2, out var from), Is.True);
            Assert.That(unit.Navigation.Agent.Warp(from), Is.True);
            var floors = command.FloorRules;
            Assert.That(floors, Is.Not.Null);
            Assert.That(floors.FloorAt(from), Is.EqualTo(1));
            Assert.That(floors.FloorAt(upper), Is.EqualTo(2));
            Assert.That(unit.Navigation.TrySpawnPosition(upper, .3f, out var landing), Is.True);
            Assert.That(unit.Navigation.TryPlan(landing, new NavMeshPath()), Is.True, "Authored ramp must yield a complete path");

            Assert.That(command.BeginDevelopmentSupport(GrowthSkill.E), Is.True);
            energy = traveler.Energy;
            Assert.That(command.ConfirmDevelopmentSupport(upper), Is.True);
            Assert.That(command.ConfirmDevelopmentSupport(upper), Is.False);
            Assert.That(traveler.Energy, Is.EqualTo(energy - 40));
            Assert.That(traveler.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(45).Within(.001));
            Assert.That(unit.transform.position, Is.EqualTo(from));
            var deadline = Time.unscaledTime + 6;
            while (Time.unscaledTime < deadline && unit.SightFloor != 2) yield return null;
            Assert.That(unit.SightFloor, Is.EqualTo(2));
            Assert.That(command.ActiveEncounter, Is.Null);

            Object.Destroy(panel);
            yield return null;
        }

        private static Vector3 RampEnd(BoxCollider ramp, int sign) => ramp.transform.TransformPoint(
            ramp.center + new Vector3(0, ramp.size.y * .5f, sign * ramp.size.z * .45f));
    }
}
