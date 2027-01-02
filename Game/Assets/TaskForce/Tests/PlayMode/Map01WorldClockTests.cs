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
        public IEnumerator Map01ClockShowsExactDawnWithRestoredNonDefaultDayLength()
        {
            float previousScale = Time.timeScale;
            var profile = new TraitProfile();
            Map01Layout map = null;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var layout = typeof(UnitCommand).GetField("mapPreview",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                map = Object.Instantiate(command.MinimapLayout);
                map.worldDaySeconds = 880;
                layout.SetValue(command, map);
                Assert.That(command.DeployIsolatedRoleRoster(new[] { ClassSkills.Rifleman }, 0, profile), Is.True);
                yield return null;

                Time.timeScale = 0;
                var encounter = command.ActiveEncounter;
                var time = encounter.WorldTime.Snapshot;
                time.cycleSeconds = 219.75;
                Assert.That(encounter.WorldTime.TryRestore(time), Is.True);
                Assert.That(encounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));

                map.worldDaySeconds = 900;
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                layout.SetValue(command, map);
                var restored = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(checkpoint));
                Assert.That(command.ResumeIsolatedRoleRoster(restored, profile), Is.EqualTo(CheckpointStatus.Ok));
                Time.timeScale = 0;
                yield return null;
                yield return null;

                var clock = command.ActiveEncounter.WorldTime;
                var label = GameObject.Find("World Clock").GetComponent<Text>();
                Assert.That(clock.DayLengthSeconds, Is.EqualTo(880));
                Assert.That(label.text, Does.Contain("05:59").And.Contain(UiText.Get("WorldNight")));

                Assert.That(clock.Snapshot.cycleSeconds, Is.EqualTo(219.75));
                var almostDawn = clock.Snapshot;
                almostDawn.cycleSeconds = NextDoubleDown(220);
                Assert.That(clock.TryRestore(almostDawn), Is.True);
                yield return null;
                Assert.That(label.text, Does.Contain("05:59").And.Contain(UiText.Get("WorldNight")));

                clock.Advance(220 - clock.Snapshot.cycleSeconds);
                yield return null;
                Assert.That(label.text, Does.Contain("06:00").And.Contain(UiText.Get("WorldDay")));
            }
            finally
            {
                Time.timeScale = previousScale;
                if (map != null) Object.Destroy(map);
            }

            static double NextDoubleDown(double number) =>
                System.BitConverter.Int64BitsToDouble(System.BitConverter.DoubleToInt64Bits(number) - 1);
        }

        [UnityTest]
        public IEnumerator Map01ExplorationVisionUsesSavedRangesWhenLayoutChanges()
        {
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "TaskForce-SavedVision-" + System.Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            float originalScale = Time.timeScale;
            Map01Layout map = null;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var layout = typeof(UnitCommand).GetField("mapPreview",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                map = Object.Instantiate(command.MinimapLayout);
                map.explorationVision = new ExplorationVisionTuning
                {
                    dayRange = 210, midnightRange = 145, permanentNightRange = 65, extraRangePerFloor = 45
                };
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                layout.SetValue(command, map);
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Saved exploration tuning";
                Click("Map01 Test Add rifleman");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                var clock = encounter.WorldTime;
                SetClock(clock, 12);
                Assert.That(encounter.VisionSettings.ExplorationRangeAtFloor(1, clock), Is.EqualTo(210));
                SetClock(clock, 3);
                Assert.That(encounter.VisionSettings.ExplorationRangeAtFloor(2, clock), Is.EqualTo(222.5f));
                SetClock(clock, 12, permanentNight: true);
                Assert.That(encounter.VisionSettings.ExplorationRangeAtFloor(1, clock), Is.EqualTo(65));
                SetClock(clock, 0);
                Assert.That(encounter.VisionSettings.ExplorationRangeAtFloor(1, clock), Is.EqualTo(145));

                Click("Pause Match");
                Click("Save and End Match Session");
                Click("Confirm Match Save");
                yield return null;
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                map.explorationVision = ExplorationVisionTuning.Default;
                layout.SetValue(command, map);
                Click("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    Click("Open Manual Saves");
                Click("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                clock = encounter.WorldTime;
                Assert.That(clock.Snapshot.explorationVision.midnightRange, Is.EqualTo(145));
                Assert.That(clock.IsNight, Is.True);
                Assert.That(GameObject.Find("World Clock").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("WorldNight")));
                Assert.That(encounter.VisionSettings.ExplorationRangeAtFloor(1, clock), Is.EqualTo(145).Within(.5));
                var members = new System.Collections.Generic.List<SquadVision.ObserverSight>();
                var visionField = typeof(Encounter).GetField("squadVision",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var squadVision = (SquadVision)visionField.GetValue(encounter);
                squadVision.CopyObservers(members, encounter.Weather.Sight, explorationClock: clock);
                Assert.That(members.Count, Is.EqualTo(1));
                var resumedActor = command.SquadMembers[0].GetComponent<Combatant>();
                float expected = resumedActor.SightRange(145 + (members[0].Floor - 1) * 45 + encounter.Weather.Sight,
                    nightExploration: true);
                Assert.That(members[0].Radius, Is.EqualTo(expected).Within(.5));

                var oldState = clock.Snapshot;
                oldState.explorationVision = default;
                Assert.That(clock.TryRestore(oldState), Is.True);
                Assert.That(encounter.VisionSettings.ExplorationRangeAtFloor(1, clock), Is.EqualTo(100).Within(.5));
            }
            finally
            {
                Time.timeScale = originalScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (map != null) Object.Destroy(map);
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }

            static void SetClock(WorldClock clock, double hour, bool permanentNight = false)
            {
                var state = clock.Snapshot;
                state.cycleSeconds = clock.SecondsAtHour(hour);
                state.permanentNight = permanentNight;
                Assert.That(clock.TryRestore(state), Is.True);
            }

            static void Click(string name)
            {
                var button = GameObject.Find(name)?.GetComponent<Button>();
                Assert.That(button != null && button.interactable, Is.True, name);
                button.onClick.Invoke();
            }
        }

        [UnityTest]
        public IEnumerator EditedDaylightHoursDriveSceneLightingAndSurviveMap01Continue()
        {
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "TaskForce-Daylight-" + System.Guid.NewGuid().ToString("N"));
            UnitCommand.SelectMap01RosterTest(false);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            float originalScale = Time.timeScale;
            Map01Layout map = null;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var layout = typeof(UnitCommand).GetField("mapPreview",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                map = Object.Instantiate(command.MinimapLayout);
                map.daylightSchedule = new DaylightSchedule
                {
                    sunriseStartHour = 4, sunriseEndHour = 8, sunsetStartHour = 16, sunsetEndHour = 22
                };
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                layout.SetValue(command, map);
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Map01 daylight tuning";
                Click("Map01 Test Add rifleman");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ActiveEncounter, Is.Not.Null);
                var clock = command.ActiveEncounter.WorldTime;
                Assert.That(command.HasEnvironmentSun, Is.True);
                Time.timeScale = 0;
                SetHour(clock, 12);
                command.ApplySceneLighting();
                float fullSun = command.DiagnosticSunIntensity;
                SetHour(clock, 5);
                command.ApplySceneLighting();
                Assert.That(clock.Daylight, Is.EqualTo(.15625f).Within(.0001));
                Assert.That(clock.IsNight, Is.True);
                Assert.That(command.DiagnosticSunIntensity / fullSun, Is.EqualTo(Mathf.Lerp(.15f, 1f, .15625f)).Within(.001));

                Time.timeScale = originalScale;
                Click("Pause Match");
                Click("Save and End Match Session");
                Click("Confirm Match Save");
                yield return null;
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                map.daylightSchedule = DaylightSchedule.Default;
                layout.SetValue(command, map);
                Click("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    Click("Open Manual Saves");
                Click("Continue Slot 0");
                yield return null;
                yield return null;

                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ActiveEncounter, Is.Not.Null);
                clock = command.ActiveEncounter.WorldTime;
                Assert.That(clock.Snapshot.daylightSchedule.sunriseStartHour, Is.EqualTo(4f));
                Assert.That(clock.Snapshot.daylightSchedule.sunsetEndHour, Is.EqualTo(22f));
                Assert.That(clock.Daylight, Is.EqualTo(.15625f).Within(.01));
                SetHour(clock, 19);
                command.ApplySceneLighting();
                Assert.That(clock.Daylight, Is.EqualTo(.5f).Within(.0001));
                Assert.That(clock.IsNight, Is.True);

                var fresh = new DevelopmentEnvironment(map, 1234, permanentNight: false).World;
                SetHour(fresh, 5);
                Assert.That(fresh.Daylight, Is.Zero);
                var olderSave = clock.Snapshot;
                olderSave.daylightSchedule = default;
                Assert.That(clock.TryRestore(olderSave), Is.True);
                Assert.That(clock.Daylight, Is.Zero);
            }
            finally
            {
                Time.timeScale = originalScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (map != null) Object.Destroy(map);
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }

            static void SetHour(WorldClock clock, double hour)
            {
                var state = clock.Snapshot;
                state.cycleSeconds = clock.SecondsAtHour(hour);
                Assert.That(clock.TryRestore(state), Is.True);
            }

            static void Click(string name)
            {
                var button = GameObject.Find(name)?.GetComponent<Button>();
                Assert.That(button != null && button.interactable, Is.True, name);
                button.onClick.Invoke();
            }
        }

        [UnityTest]
        public IEnumerator ConfiguredWeatherEffectsDriveMap01AndSurviveContinue()
        {
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
                "TaskForce-WeatherEffects-" + System.Guid.NewGuid().ToString("N"));
            float originalScale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            Map01Layout map = null;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var layoutField = typeof(UnitCommand).GetField("mapPreview",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                map = Object.Instantiate(command.MinimapLayout);
                map.weather = new WeatherSettings { normal = new[] { 0, 0, 100, 0, 0, 0, 0 } };
                map.weather.effects[(int)WeatherKind.Snow - 1] = new WeatherEffectTuning
                {
                    durationSeconds = 75, sight = -25, move = -.25f,
                    healthLossPerSecond = 2, energyLossPerSecond = 3
                };
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                layoutField.SetValue(command, map);
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Map01 weather tuning";
                Click("Map01 Test Add rifleman");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                command = Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.Weather.ActiveKind, Is.EqualTo(WeatherKind.Snow));
                double timeLeft = encounter.Weather.Active.Remaining;
                Assert.That(timeLeft, Is.GreaterThan(70).And.LessThanOrEqualTo(75));
                var wind = encounter.Wind;
                Click("Pause Match");
                Click("Save and End Match Session");
                Click("Confirm Match Save");
                yield return null;
                yield return null;

                command = Object.FindFirstObjectByType<UnitCommand>();
                map.weather.effects = WeatherEffectTuning.Defaults();
                layoutField.SetValue(command, map);
                Click("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    Click("Open Manual Saves");
                Click("Continue Slot 0");
                yield return null;
                yield return null;

                command = Object.FindFirstObjectByType<UnitCommand>();
                encounter = command.ActiveEncounter;
                Assert.That(encounter.Weather.ActiveKind, Is.EqualTo(WeatherKind.Snow));
                Assert.That(encounter.Weather.Active.Remaining, Is.EqualTo(timeLeft).Within(.5));
                Assert.That(encounter.Wind, Is.EqualTo(wind));
                Assert.That(encounter.Weather.Sight, Is.EqualTo(-25));
                Assert.That(encounter.Weather.Movement, Is.EqualTo(-.25f));
                string status = PrototypeHud.FormatActiveWeatherStatus(encounter.Weather.Active, korean: false);
                Assert.That(status, Does.Contain(UiText.Format("WeatherHealthDrain", false, 2f))
                    .And.Contain(UiText.Format("WeatherEnergyDrain", false, 3f)));

                var actor = command.SquadMembers[0].GetComponent<Combatant>();
                var health = actor.Health;
                var energy = actor.Energy;
                var walkingSpeed = actor.WalkSpeed;
                var beforeExposure = encounter.Weather.Snapshot;
                var advance = typeof(Encounter).GetMethod("AdvanceWeather",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                advance.Invoke(encounter, new object[] { 1d });
                Assert.That(actor.Health, Is.EqualTo(health - 2).Within(.01));
                Assert.That(actor.Energy, Is.EqualTo(energy - 3).Within(.01));
                Assert.That(encounter.Weather.Active.Remaining, Is.EqualTo(74 - beforeExposure.elapsed).Within(.01));

                beforeExposure.plannedEffects = null;
                Assert.That(encounter.RestoreWeather(beforeExposure), Is.True);
                Assert.That(encounter.Weather.Active.Effect.healthLossPerSecond, Is.EqualTo(.5f));
                Assert.That(encounter.Weather.Active.Effect.energyLossPerSecond, Is.Zero);
                Assert.That(actor.WalkSpeed - walkingSpeed,
                    Is.EqualTo(.15f * Map01Layout.MetersPerSecondPerStat).Within(.01));
            }
            finally
            {
                Time.timeScale = originalScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (map != null) Object.Destroy(map);
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }

            static void Click(string name)
            {
                var button = GameObject.Find(name)?.GetComponent<Button>();
                Assert.That(button != null && button.interactable, Is.True, name);
                button.onClick.Invoke();
            }
        }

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
