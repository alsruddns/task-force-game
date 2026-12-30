using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentEnvironmentTests
    {
        [UnityTest]
        public IEnumerator BurnTicksResumeAndWyvernExposureRemainsSingleSource()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) UnityEngine.Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            Assert.That(panel.Roster.Add("pyro-specialist"), Is.EqualTo(FormationIssue.None));
            var pyro = panel.Roster.Selected;
            pyro.Progression.AwardExperience(3000);
            Assert.That(pyro.Invest(GrowthSkill.Q), Is.EqualTo(InvestmentResult.Applied));
            for (int rank = 0; rank < 4; rank++)
                Assert.That(pyro.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(panel.TryStartTraining(), Is.True);
            var exercise = panel.Roster.BurnExercise;
            Assert.That(exercise.Attach(pyro), Is.True);
            Assert.That(exercise.Status, Is.EqualTo((1, 20, 20d)));
            panel.Roster.Advance(.4);
            Assert.That(exercise.Attach(pyro), Is.True);
            Assert.That(exercise.Status, Is.EqualTo((2, 40, 20d)));
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);

            Time.timeScale = 0;
            yield return null;
            Assert.That(exercise.Health, Is.EqualTo(DevelopmentBurnExercise.TargetMaximumHealth));
            Assert.That(exercise.Status.Remaining, Is.EqualTo(20));
            Time.timeScale = 1;
            panel.Roster.Advance(2);
            Assert.That(exercise.Health, Is.EqualTo(1920));
            Assert.That(panel.LoadSessionCheckpoint(), Is.True);
            exercise = panel.Roster.BurnExercise;
            panel.Roster.Advance(.59);
            Assert.That(exercise.Health, Is.EqualTo(2000));
            panel.Roster.Advance(.02);
            Assert.That(exercise.Health, Is.EqualTo(1960));
            panel.Roster.Advance(20);
            Assert.That(exercise.Status.Stacks, Is.Zero);
            double expiredHealth = exercise.Health;
            panel.Roster.Advance(10);
            Assert.That(exercise.Health, Is.EqualTo(expiredHealth));
            Assert.That(command.ActiveEncounter, Is.Null);

            var area = new WyvernStormArea(Guid.NewGuid(), Vector3.zero);
            var point = new Vector3(100, 40, 0);
            var exposure = WyvernExposure.Read(new[] { area, area }, point, true, false, false);
            Assert.That(exposure.Sources, Is.EqualTo(1));
            double health = 100;
            exposure.Advance(.5, amount => health -= CombatDamage.Route(DamageKind.FixedArea, amount, 0, health).HealthLoss);
            Assert.That(health, Is.EqualTo(85));
            Assert.That(WyvernExposure.Read(new[] { area }, point, true, true, false).State, Is.EqualTo(WyvernExposureState.None));
            Assert.That(WyvernExposure.Read(new[] { area }, point, false, false, false).State, Is.EqualTo(WyvernExposureState.None));
            Assert.That(WyvernExposure.Read(new[] { area }, point + Vector3.right, true, false, false).State,
                Is.EqualTo(WyvernExposureState.None));
            Assert.That(WyvernExposure.Read(new[] { area }, point, true, null, false).State, Is.EqualTo(WyvernExposureState.IndoorStatePending));
            var overlap = WyvernExposure.Read(new[] { area, new WyvernStormArea(Guid.NewGuid(), Vector3.zero) }, point, true, false, false);
            Assert.That(overlap.State, Is.EqualTo(WyvernExposureState.OverlapPending));
            overlap.Advance(1, _ => Assert.Fail("No combined amount is approved."));
            var weatherOverlap = WyvernExposure.Read(new[] { area }, point, true, false, true);
            Assert.That(weatherOverlap.State, Is.EqualTo(WyvernExposureState.OverlapPending));
            Assert.That(weatherOverlap.WeatherOverlap, Is.True);
            weatherOverlap.Advance(1, _ => Assert.Fail("Existing weather and Wyvern amounts must not be combined."));

            UnityEngine.Object.Destroy(panel);
            yield return null;
        }
    }
}
