using System;
using System.Collections;
using System.IO;
using System.Linq;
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

        private static void Click(string name)
        {
            var button = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(button, Is.Not.Null, name);
            Assert.That(button.interactable, Is.True, name);
            button.onClick.Invoke();
        }
    }
}
