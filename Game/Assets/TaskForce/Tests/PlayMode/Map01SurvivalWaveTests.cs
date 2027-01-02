using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01SurvivalWaveTests
    {
        [UnityTest]
        public IEnumerator Map01ContinueKeepsWaveAutosaveDueOnFirstFrameAcrossBoundary()
        {
            string key = "taskforce.wave-resume-boundary." + System.Guid.NewGuid().ToString("N");
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), key);
            UnitCommand.Map01RosterTestHudPreferenceOverride = key;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                Click("Map01 Test Add medic");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                double boundary = encounter.SurvivalWaves.SettingsSnapshot().intervalSeconds;
                Click("Pause Match");
                AdvanceTo(encounter, boundary - .01);
                Assert.That(encounter.SurvivalWaves.Wave, Is.Zero);
                string runId = encounter.RunId;
                int seed = encounter.SurvivalWaves.Snapshot.seed;
                Click("Save and End Match Session");
                Click("Confirm Match Save");
                yield return null;
                yield return null;

                command = Object.FindFirstObjectByType<UnitCommand>();
                Click("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable) Click("Open Manual Saves");
                Click("Continue Slot 0");
                encounter = command.ActiveEncounter;
                Assert.That(encounter, Is.Not.Null);
                Assert.That(encounter.SurvivalWaves.Wave, Is.Zero);
                Assert.That(encounter.SurvivalWaves.Snapshot.seed, Is.EqualTo(seed));
                var saves = command.PlayerSaves;
                var profile = new TraitProfile();
                Assert.That(saves.List(MatchSaveType.Wave, out var before), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(before, Is.Empty);

                // Cross the boundary before the resumed encounter's first autosave tick.
                AdvanceTo(encounter, boundary + .05);
                yield return null;
                yield return null;

                Assert.That(saves.List(MatchSaveType.Wave, out var slots), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(slots.Select(slot => slot.Id), Is.EqualTo(new[] { runId }));
                Assert.That(saves.Read(MatchSaveType.Wave, runId, false, profile, out var checkpoint),
                    Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(checkpoint.waves.seed, Is.EqualTo(seed));
                Assert.That(checkpoint.waves.nextRow, Is.Zero);
                Assert.That(checkpoint.waves.issued, Is.GreaterThanOrEqualTo(1));
                yield return new WaitForSecondsRealtime(.12f);
                Assert.That(saves.Read(MatchSaveType.Wave, runId, false, profile, out var after), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(after.savedUtcTicks, Is.EqualTo(checkpoint.savedUtcTicks));
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                UnitCommand.Map01RosterTestHudPreferenceOverride = null;
                PlayerPrefs.DeleteKey(key);
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }

            static void AdvanceTo(Encounter encounter, double elapsed)
            {
                encounter.Evacuation.Advance(elapsed - encounter.StatisticsTime);
                encounter.AdvanceSurvivalWaves(elapsed - encounter.SurvivalWaves.Snapshot.elapsed);
            }

            static void Click(string name)
            {
                var button = GameObject.Find(name)?.GetComponent<Button>();
                Assert.That(button != null && button.interactable, Is.True, name);
                button.onClick.Invoke();
            }
        }

        [UnityTest]
        public IEnumerator Map01DeploysSchedulesAndReusesARealWaveMonster()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var encounter = command.ActiveEncounter;
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            Assert.That(encounter.ValidSurvivalPoints, Is.EqualTo(20));
            var run = encounter.SurvivalWaves;
            Assert.That(run, Is.Not.Null);
            Assert.That(run.Generated.Total, Is.Zero);
            Assert.That(GameObject.Find("Survival Wave Timer"), Is.Null);

            float previousScale = Time.timeScale;
            Time.timeScale = 0;
            try
            {
                double pausedAt = run.Snapshot.elapsed;
                yield return new WaitForSecondsRealtime(.12f);
                Assert.That(run.Snapshot.elapsed, Is.EqualTo(pausedAt));
            }
            finally { Time.timeScale = previousScale; }

            encounter.AdvanceSurvivalWaves(300.05 - run.Snapshot.elapsed);
            Assert.That(run.Planned, Is.EqualTo(new WaveGradeCounts(300, 0, 3, 1)));
            Assert.That(run.Generated.level1, Is.EqualTo(1));
            var first = encounter.Actors.Single(actor => actor.Enemy && actor.Alive && !actor.IsRoaming);
            Assert.That(first.Monster.CanSpawn, Is.True);
            first.Damage(int.MaxValue);
            Assert.That(run.Active.Total, Is.Zero);
            Assert.That(run.Defeated.level1, Is.EqualTo(1));

            encounter.AdvanceSurvivalWaves(.3);
            Assert.That(run.Active.level1, Is.EqualTo(1));
            Assert.That(encounter.Actors.Single(actor => actor.Enemy && actor.Alive && !actor.IsRoaming), Is.SameAs(first));
            Assert.That(run.Defeated.level1, Is.EqualTo(1));
            Assert.That(run.Generated.level1, Is.EqualTo(2));
            Time.timeScale = 0;
            try
            {
                yield return new WaitForSecondsRealtime(.3f);
                var counts = Enumerable.Range(1, 4).Select(grade => encounter.Actors.Count(actor =>
                    actor != null && actor.Alive && actor.Monster?.Grade == grade));
                Assert.That(GameObject.Find("Current monster counts").GetComponent<Text>().text,
                    Is.EqualTo(string.Join(" / ", counts)));
            }
            finally { Time.timeScale = previousScale; }

            foreach (var unit in selection.Units) unit.HasExtracted = true;
            yield return null;
            Assert.That(run.Stopped, Is.True);
        }
    }
}
