using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentExpeditionTests
    {
        [UnityTest]
        public IEnumerator RescueKeepsBoardedCrewAcrossRewindAndFinishesOnlyOnce()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            Assert.That(panel.Roster.Add("infiltration-specialist"), Is.EqualTo(FormationIssue.None));
            Assert.That(panel.Roster.Add("bio-enhanced-operative"), Is.EqualTo(FormationIssue.None));
            Assert.That(panel.TryStartTraining(expedition: true), Is.True);
            var run = command.TrainingExpedition;
            int firstId = command.DevelopmentTrainingUnits[0].DeploymentMember.Id;
            Assert.That(run.Rescue.Phase, Is.EqualTo(EvacuationPhase.Hidden));
            panel.Roster.Advance(2699 - run.Rescue.Elapsed);
            Assert.That(run.Rescue.VisibleSite, Is.Null);
            Assert.That(command.BoardSelectedDevelopmentRescue(), Is.False);
            panel.Roster.Advance(1);
            var site = run.Rescue.VisibleSite.Value;
            Assert.That(run.Rescue.Phase, Is.EqualTo(EvacuationPhase.Incoming));
            Assert.That(command.BoardSelectedDevelopmentRescue(), Is.False);

            command.SetDevelopmentTrainingPaused(true);
            try
            {
                yield return null;
                Assert.That(run.Rescue.Elapsed, Is.EqualTo(2700).Within(.001));
                command.SetDevelopmentTrainingPaused(false);
                panel.Roster.Advance(300);
                Assert.That(run.Rescue.CanBoard, Is.True);
                var first = command.DevelopmentTrainingUnits[0];
                command.SelectDevelopmentMember(first.DeploymentMember);
                Assert.That(command.BoardSelectedDevelopmentRescue(), Is.True);
                Assert.That(run.IsApproaching(firstId), Is.True);
                Assert.That(first.Navigation.HasDestination, Is.True);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);

                run = command.TrainingExpedition;
                first = command.DevelopmentTrainingUnits[0];
                Assert.That(run.IsApproaching(firstId), Is.True);
                Assert.That(first.Navigation.HasDestination, Is.True);
                Assert.That(first.Navigation.Agent.Warp(site), Is.True);
                command.AdvanceDevelopmentExpedition();
                Assert.That(run.HasBoarded(firstId), Is.True);
                Assert.That(first.gameObject.activeSelf, Is.False);
                Assert.That(run.BoardedCount, Is.EqualTo(1));
                Assert.That(run.Rescue.Result, Is.Null);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);

                var second = command.DevelopmentTrainingUnits[1];
                Assert.That(second.Navigation.Agent.Warp(site), Is.True);
                command.SelectDevelopmentMember(second.DeploymentMember);
                Assert.That(command.BoardSelectedDevelopmentRescue(), Is.True);
                var all = run.Rescue.Result;
                Assert.That(all.Outcome, Is.EqualTo(EvacuationOutcome.All));
                Assert.That(all.Extracted, Is.EqualTo(2));
                Assert.That(command.DevelopmentTrainingPaused, Is.True);
                panel.Roster.Advance(300);
                Assert.That(run.Rescue.Result, Is.SameAs(all));
                Assert.That(command.BoardSelectedDevelopmentRescue(), Is.False);

                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                run = command.TrainingExpedition;
                Assert.That(command.DevelopmentTrainingUnits[0].HasExtracted, Is.True);
                Assert.That(command.DevelopmentTrainingUnits[0].gameObject.activeSelf, Is.False);
                Assert.That(command.DevelopmentTrainingUnits[1].gameObject.activeSelf, Is.True);
                Assert.That(run.Rescue.Elapsed, Is.EqualTo(3000).Within(.001));
                panel.Roster.Advance(300);
                command.AdvanceDevelopmentExpedition();
                Assert.That(run.Rescue.Elapsed, Is.EqualTo(3300));
                Assert.That(run.Rescue.CanBoard, Is.False);
                Assert.That(run.Rescue.Result.Outcome, Is.EqualTo(EvacuationOutcome.Partial));
                Assert.That(run.Rescue.Result.Extracted, Is.EqualTo(1));
                Assert.That(run.Rescue.Result.Missing, Is.EqualTo(1));
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                run = command.TrainingExpedition;
                Assert.That(run.Rescue.Result.Outcome, Is.EqualTo(EvacuationOutcome.Partial));
                Assert.That(run.BoardedCount, Is.EqualTo(1));
                Assert.That(command.DevelopmentTrainingPaused, Is.True);
                Assert.That(command.BoardSelectedDevelopmentRescue(), Is.False);
                Assert.That(command.ActiveEncounter, Is.Null);
            }
            finally
            {
                Object.Destroy(panel);
            }
            yield return null;
        }
    }
}
