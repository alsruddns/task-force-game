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
                var encounter = command.ActiveEncounter;
                var roaming = encounter.Roaming;
                for (int batch = 0; batch < 300 && roaming.Created + roaming.Skipped < roaming.Planned; batch++)
                    roaming.Advance(.00001, _ => RoamingBlock.Terrain);
                Assert.That(roaming.Created, Is.Zero);
                Assert.That(roaming.Skipped, Is.EqualTo(roaming.Planned));
                yield return null;
                var member = command.SquadMembers[0];
                var actor = member.GetComponent<Combatant>();
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                yield return null;
                Assert.That(AimSupply(Map01Probe.CampfirePad), Is.EqualTo(SkillResult.Locked));
                member.Progression.AwardExperience(1000);
                for (int rank = 0; rank < 4; rank++)
                    Assert.That(member.Progression.InvestSkill(GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(Map01Probe.SetSupplyWeather(encounter, WeatherKind.Gust, 4), Is.True);
                double energy = actor.Energy;
                Assert.That(AimSupply(new Vector3(9999, 0, 9999)), Is.EqualTo(SkillResult.InvalidTarget));
                for (int level = 1; level <= 4; level++)
                {
                    var gust = new WeatherCycle.WeatherEvent(WeatherKind.Gust, level, "", 100, 10, 1234);
                    int expectedOffset = 15 * level;
                    Assert.That(Encounter.SupplyGustOffset(2026, gust, Map01Probe.CampfirePad, 0).magnitude, Is.EqualTo(expectedOffset));
                    Assert.That(PrototypeHud.FormatActiveWeatherStatus(gust, korean: true), Does.Contain($"{expectedOffset}m"));
                }
                Assert.That(Map01Probe.TryFindSupplyFixtureYaw(encounter, Map01Probe.CampfirePad, out float yaw), Is.True);
                Assert.That(AimSupply(Map01Probe.CampfirePad, yaw), Is.EqualTo(SkillResult.Preparing));
                Assert.That(member.SkillOrders.Cancel(), Is.True);
                Assert.That(actor.Energy, Is.EqualTo(energy));
                Assert.That(encounter.SupplyCrates.Any(crate => crate.Source == SupplySource.RadioSupport), Is.False);
                Assert.That(AimSupply(Map01Probe.CampfirePad, yaw), Is.EqualTo(SkillResult.Preparing));
                Assert.That(member.SkillOrders.TrySupplyPreview(Time.timeAsDouble, out var landing, out var remaining), Is.True);
                Assert.That(Vector3.Distance(Map01Probe.CampfirePad, landing), Is.EqualTo(60).Within(.8));
                Assert.That(remaining, Is.EqualTo(5).Within(.01));
                Assert.That(Map01Probe.SetSupplyWeather(encounter, WeatherKind.Clear, 0), Is.True);

                Click("Pause Match");
                var paused = Time.timeAsDouble;
                yield return new WaitForSecondsRealtime(.1f);
                Assert.That(Time.timeAsDouble, Is.EqualTo(paused));
                yield return SaveAndContinue("Pending radio delivery");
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

                var treatment = supplies.Single(crate => crate.MarkerItem.Definition.Kind == ItemKind.Treatment);
                var infectionCure = supplies.Single(crate => crate.MarkerItem.Definition.Kind == ItemKind.InfectionCure);
                var reservedCrate = supplies.Single(crate => crate != treatment && crate != infectionCure);
                Assert.That(treatment.ItemCount, Is.EqualTo(2));
                Assert.That(infectionCure.ItemCount, Is.EqualTo(2));
                Assert.That(reservedCrate.ItemCount, Is.EqualTo(8));
                Assert.That(reservedCrate.MarkerItem.Definition.Id, Is.EqualTo(ItemDefinition.Magazine.Id));

                var navigation = member.Navigation;
                Assert.That(navigation.TrySpawnPosition(landing + Vector3.right * 2, .3f, out var nearby), Is.True);
                Assert.That(navigation.Agent.Warp(nearby), Is.True);
                Assert.That(treatment.InRange(navigation.transform.position), Is.True);
                Assert.That(navigation.CanReachDirectly(landing), Is.True);
                var obstacle = new GameObject("Radio recovery contact fixture") { layer = LayerMask.NameToLayer("Obstacle") };
                try
                {
                    obstacle.transform.position = (nearby + landing) * .5f + Vector3.up;
                    obstacle.AddComponent<BoxCollider>().size = new Vector3(.3f, 2, 1.5f);
                    Physics.SyncTransforms();
                    Assert.That(navigation.CanReachDirectly(landing), Is.False);
                    Assert.That(encounter.TakeTargetedSupply(member, treatment, treatment.Revision),
                        Is.EqualTo(SupplyActionResult.NoCrateInRange));
                    Assert.That(encounter.TakeTargetedSupply(member, infectionCure, infectionCure.Revision),
                        Is.EqualTo(SupplyActionResult.NoCrateInRange));
                    Assert.That(treatment.ItemCount, Is.EqualTo(2));
                    Assert.That(treatment.Revision, Is.Zero);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(obstacle);
                    Physics.SyncTransforms();
                }

                string treatmentId = treatment.MarkerItem.Definition.Id;
                Assert.That(encounter.TakeTargetedSupply(member, treatment, treatment.Revision), Is.EqualTo(SupplyActionResult.Collected));
                Assert.That(encounter.TakeTargetedSupply(member, treatment, 0), Is.EqualTo(SupplyActionResult.EmptyCrate));
                var expected = new[] { infectionCure, reservedCrate }.ToDictionary(crate => crate.EntityId,
                    crate => crate.CaptureSupply(Time.timeAsDouble, 1).items.Select(item => item.id).ToArray());
                // The earlier boundary check advanced only the skill queue. Let the match clock catch up before saving.
                yield return new WaitForSeconds((float)remaining + .05f);
                Click("Pause Match");
                yield return SaveAndContinue("Partially collected delivery");
                encounter = command.ActiveEncounter;
                member = command.SquadMembers[0];
                Assert.That(member.SkillOrders.TrySupplyPreview(Time.timeAsDouble, out _, out _), Is.False);
                var restoredCrates = encounter.SupplyCrates.Where(crate => crate.Source == SupplySource.RadioSupport).ToArray();
                Assert.That(restoredCrates.Select(crate => crate.EntityId), Is.EquivalentTo(expected.Keys));
                foreach (var crate in restoredCrates)
                    Assert.That(crate.CaptureSupply(Time.timeAsDouble, 1).items.Select(item => item.id),
                        Is.EqualTo(expected[crate.EntityId]));
                Assert.That(member.Inventory.Count(treatmentId), Is.EqualTo(2));
                var stillCooling = member.SkillOrders.Read(ClassSkills.RadioSupply, Time.timeAsDouble);
                Assert.That(stillCooling.Status, Is.EqualTo(SkillResult.Cooldown));

                SkillResult AimSupply(Vector3 point, float aimYaw = 0)
                {
                    var input = command.GetComponent<RtsInputController>();
                    if (!command.AuxiliarySkills) input.ToggleSkillPanel();
                    Assert.That(command.ActiveDefinition(GrowthSkill.E), Is.SameAs(ClassSkills.RadioSupply));
                    input.PressSkill(GrowthSkill.E, append: false);
                    return input.AimingSkill ? input.SubmitAimedSkill(new SkillTarget(point, yaw: aimYaw)) : input.SkillInputResult;
                }

                IEnumerator SaveAndContinue(string slotName)
                {
                    Click("Save and End Match Session");
                    GameObject.Find("Match Slot Name").GetComponent<InputField>().text = slotName;
                    Click("Confirm Match Save");
                    yield return null;
                    yield return null;
                    command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
                    command.UseIsolatedSaves(folder);
                    command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                    yield return null;
                    Assert.That(command.PlayerSaves.List(MatchSaveType.Manual, out var slots), Is.EqualTo(CheckpointStatus.Ok));
                    var slot = slots.Single(value => value.Name == slotName);
                    Click("Match Save Browser");
                    if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable) Click("Open Manual Saves");
                    Click("Continue Slot " + Array.IndexOf(slots.ToArray(), slot));
                    yield return null;
                    Assert.That(command.ActiveEncounter, Is.Not.Null);
                    Assert.That(command.ActiveEncounter.Roaming.Created, Is.Zero);
                }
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
