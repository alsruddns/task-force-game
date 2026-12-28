using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01SupplySupportTests
    {
        [UnityTest]
        public IEnumerator RadioDeliveryCanCancelAndSurvivesPlayerSaveWithoutDuplicateSupplies()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-SupplySupport-" + Guid.NewGuid().ToString("N"));
            var profile = new TraitProfile();
            float originalScale = Time.timeScale;
            UnitCommand command = null;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                Assert.That(Map01Probe.DeploySupplySupportFixture(command, profile), Is.True);
                yield return null;
                var encounter = command.ActiveEncounter;
                var member = command.SquadMembers[0];
                var actor = member.GetComponent<Combatant>();
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                yield return null;
                Assert.That(Map01Probe.AimSupplyFixture(command, Map01Probe.CampfirePad), Is.EqualTo(SkillResult.Locked));
                member.Progression.AwardExperience(1000);
                for (int rank = 0; rank < 4; rank++)
                    Assert.That(member.Progression.InvestSkill(GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(Map01Probe.SetSupplyWeather(encounter, WeatherKind.Gust, 4), Is.True);
                double energy = actor.Energy;
                Assert.That(Map01Probe.AimSupplyFixture(command, new Vector3(9999, 0, 9999)), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(Map01Probe.AimSupplyFixture(command, Map01Probe.CampfirePad), Is.EqualTo(SkillResult.Preparing));
                Assert.That(member.SkillOrders.Cancel(), Is.True);
                Assert.That(actor.Energy, Is.EqualTo(energy));
                Assert.That(encounter.SupplyCrates.Any(crate => crate.Source == SupplySource.RadioSupport), Is.False);
                Assert.That(Map01Probe.AimSupplyFixture(command, Map01Probe.CampfirePad), Is.EqualTo(SkillResult.Preparing));
                Assert.That(member.SkillOrders.TrySupplyPreview(Time.timeAsDouble, out var landing, out var remaining), Is.True);
                Assert.That(Vector3.Distance(Map01Probe.CampfirePad, landing), Is.EqualTo(20).Within(.8));
                Assert.That(remaining, Is.EqualTo(5).Within(.01));
                Assert.That(Map01Probe.SetSupplyWeather(encounter, WeatherKind.Clear, 0), Is.True);

                Click("Pause Match");
                var paused = Time.timeAsDouble;
                yield return new WaitForSecondsRealtime(.1f);
                Assert.That(Time.timeAsDouble, Is.EqualTo(paused));
                Click("Save and End Match Session");
                Click("Confirm Match Save");
                yield return null;
                yield return null;
                command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                yield return null;
                Click("Match Save Browser");
                Click("Continue Slot 0");
                yield return null;
                encounter = command.ActiveEncounter;
                member = command.SquadMembers[0];
                actor = member.GetComponent<Combatant>();
                Assert.That(member.SkillOrders.TrySupplyPreview(Time.timeAsDouble, out var restored, out remaining), Is.True);
                Assert.That(restored, Is.EqualTo(landing));
                Assert.That(encounter.Weather.Active.Kind, Is.EqualTo(WeatherKind.Clear));
                double now = Time.timeAsDouble;
                energy = actor.Energy;
                member.SkillOrders.Advance(now + remaining - .01);
                Assert.That(encounter.SupplyCrates.Any(crate => crate.Source == SupplySource.RadioSupport), Is.False);
                Assert.That(actor.Energy, Is.EqualTo(energy));
                member.SkillOrders.Advance(now + remaining + .01);
                member.SkillOrders.Advance(now + remaining + .02);
                var supplies = encounter.SupplyCrates.Where(crate => crate.Source == SupplySource.RadioSupport).ToArray();
                Assert.That(supplies.Length, Is.EqualTo(3));
                Assert.That(supplies.All(crate => Vector3.Distance(crate.Position, landing) < .1), Is.True);
                Assert.That(actor.Energy, Is.EqualTo(energy - 50).Within(.01));
                var recharge = member.SkillOrders.Read(ClassSkills.RadioSupply, now + remaining + .02);
                Assert.That(recharge.Status, Is.EqualTo(SkillResult.Cooldown));
                Assert.That(recharge.Seconds, Is.EqualTo(119.99).Within(.02));

                Assert.That(member.Navigation.Agent.Warp(landing), Is.True);
                int reserve = member.Inventory.ReserveCount;
                foreach (var crate in supplies)
                    Assert.That(encounter.TakeTargetedSupply(member, crate, crate.Revision), Is.EqualTo(SupplyActionResult.Collected));
                Assert.That(member.Inventory.ReserveCount - reserve, Is.EqualTo(8));
                foreach (var kind in new[] { ItemKind.Treatment, ItemKind.InfectionCure })
                {
                    int qty = 0;
                    for (int slot = 0; slot < UnitInventory.GeneralSlots; slot++)
                        if (member.Inventory.At(slot)?.Definition.Kind == kind) qty += member.Inventory.Quantity(slot);
                    Assert.That(qty, Is.EqualTo(2));
                }
                Assert.That(encounter.TakeTargetedSupply(member, supplies[0], 0), Is.EqualTo(SupplyActionResult.EmptyCrate));
            }
            finally
            {
                Time.timeScale = originalScale;
                if (command?.PlayerSaves?.List(MatchSaveType.Manual, out var slots) == CheckpointStatus.Ok)
                    foreach (var slot in slots) command.PlayerSaves.Delete(MatchSaveType.Manual, slot.Id);
            }
        }

        private static void Click(string name)
        {
            var button = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(button, Is.Not.Null, name);
            Assert.That(button.interactable, Is.True, name);
            button.onClick.Invoke();
        }
    }
}
