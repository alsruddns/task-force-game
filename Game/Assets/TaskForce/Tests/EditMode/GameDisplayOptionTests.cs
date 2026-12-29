using System;
using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class GameDisplayOptionTests
    {
        [Test]
        public void PresetsPersistAndOlderRosterVisibilityCanBeKept()
        {
            var legacy = new GameDisplayOptions(showRoster: false);
            Assert.That(legacy.Shows(HudDisplay.Roster), Is.False);
            Assert.That(legacy.Shows(HudDisplay.Health), Is.True);
            string key = "taskforce.qa-display-" + Guid.NewGuid().ToString("N");
            try
            {
                var options = GameDisplayOptions.Open(key, persist: true, migrateRoster: false);
                options.Toggle(HudDisplay.Roster);
                options.Toggle(HudDisplay.MapWeather);
                options.ChangeScale(100);
                options.SetWindow(GameResolution.QHD, GameWindow.Borderless);
                var restored = GameDisplayOptions.Open(key, persist: true, migrateRoster: false);
                Assert.That(restored.Shows(HudDisplay.Roster), Is.False);
                Assert.That(restored.Shows(HudDisplay.MapWeather), Is.False);
                Assert.That(restored.Scale, Is.EqualTo(120));
                Assert.That(restored.Window, Is.EqualTo(GameWindow.Borderless));
                Assert.That(GameDisplayOptions.Size(restored.Resolution), Is.EqualTo(new Vector2Int(2560, 1440)));
                Assert.That(GameDisplayOptions.Size(GameResolution.FHD), Is.EqualTo(new Vector2Int(1920, 1080)));
            }
            finally { PlayerPrefs.DeleteKey(key); PlayerPrefs.Save(); }
        }

        [Test]
        public void WaveRadioDefaultsOnForVersionOneAndItsTogglePersists()
        {
            string key = "taskforce.qa-display-" + Guid.NewGuid().ToString("N");
            try
            {
                PlayerPrefs.SetString(key, "{\"version\":1,\"scale\":90,\"visible\":4,\"resolution\":2,\"window\":1}");
                var options = GameDisplayOptions.Open(key, persist: true, migrateRoster: false);
                Assert.That(options.Shows(HudDisplay.Roster), Is.False);
                Assert.That(options.Shows(HudDisplay.Health), Is.True);
                Assert.That(options.Shows(HudDisplay.WaveRadio), Is.True);
                Assert.That(options.Scale, Is.EqualTo(90));
                Assert.That(options.Resolution, Is.EqualTo(GameResolution.FHD));
                options.Toggle(HudDisplay.WaveRadio);
                var restored = GameDisplayOptions.Open(key, persist: true, migrateRoster: false);
                Assert.That(restored.Shows(HudDisplay.WaveRadio), Is.False);
            }
            finally { PlayerPrefs.DeleteKey(key); PlayerPrefs.Save(); }
        }

        [Test]
        public void MinimapDefaultsOnForOldPreferencesWithoutChangingExistingLayers()
        {
            string key = "taskforce.minimap-test." + Guid.NewGuid().ToString("N");
            try
            {
                PlayerPrefs.SetString(key, "{\"version\":7,\"scale\":100,\"visible\":512}");
                var options = GameDisplayOptions.Open(key, persist: true, migrateRoster: false);
                Assert.That(options.Shows(HudDisplay.Minimap), Is.True);
                Assert.That(options.Shows(HudDisplay.MapObjectives), Is.True);
                Assert.That(options.Shows(HudDisplay.MapWeather), Is.False);
                Assert.That(options.Shows(HudDisplay.MapSquad), Is.False);
                options.Toggle(HudDisplay.Minimap);
                Assert.That(GameDisplayOptions.Open(key, persist: true, migrateRoster: false).Shows(HudDisplay.Minimap), Is.False);
            }
            finally { PlayerPrefs.DeleteKey(key); PlayerPrefs.Save(); }
        }

        [Test]
        public void MapNotesDefaultOnForVersionNineAndPersistWithoutResettingOtherLayers()
        {
            string key = "taskforce.map-notes-filter-test." + Guid.NewGuid().ToString("N");
            try
            {
                const HudDisplay oldLayers = HudDisplay.Minimap | HudDisplay.MapObjectives | HudDisplay.MapSquad;
                PlayerPrefs.SetString(key, $"{{\"version\":9,\"scale\":120,\"visible\":{(int)oldLayers},\"selectionEmphasis\":4}}");
                var display = GameDisplayOptions.Open(key, persist: true, migrateRoster: false);
                Assert.That(display.Shows(HudDisplay.MapNotes), Is.True);
                display.Toggle(HudDisplay.MapNotes);
                var restored = GameDisplayOptions.Open(key, persist: true, migrateRoster: false);
                Assert.That(restored.Shows(HudDisplay.MapNotes), Is.False);
                Assert.That(restored.Shows(HudDisplay.Minimap), Is.True);
                Assert.That(restored.Shows(HudDisplay.MapSquad), Is.True);
                Assert.That(restored.Shows(HudDisplay.MapObjectives), Is.True);
                Assert.That(restored.Shows(HudDisplay.MapWeather), Is.False);
                Assert.That(restored.Emphasis, Is.EqualTo(SelectionEmphasis.Minimap));
                Assert.That(restored.Scale, Is.EqualTo(120));
                restored.Toggle(HudDisplay.MapNotes);
                Assert.That(GameDisplayOptions.Open(key, persist: true, migrateRoster: false).Shows(HudDisplay.MapNotes), Is.True);
            }
            finally { PlayerPrefs.DeleteKey(key); PlayerPrefs.Save(); }
        }

        [Test]
        public void AutomaticPickupKeepsOldPreferencesOffAndPersistsOnlyKnownChoices()
        {
            string key = "taskforce.auto-pickup-test." + Guid.NewGuid().ToString("N");
            try
            {
                PlayerPrefs.SetString(key, "{\"version\":8,\"scale\":100,\"visible\":1}");
                var options = GameDisplayOptions.Open(key, persist: true, migrateRoster: false);
                Assert.That(options.AutomaticPickupEnabled, Is.False);
                Assert.That(options.AutomaticPickupItems, Is.Zero);
                options.SetAutomaticPickup(true, uint.MaxValue);
                var restored = GameDisplayOptions.Open(key, persist: true, migrateRoster: false);
                Assert.That(restored.AutomaticPickupEnabled, Is.True);
                Assert.That(restored.AutomaticPickupItems, Is.EqualTo(AutomaticPickupOptions.ValidMask));
                Assert.That(AutomaticPickupOptions.Includes(restored.AutomaticPickupItems, "treatment"), Is.True);
                Assert.That(AutomaticPickupOptions.Includes(restored.AutomaticPickupItems, "unregistered-item"), Is.False);
                Assert.That(Encounter.WithinAutomaticPickupRange(36), Is.True);
                Assert.That(Encounter.WithinAutomaticPickupRange(36.001f), Is.False);
            }
            finally { PlayerPrefs.DeleteKey(key); PlayerPrefs.Save(); }
        }

        [Test]
        public void SelectionEmphasisKeepsLegacyPreferencesAndRestoresCustomOverrides()
        {
            string key = "taskforce.emphasis-test." + Guid.NewGuid().ToString("N");
            try
            {
                PlayerPrefs.SetString(key, "{\"version\":8,\"scale\":110,\"visible\":4097,\"resolution\":3,\"window\":2}");
                var display = GameDisplayOptions.Open(key, persist: true, migrateRoster: false);
                Assert.That(display.Emphasis, Is.EqualTo(SelectionEmphasis.None));
                display.SetSelectionEmphasis(SelectionEmphasis.All);
                display.SetSelectionEmphasis(display.Emphasis ^ SelectionEmphasis.Ring);
                var restored = GameDisplayOptions.Open(key, persist: true, migrateRoster: false);
                Assert.That(restored.Emphasis, Is.EqualTo(SelectionEmphasis.Status | SelectionEmphasis.Minimap));
                Assert.That(restored.Shows(HudDisplay.Contrast), Is.True);
                Assert.That(restored.Shows(HudDisplay.Roster), Is.True);
                Assert.That(restored.Shows(HudDisplay.MapSquad), Is.False);
                Assert.That(restored.Scale, Is.EqualTo(110));
                Assert.That(restored.Resolution, Is.EqualTo(GameResolution.QHD));
                Assert.That(restored.Window, Is.EqualTo(GameWindow.Borderless));
                restored.SetSelectionEmphasis(SelectionEmphasis.None);
                Assert.That(GameDisplayOptions.Open(key, persist: true, migrateRoster: false).Emphasis, Is.EqualTo(SelectionEmphasis.None));
            }
            finally { PlayerPrefs.DeleteKey(key); PlayerPrefs.Save(); }
        }

        [TestCase(960, 720)]
        [TestCase(1280, 720)]
        [TestCase(1920, 1080)]
        [TestCase(2560, 1440)]
        public void MinimapFitsRightOfSquadHudAndCoordinatesRoundTrip(int width, int height)
        {
            var view = new Vector2(width, height);
            var reference = new Vector2(1600, 900);
            var minimum = new Vector2(1280, 720);
            float native = view.x / reference.x;
            float canvasWidth = width / (native * GameDisplayOptions.CanvasFactor(120, view, reference, 0, minimum));
            float size = PrototypeHud.MinimapSize(canvasWidth);
            Assert.That(canvasWidth - 16 - size, Is.GreaterThan(canvasWidth * .5f + 260));
            var panel = new Rect(-size, 0, size, size);
            var map = new Rect(-1500, -1500, 3000, 3000);
            var markerRadius = Vector2.one * Mathf.Max(PrototypeHud.MinimapEmphasizedMemberSize * .5f, 4f + 1.25f);
            var firstMarker = panel.min + Vector2.Scale(panel.size, PrototypeHud.MapCoordinates(map, map.min));
            var lastMarker = panel.min + Vector2.Scale(panel.size, PrototypeHud.MapCoordinates(map, map.max));
            Assert.That(panel.Contains(firstMarker - markerRadius), Is.True);
            Assert.That(panel.Contains(lastMarker + markerRadius), Is.True);
            var authored = new Vector2(-1050, -1030);
            var local = panel.min + Vector2.Scale(panel.size, PrototypeHud.MapCoordinates(map, authored));
            Assert.That(PrototypeHud.TryMinimapWorldPoint(map, panel, local, out var restored), Is.True);
            Assert.That(Vector2.Distance(restored, authored), Is.LessThan(.001f));
            Assert.That(PrototypeHud.TryMinimapWorldPoint(map, panel, panel.min + Vector2.one, out _), Is.False);
            Assert.That(PrototypeHud.TryMinimapWorldPoint(map, panel, panel.max + Vector2.one, out _), Is.False);
        }

        [Test]
        public void UnknownVersionDoesNotOverwriteExistingPreference()
        {
            string key = "taskforce.qa-display-" + Guid.NewGuid().ToString("N");
            try
            {
                const string newer = "{\"version\":99}";
                PlayerPrefs.SetString(key, newer);
                var options = GameDisplayOptions.Open(key, persist: true, migrateRoster: false);
                options.ChangeScale(-100);
                Assert.That(options.Scale, Is.EqualTo(80));
                Assert.That(PlayerPrefs.GetString(key), Is.EqualTo(newer));
            }
            finally { PlayerPrefs.DeleteKey(key); PlayerPrefs.Save(); }
        }

        [TestCase(960, 720)]
        [TestCase(1920, 1080)]
        [TestCase(2560, 1440)]
        public void UiScalingRespectsMinimumLayout(int width, int height)
        {
            var viewport = new Vector2(width, height);
            var reference = new Vector2(960, 640);
            var minimum = new Vector2(704, 653);
            float native = Mathf.Sqrt(viewport.x / reference.x * viewport.y / reference.y);
            float actual = native * GameDisplayOptions.CanvasFactor(120, viewport, reference, .5f, minimum);
            Assert.That(actual * minimum.x, Is.LessThanOrEqualTo(width + .01f));
            Assert.That(actual * minimum.y, Is.LessThanOrEqualTo(height + .01f));
        }
    }
}
