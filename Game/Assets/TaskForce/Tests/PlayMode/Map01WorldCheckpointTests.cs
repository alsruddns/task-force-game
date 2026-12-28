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
