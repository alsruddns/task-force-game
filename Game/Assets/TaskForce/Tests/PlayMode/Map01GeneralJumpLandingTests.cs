using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01GeneralJumpLandingTests
    {
        [UnityTest]
        public IEnumerator ThreeMeterFloorsPreserveShieldAndSaveLandingOnce() => VerifyLanding(3, resume: true);

        [UnityTest]
        public IEnumerator FiveMeterFloorsApplyTheSamePenalty() => VerifyLanding(5, resume: false);

        private static IEnumerator VerifyLanding(int spacing, bool resume)
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-JumpLanding-" + Guid.NewGuid().ToString("N"));
            float previousScale = Time.timeScale;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                var profile = new TraitProfile();
                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
                var encounter = command.ActiveEncounter;
                var roaming = encounter.Roaming;
                for (int batch = 0; batch < 300 && roaming.Skipped < roaming.Planned; batch++)
                    roaming.Advance(.00001, _ => RoamingBlock.Terrain);
                Assert.That(roaming.Created, Is.Zero);
                Assert.That(roaming.Skipped, Is.EqualTo(roaming.Planned));
                yield return null;

                var actor = encounter.SquadCombatants[0];
                var ground = Tag(1, spacing);
                var second = Tag(2, spacing);
                var third = Tag(3, spacing);
                Assert.That(third.transform.position.y - ground.transform.position.y, Is.EqualTo(2 * spacing));
                double initialHp = actor.CurrentHealth;
                double shield = actor.Shield;
                float stamina = actor.InstallationOwner.Navigation.CheckpointStamina;
                Assert.That(shield, Is.Positive);
                Assert.That(GeneralJumpLanding.TryPrepare(actor, null, out _), Is.False);
                Assert.That(GeneralJumpLanding.TryPrepare(actor, new(ground.LogicalFloorTag, third.LogicalFloorTag), out _), Is.False);
                Assert.That(GeneralJumpLanding.TryPrepare(actor, new(second.LogicalFloorTag, ground.LogicalFloorTag), out var shortDrop), Is.True);
                Assert.That(shortDrop.TryComplete(() => throw new InvalidOperationException("No fracture roll for one floor.")), Is.True);
                Assert.That(actor.CurrentHealth, Is.EqualTo(initialHp));

                Assert.That(GeneralJumpLanding.TryPrepare(actor, new(third.LogicalFloorTag, ground.LogicalFloorTag), out var landing), Is.True);
                int rolls = 0;
                Assert.That(landing.TryComplete(() => { rolls++; return 39; }), Is.True);
                Assert.That(landing.TryComplete(() => { rolls++; return 0; }), Is.False);
                Assert.That(rolls, Is.EqualTo(1));
                Assert.That(actor.CurrentHealth, Is.EqualTo(initialHp - 100));
                Assert.That(actor.Shield, Is.EqualTo(shield));
                Assert.That(actor.InstallationOwner.Navigation.CheckpointStamina, Is.EqualTo(stamina));
                Assert.That(actor.HasInjury(Injury.LegFracture), Is.True);
                Object.DestroyImmediate(ground.gameObject);
                Object.DestroyImmediate(second.gameObject);
                Object.DestroyImmediate(third.gameObject);
                if (!resume) yield break;

                string run = encounter.RunId;
                Click("Pause Match");
                Click("Save and End Match Session");
                GameObject.Find("Match Slot Name").GetComponent<InputField>().text = "Landing once";
                Click("Confirm Match Save");
                yield return null;
                yield return null;

                command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                yield return null;
                Click("Match Save Browser");
                Click("Continue Slot 0");
                yield return null;
                yield return null;
                encounter = command.ActiveEncounter;
                actor = encounter.SquadCombatants[0];
                Assert.That(encounter.RunId, Is.EqualTo(run));
                Assert.That(actor.CurrentHealth, Is.EqualTo(initialHp - 100).Within(.5));
                Assert.That(actor.Shield, Is.EqualTo(shield));
                Assert.That(actor.HasInjury(Injury.LegFracture), Is.True);
                Assert.That(landing.TryComplete(), Is.False);
                Assert.That(encounter.CaptureCheckpoint(out var checkpoint), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(MatchStatistics.Read(checkpoint.statistics).members[0].received.hp, Is.EqualTo(100));
            }
            finally
            {
                Time.timeScale = previousScale;
                if (Directory.Exists(folder))
                {
                    foreach (var category in Directory.GetDirectories(folder))
                    {
                        foreach (var file in Directory.GetFiles(category)) File.Delete(file);
                        Directory.Delete(category);
                    }
                    Directory.Delete(folder);
                }
            }
        }

        private static MapFloorSurface Tag(int floor, int spacing)
        {
            var fixture = new GameObject("Landing floor fixture");
            fixture.transform.position = Vector3.up * ((floor - 1) * spacing);
            var surface = fixture.AddComponent<MapFloorSurface>();
            JsonUtility.FromJsonOverwrite("{\"floor\":" + floor + "}", surface);
            return surface;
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