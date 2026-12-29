using System;
using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class CameraSceneOptionsTests
    {
        [Test]
        public void MapNotesValidateOptionalCheckpointRowsAndKeepIdsWhenEdited()
        {
            var bounds = new Rect(-1500, -1500, 3000, 3000);
            var notes = new MatchMapNotes();
            Assert.That(MatchMapNotes.Valid(JsonUtility.FromJson<MapMatchCheckpoint>("{}").mapNotes, bounds), Is.True);
            var note = new MatchMapNote { name = " <b>Bridge</b> ", point = new Vector2(-3, 6) };
            Assert.That(notes.TrySave(note, bounds, out var id), Is.True);
            Assert.That(System.Guid.TryParseExact(id, "N", out _), Is.True);
            var entry = notes.Entries[0];
            Assert.That(entry.name, Is.EqualTo("<b>Bridge</b>"));
            entry.name = "Edited";
            entry.color = MapNoteColor.Pink;
            entry.icon = MapNoteIcon.Hash;
            Assert.That(notes.TrySave(entry, bounds, out var edited), Is.True);
            Assert.That(edited, Is.EqualTo(id));
            var snapshot = notes.Capture();
            Assert.That(MatchMapNotes.Valid(snapshot, bounds), Is.True);
            Assert.That(MatchMapNotes.Valid(new[] { entry, entry }, bounds), Is.False);
            entry.point = new Vector2(float.NaN, 0);
            Assert.That(MatchMapNotes.Valid(new[] { entry }), Is.False);
            entry.point = new Vector2(1501, 0);
            Assert.That(MatchMapNotes.Valid(new[] { entry }, bounds), Is.False);
            entry.point = Vector2.zero;
            entry.name = " ";
            Assert.That(notes.TrySave(entry, bounds, out _), Is.False);
            var restored = new MatchMapNotes();
            restored.Restore(snapshot);
            Assert.That(restored.Entries[0].id, Is.EqualTo(id));
            Assert.That(restored.Delete(id), Is.True);
            Assert.That(restored.Entries, Is.Empty);
        }

        [Test]
        public void CameraBookmarkSaveFieldIsOptionalAndRejectsInvalidRows()
        {
            var legacy = JsonUtility.FromJson<MapMatchCheckpoint>("{}");
            var bookmarks = new MatchCameraBookmarks();
            Assert.That(MatchCameraBookmarks.Valid(legacy.cameraBookmarks), Is.True);
            bookmarks.Restore(legacy.cameraBookmarks);
            Assert.That(bookmarks.Entries, Is.Empty);

            var pose = new MatchCameraPose { focus = Vector2.one, zoom = 40, pitch = 45, yaw = 350, hasYaw = true };
            Assert.That(bookmarks.Add("North", pose), Is.EqualTo(CameraBookmarkResult.Added));
            var checkpoint = new MapMatchCheckpoint { cameraBookmarks = bookmarks.Capture() };
            var reread = JsonUtility.FromJson<MapMatchCheckpoint>(JsonUtility.ToJson(checkpoint));
            Assert.That(MatchCameraBookmarks.Valid(reread.cameraBookmarks), Is.True);
            Assert.That(reread.cameraBookmarks, Is.EqualTo(checkpoint.cameraBookmarks));
            Assert.That(MatchCameraBookmarks.Valid(new[] { checkpoint.cameraBookmarks[0], checkpoint.cameraBookmarks[0] }), Is.False);
            pose.yaw = float.NaN;
            Assert.That(MatchCameraBookmarks.Valid(new[] { new MatchCameraBookmark { name = "Invalid", pose = pose } }), Is.False);
        }

        [TestCase(1280, 720, 14.4f)]
        [TestCase(1920, 1080, 21.6f)]
        [TestCase(2560, 1440, 28f)]
        public void EdgePanStaysWithinViewportAndNormalizesTheCorners(int width, int height, float margin)
        {
            var viewport = new Rect(40, 25, width, height);
            Assert.That(RtsInputController.ReadEdgePan(viewport.center, viewport), Is.EqualTo(Vector2.zero));
            Assert.That(RtsInputController.ReadEdgePan(new Vector2(viewport.xMin + margin - 1, viewport.center.y),
                viewport), Is.EqualTo(Vector2.left));
            Assert.That(RtsInputController.ReadEdgePan(new Vector2(viewport.xMin + margin + 1, viewport.center.y),
                viewport), Is.EqualTo(Vector2.zero));
            Assert.That(RtsInputController.ReadEdgePan(new Vector2(viewport.xMax, viewport.center.y),
                viewport), Is.EqualTo(Vector2.zero));
            var corner = RtsInputController.ReadEdgePan(viewport.max - Vector2.one, viewport);
            Assert.That(corner.magnitude, Is.EqualTo(1).Within(.001f));
            Assert.That(corner.x, Is.EqualTo(corner.y));
            Assert.That(RtsInputController.ReadEdgePan(new Vector2(float.NaN, 0), viewport), Is.EqualTo(Vector2.zero));
        }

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
