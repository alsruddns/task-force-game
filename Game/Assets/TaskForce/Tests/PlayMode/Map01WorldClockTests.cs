using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01WorldClockTests
    {
        [UnityTest]
        public IEnumerator ConfiguredWindAndWorldDayKeepTheirOwnBoundariesAfterContinue()
        {
            float previousScale = Time.timeScale;
            var profile = new TraitProfile();
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var map = Object.Instantiate(command.MinimapLayout);
            var layout = typeof(UnitCommand).GetField("mapPreview",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            try
            {
                Assert.That(map.WindPeriod, Is.EqualTo(180));
                Assert.That(map.WorldDayPeriod, Is.EqualTo(900));
                Assert.That(map.weather.intervalSeconds, Is.EqualTo(600));
                map.windIntervalSeconds = 120;
                map.worldDaySeconds = 720;
                layout.SetValue(command, map);
                Assert.That(command.DeployIsolatedRoleRoster(new[] { ClassSkills.Rifleman }, 0, profile), Is.True);
                yield return null;

                Time.timeScale = 0;
                var encounter = command.ActiveEncounter;
                encounter.Evacuation.Advance(119.75 - encounter.StatisticsTime);
                encounter.Weather.Advance(119.75 - encounter.Weather.Snapshot.elapsed);
                Assert.That(encounter.WorldTime.TryRestore(WorldTimeState.At(179.75, dayLengthSeconds: 720)), Is.True);
                Assert.That(encounter.WindSecondsUntilChange, Is.EqualTo(.25));
                Assert.That(encounter.Weather.ToNextRoll, Is.EqualTo(480.25));
                Assert.That(encounter.WorldTime.IsNight, Is.True);
                Assert.That(encounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var training = new DevelopmentEnvironment(map, checkpoint.matchSeed, false);
                training.Advance(119.75);
                var trainingSaved = training.Capture();

                // Old saves read the original defaults, and edited assets apply to the next new session.
                map.windIntervalSeconds = 180;
                map.worldDaySeconds = 900;
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                layout.SetValue(command, map);
                var restored = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(checkpoint));
                Assert.That(command.ResumeIsolatedRoleRoster(restored, profile), Is.EqualTo(CheckpointStatus.Ok));
                encounter = command.ActiveEncounter;
                yield return null;
                yield return null;

                Assert.That(encounter.Wind.Value.Matches(checkpoint.wind), Is.True);
                Assert.That(encounter.WindSecondsUntilChange, Is.EqualTo(.25));
                Assert.That(encounter.WorldTime.DayLengthSeconds, Is.EqualTo(720));
                Assert.That(encounter.WorldTime.MinuteOfDay, Is.EqualTo(359));
                Assert.That(GameObject.Find("Wind Status").GetComponent<Text>().text,
                    Is.EqualTo(PrototypeHud.CompactWindStatus(checkpoint.wind, UiText.IsKorean)));
                Assert.That(GameObject.Find("World Clock").GetComponent<Text>().text, Does.Contain("05:59"));

                encounter.Evacuation.Advance(.25);
                encounter.Weather.Advance(.25);
                encounter.WorldTime.Advance(.25);
                yield return null;
                var expected = new WindCycle(checkpoint.matchSeed, 120).At(120);
                Assert.That(encounter.Wind.Value.Matches(expected), Is.True);
                Assert.That(encounter.WindSecondsUntilChange, Is.EqualTo(120));
                Assert.That(encounter.Weather.ToNextRoll, Is.EqualTo(480));
                Assert.That(encounter.WorldTime.IsNight, Is.False);
                Assert.That(GameObject.Find("World Clock").GetComponent<Text>().text, Does.Contain("06:00"));
                Assert.That(GameObject.Find("Wind Status").GetComponent<Text>().text,
                    Is.EqualTo(PrototypeHud.CompactWindStatus(expected, UiText.IsKorean)));

                var restoredTraining = DevelopmentEnvironment.Restore(map, trainingSaved);
                Assert.That(restoredTraining.WindRemaining, Is.EqualTo(.25));
                Assert.That(restoredTraining.World.DayLengthSeconds, Is.EqualTo(720));
                restoredTraining.Advance(.25);
                Assert.That(restoredTraining.Wind.Matches(expected), Is.True);
                trainingSaved.Wind = default;
                Assert.That(DevelopmentEnvironment.Restore(map, trainingSaved).WindRemaining, Is.EqualTo(60.25));
            }
            finally
            {
                Time.timeScale = previousScale;
                Object.Destroy(map);
            }
        }

        [UnityTest]
        public IEnumerator LiveClockPausesThenChangesCombatHudAndSharedSight()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            var encounter = command.ActiveEncounter;
            Map01WeatherTests.SetWeather(encounter);
            var clock = encounter.WorldTime;
            var soldier = selection.Units[0];
            selection.SelectSingle(soldier, false);
            for (int i = 1; i < selection.Units.Count; i++) selection.Units[i].gameObject.SetActive(false);
            var origin = new Vector3(-1050, 0, -1200);
            Assert.That(soldier.Navigation.Agent.Warp(origin), Is.True);
            var target = origin + Vector3.right * 175;
            var actor = soldier.GetComponent<Combatant>();
            Assert.That(clock.TryRestore(new WorldTimeState(179.95)), Is.True);
            Assert.That(actor.AttackProfile.Accuracy, Is.EqualTo(.90));
            Assert.That(encounter.CanSquadSee(target), Is.True);
            float priorScale = Time.timeScale;
            Time.timeScale = 0;
            try
            {
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(clock.Snapshot.cycleSeconds, Is.EqualTo(179.95));
                var worldLabel = GameObject.Find("World Clock").GetComponent<Text>();
                Assert.That(worldLabel.text, Is.EqualTo(UiText.Get("WorldClock",
                    UiText.Get("WorldDay"), 2, 59, 0, 1, UiText.Get("WorldNight"))));
            }
            finally { Time.timeScale = priorScale; }

            yield return new WaitForSeconds(.15f);
            Assert.That(clock.IsNight, Is.True);
            Assert.That(actor.AttackProfile.Accuracy, Is.EqualTo(.85).Within(.0001));
            Assert.That(encounter.CanSquadSee(target), Is.False);
            Assert.That(GameObject.Find("World Clock").GetComponent<Text>().text, Is.EqualTo(
                UiText.Get("WorldClock", UiText.Get("WorldNight"), 3, 0, 7, 0, UiText.Get("WorldDay"))));

            encounter.AddTestFlare(target);
            Assert.That(encounter.CanSquadSee(target), Is.True);
            soldier.HasExtracted = true;
            double finalTime = clock.Snapshot.cycleSeconds;
            yield return new WaitForSeconds(.12f);
            Assert.That(clock.Snapshot.cycleSeconds, Is.EqualTo(finalTime));
            Assert.That(encounter.VisionSettings.RangeAtFloor(2, true), Is.EqualTo(200));
            Assert.That(encounter.VisionSettings.RangeAtFloor(3, true), Is.EqualTo(250));
        }
    }
}
