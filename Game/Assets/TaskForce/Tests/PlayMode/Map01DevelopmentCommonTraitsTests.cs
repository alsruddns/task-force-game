using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentCommonTraitsTests
    {
        [UnityTest]
        public IEnumerator FieldMedicUpgradesExistingTrainingSelfAidAndKeepsOtherStatuses()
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
                Assert.That(panel.Roster.Add("pyro-specialist"), Is.EqualTo(FormationIssue.None));
                var qualified = panel.Roster.Selected;
                Assert.That(panel.Roster.SetDevelopmentTrait(qualified, 0, CommonTrait.FieldMedic), Is.True);
                Assert.That(panel.Roster.Add("bio-enhanced-operative"), Is.EqualTo(FormationIssue.None));
                var withoutSkill = panel.Roster.Selected;
                Assert.That(panel.Roster.SetDevelopmentTrait(withoutSkill, 0, CommonTrait.FieldMedic), Is.True);
                Assert.That(panel.TryStartTraining(), Is.True);
                foreach (var member in new[] { qualified, withoutSkill })
                {
                    member.Progression.AwardExperience(3000);
                    Assert.That(member.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
                }

                Assert.That(withoutSkill.UseSkill(GrowthSkill.Training, selfAid: true), Is.EqualTo(SkillResult.Unsupported));
                command.SelectDevelopmentMember(qualified.Member);
                qualified.ApplyDevelopmentFall(80, 100, () => 0);
                Assert.That(qualified.DevelopmentFallInjuryRemaining, Is.GreaterThan(0));
                Assert.That(qualified.TryApplyDevelopmentInjury(Injury.Bleeding), Is.True);
                Assert.That(qualified.TryApplyDevelopmentInjury(Injury.AdvancedInfection), Is.True);
                double hp = qualified.Health;
                double mp = qualified.Energy;

                Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.Training), Is.True);
                Assert.That(qualified.Health, Is.EqualTo(hp + 50));
                Assert.That(qualified.Energy, Is.EqualTo(mp - 20));
                Assert.That(qualified.ReadSkill(GrowthSkill.Training).Cooldown, Is.EqualTo(30));
                Assert.That(qualified.DevelopmentFallInjuryRemaining, Is.Zero);
                Assert.That(qualified.DevelopmentInjuryRemaining(Injury.Bleeding), Is.Zero);
                Assert.That(qualified.DevelopmentInjuryRemaining(Injury.AdvancedInfection), Is.GreaterThan(0));

                var treatment = ApprovedCommonTraits.SelfAid(true).Treatment;
                Assert.That(InjuryRules.Treats(treatment, Injury.ArmFracture), Is.True);
                Assert.That(InjuryRules.Treats(treatment, Injury.Minor), Is.True);
                Assert.That(InjuryRules.Treats(treatment, Injury.AdvancedBleeding), Is.False);
                Assert.That(InjuryRules.Treats(treatment, Injury.Critical), Is.False);
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
                Time.timeScale = 1;
            }
        }

        [UnityTest]
        public IEnumerator InitialSuppliesStartOnGroundAndResumeWithoutAnotherDrop()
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
                var recipient = panel.Roster.Selected;
                Assert.That(panel.Roster.SetDevelopmentTrait(recipient, 0, CommonTrait.InitialSupplies), Is.True);
                Assert.That(panel.Roster.Add("bio-enhanced-operative"), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(expedition: true), Is.True);
                command.SelectDevelopmentMember(recipient.Member);
                var unit = command.DevelopmentTrainingUnits.Single(candidate => candidate.DeploymentMember == recipient.Member);
                var drops = command.DevelopmentSupplies.Where(crate => crate.Source == SupplySource.InitialSuppliesQa).ToArray();
                Assert.That(drops.Select(crate => crate.MarkerItem.Definition.Id),
                    Is.EquivalentTo(new[] { "ammo.box", "treatment", "infection-cure", "flare", "energy", "barricade" }));
                Assert.That(drops.All(crate => crate.Position == unit.transform.position && crate.ItemCount == 1 &&
                    crate.MarkerItem.Owner == null && recipient.Inventory.Count(crate.MarkerItem.Definition.Id) == 0), Is.True);

                var box = drops.Single(crate => crate.MarkerItem.Definition.Kind == ItemKind.MagazineBox).MarkerItem;
                var boxId = box.InstanceId;
                var contents = box.BoxContents.Select(item => item.InstanceId).ToArray();
                Assert.That(contents.Length, Is.EqualTo(15));
                Assert.That(command.TakeDevelopmentSupply(), Is.EqualTo(SupplyActionResult.Collected));
                Assert.That(box.Owner, Is.SameAs(recipient.Inventory));
                var groundIds = command.DevelopmentSupplies.Select(crate => crate.EntityId).ToArray();
                Assert.That(groundIds.Length, Is.EqualTo(5));

                var snapshot = command.CaptureDevelopmentCheckpoint();
                var payload = DevelopmentTrainingStore.Encode(snapshot);
                Assert.That(payload, Is.Not.Null);
                var restored = command.RestoreDevelopmentCheckpoint(DevelopmentTrainingStore.Decode(payload));
                Assert.That(restored, Is.Not.Null);
                Assert.That(command.DevelopmentSupplies.Select(crate => crate.EntityId), Is.EquivalentTo(groundIds));
                var inventory = restored.Selected.Inventory;
                var savedBox = Enumerable.Range(0, inventory.Capacity).Select(inventory.At)
                    .Single(item => item?.InstanceId == boxId);
                Assert.That(savedBox.Owner, Is.SameAs(inventory));
                Assert.That(savedBox.BoxContents.Select(item => item.InstanceId), Is.EqualTo(contents));
                Assert.That(command.CaptureDevelopmentCheckpoint().Supplies.Length, Is.EqualTo(5));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
                Time.timeScale = 1;
            }
        }

        [UnityTest]
        public IEnumerator SharedTraitRulesKeepValidPairsAndRejectInvalidCheckpointLoadouts()
        {
            var profile = new TraitProfile(400);
            Assert.That(profile.TryPurchase(CommonTrait.Escape), Is.True);
            Assert.That(profile.TryPurchase(CommonTrait.SurvivalInstinct), Is.True);
            Assert.That(profile.RecordRoleClear(new TraitClearResult(ClassSkills.Medic, TraitClearDifficulty.Hell, true)), Is.True);
            Assert.That(profile.RecordRoleClear(new TraitClearResult(ClassSkills.Scout, TraitClearDifficulty.Hell, true)), Is.True);

            var medic = new SquadFormation.Member(1, ClassSkills.Medic, "Medic", default);
            Assert.That(medic.TrySetTrait(0, CommonTrait.Escape, profile), Is.True);
            Assert.That(medic.TrySetTrait(1, CommonTrait.SurvivalInstinct, profile), Is.True);
            Assert.That(Restore(CommonTrait.Escape, CommonTrait.SurvivalInstinct), Is.Not.Null);
            Assert.That(medic.TrySetTrait(1, CommonTrait.HealingCharges, profile), Is.True);
            var valid = Restore(CommonTrait.Escape, CommonTrait.HealingCharges);
            Assert.That(valid, Is.Not.Null);
            var resumed = new SquadFormation.Member(1, ClassSkills.Medic, "Medic", default);
            Assert.That(resumed.TryRestoreTraits(valid), Is.True);
            Assert.That(resumed.TraitAt(1), Is.EqualTo(CommonTrait.HealingCharges));
            Assert.That(medic.CanSetTrait(0, CommonTrait.HealingCharges, profile), Is.False);
            Assert.That(medic.CanSetTrait(0, CommonTrait.EfficientRadar, profile), Is.False);
            Assert.That(Restore(CommonTrait.HealingCharges, CommonTrait.EfficientRadar), Is.Null);
            Assert.That(Restore(CommonTrait.Escape, CommonTrait.EfficientRadar), Is.Null);
            Assert.That(Restore(CommonTrait.Escape, CommonTrait.Escape), Is.Null);
            Assert.That(Restore(CommonTrait.HealingCharges, CommonTrait.None).At(1), Is.EqualTo(CommonTrait.None));
            Assert.That(Restore(CommonTrait.None, CommonTrait.None), Is.Not.Null);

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
                var member = panel.Roster.Selected;
                Assert.That(panel.Roster.SetDevelopmentTrait(member, 0, CommonTrait.Escape), Is.True);
                Assert.That(member.CanSetDevelopmentTrait(1, CommonTrait.Escape), Is.False);
                Assert.That(member.CanSetDevelopmentTrait(1, CommonTrait.HealingCharges), Is.False);
                Assert.That(panel.Roster.SetDevelopmentTrait(member, 1, CommonTrait.SurvivalInstinct), Is.True);
                Assert.That(panel.TryStartTraining(), Is.True);

                var saved = command.CaptureDevelopmentCheckpoint();
                var row = saved.Members.Single().DevelopmentTraits;
                row.equipped[1] = row.equipped[0];
                Assert.That(command.CanResumeDevelopmentCheckpoint(saved), Is.False);
                Assert.That(command.RestoreDevelopmentCheckpoint(saved), Is.Null);
                Assert.That(member.DevelopmentTraitAt(1), Is.EqualTo(CommonTrait.SurvivalInstinct));

                row.equipped[1] = CommonTraits.Id(CommonTrait.SurvivalInstinct);
                var restored = command.RestoreDevelopmentCheckpoint(saved);
                Assert.That(restored, Is.Not.Null);
                Assert.That(restored.Selected.Member.TraitAt(0), Is.EqualTo(CommonTrait.Escape));
                Assert.That(restored.Selected.DevelopmentTraitAt(1), Is.EqualTo(CommonTrait.SurvivalInstinct));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }

            static TraitRun Restore(CommonTrait first, CommonTrait second) =>
                TraitRun.FromCheckpoint(new TraitRun(first, second).CaptureTraits(0), ClassSkills.Medic, 0);
        }

        [UnityTest]
        public IEnumerator ExplicitTraitsKeepSeparateSlotsAndResourceStateThroughFileResume()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            var folder = Path.Combine(Path.GetTempPath(), "tf-qa16-traits-" + Guid.NewGuid().ToString("N"));
            try
            {
                Assert.That(panel.Roster.Add(ClassSkills.Rifleman), Is.EqualTo(FormationIssue.None));
                var rifle = panel.Roster.Selected;
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                var other = panel.Roster.Selected;
                Assert.That(other.DevelopmentTraitAt(0), Is.EqualTo(CommonTrait.None));
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 0, CommonTrait.Escape), Is.True);
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 1, CommonTrait.Escape), Is.False);
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 2, CommonTrait.SurvivalInstinct), Is.False);
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 0, CommonTrait.QuickHands), Is.False);
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 0, CommonTrait.SurvivalInstinct), Is.True);
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 0, CommonTrait.None), Is.True);
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 0, CommonTrait.Escape), Is.True);
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 1, CommonTrait.SurvivalInstinct), Is.True);
                rifle.Progression.AwardExperience(100000);
                for (int rank = 0; rank < 3; rank++)
                    Assert.That(rifle.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));

                Assert.That(panel.TryStartTraining(), Is.True);
                command.SelectDevelopmentMember(rifle.Member);
                var weather = command.TrainingEnvironment.Weather.Snapshot;
                weather.options.fixedKind = WeatherKind.Clear;
                weather.options.fixedLevel = 0;
                Assert.That(command.TrainingEnvironment.Weather.TryRestore(weather), Is.True);
                Assert.That(panel.Roster.SetDevelopmentTrait(rifle, 0, CommonTrait.None), Is.False);
                var unit = command.DevelopmentTrainingUnits.Single(row => row.DeploymentMember.Id == rifle.Member.Id);
                Assert.That(rifle.StaminaCapacity, Is.EqualTo(other.StaminaCapacity + 20));
                unit.Navigation.RestoreMovementState(new SquadMemberCheckpoint { stamina = 10 }, 0);
                Assert.That(rifle.ExerciseRecovery(), Is.True);
                Assert.That(rifle.ExerciseRecovery(), Is.True);
                Assert.That(rifle.Stamina, Is.EqualTo(10));
                Assert.That(rifle.ExerciseRecovery(), Is.True);
                Assert.That(rifle.Stamina, Is.EqualTo(rifle.StaminaCapacity));
                Assert.That(rifle.DevelopmentTraitCooldown(CommonTrait.Escape), Is.EqualTo(120));

                Assert.That(command.ApplyDevelopmentInjury(Injury.Infection), Is.False);
                Assert.That(rifle.DevelopmentInjuryRemaining(Injury.Infection), Is.Zero);
                Assert.That(rifle.DevelopmentTraitCooldown(CommonTrait.SurvivalInstinct), Is.EqualTo(90));
                Assert.That(other.TryApplyDevelopmentInjury(Injury.Infection), Is.True);
                Assert.That(other.DevelopmentTraitCooldown(CommonTrait.SurvivalInstinct), Is.Zero);

                panel.Roster.Advance(1);
                var store = new DevelopmentTrainingStore(folder);
                string file = panel.ExportTrainingCheckpoint(store);
                Assert.That(file, Is.Not.Null);
                command.EndDevelopmentTraining();
                Assert.That(panel.ImportTrainingCheckpoint(store, file), Is.True);
                rifle = command.DevelopmentSkillMember;
                Assert.That(rifle.DevelopmentTraitAt(0), Is.EqualTo(CommonTrait.Escape));
                Assert.That(rifle.DevelopmentTraitAt(1), Is.EqualTo(CommonTrait.SurvivalInstinct));
                Assert.That(rifle.DevelopmentTraitCooldown(CommonTrait.Escape), Is.EqualTo(119));
                Assert.That(rifle.DevelopmentTraitCooldown(CommonTrait.SurvivalInstinct), Is.EqualTo(89));
                Assert.That(command.ApplyDevelopmentInjury(Injury.Bleeding), Is.True);
                Assert.That(rifle.DevelopmentInjuryRemaining(Injury.Bleeding), Is.GreaterThan(0));
                Assert.That(command.ActiveEncounter, Is.Null);
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }
    }
}
