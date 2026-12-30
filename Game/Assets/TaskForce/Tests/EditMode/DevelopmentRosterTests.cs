using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class DevelopmentRosterTests
    {
        [Test]
        public void Qa16PanelUsesSeparateFormationAndExistingRoleState()
        {
            var ids = new[] { "rifleman", "medic", "scout", "radio-operator", "machine-gunner",
                "javelin", "engineer", "riot-control", "sniper" };
            var normal = new FormationSettings
            {
                maxSquadSize = 8, maxNameLength = 24,
                roles = ids.Select(id => new FormationSettings.Role { id = id, label = id, limit = 1 }).ToArray()
            };
            Assert.That(DevelopmentRosterPanel.Requested(new[] { "-tfQaAllRoles" }), Is.False);
            Assert.That(DevelopmentRosterPanel.Requested(new[] { "-tfQa16" }), Is.True);
            var host = new GameObject("QA16 test");
            try
            {
                var panel = host.AddComponent<DevelopmentRosterPanel>();
                panel.Open(normal, 100);
                var roster = panel.Roster;
                Assert.That(roster.Roles.Select(role => role.id).Distinct().Count(), Is.EqualTo(16));
                Assert.That(roster.Start(), Is.EqualTo(FormationIssue.AddMember));
                Assert.That(roster.Add("rifleman"), Is.EqualTo(FormationIssue.None));
                Assert.That(roster.Add("rifleman"), Is.EqualTo(FormationIssue.RoleLimit));
                foreach (var role in DevelopmentRoleCatalog.Roles)
                {
                    Assert.That(roster.Add(role.Id), Is.EqualTo(FormationIssue.None));
                    Assert.That(roster.Selected.Member.RoleId, Is.EqualTo(role.Id));
                    Assert.That(roster.Selected.Inventory.At(0), Is.Null);
                }
                Assert.That(roster.Add("medic"), Is.EqualTo(FormationIssue.MapFull));
                Assert.That(normal.roles.Length, Is.EqualTo(9));
                Assert.That(roster.Start(), Is.EqualTo(FormationIssue.None));

                roster.Select(roster.Formation.Members.Single(member => member.RoleId == DevelopmentRoleCatalog.LogisticsRoleId));
                var logistics = roster.Selected;
                logistics.Progression.AwardExperience(1000);
                for (int i = 0; i < 3; i++) Assert.That(logistics.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(logistics.Invest(GrowthSkill.Q), Is.EqualTo(InvestmentResult.Applied));
                roster.Advance(1);
                Assert.That(logistics.Stamina, Is.EqualTo(120));
                Assert.That(logistics.Move, Is.EqualTo(3.1).Within(.00001));
                Assert.That(logistics.Inventory.ReserveLimit, Is.EqualTo(20));

                roster.Select(roster.Formation.Members.Single(member => member.RoleId == DevelopmentDemolition.RoleId));
                Assert.That(roster.Selected.Invest(GrowthAttribute.Energy), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(roster.Selected.Energy, Is.EqualTo(275));
                Assert.That(logistics.Energy, Is.EqualTo(250));

                var bio = roster.Formation.Members.Single(member => member.RoleId == "bio-enhanced-operative");
                roster.Select(bio);
                Assert.That(roster.Selected.Health, Is.EqualTo(400));
                Assert.That(roster.Selected.MaximumEnergy, Is.EqualTo(250));
                Assert.That(new SquadFormation(normal).TryAdd(bio.RoleId), Is.EqualTo(FormationIssue.UnknownRole));
                panel.Open(normal, 100);
                Assert.That(panel.Roster.Formation.Members, Is.Empty);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
