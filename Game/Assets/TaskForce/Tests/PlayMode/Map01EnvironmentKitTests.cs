using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01EnvironmentKitTests
    {
        [UnityTest]
        public IEnumerator CampfireRecoveryStopsAtTheSnowBoundaryWhileTheFireStaysLit()
        {
            float previousScale = Time.timeScale;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 1), Is.True);
                yield return null;
                var encounter = command.ActiveEncounter;
                var campfire = Map01Probe.PlaceCampfireFixture(command, Map01Probe.CampfirePad);
                Assert.That(campfire, Is.Not.Null);
                var actor = command.SquadMembers[0].GetComponent<Combatant>();
                actor.SetExternalVitalModifiers(-30, 0);
                actor.SetExternalVitalModifiers(0, 0);

                Time.timeScale = 0;
                Map01WeatherTests.SetWeather(encounter, WeatherKind.Snow, elapsed: 0);
                double duration = encounter.Weather.Active.Remaining;
                Map01WeatherTests.SetWeather(encounter, WeatherKind.Snow, elapsed: duration - .25);
                Assert.That(encounter.CampfireRecoveryAt(actor.transform.position, Time.timeAsDouble), Is.EqualTo(1.5));
                var advance = typeof(Encounter).GetMethod("AdvanceWeather", BindingFlags.Instance | BindingFlags.NonPublic);
                advance.Invoke(encounter, new object[] { 1d });
                Assert.That(encounter.Weather.ActiveKind, Is.EqualTo(WeatherKind.None));
                Assert.That(campfire.Active, Is.True);
                Assert.That(campfire.ExpiresAt, Is.GreaterThan(Time.timeAsDouble + 1));

                double before = actor.CurrentHealth;
                actor.AdvanceRecoveryFrame(Time.timeAsDouble, 1);
                double baseRecovery = encounter.MatchNaturalRecovery.PerSecond(GrowthAttribute.Health);
                Assert.That(actor.CurrentHealth - before, Is.EqualTo(baseRecovery + 1.5 * .25).Within(.001));

                before = actor.CurrentHealth;
                actor.AdvanceRecoveryFrame(Time.timeAsDouble + 1, 1);
                Assert.That(actor.CurrentHealth - before, Is.EqualTo(baseRecovery).Within(.001));
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator CampfireRecoveryKeepsOnlyTheActivePortionOfTheExpiryFrame()
        {
            float previousScale = Time.timeScale;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 1), Is.True);
                yield return null;
                var encounter = command.ActiveEncounter;
                Assert.That(Map01Probe.SetEnvironmentFixture(encounter, false, WeatherKind.Snow), Is.True);
                var pad = Map01Probe.CampfirePad;
                var first = Map01Probe.PlaceCampfireFixture(command, pad);
                var second = Map01Probe.PlaceCampfireFixture(command, pad + Vector3.forward * 6);
                Assert.That(first, Is.Not.Null);
                Assert.That(second, Is.Not.Null);
                var actor = command.SquadMembers[0].GetComponent<Combatant>();
                actor.SetExternalVitalModifiers(-30, 0);
                actor.SetExternalVitalModifiers(0, 0);

                Time.timeScale = 0;
                double start = Time.timeAsDouble;
                first.SetExpiry(start + .25);
                second.SetExpiry(start + .75);
                double before = actor.CurrentHealth;
                encounter.AdvanceInstallations(start + 1, 1);
                Assert.That(encounter.Installations, Is.Empty);
                actor.AdvanceRecoveryFrame(start + 1, 1);

                double baseRecovery = encounter.MatchNaturalRecovery.PerSecond(GrowthAttribute.Health);
                Assert.That(actor.CurrentHealth - before, Is.EqualTo(baseRecovery + 1.5 * .75).Within(.001));

                before = actor.CurrentHealth;
                actor.AdvanceRecoveryFrame(start + 2, 1);
                Assert.That(actor.CurrentHealth - before, Is.EqualTo(baseRecovery).Within(.001));
            }
            finally
            {
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator CampfireChecksTerrainRangeWeatherOverlapUpperInfectionAndExpiry()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 1), Is.True);
            yield return null;
            var pad = Map01Probe.CampfirePad;
            var campfire = Map01Probe.PlaceCampfireFixture(command, pad);
            Assert.That(campfire, Is.Not.Null);
            var encounter = command.ActiveEncounter;
            var member = command.SquadMembers[0];
            var actor = member.GetComponent<Combatant>();
            Assert.That(encounter.CanPlaceInstallation(actor, pad + Vector3.forward * 3), Is.False);
            Assert.That(Map01Probe.PlaceCampfireFixture(command, pad), Is.Null, "Occupied cell.");
            Assert.That(member.Inventory.Count("campfire"), Is.EqualTo(1));
            var second = Map01Probe.PlaceCampfireFixture(command, pad + Vector3.forward * 6);
            Assert.That(second, Is.Not.Null);
            Assert.That(encounter.Installations.Count, Is.EqualTo(2));
            Assert.That(encounter.BeginRecovery(actor, second, Time.timeAsDouble), Is.False);
            Assert.That(Map01Probe.SetEnvironmentFixture(encounter, false, WeatherKind.Clear), Is.True);
            Assert.That(encounter.CampfireRecoveryAt(pad, Time.timeAsDouble), Is.Zero);
            Assert.That(Map01Probe.SetEnvironmentFixture(encounter, false, WeatherKind.Snow), Is.True);
            Assert.That(encounter.CampfireRecoveryAt(pad, Time.timeAsDouble), Is.EqualTo(1.5), "Overlapping fires apply one bonus.");
            Assert.That(encounter.CampfireRecoveryAt(pad + Vector3.right * 100, Time.timeAsDouble), Is.EqualTo(1.5));
            Assert.That(encounter.CampfireRecoveryAt(pad + Vector3.right * 100.1f, Time.timeAsDouble), Is.Zero);

            actor.ApplyWeatherExposure(.5, 0);
            Assert.That(actor.CurrentHealth, Is.EqualTo(actor.Maximum - .5));
            actor.Recover(1);
            Assert.That(actor.CurrentHealth, Is.EqualTo(actor.Maximum), "Healing clamps at maximum.");
            actor.ApplyWeatherExposure(10, 0);
            double before = actor.CurrentHealth;
            actor.Recover(1);
            Assert.That(actor.CurrentHealth - before, Is.EqualTo(2), "Base 0.5 plus one 1.5 bonus.");
            Assert.That(actor.TryApplyInjury(Injury.AdvancedInfection, Time.timeAsDouble), Is.True);
            before = actor.CurrentHealth;
            actor.Recover(1);
            Assert.That(actor.CurrentHealth, Is.EqualTo(before), "Existing natural-recovery suppression remains active.");

            double expiry = Math.Max(campfire.ExpiresAt, second.ExpiresAt);
            Assert.That(encounter.CampfireRecoveryAt(pad, expiry), Is.Zero);
            encounter.AdvanceInstallations(expiry, .01f);
            Assert.That(encounter.Installations, Is.Empty);
        }

        [UnityTest]
        public IEnumerator PlayerSaveRestoresTimedCampfireAndSlottedNightVisionWithoutDuplicatingEffects()
        {
            string directory = Path.Combine(Path.GetTempPath(), "TaskForce-EnvironmentKit-" + Guid.NewGuid().ToString("N"));
            var profile = new TraitProfile();
            UnitCommand command = null;
            float scale = Time.timeScale;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(directory);
                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 8), Is.True);
                yield return null;
                var campfire = Map01Probe.PlaceCampfireFixture(command, Map01Probe.CampfirePad);
                Assert.That(campfire, Is.Not.Null);
                var campfireId = campfire.EntityId;
                var member = command.SquadMembers[0];
                var actor = member.GetComponent<Combatant>();
                var definition = InventoryCatalog.FindPickup("gear.night-vision");
                var goggles = new ItemInstance(definition);
                double baseCritical = actor.AttackProfile.CriticalChance;
                var encounter = command.ActiveEncounter;
                var other = command.SquadMembers[1].GetComponent<Combatant>();
                Assert.That(Map01Probe.SetEnvironmentFixture(encounter, false, WeatherKind.Snow), Is.True);
                float daySight = actor.SightRange(200);
                float nightSight = actor.SightRange(150);
                float otherSight = other.SightRange(150);
                Assert.That(member.Inventory.TryStore(goggles), Is.True);
                Assert.That(member.Inventory.TryStore(new ItemInstance(definition)), Is.True);
                Assert.That(actor.SightRange(200), Is.EqualTo(daySight));
                Assert.That(actor.AttackProfile.CriticalChance, Is.EqualTo(baseCritical + .10).Within(.00001));
                Assert.That(Map01Probe.SetEnvironmentFixture(encounter, true, WeatherKind.Snow), Is.True);
                Assert.That(actor.SightRange(150), Is.EqualTo(nightSight + 100));
                Assert.That(other.SightRange(150), Is.EqualTo(otherSight));

                Click("Pause Match");
                double pausedAt = Time.timeAsDouble;
                yield return new WaitForSecondsRealtime(.1f);
                Assert.That(Time.timeAsDouble, Is.EqualTo(pausedAt));
                Click("Save and End Match Session");
                Click("Confirm Match Save");
                yield return null;
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(directory);
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                yield return null;
                Click("Match Save Browser");
                Click("Continue Slot 0");
                yield return null;
                encounter = command.ActiveEncounter;
                Assert.That(encounter.Installations.Count, Is.EqualTo(1));
                campfire = encounter.Installations.Single();
                Assert.That(campfire.EntityId, Is.EqualTo(campfireId));
                Assert.That(campfire.ExpiresAt - Time.timeAsDouble, Is.InRange(175, 180));
                member = command.SquadMembers[0];
                actor = member.GetComponent<Combatant>();
                Assert.That(member.Inventory.Count("campfire"), Is.Zero);
                Assert.That(member.Inventory.At(0).InstanceId, Is.EqualTo(goggles.InstanceId));
                Assert.That(actor.SightRange(150), Is.EqualTo(nightSight + 100));
                Assert.That(actor.AttackProfile.CriticalChance, Is.EqualTo(baseCritical + .10).Within(.00001));
                Assert.That(encounter.CampfireRecoveryAt(member.transform.position, Time.timeAsDouble), Is.EqualTo(1.5));
                Assert.That(member.Inventory.Drop(0, 1), Is.Not.Null);
                Assert.That(actor.SightRange(150), Is.EqualTo(nightSight + 100), "One passive copy still remains.");
                Assert.That(member.Inventory.Drop(1, 1), Is.Not.Null);
                Assert.That(actor.SightRange(150), Is.EqualTo(nightSight));
                Assert.That(actor.AttackProfile.CriticalChance, Is.EqualTo(baseCritical).Within(.00001));
            }
            finally
            {
                Time.timeScale = scale;
                if (command?.PlayerSaves?.List(MatchSaveType.Manual, out var slots) == CheckpointStatus.Ok)
                    foreach (var slot in slots) command.PlayerSaves.Delete(MatchSaveType.Manual, slot.Id);
            }
        }

        [UnityTest]
        public IEnumerator ContinueUsesExistingRecoveryRatesAfterBalanceChanges()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-RecoveryTuning-" + Guid.NewGuid().ToString("N"));
            var kit = EquipmentContent.Find("gear.medical");
            float kitRate = kit.Magnitude, kitDuration = kit.Duration;
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
            var magnitudeField = typeof(ItemDefinition).GetField("<Magnitude>k__BackingField", fields);
            var durationField = typeof(ItemDefinition).GetField("<Duration>k__BackingField", fields);
            var layoutField = typeof(UnitCommand).GetField("mapPreview", fields);
            var profile = new TraitProfile();
            float priorScale = Time.timeScale;
            Map01Layout initial = null, updated = null;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                initial = Object.Instantiate((Map01Layout)layoutField.GetValue(command));
                initial.facilityRecovery.campfire = new FacilityRecoverySettings.Rule(60, 1.5f);
                layoutField.SetValue(command, initial);
                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 2), Is.True);
                yield return null;
                var encounter = command.ActiveEncounter;
                Assert.That(Map01Probe.SetEnvironmentFixture(encounter, false, WeatherKind.Snow), Is.True);
                var pad = Map01Probe.CampfirePad;
                var fire = Map01Probe.PlaceCampfireFixture(command, pad);
                Assert.That(fire, Is.Not.Null);
                var slotItem = new ItemInstance(kit);
                var member = command.SquadMembers[0];
                Assert.That(member.Inventory.TryStore(slotItem), Is.True);
                var actor = member.GetComponent<Combatant>();
                Assert.That(actor.TryUseReusableContent(slotItem, Time.timeAsDouble), Is.True);
                Time.timeScale = 0;

                Assert.That(encounter.CaptureCheckpoint(out var saved), Is.EqualTo(CheckpointStatus.Ok));
                var site = saved.entities.installations.Single();
                var savedEffect = saved.squad.members[0].effects.Single(value => value.id == "item:Medical");
                Assert.That((site.resources.recoveryRadius, site.resources.recoveryRate), Is.EqualTo((60f, 1.5f)));
                Assert.That((savedEffect.recoveryDuration, savedEffect.magnitude), Is.EqualTo(((double)kitDuration, kitRate)));
                site.resources.recoveryRate = -1;
                Assert.That(site.Valid, Is.False);
                site.resources.recoveryRate = 1.5f;
                var invalid = savedEffect;
                invalid.recoveryDuration = invalid.remaining / 2;
                Assert.That(invalid.Valid, Is.False);

                initial.facilityRecovery.campfire = new FacilityRecoverySettings.Rule(30, 4);
                magnitudeField.SetValue(kit, 5f);
                durationField.SetValue(kit, 10f);
                Assert.That(encounter.CampfireRecoveryAt(pad + Vector3.right * 45, Time.timeAsDouble), Is.EqualTo(1.5));
                saved.kind = MapMatchCheckpoint.PlayerKind;
                saved.slotName = "Active recovery";
                var store = new MatchCheckpointStore(Path.Combine(folder, "Manual"));
                Assert.That(store.Write(Guid.NewGuid().ToString("N"), saved), Is.EqualTo(CheckpointStatus.Ok));

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                updated = Object.Instantiate((Map01Layout)layoutField.GetValue(command));
                updated.facilityRecovery.campfire = new FacilityRecoverySettings.Rule(30, 4);
                layoutField.SetValue(command, updated);
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                yield return null;
                Click("Match Save Browser");
                Click("Continue Slot 0");
                Time.timeScale = 0;
                var resumed = command.ActiveEncounter;
                Assert.That(resumed.RunId, Is.EqualTo(saved.runId));
                var restored = resumed.Installations.Single();
                Assert.That((restored.EntityId.ToString("N"), restored.Owner.UnitId), Is.EqualTo((site.id, site.owner)));
                Assert.That(restored.ExpiresAt - Time.timeAsDouble, Is.EqualTo(site.remaining).Within(.01));
                Assert.That(resumed.CampfireRecoveryAt(pad + Vector3.right * 45, Time.timeAsDouble), Is.EqualTo(1.5));
                actor = command.SquadMembers[0].GetComponent<Combatant>();
                var recovery = actor.ReadItemEffect(ItemEffect.Medical, Time.timeAsDouble);
                Assert.That(recovery.Bonus, Is.EqualTo(kitRate));
                Assert.That(recovery.Remaining, Is.EqualTo(savedEffect.remaining).Within(.01));
                Assert.That(resumed.CaptureCheckpoint(out var roundTrip), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(roundTrip.squad.members[0].effects.Single(value => value.id == "item:Medical").recoveryDuration,
                    Is.EqualTo(kitDuration));

                var newActor = command.SquadMembers[1].GetComponent<Combatant>();
                Assert.That(newActor.TryUseReusableContent(new ItemInstance(kit), Time.timeAsDouble), Is.True);
                Assert.That(newActor.ReadItemEffect(ItemEffect.Medical, Time.timeAsDouble), Is.EqualTo((5f, 10d)));
                restored.Remove();
                Time.timeScale = 1;
                yield return null;
                var fresh = Map01Probe.PlaceCampfireFixture(command, pad);
                Assert.That(fresh, Is.Not.Null);
                Assert.That(fresh.RecoveryArea, Is.EqualTo((30f, 4f)));
                Assert.That(resumed.CampfireRecoveryAt(pad + Vector3.right * 45, Time.timeAsDouble), Is.Zero);
            }
            finally
            {
                magnitudeField.SetValue(kit, kitRate);
                durationField.SetValue(kit, kitDuration);
                if (initial != null) Object.Destroy(initial);
                if (updated != null) Object.Destroy(updated);
                Time.timeScale = priorScale;
                string manual = Path.Combine(folder, "Manual");
                if (Directory.Exists(manual))
                {
                    foreach (string file in Directory.GetFiles(manual)) File.Delete(file);
                    Directory.Delete(manual);
                }
                if (Directory.Exists(folder)) Directory.Delete(folder);
            }
        }

        private static void Click(string name)
        {
            var button = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(button, Is.Not.Null, name);
            Assert.That(button.interactable, Is.True, name);
            button.onClick.Invoke();
        }
    }
}
