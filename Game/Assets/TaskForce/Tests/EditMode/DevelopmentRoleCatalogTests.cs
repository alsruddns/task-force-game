using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class DevelopmentRoleCatalogTests
    {
        [Test]
        public void PreReleaseRegistryResolvesAllTrainingBaselinesWithoutOpeningNormalFormation()
        {
            var normal = new FormationSettings
            {
                maxSquadSize = 8, maxNameLength = 32,
                roles = new[] { new FormationSettings.Role { id = "rifleman", label = "Rifleman", limit = 1 } }
            };
            var liveFormation = new SquadFormation(normal);
            var training = new DevelopmentRoster(normal, 100);
            Assert.That(training.Add("rifleman", 40), Is.EqualTo(FormationIssue.None));
            var expected = new (int Health, int Energy, float Move, bool FullyApproved)[]
            {
                (300, 250, 3f, true), (300, 220, 3f, false), (350, 180, 2.9f, false),
                (280, 280, 3f, false), (260, 250, 3.3f, false), (300, 250, 3f, true),
                (400, 250, 3.1f, true)
            };

            Assert.That(MatchCoreRules.PreReleaseRoles.Count, Is.EqualTo(expected.Length));
            for (int i = 0; i < expected.Length; i++)
            {
                var definition = MatchCoreRules.PreReleaseRoles[i];
                Assert.That(MatchCoreRules.FindPreReleaseRole(definition.Id), Is.SameAs(definition));
                Assert.That(definition.ApprovedBaseStats.HasValue, Is.EqualTo(expected[i].FullyApproved), definition.Id);
                Assert.That(liveFormation.TryAdd(definition.Id), Is.EqualTo(FormationIssue.UnknownRole));
                Assert.That(MatchCoreRules.HasRole(definition.Id), Is.False);
                Assert.That(training.Add(definition.Id, 41 + i), Is.EqualTo(FormationIssue.None));
                var member = training.Selected;
                Assert.That(member.Member.Id, Is.EqualTo(41 + i));
                Assert.That(member.Design, Is.SameAs(definition));
                Assert.That(member.MaximumHealth, Is.EqualTo(expected[i].Health));
                Assert.That(member.MaximumEnergy, Is.EqualTo(expected[i].Energy));
                Assert.That(member.Move, Is.EqualTo(expected[i].Move).Within(.00001));
            }

            Assert.That(MatchCoreRules.FindPreReleaseRole("rifleman"), Is.Null);
            Assert.That(MatchCoreRules.RoleCount, Is.EqualTo(9));
            Assert.That(training.Start(), Is.EqualTo(FormationIssue.None));
            Assert.That(training.Formation.Members.Count, Is.EqualTo(8));
            Assert.That(training.Formation.Leader.Id, Is.EqualTo(40));
        }

        [Test]
        public void SevenDevelopmentRolesRetainGrowthMetadataOutsidePlayableRegistry()
        {
            Assert.That(MatchCoreRules.RoleCount, Is.EqualTo(9));
            Assert.That(DevelopmentRoleCatalog.Roles.Count, Is.EqualTo(7));
            var roleIds = new HashSet<string>(StringComparer.Ordinal);
            var skillIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var role in DevelopmentRoleCatalog.Roles)
            {
                Assert.That(roleIds.Add(role.Id), Is.True);
                Assert.That(MatchCoreRules.HasRole(role.Id), Is.False);
                Assert.That(role.Korean, Is.Not.Empty);
                Assert.That(role.English, Is.Not.Empty);
                Assert.That(role.Training.Count, Is.EqualTo(4));
                foreach (var slot in Enum.GetValues(typeof(GrowthSkill)))
                {
                    var growth = (GrowthSkill)slot;
                    var skill = role.Skill(growth).Value;
                    Assert.That(skillIds.Add(skill.Id), Is.True);
                    Assert.That(skill.Korean, Is.Not.Empty);
                    Assert.That(SkillCatalog.Resolve(role.Id, growth, false), Is.Null);
                }
            }
            Assert.That(skillIds.Count, Is.EqualTo(35));
            Assert.That(DevelopmentRole.RankLimit, Is.EqualTo(4));
            Assert.That(DevelopmentRole.RequiredLevel(GrowthSkill.R, 1), Is.EqualTo(6));
            Assert.That(DevelopmentRole.RequiredLevel(GrowthSkill.R, 2), Is.EqualTo(11));
            Assert.That(DevelopmentRole.RequiredLevel(GrowthSkill.R, 3), Is.EqualTo(16));
            Assert.That(DevelopmentRole.RequiredLevel(GrowthSkill.R, 4), Is.EqualTo(20));
        }

        [Test]
        public void ApprovedBaseStatsAndTrainingStaySeparateFromSuggestions()
        {
            var roles = DevelopmentRoleCatalog.Roles;
            Assert.That(roles[0].ApprovedStats, Is.EqualTo(((int?)300, (int?)250, (float?)3f)));
            Assert.That(roles[1].ApprovedStats.Health, Is.Null);
            Assert.That(roles[1].SuggestedStats.Health, Is.EqualTo(300));
            Assert.That(roles[2].ApprovedStats.Health, Is.Null);
            Assert.That(roles[2].ApprovedStats.Move, Is.EqualTo(2.9f));
            Assert.That(roles[3].ApprovedStats.Energy, Is.Null);
            Assert.That(roles[4].Training[0].Approved, Is.False);
            Assert.That(roles[4].Training[1].Approved, Is.True);
            Assert.That(roles[5].ApprovedStats, Is.EqualTo(((int?)300, (int?)250, (float?)3f)));
            Assert.That(roles[5].Training[0].Approved, Is.False);
            Assert.That(roles[6].ApprovedStats, Is.EqualTo(((int?)400, (int?)250, (float?)3.1f)));
            Assert.That(roles[6].Training[0].Korean, Is.EqualTo("신경 안정화"));
        }
    }
}