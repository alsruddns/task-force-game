using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class SandboxPresetLibraryTests
    {
        [Test]
        public void NamedPresetsCopyReloadAndDeleteWithoutOverwritingAnExistingName()
        {
            string json = "";
            var library = new SandboxPresetLibrary(persist: value => json = value);
            var settings = Setup();
            settings.weather = WeatherKind.Snow;
            Assert.That(library.Add("   ", settings), Is.EqualTo(SandboxPresetResult.InvalidName));
            Assert.That(json, Is.Empty);
            Assert.That(library.Add("  Recovery  ", settings), Is.EqualTo(SandboxPresetResult.Saved));
            string original = json;
            Assert.That(library.Add("recovery", settings), Is.EqualTo(SandboxPresetResult.DuplicateName));
            Assert.That(json, Is.EqualTo(original));
            Assert.That(library.Add("Second", library.Entries[0].settings), Is.EqualTo(SandboxPresetResult.Saved));
            var restored = new SandboxPresetLibrary(json, value => json = value);
            Assert.That(restored.Entries[0].name, Is.EqualTo("Recovery"));
            Assert.That(restored.Entries[1].settings.position, Is.EqualTo(settings.position));
            Assert.That(restored.Entries[1].settings.camera, Is.EqualTo(settings.camera));
            Assert.That(restored.Entries[1].settings.health, Is.EqualTo(settings.health));
            Assert.That(restored.Entries[0].settings.weather, Is.EqualTo(WeatherKind.Snow));
            Assert.That(restored.Entries[1].settings.weather, Is.EqualTo(WeatherKind.Snow));
            Assert.That(restored.Entries[1].settings.supplies[0].quantity, Is.EqualTo(2));
            Assert.That(restored.Delete(0), Is.EqualTo(SandboxPresetResult.Deleted));
            Assert.That(new SandboxPresetLibrary(json).Entries[0].name, Is.EqualTo("Second"));
        }

        [Test]
        public void UnsupportedOrCorruptDataCannotBeReplacedAndSlotsMustBeValid()
        {
            string json = "{\"version\":99,\"entries\":[]}";
            var library = new SandboxPresetLibrary(json, value => json = value);
            Assert.That(library.Available, Is.False);
            Assert.That(library.Add("Recovery", Setup()), Is.EqualTo(SandboxPresetResult.Unavailable));
            Assert.That(json, Does.Contain("99"));

            var setup = Setup();
            setup.supplies = new[] { setup.supplies[0], setup.supplies[0] };
            Assert.That(new SandboxPresetLibrary().Add("Recovery", setup), Is.EqualTo(SandboxPresetResult.Unavailable));
            setup = Setup();
            var stamina = EquipmentContent.Find("stamina");
            var pack = UnitInventory.RestoreSandboxPack(setup.supplies, _ => stamina);
            Assert.That(pack.Quantity(3), Is.EqualTo(2));
            Assert.That(pack.Quantity(0), Is.Zero);
            Assert.That(UnitInventory.RestoreSandboxPack(setup.supplies, _ => null), Is.Null);
        }

        [Test]
        public void PresetWithoutWeatherDefaultsToClearAndUnsupportedWeatherIsRejected()
        {
            string json = "";
            var library = new SandboxPresetLibrary(persist: value => json = value);
            Assert.That(library.Add("Clear", Setup()), Is.EqualTo(SandboxPresetResult.Saved));
            Assert.That(json, Does.Contain("\"weather\":0,"));
            var legacy = new SandboxPresetLibrary(json.Replace("\"weather\":0,", ""));
            Assert.That(legacy.Available, Is.True);
            Assert.That(legacy.Entries[0].settings.weather, Is.EqualTo(WeatherKind.None));

            string unsupported = json.Replace("\"weather\":0,", $"\"weather\":{(int)WeatherKind.Fog},");
            var invalid = new SandboxPresetLibrary(unsupported, value => unsupported = value);
            Assert.That(invalid.Available, Is.False);
            Assert.That(invalid.Add("Other", Setup()), Is.EqualTo(SandboxPresetResult.Unavailable));
            Assert.That(unsupported, Does.Contain($"\"weather\":{(int)WeatherKind.Fog},"));
        }

        [Test]
        public void CreaturePresetRoundTripsIdentityAndMovementAndRejectsGroundAndMissingIds()
        {
            string json = "";
            var library = new SandboxPresetLibrary(persist: value => json = value);
            var setup = Setup();
            Assert.That(library.Add("Legacy", setup), Is.EqualTo(SandboxPresetResult.Saved));
            string old = json.Replace(",\"creature\":" + JsonUtility.ToJson(default(SandboxCreatureCheckpoint)), "");
            Assert.That(old, Does.Not.Contain("\"creature\""));
            Assert.That(new SandboxPresetLibrary(old).Entries[0].settings.creature.Present, Is.False);

            setup = Setup();
            setup.creature = new SandboxCreatureCheckpoint
            {
                id = System.Guid.NewGuid().ToString("N"), definitionId = "abyss-worm",
                ground = Vector3.one, destination = new Vector3(3, 1, 1), moving = true
            };
            Assert.That(library.Add("Worm", setup), Is.EqualTo(SandboxPresetResult.Saved));
            var restored = new SandboxPresetLibrary(json).Entries[1].settings.creature;
            Assert.That(restored, Is.EqualTo(setup.creature));
            Assert.That(Map01MonsterDesignCatalog.Find(restored.definitionId).BodyLengthMeters, Is.EqualTo(25));
            Assert.That(restored.Fits(new Rect(0, 0, 2, 2)), Is.False);
            setup.creature.definitionId = "infected-dog";
            Assert.That(library.Add("Ground", setup), Is.EqualTo(SandboxPresetResult.Unavailable));
            setup.creature.definitionId = "mutant-bat";
            setup.creature.id = null;
            Assert.That(library.Add("No identity", setup), Is.EqualTo(SandboxPresetResult.Unavailable));
        }

        private static SandboxPreset Setup() => new()
        {
            position = new Vector3(-1050, 0, -1200), yaw = 30,
            camera = new MatchCameraPose { zoom = 65, pitch = 60, yaw = 35, hasYaw = true },
            health = 1, energy = 0, stamina = 0, affected = true,
            supplies = new[] { new SandboxPreset.Supply { slot = 3, id = "stamina", quantity = 2 } }
        };
    }
}
