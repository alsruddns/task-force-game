using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01WeatherRadioTests
    {
        [UnityTest]
        public IEnumerator SoloRestoresRankedRegionalWarningThroughTheSaveMenu() => RankedWarningRoundTrip(1);

        [UnityTest]
        public IEnumerator EightMembersRestoreRankedRegionalWarningThroughTheSaveMenu() => RankedWarningRoundTrip(8);

        private static IEnumerator RankedWarningRoundTrip(int squadSize)
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-RegionalRadio-" + Guid.NewGuid().ToString("N"));
            string language = UiText.PreferredLanguage;
            float scale = Time.timeScale;
            try
            {
                UiText.SetLanguage(UiText.EnglishCode, persist: false);
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var profile = new TraitProfile();
                command.UseIsolatedSaves(folder);
                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, squadSize), Is.True);
                var encounter = command.ActiveEncounter;
                var roaming = encounter.Roaming;
                for (int batch = 0; batch < 300 && roaming.Created + roaming.Skipped < roaming.Planned; batch++)
                    roaming.Advance(.00001, _ => RoamingBlock.Terrain);
                Assert.That(roaming.Created, Is.Zero);
                Assert.That(roaming.Skipped, Is.EqualTo(roaming.Planned));
                yield return null;
                yield return null;
                Assert.That(command.SquadMembers.Count, Is.EqualTo(squadSize));
                Assert.That(encounter.Weather.Radio.Kind, Is.EqualTo(WeatherCycle.RadioMessageKind.Current));
                Assert.That(GameObject.Find("Weather Radio Message"), Is.Null);
                Assert.That(HudText("Weather Status"), Is.Not.Empty);

                Click("Pause Match");
                Map01WeatherTests.SetWeather(encounter, WeatherKind.Earthquake, 539.9, 4);
                yield return null;
                Assert.That(GameObject.Find("Weather Radio Message"), Is.Null);
                Map01WeatherTests.SetWeather(encounter, WeatherKind.Earthquake, 540, 4);
                var preview = encounter.Weather.Snapshot;
                preview.nextPlan.regionId = "port";
                Assert.That(encounter.RestoreWeather(preview), Is.True);
                yield return null;
                var forecast = encounter.Weather.Radio;
                Assert.That(forecast.Weather.Remaining, Is.EqualTo(60));
                Assert.That(HudText("Weather Radio Message"), Does.Contain("Earthquake Lv 4").And.Contain("Port").And.Contain("60s"));
                Assert.That(GameObject.Find("Regional Weather Alert"), Is.Null);

                // Seek the match and forecast clocks without advancing any gameplay effects.
                encounter.Evacuation.Advance(590 - encounter.Evacuation.Elapsed);
                Map01WeatherTests.SetWeather(encounter, WeatherKind.Earthquake, 590, 4);
                yield return null;
                Assert.That(HudText("Regional Weather Alert"), Does.Contain("Earthquake Lv 4").And.Contain("Port").And.Contain("10s"));
                UiText.SetLanguage(UiText.KoreanCode, persist: false);
                if (UiText.IsKorean)
                {
                    Assert.That(HudText("Regional Weather Alert"), Does.Contain("지진 LV4").And.Contain("항구").And.Contain("10초 후"));
                    TestContext.WriteLine("Korean HUD warning verified.");
                }
                UiText.SetLanguage(UiText.EnglishCode, persist: false);
                Click("Open Display Options");
                Click("Display Radio");
                Click("Display MapWeather");
                yield return null;
                Assert.That(GameObject.Find("Weather Radio Message"), Is.Null);
                Assert.That(GameObject.Find("Regional Weather Extent"), Is.Null);
                Assert.That(HudText("Regional Weather Alert"), Does.Contain("Earthquake Lv 4"));
                Click("Back from Display Options");

                var run = encounter.RunId;
                var saves = command.PlayerSaves;
                Click("Save and End Match Session");
                GameObject.Find("Match Slot Name").GetComponent<InputField>().text = "Regional forecast";
                Click("Confirm Match Save");
                Assert.That(saves.List(MatchSaveType.Manual, out var slots), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(slots.Count, Is.EqualTo(1));
                yield return null;
                yield return null;

                command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                yield return null;
                Click("Match Save Browser");
                Click("Continue Slot 0");
                yield return null;
                yield return null;

                var restored = command.ActiveEncounter;
                Assert.That(restored.RunId, Is.EqualTo(run));
                Assert.That(command.SquadMembers.Count, Is.EqualTo(squadSize));
                Assert.That(restored.Weather.Radio.Interval, Is.EqualTo(forecast.Interval));
                var warning = restored.Weather.Warning;
                Assert.That((warning.Kind, warning.Level, warning.RegionId, warning.PathSeed),
                    Is.EqualTo((forecast.Weather.Kind, forecast.Weather.Level, forecast.Weather.RegionId, forecast.Weather.PathSeed)));
                Assert.That(warning.Remaining, Is.GreaterThan(0).And.LessThanOrEqualTo(10));
                Assert.That(HudText("Weather Radio Message"), Does.Contain("Earthquake Lv 4").And.Contain("Port"));
                Assert.That(HudText("Regional Weather Alert"), Does.Contain("Earthquake Lv 4").And.Contain("Port"));
                Assert.That(Object.FindObjectsByType<Text>(FindObjectsSortMode.None)
                    .Count(label => label.name == "Regional Weather Alert"), Is.EqualTo(1));
            }
            finally
            {
                Time.timeScale = scale;
                UiText.SetLanguage(language, persist: false);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        private static void Click(string name)
        {
            var button = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(button, Is.Not.Null, name);
            Assert.That(button.interactable, Is.True, name);
            button.onClick.Invoke();
        }

        private static string HudText(string name)
        {
            var label = GameObject.Find(name)?.GetComponent<Text>();
            Assert.That(label, Is.Not.Null, name);
            return label.text;
        }

        [UnityTest]
        public IEnumerator ContinuingWhilePausedShowsRegionalWarningBeforeTheFirstTick()
        {
            var profile = new TraitProfile();
            float scale = Time.timeScale;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                command.Display = GameDisplayOptions.Open("taskforce.test.paused-regional-warning", persist: false, migrateRoster: false);
                Assert.That(command.DeployIsolatedRoleRoster(new[] { ClassSkills.Rifleman }, 0, profile), Is.True);
                yield return null;

                var encounter = command.ActiveEncounter;
                Time.timeScale = 0;
                encounter.Evacuation.Advance(590 - encounter.StatisticsTime);
                Map01WeatherTests.SetWeather(encounter, WeatherKind.Earthquake, 590, 4);
                var forecast = encounter.Weather.Radio;
                Assert.That(forecast.Weather.Remaining, Is.EqualTo(10));
                Assert.That(encounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var payload = JsonUtility.ToJson(checkpoint);

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                command.Display = GameDisplayOptions.Open("taskforce.test.paused-regional-warning", persist: false, migrateRoster: false);
                var saved = MapMatchCheckpoint.DecodePayload(payload);
                Assert.That(command.ResumeIsolatedRoleRoster(saved, profile), Is.EqualTo(CheckpointStatus.Ok));
                encounter = command.ActiveEncounter;
                yield return null;
                yield return null;

                Assert.That(Time.timeScale, Is.Zero);
                Assert.That(encounter.StatisticsTime, Is.EqualTo(590));
                Assert.That(encounter.Weather.Snapshot.elapsed, Is.EqualTo(590));
                Assert.That(encounter.WorldTime.Snapshot, Is.EqualTo(checkpoint.world));
                Assert.That(encounter.Wind.Value.Matches(checkpoint.wind), Is.True);
                Assert.That(encounter.Wind.Value.interval, Is.EqualTo(3));
                Assert.That(encounter.Weather.Radio.Interval, Is.EqualTo(forecast.Interval));
                Assert.That(HudText("Weather Radio Message"), Is.EqualTo(PrototypeHud.FormatWeatherRadio(forecast, UiText.IsKorean)));
                Assert.That(HudText("Regional Weather Alert"), Does.Contain(UiText.Get("WeatherEarthquake")));
                Assert.That(Object.FindObjectsByType<Text>(FindObjectsSortMode.None)
                    .Count(label => label.name == "Regional Weather Alert"), Is.EqualTo(1));

                // Observe the boundary without running regional gameplay effects.
                encounter.Evacuation.Advance(10);
                encounter.Weather.Advance(10);
                yield return null;
                Assert.That(encounter.Weather.Active.PathSeed, Is.EqualTo(forecast.Weather.PathSeed));
                Assert.That(encounter.Wind.Value.Matches(checkpoint.wind), Is.True);
                Assert.That(GameObject.Find("Weather Radio Message"), Is.Null);
                Assert.That(GameObject.Find("Regional Weather Alert"), Is.Null);
                Assert.That(GameObject.Find("Regional Weather Extent"), Is.Not.Null);
            }
            finally
            {
                Time.timeScale = scale;
            }
        }

        [UnityTest]
        public IEnumerator RadioAndMinimapUseSeparateLeadTimesAndRetainTheForecastOnRestore()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            var encounter = Object.FindFirstObjectByType<UnitCommand>().ActiveEncounter;
            var weather = encounter.Weather;
            Assert.That(GameObject.Find("Map01 Minimap"), Is.Null, "The layered preview has no settlement minimap.");
            Assert.That(weather.Radio.Kind, Is.EqualTo(WeatherCycle.RadioMessageKind.Current));
            Assert.That(weather.Radio.Weather.Kind, Is.EqualTo(weather.Active.Kind));
            Assert.That(GameObject.Find("Weather Radio Message"), Is.Not.Null);

            Map01WeatherTests.SetWeather(encounter, WeatherKind.Earthquake, 539.9, 2);
            float previousScale = Time.timeScale;
            Time.timeScale = 0;
            try
            {
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(weather.Snapshot.elapsed, Is.EqualTo(539.9));
                Assert.That(GameObject.Find("Weather Radio Message"), Is.Null);
            }
            finally { Time.timeScale = previousScale; }

            yield return new WaitForSeconds(.2f);
            Assert.That(weather.Radio.Kind, Is.EqualTo(WeatherCycle.RadioMessageKind.Forecast));
            var forecast = weather.Radio.Weather;
            Assert.That(GameObject.Find("Weather Radio Message").GetComponent<Text>().text, Does.Contain(UiText.Get("WeatherEarthquake")));
            Assert.That(GameObject.Find("Regional Weather Alert"), Is.Null);
            // Observe restored HUD boundaries without ticking the active regional event.
            Time.timeScale = 0;
            try
            {
                var saved = JsonUtility.FromJson<WeatherState>(JsonUtility.ToJson(weather.Snapshot));
                saved.elapsed = 590;
                Assert.That(encounter.RestoreWeather(saved), Is.True);
                yield return null;
                Assert.That(GameObject.Find("Weather Radio Message"), Is.Not.Null);
                Assert.That(weather.Warning.RegionId, Is.EqualTo(forecast.RegionId));
                Assert.That(System.Math.Ceiling(weather.Warning.Remaining), Is.EqualTo(10));
                Assert.That(GameObject.Find("Regional Weather Alert"), Is.Not.Null);
                Assert.That(HudText("Regional Weather Alert"), Does.Contain(UiText.Get("WeatherEarthquake")));

                saved.elapsed = 600;
                Assert.That(encounter.RestoreWeather(saved), Is.True);
                yield return null;
                Assert.That(weather.Active.Kind, Is.EqualTo(forecast.Kind));
                Assert.That(weather.Active.Level, Is.EqualTo(forecast.Level));
                Assert.That(weather.Active.RegionId, Is.EqualTo(forecast.RegionId));
                Assert.That(weather.Active.PathSeed, Is.EqualTo(forecast.PathSeed));
                Assert.That(GameObject.Find("Weather Radio Message"), Is.Null);
                Assert.That(GameObject.Find("Regional Weather Alert"), Is.Null);
            }
            finally { Time.timeScale = previousScale; }
        }
    }
}
