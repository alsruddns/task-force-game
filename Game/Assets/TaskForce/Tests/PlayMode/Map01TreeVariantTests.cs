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
    public sealed class Map01TreeVariantTests
    {
        private const string Id = "44e57c11dc794aa19e59b6664277804c";
        private static readonly Vector3 Position = new(-1046, 0, -1200);
        private static readonly FieldInfo LayoutField =
            typeof(UnitCommand).GetField("mapPreview", BindingFlags.Instance | BindingFlags.NonPublic);

        [UnityTest]
        public IEnumerator ContinueRestoresAuthoredTreeWithoutRerolling()
        {
            var profile = new TraitProfile();
            float beforeScale = Time.timeScale;
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-TreeVariants-" + Guid.NewGuid().ToString("N"));
            Map01Layout originalRunLayout = null, resumeLayout = null;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                var site = MakeSite();
                originalRunLayout = Configure(command);
                Assert.That(originalRunLayout.infectedTreePercent, Is.EqualTo(10));
                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
                Time.timeScale = 0;
                yield return null;

                var encounter = command.ActiveEncounter;
                Assert.That(encounter.Actors.Any(actor => actor.Monster?.Id == "infected-tree"), Is.False);
                Assert.That(encounter.CaptureCheckpoint(out var sample), Is.EqualTo(CheckpointStatus.Ok));
                var random = new System.Random(sample.matchSeed ^ 0x5415fe);
                var expected = random.NextDouble() < .10 ? TreeVariant.Infected : TreeVariant.Normal;
                Assert.That(site.normalVisual.enabled, Is.EqualTo(expected == TreeVariant.Normal));
                Assert.That(site.infectedVisual.enabled, Is.EqualTo(expected == TreeVariant.Infected));
                var rows = sample.entities.treeVariants;
                Assert.That(rows.Length, Is.EqualTo(1));
                Assert.That((rows[0].id, rows[0].position, rows[0].variant),
                    Is.EqualTo((Id, Position, expected)));
                sample.entities.treeVariants = null;
                Assert.That(encounter.PreviewCheckpoint(JsonUtility.FromJson<MapMatchCheckpoint>(JsonUtility.ToJson(sample)), out _), Is.EqualTo(CheckpointStatus.Ok));
                sample.entities.treeVariants = rows;
                rows[0].position += Vector3.right;
                Assert.That(encounter.PreviewCheckpoint(sample, out _), Is.EqualTo(CheckpointStatus.Corrupt));
                rows[0].position = Position;
                sample.entities.treeVariants = new[] { rows[0], rows[0] };
                Assert.That(sample.Validate(), Is.EqualTo(CheckpointStatus.Corrupt));

                string run = encounter.RunId;
                Time.timeScale = 1;
                Click("Pause Match");
                Click("Save and End Match Session");
                GameObject.Find("Match Slot Name").GetComponent<InputField>().text = "Tree fixture";
                Click("Confirm Match Save");
                yield return null;
                yield return null;

                command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                resumeLayout = Configure(command, expected == TreeVariant.Infected ? 0 : 100);
                site = MakeSite();
                yield return null;
                Click("Match Save Browser");
                Click("Continue Slot 0");
                Assert.That(command.ActiveEncounter.RunId, Is.EqualTo(run));
                Assert.That(site.normalVisual.enabled, Is.EqualTo(expected == TreeVariant.Normal));
                Assert.That(site.infectedVisual.enabled, Is.EqualTo(expected == TreeVariant.Infected));
                Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var restored), Is.EqualTo(CheckpointStatus.Ok));
                var restoredSite = restored.entities.treeVariants.Single();
                Assert.That((restoredSite.id, restoredSite.position, restoredSite.variant),
                    Is.EqualTo((Id, Position, expected)));
                Assert.That(Object.FindObjectsByType<TreeVariantSite>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            }
            finally
            {
                Time.timeScale = beforeScale;
                if (originalRunLayout != null) Object.Destroy(originalRunLayout);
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

        [UnityTest]
        public IEnumerator UnconfiguredLayoutLeavesAuthoredVisualAndRecordsNoVariant()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var layout = (Map01Layout)LayoutField.GetValue(command);
            Assert.That(layout.enableTreeVariants, Is.False);
            Assert.That(layout.infectedTreePercent, Is.EqualTo(10));
            Assert.That(Object.FindObjectsByType<TreeVariantSite>(FindObjectsInactive.Include, FindObjectsSortMode.None), Is.Empty);
            var site = MakeSite();
            Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 1), Is.True);
            Assert.That(site.normalVisual.enabled, Is.True);
            Assert.That(site.infectedVisual.enabled, Is.False);
            Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var checkpoint), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(checkpoint.entities.treeVariants, Is.Null);
        }

        private static Map01Layout Configure(UnitCommand command, float? percent = null)
        {
            var layout = Object.Instantiate((Map01Layout)LayoutField.GetValue(command));
            layout.enableTreeVariants = true;
            if (percent.HasValue) layout.infectedTreePercent = percent.Value;
            LayoutField.SetValue(command, layout);
            return layout;
        }

        private static TreeVariantSite MakeSite()
        {
            var root = new GameObject("Tree variant fixture");
            root.transform.position = Position;
            var site = root.AddComponent<TreeVariantSite>();
            site.siteId = Id;
            site.normalVisual = ChildVisual("Normal placeholder");
            site.infectedVisual = ChildVisual("Infected placeholder");
            site.infectedVisual.enabled = false;
            return site;

            Renderer ChildVisual(string name)
            {
                var child = new GameObject(name, typeof(MeshRenderer));
                child.transform.SetParent(root.transform, false);
                return child.GetComponent<MeshRenderer>();
            }
        }

        private static void Click(string name)
        {
            var button = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(button, Is.Not.Null, name);
            button.onClick.Invoke();
        }
    }
}
