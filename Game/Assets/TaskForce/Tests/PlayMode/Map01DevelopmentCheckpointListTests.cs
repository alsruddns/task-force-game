using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentCheckpointListTests
    {
        [UnityTest]
        public IEnumerator EarlierFilePreservesShieldCurrentAndRejectsUnlearnedSupportRanks()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            string folder = Path.Combine(Path.GetTempPath(), "tf-qa16-resource-compat-" + Guid.NewGuid().ToString("N"));
            var store = new DevelopmentTrainingStore(folder);
            var panel = command.OpenDevelopmentRoster();
            try
            {
                Assert.That(panel.Roster.Add("designated-marksman"), Is.EqualTo(FormationIssue.None));
                var marksman = panel.Roster.Selected;
                Assert.That(panel.Roster.Add("advanced-weapons-specialist"), Is.EqualTo(FormationIssue.None));
                var energy = panel.Roster.Selected;
                Assert.That(panel.Roster.SetDevelopmentTrait(energy, 0, CommonTrait.Escape), Is.True);
                marksman.Progression.AwardExperience(1000);
                energy.Progression.AwardExperience(1000);
                Assert.That(marksman.Invest(GrowthSkill.E), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(energy.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(energy.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(panel.TryStartTraining(), Is.True);
                Assert.That(marksman.UseSkill(GrowthSkill.E), Is.EqualTo(SkillResult.Applied));
                energy.Inventory.Unequip(UnitInventory.ArmorSlot);
                var captured = command.CaptureDevelopmentCheckpoint();
                captured.Members[1].ArmorShield = null;
                captured.Members[1].ShieldCapacityExercise = 33;

                string current = store.Export(captured);
                Assert.That(current, Is.Not.Null);
                var bytes = File.ReadAllBytes(Path.Combine(folder, current + ".qa16"));
                var earlier = XElement.Parse(Encoding.UTF8.GetString(bytes, 32, bytes.Length - 32));
                string[] laterFields = { "ShieldCapacityExercise", "DevelopmentTraits", "CompletedExplorationObjectives" };
                earlier.Descendants().Where(element => laterFields.Contains(element.Name.LocalName)).Remove();
                string earlierId = Guid.NewGuid().ToString("N");
                string earlierPath = Path.Combine(folder, earlierId + ".qa16");
                byte[] earlierBytes = WithChecksum(earlier);
                File.WriteAllBytes(earlierPath, earlierBytes);

                Assert.That(panel.ImportTrainingCheckpoint(store, earlierId), Is.True);
                var restored = command.CaptureDevelopmentCheckpoint();
                Assert.That(command.DevelopmentSkillMember.ArmorShield, Is.Zero);
                Assert.That(command.DevelopmentSkillMember.DevelopmentTraitAt(0), Is.EqualTo(CommonTrait.None));
                Assert.That(restored.CompletedExplorationObjectives, Is.Empty);
                Assert.That(restored.Members[0].Support.focusRemaining, Is.EqualTo(captured.Members[0].Support.focusRemaining));
                Assert.That(restored.Members[0].Support.progress.total, Is.EqualTo(captured.Members[0].Support.progress.total));
                Assert.That(restored.Members[1].Support.health, Is.EqualTo(captured.Members[1].Support.health));
                Assert.That(restored.Members[1].Support.energy, Is.EqualTo(captured.Members[1].Support.energy));
                Assert.That(File.ReadAllBytes(earlierPath), Is.EqualTo(earlierBytes));

                var invalid = store.Import(current);
                invalid.Members[0].Support.focusRank = 2;
                Assert.That(panel.ImportTrainingCheckpoint(store, store.Export(invalid)), Is.False);
                invalid = store.Import(current);
                invalid.Members[0].ShieldCapacityExercise = 1;
                Assert.That(panel.ImportTrainingCheckpoint(store, store.Export(invalid)), Is.False);
                invalid = store.Import(current);
                invalid.Members[0].Id = invalid.Members[1].Id;
                Assert.That(panel.ImportTrainingCheckpoint(store, store.Export(invalid)), Is.False);
                Assert.That(command.DevelopmentSkillMember.ArmorShield, Is.Zero);
                Assert.That(command.DevelopmentSkillMember.Energy, Is.EqualTo(restored.Members[1].Support.energy));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
                if (Directory.Exists(folder))
                {
                    foreach (string file in Directory.GetFiles(folder)) File.Delete(file);
                    Directory.Delete(folder);
                }
            }
        }

        [UnityTest]
        public IEnumerator RosterListsCurrentLegacyAndRejectedFilesWithoutRewritingAnySnapshot()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            string folder = Path.Combine(Path.GetTempPath(), "tf-qa16-list-" + Guid.NewGuid().ToString("N"));
            var store = new DevelopmentTrainingStore(folder);
            var panel = command.OpenDevelopmentRoster();
            try
            {
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                panel.Roster.Formation.TeamName = "QA16 archive";
                Assert.That(panel.TryStartTraining(), Is.True);
                var member = command.DevelopmentSkillMember;
                member.Progression.AwardExperience(1000);
                Assert.That(member.Invest(GrowthSkill.Q), Is.EqualTo(InvestmentResult.Applied));
                panel.Roster.Advance(87.125);
                member.ApplyWeatherExposure(10, 12);
                Assert.That(command.PlaceDevelopmentSilenceMarker(), Is.True);
                var captured = command.CaptureDevelopmentCheckpoint();

                string current = panel.ExportTrainingCheckpoint(store);
                Assert.That(current, Is.Not.Null);
                string PathFor(string id) => Path.Combine(folder, id + ".qa16");
                byte[] currentBytes = File.ReadAllBytes(PathFor(current));
                var xml = XElement.Parse(Encoding.UTF8.GetString(currentBytes, 32, currentBytes.Length - 32));
                var legacy = new XElement(xml);
                legacy.Descendants().Single(element => element.Name.LocalName == "Silence").Remove();
                string earlier = Write(WithChecksum(legacy));
                var unsupported = new XElement(xml);
                unsupported.Elements().Single(element => element.Name.LocalName == "Kind").Value = "qa16-training:99";
                string future = Write(WithChecksum(unsupported));
                var corrupt = currentBytes.ToArray();
                corrupt[^1] ^= 1;
                string damaged = Write(corrupt);
                var invalid = store.Import(current);
                invalid.Environment.Silence.center = new Vector3(100000, 0, 100000);
                string invalidId = store.Export(invalid);
                File.WriteAllText(Path.Combine(folder, Guid.NewGuid().ToString("N") + ".pending"), "incomplete");
                DateTime modified = new(2026, 12, 30, 8, 0, 0, DateTimeKind.Utc);
                File.SetLastWriteTimeUtc(PathFor(current), modified);
                var before = Directory.GetFiles(folder).ToDictionary(path => path, File.ReadAllBytes);

                command.EndDevelopmentTraining();
                var entries = panel.RefreshTrainingCheckpointFiles(store).ToDictionary(row => row.Id);
                Assert.That(entries.Count, Is.EqualTo(5));
                Assert.That(entries[current].Status, Is.EqualTo(DevelopmentCheckpointFileStatus.Ready));
                Assert.That(entries[current].ModifiedUtc, Is.EqualTo(modified));
                Assert.That(entries[earlier].Status, Is.EqualTo(DevelopmentCheckpointFileStatus.Ready));
                Assert.That(entries[earlier].Team, Is.EqualTo("QA16 archive"));
                Assert.That(entries[earlier].Members, Is.EqualTo(1));
                Assert.That(entries[earlier].Elapsed, Is.EqualTo(captured.Environment.Weather.elapsed));
                Assert.That(entries[future].Status, Is.EqualTo(DevelopmentCheckpointFileStatus.Unsupported));
                Assert.That(entries[damaged].Status, Is.EqualTo(DevelopmentCheckpointFileStatus.Invalid));
                Assert.That(entries[invalidId].Status, Is.EqualTo(DevelopmentCheckpointFileStatus.Invalid));
                Assert.That(command.DevelopmentTrainingActive, Is.False);
                Assert.That(panel.SelectTrainingCheckpointFile(future), Is.False);
                Assert.That(panel.SelectTrainingCheckpointFile(damaged), Is.False);

                Assert.That(panel.SelectTrainingCheckpointFile(earlier), Is.True);
                Assert.That(panel.ResumeSelectedTrainingCheckpoint(store), Is.True);
                var actual = command.CaptureDevelopmentCheckpoint();
                Assert.That(actual.Environment.Silence.active, Is.False);
                Assert.That(actual.Environment.World.cycleSeconds, Is.EqualTo(captured.Environment.World.cycleSeconds));
                Assert.That(actual.Environment.Weather.elapsed, Is.EqualTo(captured.Environment.Weather.elapsed));
                Assert.That(actual.Members[0].Logistics.Health, Is.EqualTo(captured.Members[0].Logistics.Health));
                Assert.That(actual.Members[0].Logistics.Energy, Is.EqualTo(captured.Members[0].Logistics.Energy));
                Assert.That(command.DevelopmentSkillMember.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(1));

                Assert.That(panel.SelectTrainingCheckpointFile(current), Is.True);
                Assert.That(panel.ResumeSelectedTrainingCheckpoint(store), Is.True);
                Assert.That(command.DevelopmentSkillMember.NewSkillsSuppressed, Is.True);
                Assert.That(Directory.GetFiles(folder), Is.EquivalentTo(before.Keys));
                foreach (var original in before)
                    Assert.That(File.ReadAllBytes(original.Key), Is.EqualTo(original.Value));

                string Write(byte[] bytes)
                {
                    string id = Guid.NewGuid().ToString("N");
                    File.WriteAllBytes(PathFor(id), bytes);
                    return id;
                }
            }
            finally
            {
                Object.Destroy(panel);
                if (Directory.Exists(folder))
                {
                    foreach (string file in Directory.GetFiles(folder)) File.Delete(file);
                    Directory.Delete(folder);
                }
            }
            yield return null;
        }

        private static byte[] WithChecksum(XElement xml)
        {
            byte[] payload = Encoding.UTF8.GetBytes(xml.ToString(SaveOptions.DisableFormatting));
            using var sha = SHA256.Create();
            return sha.ComputeHash(payload).Concat(payload).ToArray();
        }
    }
}
