using NUnit.Framework;
using TaskForce.Rts;
using UnityEngine;

namespace TaskForce.Tests.EditMode
{
    public sealed class FlareVisionTests
    {
        private readonly VisionSettings.FlareSettings settings = new() { radius = 8, durationSeconds = 5 };

        [Test]
        public void RangeIsInclusiveAndExpiryIsExclusive()
        {
            var flares = new FlareVision();
            flares.Add(Vector3.zero, 10, settings);
            Assert.That(flares.Covers(Vector3.right * 8, 10), Is.True);
            Assert.That(flares.Covers(Vector3.right * 8.001f, 10), Is.False);
            Assert.That(flares.Covers(Vector3.right * 8, 14.999), Is.True);
            Assert.That(flares.Covers(Vector3.right * 8, 15), Is.False);
            flares.RemoveExpired(15);
            Assert.That(flares.Areas, Is.Empty);
        }

        [Test]
        public void OverlapKeepsVisionUntilTheLastSourceExpires()
        {
            var flares = new FlareVision();
            flares.Add(Vector3.zero, 0, settings);
            flares.Add(Vector3.right * 4, 2, settings);
            Assert.That(flares.Covers(Vector3.left * 6, 4), Is.True);
            flares.RemoveExpired(5);
            Assert.That(flares.Areas, Has.Count.EqualTo(1));
            Assert.That(flares.Covers(Vector3.left * 6, 5), Is.False);
            Assert.That(flares.Covers(Vector3.right * 6, 5), Is.True);
            Assert.That(flares.Covers(Vector3.right * 6, 7), Is.False);
        }

        [Test]
        public void InventoryLightsPreservePlanarUnionAndRelativeExpiryOnRestore()
        {
            var flares = new FlareVision();
            var marker = EquipmentContent.Find("flare");
            var tool = EquipmentContent.Find("flare-tool");
            Assert.That(marker.StackLimit, Is.EqualTo(3));
            Assert.That(marker.CheckpointStackLimit, Is.EqualTo(5));
            Assert.That(tool.StackLimit, Is.EqualTo(1));
            Assert.That(marker.Cooldown, Is.Zero);
            Assert.That(tool.Cooldown, Is.Zero);
            flares.Add(Vector3.zero, 0, new VisionSettings.FlareSettings
                { radius = marker.Magnitude, durationSeconds = marker.Duration }, planar: true);
            flares.Add(Vector3.right * 250, 0, new VisionSettings.FlareSettings
                { radius = tool.Magnitude, durationSeconds = tool.Duration }, planar: true);
            var restored = FlareVision.RestorePreview(flares.CaptureReveal(10), 1000);
            Assert.That(restored.Covers(new Vector3(-300, 25, 0), 1000), Is.True);
            Assert.That(restored.Covers(new Vector3(450, 40, 0), 1049.99), Is.True);
            Assert.That(restored.Covers(new Vector3(451, 40, 0), 1000), Is.False);
            Assert.That(restored.Covers(new Vector3(450, 40, 0), 1050), Is.False);
            Assert.That(restored.Covers(new Vector3(200, 40, 0), 1050), Is.True);
            Assert.That(restored.Covers(new Vector3(200, 40, 0), 1110), Is.False);
        }

        [TestCase(0, 1)]
        [TestCase(1, 0)]
        [TestCase(-1, 1)]
        [TestCase(1, -1)]
        public void InvalidSettingsCannotAddAFlare(float radius, float duration)
        {
            var flares = new FlareVision();
            var invalid = new VisionSettings.FlareSettings { radius = radius, durationSeconds = duration };
            Assert.Throws<System.ArgumentException>(() => flares.Add(Vector3.zero, 0, invalid));
            Assert.That(flares.Areas, Is.Empty);
        }
    }
}
