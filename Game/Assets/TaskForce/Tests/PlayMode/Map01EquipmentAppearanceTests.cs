using System.Collections;
using NUnit.Framework;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01EquipmentAppearanceTests
    {
        [UnityTest]
        public IEnumerator SoloAppearanceUsesEquipmentAndSaveUi() => Verify(1);

        [UnityTest]
        public IEnumerator RosterAppearanceIsIndependentAcrossEightMembers() => Verify(8);

        private static IEnumerator Verify(int members)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            bool passed = false;
            yield return Map01Probe.ExerciseAppearance(members, result => passed = result);
            Assert.That(passed, Is.True);
        }
    }
}
