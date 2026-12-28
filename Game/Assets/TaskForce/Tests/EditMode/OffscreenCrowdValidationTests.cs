using System.Collections.Generic;
using NUnit.Framework;
using TaskForce.Rts.Editor;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class OffscreenCrowdValidationTests
    {
        [TestCase("1920x1080", 1920, 1080)]
        [TestCase("2560x1440", 2560, 1440)]
        public void SupportsFixedDiagnosticResolutions(string text, int width, int height)
        {
            Assert.That(OffscreenCrowdValidation.TryResolution(text, out var size), Is.True);
            Assert.That(size, Is.EqualTo(new Vector2Int(width, height)));
        }

        [TestCase(null)]
        [TestCase("3840x2160")]
        [TestCase("1920x1440")]
        public void RejectsOtherResolutions(string text) =>
            Assert.That(OffscreenCrowdValidation.TryResolution(text, out _), Is.False);

        [Test]
        public void EveryStageAddsUniqueNonOverlappingCapsuleCentersWithinTheCamera()
        {
            Assert.That(Map01Probe.LoadStages, Is.EqualTo(new[] { 300, 500, 1000, 2500 }));
            var positions = new HashSet<Vector3>();
            for (int index = 0; index < Map01Probe.LoadStages[^1]; index++)
            {
                Vector3 point = OffscreenCrowdValidation.PositionFor(index);
                Assert.That(positions.Add(point), Is.True);
                Assert.That(Mathf.Abs(point.z) + .5f, Is.LessThan(51));
                Assert.That(Mathf.Abs(point.x) + .5f, Is.LessThan(51 * 16f / 9));
            }
        }
    }
}
