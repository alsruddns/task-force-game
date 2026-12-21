using NUnit.Framework;
using TaskForce.Rts;
using UnityEditor;
using UnityEngine;

namespace TaskForce.Tests.EditMode
{
    public sealed class SquadVisionTests
    {
        [TestCase(1, 20)]
        [TestCase(2, 25)]
        [TestCase(3, 30)]
        public void ConfiguredFloorRangeIncludesItsBoundary(int floor, float expected)
        {
            var settings = AssetDatabase.LoadAssetAtPath<RtsPrototypeSettings>(
                "Assets/TaskForce/Data/Phase1Settings.asset").vision;
            Assert.That(settings.RangeAtFloor(floor), Is.EqualTo(expected));
            Assert.That(settings.Covers(Vector3.zero, floor, Vector3.right * expected), Is.True);
            Assert.That(settings.Covers(Vector3.zero, floor, Vector3.right * (expected + .01f)), Is.False);
        }

        [Test]
        public void InvalidFloorAndScanIntervalAreRejected()
        {
            var settings = new VisionSettings { scanInterval = 0 };
            Assert.Throws<System.ArgumentException>(settings.Validate);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => settings.RangeAtFloor(0));
        }
    }
}
