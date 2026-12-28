using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01CheckpointTests
    {
        [UnityTest]
        public IEnumerator ActualMapSystemsRoundTripWithoutRunningTheSavedMatchOrPayingTwice()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            var profile = new TraitProfile();
            command.ProbeProfile = profile;
            string regular = PlayerPrefs.GetString(TraitProfile.SaveKey);
            GameObject.Find("Use default squad").GetComponent<Button>().onClick.Invoke();
            yield return null;

            var encounter = command.ActiveEncounter;
            var layout = Resources.FindObjectsOfTypeAll<Map01Layout>()[0];
            string id = Guid.NewGuid().ToString("N");
            string path = Path.Combine(Path.GetTempPath(), "TaskForce-Play-" + id);
            try
            {
                var store = new MatchCheckpointStore(path);
                Assert.That(Map01Probe.PrepareCheckpointFixture(encounter, layout), Is.True);
                Assert.That(encounter.CaptureCheckpoint(out var saved), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(store.Write(id, saved), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(store.Read(id, out var loaded), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(Map01Probe.CheckpointPreviewMatches(encounter, loaded), Is.True);
                Assert.That(encounter.Settlement, Is.Null);
                Assert.That(profile.MatchHistoryCount, Is.Zero);

                encounter.SquadCombatants[0].ReceiveDirectHealthDamage(3);
                Assert.That(encounter.CaptureCheckpoint(out var changed), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(MatchStatistics.Read(changed.statistics).members[0].received.hp, Is.EqualTo(10));
                Assert.That(MatchStatistics.Read(loaded.statistics).members[0].received.hp, Is.EqualTo(7));
                loaded.evacuation.siteId = "invalid";
                Assert.That(encounter.PreviewCheckpoint(loaded, out _), Is.EqualTo(CheckpointStatus.Corrupt));

                encounter.Evacuation.Advance(900);
                encounter.ResolveMapEvacuation();
                Assert.That(encounter.CaptureCheckpoint(out _), Is.EqualTo(CheckpointStatus.Ended));
                Assert.That(encounter.Settlement.match.runId, Is.EqualTo(saved.runId));
                var reloaded = TraitProfile.Decode(profile.Encode());
                Assert.That(reloaded.Settle(encounter.Settlement.match), Is.SameAs(reloaded.MatchFromNewest(0)));
                Assert.That(reloaded.MatchHistoryCount, Is.EqualTo(1));
                Assert.That(PlayerPrefs.GetString(TraitProfile.SaveKey), Is.EqualTo(regular));
            }
            finally
            {
                if (Directory.Exists(path))
                {
                    foreach (string file in Directory.GetFiles(path)) File.Delete(file);
                    Directory.Delete(path);
                }
            }
        }
    }
}
