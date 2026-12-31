using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class DevelopmentRoleCatalogTests
    {
        [Test]
        public void Gdd333StartingItemNamesResolveOnlyExistingCatalogIdsWithoutIssuingGear()
        {
            var expected = new (string RoleId, string Name, string Id, bool InventoryDefinition)[]
            {
                ("logistics-specialist", "기본 경량소총", "primary.rifle-light", true),
                ("designated-marksman", "기본 반자동소총", "primary.semi-basic", false),
                ("pyro-specialist", "기본 화염방사기", "primary.flamethrower-basic", false),
                ("advanced-weapons-specialist", "기본 에너지무기", "primary.energy-weapon-basic", false),
                ("infiltration-specialist", "기본 경량소총", "primary.rifle-light", true),
                ("demolition-specialist", "기본 소총", "primary.rifle", true),
                ("bio-enhanced-operative", "기본 유탄발사기", "primary.grenade-launcher-basic", false)
            };
            var settings = new FormationSettings
            {
                maxSquadSize = 8, maxNameLength = 32,
                roles = new[] { new FormationSettings.Role { id = "rifleman", label = "Rifleman", limit = 1 } }
            };
            var qa = new DevelopmentRoster(settings, 100);

            foreach (var row in expected)
            {
                var role = MatchCoreRules.FindPreReleaseRole(row.RoleId);
                Assert.That(role.ApprovedStartingItem.Korean, Is.EqualTo(row.Name), row.RoleId);
                Assert.That(role.ApprovedStartingItem.English, Is.Not.Empty, row.RoleId);
                Assert.That(role.ApprovedStartingItem.CatalogId, Is.EqualTo(row.Id), row.RoleId);
                if (row.Id != null)
                {
                    Assert.That(ApprovedEquipmentCatalog.TryGet(row.Id, out var entry), Is.True, row.RoleId);
                    Assert.That(entry.Korean, Is.EqualTo(row.Name), row.RoleId);
                    Assert.That(InventoryCatalog.FindPickup(row.Id) != null, Is.EqualTo(row.InventoryDefinition), row.RoleId);
                }
                Assert.That(UiText.PreReleaseStartingItem(role, korean: true), Is.EqualTo(row.Id == null
                    ? $"시작 장비 {row.Name} · 카탈로그 ID 미등록 · 지급 미연결"
                    : $"시작 장비 {row.Name} ({row.Id}) · 지급 미연결"), row.RoleId);
                Assert.That(InventoryCatalog.StartingPrimary(row.RoleId), Is.Null, row.RoleId);
                Assert.That(qa.Add(row.RoleId), Is.EqualTo(FormationIssue.None), row.RoleId);
                Assert.That(qa.Selected.Inventory.At(UnitInventory.PrimarySlot), Is.Null, row.RoleId);
            }
        }

        [Test]
        public void ItemDesign17FlameAndEnergyStartersAreLv1DefinitionsWithoutSupplyActivation()
        {
            var expected = new (string Role, string Id, string Korean, EquipmentCatalogCategory Category)[]
            {
                ("pyro-specialist", "primary.flamethrower-basic", "기본 화염방사기", EquipmentCatalogCategory.Flamethrower),
                (MatchCoreRules.EnergySpecialistId, "primary.energy-weapon-basic", "기본 에너지무기", EquipmentCatalogCategory.EnergyWeapon)
            };
            foreach (var row in expected)
            {
                Assert.That(ApprovedEquipmentCatalog.TryGet(row.Id, out var entry), Is.True, row.Id);
                Assert.That(entry.Korean, Is.EqualTo(row.Korean), row.Id);
                Assert.That(entry.Category, Is.EqualTo(row.Category), row.Id);
                Assert.That(entry.Tier, Is.EqualTo(1), row.Id);
                Assert.That(entry.Status, Is.EqualTo(EquipmentCatalogStatus.Future), row.Id);
                Assert.That(entry.IsPart, Is.False, row.Id);
                Assert.That(entry.RoleIds, Is.Empty, row.Id);
                Assert.That(entry.DesignValues, Is.Null, row.Id);
                Assert.That(InventoryCatalog.FindPickup(row.Id), Is.Null, row.Id);
                Assert.That(InventoryCatalog.FindQaPreview(row.Id), Is.Null, row.Id);

                var role = MatchCoreRules.FindPreReleaseRole(row.Role);
                Assert.That(role.ApprovedStartingItem.CatalogId, Is.EqualTo(row.Id), row.Role);
                Assert.That(UiText.PreReleaseStartingItem(role, korean: true),
                    Is.EqualTo($"시작 장비 {row.Korean} ({row.Id}) · 지급 미연결"), row.Role);
            }
        }

        [Test]
        public void ItemDesign16BasicLauncherIsLv1MetadataWithoutSupplyActivation()
        {
            const string id = "primary.grenade-launcher-basic";
            Assert.That(ApprovedEquipmentCatalog.TryGet(id, out var entry), Is.True);
            Assert.That(entry.Tier, Is.EqualTo(1));
            Assert.That(entry.Category, Is.EqualTo(EquipmentCatalogCategory.GrenadeLauncher));
            Assert.That(entry.Status, Is.EqualTo(EquipmentCatalogStatus.Future));
            Assert.That(entry.IsPart, Is.False);
            Assert.That(entry.RoleIds, Is.Empty);
            Assert.That(entry.DesignValues, Is.Null);
            Assert.That(InventoryCatalog.FindPickup(id), Is.Null);
            Assert.That(InventoryCatalog.FindQaPreview(id), Is.Null);

            var role = MatchCoreRules.FindPreReleaseRole("bio-enhanced-operative");
            Assert.That(role.ApprovedStartingItem.CatalogId, Is.EqualTo(id));
            Assert.That(UiText.PreReleaseStartingItem(role, korean: true),
                Is.EqualTo($"시작 장비 {entry.Korean} ({id}) · 지급 미연결"));
        }

        [Test]
        public void Gdd332UnlockPricesAreReferenceOnlyAndDoNotGateQa16Selection()
        {
            var ids = new[] { "rifleman", "medic", "scout", "radio-operator", "machine-gunner",
                "javelin", "engineer", "riot-control", "sniper" };
            var roles = Array.ConvertAll(ids, id => new FormationSettings.Role { id = id, label = id, limit = 1 });
            var settings = new FormationSettings { maxSquadSize = 8, maxNameLength = 32, roles = roles };
            var normal = new SquadFormation(settings);
            var qa = new DevelopmentRoster(settings, 100);
            var approved = new (string Id, int Xp)[]
            {
                ("logistics-specialist", 150), ("designated-marksman", 250),
                ("pyro-specialist", 250), ("demolition-specialist", 300),
                ("advanced-weapons-specialist", 350), ("infiltration-specialist", 400),
                ("bio-enhanced-operative", 500)
            };

            Assert.That(MatchCoreRules.RoleCount, Is.EqualTo(9));
            Assert.That(qa.Roles.Count, Is.EqualTo(16));
            int total = 0;
            foreach (var (id, xp) in approved)
            {
                var entry = MatchCoreRules.FindPreReleaseRole(id);
                Assert.That(entry.ApprovedUnlockXp, Is.EqualTo(xp), id);
                Assert.That(UiText.Format("PreReleaseUnlockXp", true, entry.ApprovedUnlockXp),
                    Is.EqualTo($"정식 해금 비용 {xp} XP · 구매 미지원 · QA16 무료 편성"), id);
                Assert.That(normal.TryAdd(id), Is.EqualTo(FormationIssue.UnknownRole), id);
                Assert.That(qa.Roles.Single(role => role.id == id).unlockExperience, Is.Zero, id);
                Assert.That(qa.Add(id), Is.EqualTo(FormationIssue.None), id);
                total += entry.ApprovedUnlockXp;
            }
            Assert.That(total, Is.EqualTo(2200));
        }

        [Test]
        public void Gdd331ApprovedBaselinesInitializeQa16AndRestoreWithoutOpeningNormalFormation()
        {
            var normal = new FormationSettings
            {
                maxSquadSize = 8, maxNameLength = 32,
                roles = new[] { new FormationSettings.Role { id = "rifleman", label = "Rifleman", limit = 1 } }
            };
            var liveFormation = new SquadFormation(normal);
            var training = new DevelopmentRoster(normal, 100);
            Assert.That(training.Add("rifleman", 40), Is.EqualTo(FormationIssue.None));
            var expected = new (int Health, int Energy, float Move)[]
            {
                (300, 250, 3f), (300, 220, 3f), (350, 180, 2.9f),
                (280, 280, 3f), (260, 250, 3.2f), (300, 250, 3f),
                (400, 250, 3.1f)
            };

            Assert.That(MatchCoreRules.PreReleaseRoles.Count, Is.EqualTo(expected.Length));
            for (int i = 0; i < expected.Length; i++)
            {
                var definition = MatchCoreRules.PreReleaseRoles[i];
                Assert.That(MatchCoreRules.FindPreReleaseRole(definition.Id), Is.SameAs(definition));
                Assert.That(definition.ApprovedStats, Is.EqualTo(((int?)expected[i].Health, (int?)expected[i].Energy,
                    (float?)expected[i].Move)), definition.Id);
                Assert.That(definition.ApprovedBaseStats.HasValue, Is.True, definition.Id);
                Assert.That(definition.SuggestedStats, Is.EqualTo(default((int?, int?, float?))), definition.Id);
                Assert.That(liveFormation.TryAdd(definition.Id), Is.EqualTo(FormationIssue.UnknownRole));
                Assert.That(MatchCoreRules.HasRole(definition.Id), Is.False);
                Assert.That(training.Add(definition.Id, 41 + i), Is.EqualTo(FormationIssue.None));
                var member = training.Selected;
                Assert.That(member.Member.Id, Is.EqualTo(41 + i));
                Assert.That(member.Design, Is.SameAs(definition));
                Assert.That(member.MaximumHealth, Is.EqualTo(expected[i].Health));
                Assert.That(member.MaximumEnergy, Is.EqualTo(expected[i].Energy));
                Assert.That(member.Health, Is.EqualTo(expected[i].Health));
                Assert.That(member.Energy, Is.EqualTo(expected[i].Energy));
                Assert.That(member.Move, Is.EqualTo(expected[i].Move).Within(.00001));
            }

            Assert.That(MatchCoreRules.FindPreReleaseRole("rifleman"), Is.Null);
            Assert.That(MatchCoreRules.RoleCount, Is.EqualTo(9));
            Assert.That(training.Start(), Is.EqualTo(FormationIssue.None));
            Assert.That(training.Formation.Members.Count, Is.EqualTo(8));
            Assert.That(training.Formation.Leader.Id, Is.EqualTo(40));

            var infiltration = new DevelopmentSupportState("infiltration-specialist");
            infiltration.RestoreHealth(-27);
            infiltration.RestoreEnergy(-13);
            var restored = DevelopmentSupportState.Restore(infiltration.Capture(), 0);
            Assert.That(restored, Is.Not.Null);
            Assert.That(restored.Health, Is.EqualTo(233));
            Assert.That(restored.Energy, Is.EqualTo(237));
            Assert.That(restored.Move, Is.EqualTo(3.2f).Within(.00001));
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
            Assert.That(roles[1].ApprovedStats, Is.EqualTo(((int?)300, (int?)220, (float?)3f)));
            Assert.That(roles[2].ApprovedStats, Is.EqualTo(((int?)350, (int?)180, (float?)2.9f)));
            Assert.That(roles[3].ApprovedStats, Is.EqualTo(((int?)280, (int?)280, (float?)3f)));
            Assert.That(roles[4].ApprovedStats, Is.EqualTo(((int?)260, (int?)250, (float?)3.2f)));
            Assert.That(roles[4].Training[0].Approved, Is.False);
            Assert.That(roles[4].Training[1].Approved, Is.True);
            Assert.That(roles[5].ApprovedStats, Is.EqualTo(((int?)300, (int?)250, (float?)3f)));
            Assert.That(roles[5].Training[0].Approved, Is.False);
            Assert.That(roles[6].ApprovedStats, Is.EqualTo(((int?)400, (int?)250, (float?)3.1f)));
            Assert.That(roles[6].Training[0].Korean, Is.EqualTo("신경 안정화"));
        }
    }
}