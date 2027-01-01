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
            foreach (var key in new[] { Key.LeftCtrl, Key.Escape, Key.RightShift, Key.Enter })
                Assert.That(bindings.Bind(ShortcutAction.Pickup, key, out _), Is.EqualTo(ShortcutBindResult.Reserved), key.ToString());
            Assert.That(bindings.Bind(ShortcutAction.Pickup, Key.Space, out var spaceOwner), Is.EqualTo(ShortcutBindResult.Conflict));
            Assert.That(spaceOwner, Is.EqualTo(ShortcutAction.CycleUnit));
            Assert.That(bindings.Bind(ShortcutAction.Pickup, Key.A, out var targetOwner), Is.EqualTo(ShortcutBindResult.Conflict));
            Assert.That(targetOwner, Is.EqualTo(ShortcutAction.TargetCommand));
            Assert.That(bindings.Bind(ShortcutAction.Pickup, Key.X, out var repairOwner), Is.EqualTo(ShortcutBindResult.Conflict));
            Assert.That(repairOwner, Is.EqualTo(ShortcutAction.AuxiliaryRepair));
            Assert.That(bindings.Bind(ShortcutAction.Pickup, Key.Tab, out var tabOwner), Is.EqualTo(ShortcutBindResult.Conflict));
            Assert.That(tabOwner, Is.EqualTo(ShortcutAction.CycleAndFocus));
            Assert.That(bindings.Bind(ShortcutAction.Pickup, Key.None, out _), Is.EqualTo(ShortcutBindResult.Applied));
            Assert.That(bindings.Bind(ShortcutAction.PanLeft, Key.None, out _), Is.EqualTo(ShortcutBindResult.Unsupported));
            Assert.That(bindings.Bind(ShortcutAction.PanUp, Key.NumpadPlus, out var owner), Is.EqualTo(ShortcutBindResult.Conflict));
            Assert.That(owner, Is.EqualTo(ShortcutAction.PitchIncrease));
        }

        [Test]
        public void AttributeInvestmentDefaultsToPWithoutStealingAnExistingBinding()
        {
            var defaults = new ShortcutBindings().Capture();
            Assert.That(defaults.active[(int)ShortcutAction.AttributeInvestment], Is.EqualTo(Key.P));
            Array.Resize(ref defaults.active, (int)ShortcutAction.AttributeInvestment);
            defaults.active[(int)ShortcutAction.Pause] = Key.P;
            var upgraded = new ShortcutBindings(defaults);
            Assert.That(upgraded[ShortcutAction.Pause], Is.EqualTo(Key.P));
            Assert.That(upgraded[ShortcutAction.AttributeInvestment], Is.EqualTo(Key.None));
            Assert.That(upgraded.Bind(ShortcutAction.AttributeInvestment, Key.F9, out _), Is.EqualTo(ShortcutBindResult.Applied));
            Assert.That(new ShortcutBindings(upgraded.Capture())[ShortcutAction.AttributeInvestment], Is.EqualTo(Key.F9));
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
            Array.Resize(ref prior.active, (int)ShortcutAction.PitchIncrease);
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
        public void OldTabSpaceDefaultsMigrateWhileCustomFocusAndJumpConflictsPersist()
        {
            var saved = new ShortcutBindings().Capture();
            Array.Resize(ref saved.active, (int)ShortcutAction.PitchIncrease);
            saved.active[(int)ShortcutAction.CycleUnit] = Key.Tab;
            saved.active[(int)ShortcutAction.CycleAndFocus] = Key.Space;
            saved.active[(int)ShortcutAction.Pickup] = Key.F;
            saved.preset = (Key[])saved.active.Clone();
            saved.preset[(int)ShortcutAction.CycleAndFocus] = Key.K;
            var bindings = new ShortcutBindings(saved);
            Assert.That(bindings[ShortcutAction.CycleAndFocus], Is.EqualTo(Key.Tab));
            Assert.That(bindings[ShortcutAction.CycleUnit], Is.EqualTo(Key.Space));
            Assert.That(bindings[ShortcutAction.Pickup], Is.EqualTo(Key.F));
            Assert.That(bindings[ShortcutAction.Jump], Is.EqualTo(Key.None));
            Assert.That(bindings.Bind(ShortcutAction.SkillQ, Key.U, out _), Is.EqualTo(ShortcutBindResult.Applied));
            var reopened = new ShortcutBindings(bindings.Capture());
            Assert.That(reopened[ShortcutAction.SkillQ], Is.EqualTo(Key.U));
            reopened.LoadPreset();
            Assert.That(reopened[ShortcutAction.CycleAndFocus], Is.EqualTo(Key.K));
            Assert.That(reopened[ShortcutAction.CycleUnit], Is.EqualTo(Key.Tab));
        }

        [Test]
        public void ConflictsKeepPreviousBindingsAndDefaultAliasesAreCheckedBothWays()
        {
            var bindings = new ShortcutBindings();
            Assert.That(bindings.Bind(ShortcutAction.Pause, Key.LeftArrow, out var owner), Is.EqualTo(ShortcutBindResult.Conflict));
            Assert.That(owner, Is.EqualTo(ShortcutAction.PanLeft));
            Assert.That(bindings[ShortcutAction.Pause], Is.EqualTo(Key.F10));
            Assert.That(bindings.Bind(ShortcutAction.PitchIncrease, Key.I, out _), Is.EqualTo(ShortcutBindResult.Applied));
            Assert.That(bindings.Bind(ShortcutAction.Pickup, Key.NumpadPlus, out _), Is.EqualTo(ShortcutBindResult.Applied));
            Assert.That(bindings.Bind(ShortcutAction.PitchIncrease, Key.Equals, out owner), Is.EqualTo(ShortcutBindResult.Conflict));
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
                display.Shortcuts.Bind(ShortcutAction.Pause, Key.V, out _);
                display.Shortcuts.SavePreset();
                display.Shortcuts.Bind(ShortcutAction.Pause, Key.J, out _);
                display = GameDisplayOptions.Open(key, true, migrateRoster: false);
                Assert.That(display.Scale, Is.EqualTo(90));
                Assert.That(display.Shortcuts[ShortcutAction.Pause], Is.EqualTo(Key.J));
                display.Shortcuts.RestoreDefaults();
                Assert.That(display.Shortcuts[ShortcutAction.Pause], Is.EqualTo(Key.F10));
                display.Shortcuts.LoadPreset();
                Assert.That(GameDisplayOptions.Open(key, true, migrateRoster: false).Shortcuts[ShortcutAction.Pause], Is.EqualTo(Key.V));
            }
            finally { PlayerPrefs.DeleteKey(key); }
        }
    }
}
