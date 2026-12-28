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
