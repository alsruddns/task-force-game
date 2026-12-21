using NUnit.Framework;
using TaskForce.Rts;

namespace TaskForce.Tests.EditMode
{
    public sealed class SquadFormationTests
    {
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
