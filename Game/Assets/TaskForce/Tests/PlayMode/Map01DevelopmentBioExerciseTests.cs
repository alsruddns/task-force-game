using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentBioExerciseTests
    {
        [UnityTest]
        public IEnumerator BioExerciseUsesOnlySelectedEligibleMarkersAndRestoresCooldown()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            Assert.That(panel.Roster.Add("bio-enhanced-operative"), Is.EqualTo(FormationIssue.None));
            var bio = panel.Roster.Selected;
            bio.Progression.AwardExperience(3000);
            Assert.That(bio.Invest(GrowthSkill.R), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(bio.SkillPreview(GrowthSkill.R).Value.Cooldown, Is.EqualTo(90));
            for (int i = 0; i < 4; i++)
                Assert.That(bio.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(panel.TryStartTraining(), Is.True);
            var unit = command.DevelopmentTrainingUnits[0];
            var origin = unit.transform.position;

            Assert.That(command.UseDevelopmentBioExercise(), Is.EqualTo(SkillResult.NoBenefit));
            Assert.That(bio.Energy, Is.EqualTo(250));
            Assert.That(command.BeginDevelopmentBioMarker(4), Is.True);
            Assert.That(command.CancelDevelopmentBioMarker(), Is.True);
            Assert.That(command.ConfirmDevelopmentBioMarker(origin), Is.False);
            foreach (int grade in new[] { 1, 4, 3, 2, 2, 2, 4 })
                Register(command, origin, grade);

            Vector3 remote = default;
            bool foundRemote = false;
            foreach (var point in command.MinimapLayout.wavePoints)
            {
                if ((point - MapRoute.Flat(origin)).sqrMagnitude < 10000 ||
                    !unit.Navigation.TrySpawnPosition(new Vector3(point.x, origin.y, point.y), 10, out remote)) continue;
                foundRemote = true;
                break;
            }
            Assert.That(foundRemote, Is.True);
            Register(command, remote, 4);
            var markers = command.DevelopmentBioMarkers.ToArray();
            foreach (var marker in markers.Where((_, i) => i != 6))
                Assert.That(command.SelectDevelopmentBioMarker(marker.Id, true), Is.True);

            Time.timeScale = 0;
            Assert.That(command.UseDevelopmentBioExercise(), Is.EqualTo(SkillResult.Blocked));
            Time.timeScale = 1;
            Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.R), Is.True);
            Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.R), Is.True);
            Assert.That(bio.Energy, Is.EqualTo(150));
            Assert.That(bio.ReadSkill(GrowthSkill.R).Cooldown, Is.EqualTo(75).Within(.0001));
            Assert.That(markers.Skip(1).Take(5).All(marker => marker.Health == 3000), Is.True);
            Assert.That(markers[0].Health, Is.EqualTo(5000));
            Assert.That(markers[6].Health, Is.EqualTo(5000));
            Assert.That(markers[7].Health, Is.EqualTo(5000));
            Assert.That(command.UseDevelopmentBioExercise(), Is.EqualTo(SkillResult.Cooldown));
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);

            panel.Roster.Advance(76);
            Assert.That(command.UseDevelopmentBioExercise(), Is.EqualTo(SkillResult.Applied));
            Assert.That(panel.LoadSessionCheckpoint(), Is.True);
            Assert.That(command.DevelopmentSkillMember.Energy, Is.EqualTo(150));
            Assert.That(command.DevelopmentSkillMember.ReadSkill(GrowthSkill.R).Cooldown, Is.EqualTo(75).Within(.0001));
            Assert.That(command.DevelopmentBioMarkers.Select(marker => marker.Id), Is.EqualTo(markers.Select(marker => marker.Id)));
            Assert.That(command.DevelopmentBioMarkers[1].Health, Is.EqualTo(3000));
            Assert.That(command.DevelopmentBioSelectedCount, Is.EqualTo(7));
            Assert.That(command.ActiveEncounter, Is.Null);

            Object.Destroy(panel);
            yield return null;
        }

        private static void Register(UnitCommand command, Vector3 point, int grade)
        {
            Assert.That(command.BeginDevelopmentBioMarker(grade), Is.True);
            Assert.That(command.ConfirmDevelopmentBioMarker(point), Is.True);
        }
    }
}
