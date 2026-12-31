using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentResonanceExerciseTests
    {
        [UnityTest]
        public IEnumerator UpkeepStopsAtExactSpendAndPausedCheckpointKeepsShutdown()
        {
            Assert.That(EnergyUpkeep.Advance(.375, 10, .5, 1, .75, true), Is.EqualTo((0d, false)));
            Assert.That(EnergyUpkeep.Advance(.375, 10, .5, 1, 1, true), Is.EqualTo((.125, false)));
            Assert.That(EnergyUpkeep.Advance(0, 10, .5, 1, 1, true), Is.EqualTo((.5, false)));

            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            try
            {
                var leader = Add(MatchCoreRules.EnergySpecialistId);
                var energy = Add(MatchCoreRules.EnergySpecialistId, GrowthSkill.W);
                var bio = Add("bio-enhanced-operative", GrowthSkill.W, GrowthSkill.E);
                int energyId = energy.Member.Id, bioId = bio.Member.Id;
                Assert.That(panel.TryStartTraining(), Is.True);
                Vector3 point = Unit(leader.Member.Id).transform.position;
                foreach (var unit in command.DevelopmentTrainingUnits)
                    Assert.That(unit.Navigation.Agent.Warp(point), Is.True);

                energy.ReceiveEnvironmentEnergy(-20);
                double ep = energy.Energy;
                Assert.That(energy.UseSkill(GrowthSkill.W), Is.EqualTo(SkillResult.Applied));
                energy.Advance(.75);
                Assert.That(energy.Energy, Is.EqualTo(ep).Within(.001));
                Assert.That(energy.ReadSkill(GrowthSkill.W).Active, Is.True);
                Assert.That(energy.UseSkill(GrowthSkill.W), Is.EqualTo(SkillResult.Applied));
                energy.Advance(.25);
                Assert.That(energy.Energy, Is.EqualTo(ep + .25).Within(.001));
                Assert.That(energy.ReadSkill(GrowthSkill.W).Active, Is.False);

                float normalSpeed = Unit(bioId).Navigation.WalkSpeed;
                Assert.That(bio.ExerciseRecovery(), Is.True);
                int cost = bio.VitalWPreview.Value.Energy;
                bio.ReceiveEnvironmentEnergy(cost - bio.Energy);
                Assert.That(bio.UseSkill(GrowthSkill.E), Is.EqualTo(SkillResult.Applied));
                Assert.That(Unit(bioId).Navigation.WalkSpeed, Is.LessThan(normalSpeed));
                Assert.That(bio.UseSkill(GrowthSkill.W), Is.EqualTo(SkillResult.Applied));
                Assert.That(bio.Energy, Is.Zero);
                Assert.That(bio.ReadSkill(GrowthSkill.E).Active, Is.False);
                Assert.That(Unit(bioId).Navigation.WalkSpeed, Is.EqualTo(normalSpeed).Within(.001));

                command.SetDevelopmentTrainingPaused(true);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                Assert.That(command.DevelopmentTrainingPaused, Is.True);
                bio = panel.Roster.StateFor(Unit(bioId).DeploymentMember);
                energy = panel.Roster.StateFor(Unit(energyId).DeploymentMember);
                Assert.That(bio.Energy, Is.Zero);
                Assert.That(bio.ReadSkill(GrowthSkill.E).Active, Is.False);
                Assert.That(energy.Energy, Is.EqualTo(ep + .25).Within(.001));
                Assert.That(energy.ReadSkill(GrowthSkill.W).Active, Is.False);
                Assert.That(Unit(bioId).Navigation.WalkSpeed, Is.EqualTo(normalSpeed).Within(.001));

                DevelopmentRosterMember Add(string role, params GrowthSkill[] ranks)
                {
                    Assert.That(panel.Roster.Add(role), Is.EqualTo(FormationIssue.None));
                    var member = panel.Roster.Selected;
                    member.Progression.AwardExperience(100000);
                    foreach (var slot in ranks)
                        Assert.That(member.Invest(slot), Is.EqualTo(InvestmentResult.Applied));
                    return member;
                }

                SquadUnit Unit(int id) => command.DevelopmentTrainingUnits.Single(unit => unit.DeploymentMember.Id == id);
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }
        }

        [UnityTest]
        public IEnumerator ManualResonanceUsesOnlyDistinctChosenMarkersAndExistingWResourceTime()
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
                Assert.That(panel.Roster.Add(DevelopmentRosterMember.ResonanceExerciseRole), Is.EqualTo(FormationIssue.None));
                var member = panel.Roster.Selected;
                member.Progression.AwardExperience(100000);
                Assert.That(member.Invest(GrowthSkill.W), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(panel.TryStartTraining(), Is.True);
                command.SelectDevelopmentMember(member.Member);
                var origin = command.DevelopmentTrainingUnits.Single().transform.position;
                for (int index = 0; index < 5; index++)
                {
                    Assert.That(command.BeginDevelopmentBioMarker(1), Is.True);
                    Assert.That(command.ConfirmDevelopmentBioMarker(origin), Is.True);
                }
                var ids = command.DevelopmentBioMarkers.Select(marker => marker.Id).ToArray();
                double full = command.DevelopmentBioMarkers[0].Health;

                Assert.That(member.ResonanceExercise, Is.EqualTo((1, 70, false)));
                Assert.That(command.ApplyDevelopmentResonanceExercise(new[] { ids[0] }), Is.EqualTo(SkillResult.Blocked));
                Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.W), Is.True);
                Assert.That(member.ResonanceExercise, Is.EqualTo((1, 70, true)));
                double mp = member.Energy;
                Assert.That(command.ApplyDevelopmentResonanceExercise(ids.Take(2).ToArray()), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(command.ApplyDevelopmentResonanceExercise(new[] { Guid.NewGuid() }), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(command.ApplyDevelopmentResonanceExercise(new[] { ids[0] }), Is.EqualTo(SkillResult.Applied));
                Assert.That(command.DevelopmentBioMarkers[0].Health, Is.EqualTo(full - 70));

                for (int rank = 2; rank <= 4; rank++)
                {
                    Assert.That(member.Invest(GrowthSkill.W), Is.EqualTo(InvestmentResult.Applied));
                    Assert.That(member.ResonanceExercise, Is.EqualTo((rank, 70, true)));
                }
                Assert.That(command.ApplyDevelopmentResonanceExercise(new[] { ids[0], ids[0] }),
                    Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(command.DevelopmentBioMarkers[0].Health, Is.EqualTo(full - 70));

                for (int rank = 1; rank <= 4; rank++)
                    Assert.That(member.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(member.ResonanceExercise, Is.EqualTo((4, 80, true)));

                Assert.That(command.SelectDevelopmentBioMarker(ids[4], true), Is.True);
                Assert.That(command.ApplyDevelopmentResonanceExercise(ids.Take(4).ToArray()), Is.EqualTo(SkillResult.Applied));
                Assert.That(command.DevelopmentBioMarkers.Select(marker => marker.Health),
                    Is.EqualTo(new[] { full - 150, full - 80, full - 80, full - 80, full }));
                Assert.That(command.DevelopmentBioSelectedCount, Is.EqualTo(1));
                Assert.That(member.Energy, Is.EqualTo(mp));
                Assert.That(member.ReadSkill(GrowthSkill.W).Cooldown, Is.Zero);

                panel.Roster.Advance(2);
                double expected = mp + (member.EnergyRecovery.Value - DevelopmentRosterMember.ResonanceEnergyPerSecond) * 2;
                Assert.That(member.Energy, Is.EqualTo(expected).Within(.001));
                command.SetDevelopmentTrainingPaused(true);
                Assert.That(command.ApplyDevelopmentResonanceExercise(new[] { ids[0] }), Is.EqualTo(SkillResult.Blocked));
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                member = command.DevelopmentSkillMember;
                Assert.That(member.ResonanceExercise, Is.EqualTo((4, 80, true)));
                Assert.That(member.Energy, Is.EqualTo(expected).Within(.001));
                Assert.That(command.DevelopmentBioMarkers[0].Health, Is.EqualTo(full - 150));
                Assert.That(command.DevelopmentBioMarkers[4].Health, Is.EqualTo(full));
                Assert.That(command.ActiveEncounter, Is.Null);
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }
        }
    }
}
