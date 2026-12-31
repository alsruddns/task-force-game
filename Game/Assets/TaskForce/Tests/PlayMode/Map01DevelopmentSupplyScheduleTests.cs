using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentSupplyScheduleTests
    {
        [UnityTest]
        public IEnumerator ScheduledSupportGearUsesApprovedTierAndRestoresGroundAndOwnedInstances()
        {
            float previousScale = Time.timeScale;
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var map = Object.Instantiate(command.MinimapLayout);
            map.farming = new FarmPolicy { levelTwoAt = 420, levelThreeAt = 1800, levelTwoChance = 100 };
            var field = typeof(UnitCommand).GetField("mapPreview",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;
            field.SetValue(command, map);
            var panel = command.OpenDevelopmentRoster(expandedRoster: true);
            try
            {
                Assert.That(panel.Roster.Add(ClassSkills.Radio), Is.EqualTo(FormationIssue.None));
                panel.Roster.Environment = new DevelopmentEnvironment(map, 123, permanentNight: true);
                Assert.That(panel.TryStartTraining(), Is.True);
                var before = command.CaptureDevelopmentCheckpoint();
                before.SupplySchedule.GearCatalog = 0;
                var legacy = DevelopmentTrainingStore.Decode(DevelopmentTrainingStore.Encode(before));
                Assert.That(command.CanResumeDevelopmentCheckpoint(legacy), Is.True);

                panel.Roster.Advance(210);
                Assert.That(command.DevelopmentScheduledSupplies.Any(IsNewGear), Is.False);
                for (int cycle = 2; cycle <= 6 && command.DevelopmentScheduledSupplies.Where(IsNewGear)
                    .Select(crate => crate.MarkerItem.Definition.Id).Distinct().Count() < 2; cycle++)
                    panel.Roster.Advance(210);

                var comms = command.DevelopmentScheduledSupplies.FirstOrDefault(crate =>
                    crate.MarkerItem?.Definition.Id == "gear.communications");
                var vision = command.DevelopmentScheduledSupplies.FirstOrDefault(crate =>
                    crate.MarkerItem?.Definition.Id == EquipmentContent.NightVisionId);
                Assert.That(comms, Is.Not.Null);
                Assert.That(vision, Is.Not.Null);
                Assert.That(comms.MarkerItem.Definition.Level, Is.EqualTo(2));
                Assert.That(vision.MarkerItem.Definition.Level, Is.EqualTo(2));
                var member = command.DevelopmentSkillMember;
                var unit = command.DevelopmentTrainingUnits[0];
                var commsId = comms.MarkerItem.InstanceId;
                var visionId = vision.MarkerItem.InstanceId;
                var visionCrateId = vision.EntityId;
                Assert.That(unit.Navigation.Agent.Warp(comms.Position), Is.True);
                Assert.That(comms.Take(member.Inventory, true, unit.transform.position), Is.EqualTo(SupplyActionResult.Collected));
                Assert.That(member.SupportCooldownFactor, Is.EqualTo(.90d).Within(.0001));

                var snapshot = command.CaptureDevelopmentCheckpoint();
                var restored = DevelopmentTrainingStore.Decode(DevelopmentTrainingStore.Encode(snapshot));
                Assert.That(command.CanResumeDevelopmentCheckpoint(restored), Is.True);
                restored.SupplySchedule.GearCatalog = 0;
                Assert.That(command.CanResumeDevelopmentCheckpoint(restored), Is.False);
                Assert.That(command.RestoreDevelopmentCheckpoint(snapshot), Is.Not.Null);
                member = command.DevelopmentSkillMember;
                Assert.That(member.Inventory.ActivePassiveItem(ItemEffect.Communications).InstanceId, Is.EqualTo(commsId));
                Assert.That(member.SupportCooldownFactor, Is.EqualTo(.90d).Within(.0001));
                var groundVision = command.DevelopmentScheduledSupplies.Single(crate => crate.EntityId == visionCrateId);
                Assert.That(groundVision.MarkerItem.InstanceId, Is.EqualTo(visionId));
                unit = command.DevelopmentTrainingUnits[0];
                Assert.That(unit.Navigation.Agent.Warp(groundVision.Position), Is.True);
                Assert.That(groundVision.Take(member.Inventory, true, unit.transform.position), Is.EqualTo(SupplyActionResult.Collected));
                Assert.That(member.NightSightBonus, Is.EqualTo(100f));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
                Object.Destroy(map);
                Time.timeScale = previousScale;
            }

            static bool IsNewGear(SupplyCrate crate) =>
                crate.MarkerItem?.Definition.Id is "gear.communications" or EquipmentContent.NightVisionId;
        }

        [UnityTest]
        public IEnumerator ConfiguredTierGatesDriveSupplyAndFarmAndSurviveContinue()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var map = Object.Instantiate(command.MinimapLayout);
            map.farming = new FarmPolicy
            {
                levelTwoAt = 210, levelThreeAt = 420, levelTwoChance = 100, lateLevelTwoChance = 0, levelThreeChance = 100
            };
            var layoutField = typeof(UnitCommand).GetField("mapPreview",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var originalPanel = command.GetComponent<FormationPanel>();
            if (originalPanel != null) Object.Destroy(originalPanel);
            yield return null;
            layoutField.SetValue(command, map);
            var panel = command.OpenDevelopmentRoster();
            try
            {
                var defaults = FarmTierPolicy.Default;
                Assert.That(defaults.MaximumTierAt(899), Is.EqualTo(1));
                Assert.That(defaults.MaximumTierAt(900), Is.EqualTo(2));
                Assert.That(Enumerable.Range(0, 100).Count(ticket => defaults.TierAt(1800, ticket) == 3), Is.EqualTo(30));
                Assert.That(new FarmPolicy { levelTwoAt = 420, levelThreeAt = 210 }.ValidFor(map.regions.Length), Is.False);
                Assert.That(new FarmPolicy { lateLevelTwoChance = 71 }.ValidFor(map.regions.Length), Is.False);

                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                var supplier = panel.Roster.Selected;
                supplier.Progression.AwardExperience(1000);
                Assert.That(supplier.Invest(GrowthSkill.R), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(panel.TryStartTraining(), Is.True);
                panel.Roster.Advance(209);
                Assert.That(command.BeginDevelopmentSupply(GrowthSkill.R), Is.True);
                Assert.That(command.SelectDevelopmentGearRequest("armor.reinforced"), Is.False);
                panel.Roster.Advance(1);
                Assert.That(command.SelectDevelopmentGearRequest("armor.reinforced"), Is.True);
                Assert.That(command.CancelDevelopmentSupply(), Is.True);
                Assert.That(panel.Roster.SupplySchedule.TierPolicy.MaximumTierAt(419), Is.EqualTo(2));
                panel.Roster.Advance(210);
                var checkpoint = command.CaptureDevelopmentCheckpoint();
                Assert.That(checkpoint.SupplySchedule.Rolls.groups[(int)LootGroup.Equipment].Scheduled, Is.EqualTo(35));
                Assert.That(panel.Roster.SupplySchedule.TierPolicy.MaximumTierAt(command.TrainingEnvironment.Elapsed), Is.EqualTo(3));
                var pileIds = command.DevelopmentScheduledSupplies.Select(crate => crate.EntityId).ToArray();
                Assert.That(pileIds, Is.Not.Empty);

                // A balance adjustment affects the next match, while this session retains its saved gates.
                map.farming = new FarmPolicy();
                var resumed = command.RestoreDevelopmentCheckpoint(checkpoint);
                Assert.That(resumed, Is.Not.Null);
                Assert.That(resumed.SupplySchedule.TierPolicy.MaximumTierAt(420), Is.EqualTo(3));
                Assert.That(resumed.SupplySchedule.TierPolicy.TierAt(420, 0), Is.EqualTo(3));
                Assert.That(command.DevelopmentScheduledSupplies.Select(crate => crate.EntityId), Is.EqualTo(pileIds));
                resumed.Advance(.01);
                Assert.That(command.DevelopmentScheduledSupplies.Select(crate => crate.EntityId), Is.EqualTo(pileIds));

                command.EndDevelopmentTraining();
                Object.Destroy(panel);
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                map.farming = new FarmPolicy { levelTwoAt = 210, levelThreeAt = 420 };
                layoutField.SetValue(command, map);
                var profile = new TraitProfile();
                Assert.That(command.DeployIsolatedRoleRoster(new[] { ClassSkills.Rifleman }, 0, profile), Is.True);
                var encounter = command.ActiveEncounter;
                encounter.Evacuation.Advance(420);
                encounter.AdvanceFarm(420);
                Assert.That(encounter.Farming.SlotCount(LootGroup.Equipment, 420), Is.EqualTo(15));
                Assert.That(command.EncyclopediaFarmTiers.Value.levelThreeAt, Is.EqualTo(420));
                Assert.That(encounter.CaptureCheckpoint(out var world, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var decoded = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(world));
                Assert.That(decoded.entities.farm.tierPolicy.levelThreeAt, Is.EqualTo(420));
                Assert.That(encounter.Farming.RestorePreview(decoded.entities.farm).TierPolicy.levelThreeAt, Is.EqualTo(420));
            }
            finally
            {
                if (command != null) command.EndDevelopmentTraining();
                if (panel != null) Object.Destroy(panel);
                Object.Destroy(map);
            }
        }

        [UnityTest]
        public IEnumerator ScheduledLooseBundlesKeepAuthoredQuantitiesAndRejectInventedStockOnResume()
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
                panel.Roster.Advance(4 * ScheduledLootSession.IntervalSeconds);
                var crate = command.DevelopmentScheduledSupplies.FirstOrDefault(bundle =>
                    bundle.IsLooseSupply && UnitInventory.IsDevelopmentConsumable(bundle.MarkerItem?.Definition));
                Assert.That(crate, Is.Not.Null);
                var definition = crate.MarkerItem.Definition;
                var baseline = command.CaptureDevelopmentCheckpoint();
                Assert.That(command.CanResumeDevelopmentCheckpoint(baseline), Is.True);

                var excessive = command.CaptureDevelopmentCheckpoint();
                var row = excessive.ScheduledSupplies.Single(bundle => bundle.id == crate.EntityId.ToString("N"));
                row.items = row.items.Append(new ItemInstance(definition).CaptureItem(0)).ToArray();
                Assert.That(command.CanResumeDevelopmentCheckpoint(excessive), Is.False, "One pile exceeds the catalog bundle size.");

                var duplicated = command.CaptureDevelopmentCheckpoint();
                var extra = SupplyCrate.CreateBundle(crate.Position, definition, crate.ItemCount, crate.PickupDistance,
                    SupplySource.ScheduledFarmQa);
                duplicated.ScheduledSupplies = duplicated.ScheduledSupplies
                    .Append(extra.CaptureSupply(0, row.floor)).ToArray();
                Assert.That(command.CanResumeDevelopmentCheckpoint(duplicated), Is.False,
                    "A correctly sized extra pile still exceeds the successful generation ledger.");

                var picked = crate.MarkerItem.InstanceId;
                var inventory = command.DevelopmentSkillMember.Inventory;
                Assert.That(crate.Take(inventory, true, crate.Position), Is.EqualTo(SupplyActionResult.Collected));
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                Assert.That(command.DevelopmentScheduledSupplies.Any(bundle => bundle.EntityId == crate.EntityId), Is.False);
                inventory = command.DevelopmentSkillMember.Inventory;
                Assert.That(Enumerable.Range(0, inventory.Capacity).SelectMany(inventory.ItemsAt)
                    .Any(item => item.InstanceId == picked), Is.True);
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }
        }

        [UnityTest]
        public IEnumerator FixedStationRotationsReplayAfterPauseAndKeepLifetimeTierThreeCaps()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            Assert.That(panel.Roster.Add("infiltration-specialist"), Is.EqualTo(FormationIssue.None));
            Assert.That(panel.TryStartTraining(), Is.True);
            Assert.That(command.DevelopmentScheduledSupplies, Is.Empty);
            panel.Roster.Advance(209 - command.TrainingEnvironment.Elapsed);
            command.SetDevelopmentTrainingPaused(true);
            try
            {
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                yield return null;
                Assert.That(command.TrainingEnvironment.Elapsed, Is.EqualTo(209).Within(.001));
                Assert.That(command.DevelopmentScheduledSupplies, Is.Empty);
                command.SetDevelopmentTrainingPaused(false);
                panel.Roster.Advance(1.25);
                var first = Describe(command);
                Assert.That(first, Is.Not.Empty);
                Assert.That(command.DevelopmentScheduledSupplies.All(crate => crate.MarkerItem.Definition.Level <= 1), Is.True);

                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                Assert.That(command.DevelopmentTrainingPaused, Is.True);
                Assert.That(command.DevelopmentScheduledSupplies, Is.Empty);
                command.SetDevelopmentTrainingPaused(false);
                panel.Roster.Advance(1.25);
                Assert.That(Describe(command), Is.EqualTo(first));
                var initialIds = command.DevelopmentScheduledSupplies.Select(crate => crate.EntityId).ToArray();

                Assert.That(ScheduledLootSession.TierAt(899, 99), Is.EqualTo(1));
                Assert.That(ScheduledLootSession.TierAt(900, 99), Is.EqualTo(2));
                Assert.That(ScheduledLootSession.TierAt(1799, 99), Is.EqualTo(2));
                Assert.That(ScheduledLootSession.TierAt(1800, 99), Is.EqualTo(3));
                panel.Roster.Advance(1800 - command.TrainingEnvironment.Elapsed);
                Assert.That(command.DevelopmentScheduledSupplies.All(crate => crate.MarkerItem.Definition.Level <= 2), Is.True);
                Assert.That(command.DevelopmentScheduledSupplies.Any(crate => crate.MarkerItem.Definition.Level == 2), Is.True);

                panel.Roster.Advance(30 * ScheduledLootSession.IntervalSeconds);
                var tierThree = new[] { "armor.special-suit", "armor.heavy" };
                foreach (string id in tierThree)
                    Assert.That(panel.Roster.SupplySchedule.GeneratedTierThree(id), Is.EqualTo(2), id);
                Assert.That(command.DevelopmentScheduledSupplies.Select(crate => crate.EntityId), Is.SupersetOf(initialIds));

                var mobility = command.DevelopmentScheduledSupplies.First(crate => crate.MarkerItem.Definition.Id == "mobility-up");
                var navigation = command.DevelopmentTrainingUnits[0].Navigation;
                Assert.That(navigation.Agent.Warp(mobility.Position), Is.True);
                var member = command.DevelopmentSkillMember;
                double originalMove = member.Move;
                Assert.That(mobility.Take(member.Inventory, true, navigation.transform.position),
                    Is.EqualTo(SupplyActionResult.Collected));
                int slot = Enumerable.Range(0, member.Inventory.Capacity)
                    .Single(i => member.Inventory.At(i)?.Definition.Id == "mobility-up");
                var item = member.Inventory.At(slot).Definition;
                Assert.That(command.UseDevelopmentItem(slot), Is.EqualTo(SupplyActionResult.Treating));
                panel.Roster.Advance(item.UseTime);
                Assert.That(member.Move, Is.EqualTo(originalMove + item.Magnitude).Within(.001));
                panel.Roster.Advance(item.Duration);
                Assert.That(member.Move, Is.EqualTo(originalMove).Within(.001));

                var savedIds = command.DevelopmentScheduledSupplies.Where(crate => !crate.IsEmpty)
                    .Select(crate => crate.EntityId).ToArray();
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                panel.Roster.Advance(ScheduledLootSession.IntervalSeconds);
                var next = Describe(command);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                Assert.That(command.DevelopmentScheduledSupplies.Select(crate => crate.EntityId), Is.EqualTo(savedIds));
                panel.Roster.Advance(ScheduledLootSession.IntervalSeconds);
                Assert.That(Describe(command), Is.EqualTo(next));
                foreach (string id in tierThree) Assert.That(panel.Roster.SupplySchedule.GeneratedTierThree(id), Is.EqualTo(2));
                Assert.That(command.ActiveEncounter, Is.Null);
            }
            finally
            {
                command.SetDevelopmentTrainingPaused(false);
                Object.Destroy(panel);
            }
            yield return null;
        }

        private static (Vector3 Point, string Id, int Count)[] Describe(UnitCommand command) =>
            command.DevelopmentScheduledSupplies.Where(crate => !crate.IsEmpty)
                .Select(crate => (crate.Position, crate.MarkerItem.Definition.Id, crate.ItemCount)).ToArray();
    }
}
