using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentOverchargeExerciseTests
    {
        [UnityTest]
        public IEnumerator OverchargeUsesOneSelectedMarkerAndRestoresItsOwnCooldown()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            Assert.That(panel.Roster.Add("advanced-weapons-specialist"), Is.EqualTo(FormationIssue.None));
            var member = panel.Roster.Selected;
            member.Progression.AwardExperience(100000);
            Assert.That(member.Invest(GrowthSkill.R), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(panel.TryStartTraining(), Is.True);

            Assert.That(command.UseDevelopmentOverchargeExercise(), Is.EqualTo(SkillResult.Locked));
            int[] expectedHpChanges = { 1000, 1500, 2000, 3000 };
            foreach (int expected in expectedHpChanges)
            {
                Assert.That(member.Invest(GrowthSkill.E), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(member.SkillPreview(GrowthSkill.E).Value.AreaHealthLoss, Is.EqualTo(expected));
            }

            var origin = command.DevelopmentTrainingUnits[0].transform.position;
            for (int count = 0; count < 2; count++)
            {
                Assert.That(command.BeginDevelopmentBioMarker(1, sustained: true), Is.True);
                Assert.That(command.ConfirmDevelopmentBioMarker(origin), Is.True);
            }
            var first = command.DevelopmentBioMarkers[0];
            var second = command.DevelopmentBioMarkers[1];
            Assert.That(command.UseDevelopmentOverchargeExercise(), Is.EqualTo(SkillResult.NoBenefit));
            Assert.That(command.SelectDevelopmentBioMarker(first.Id, true), Is.True);
            Assert.That(command.SelectDevelopmentBioMarker(second.Id, true), Is.True);
            Assert.That(command.UseDevelopmentOverchargeExercise(), Is.EqualTo(SkillResult.NoBenefit));
            Assert.That(member.Energy, Is.EqualTo(member.MaximumEnergy));
            Assert.That(member.ReadSkill(GrowthSkill.E).Cooldown, Is.Zero);
            Assert.That(command.SelectDevelopmentBioMarker(second.Id, false), Is.True);

            Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.E), Is.True);
            Assert.That(first.Health, Is.EqualTo(first.MaximumHealth - 3000));
            Assert.That(second.Health, Is.EqualTo(second.MaximumHealth));
            Assert.That(member.Energy, Is.EqualTo(member.MaximumEnergy - 60));
            Assert.That(member.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(120));
            Assert.That(member.ReadSkill(GrowthSkill.R).Cooldown, Is.Zero);
            Assert.That(command.UseDevelopmentOverchargeExercise(), Is.EqualTo(SkillResult.Cooldown));

            panel.Roster.Advance(20);
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);
            panel.Roster.Advance(110);
            Assert.That(panel.LoadSessionCheckpoint(), Is.True);
            member = command.DevelopmentSkillMember;
            first = command.DevelopmentBioMarkers[0];
            Assert.That(first.Health, Is.EqualTo(first.MaximumHealth - 3000));
            Assert.That(command.DevelopmentBioMarkerSelected(first.Id), Is.True);
            Assert.That(member.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(100));

            for (int rank = 1; rank <= 3; rank++)
                Assert.That(member.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(member.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(100));
            panel.Roster.Advance(100);
            Assert.That(command.UseDevelopmentOverchargeExercise(), Is.EqualTo(SkillResult.Applied));
            Assert.That(first.Health, Is.EqualTo(first.MaximumHealth - 6000));
            Assert.That(member.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(110));
            Assert.That(command.ActiveEncounter, Is.Null);
            Object.Destroy(panel);
            yield return null;
        }
    }
}
