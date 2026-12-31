using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01Qa21SourceRosterTests
    {
        [UnityTest]
        public IEnumerator ExpandedSourceRosterSpawnsAndRestoresApprovedOrdinaryState()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var qa16 = command.OpenDevelopmentRoster();
            Assert.That(qa16.Roster.Roles.Count, Is.EqualTo(16));
            Assert.That(qa16.Roster.Roles.Any(role => role.id == "mortar-specialist"), Is.False);
            Object.Destroy(qa16);
            yield return null;

            Assert.That(DevelopmentRosterPanel.Requested(new[] { "-tfQa21Source" }), Is.True);
            Assert.That(MatchCoreRules.RoleCount, Is.EqualTo(9));
            var panel = command.OpenDevelopmentRoster(expandedRoster: true);
            try
            {
                var expected = new (string Id, int Hp, int Mp, float Move, int Xp, string Item)[]
                {
                    ("mortar-specialist", 300, 250, 2.9f, 350, "primary.mortar-basic"),
                    ("grenadier", 300, 250, 3f, 250, "primary.grenade-launcher-basic"),
                    ("electronic-warfare-specialist", 250, 300, 3f, 350, "primary.rifle-light"),
                    ("uav-operator", 270, 280, 3f, 450, "primary.rifle-light"),
                    ("tank-crew", 330, 200, 2.9f, 500, "primary.rifle-light")
                };

                Assert.That(panel.Roster.Roles.Count, Is.EqualTo(21));
                Assert.That(panel.Roster.Roles.Where(role => !MatchCoreRules.HasRole(role.id)).Count(), Is.EqualTo(12));
                Assert.That(DevelopmentRoleCatalog.Roles.Count(role => role.Qa21SourceOnly), Is.EqualTo(5));
                Assert.That(expected.Sum(role => role.Xp), Is.EqualTo(1900));
                foreach (var entry in expected)
                    Assert.That(panel.Roster.Add(entry.Id), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);

                foreach (var (id, hp, mp, move, xp, item) in expected)
                {
                    var member = panel.Roster.StateFor(panel.Roster.Formation.Members.Single(member => member.RoleId == id));
                    Assert.That(member.Health, Is.EqualTo(hp));
                    Assert.That(member.Energy, Is.EqualTo(mp));
                    Assert.That(member.Move, Is.EqualTo(move).Within(0.0001));
                    Assert.That(member.StaminaCapacity, Is.EqualTo(100));
                    Assert.That(member.HealthRecovery, Is.EqualTo(0.5));
                    Assert.That(member.EnergyRecovery, Is.EqualTo(0.5));
                    Assert.That(member.Design.Resources.daySight, Is.EqualTo(200));
                    Assert.That(member.Design.Resources.defense, Is.EqualTo(5));
                    Assert.That(member.Design.Resources.criticalDefense, Is.Zero);
                    Assert.That(member.Design.ApprovedUnlockXp, Is.EqualTo(xp));
                    Assert.That(member.Design.ApprovedStartingItem.CatalogId, Is.EqualTo(item));
                    Assert.That(member.Inventory.At(UnitInventory.PrimarySlot), Is.Null);
                    Assert.That(member.Inventory.At(UnitInventory.ArmorSlot).Definition.Armor.Defense, Is.EqualTo(40));
                    Assert.That(member.ArmorShield, Is.EqualTo(40));
                    Assert.That(member.MaximumArmorShield, Is.EqualTo(40));
                    foreach (var slot in new[] { GrowthSkill.Q, GrowthSkill.W, GrowthSkill.E, GrowthSkill.R })
                        Assert.That(member.ReadSkill(slot).Action,
                            Is.EqualTo((id, slot) switch
                            {
                                ("uav-operator", GrowthSkill.E) => DevelopmentAction.SupplyScan,
                                ("uav-operator", GrowthSkill.W) => DevelopmentAction.UavSurvey,
                                ("uav-operator", GrowthSkill.Q) => DevelopmentAction.Passive,
                                ("mortar-specialist" or "grenadier", GrowthSkill.E) => DevelopmentAction.SourceBuff,
                                ("electronic-warfare-specialist", GrowthSkill.Q) => DevelopmentAction.Passive,
                                ("electronic-warfare-specialist", GrowthSkill.W) => DevelopmentAction.TrainingSignal,
                                ("electronic-warfare-specialist", GrowthSkill.E) => DevelopmentAction.ManaExercise,
                                ("tank-crew", GrowthSkill.W) => DevelopmentAction.TankSupportSummon,
                                ("tank-crew", GrowthSkill.E) => DevelopmentAction.TankSupportRepair,
                                _ => DevelopmentAction.Unavailable
                            }));
                }

                var selected = panel.Roster.Selected;
                selected.ApplyWeatherExposure(20, 10);
                selected.Advance(2);
                Assert.That(selected.Health, Is.EqualTo(311));
                Assert.That(selected.Energy, Is.EqualTo(191));
                Assert.That(selected.ReduceDevelopmentArmorShield(5), Is.True);
                selected.Progression.AwardExperience(3000);
                var skillPoints = selected.Progression.SkillPoints;
                Assert.That(selected.Invest(GrowthSkill.Q), Is.EqualTo(InvestmentResult.Inactive));
                Assert.That(selected.Progression.SkillPoints, Is.EqualTo(skillPoints));
                Assert.That(selected.Invest(GrowthAttribute.Health), Is.EqualTo(InvestmentResult.Applied));

                var saved = command.CaptureDevelopmentCheckpoint();
                Assert.That(saved.ExpandedRoster, Is.True);
                var decoded = DevelopmentTrainingStore.Decode(DevelopmentTrainingStore.Encode(saved));
                Assert.That(decoded, Is.Not.Null);
                decoded.ExpandedRoster = false;
                Assert.That(command.RestoreDevelopmentCheckpoint(decoded), Is.Null);
                decoded.ExpandedRoster = true;
                var restored = command.RestoreDevelopmentCheckpoint(decoded);
                Assert.That(restored, Is.Not.Null);
                var resumed = restored.StateFor(restored.Formation.Members.Single(member => member.RoleId == selected.Member.RoleId));
                Assert.That(resumed.Member.Id, Is.EqualTo(selected.Member.Id));
                Assert.That(resumed.Health, Is.EqualTo(selected.Health));
                Assert.That(resumed.Energy, Is.EqualTo(selected.Energy));
                Assert.That(resumed.ArmorShield, Is.EqualTo(35));
                Assert.That(resumed.Progression.AttributeRank(GrowthAttribute.Health), Is.EqualTo(1));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
                Time.timeScale = 1;
            }
        }
    }
}
