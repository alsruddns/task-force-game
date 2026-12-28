using System;
using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class CameraSceneOptionsTests
    {
        [Test]
        public void EachAxisUsesIndependentStepAndClampsBothEnds()
        {
            var options = CameraSceneOptions.Defaults;
            for (int i = 0; i < 20; i++)
            {
                options = options.Adjust(CameraAxis.Pan, 1);
                options = options.Adjust(CameraAxis.Tilt, -1);
            }
            options = options.Adjust(CameraAxis.Zoom, 1);
            Assert.That(options.PanMultiplier, Is.EqualTo(1.5f));
            Assert.That(options.TiltMultiplier, Is.EqualTo(.5f));
            Assert.That(options.ZoomMultiplier, Is.EqualTo(1.1f));
            Assert.That(options.LightMultiplier, Is.EqualTo(1f));
        }

        [Test]
        public void UpgradesVersionSixAndPersistsCameraSceneIndependentlyOfGraphics()
        {
            string key = "taskforce.camera-tests." + Guid.NewGuid().ToString("N");
            try
            {
                PlayerPrefs.SetString(key, "{\"version\":6,\"scale\":110,\"visible\":4,\"graphics\":{\"preset\":2}}");
                var display = GameDisplayOptions.Open(key, true, false);
                Assert.That(display.CameraScene, Is.EqualTo(CameraSceneOptions.Defaults));
                var chosen = display.CameraScene.Adjust(CameraAxis.Zoom, -1);
                chosen.daylight = SceneLightLevel.Bright;
                display.SetCameraScene(chosen);
                var reopened = GameDisplayOptions.Open(key, true, false);
                Assert.That(reopened.CameraScene.zoomPercent, Is.EqualTo(90));
                Assert.That(reopened.CameraScene.LightMultiplier, Is.EqualTo(1.25f));
                Assert.That(reopened.Graphics.preset, Is.EqualTo(GraphicsPreset.High));
                reopened.SetCameraScene(CameraSceneOptions.Defaults);
                Assert.That(GameDisplayOptions.Open(key, true, false).Scale, Is.EqualTo(110));
                Assert.That(GameDisplayOptions.Open(key, true, false).CameraScene, Is.EqualTo(CameraSceneOptions.Defaults));
            }
            finally { PlayerPrefs.DeleteKey(key); PlayerPrefs.Save(); }
        }

        [Test]
        public void InvalidStoredFieldsRecoverIndividually()
        {
            var options = new CameraSceneOptions { panPercent = 75, tiltPercent = 30, zoomPercent = 130,
                daylight = (SceneLightLevel)9 }.Normalized();
            Assert.That(options.panPercent, Is.EqualTo(100));
            Assert.That(options.tiltPercent, Is.EqualTo(100));
            Assert.That(options.zoomPercent, Is.EqualTo(130));
            Assert.That(options.daylight, Is.EqualTo(SceneLightLevel.Normal));
        }
    }
}
