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
    public sealed class Map01DevelopmentSharedExperienceTests
    {
        [UnityTest]
        public IEnumerator ManualSquadSharingUsesMatchEligibilityFractionalAwardsAndIndependentResume()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            var folder = Path.Combine(Path.GetTempPath(), "tf-qa16-shared-xp-" + Guid.NewGuid().ToString("N"));
            try
            {
                foreach (string role in new[] { ClassSkills.Rifleman, ClassSkills.Medic, ClassSkills.Scout, ClassSkills.Radio,
                    ClassSkills.Engineer, ClassSkills.Riot, "pyro-specialist", DevelopmentRoleCatalog.LogisticsRoleId })
                    Assert.That(panel.Roster.Add(role), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var units = command.DevelopmentTrainingUnits.ToArray();
                var ids = units.Select(unit => unit.DeploymentMember.Id).ToArray();
                var members = units.Select(unit => panel.Roster.StateFor(unit.DeploymentMember)).ToArray();
                Vector3 center = units[0].transform.position;
                foreach (var unit in units) Assert.That(unit.Navigation.Agent.Warp(center), Is.True);
                command.SelectDevelopmentMember(members[0].Member);

                Assert.That(command.DevelopmentExperienceRecipients().Count, Is.EqualTo(8));
                Assert.That(panel.TryGrantTrainingExperience("100.5", shareWithSquad: true), Is.True);
                Assert.That(panel.TryGrantTrainingExperience("100.5", shareWithSquad: true), Is.False);
                Assert.That(members.All(member => member.Progression.TotalEarnedExperience == 65.325m), Is.True);

                var boundary = new ExperienceSharing(MatchCoreRules.SharingRadius);
                Assert.That(boundary.IsEligible(true, Vector3.right * 300, Vector3.zero), Is.True);
                Assert.That(boundary.IsEligible(true, Vector3.right * 300.01f, Vector3.zero), Is.False);
                members[1].Progression.AwardExperience(100000);
                var capped = members[1].Progression;
                Assert.That(capped.Level, Is.EqualTo(20));
                Assert.That(capped.AttributePoints, Is.EqualTo(20));
                Assert.That(capped.SkillPoints, Is.EqualTo(20));
                decimal postCap = capped.PostCapExperience;

                bool outside = false;
                foreach (var direction in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                {
                    if (!units[2].Navigation.TrySpawnPosition(center + direction * 350, 10, out var far) ||
                        boundary.IsEligible(true, far, center) || !units[2].Navigation.Agent.Warp(far)) continue;
                    outside = true;
                    break;
                }
                Assert.That(outside, Is.True);
                command.SelectDevelopmentMember(members[3].Member);
                Assert.That(command.MarkSelectedDevelopmentInactive(), Is.True);
                units[4].HasExtracted = true;
                command.SelectDevelopmentMember(members[0].Member);
                yield return null;

                Assert.That(command.DevelopmentExperienceRecipients().Count, Is.EqualTo(5));
                Assert.That(panel.TryGrantTrainingExperience("10.5", shareWithSquad: true), Is.True);
                Assert.That(capped.Level, Is.EqualTo(20));
                Assert.That(capped.PostCapExperience, Is.EqualTo(postCap + 8.925m));
                Assert.That(capped.AttributePoints, Is.EqualTo(20));
                Assert.That(capped.SkillPoints, Is.EqualTo(20));
                foreach (int index in new[] { 0, 5, 6, 7 })
                    Assert.That(members[index].Progression.TotalEarnedExperience, Is.EqualTo(74.25m));
                foreach (int index in new[] { 2, 3, 4 })
                    Assert.That(members[index].Progression.TotalEarnedExperience, Is.EqualTo(65.325m));

                units[4].HasExtracted = false;
                var expected = members.Select(member => member.Progression.TotalEarnedExperience).ToArray();
                command.SetDevelopmentTrainingPaused(true);
                Assert.That(panel.TryGrantTrainingExperience("10.5", shareWithSquad: true), Is.False);
                var store = new DevelopmentTrainingStore(folder);
                string file = panel.ExportTrainingCheckpoint(store);
                Assert.That(file, Is.Not.Null);
                command.EndDevelopmentTraining();
                Assert.That(panel.ImportTrainingCheckpoint(store, file), Is.True);
                Assert.That(command.DevelopmentTrainingUnits.Select(unit => unit.DeploymentMember.Id), Is.EqualTo(ids));
                Assert.That(command.DevelopmentTrainingUnits.Select(unit => unit.Progression.TotalEarnedExperience), Is.EqualTo(expected));
                Assert.That(command.DevelopmentSkillMember.Progression.TotalEarnedExperience, Is.EqualTo(74.25m));
                Assert.That(command.ActiveEncounter, Is.Null);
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
