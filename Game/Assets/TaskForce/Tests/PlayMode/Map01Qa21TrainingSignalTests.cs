using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01Qa21TrainingSignalTests
    {
        [UnityTest]
        public IEnumerator SourceSignalUsesTheInstallationLifecycleAndShowsOnlyCoveredPracticeMarkers()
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
                var point = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(command.DevelopmentTrainingUnits[0],
                    point, Vector3.back), Is.True);

                member.Progression.AwardExperience(100000);
                for (int rank = 0; rank < 3; rank++) Assert.That(member.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
                for (int rank = 0; rank < 4; rank++) Assert.That(member.Invest(GrowthSkill.Q), Is.EqualTo(InvestmentResult.Applied));
                for (int rank = 0; rank < 2; rank++) Assert.That(member.Invest(GrowthSkill.W), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(member.Invest(GrowthSkill.E), Is.EqualTo(InvestmentResult.Inactive));
                Assert.That(member.Invest(GrowthSkill.R), Is.EqualTo(InvestmentResult.Inactive));
                Assert.That(member.SignalCooldownDuration, Is.EqualTo(180));
                Assert.That(member.SignalBaseEnergy, Is.EqualTo(24));

                var far = command.DevelopmentMapRegions.First(region =>
                    (MapRoute.Flat(region.Point) - MapRoute.Flat(point)).sqrMagnitude > 250 * 250).Point;
                Assert.That(command.BeginDevelopmentSignalPracticeMarker(), Is.True);
                Assert.That(command.ConfirmDevelopmentBioMarker(point), Is.True);
                Assert.That(command.BeginDevelopmentSignalPracticeMarker(), Is.True);
                Assert.That(command.ConfirmDevelopmentBioMarker(far), Is.True);
                Assert.That(command.DevelopmentBioMarkers.Any(command.DevelopmentSignalShowsMarker), Is.False);

                double energy = member.Energy;
                Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.W), Is.True);
                Assert.That(command.DevelopmentSignalAiming, Is.True);
                Assert.That(command.ConfirmDevelopmentInstallation(point + Vector3.right * 5), Is.False);
                Assert.That(member.Energy, Is.EqualTo(energy));
                Assert.That(command.ConfirmDevelopmentInstallation(point), Is.True);
                Assert.That(command.DevelopmentInstallationProgress?.Remaining, Is.EqualTo(2));
                Assert.That(command.CancelDevelopmentInstallation(), Is.True);
                Assert.That(member.Energy, Is.EqualTo(energy));
                Assert.That(command.DevelopmentInstallations, Is.Empty);

                Assert.That(command.AimDevelopmentTrainingSignal(), Is.True);
                Assert.That(command.ConfirmDevelopmentInstallation(point), Is.True);
                panel.Roster.Advance(0.75);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                member = command.DevelopmentSkillMember;
                Assert.That(command.DevelopmentInstallationProgress?.Remaining, Is.EqualTo(1.25).Within(0.001));
                Assert.That(member.Energy, Is.EqualTo(energy));
                panel.Roster.Advance(1.25);
                command.AdvanceDevelopmentInstallations();
                var site = command.DevelopmentInstallations.Single();
                Assert.That(member.Energy, Is.EqualTo(energy - 24));
                Assert.That(site.Health, Is.EqualTo(200));
                Assert.That(site.RevealRadius, Is.EqualTo(150));
                Assert.That(site.ExpiresAt - panel.Roster.Clock, Is.EqualTo(180));
                Assert.That(member.ReadSkill(GrowthSkill.W).Cooldown, Is.EqualTo(180));
                Assert.That(command.AimDevelopmentTrainingSignal(), Is.False);
                Assert.That(command.DevelopmentBioMarkers.Select(command.DevelopmentSignalShowsMarker), Is.EqualTo(new[] { true, false }));

                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                var restored = command.DevelopmentInstallations.Single();
                Assert.That(restored.EntityId, Is.EqualTo(site.EntityId));
                Assert.That(restored.ExpiresAt - panel.Roster.Clock, Is.EqualTo(180));
                Assert.That(command.DevelopmentBioMarkers.Select(command.DevelopmentSignalShowsMarker), Is.EqualTo(new[] { true, false }));
                Assert.That(command.RemoveDevelopmentTrainingSignal(restored), Is.True);
                Assert.That(restored.WasDestroyed, Is.True);
                Assert.That(command.DevelopmentInstallations, Is.Empty);
                Assert.That(command.DevelopmentBioMarkers.Any(command.DevelopmentSignalShowsMarker), Is.False);

                panel.Roster.Advance(180);
                Assert.That(command.AimDevelopmentTrainingSignal(), Is.True);
                Assert.That(command.ConfirmDevelopmentInstallation(point), Is.True);
                panel.Roster.Advance(2);
                command.AdvanceDevelopmentInstallations();
                Assert.That(command.DevelopmentInstallations.Count, Is.EqualTo(1));
                panel.Roster.Advance(180);
                Assert.That(command.DevelopmentInstallations, Is.Empty);
                Assert.That(command.DevelopmentBioMarkers.Any(command.DevelopmentSignalShowsMarker), Is.False);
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
