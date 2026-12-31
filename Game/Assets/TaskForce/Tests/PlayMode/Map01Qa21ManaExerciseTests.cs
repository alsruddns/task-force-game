using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01Qa21ManaExerciseTests
    {
        [UnityTest]
        public IEnumerator ElectronicSourceExerciseReducesOnlyPracticeManaAndRestoresIt()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Object.Destroy(command.GetComponent<FormationPanel>());
            yield return null;

            var panel = command.OpenDevelopmentRoster(expandedRoster: true);
            try
            {
                Assert.That(panel.Roster.Add("electronic-warfare-specialist"), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var member = command.DevelopmentSkillMember;
                var pad = Map01Probe.CampfirePad;
                var unit = command.DevelopmentTrainingUnits[0];
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, pad, Vector3.back), Is.True);
                var origin = MapRoute.Flat(unit.transform.position);
                var distant = command.DevelopmentMapRegions.First(region =>
                    (MapRoute.Flat(region.Point) - origin).sqrMagnitude > 100 * 100).Point;

                Assert.That(command.UseDevelopmentManaExercise(), Is.EqualTo(SkillResult.Locked));
                Assert.That(command.ReadDevelopmentSkillInput(true, false, null), Is.True);
                yield return null;
                Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.E), Is.True);
                Assert.That(member.Progression.SkillRank(GrowthSkill.E), Is.EqualTo(1));
                Assert.That(member.Invest(GrowthSkill.R), Is.EqualTo(InvestmentResult.Inactive));
                Assert.That(member.Design.Signal.manaExercise.drain, Is.EqualTo(new[] { 100, 150, 200, 250 }));

                member.Progression.AwardExperience(100000);
                for (int rank = 0; rank < 4; rank++)
                {
                    Assert.That(member.Invest(GrowthSkill.Q), Is.EqualTo(InvestmentResult.Applied));
                    Assert.That(member.DevelopmentSkillEnergyCost(GrowthSkill.W), Is.EqualTo(new[] { 29, 27, 26, 24 }[rank]));
                    Assert.That(member.DevelopmentSkillEnergyCost(GrowthSkill.E), Is.EqualTo(new[] { 57, 54, 51, 48 }[rank]));
                }

                var energy = member.Energy;
                var empty = PlacePractice(Map01MonsterDesignCatalog.CreeperId, pad);
                var outside = PlacePractice(Map01MonsterDesignCatalog.TitanId, distant);
                Assert.That(empty.Mana, Is.Zero);
                Assert.That(outside.Mana, Is.EqualTo(50));
                Assert.That(command.UseDevelopmentManaExercise(), Is.EqualTo(SkillResult.NoBenefit));
                Assert.That(member.Energy, Is.EqualTo(energy));
                Assert.That(member.ReadSkill(GrowthSkill.E).Cooldown, Is.Zero);

                var low = PlacePractice(Map01MonsterDesignCatalog.HunterId, pad);
                var high = PlacePractice(Map01MonsterDesignCatalog.TitanId, pad);
                Assert.That(low.Mana, Is.EqualTo(50));
                Assert.That(high.Mana, Is.EqualTo(50));
                high.Advance(500);
                Assert.That(high.Mana, Is.EqualTo(250));
                Assert.That(panel.Roster.BioExercises.Select(low.Id, true), Is.False);

                yield return null;
                energy = member.Energy;
                var highMana = high.Mana;
                var outsideMana = outside.Mana;
                Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.E), Is.True);
                Assert.That(low.Mana, Is.Zero);
                Assert.That(high.Mana, Is.EqualTo(highMana - 100));
                Assert.That(outside.Mana, Is.EqualTo(outsideMana));
                Assert.That(empty.Mana, Is.Zero);
                Assert.That(member.Energy, Is.EqualTo(energy - 48));
                Assert.That(member.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(120));
                Assert.That(command.UseDevelopmentManaExercise(), Is.EqualTo(SkillResult.Cooldown));
                Assert.That(member.Energy, Is.EqualTo(energy - 48));

                panel.Roster.Advance(5);
                Assert.That(low.Mana, Is.EqualTo(5).Within(0.001));
                Assert.That(high.Mana, Is.EqualTo(155).Within(0.001));
                Assert.That(member.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(115).Within(0.001));
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                Assert.That(command.DevelopmentBioMarkers.Single(value => value.Id == low.Id).Mana, Is.EqualTo(5).Within(0.001));
                Assert.That(command.DevelopmentBioMarkers.Single(value => value.Id == high.Id).Mana, Is.EqualTo(155).Within(0.001));
                Assert.That(command.DevelopmentSkillMember.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(115).Within(0.001));

                DevelopmentBioMarker PlacePractice(string profile, Vector3 point)
                {
                    Assert.That(command.BeginDevelopmentManaPracticeMarker(profile), Is.True);
                    Assert.That(command.ConfirmDevelopmentBioMarker(point), Is.True);
                    return command.DevelopmentBioMarkers.Last();
                }
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
                Time.timeScale = 1;
            }
        }
    }
}
