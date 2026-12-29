using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class AutoGrowthTests
    {
        [Test]
        public void HoldsInOrderPerPoolAndReevaluatesAfterSeveralLevels()
        {
            var plan = new GrowthPlan();
            plan.SetChoice(true, 0, (int)GrowthSkill.R + 1);
            plan.SetChoice(true, 1, (int)GrowthSkill.Q + 1);
            plan.SetChoice(false, 0, (int)GrowthAttribute.Health + 1);
            plan.SetChoice(false, 1, (int)GrowthAttribute.Energy + 1);
            var progress = MatchCoreRules.NewProgression();
            var growth = NewGrowth(plan, progress);
            Assert.That(progress.AttributePoints, Is.EqualTo(1));
            growth.Plan.Enabled = true;
            growth.Apply();
            Assert.That(progress.AttributeRank(GrowthAttribute.Health), Is.EqualTo(1));
            Assert.That(growth.SkillHold, Is.EqualTo((1, InvestmentResult.LevelLocked)));
            progress.AwardExperience(1000);
            Assert.That(progress.Level, Is.EqualTo(6));
            Assert.That(progress.SkillRank(GrowthSkill.R), Is.EqualTo(1));
            Assert.That(progress.SkillRank(GrowthSkill.Q), Is.EqualTo(1));
            Assert.That(progress.AttributeRank(GrowthAttribute.Energy), Is.EqualTo(1));
            Assert.That(progress.SkillPoints, Is.EqualTo(4));
            growth.Apply();
            Assert.That(progress.SkillPoints, Is.EqualTo(4));
            Assert.That(plan.Enabled, Is.False);
        }

        [Test]
        public void ManualMatchConsumesOnePlannedStepAndCapDoesNotSkipQueue()
        {
            var plan = new GrowthPlan();
            for (int i = 0; i < 5; i++) plan.SetChoice(true, i, (int)GrowthSkill.Q + 1);
            plan.SetChoice(true, 5, (int)GrowthSkill.W + 1);
            var progress = MatchCoreRules.NewProgression();
            var growth = NewGrowth(plan, progress);
            Assert.That(progress.InvestSkill(GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
            growth.RecordManual(true, (int)GrowthSkill.Q);
            Assert.That(growth.Spent(true, 0), Is.True);
            growth.Plan.Enabled = true;
            progress.AwardExperience(1000);
            Assert.That(progress.SkillRank(GrowthSkill.Q), Is.EqualTo(4));
            Assert.That(progress.SkillRank(GrowthSkill.W), Is.Zero);
            Assert.That(growth.SkillHold, Is.EqualTo((5, InvestmentResult.MaximumRank)));
            Assert.That(progress.SkillPoints, Is.EqualTo(2));
            growth.Plan.SetChoice(true, 4, GrowthPlan.Skip);
            growth.Apply();
            Assert.That(progress.SkillRank(GrowthSkill.W), Is.EqualTo(1));
            Assert.That(progress.SkillPoints, Is.EqualTo(1));
        }

        [Test]
        public void InsufficientPointsPreservePlanUntilNextLevel()
        {
            var plan = new GrowthPlan { Enabled = true };
            plan.SetChoice(false, 0, (int)GrowthAttribute.Energy + 1);
            var progress = MatchCoreRules.NewProgression();
            progress.InvestAttribute(GrowthAttribute.Health, 0);
            var growth = NewGrowth(plan, progress);
            Assert.That(growth.AttributeHold, Is.EqualTo((1, InvestmentResult.InsufficientPoints)));
            progress.AwardExperience(100);
            Assert.That(growth.AttributeHold, Is.Null);
            Assert.That(progress.AttributeRank(GrowthAttribute.Energy), Is.EqualTo(1));
        }

        [Test]
        public void RestoringRebuildsHoldWithoutCallingTheInvestmentDelegate()
        {
            var progress = MatchCoreRules.NewProgression();
            var plan = new GrowthPlan { Enabled = true };
            plan.SetChoice(false, 0, (int)GrowthAttribute.Health + 1);
            plan.SetChoice(true, 0, (int)GrowthSkill.R + 1);
            var checkpoint = new SquadMemberCheckpoint
            {
                spentAp = new bool[GrowthPlan.Levels], spentSp = new bool[GrowthPlan.Levels]
            };
            var growth = new AutoGrowth(plan, progress, (_, _) =>
            {
                Assert.Fail("Restoring a plan cannot invest points.");
                return InvestmentResult.Inactive;
            }, checkpoint);
            Assert.That(growth.SkillHold, Is.EqualTo((1, InvestmentResult.LevelLocked)));
            Assert.That(growth.AttributeHold, Is.Null);
            Assert.That(progress.AttributePoints, Is.EqualTo(1));
            Assert.That(progress.SkillPoints, Is.EqualTo(1));
        }

        [Test]
        public void VersionedRosterRoundTripsAndValidatesRoleLimitsAndVersion()
        {
            var settings = new FormationSettings
            {
                maxSquadSize = 2, maxNameLength = 20,
                roles = new[] { new FormationSettings.Role { id = "rifleman", label = "Rifleman", limit = 2 } }
            };
            var squad = new SquadFormation(settings) { TeamName = "전진 분대" };
            squad.TryAdd("rifleman");
            squad.TryAdd("rifleman");
            squad.SetLeader(squad.Members[1]);
            squad.Members[0].Growth.Enabled = true;
            squad.Members[0].Growth.SetChoice(true, 19, (int)GrowthSkill.R + 1);
            var json = SquadGrowthPreset.Encode(squad);
            var restored = SquadGrowthPreset.Decode(json, settings);
            Assert.That(restored.TeamName, Is.EqualTo(squad.TeamName));
            Assert.That(restored.Leader, Is.SameAs(restored.Members[1]));
            Assert.That(restored.Members[0].Growth.Enabled, Is.True);
            Assert.That(restored.Members[0].Growth.Choice(true, 19), Is.EqualTo((int)GrowthSkill.R + 1));
            Assert.That(restored.Members[1].Growth.Enabled, Is.False);
            Assert.That(SquadGrowthPreset.Decode(json.Replace("\"version\":2", "\"version\":3"), settings), Is.Null);
            settings.roles[0].limit = 1;
            Assert.That(SquadGrowthPreset.Decode(json, settings), Is.Null);
        }

        [TestCase(1)]
        [TestCase(2)]
        public void RecoveryPresetRetainsMemberIdsAndLegacyRosterDefaultsToOff(int count)
        {
            var settings = new FormationSettings
            {
                maxSquadSize = 3, maxNameLength = 20,
                roles = new[] { new FormationSettings.Role { id = "rifleman", label = "Rifleman", limit = 3 } }
            };
            var squad = new SquadFormation(settings) { TeamName = "Recovery" };
            Assert.That(squad.TryAdd("rifleman"), Is.EqualTo(FormationIssue.None));
            squad.Remove(squad.Members[0]);
            for (int i = 0; i < count; i++)
            {
                Assert.That(squad.TryAdd("rifleman"), Is.EqualTo(FormationIssue.None));
                Assert.That(squad.Members[i].TryRename("Same name"), Is.True);
                squad.Members[i].RecoveryOptions = i == 0
                    ? new AutomaticRecoveryItems { enabled = RecoveryItem.Hp, hp = RecoveryThreshold.Quarter }
                    : new AutomaticRecoveryItems
                    {
                        enabled = RecoveryItem.Mp | RecoveryItem.Stamina, mp = RecoveryThreshold.Half,
                        stamina = RecoveryThreshold.ThreeQuarters
                    };
            }
            squad.SetLeader(squad.Members[count - 1]);

            string json = SquadGrowthPreset.Encode(squad);
            var restored = SquadGrowthPreset.Decode(json, settings);
            for (int i = 0; i < count; i++)
            {
                Assert.That(restored.Members[i].Id, Is.EqualTo(squad.Members[i].Id));
                Assert.That(restored.Members[i].RecoveryOptions, Is.EqualTo(squad.Members[i].RecoveryOptions));
            }
            Assert.That(restored.TryAdd("rifleman"), Is.EqualTo(FormationIssue.None));
            Assert.That(restored.Members[count].Id, Is.GreaterThan(squad.Members[count - 1].Id));
            if (count == 2)
                Assert.That(SquadGrowthPreset.Decode(json.Replace("\"id\":3", "\"id\":2"), settings), Is.Null);
            Assert.That(SquadGrowthPreset.Decode(json.Replace("\"hp\":25", "\"hp\":30"), settings), Is.Null);

            string legacyRow = "{\"role\":\"rifleman\",\"name\":\"Same name\",\"plan\":" +
                UnityEngine.JsonUtility.ToJson(new GrowthPlan()) + "}";
            string legacy = "{\"version\":1,\"teamName\":\"Recovery\",\"leader\":0,\"members\":[" +
                string.Join(",", System.Linq.Enumerable.Repeat(legacyRow, count)) + "]}";
            restored = SquadGrowthPreset.Decode(legacy, settings);
            Assert.That(restored.Members.Count, Is.EqualTo(count));
            for (int i = 0; i < count; i++)
            {
                Assert.That(restored.Members[i].Id, Is.EqualTo(i + 1));
                Assert.That(restored.Members[i].RecoveryOptions, Is.EqualTo(default(AutomaticRecoveryItems)));
            }
        }

        [Test]
        public void ClassTemplateCopiesChoicesWithoutOptingInAndRejectsNewerData()
        {
            string role = "test-" + System.Guid.NewGuid().ToString("N");
            string key = "taskforce.role-growth." + role;
            try
            {
                var source = new GrowthPlan { Enabled = true };
                source.SetChoice(false, 0, (int)GrowthAttribute.Energy + 1);
                Assert.That(SquadGrowthPreset.SaveTemplate(role, source), Is.True);
                var first = SquadGrowthPreset.LoadTemplate(role);
                Assert.That(first.Enabled, Is.False);
                first.SetChoice(false, 0, GrowthPlan.Skip);
                Assert.That(SquadGrowthPreset.LoadTemplate(role).Choice(false, 0), Is.EqualTo((int)GrowthAttribute.Energy + 1));
                UnityEngine.PlayerPrefs.SetString(key, "{\"version\":2}");
                Assert.That(SquadGrowthPreset.SaveTemplate(role, source), Is.False);
                Assert.That(UnityEngine.PlayerPrefs.GetString(key), Is.EqualTo("{\"version\":2}"));
            }
            finally
            {
                UnityEngine.PlayerPrefs.DeleteKey(key);
                UnityEngine.PlayerPrefs.Save();
            }
        }

        private static AutoGrowth NewGrowth(GrowthPlan plan, UnitProgression progress) => new(plan, progress,
            (skill, choice) => skill
                ? progress.InvestSkill((GrowthSkill)choice, progress.SkillRank((GrowthSkill)choice))
                : progress.InvestAttribute((GrowthAttribute)choice, progress.AttributeRank((GrowthAttribute)choice)));
    }
}
