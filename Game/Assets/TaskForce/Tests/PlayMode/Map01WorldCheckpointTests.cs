using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01WorldCheckpointTests
    {
        [UnityTest]
        public IEnumerator ContinueLoadsLegacyMonsterHealthWithoutChangingIdentity()
        {
            const string definitionId = "infected-standard";
            const double oldMaximum = 200;
            const double savedHealth = 137;
            var origin = new Vector3(-1050, 0, -1200);
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-LegacyMonster-" + Guid.NewGuid().ToString("N"));
            float priorScale = Time.timeScale;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                var profile = new TraitProfile();
                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
                Time.timeScale = 0;
                var encounter = command.ActiveEncounter;
                var actor = encounter.SpawnMonster(origin, definitionId);
                Assert.That(actor, Is.Not.Null);
                Assert.That(actor.CurrentHealth, Is.EqualTo(400));
                Assert.That(actor.Monster.MovementStat, Is.EqualTo(2.8f));
                Assert.That(actor.SizeTypeId, Is.EqualTo(CombatTypeId.Small));
                Assert.That(encounter.SpawnMonster(origin, "infected-tree"), Is.Null);
                Assert.That(encounter.SpawnMonster(origin, "infected-crow"), Is.Null);

                string entityId = actor.WorldEntityId.ToString("N");
                Assert.That(encounter.CaptureCheckpoint(out var saved), Is.EqualTo(CheckpointStatus.Ok));
                var row = saved.entities.monsters.Single(monster => monster.id == entityId);
                row.health = savedHealth;
                row.maximum = oldMaximum + 1;
                Assert.That(encounter.PreviewCheckpoint(saved, out _), Is.EqualTo(CheckpointStatus.Corrupt));
                row.maximum = oldMaximum;
                saved.kind = MapMatchCheckpoint.PlayerKind;
                saved.slotName = "Before monster definitions changed";
                string manual = Path.Combine(folder, "Manual");
                var store = new MatchCheckpointStore(manual);
                string slot = Guid.NewGuid().ToString("N");
                Assert.That(store.Write(slot, saved), Is.EqualTo(CheckpointStatus.Ok));

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                yield return null;
                GameObject.Find("Match Save Browser").GetComponent<Button>().onClick.Invoke();
                GameObject.Find("Continue Slot 0").GetComponent<Button>().onClick.Invoke();
                Time.timeScale = 0;
                yield return null;

                var resumed = command.ActiveEncounter;
                Assert.That(resumed.RunId, Is.EqualTo(saved.runId));
                var restored = resumed.Actors.Single(monster => monster.WorldEntityId.ToString("N") == entityId);
                Assert.That(restored.Monster.Id, Is.EqualTo(definitionId));
                Assert.That(restored.CurrentHealth, Is.EqualTo(savedHealth));
                Assert.That(restored.Maximum, Is.EqualTo(400));
                Assert.That(resumed.CaptureCheckpoint(out var recaptured), Is.EqualTo(CheckpointStatus.Ok));
                var updated = recaptured.entities.monsters.Single(monster => monster.id == entityId);
                Assert.That((updated.definition, updated.health, updated.maximum), Is.EqualTo((definitionId, savedHealth, 400d)));
                Assert.That(store.Read(slot, out var original), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(original.entities.monsters.Single(monster => monster.id == entityId).maximum, Is.EqualTo(oldMaximum));
            }
            finally
            {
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

        [UnityTest]
        public IEnumerator WorldRoundTripKeepsOnlyCurrentEntitiesAndDoesNotSpawnAgain()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            string regular = PlayerPrefs.GetString(TraitProfile.SaveKey);
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;
            var encounter = command.ActiveEncounter;
            var layout = Resources.FindObjectsOfTypeAll<Map01Layout>()[0];
            Assert.That(Map01Probe.PrepareWorldCheckpointFixture(command, layout), Is.True);
            Assert.That(encounter.CaptureCheckpoint(out var saved), Is.EqualTo(CheckpointStatus.Ok));
            string id = Guid.NewGuid().ToString("N");
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-WorldTest-" + id);
            try
            {
                var store = new MatchCheckpointStore(folder);
                Assert.That(store.Write(id, saved), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(store.Read(id, out var loaded), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(Map01Probe.WorldCheckpointMatches(encounter, loaded), Is.True);
                var squadItem = loaded.squad.members[0].inventory.slots[0].items[0];
                var drop = loaded.entities.supplies.First(row => row.source == SupplySource.Dropped);
                string originalId = drop.items[0].id;
                drop.items[0].id = squadItem.id;
                Assert.That(encounter.PreviewCheckpoint(loaded, out _), Is.EqualTo(CheckpointStatus.Corrupt));
                Assert.That(store.Write(id, loaded), Is.EqualTo(CheckpointStatus.Corrupt));
                Assert.That(store.Read(id, out var intact), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(intact.entities.supplies.First(row => row.id == drop.id).items[0].id, Is.EqualTo(originalId));
                Assert.That(Map01Probe.WorldCheckpointMatches(encounter, intact), Is.True);
                // Old diagnostics still read and never invent world objects.
                intact.includesWorld = false;
                intact.entities = null;
                Assert.That(encounter.PreviewCheckpoint(intact, out var older), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(older.Entities, Is.Null);
                Assert.That(PlayerPrefs.GetString(TraitProfile.SaveKey), Is.EqualTo(regular));
            }
            finally
            {
                if (Directory.Exists(folder))
                {
                    foreach (string file in Directory.GetFiles(folder)) File.Delete(file);
                    Directory.Delete(folder);
                }
            }
        }
    }
}
