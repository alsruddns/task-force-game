using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class DevelopmentRoleCatalogTests
    {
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