using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentLeaderAuraTests
    {
        [UnityTest]
        public IEnumerator SameClassLeaderChangeUsesTheNewUnitsPositionForLiveAuraReads()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            try
            {
                var first = Add(MatchCoreRules.EnergySpecialistId);
                var second = Add(MatchCoreRules.EnergySpecialistId);
                var recipient = Add(ClassSkills.Medic);
                Assert.That(panel.TryStartTraining(), Is.True);

                var recipientUnit = Unit(recipient);
                Vector3 near = recipientUnit.transform.position;
                Assert.That(Unit(first).Navigation.Agent.Warp(near), Is.True);

                var distantLeader = Unit(second);
                bool outside = false;
                foreach (var direction in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                {
                    if (!distantLeader.Navigation.TrySpawnPosition(near + direction * 250, 10, out var far) ||
                        LeaderAura.Covers(near, far) || !distantLeader.Navigation.Agent.Warp(far)) continue;
                    outside = true;
                    break;
                }
                Assert.That(outside, Is.True);
                Assert.That(recipient.DevelopmentLeaderAura.Role, Is.EqualTo(first.Member.RoleId));

                command.SelectDevelopmentMember(second.Member);
                Assert.That(command.MakeDevelopmentLeader(), Is.True);
                Assert.That(distantLeader.IsLeader, Is.True);
                Assert.That(Unit(first).IsLeader, Is.False);
                Assert.That(recipient.DevelopmentLeaderAura.Role, Is.Null,
                    "A leader with the same role must still become the new spatial source.");

                Assert.That(distantLeader.Navigation.Agent.Warp(near), Is.True);
                Assert.That(recipient.DevelopmentLeaderAura.Role, Is.EqualTo(second.Member.RoleId),
                    "The source identity can be reused, but its current position must be read.");
                Assert.That(second.DevelopmentLeaderAura.Role, Is.Null);

                command.EndDevelopmentTraining();
                Assert.That(recipient.DevelopmentLeaderAura.Role, Is.Null);

                DevelopmentRosterMember Add(string role)
                {
                    Assert.That(panel.Roster.Add(role), Is.EqualTo(FormationIssue.None));
                    return panel.Roster.Selected;
                }

                SquadUnit Unit(DevelopmentRosterMember state) =>
                    command.DevelopmentTrainingUnits.Single(unit => unit.DeploymentMember == state.Member);
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }
        }

        [UnityTest]
        public IEnumerator PausedRestoreSynchronizesNavigationWithLeaderAndSavedConsumables()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            try
            {
                var mobilityLeader = Add(MatchCoreRules.InfiltrationSpecialistId);
                var energyLeader = Add(MatchCoreRules.EnergySpecialistId);
                var recipient = Add(DevelopmentRoleCatalog.LogisticsRoleId);
                int mobilityId = mobilityLeader.Member.Id, energyId = energyLeader.Member.Id, recipientId = recipient.Member.Id;
                Assert.That(panel.TryStartTraining(), Is.True);
                Vector3 point = Unit(recipientId).transform.position;
                foreach (var unit in command.DevelopmentTrainingUnits)
                    Assert.That(unit.Navigation.Agent.Warp(point), Is.True);

                Use("health-up");
                var boost = Use("mobility-up");
                Assert.That(recipient.ExerciseRecovery(), Is.True);
                recipient.ReceiveEnvironmentEnergy(-20);
                double savedHealth = recipient.Health, savedEnergy = recipient.Energy;
                int savedMaximum = recipient.MaximumHealth;
                double healthTime = recipient.HealthEnhancementRemaining, moveTime = recipient.MobilityEnhancementRemaining;
                float withAura = recipient.Move;
                Assert.That(moveTime, Is.EqualTo(boost.Duration).Within(.001));
                command.SelectDevelopmentSquad();
                int[] selected = command.DevelopmentSelectedUnits.Select(unit => unit.DeploymentMember.Id).ToArray();
                int inspected = panel.Roster.Selected.Member.Id;
                command.SetDevelopmentTrainingPaused(true);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);

                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                Assert.That(command.DevelopmentTrainingPaused, Is.True);
                Assert.That(panel.Roster.Formation.Leader.Id, Is.EqualTo(mobilityId));
                Assert.That(command.DevelopmentSelectedUnits.Select(unit => unit.DeploymentMember.Id), Is.EqualTo(selected));
                Assert.That(panel.Roster.Selected.Member.Id, Is.EqualTo(inspected));
                var resumed = panel.Roster.StateFor(Unit(recipientId).DeploymentMember);
                Assert.That(resumed.Health, Is.EqualTo(savedHealth));
                Assert.That(resumed.Energy, Is.EqualTo(savedEnergy));
                Assert.That(resumed.MaximumHealth, Is.EqualTo(savedMaximum));
                Assert.That(resumed.HealthEnhancementRemaining, Is.EqualTo(healthTime));
                Assert.That(resumed.MobilityEnhancementRemaining, Is.EqualTo(moveTime));
                Assert.That(resumed.Inventory.Count("health-up") + resumed.Inventory.Count("mobility-up"), Is.Zero);
                Assert.That(resumed.Move, Is.EqualTo(withAura).Within(.001));
                AssertNavigation();

                command.SetDevelopmentTrainingPaused(false);
                command.SelectDevelopmentMember(Unit(energyId).DeploymentMember);
                Assert.That(command.MakeDevelopmentLeader(), Is.True);
                Assert.That(resumed.Move, Is.LessThan(withAura));
                AssertNavigation();
                double healthRate = resumed.HealthRecovery.Value, energyRate = resumed.EnergyRecovery.Value;
                resumed.Advance(1);
                Assert.That(resumed.Health, Is.EqualTo(savedHealth + healthRate).Within(.001));
                Assert.That(resumed.Energy, Is.EqualTo(savedEnergy + energyRate).Within(.001));
                Assert.That(resumed.MobilityEnhancementRemaining, Is.EqualTo(moveTime - 1).Within(.001));

                command.SelectDevelopmentMember(Unit(mobilityId).DeploymentMember);
                Assert.That(command.MakeDevelopmentLeader(), Is.True);
                Assert.That(resumed.Move, Is.EqualTo(withAura).Within(.001));
                AssertNavigation();

                DevelopmentRosterMember Add(string role)
                {
                    Assert.That(panel.Roster.Add(role), Is.EqualTo(FormationIssue.None));
                    return panel.Roster.Selected;
                }

                ItemDefinition Use(string id)
                {
                    var definition = InventoryCatalog.FindPickup(id);
                    var item = new ItemInstance(definition);
                    Assert.That(recipient.Inventory.TryStore(item), Is.True);
                    int slot = Enumerable.Range(0, recipient.Inventory.Capacity)
                        .Single(index => recipient.Inventory.At(index) == item);
                    Assert.That(command.UseDevelopmentItem(slot), Is.EqualTo(SupplyActionResult.Treating));
                    panel.Roster.Advance(definition.UseTime);
                    return definition;
                }

                SquadUnit Unit(int id) => command.DevelopmentTrainingUnits.Single(unit => unit.DeploymentMember.Id == id);

                void AssertNavigation() => Assert.That(Unit(recipientId).Navigation.WalkSpeed,
                    Is.EqualTo(resumed.Move * Map01Layout.MetersPerSecondPerStat).Within(.001));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }
        }

        [UnityTest]
        public IEnumerator AuraIconsShowLiveGrantsOnceAndClearWhenTheirSourceStops()
        {
            var radio = LeaderAura.ForRole(ClassSkills.Radio);
            Assert.That(ReceivedAuraIcons.Read(radio, .10f), Is.EqualTo(ReceivedAura.Cooldown));
            Assert.That(ReceivedAuraIcons.Read(default, .10f), Is.EqualTo(ReceivedAura.Cooldown));
            Assert.That(ReceivedAuraIcons.Read(default, 0), Is.EqualTo(ReceivedAura.None));
            var medic = LeaderAura.ForRole(ClassSkills.Medic);
            Assert.That(ReceivedAuraIcons.Read(medic, 0, healthArea: true), Is.EqualTo(ReceivedAura.Health));
            Assert.That(ReceivedAuraIcons.Read(medic, 0, healthArea: true, healthAllowed: false), Is.EqualTo(ReceivedAura.None));
            Assert.That(ReceivedAuraIcons.Badges.Select(icon => icon.Effect).Distinct().Count(),
                Is.EqualTo(ReceivedAuraIcons.Badges.Length));

            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;
            var panel = command.OpenDevelopmentRoster();

            try
            {
                string[] displayOnly = { DevelopmentRoleCatalog.LogisticsRoleId, "designated-marksman",
                    "pyro-specialist", "demolition-specialist" };
                var references = displayOnly.Select(Add).ToArray();
                var energy = Add(MatchCoreRules.EnergySpecialistId);
                var movement = Add(MatchCoreRules.InfiltrationSpecialistId);
                var health = Add("bio-enhanced-operative");
                var recipient = Add(ClassSkills.Medic);
                Assert.That(panel.TryStartTraining(), Is.True);
                var recipientUnit = command.DevelopmentTrainingUnits.Single(unit => unit.DeploymentMember == recipient.Member);
                Vector3 near = recipientUnit.transform.position;
                foreach (var unit in command.DevelopmentTrainingUnits)
                    Assert.That(unit.Navigation.Agent.Warp(near), Is.True);

                foreach (var reference in references)
                {
                    command.SelectDevelopmentMember(reference.Member);
                    if (!command.DevelopmentTrainingUnits.Any(unit => unit.IsLeader && unit.DeploymentMember == reference.Member))
                        Assert.That(command.MakeDevelopmentLeader(), Is.True);
                    Assert.That(Read(), Is.EqualTo(ReceivedAura.None), reference.Member.RoleId);
                }
                SetLeader(energy, ReceivedAura.Energy);
                bool outside = false;
                foreach (var direction in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                {
                    if (!recipientUnit.Navigation.TrySpawnPosition(near + direction * 250, 10, out var far) ||
                        LeaderAura.Covers(near, far) || !recipientUnit.Navigation.Agent.Warp(far)) continue;
                    outside = true;
                    break;
                }
                Assert.That(outside, Is.True);
                Assert.That(Read(), Is.EqualTo(ReceivedAura.None));
                Assert.That(recipientUnit.Navigation.Agent.Warp(near), Is.True);
                Assert.That(Read(), Is.EqualTo(ReceivedAura.Energy));

                SetLeader(movement, ReceivedAura.Movement);
                SetLeader(health, ReceivedAura.Health);
                Assert.That(command.MarkSelectedDevelopmentInactive(), Is.True);
                Assert.That(Read(), Is.EqualTo(ReceivedAura.None));

                DevelopmentRosterMember Add(string role)
                {
                    Assert.That(panel.Roster.Add(role), Is.EqualTo(FormationIssue.None));
                    return panel.Roster.Selected;
                }

                ReceivedAura Read() => ReceivedAuraIcons.ReadTraining(panel.Roster, recipient, recipientUnit);

                void SetLeader(DevelopmentRosterMember state, ReceivedAura expected)
                {
                    command.SelectDevelopmentMember(state.Member);
                    Assert.That(command.MakeDevelopmentLeader(), Is.True);
                    Assert.That(Read(), Is.EqualTo(expected));
                }
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }
        }

        [UnityTest]
        public IEnumerator Gdd334PreReleaseLeaderAurasApplyOnlyTheThreeTrainingStats()
        {
            var expected = new (string Role, DevelopmentLeaderEffect Effect, float Amount, string Label, bool Active)[]
            {
                (DevelopmentRoleCatalog.LogisticsRoleId, DevelopmentLeaderEffect.MagazineCapacity, 10, "탄창 용량 +10", false),
                ("designated-marksman", DevelopmentLeaderEffect.CriticalChancePoints, 5, "치명타율 +5%p", false),
                ("pyro-specialist", DevelopmentLeaderEffect.FirePercent, 10, "화염 타입 효과 +10%", false),
                (MatchCoreRules.EnergySpecialistId, DevelopmentLeaderEffect.EnergyRecovery, .5f, "MP 자연회복 +0.5/초", true),
                (MatchCoreRules.InfiltrationSpecialistId, DevelopmentLeaderEffect.Movement, .1f, "이동 스탯 +0.1", true),
                ("demolition-specialist", DevelopmentLeaderEffect.ExplosivePercent, 10, "폭발 타입 효과 +10%", false),
                ("bio-enhanced-operative", DevelopmentLeaderEffect.HealthRecovery, 1, "HP 자연회복 +1/초", true),
            };
            foreach (var row in expected)
            {
                var design = MatchCoreRules.FindPreReleaseRole(row.Role);
                Assert.That(design.ApprovedLeaderAura, Is.EqualTo((row.Effect, row.Amount)), row.Role);
                Assert.That(UiText.PreReleaseLeaderAura(design, korean: true),
                    Does.Contain(row.Label).And.EndsWith(row.Active ? "QA16 적용" : "표시 전용"), row.Role);
                Assert.That(LeaderAura.ForDevelopmentRole(row.Role).Role, Is.EqualTo(row.Active ? row.Role : null));
                Assert.That(LeaderAura.ForRole(row.Role).Role, Is.Null, row.Role);
            }

            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;
            var panel = command.OpenDevelopmentRoster();
            try
            {
                var energyLeader = Add(MatchCoreRules.EnergySpecialistId);
                var moveLeader = Add(MatchCoreRules.InfiltrationSpecialistId);
                var healthLeader = Add("bio-enhanced-operative");
                var recipient = Add(DevelopmentRoleCatalog.LogisticsRoleId);
                Assert.That(panel.TryStartTraining(), Is.True);
                var point = command.DevelopmentTrainingUnits[0].transform.position;
                foreach (var unit in command.DevelopmentTrainingUnits)
                    Assert.That(unit.Navigation.Agent.Warp(point), Is.True);

                Assert.That(recipient.DevelopmentLeaderAura.EnergyRecovery, Is.EqualTo(.5f));
                Assert.That(energyLeader.DevelopmentLeaderAura.Role, Is.Null);
                recipient.ReceiveEnvironmentEnergy(-20);
                double energy = recipient.Energy;
                double recovery = recipient.EnergyRecovery.Value;
                recipient.Advance(1);
                Assert.That(recipient.Energy, Is.EqualTo(energy + recovery).Within(.001));

                float move = recipient.Move;
                SetLeader(moveLeader);
                Assert.That(recipient.DevelopmentLeaderAura.EnergyRecovery, Is.Zero);
                Assert.That(recipient.Move, Is.EqualTo(move + .1f).Within(.001));

                SetLeader(healthLeader);
                Assert.That(recipient.Move, Is.EqualTo(move).Within(.001));
                Assert.That(recipient.ExerciseRecovery(), Is.True);
                double health = recipient.Health;
                Assert.That(recipient.HealthRecovery, Is.EqualTo(MatchCoreRules.RecoveryPerSecond + 1).Within(.001));
                recipient.Advance(1);
                Assert.That(recipient.Health, Is.EqualTo(health + MatchCoreRules.RecoveryPerSecond + 1).Within(.001));
                Assert.That(command.MarkSelectedDevelopmentInactive(), Is.True);
                Assert.That(recipient.HealthRecovery, Is.EqualTo(MatchCoreRules.RecoveryPerSecond).Within(.001));

                DevelopmentRosterMember Add(string role)
                {
                    Assert.That(panel.Roster.Add(role), Is.EqualTo(FormationIssue.None));
                    return panel.Roster.Selected;
                }

                void SetLeader(DevelopmentRosterMember member)
                {
                    command.SelectDevelopmentMember(member.Member);
                    Assert.That(command.MakeDevelopmentLeader(), Is.True);
                }
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }
        }

        [UnityTest]
        public IEnumerator LeadershipChangesRangeRecoveryAndSightInMixedTrainingAndAfterResume()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            var folder = Path.Combine(Path.GetTempPath(), "tf-qa16-leader-" + Guid.NewGuid().ToString("N"));
            try
            {
                var medic = Add(ClassSkills.Medic);
                var scout = Add(ClassSkills.Scout);
                var logistics = Add(DevelopmentRoleCatalog.LogisticsRoleId);
                Assert.That(panel.TryStartTraining(), Is.True);
                Assert.That(command.TrainingEnvironment.World.TryRestore(WorldTimeState.At(WorldClock.AtHour(12))), Is.True);
                var weather = command.TrainingEnvironment.Weather.Snapshot;
                weather.options.fixedKind = WeatherKind.Clear;
                weather.options.fixedLevel = 0;
                Assert.That(command.TrainingEnvironment.Weather.TryRestore(weather), Is.True);
                Assert.That(command.TrainingEnvironment.World.IsNight, Is.False);

                var medicUnit = Unit(medic);
                var scoutUnit = Unit(scout);
                var recipient = Unit(logistics);
                Vector3 origin = medicUnit.transform.position;
                Assert.That(LeaderAura.Covers(origin, origin + Vector3.right * 200), Is.True);
                Assert.That(LeaderAura.Covers(origin, origin + Vector3.right * 201), Is.False);
                Assert.That(scoutUnit.Navigation.Agent.Warp(origin), Is.True);
                Assert.That(recipient.Navigation.Agent.Warp(origin), Is.True);
                Assert.That(logistics.ExerciseRecovery(), Is.True);
                Assert.That(medic.DevelopmentLeaderAura.HealthRecovery, Is.Zero);
                Assert.That(logistics.HealthRecovery, Is.EqualTo(2));
                double hp = logistics.Health;
                panel.Roster.Advance(1);
                Assert.That(logistics.Health, Is.EqualTo(hp + 2).Within(.001));

                bool outside = false;
                foreach (var direction in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                {
                    if (!recipient.Navigation.TrySpawnPosition(origin + direction * 250, 10, out var far) ||
                        LeaderAura.Covers(origin, far) || !recipient.Navigation.Agent.Warp(far)) continue;
                    outside = true;
                    break;
                }
                Assert.That(outside, Is.True, "The authored map must provide a valid position outside the aura.");
                Assert.That(logistics.HealthRecovery, Is.EqualTo(.5));
                hp = logistics.Health;
                panel.Roster.Advance(1);
                Assert.That(logistics.Health, Is.EqualTo(hp + .5).Within(.001));
                Assert.That(recipient.Navigation.Agent.Warp(origin), Is.True);

                command.SelectDevelopmentMember(medic.Member);
                Assert.That(command.MarkSelectedDevelopmentInactive(), Is.True);
                Assert.That(logistics.HealthRecovery, Is.EqualTo(.5));

                command.SelectDevelopmentMember(logistics.Member);
                float baseSight = command.DevelopmentExplorationRange;
                command.SelectDevelopmentMember(scout.Member);
                Assert.That(command.MakeDevelopmentLeader(), Is.True);
                Assert.That(scoutUnit.IsLeader, Is.True);
                Assert.That(medicUnit.IsLeader, Is.False);
                Assert.That(scout.DevelopmentLeaderAura.Sight, Is.Zero);
                command.SelectDevelopmentMember(logistics.Member);
                Assert.That(command.DevelopmentExplorationRange, Is.EqualTo(baseSight + 50).Within(.001));

                var store = new DevelopmentTrainingStore(folder);
                string file = panel.ExportTrainingCheckpoint(store);
                Assert.That(file, Is.Not.Null);
                command.EndDevelopmentTraining();
                Assert.That(panel.ImportTrainingCheckpoint(store, file), Is.True);
                Assert.That(panel.Roster.Formation.Leader.RoleId, Is.EqualTo(ClassSkills.Scout));
                Assert.That(command.DevelopmentTrainingUnits.Single(unit => unit.IsLeader).DeploymentMember.RoleId,
                    Is.EqualTo(ClassSkills.Scout));
                Assert.That(command.DevelopmentExplorationRange, Is.EqualTo(baseSight + 50).Within(.001));
                Assert.That(command.MakeDevelopmentLeader(), Is.True);
                Assert.That(command.DevelopmentExplorationRange, Is.EqualTo(baseSight).Within(.001));
                Assert.That(command.ActiveEncounter, Is.Null);

                DevelopmentRosterMember Add(string role)
                {
                    Assert.That(panel.Roster.Add(role), Is.EqualTo(FormationIssue.None));
                    return panel.Roster.Selected;
                }

                SquadUnit Unit(DevelopmentRosterMember state) =>
                    command.DevelopmentTrainingUnits.Single(unit => unit.DeploymentMember.Id == state.Member.Id);
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }
    }
}
