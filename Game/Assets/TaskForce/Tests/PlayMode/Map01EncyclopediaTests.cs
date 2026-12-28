using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01EncyclopediaTests
    {
        [UnityTest]
        public IEnumerator FormationGuideHidesUnknownsAndPauseGuideShowsRealDiscoveries()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var profile = new TraitProfile();
            Click("Formation Encyclopedia");
            Assert.That(Map01Probe.TitleAt(0), Is.EqualTo("?"));
            Assert.That(Map01Probe.DisplayMenuFits(new Vector2(960, 720)), Is.True);
            Click("Encyclopedia Next");
            Assert.That(Map01Probe.TitleAt(8), Is.EqualTo("?"));
            Click("Encyclopedia Tab 1");
            Assert.That(Map01Probe.TitleAt(0), Is.EqualTo("?"));
            Click("Encyclopedia Tab 4");
            Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaSkinPending")), Is.True);
            Assert.That(command.GetComponent<RtsInputController>().HandleEscape(), Is.True);

            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 8), Is.True);
            yield return null;
            yield return null;
            Assert.That(Map01Probe.AcquireEncyclopediaTreatment(command), Is.True);
            Assert.That(profile.Encyclopedia.KnowsItem(command.TreatmentId), Is.True);
            var encounter = command.ActiveEncounter;
            string id = "infected-boar";
            var origin = command.SquadMembers[0].transform.position;
            Assert.That(profile.Encyclopedia.KnowsMonster(id), Is.False);
            Assert.That(encounter.SpawnMonster(origin + Vector3.back * 40, id), Is.Not.Null);
            for (double limit = Time.timeAsDouble + 2; !profile.Encyclopedia.KnowsMonster(id) && Time.timeAsDouble < limit;)
                yield return null;
            Assert.That(profile.Encyclopedia.KnowsMonster(id), Is.True);
            Assert.That(profile.Experience, Is.Zero);

            Click("Pause Match");
            Click("Open Encyclopedia");
            Assert.That(command.AcceptsWorldInput, Is.False);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(Map01Probe.TitleAt(0), Is.EqualTo(UiText.Get("ItemTreatment")));
            Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaCarried")), Is.True);
            Click("Encyclopedia Tab 1");
            int row = Array.FindIndex(MonsterCatalog.Live.Definitions.OrderBy(value => value.Grade).ThenBy(value => value.Id).ToArray(),
                value => value.Id == id);
            Assert.That(Map01Probe.TitleAt(row), Is.EqualTo(UiText.Get("Monster." + id)));
            Assert.That(command.GetComponent<RtsInputController>().HandleEscape(), Is.True);
            Click("Resume Match");
            Assert.That(command.AcceptsWorldInput, Is.True);
        }

        private static void Click(string id)
        {
            var button = GameObject.Find(id)?.GetComponent<Button>();
            Assert.That(button, Is.Not.Null, id);
            Assert.That(button.interactable, Is.True, id);
            button.onClick.Invoke();
        }
    }
}
