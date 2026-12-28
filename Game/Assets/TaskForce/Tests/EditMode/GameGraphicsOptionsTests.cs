using System;
using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class GameGraphicsOptionsTests
    {
        [TestCase((int)GraphicsPreset.Low, .75f, (int)GameShadows.Low, 25)]
        [TestCase((int)GraphicsPreset.Normal, 1f, (int)GameShadows.Normal, 50)]
        [TestCase((int)GraphicsPreset.High, 1.1f, (int)GameShadows.High, 250)]
        [TestCase((int)GraphicsPreset.Ultra, 1.25f, (int)GameShadows.Ultra, 450)]
        public void PresetsPreserveFrameSettings(int preset, float scale, int shadows, float distance)
        {
            var graphics = new GameGraphicsOptions { frameLimit = GameFrameLimit.Fps120, vSync = true };
            graphics.SelectPreset((GraphicsPreset)preset);
            Assert.That(graphics.RenderScale, Is.EqualTo(scale));
            Assert.That(graphics.shadows, Is.EqualTo((GameShadows)shadows));
            Assert.That(graphics.ShadowDistance, Is.EqualTo(distance));
            Assert.That(graphics.VSyncCount, Is.EqualTo(1));
            Assert.That(graphics.TargetFrameRate, Is.EqualTo(-1));
            graphics.shadows = GameShadows.Off;
            graphics.vSync = false;
            Assert.That(graphics.ShadowDistance, Is.Zero);
            Assert.That(graphics.RenderScale, Is.EqualTo(scale));
            Assert.That(graphics.TargetFrameRate, Is.EqualTo(120));
        }

        [Test]
        public void SessionMigrationAndGraphicsResetPreserveOtherSavedDisplayOptions()
        {
            string key = "taskforce.graphics-tests." + Guid.NewGuid().ToString("N");
            try
            {
                PlayerPrefs.SetString(key, "{\"version\":5,\"scale\":90,\"visible\":4,\"resolution\":2,\"window\":1}");
                var display = GameDisplayOptions.Open(key, true, false);
                Assert.That(display.Graphics, Is.EqualTo(default(GameGraphicsOptions)));
                display.SetGraphics(new GameGraphicsOptions
                {
                    preset = GraphicsPreset.Ultra, shadows = GameShadows.Off,
                    frameLimit = GameFrameLimit.Fps60, vSync = true
                });
                var reopened = GameDisplayOptions.Open(key, true, false);
                Assert.That(reopened.Graphics, Is.EqualTo(display.Graphics));
                reopened.SetGraphics(new GameGraphicsOptions { frameLimit = (GameFrameLimit)45 });
                Assert.That(reopened.Graphics, Is.EqualTo(display.Graphics));
                reopened.SetGraphics(default);
                var reset = GameDisplayOptions.Open(key, true, false);
                Assert.That(reset.Graphics, Is.EqualTo(default(GameGraphicsOptions)));
                Assert.That(reset.Scale, Is.EqualTo(90));
                Assert.That(reset.Resolution, Is.EqualTo(GameResolution.FHD));
                Assert.That(reset.Window, Is.EqualTo(GameWindow.Windowed));
                Assert.That(reset.Shows(HudDisplay.Health), Is.True);
            }
            finally { PlayerPrefs.DeleteKey(key); PlayerPrefs.Save(); }
        }

        [Test]
        public void MalformedGraphicsFieldPreservesOtherVersionSixPreferences()
        {
            string key = "taskforce.graphics-tests." + Guid.NewGuid().ToString("N");
            try
            {
                PlayerPrefs.SetString(key, "{\"version\":6,\"scale\":110,\"visible\":4,\"graphics\":{\"preset\":22}}");
                var display = GameDisplayOptions.Open(key, true, false);
                Assert.That(display.Graphics, Is.EqualTo(default(GameGraphicsOptions)));
                Assert.That(display.Scale, Is.EqualTo(110));
                Assert.That(display.Shows(HudDisplay.Health), Is.True);
            }
            finally { PlayerPrefs.DeleteKey(key); PlayerPrefs.Save(); }
        }
    }
}
