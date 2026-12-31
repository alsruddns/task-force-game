using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace TaskForce.Rts.Tests
{
    public sealed class DevelopmentLogisticsTests
    {
        [Test]
        public void CombinedTierThreeLedgerCountsOnlySuccessfulWorldPlacementAndLooseDelivery()
        {
            const string id = "qa-part.unique";
            var catalog = new[] { new LootCandidate(id, LootGroup.Parts, tier: 3) };
            var rolls = new ScheduledLootSession(catalog, 1, 1, seed: 19);
            int world = 0;
            rolls.Advance(2310, (_, candidate) => candidate.Id == id && world++ == 0
                ? FarmPlacement.Spawned : FarmPlacement.NoPosition);
            Assert.That(rolls.SuccessfulTierThree(id), Is.EqualTo(1));

            var inventory = new UnitInventory(2);
            var part = new ItemInstance(ItemDefinition.Attachment(id, "Test part", 3, new PartStats(PartClass.Frame)));
            Assert.That(rolls.TryDeliverTierThree(id, () => false), Is.False);
            Assert.That(rolls.CombinedTierThree(id), Is.EqualTo(1));
            Assert.That(rolls.TryDeliverTierThree(id, () => inventory.TryStore(part)), Is.True);
            Assert.That(part.Owner, Is.SameAs(inventory));
            Assert.That(inventory.Quantity(0), Is.EqualTo(1));
            Assert.That(rolls.CombinedTierThree(id), Is.EqualTo(2));
            Assert.That(rolls.TryDeliverTierThree(id, () => throw new AssertionException("Already capped")), Is.False);

            var snapshot = JsonUtility.FromJson<ScheduledLootCheckpoint>(JsonUtility.ToJson(rolls.Capture()));
            var restored = ScheduledLootSession.Restore(snapshot, catalog, value => value == id);
            Assert.That(restored, Is.Not.Null);
            Assert.That(restored.CombinedTierThree(id), Is.EqualTo(2));
            restored.Advance(2520, (_, _) => throw new AssertionException("World chooses only eligible items"));
            Assert.That(restored.TryDeliverTierThree(id, () => true), Is.False);

            var savedPart = ItemInstance.FromCheckpoint(part.CaptureItem(0), _ => part.Definition, new HashSet<Guid>(), 0, 0);
            Assert.That(savedPart?.InstanceId, Is.EqualTo(part.InstanceId));
            Assert.That(savedPart?.Definition.Level, Is.EqualTo(3));
            Assert.That(EquipmentContent.ApprovedParts.Count, Is.EqualTo(10));
            Assert.That(EquipmentContent.ApprovedParts.All(DevelopmentSupplySchedule.IsLooseRequestPart), Is.True);
            foreach (var candidate in EquipmentContent.ApprovedParts)
                Assert.That(DevelopmentSupplySchedule.AllowsGearRequest(candidate.Id, 0), Is.EqualTo(candidate.Level == 1));
        }

        [Test]
        public void GearRequestIncludesApprovedCategoriesAndKeepsLegacySavesReadable()
        {
            const double elapsed = 1800;
            Assert.That(DevelopmentSupplySchedule.IsGearRequestGroup(DevelopmentGearGroup.Armor), Is.True);
            Assert.That(DevelopmentSupplySchedule.IsGearRequestGroup((DevelopmentGearGroup)99), Is.False);
            Assert.That(DevelopmentSupplySchedule.IsGearRequestGroup(DevelopmentGearGroup.Parts), Is.True);
            Assert.That(DevelopmentSupplySchedule.RollGearRequest((DevelopmentGearGroup)99, elapsed, new Random(1)), Is.Null);
            var allowed = FarmPolicy.ApprovedArmors.Where(row => DevelopmentSupplySchedule.AllowsGearRequest(row.Id, elapsed)).ToArray();
            Assert.That(allowed.Select(row => (row.Id, row.Tier)), Is.EquivalentTo(new[]
            {
                ("armor.light", 1), ("armor.reinforced", 2), ("armor.special-suit", 3), ("armor.heavy", 3)
            }));
            Assert.That(allowed.All(row => row.IsArmor && row.Group == LootGroup.Equipment &&
                InventoryCatalog.FindPickup(row.Id).Kind == ItemKind.Armor), Is.True);

            var member = new DevelopmentLogistics();
            member.Progression.AwardExperience(100000);
            Assert.That(member.Progression.InvestSkill(GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
            var saved = member.Capture(0);
            saved.Pending = new DevelopmentSupplyOrderCheckpoint
            {
                Slot = GrowthSkill.R, Cost = 100, Cooldown = 300, Remaining = 2, Landing = Vector3.one
            };

            foreach (string id in new[] { "gear.backpack", "gear.energy" })
            {
                Assert.That(DevelopmentSupplySchedule.AllowsGearRequest(id, elapsed), Is.False);
                Assert.That(DevelopmentSupplySchedule.IsLegacyGearRequestItem(id, elapsed), Is.True);
                Assert.That(member.TryScheduleSupply(GrowthSkill.R, Vector3.zero, Vector3.one, 0, point => point,
                    new Random(1), id, elapsed), Is.False);

                saved.Pending.Contents = new[] { (id, 1) };
                var restored = DevelopmentLogistics.Restore(saved, member.Progression, member.Inventory, _ => true,
                    trainingElapsed: elapsed);
                Assert.That(restored, Is.Not.Null);
                Assert.That(restored.SupplyPending, Is.False);
                Assert.That(restored.Energy, Is.EqualTo(saved.Energy));
                Assert.That(restored.SupplyCooldown(GrowthSkill.R, 0), Is.Zero);
            }

            saved.Pending.Contents = new[] { ("armor.light", 1) };
            var armor = DevelopmentLogistics.Restore(saved, member.Progression, member.Inventory, _ => true,
                trainingElapsed: elapsed);
            Assert.That(armor?.PendingGearId, Is.EqualTo("armor.light"));
        }

        [Test]
        public void SharedStorageWithdrawalUsesRecipientStackLimit()
        {
            var logistics = new DevelopmentLogistics();
            var ordinary = new UnitInventory("rifleman", new CombatArmor());
            var locker = UnitInventory.CreateStorage();
            var recovery = InventoryCatalog.FindPickup("energy");
            logistics.Progression.AwardExperience(1000);
            for (int rank = 0; rank < 3; rank++)
                Assert.That(logistics.Progression.InvestSkill(GrowthSkill.Q, rank), Is.EqualTo(InvestmentResult.Applied));

            for (int i = 0; i < recovery.StackLimit; i++)
            {
                Assert.That(logistics.Inventory.TryStore(new ItemInstance(recovery)), Is.True);
                Assert.That(ordinary.TryStore(new ItemInstance(recovery)), Is.True);
            }
            var logisticsItem = new ItemInstance(recovery);
            var ordinaryItem = new ItemInstance(recovery);
            Assert.That(locker.TryStore(logisticsItem), Is.True);
            Assert.That(locker.TryStore(ordinaryItem), Is.True);
            Assert.That(locker.TransferStorageItem(logistics.Inventory, 0), Is.True);
            Assert.That(locker.TransferStorageItem(ordinary, 0), Is.True);
            Assert.That(locker.StorageEmpty, Is.True);
            Assert.That(logistics.Inventory.Quantity(0), Is.EqualTo(recovery.StackLimit + 1));
            Assert.That(logistics.Inventory.ItemsAt(0), Does.Contain(logisticsItem));
            Assert.That(ordinary.Quantity(0), Is.EqualTo(recovery.StackLimit));
            Assert.That(ordinary.At(1), Is.SameAs(ordinaryItem));
            Assert.That(logistics.Inventory.ReserveLimit, Is.EqualTo(UnitInventory.StandardReserveLimit + 10));
            Assert.That(ordinary.ReserveLimit, Is.EqualTo(UnitInventory.StandardReserveLimit));

            var progress = UnitProgression.FromCheckpoint(logistics.Progression.CaptureProgress());
            var resumed = UnitInventory.FromCheckpoint(logistics.Inventory.CaptureInventory(0),
                DevelopmentRoleCatalog.LogisticsRoleId, false, false, InventoryCatalog.FindPickup, new HashSet<Guid>(), 20, progress);
            Assert.That(resumed, Is.Not.Null);
            Assert.That(resumed.TransferStorageItem(locker, 0), Is.True);
            Assert.That(resumed.Quantity(0), Is.EqualTo(recovery.StackLimit));
            Assert.That(locker.TransferStorageItem(resumed, 0), Is.True);
            Assert.That(resumed.Quantity(0), Is.EqualTo(recovery.StackLimit + 1));
            Assert.That(resumed.ItemsAt(0).Any(item => item.InstanceId == logisticsItem.InstanceId), Is.True);
        }

        [Test]
        public void GeneralInventoryUsesLogisticsRankForStacksOverloadAndRestore()
        {
            var state = new DevelopmentLogistics();
            var inventory = state.Inventory;
            var energy = InventoryCatalog.FindPickup("energy");
            var fuel = InventoryCatalog.FindPickup("fuel");
            Assert.That(state.ApprovedStats.Health, Is.EqualTo(300));
            Assert.That(state.Energy, Is.EqualTo(250));
            Assert.That(state.ApprovedStats.Move, Is.EqualTo(3f));
            state.Progression.AwardExperience(1000);

            int[] reserves = { 20, 25, 25, 25 };
            int[] stacks = { 3, 3, 4, 5 };
            for (int rank = 0; rank < 4; rank++)
            {
                Assert.That(state.Progression.InvestSkill(GrowthSkill.Q, rank), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(inventory.ReserveLimit, Is.EqualTo(reserves[rank]));
                Assert.That(inventory.GeneralStackLimit(energy), Is.EqualTo(stacks[rank]));
                Assert.That(inventory.GeneralStackLimit(fuel), Is.EqualTo(2));
            }

            var ally = new UnitInventory("rifleman", new CombatArmor());
            Assert.That(ally.ReserveLimit, Is.EqualTo(15));
            Assert.That(ally.GeneralStackLimit(energy), Is.EqualTo(3));
            var first = new ItemInstance(energy);
            Assert.That(inventory.TryStore(first), Is.True);
            for (int i = 0; i < 4; i++) Assert.That(inventory.TryStore(new ItemInstance(energy)), Is.True);
            Assert.That(inventory.SortGeneral(), Is.True);
            Assert.That(inventory.Quantity(0), Is.EqualTo(5));
            var progress = UnitProgression.FromCheckpoint(state.Progression.CaptureProgress());
            var restored = UnitInventory.FromCheckpoint(inventory.CaptureInventory(0), DevelopmentRoleCatalog.LogisticsRoleId,
                false, false, InventoryCatalog.FindPickup, new HashSet<Guid>(), 10, progress);
            Assert.That(restored.Quantity(0), Is.EqualTo(5));
            Assert.That(restored.At(0).InstanceId, Is.EqualTo(first.InstanceId));
            Assert.That(restored.TransferTo(ally, 0, 4), Is.True);
            Assert.That(ally.Quantity(0), Is.EqualTo(3));
            Assert.That(ally.Quantity(1), Is.EqualTo(1));
            Assert.That(restored.Quantity(0), Is.EqualTo(1));
        }

        [Test]
        public void AutoTransferMovesOneOwnedItemOnlyWhenTheLowestEligibleAllyIsUnique()
        {
            var state = new DevelopmentLogistics();
            var first = AllyWith(2);
            var second = AllyWith(2);
            var source = state.Inventory;
            var item = new ItemInstance(ItemDefinition.Magazine);
            Assert.That(source.TryStore(item), Is.True);
            for (int i = 0; i < 3; i++) Assert.That(source.TryStore(new ItemInstance(ItemDefinition.Magazine)), Is.True);
            Assert.That(state.SetAutoTransfer(true, 0), Is.False);
            state.Progression.AwardExperience(100);
            Assert.That(state.Progression.InvestSkill(GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(state.Progression.InvestSkill(GrowthSkill.Training, 1), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(state.SetAutoTransfer(true, 0), Is.True);
            var allies = new[] { (first, Vector3.right * 9, 1), (second, Vector3.left * 8, 1) };
            Assert.That(state.AdvanceAutoTransfer(.99, Vector3.zero, 1, allies), Is.False);
            Assert.That(state.AdvanceAutoTransfer(1, Vector3.zero, 1, allies), Is.False, "No approved tie-breaker.");
            allies[1] = (second, Vector3.left * 8, 2);
            Assert.That(state.AdvanceAutoTransfer(2, Vector3.zero, 1, allies), Is.True);
            Assert.That(first.ItemsAt(UnitInventory.ReserveSlot), Does.Contain(item));
            Assert.That((source.ReserveCount, first.ReserveCount, second.ReserveCount), Is.EqualTo((3, 3, 2)));
            Assert.That(state.AdvanceAutoTransfer(3, Vector3.zero, 1, allies), Is.False);
            Assert.That(state.SetAutoTransfer(false, 3), Is.True);
            Assert.That(state.Energy, Is.EqualTo(250));

            static UnitInventory AllyWith(int count)
            {
                var ally = new UnitInventory("rifleman", new CombatArmor());
                Assert.That(ally.Drop(UnitInventory.ReserveSlot, 8 - count), Is.Not.Null);
                return ally;
            }
        }

        [Test]
        public void SupplyPlansReusePoolQuantitiesAndChargeOnlyForAcceptedDeliveries()
        {
            var state = new DevelopmentLogistics();
            state.Progression.AwardExperience(1000);
            Assert.That(state.Progression.InvestSkill(GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(state.Progression.InvestSkill(GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
            for (int rank = 0; rank < 4; rank++)
                Assert.That(state.Progression.InvestSkill(GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(state.VeteranBonus, Is.EqualTo((20, .1f)));

            var random = new FirstChoice();
            var point = Vector3.forward * 300;
            Assert.That(state.TryScheduleSupply(GrowthSkill.W, Vector3.zero, point + Vector3.forward, 0, p => p, random), Is.False);
            Assert.That(state.TryScheduleSupply(GrowthSkill.W, Vector3.zero, point, 0, _ => null, random), Is.False);
            Assert.That(state.TryScheduleSupply(GrowthSkill.W, Vector3.zero, point, 0, p => p, random), Is.True);
            state.CancelSupply();
            Assert.That(state.AdvanceSupply(5, (_, _) => throw new InvalidOperationException()), Is.False);
            Assert.That(state.TryScheduleSupply(GrowthSkill.W, Vector3.zero, point, 5, p => p, random), Is.True);
            Assert.That(state.AdvanceSupply(9.99, (_, _) => throw new InvalidOperationException()), Is.False);
            Assert.That(state.AdvanceSupply(10, (landing, rows) =>
            {
                Assert.That(landing, Is.EqualTo(point));
                Assert.That(rows.Count, Is.EqualTo(3));
                Assert.That(rows, Is.All.EqualTo(("ammo.common", 2)));
                return true;
            }), Is.True);
            Assert.That(state.Energy, Is.EqualTo(190));
            Assert.That(state.TryScheduleSupply(GrowthSkill.W, Vector3.zero, point, 162.99, p => p, random), Is.False);
            Assert.That(state.TryScheduleSupply(GrowthSkill.W, Vector3.zero, point, 163, p => p, random), Is.True);
            state.CancelSupply();
            Assert.That(state.TryScheduleSupply(GrowthSkill.E, Vector3.zero, point, 163, p => p, random), Is.True);
            Assert.That(state.AdvanceSupply(168, (_, rows) =>
            {
                Assert.That(rows.Count, Is.EqualTo(2));
                var firstSpecial = FarmPolicy.ApprovedSpecialSupplies[0];
                Assert.That(rows, Is.All.EqualTo((firstSpecial.id, firstSpecial.quantity)));
                return false;
            }), Is.False);
            Assert.That(state.Energy, Is.EqualTo(190));
            Assert.That(state.TryScheduleSupply(GrowthSkill.R, Vector3.zero, point, 169, p => p, random), Is.False);
        }

        private sealed class FirstChoice : Random
        {
            public override int Next(int maxValue) => 0;
        }
    }
}