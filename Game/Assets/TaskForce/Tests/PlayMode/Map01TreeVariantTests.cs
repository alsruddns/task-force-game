using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01TreeVariantTests
    {
        private const string Id = "6347a4a4a7394a1f860bc7bd55e39530";
        private static readonly Vector3 Position = new(-1040, 0, 770);
        private static readonly FieldInfo LayoutField =
            typeof(UnitCommand).GetField("mapPreview", BindingFlags.Instance | BindingFlags.NonPublic);

        [UnityTest]
        public IEnumerator ContinueRestoresProductionTreeWithoutRerolling([Values(false, true)] bool withoutTreeRecord)
        {
            var profile = new TraitProfile();
            float beforeScale = Time.timeScale;
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-TreeVariants-" + Guid.NewGuid().ToString("N"));
            Map01Layout initialLayout = null, resumeLayout = null;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                var site = RegisteredSite();
                var layout = (Map01Layout)LayoutField.GetValue(command);
                Assert.That(layout.enableTreeVariants, Is.True);
                Assert.That(layout.infectedTreePercent, Is.EqualTo(10));
                var authoredPath = PathAcrossRegisteredTree();
                if (withoutTreeRecord)
                {
                    initialLayout = Configure(command, 10);
                    initialLayout.enableTreeVariants = false;
                }

                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
                Time.timeScale = 0;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.Actors.Any(actor => actor.Monster?.Id == "infected-tree"), Is.False);
                Assert.That(encounter.CaptureCheckpoint(out var sample), Is.EqualTo(CheckpointStatus.Ok));
                var random = new System.Random(sample.matchSeed ^ 0x5415fe);
                var rolled = random.NextDouble() < .10 ? TreeVariant.Infected : TreeVariant.Normal;
                var expected = withoutTreeRecord ? TreeVariant.Normal : rolled;
                TestContext.WriteLine($"Seed {sample.matchSeed}, registered tree {expected}, legacy fixture {withoutTreeRecord}");
                Assert.That(PathAcrossRegisteredTree(), Is.EqualTo(authoredPath));
                Assert.That(site.normalVisual.enabled, Is.EqualTo(expected == TreeVariant.Normal));
                Assert.That(site.infectedVisual.enabled, Is.EqualTo(expected == TreeVariant.Infected));
                var rows = sample.entities.treeVariants;
                AssertTreeCheckpoint(rows, withoutTreeRecord, expected);
                if (!withoutTreeRecord)
                {
                    rows[0].position += Vector3.right;
                    Assert.That(encounter.PreviewCheckpoint(sample, out _), Is.EqualTo(CheckpointStatus.Corrupt));
                    rows[0].position = Position;
                    sample.entities.treeVariants = new[] { rows[0], rows[0] };
                    Assert.That(sample.Validate(), Is.EqualTo(CheckpointStatus.Corrupt));
                }

                string run = encounter.RunId;
                Time.timeScale = 1;
                Click("Pause Match");
                Click("Save and End Match Session");
                GameObject.Find("Match Slot Name").GetComponent<InputField>().text = "Decorative tree";
                Click("Confirm Match Save");
                yield return null;
                yield return null;

                command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                resumeLayout = Configure(command, expected == TreeVariant.Infected ? 0 : 100);
                site = RegisteredSite();
                yield return null;
                Click("Match Save Browser");
                Click("Continue Slot 0");
                Assert.That(command.ActiveEncounter.RunId, Is.EqualTo(run));
                Assert.That(site.normalVisual.enabled, Is.EqualTo(expected == TreeVariant.Normal));
                Assert.That(site.infectedVisual.enabled, Is.EqualTo(expected == TreeVariant.Infected));
                Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var restored), Is.EqualTo(CheckpointStatus.Ok));
                AssertTreeCheckpoint(restored.entities.treeVariants, withoutTreeRecord, expected);
                Assert.That(PathAcrossRegisteredTree(), Is.EqualTo(authoredPath));
                Assert.That(Object.FindObjectsByType<TreeVariantSite>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            }
            finally
            {
                Time.timeScale = beforeScale;
                if (initialLayout != null) Object.Destroy(initialLayout);
                if (resumeLayout != null) Object.Destroy(resumeLayout);
                if (Directory.Exists(folder))
                {
                    foreach (string directory in Directory.GetDirectories(folder))
                    {
                        foreach (string file in Directory.GetFiles(directory)) File.Delete(file);
                        Directory.Delete(directory);
                    }
                    Directory.Delete(folder);
                }
            }
        }

        private static void AssertTreeCheckpoint(TreeVariantCheckpoint[] rows, bool withoutTreeRecord, TreeVariant expected)
        {
            if (withoutTreeRecord)
            {
                Assert.That(rows, Is.Null.Or.Empty);
                return;
            }

            var row = rows.Single();
            Assert.That((row.id, row.position, row.variant), Is.EqualTo((Id, Position, expected)));
        }

        private static Vector3[] PathAcrossRegisteredTree()
        {
            Assert.That(MapRoute.TryGround(MapRoute.Flat(Position) - Vector2.right * 5, out var start), Is.True);
            Assert.That(MapRoute.TryGround(MapRoute.Flat(Position) + Vector2.right * 5, out var end), Is.True);
            var path = new NavMeshPath();
            Assert.That(NavMesh.CalculatePath(start, end, NavMesh.AllAreas, path), Is.True);
            Assert.That(path.status, Is.EqualTo(NavMeshPathStatus.PathComplete));
            Assert.That(NavMesh.Raycast(start, end, out _, NavMesh.AllAreas), Is.False);
            return path.corners;
        }

        [UnityTest]
        public IEnumerator ZeroPercentShowsNormalTree() => VerifyForcedAppearance(0, TreeVariant.Normal);

        [UnityTest]
        public IEnumerator HundredPercentShowsInfectedTree() => VerifyForcedAppearance(100, TreeVariant.Infected);

        private static IEnumerator VerifyForcedAppearance(float percent, TreeVariant expected)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var site = RegisteredSite();
            var layout = Configure(command, percent);
            try
            {
                Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 1), Is.True);
                Assert.That(site.normalVisual.enabled, Is.EqualTo(expected == TreeVariant.Normal));
                Assert.That(site.infectedVisual.enabled, Is.EqualTo(expected == TreeVariant.Infected));
                Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var snapshot), Is.EqualTo(CheckpointStatus.Ok));
                Assert.That(snapshot.entities.treeVariants.Single().variant, Is.EqualTo(expected));
            }
            finally { Object.Destroy(layout); }
        }

        private static Map01Layout Configure(UnitCommand command, float percent)
        {
            var layout = Object.Instantiate((Map01Layout)LayoutField.GetValue(command));
            layout.infectedTreePercent = percent;
            LayoutField.SetValue(command, layout);
            return layout;
        }

        private static TreeVariantSite RegisteredSite()
        {
            var site = Object.FindObjectsByType<TreeVariantSite>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single();
            Assert.That(site.siteId, Is.EqualTo(Id));
            Assert.That(site.transform.position, Is.EqualTo(Position));
            Assert.That(site.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(site.GetComponentsInChildren<UnityEngine.AI.NavMeshObstacle>(true), Is.Empty);
            return site;
        }

        private static void Click(string name)
        {
            var button = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(button, Is.Not.Null, name);
            button.onClick.Invoke();
        }
    }
}
