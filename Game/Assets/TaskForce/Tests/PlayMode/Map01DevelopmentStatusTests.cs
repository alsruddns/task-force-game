using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentStatusTests
    {
        [UnityTest]
        public IEnumerator ManualStatusesUseRoleTrainingAndIndependentInventoryRecovery()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
            var control = panel.Roster.Selected;
            int controlId = control.Member.Id;
            Assert.That(panel.Roster.Add("bio-enhanced-operative"), Is.EqualTo(FormationIssue.None));
            var bio = panel.Roster.Selected;
            int bioId = bio.Member.Id;
            bio.Progression.AwardExperience(3000);
            Assert.That(bio.Invest(GrowthSkill.Q), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(bio.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(panel.TryStartTraining(), Is.True);
            var settings = Resources.FindObjectsOfTypeAll<RtsPrototypeSettings>().First(row =>
                row.supplies.treatment != null && row.supplies.infectionCure != null);
            var treatment = ItemDefinition.ForSupply(settings.supplies.treatment);
            var cure = ItemDefinition.ForSupply(settings.supplies.infectionCure);

            command.SelectDevelopmentMember(control.Member);
            Assert.That(command.ApplyDevelopmentInjury(Injury.Infection), Is.True);
            Assert.That(command.ApplyDevelopmentInjury(Injury.AdvancedInfection), Is.True);
            Assert.That(command.ApplyDevelopmentInjury(Injury.Infection), Is.False);
            Assert.That(control.DevelopmentInjuryRemaining(Injury.Infection), Is.Zero);
            Assert.That(command.ApplyDevelopmentInjury(Injury.Bleeding), Is.True);

            command.SelectDevelopmentMember(bio.Member);
            Assert.That(command.ApplyDevelopmentInjury(Injury.Infection), Is.False);
            Assert.That(command.ApplyDevelopmentInjury(Injury.AdvancedInfection), Is.False);
            Assert.That(bio.DevelopmentInjuryRemaining(Injury.Infection), Is.Zero);
            Assert.That(command.ApplyDevelopmentInjury(Injury.Bleeding), Is.True);
            Assert.That(bio.Health, Is.EqualTo(bio.MaximumHealth));
            var bioTreatment = new ItemInstance(treatment);
            Assert.That(bio.Inventory.TryStore(bioTreatment), Is.True);
            Assert.That(command.UseDevelopmentItem(Slot(bio, treatment)), Is.EqualTo(SupplyActionResult.Treating));
            Assert.That(command.CancelDevelopmentItem(), Is.True);
            Assert.That(bio.Inventory.Count(treatment.Id), Is.EqualTo(1));
            Assert.That(command.UseDevelopmentItem(Slot(bio, treatment)), Is.EqualTo(SupplyActionResult.Treating));
            Assert.That(command.ApplyDevelopmentActionLock(), Is.True);
            Assert.That(bio.Inventory.IsUsing, Is.False);
            Assert.That(bio.Inventory.Count(treatment.Id), Is.EqualTo(1));
            Assert.That(command.UseDevelopmentItem(Slot(bio, treatment)), Is.EqualTo(SupplyActionResult.ActionBlocked));
            Assert.That(command.DevelopmentTrainingUnits[1].Navigation.ActionBlocked, Is.True);
            Assert.That(bio.DevelopmentActionLockRemaining, Is.EqualTo(1).Within(.001));

            command.SelectDevelopmentMember(control.Member);
            Assert.That(command.ApplyDevelopmentActionLock(), Is.True);
            Assert.That(control.DevelopmentActionLockRemaining, Is.EqualTo(2).Within(.001));
            panel.Roster.Advance(.5);
            command.SelectDevelopmentMember(bio.Member);
            Assert.That(command.ApplyDevelopmentActionLock(), Is.True);
            Assert.That(bio.DevelopmentActionLockRemaining, Is.EqualTo(1).Within(.001));
            Assert.That(control.DevelopmentActionLockRemaining, Is.EqualTo(1.5).Within(.001));

            command.SetDevelopmentTrainingPaused(true);
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);
            yield return null;
            Assert.That(bio.DevelopmentActionLockRemaining, Is.EqualTo(1).Within(.001));
            Assert.That(command.ApplyDevelopmentInjury(Injury.AdvancedBleeding), Is.False);
            Assert.That(panel.LoadSessionCheckpoint(), Is.True);
            Assert.That(command.DevelopmentTrainingPaused, Is.True);
            Rebind();
            Assert.That(bio.DevelopmentActionLockRemaining, Is.EqualTo(1).Within(.001));
            Assert.That(control.DevelopmentActionLockRemaining, Is.EqualTo(1.5).Within(.001));

            command.SetDevelopmentTrainingPaused(false);
            panel.Roster.Advance(2);
            Assert.That(command.DevelopmentTrainingUnits[1].Navigation.ActionBlocked, Is.False);
            Assert.That(command.UseDevelopmentItem(Slot(bio, treatment)), Is.EqualTo(SupplyActionResult.Treating));
            panel.Roster.Advance(treatment.UseTime / 2);
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);
            panel.Roster.Advance(treatment.UseTime);
            Assert.That(bio.DevelopmentInjuryRemaining(Injury.Bleeding), Is.Zero);
            Assert.That(panel.LoadSessionCheckpoint(), Is.True);
            Rebind();
            Assert.That(bio.Inventory.At(Slot(bio, treatment)).InstanceId, Is.EqualTo(bioTreatment.InstanceId));
            Assert.That(bio.Inventory.IsUsing, Is.True);
            Assert.That(bio.DevelopmentInjuryRemaining(Injury.Bleeding), Is.GreaterThan(0));
            panel.Roster.Advance(treatment.UseTime);
            Assert.That(bio.Inventory.Count(treatment.Id), Is.Zero);
            Assert.That(bio.DevelopmentInjuryRemaining(Injury.Bleeding), Is.Zero);
            Assert.That(control.DevelopmentInjuryRemaining(Injury.Bleeding), Is.GreaterThan(0));

            command.SelectDevelopmentMember(control.Member);
            Assert.That(command.ApplyDevelopmentInjury(Injury.Bleeding), Is.True);
            Assert.That(control.DevelopmentInjuryRemaining(Injury.Bleeding), Is.EqualTo(InjuryRules.Seconds(Injury.Bleeding)).Within(.001));
            Assert.That(control.Inventory.TryStore(new ItemInstance(treatment)), Is.True);
            Assert.That(control.Inventory.TryStore(new ItemInstance(cure)), Is.True);
            Assert.That(command.UseDevelopmentItem(Slot(control, treatment)), Is.EqualTo(SupplyActionResult.Treating));
            panel.Roster.Advance(treatment.UseTime);
            Assert.That(control.DevelopmentInjuryRemaining(Injury.Bleeding), Is.Zero);
            Assert.That(control.DevelopmentInjuryRemaining(Injury.AdvancedInfection), Is.GreaterThan(0));
            Assert.That(command.UseDevelopmentItem(Slot(control, cure)), Is.EqualTo(SupplyActionResult.Treating));
            panel.Roster.Advance(cure.UseTime);
            Assert.That(control.DevelopmentInjuryRemaining(Injury.AdvancedInfection), Is.Zero);
            Assert.That(control.Inventory.Count(cure.Id), Is.Zero);
            Assert.That(bio.DevelopmentInjuryRemaining(Injury.AdvancedInfection), Is.Zero);
            Assert.That(command.ActiveEncounter, Is.Null);

            Object.Destroy(panel);
            yield return null;

            void Rebind()
            {
                control = panel.Roster.StateFor(panel.Roster.Formation.Members.Single(row => row.Id == controlId));
                bio = panel.Roster.StateFor(panel.Roster.Formation.Members.Single(row => row.Id == bioId));
            }
        }

        private static int Slot(DevelopmentRosterMember member, ItemDefinition item) =>
            Enumerable.Range(0, member.Inventory.Capacity).First(slot => member.Inventory.At(slot)?.Definition.Id == item.Id);
    }
}
