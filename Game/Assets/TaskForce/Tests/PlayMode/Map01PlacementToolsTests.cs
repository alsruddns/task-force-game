using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01PlacementToolsTests
    {
        [UnityTest]
        public IEnumerator ActualMapKeepsTheExistingFixedSuppliesAndMissionData()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 1), Is.True);
            yield return null;
            var encounter = command.ActiveEncounter;
            var map = Resources.FindObjectsOfTypeAll<Map01Layout>().First(asset => asset.name == "Map01Layout");
            Assert.That(Map01Probe.HasAuthoredPlacements(encounter, map), Is.True);
            Assert.That(encounter.Farming.GuaranteedRolls, Is.EqualTo(100));
            Assert.That(encounter.SideObjectives.Sites.Select(site => site.Id),
                Is.EquivalentTo(new[] { SurvivalObjectiveRules.Rescue, SurvivalObjectiveRules.Research }));
        }
    }
}
