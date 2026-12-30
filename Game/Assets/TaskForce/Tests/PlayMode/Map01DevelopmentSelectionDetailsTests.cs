using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentSelectionDetailsTests
    {
        [UnityTest]
        public IEnumerator DetailsFollowTheLiveSingleSelectionAcrossClearGroupAndRestore()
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
                Assert.That(panel.Roster.Add(ClassSkills.Rifleman), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.Roster.Add("bio-enhanced-operative"), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var units = command.DevelopmentTrainingUnits;
                var selection = Object.FindFirstObjectByType<UnitSelection>();
                command.SelectDevelopmentMember(units[0].DeploymentMember);
                var first = panel.DetailMember;
                Assert.That(first.Member.RoleId, Is.EqualTo(ClassSkills.Rifleman));

                selection.Clear();
                Assert.That(panel.Roster.Selected, Is.SameAs(first));
                Assert.That(panel.DetailMember, Is.Null);
                Assert.That(command.DevelopmentSelectedUnits, Is.Empty);

                command.SelectDevelopmentSquad();
                Assert.That(command.DevelopmentSelectedUnits.Select(unit => unit.DeploymentMember.Id),
                    Is.EqualTo(units.Select(unit => unit.DeploymentMember.Id)));
                Assert.That(panel.DetailMember, Is.Null);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);

                command.SelectDevelopmentMember(units[1].DeploymentMember);
                Assert.That(panel.DetailMember, Is.SameAs(command.DevelopmentSkillMember));
                Assert.That(panel.DetailMember.MaximumHealth, Is.GreaterThan(first.MaximumHealth));
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                Assert.That(panel.DetailMember, Is.Null);
                Assert.That(command.DevelopmentSelectedUnits.Count, Is.EqualTo(2));

                command.SelectDevelopmentMember(command.DevelopmentTrainingUnits[1].DeploymentMember);
                Assert.That(panel.DetailMember, Is.SameAs(command.DevelopmentSkillMember));
                Assert.That(panel.DetailMember.Member.RoleId, Is.EqualTo("bio-enhanced-operative"));
                Assert.That(panel.DetailMember.Health, Is.EqualTo(panel.DetailMember.MaximumHealth));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }
        }
    }
}
