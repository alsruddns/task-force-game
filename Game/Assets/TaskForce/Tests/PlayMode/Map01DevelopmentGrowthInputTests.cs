using System.Collections;
using NUnit.Framework;
using UnityEngine;

using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentGrowthInputTests
    {
        [UnityTest]
        public IEnumerator StationaryStaminaRecoveryUsesSavedRatesAndCapacityAcrossMapAndTraining()
        {
            float originalScale = Time.timeScale;
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var field = typeof(UnitCommand).GetField("settings",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var fixture = Object.Instantiate((RtsPrototypeSettings)field.GetValue(command));
            fixture.MovementSettings.sprintCapacity = 140;
            fixture.MovementSettings.sprintDrainPerSecond = 17;
            fixture.MovementSettings.sprintRecoveryPerSecond = 7;
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;
            field.SetValue(command, fixture);
            var panel = command.OpenDevelopmentRoster(expandedRoster: true);
            try
            {
                Assert.That(panel.Roster.Add(ClassSkills.Rifleman), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var nav = command.DevelopmentTrainingUnits[0].Navigation;
                Assert.That(nav.StaminaCapacity, Is.EqualTo(140f));
                Assert.That(nav.CheckpointStamina, Is.EqualTo(140f));
                nav.RestoreMovementState(new SquadMemberCheckpoint { stamina = 119, sprint = true }, 0);
                Assert.That(nav.IsSprinting, Is.False);
                nav.RecoverStamina(1);
                Assert.That(nav.CheckpointStamina, Is.EqualTo(126f));
                Assert.That(nav.SprintPercent, Is.EqualTo(90));
                var qaSaved = DevelopmentTrainingStore.Decode(
                    DevelopmentTrainingStore.Encode(command.CaptureDevelopmentCheckpoint()));
                Assert.That(qaSaved.Stamina.drainPerSecond, Is.EqualTo(17f));
                fixture.MovementSettings.sprintCapacity = 100;
                fixture.MovementSettings.sprintDrainPerSecond = 40;
                fixture.MovementSettings.sprintRecoveryPerSecond = 25;
                Assert.That(command.RestoreDevelopmentCheckpoint(qaSaved), Is.Not.Null);
                nav = command.DevelopmentTrainingUnits[0].Navigation;
                Assert.That(nav.StaminaCapacity, Is.EqualTo(140f));
                Assert.That(nav.CheckpointStamina, Is.EqualTo(126f));
                Assert.That(nav.SprintRequested, Is.True);
                nav.RecoverStamina(1);
                Assert.That(nav.CheckpointStamina, Is.EqualTo(133f));
                command.EndDevelopmentTraining();
                Object.Destroy(panel);

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                field.SetValue(command, fixture);
                fixture.MovementSettings.sprintCapacity = 140;
                fixture.MovementSettings.sprintDrainPerSecond = 17;
                fixture.MovementSettings.sprintRecoveryPerSecond = 7;
                var profile = new TraitProfile();
                Assert.That(command.DeployIsolatedRoleRoster(new[] { ClassSkills.Rifleman }, 0, profile), Is.True);
                nav = command.SquadMembers[0].Navigation;
                Assert.That(nav.StaminaCapacity, Is.EqualTo(140f));
                Assert.That(nav.CheckpointStamina, Is.EqualTo(140f));
                nav.RestoreMovementState(new SquadMemberCheckpoint { stamina = 126 }, 0);
                Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var world, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var decoded = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(world));
                Assert.That(decoded.staminaPolicy.drainPerSecond, Is.EqualTo(17f));
                Assert.That(new StaminaPolicy { capacity = -1, drainPerSecond = 40, recoveryPerSecond = 25 }.CanRestore, Is.False);

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(decoded, profile), Is.EqualTo(CheckpointStatus.Ok));
                nav = command.SquadMembers[0].Navigation;
                Assert.That(nav.StaminaCapacity, Is.EqualTo(140f));
                Assert.That(nav.CheckpointStamina, Is.EqualTo(126f));
                nav.RecoverStamina(1);
                Assert.That(nav.CheckpointStamina, Is.EqualTo(133f));
                nav.RecoverStamina(2);
                Assert.That(nav.CheckpointStamina, Is.EqualTo(140f));
            }
            finally
            {
                if (command != null) command.EndDevelopmentTraining();
                if (panel != null) Object.Destroy(panel);
                Object.Destroy(fixture);
                Time.timeScale = originalScale;
            }
        }

        [UnityTest]
        public IEnumerator EditedAttributeBonusesDriveInvestmentAndRestoreInBothMatchPaths()
        {
            float previousScale = Time.timeScale;
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var map = Object.Instantiate(command.MinimapLayout);
            var field = typeof(UnitCommand).GetField("mapPreview",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var tuned = MatchGrowthPolicy.Default;
            tuned.initialAp = 3;
            tuned.attributeGrowth.healthCapacityPerRank = 40;
            tuned.attributeGrowth.energyCapacityPerRank = 65;
            tuned.attributeGrowth.healthRecoveryPerRank = .75f;
            tuned.attributeGrowth.energyRecoveryPerRank = 1.25f;
            tuned.attributeGrowth.movementStatPerRank = .125f;
            map.matchGrowth = tuned;
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;
            field.SetValue(command, map);
            var panel = command.OpenDevelopmentRoster(expandedRoster: true);
            try
            {
                Assert.That(panel.Roster.Add(ClassSkills.Rifleman), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var depleted = command.CaptureDevelopmentCheckpoint();
                depleted.Members[0].LegacySupport.Health -= 75;
                depleted.Members[0].LegacySupport.Energy -= 75;
                Assert.That(command.RestoreDevelopmentCheckpoint(depleted), Is.Not.Null);
                var member = command.DevelopmentSkillMember;
                int hp = member.MaximumHealth, mp = member.MaximumEnergy;
                float move = member.Move, stamina = member.StaminaCapacity;
                double currentHp = member.Health;
                Assert.That(panel.InvestTrainingAttribute(GrowthAttribute.Health, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(member.Health, Is.EqualTo(currentHp + 40));
                yield return null;
                double currentMp = member.Energy;
                Assert.That(panel.InvestTrainingAttribute(GrowthAttribute.Energy, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(member.Energy, Is.EqualTo(currentMp + 65));
                yield return null;
                Assert.That(panel.InvestTrainingAttribute(GrowthAttribute.Mobility, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(member.MaximumHealth, Is.EqualTo(hp + 40));
                Assert.That(member.MaximumEnergy, Is.EqualTo(mp + 65));
                Assert.That(member.Move, Is.EqualTo(move + .125f).Within(.001f));
                Assert.That(member.StaminaCapacity, Is.EqualTo(stamina));
                Assert.That(member.Progression.AttributePoints, Is.Zero);

                var encoded = DevelopmentTrainingStore.Encode(command.CaptureDevelopmentCheckpoint());
                var saved = DevelopmentTrainingStore.Decode(encoded);
                Assert.That(saved, Is.Not.Null);
                map.matchGrowth = MatchGrowthPolicy.Default;
                Assert.That(command.RestoreDevelopmentCheckpoint(saved), Is.Not.Null);
                member = command.DevelopmentSkillMember;
                Assert.That(member.MaximumHealth, Is.EqualTo(hp + 40));
                Assert.That(member.MaximumEnergy, Is.EqualTo(mp + 65));
                Assert.That(member.Move, Is.EqualTo(move + .125f).Within(.001f));
                Assert.That(member.Progression.RecoveryBonus(GrowthAttribute.Health), Is.EqualTo(.75d));
                Assert.That(member.Progression.RecoveryBonus(GrowthAttribute.Energy), Is.EqualTo(1.25d));
                command.EndDevelopmentTraining();
                Object.Destroy(panel);

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                map.matchGrowth = tuned;
                field.SetValue(command, map);
                var profile = new TraitProfile();
                Assert.That(command.DeployIsolatedRoleRoster(new[] { ClassSkills.Rifleman }, 0, profile), Is.True);
                yield return null;
                var unit = command.SquadMembers[0];
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                var actor = unit.GetComponent<Combatant>();
                hp = actor.Maximum;
                mp = actor.MaximumEnergy;
                move = actor.WalkSpeed;
                double hpRecovery = actor.RecoveryRate(GrowthAttribute.Health), mpRecovery = actor.RecoveryRate(GrowthAttribute.Energy);
                Assert.That(command.InvestAttribute(unit, GrowthAttribute.Health, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestAttribute(unit, GrowthAttribute.Energy, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.InvestAttribute(unit, GrowthAttribute.Mobility, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(actor.Maximum, Is.EqualTo(hp + 40));
                Assert.That(actor.MaximumEnergy, Is.EqualTo(mp + 65));
                Assert.That(actor.WalkSpeed, Is.EqualTo(move + 1.25f).Within(.001f));
                Assert.That(actor.RecoveryRate(GrowthAttribute.Health), Is.EqualTo(hpRecovery + .75d).Within(.001d));
                Assert.That(actor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(mpRecovery + 1.25d).Within(.001d));
                Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var decoded = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(checkpoint));

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                map.matchGrowth = MatchGrowthPolicy.Default;
                field.SetValue(command, map);
                Assert.That(command.ResumeIsolatedRoleRoster(decoded, profile), Is.EqualTo(CheckpointStatus.Ok));
                actor = command.SquadMembers[0].GetComponent<Combatant>();
                Assert.That(actor.Maximum, Is.EqualTo(hp + 40));
                Assert.That(actor.MaximumEnergy, Is.EqualTo(mp + 65));
                Assert.That(actor.WalkSpeed, Is.EqualTo(move + 1.25f).Within(.001f));
                Assert.That(default(MatchAttributeGrowth).Restore().healthCapacityPerRank, Is.EqualTo(25));
                tuned.attributeGrowth.energyRecoveryPerRank = float.NaN;
                Assert.That(tuned.CanRestore, Is.False);
            }
            finally
            {
                if (command != null) command.EndDevelopmentTraining();
                if (panel != null) Object.Destroy(panel);
                Object.Destroy(map);
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator EditedGrowthCurveAndInvestmentGatesSurviveTrainingAndMapContinue()
        {
            float previousScale = Time.timeScale;
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var map = Object.Instantiate(command.MinimapLayout);
            var field = typeof(UnitCommand).GetField("mapPreview",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var tuned = MatchGrowthPolicy.Default;
            tuned.initialAp = 2;
            tuned.initialSp = 0;
            tuned.steps[0] = new ProgressionSettings.LevelStep { requiredXp = 40, attributePoints = 2, skillPoints = 3 };
            tuned.ultimateLevels[0] = 2;
            map.matchGrowth = tuned;
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;
            field.SetValue(command, map);
            var panel = command.OpenDevelopmentRoster(expandedRoster: true);
            try
            {
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var member = command.DevelopmentSkillMember;
                var progress = member.Progression;
                Assert.That(progress.NextLevelExperience, Is.EqualTo(40));
                Assert.That(progress.AttributePoints, Is.EqualTo(2));
                Assert.That(progress.SkillPoints, Is.Zero);
                Assert.That(member.CheckSkillInvestment(GrowthSkill.R), Is.EqualTo(InvestmentResult.LevelLocked));
                Assert.That(panel.TryGrantTrainingExperience("40"), Is.True);
                Assert.That(progress.Level, Is.EqualTo(2));
                Assert.That(progress.AttributePoints, Is.EqualTo(4));
                Assert.That(progress.SkillPoints, Is.EqualTo(3));
                Assert.That(member.Invest(GrowthSkill.R), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);

                map.matchGrowth = MatchGrowthPolicy.Default;
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                progress = command.DevelopmentSkillMember.Progression;
                Assert.That(progress.SkillRank(GrowthSkill.R), Is.EqualTo(1));
                Assert.That(progress.SkillPoints, Is.EqualTo(2));
                Assert.That(progress.RequiredLevel(GrowthSkill.R, 1), Is.EqualTo(11));
                Assert.That(progress.NextLevelExperience, Is.EqualTo(150));
                command.EndDevelopmentTraining();
                Object.Destroy(panel);

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                map.matchGrowth = tuned;
                field.SetValue(command, map);
                var profile = new TraitProfile();
                Assert.That(command.DeployIsolatedRoleRoster(new[] { ClassSkills.Medic }, 0, profile), Is.True);
                var selected = command.SquadMembers[0];
                progress = selected.Progression;
                Assert.That(progress.CheckSkill(GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.LevelLocked));
                progress.AwardExperience(40);
                Assert.That(progress.InvestSkill(GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var decoded = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(checkpoint));

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                map.matchGrowth = MatchGrowthPolicy.Default;
                field.SetValue(command, map);
                Assert.That(command.ResumeIsolatedRoleRoster(decoded, profile), Is.EqualTo(CheckpointStatus.Ok));
                progress = command.SquadMembers[0].Progression;
                Assert.That(progress.Level, Is.EqualTo(2));
                Assert.That(progress.SkillRank(GrowthSkill.R), Is.EqualTo(1));
                Assert.That(progress.AttributePoints, Is.EqualTo(4));
                Assert.That(progress.SkillPoints, Is.EqualTo(2));
                progress.AwardExperience(100000);
                Assert.That(progress.Level, Is.EqualTo(20));
                Assert.That(progress.NextLevelExperience, Is.Zero);

                var legacy = default(MatchGrowthPolicy).Restore();
                Assert.That(legacy.Valid, Is.True);
                Assert.That(legacy.steps[0].requiredXp, Is.EqualTo(100));
                Assert.That(legacy.ultimateLevels, Is.EqualTo(new[] { 6, 11, 16, 20 }));
                legacy.ultimateLevels[1] = 5;
                Assert.That(legacy.CanRestore, Is.False);
            }
            finally
            {
                if (command != null) command.EndDevelopmentTraining();
                if (panel != null) Object.Destroy(panel);
                Object.Destroy(map);
                Time.timeScale = previousScale;
            }
        }

        [UnityTest]
        public IEnumerator TrainingGrowthPresetKeepsManualCreditsAndLevelHoldsThroughResume()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            try
            {
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.Roster.Add(ClassSkills.Medic), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                command.SelectDevelopmentMember(command.DevelopmentTrainingUnits[0].DeploymentMember);
                var member = command.DevelopmentSkillMember;
                long ap = member.Progression.AttributePoints, sp = member.Progression.SkillPoints;
                var plan = member.Growth.Plan.Copy();
                Assert.That(plan.Enabled, Is.False);
                plan.SetChoice(false, 0, (int)GrowthAttribute.Health + 1);
                plan.SetChoice(false, 1, (int)GrowthAttribute.Mobility + 1);
                plan.SetChoice(true, 0, (int)GrowthSkill.R + 1);
                Assert.That(panel.TryApplyTrainingGrowthPreset(member, plan), Is.True);
                Assert.That(member.Progression.AttributePoints, Is.EqualTo(ap));

                yield return null;
                Assert.That(panel.InvestTrainingAttribute(GrowthAttribute.Health, 0), Is.EqualTo(InvestmentResult.Applied));
                plan.Enabled = true;
                Assert.That(panel.TryApplyTrainingGrowthPreset(member, plan), Is.False);
                yield return null;
                Assert.That(panel.TryApplyTrainingGrowthPreset(member, plan), Is.True);
                Assert.That(member.Growth.Spent(false, 0), Is.True);
                Assert.That(member.Progression.AttributeRank(GrowthAttribute.Health), Is.EqualTo(1));
                Assert.That(member.Progression.AttributePoints, Is.EqualTo(ap - 1));
                Assert.That(member.Growth.SkillHold, Is.EqualTo((1, InvestmentResult.LevelLocked)));
                Assert.That(member.Progression.SkillPoints, Is.EqualTo(sp));

                var checkpoint = command.CaptureDevelopmentCheckpoint();
                var decoded = DevelopmentTrainingStore.Decode(DevelopmentTrainingStore.Encode(checkpoint));
                Assert.That(decoded, Is.Not.Null);
                Assert.That(decoded.Members[0].GrowthPreset.Enabled, Is.True);
                Assert.That(command.CanResumeDevelopmentCheckpoint(decoded), Is.True);
                decoded.Members[0].GrowthSpentAp[19] = true;
                Assert.That(command.CanResumeDevelopmentCheckpoint(decoded), Is.False);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                member = command.DevelopmentSkillMember;
                Assert.That(member.Growth.Plan.Enabled, Is.True);
                Assert.That(member.Growth.SkillHold, Is.EqualTo((1, InvestmentResult.LevelLocked)));
                Assert.That(member.Progression.SkillPoints, Is.EqualTo(sp));

                yield return null;
                Assert.That(panel.TryGrantTrainingExperience("100000"), Is.True);
                Assert.That(member.Progression.SkillRank(GrowthSkill.R), Is.EqualTo(1));
                Assert.That(member.Progression.AttributeRank(GrowthAttribute.Health), Is.EqualTo(1));
                Assert.That(member.Progression.AttributeRank(GrowthAttribute.Mobility), Is.EqualTo(1));
                Assert.That(member.Growth.SkillHold, Is.Null);
                command.SelectDevelopmentMember(command.DevelopmentTrainingUnits[1].DeploymentMember);
                Assert.That(command.DevelopmentSkillMember.Growth.Plan.Enabled, Is.False);
                Assert.That(command.DevelopmentSkillMember.Progression.Level, Is.EqualTo(1));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }
        }

        [UnityTest]
        public IEnumerator PauseClosesSkillInvestmentAndResumeDoesNotSpendPointsOnRegularInput()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            try
            {
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var member = command.DevelopmentSkillMember;
                long points = member.Progression.SkillPoints;
                Assert.That(points, Is.GreaterThan(0));
                Assert.That(command.ReadDevelopmentSkillInput(true, false, null), Is.True);
                Assert.That(panel.InvestmentOpen, Is.True);

                command.SetDevelopmentTrainingPaused(true);
                Assert.That(panel.InvestmentOpen, Is.False);
                Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.Q), Is.False);
                command.SetDevelopmentTrainingPaused(false);
                yield return null;

                Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.Q), Is.True);
                Assert.That(member.Progression.SkillPoints, Is.EqualTo(points));
                Assert.That(member.Progression.SkillRank(GrowthSkill.Q), Is.Zero);

                yield return null;
                Assert.That(command.ReadDevelopmentSkillInput(true, false, null), Is.True);
                Assert.That(panel.InvestmentOpen, Is.True);
                yield return null;
                Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.Q), Is.True);
                Assert.That(member.Progression.SkillPoints, Is.EqualTo(points - 1));
                Assert.That(member.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(1));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }
        }

        [UnityTest]
        public IEnumerator EnteredTrainingXpAndInvestmentsStayWithTheSelectedMember()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            Assert.That(panel.Roster.Roles.Count, Is.EqualTo(16));
            Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
            var logistics = panel.Roster.Selected;
            Assert.That(panel.Roster.Add("pyro-specialist"), Is.EqualTo(FormationIssue.None));
            var pyro = panel.Roster.Selected;
            Assert.That(panel.TryStartTraining(), Is.True);

            command.SelectDevelopmentMember(logistics.Member);
            Assert.That(panel.TryGrantTrainingExperience(""), Is.False);
            Assert.That(panel.TryGrantTrainingExperience("-1"), Is.False);
            Assert.That(panel.TryGrantTrainingExperience("1e5"), Is.False);
            Assert.That(panel.TryGrantTrainingExperience("100000.25"), Is.True);
            Assert.That(panel.TryGrantTrainingExperience("100000.25"), Is.False);
            Assert.That(logistics.Progression.Level, Is.EqualTo(20));
            Assert.That(logistics.Progression.TotalEarnedExperience, Is.EqualTo(100000.25m));
            Assert.That(logistics.Progression.PostCapExperience, Is.GreaterThan(0));
            Assert.That(logistics.Progression.SkillPoints, Is.EqualTo(20));
            Assert.That(logistics.Progression.AttributePoints, Is.EqualTo(20));
            Assert.That(pyro.Progression.Level, Is.EqualTo(1));


            try
            {

                yield return null;
                PressInvestment();
                Assert.That(panel.InvestmentOpen, Is.True);
                foreach (var key in new[] { GrowthSkill.Q, GrowthSkill.W, GrowthSkill.E, GrowthSkill.R, GrowthSkill.Training })
                {
                    yield return null;
                    Press(key);
                    Assert.That(command.ReadDevelopmentSkillInput(false, false, key), Is.True);
                }
                foreach (var skill in new[] { GrowthSkill.Q, GrowthSkill.W, GrowthSkill.E, GrowthSkill.R, GrowthSkill.Training })
                    Assert.That(logistics.Progression.SkillRank(skill), Is.EqualTo(1), skill.ToString());
                Assert.That(logistics.Progression.SkillPoints, Is.EqualTo(15));

                for (int i = 1; i <= 4; i++)
                {
                    yield return null;
                    Press(GrowthSkill.Q);
                }
                Assert.That(logistics.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(4));
                Assert.That(logistics.Progression.SkillPoints, Is.EqualTo(12));

                yield return null;
                Assert.That(panel.InvestTrainingAttribute(GrowthAttribute.Health, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(panel.InvestTrainingAttribute(GrowthAttribute.Health, 1), Is.EqualTo(InvestmentResult.Inactive));
                Assert.That(logistics.Progression.AttributePoints, Is.EqualTo(19));
                Assert.That(logistics.MaximumHealth, Is.EqualTo(325));

                command.SelectDevelopmentMember(pyro.Member);
                Assert.That(panel.InvestmentOpen, Is.False);
                yield return null;
                PressInvestment();
                yield return null;
                Press(GrowthSkill.R);
                Assert.That(pyro.Progression.SkillRank(GrowthSkill.R), Is.Zero);
                Assert.That(pyro.Progression.SkillPoints, Is.EqualTo(1));
                yield return null;
                Press(GrowthSkill.Q);
                Assert.That(pyro.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(1));
                Assert.That(pyro.Progression.SkillPoints, Is.Zero);
                Assert.That(panel.InvestmentOpen, Is.False);

                yield return null;
                Assert.That(panel.TryGrantTrainingExperience("2.5"), Is.True);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                yield return null;
                Assert.That(panel.TryGrantTrainingExperience("500"), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                pyro = command.DevelopmentSkillMember;
                command.SelectDevelopmentMember(command.DevelopmentTrainingUnits[0].DeploymentMember);
                logistics = command.DevelopmentSkillMember;
                Assert.That(pyro.Progression.TotalEarnedExperience, Is.EqualTo(2.5m));
                Assert.That(pyro.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(1));
                Assert.That(logistics.Progression.Level, Is.EqualTo(20));
                Assert.That(logistics.Progression.TotalEarnedExperience, Is.EqualTo(100000.25m));
                Assert.That(logistics.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(4));
                Assert.That(logistics.Progression.SkillPoints, Is.EqualTo(12));
                Assert.That(logistics.Progression.AttributePoints, Is.EqualTo(19));
                Assert.That(command.ActiveEncounter, Is.Null);

                void PressInvestment() => Assert.That(command.ReadDevelopmentSkillInput(true, false, null), Is.True);
                void Press(GrowthSkill slot) => Assert.That(command.ReadDevelopmentSkillInput(false, false, slot), Is.True);
            }
            finally
            {

                Object.Destroy(panel);
            }
            yield return null;
        }
    }
}
