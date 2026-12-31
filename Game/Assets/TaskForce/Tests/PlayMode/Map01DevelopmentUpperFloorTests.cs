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
        public IEnumerator IsolatedFloorSkillUsesMapInputAndResumesPaidAuthoredRoute()
        {
            var profile = new TraitProfile();
            float previousScale = Time.timeScale;
            RtsPrototypeSettings fixture = null;
            var settingsField = typeof(UnitCommand).GetField("settings",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01Floors");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                fixture = Object.Instantiate((RtsPrototypeSettings)settingsField.GetValue(command));
                fixture.enableRoaming = fixture.enableEvacuation = true;
                settingsField.SetValue(command, fixture);
                Assert.That(command.DeployIsolatedRoleRoster(
                    new[] { MatchCoreRules.InfiltrationSpecialistId, ClassSkills.Rifleman }, 0, profile), Is.True);
                yield return null;
                var unit = command.SquadMembers[0];
                var reserve = command.SquadMembers[1];
                var actor = unit.GetComponent<Combatant>();
                var input = command.GetComponent<RtsInputController>();
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                var skill = command.ActiveDefinition(GrowthSkill.E);
                Assert.That(skill, Is.SameAs(ClassSkills.InfiltrationFloorMove));
                Assert.That(skill.TryGetRank(1, out var rank), Is.True);
                Assert.That(rank.Range, Is.EqualTo(150));
                Assert.That(command.InvestSkill(unit, GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));

                var ramp = GameObject.Find("F1 to F2").GetComponent<BoxCollider>();
                Vector3 a = RampEnd(ramp, -1), b = RampEnd(ramp, 1);
                var deck = GameObject.Find("F2 Deck").GetComponent<Collider>();
                var upper = new Vector3(deck.bounds.center.x, deck.bounds.max.y, deck.bounds.center.z);
                Assert.That(unit.Navigation.TrySpawnPosition(a.y < b.y ? a : b, 2, out var origin), Is.True);
                Assert.That(unit.Navigation.Agent.Warp(origin), Is.True);
                unit.SetSightFloor(1);
                Assert.That(command.FloorRules.FloorAt(origin), Is.EqualTo(1));
                Assert.That(command.FloorRules.FloorAt(upper), Is.EqualTo(2));
                double energy = actor.Energy, hp = actor.CurrentHealth;
                float stamina = unit.Navigation.CheckpointStamina;
                Vector3 reservePosition = reserve.transform.position;

                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.AimingSkill, Is.True);
                Assert.That(input.HandleEscape(), Is.True);
                Assert.That(input.AimingSkill, Is.False);
                Assert.That(actor.Energy, Is.EqualTo(energy));
                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(upper + Vector3.right * 500)), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(actor.Energy, Is.EqualTo(energy));
                Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.Zero);
                Assert.That(unit.Navigation.HasDestination, Is.False);

                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(upper)), Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.Energy, Is.EqualTo(energy - 40));
                Assert.That(actor.CurrentHealth, Is.EqualTo(hp));
                Assert.That(unit.Navigation.CheckpointStamina, Is.EqualTo(stamina));
                Assert.That(unit.transform.position, Is.EqualTo(origin));
                Assert.That(reserve.transform.position, Is.EqualTo(reservePosition));
                Assert.That(unit.Navigation.HasDestination, Is.True);
                Vector3 target = unit.Navigation.Destination;
                Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(45).Within(.001));

                Time.timeScale = 0;
                Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var saved, isolatedRoster: true),
                    Is.EqualTo(CheckpointStatus.Ok));
                var restored = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(saved));
                Assert.That(restored.squad.members[0].deferred, Is.Empty);
                yield return SceneManager.LoadSceneAsync("Map01Floors");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                settingsField.SetValue(command, fixture);
                Assert.That(command.ResumeIsolatedRoleRoster(restored, profile), Is.EqualTo(CheckpointStatus.Ok));
                unit = command.SquadMembers[0];
                actor = unit.GetComponent<Combatant>();
                Assert.That(command.FloorRules.FloorAt(unit.transform.position), Is.EqualTo(1));
                Assert.That(unit.Navigation.HasDestination, Is.True);
                Assert.That(Vector3.Distance(unit.Navigation.Destination, target), Is.LessThan(.05f));
                Assert.That(actor.Energy, Is.EqualTo(energy - 40));
                Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(45).Within(.001));
                Time.timeScale = 1;
                float deadline = Time.time + 6;
                while (command.FloorRules.FloorAt(unit.transform.position) != 2 && Time.time < deadline)
                    yield return null;
                Assert.That(command.FloorRules.FloorAt(unit.transform.position), Is.EqualTo(2));
            }
            finally
            {
                Time.timeScale = previousScale;
                if (fixture != null) Object.Destroy(fixture);
            }
        }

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
