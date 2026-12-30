using NUnit.Framework;
using TaskForce.Rts;

namespace TaskForce.Tests.EditMode
{
    public sealed class SquadFormationTests
    {
        [Test]
        public void PaidRoleUsesSharedWalletAndPersistsWithNamedRoster()
        {
            var engineer = new FormationSettings.Role
                { id = "engineer", label = "Engineer", limit = 2, defaultName = "Owen", unlockExperience = 250 };
            var setup = new FormationSettings { maxSquadSize = 8, maxNameLength = 32, roles = new[] { engineer } };
            var roster = new SquadFormation(setup) { TeamName = "Field team" };
            Assert.That(roster.TryAdd(engineer.id), Is.EqualTo(FormationIssue.None));
            Assert.That(roster.TryAdd(engineer.id), Is.EqualTo(FormationIssue.None));
            Assert.That(roster.TryAdd(engineer.id), Is.EqualTo(FormationIssue.RoleLimit));
            roster.SetLeader(roster.Members[1]);
            Assert.That(roster.Members[0].Name, Is.EqualTo("Owen"));
            Assert.That(roster.Members[1].Name, Is.EqualTo("Owen 2"));
            Assert.That(roster.Members[1].TryRename("Arden"), Is.True);
            Assert.That(roster.Members[1].TryRename("A\u0001B"), Is.False);
            var profile = new TraitProfile(300);
            Assert.That(roster.RolesAvailable(profile, setup), Is.False);
            Assert.That(new TraitProfile(249).TryPurchaseRole(engineer), Is.False);
            Assert.That(profile.TryPurchaseRole(engineer), Is.True);
            Assert.That(profile.TryPurchaseRole(engineer), Is.False);
            Assert.That(profile.ExactExperience, Is.EqualTo(50m));
            var reloaded = TraitProfile.Decode(profile.Encode());
            var preset = SquadGrowthPreset.Decode(SquadGrowthPreset.Encode(roster), setup, reloaded);
            Assert.That(preset.RolesAvailable(reloaded, setup), Is.True);
            Assert.That(preset.Leader.Name, Is.EqualTo("Arden"));
        }

        [Test]
        public void QaRolePreviewBypassesOnlyOwnershipAndLeavesProfileUnchanged()
        {
            var engineer = new FormationSettings.Role { id = "engineer", limit = 1, unlockExperience = 250 };
            var setup = new FormationSettings { maxSquadSize = 8, maxNameLength = 32, roles = new[] { engineer } };
            var roster = new SquadFormation(setup) { TeamName = "QA roster" };
            var profile = new TraitProfile(300);
            string before = profile.Encode();
            Assert.That(setup.FindRole(engineer.id), Is.SameAs(engineer));
            Assert.That(setup.FindRole("Engineer"), Is.Null);
            Assert.That(roster.TryAdd("Engineer"), Is.EqualTo(FormationIssue.UnknownRole));
            Assert.That(roster.TryAdd(engineer.id), Is.EqualTo(FormationIssue.None));
            Assert.That(roster.SetLeader(roster.Members[0]), Is.True);
            Assert.That(roster.RolesAvailable(profile, setup), Is.False);
            Assert.That(roster.RolesAvailable(profile, setup, qaRolePreview: true), Is.True);
            Assert.That(roster.TryAdd(engineer.id), Is.EqualTo(FormationIssue.RoleLimit));
            Assert.That(roster.RolesAvailable(profile, new FormationSettings { maxSquadSize = 0 }, qaRolePreview: true), Is.False);
            Assert.That(roster.RolesAvailable(profile, new FormationSettings { maxSquadSize = 8 }, qaRolePreview: true), Is.False);
            Assert.That(profile.Encode(), Is.EqualTo(before));
            Assert.That(roster.RolesAvailable(profile, setup), Is.False);
        }

        private SquadFormation roster;

        [SetUp]
        public void Setup()
        {
            roster = new SquadFormation(new FormationSettings
            {
                maxSquadSize = 3,
                maxNameLength = 8,
                roles = new[]
                {
                    new FormationSettings.Role { id = "rifle", limit = 2, baseRank = Rank.Enlisted },
                    new FormationSettings.Role { id = "medic", limit = 2 }
                }
            });
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("123456789")]
        [TestCase("Line\nfeed")]
        public void InvalidNamesPreventDeployment(string name)
        {
            roster.Add("rifle");
            roster.SetLeader(roster.Members[0]);
            roster.TeamName = name;
            Assert.That(roster.ValidationMessage(), Is.Not.Null);
        }

        [Test]
        public void CountsLeaderTowardRoleAndMapCapacity()
        {
            roster.TeamName = "Task";
            Assert.That(roster.ValidationMessage(), Does.Contain("Add"));
            Assert.That(roster.Add("unknown"), Does.Contain("Unknown"));
            Assert.That(roster.Add("rifle"), Is.Null);
            Assert.That(roster.SetLeader(roster.Members[0]), Is.True);
            Assert.That(roster.Add("rifle"), Is.Null);
            Assert.That(roster.Add("rifle"), Does.Contain("Role limit"));
            Assert.That(roster.Add("medic"), Is.Null);
            Assert.That(roster.Add("medic"), Does.Contain("Map capacity"));
            Assert.That(roster.Members, Has.Count.EqualTo(3));
            Assert.That(roster.ValidationMessage(), Is.Null);
        }

        [Test]
        public void ReassigningAndRemovingLeaderPreservesBaseRankAndRequiresSelectedLeader()
        {
            roster.TeamName = "Task";
            roster.Add("rifle");
            roster.Add("medic");
            var rifle = roster.Members[0];
            var medic = roster.Members[1];

            Assert.That(roster.SetLeader(null), Is.False);
            roster.SetLeader(rifle);
            Assert.That(rifle.BaseRank, Is.EqualTo(Rank.Enlisted));
            Assert.That(roster.DisplayRank(rifle), Is.EqualTo(Rank.Officer));
            roster.SetLeader(medic);
            Assert.That(roster.DisplayRank(rifle), Is.EqualTo(Rank.Enlisted));
            Assert.That(medic.BaseRank, Is.EqualTo(Rank.Unspecified));
            Assert.That(roster.DisplayRank(medic), Is.EqualTo(Rank.Officer));

            roster.Remove(medic);
            Assert.That(roster.SetLeader(medic), Is.False);
            Assert.That(roster.Leader, Is.Null);
            Assert.That(roster.ValidationMessage(), Does.Contain("leader"));
            roster.SetLeader(rifle);
            Assert.That(roster.ValidationMessage(), Is.Null);
        }
    }
}
