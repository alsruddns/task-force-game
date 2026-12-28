using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01WeatherRadioTests
    {
        [UnityTest]
        public IEnumerator RadioAndMinimapUseSeparateLeadTimesAndRetainTheForecastOnRestore()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            var encounter = Object.FindFirstObjectByType<UnitCommand>().ActiveEncounter;
            var weather = encounter.Weather;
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
            var saved = JsonUtility.FromJson<WeatherState>(JsonUtility.ToJson(weather.Snapshot));
            saved.elapsed = 590;
            Assert.That(encounter.RestoreWeather(saved), Is.True);
            yield return null;
            Assert.That(GameObject.Find("Weather Radio Message"), Is.Not.Null);
            Assert.That(GameObject.Find("Regional Weather Alert"), Is.Not.Null);
            Assert.That(weather.Warning.RegionId, Is.EqualTo(forecast.RegionId));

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
    }
}
