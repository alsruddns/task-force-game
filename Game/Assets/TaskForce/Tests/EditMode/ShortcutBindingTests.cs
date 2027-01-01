using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TaskForce.Rts.Tests
{
    public sealed class ShortcutBindingTests
    {
        [Test]
        public void DefaultsAndReservationsKeepOriginalMapControlsAndExistingSkillKeys()
        {
            var bindings = new ShortcutBindings();
            Assert.That(bindings[ShortcutAction.PanUp], Is.EqualTo(Key.UpArrow));
            Assert.That(bindings[ShortcutAction.Pause], Is.EqualTo(Key.F10));
            Assert.That(bindings[ShortcutAction.QueueModifier], Is.EqualTo(Key.LeftShift));
            Assert.That(bindings[ShortcutBindings.Group(9)], Is.EqualTo(Key.Digit0));
            foreach (var key in new[] { Key.Q, Key.W, Key.E, Key.R, Key.B, Key.A, Key.S, Key.H, Key.C, Key.T, Key.X,
                Key.LeftCtrl, Key.F, Key.F1, Key.F8, Key.Escape, Key.RightShift, Key.Enter })
                Assert.That(bindings.Bind(ShortcutAction.Pickup, key, out _), Is.EqualTo(ShortcutBindResult.Reserved), key.ToString());
            Assert.That(bindings.Bind(ShortcutAction.Pickup, Key.Space, out var spaceOwner), Is.EqualTo(ShortcutBindResult.Conflict));
            Assert.That(spaceOwner, Is.EqualTo(ShortcutAction.CycleAndFocus));
            Assert.That(bindings.Bind(ShortcutAction.Pickup, Key.None, out _), Is.EqualTo(ShortcutBindResult.Applied));
            Assert.That(bindings.Bind(ShortcutAction.PanLeft, Key.None, out _), Is.EqualTo(ShortcutBindResult.Unsupported));
            Assert.That(bindings.Bind(ShortcutAction.PanUp, Key.NumpadPlus, out var owner), Is.EqualTo(ShortcutBindResult.Conflict));
            Assert.That(owner, Is.EqualTo(ShortcutAction.ZoomIn));
        }

        [Test]
        public void OlderPresetsKeepTheirCameraKeyConflictsAndExposeTheNewBindings()
        {
            var defaults = new ShortcutBindings();
            Assert.That(defaults[ShortcutAction.TiltUp], Is.EqualTo(Key.Home));
            Assert.That(defaults[ShortcutAction.TiltDown], Is.EqualTo(Key.End));
            Assert.That(defaults[ShortcutAction.YawLeft], Is.EqualTo(Key.Delete));
            Assert.That(defaults[ShortcutAction.YawRight], Is.EqualTo(Key.PageDown));
            var prior = defaults.Capture();
            Array.Resize(ref prior.active, (int)ShortcutAction.TiltUp);
            prior.active[(int)ShortcutAction.Pickup] = Key.PageDown;
            prior.preset = (Key[])prior.active.Clone();
            prior.active[(int)ShortcutAction.Pickup] = Key.Home;

            var upgraded = new ShortcutBindings(prior);
            Assert.That(upgraded[ShortcutAction.Pickup], Is.EqualTo(Key.Home));
            Assert.That(upgraded[ShortcutAction.TiltUp], Is.EqualTo(Key.None));
            Assert.That(upgraded[ShortcutAction.YawRight], Is.EqualTo(Key.PageDown));
            upgraded.LoadPreset();
            Assert.That(upgraded[ShortcutAction.Pickup], Is.EqualTo(Key.PageDown));
            Assert.That(upgraded[ShortcutAction.YawRight], Is.EqualTo(Key.None));
            Assert.That(upgraded.Bind(ShortcutAction.YawRight, Key.I, out _), Is.EqualTo(ShortcutBindResult.Applied));
            Assert.That(new ShortcutBindings(upgraded.Capture())[ShortcutAction.YawRight], Is.EqualTo(Key.I));
        }

        [Test]
        public void LegacyPauseAndF10ConflictsMigrateIndependentlyForCurrentKeysAndPreset()
        {
            var prior = new ShortcutBindings().Capture();
            prior.active[(int)ShortcutAction.Pause] = Key.Escape;
            prior.active[(int)ShortcutAction.PanUp] = Key.F10;
            prior.active[(int)ShortcutAction.Inventory] = Key.UpArrow;
            prior.preset = (Key[])prior.active.Clone();
            prior.preset[(int)ShortcutAction.Pause] = Key.P;
            prior.preset[(int)ShortcutAction.Inventory] = Key.Y;
            var migrated = new ShortcutBindings(prior);
            Assert.That(migrated[ShortcutAction.Pause], Is.EqualTo(Key.F10));
            Assert.That(migrated[ShortcutAction.PanUp], Is.EqualTo(Key.None));
            Assert.That(migrated[ShortcutAction.Inventory], Is.EqualTo(Key.UpArrow));
            Assert.That(migrated.Bind(ShortcutAction.Pickup, Key.F10, out var owner), Is.EqualTo(ShortcutBindResult.Conflict));
            Assert.That(owner, Is.EqualTo(ShortcutAction.Pause));
            Assert.That(migrated.Bind(ShortcutAction.Pause, Key.Escape, out _), Is.EqualTo(ShortcutBindResult.Reserved));
            Assert.That(new ShortcutBindings(migrated.Capture())[ShortcutAction.PanUp], Is.EqualTo(Key.None));
            migrated.LoadPreset();
            Assert.That(migrated[ShortcutAction.Pause], Is.EqualTo(Key.P));
            Assert.That(migrated[ShortcutAction.PanUp], Is.EqualTo(Key.UpArrow));
            Assert.That(migrated[ShortcutAction.Inventory], Is.EqualTo(Key.Y));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void LegacyF10ZoomDoesNotEraseAValidNumpadBindingOrPreset(bool zoomingIn)
        {
            var zoom = zoomingIn ? ShortcutAction.ZoomIn : ShortcutAction.ZoomOut;
            var numpad = zoomingIn ? Key.NumpadPlus : Key.NumpadMinus;
            var prior = new ShortcutBindings().Capture();
            Array.Resize(ref prior.active, (int)ShortcutAction.TiltUp);
            prior.active[(int)ShortcutAction.Pause] = Key.Escape;
            prior.active[(int)zoom] = Key.F10;
            prior.active[(int)ShortcutAction.Pickup] = numpad;
            prior.active[(int)ShortcutAction.PanUp] = Key.I;
            prior.preset = (Key[])prior.active.Clone();
            prior.preset[(int)ShortcutAction.PanUp] = Key.Y;

            var migrated = new ShortcutBindings(prior);
            Assert.That(migrated[ShortcutAction.Pause], Is.EqualTo(Key.F10));
            Assert.That(migrated[zoom], Is.EqualTo(Key.None));
            Assert.That(migrated[ShortcutAction.Pickup], Is.EqualTo(numpad));
            Assert.That(migrated[ShortcutAction.PanUp], Is.EqualTo(Key.I));
            Assert.That(migrated.HasPreset, Is.True);
            migrated.LoadPreset();
            Assert.That(migrated[zoom], Is.EqualTo(Key.None));
            Assert.That(migrated[ShortcutAction.Pickup], Is.EqualTo(numpad));
            Assert.That(migrated[ShortcutAction.PanUp], Is.EqualTo(Key.Y));
            Assert.That(new ShortcutBindings(migrated.Capture())[zoom], Is.EqualTo(Key.None));
        }

        [Test]
        public void SkillInvestmentDefaultsToOAndPreservesAnExistingOwnershipConflict()
        {
            var prior = new ShortcutBindings().Capture();
            Array.Resize(ref prior.active, (int)ShortcutAction.SkillInvestment);
            prior.preset = (Key[])prior.active.Clone();
            prior.active[(int)ShortcutAction.Inventory] = Key.O;
            var migrated = new ShortcutBindings(prior);
            Assert.That(migrated[ShortcutAction.Inventory], Is.EqualTo(Key.O));
            Assert.That(migrated[ShortcutAction.SkillInvestment], Is.EqualTo(Key.None));
            Assert.That(migrated.Bind(ShortcutAction.SkillInvestment, Key.O, out var owner), Is.EqualTo(ShortcutBindResult.Conflict));
            Assert.That(owner, Is.EqualTo(ShortcutAction.Inventory));
            migrated.LoadPreset();
            Assert.That(migrated[ShortcutAction.SkillInvestment], Is.EqualTo(Key.O));
        }

        [Test]
        public void ReservingFDoesNotRemoveAPlayersExistingBindingOrPreset()
        {
            var saved = new ShortcutBindings().Capture();
            saved.active[(int)ShortcutAction.Pickup] = Key.F;
            saved.preset = (Key[])saved.active.Clone();
            saved.active[(int)ShortcutAction.Pause] = Key.P;
            var bindings = new ShortcutBindings(saved);
            Assert.That(bindings[ShortcutAction.Pause], Is.EqualTo(Key.P));
            Assert.That(bindings[ShortcutAction.Pickup], Is.EqualTo(Key.F));
            Assert.That(bindings.JumpKeyAvailable, Is.False);
            Assert.That(bindings.Bind(ShortcutAction.Pickup, Key.U, out _), Is.EqualTo(ShortcutBindResult.Applied));
            Assert.That(bindings.JumpKeyAvailable, Is.True);
            bindings.LoadPreset();
            Assert.That(bindings[ShortcutAction.Pickup], Is.EqualTo(Key.F));
            Assert.That(bindings.JumpKeyAvailable, Is.False);
        }

        [Test]
        public void ConflictsKeepPreviousBindingsAndDefaultAliasesAreCheckedBothWays()
        {
            var bindings = new ShortcutBindings();
            Assert.That(bindings.Bind(ShortcutAction.Pause, Key.LeftArrow, out var owner), Is.EqualTo(ShortcutBindResult.Conflict));
            Assert.That(owner, Is.EqualTo(ShortcutAction.PanLeft));
            Assert.That(bindings[ShortcutAction.Pause], Is.EqualTo(Key.F10));
            Assert.That(bindings.Bind(ShortcutAction.ZoomIn, Key.I, out _), Is.EqualTo(ShortcutBindResult.Applied));
            Assert.That(bindings.Bind(ShortcutAction.Pickup, Key.NumpadPlus, out _), Is.EqualTo(ShortcutBindResult.Applied));
            Assert.That(bindings.Bind(ShortcutAction.ZoomIn, Key.Equals, out owner), Is.EqualTo(ShortcutBindResult.Conflict));
            Assert.That(owner, Is.EqualTo(ShortcutAction.Pickup));
            Assert.That(bindings.Bind(ShortcutAction.QueueModifier, Key.RightShift, out _), Is.EqualTo(ShortcutBindResult.Applied));
        }

        [Test]
        public void ExistingSettingsMigrateAndActiveBindingsAndPresetSurviveReloadSeparately()
        {
            string key = "taskforce.shortcut-test." + Guid.NewGuid().ToString("N");
            try
            {
                PlayerPrefs.SetString(key, "{\"version\":3,\"scale\":90,\"visible\":4,\"resolution\":2,\"window\":1}");
                var display = GameDisplayOptions.Open(key, true, migrateRoster: false);
                Assert.That(display.Scale, Is.EqualTo(90));
                Assert.That(display.Shows(HudDisplay.Roster), Is.False);
                Assert.That(display.Shortcuts[ShortcutAction.Pause], Is.EqualTo(Key.F10));
                display.Shortcuts.Bind(ShortcutAction.Pause, Key.P, out _);
                display.Shortcuts.SavePreset();
                display.Shortcuts.Bind(ShortcutAction.Pause, Key.J, out _);
                display = GameDisplayOptions.Open(key, true, migrateRoster: false);
                Assert.That(display.Scale, Is.EqualTo(90));
                Assert.That(display.Shortcuts[ShortcutAction.Pause], Is.EqualTo(Key.J));
                display.Shortcuts.RestoreDefaults();
                Assert.That(display.Shortcuts[ShortcutAction.Pause], Is.EqualTo(Key.F10));
                display.Shortcuts.LoadPreset();
                Assert.That(GameDisplayOptions.Open(key, true, migrateRoster: false).Shortcuts[ShortcutAction.Pause], Is.EqualTo(Key.P));
            }
            finally { PlayerPrefs.DeleteKey(key); }
        }
    }
}
