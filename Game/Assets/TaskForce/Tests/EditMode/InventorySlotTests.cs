using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class InventorySlotTests
    {
        [Test]
        public void ShockGuardUsesExistingReuseCheckpointAndRejectsOutOfRangeCooldown()
        {
            var armor = new ItemInstance(InventoryCatalog.ShockGuard) { ReuseReadyAt = 180 };
            var checkpoint = armor.CaptureItem(1);
            Assert.That(checkpoint.reuseRemaining, Is.EqualTo(179));
            Assert.That(checkpoint.shieldReady, Is.Zero);
            var restored = ItemInstance.FromCheckpoint(checkpoint, InventoryCatalog.FindPickup,
                new System.Collections.Generic.HashSet<System.Guid>(), 100, 0);
            Assert.That(restored.InstanceId, Is.EqualTo(armor.InstanceId));
            Assert.That(restored.ReuseReadyAt, Is.EqualTo(279));
            checkpoint.reuseRemaining = 181;
            Assert.That(ItemInstance.FromCheckpoint(checkpoint, InventoryCatalog.FindPickup,
                new System.Collections.Generic.HashSet<System.Guid>(), 100, 0), Is.Null);
            checkpoint.reuseRemaining = 0;
            restored = ItemInstance.FromCheckpoint(checkpoint, InventoryCatalog.FindPickup,
                new System.Collections.Generic.HashSet<System.Guid>(), 100, 0);
            Assert.That(restored.ReuseReadyAt, Is.Zero);
        }

        [Test]
        public void DamageDisplayMetadataResolvesFromDefinitionAfterLegacyInventoryRoundTrip()
        {
            var original = new UnitInventory("rifleman", new CombatArmor());
            var pack = new ItemInstance(InventoryCatalog.FindPickup("gear.energy"));
            Assert.That(original.TryStore(pack), Is.True);
            string json = JsonUtility.ToJson(original.CaptureInventory(15));
            Assert.That(json, Does.Not.Contain("DamageClassification").And.Not.Contain("Physical"));
            var restored = UnitInventory.FromCheckpoint(JsonUtility.FromJson<InventoryCheckpoint>(json),
                "rifleman", false, false,
                id => id == "armor.basic" ? InventoryCatalog.StartingArmor(new CombatArmor()) : InventoryCatalog.FindPickup(id),
                new System.Collections.Generic.HashSet<System.Guid>(), 30);
            Assert.That(restored, Is.Not.Null);

            var classification = restored.At(UnitInventory.PrimarySlot).Definition.DamageClassification;
            Assert.That((classification.Type, classification.Source, classification.Application,
                classification.Shape, classification.Policy), Is.EqualTo(((GameDamageType?)GameDamageType.Physical,
                GameDamageSource.BasicAttack, GameDamageApplication.Instant, GameDamageShape.Single, GameDamagePolicy.Standard)));
            Assert.That(restored.At(0).InstanceId, Is.EqualTo(pack.InstanceId));
            Assert.That(restored.At(0).Definition.DamageClassification.Type, Is.EqualTo(GameDamageType.None));
            Assert.That(UiText.DamageTooltip(GameDamageType.None), Is.Null);
            Assert.That(UiText.DamageGlyph(null), Is.Null);
        }

        [Test]
        public void LoadedRoundsAndMalfunctionFollowTheItemAndMagazineCapacity()
        {
            var original = new UnitInventory("rifleman", new CombatArmor());
            var destination = new UnitInventory("rifleman", new CombatArmor());
            var primary = original.At(UnitInventory.PrimarySlot);
            Assert.That(primary.LoadedRounds, Is.EqualTo(40));
            Assert.That(original.ReserveCount, Is.EqualTo(8));
            Assert.That(original.TryCommitMagazine(primary), Is.False);
            primary.SpendRound();
            var part = new ItemInstance(EquipmentContent.Find("magazine.extended"));
            primary.ExchangePart(PartClass.Magazine, part);
            Assert.That(primary.MagazineCapacity, Is.EqualTo(60));
            Assert.That(primary.LoadedRounds, Is.EqualTo(39));
            Assert.That(original.TryCommitMagazine(primary), Is.True);
            Assert.That(original.ReserveCount, Is.EqualTo(7));
            Assert.That(primary.LoadedRounds, Is.EqualTo(60));
            primary.ExchangePart(PartClass.Magazine, null);
            Assert.That(primary.LoadedRounds, Is.EqualTo(40));
            primary.SpendRound();
            primary.GameMalfunction = true;
            Assert.That(original.TryCommitMagazine(primary), Is.False);

            destination.Unequip(UnitInventory.PrimarySlot);
            Assert.That(original.TransferTo(destination, UnitInventory.PrimarySlot, 1), Is.True);
            var dropped = destination.Drop(UnitInventory.PrimarySlot, 1)[0];
            Assert.That(dropped, Is.SameAs(primary));
            Assert.That(dropped.LoadedRounds, Is.EqualTo(39));
            Assert.That(dropped.GameMalfunction, Is.True);
            Assert.That(destination.ReserveCount, Is.EqualTo(8));
        }

        [Test]
        public void StartingSlotsAndInstancesAreIndependent()
        {
            var first = Create();
            var second = Create();
            Assert.That(first.TotalSlots, Is.EqualTo(8));
            Assert.That(first.At(0), Is.Null);
            Assert.That(first.Quantity(UnitInventory.ReserveSlot), Is.EqualTo(8));
            Assert.That(first.At(UnitInventory.PrimarySlot).LoadedMagazines, Is.EqualTo(1));
            Assert.That(first.At(UnitInventory.ArmorSlot).Definition.Id, Is.EqualTo("armor.basic"));
            var slots = Enumerable.Range(0, 8).Where(i => first.At(i) != null).ToArray();
            Assert.That(slots.Select(i => first.At(i).InstanceId).Intersect(slots.Select(i => second.At(i).InstanceId)), Is.Empty);
            Assert.That(second.TryStore(first.At(UnitInventory.ReserveSlot)), Is.False);
            Assert.That(first.TryStore(new ItemInstance(ItemDefinition.Magazine)), Is.True);
            Assert.That(second.Quantity(UnitInventory.ReserveSlot), Is.EqualTo(8));
            Assert.That(first.At(8), Is.Null);
        }

        [Test]
        public void StacksFiveAndRejectsConflictingDefinitionsAndFullSupplyPickup()
        {
            var inventory = Create();
            var treatment = new TreatmentDefinition { id = "aid", healthRestored = 150 };
            var cure = new InfectionCureDefinition { id = "cure" };
            for (int i = 0; i < 6; i++) Assert.That(inventory.TryStore(treatment), Is.True);
            Assert.That(inventory.Quantity(0), Is.EqualTo(5));
            Assert.That(inventory.Quantity(1), Is.EqualTo(1));
            Assert.That(inventory.TryStore(cure), Is.True);
            Assert.That(inventory.At(2).Definition.Kind, Is.EqualTo(ItemKind.InfectionCure));
            Assert.That(inventory.TryStore(new TreatmentDefinition { id = "aid", healthRestored = 1 }), Is.False);
            for (int i = 0; i < 14; i++) Assert.That(inventory.TryStore(cure), Is.True);
            Assert.That(inventory.TryStore(cure), Is.False);
            var crate = new SupplyCrate(Vector3.zero, new TreatmentDefinition { id = "different" }, 1);
            Assert.That(crate.Take(inventory, true, Vector3.zero), Is.EqualTo(SupplyActionResult.InventoryFull));
            Assert.That(crate.IsEmpty, Is.False);
            Assert.That(inventory.Quantity(UnitInventory.ReserveSlot), Is.EqualTo(8));
        }

        [Test]
        public void WrongSlotsAndIncompatibleEquipmentAreRejectedAndSwapKeepsOldStateInCrate()
        {
            var rifleman = Create();
            var medic = new UnitInventory("medic", new CombatArmor { defense = 40, shield = 40 });
            var restricted = new ItemInstance(ItemDefinition.Primary("primary.training", "ItemRifle", PrimaryClass.Rifle, "rifleman"));
            Assert.That(medic.TryEquip(restricted, out _), Is.False);
            Assert.That(rifleman.TryStore(restricted), Is.False);
            Assert.That(rifleman.TryEquip(new ItemInstance(ItemDefinition.Magazine), out _), Is.False);
            var old = rifleman.At(UnitInventory.PrimarySlot);
            var crate = new SupplyCrate(Vector3.zero, restricted, 1);
            Assert.That(crate.Take(rifleman, true, Vector3.zero), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(rifleman.At(UnitInventory.PrimarySlot), Is.SameAs(restricted));
            Assert.That(crate.Equipment, Is.SameAs(old.Definition));
            Assert.That(crate.Take(medic, true, Vector3.zero), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(medic.At(UnitInventory.PrimarySlot).InstanceId, Is.EqualTo(old.InstanceId));
            Assert.That(medic.At(UnitInventory.PrimarySlot).LoadedMagazines, Is.EqualTo(1));
            Assert.That(rifleman.Unequip(UnitInventory.ReserveSlot), Is.Null);
        }

        [Test]
        public void SupportPickupPreviewDistinguishesCarriedTotalFromCapacityPerSlot()
        {
            var inventory = Create();
            var treatment = ItemDefinition.ForSupply(new TreatmentDefinition { id = "treatment", healthRestored = 200 });
            Assert.That(inventory.TryStore(new ItemInstance(treatment)), Is.True);
            Assert.That(inventory.TryStore(new ItemInstance(treatment)), Is.True);
            var crate = new SupplyCrate(Vector3.zero,
                new[] { new ItemInstance(treatment), new ItemInstance(treatment) }, 1);
            string counts = UiText.Get("SupplyPreviewCounts", 2, 2, treatment.StackLimit);
            Assert.That(SupplyMarkers.DescribeSupportPickup(crate, inventory), Does.Contain(counts)
                .And.Contain(UiText.Get("EncyclopediaTreatment", treatment.TreatmentHealing))
                .And.Contain(UiText.Get("SupplyPreviewFits")));

            var storage = EquipmentContent.Find("supply-storage");
            for (int i = 1; i < UnitInventory.GeneralSlots; i++)
                Assert.That(inventory.TryStore(new ItemInstance(storage)), Is.True);
            Assert.That(SupplyMarkers.DescribeSupportPickup(crate, inventory), Does.Contain(counts)
                .And.Contain(UiText.Get("InventoryFull")));
            Assert.That(inventory.Count(treatment.Id), Is.EqualTo(2));
            Assert.That(crate.ItemCount, Is.EqualTo(2));
            Assert.That(crate.Revision, Is.Zero);
        }

        [Test]
        public void SupportPickupShowsTheRecipientsLimitAndPreservesRejectedBundles()
        {
            var fuel = EquipmentContent.Find("fuel");
            var first = new ItemInstance(fuel);
            var second = new ItemInstance(fuel);
            var bundle = new SupplyCrate(Vector3.zero, new[] { first, second }, 1);
            var singleItemPack = new UnitInventory(1);
            Assert.That(SupplyMarkers.DescribeSupportPickup(bundle, singleItemPack),
                Does.Contain(UiText.Get("SupplyPreviewCounts", 2, 0, 1)).And.Contain(UiText.Get("InventoryFull")));
            Assert.That(bundle.Take(singleItemPack, true, Vector3.zero), Is.EqualTo(SupplyActionResult.InventoryFull));
            Assert.That(bundle.ItemCount, Is.EqualTo(2));

            var member = Create();
            Assert.That(SupplyMarkers.DescribeSupportPickup(bundle, member),
                Does.Contain(UiText.Get("SupplyPreviewCounts", 2, 0, 2)).And.Contain(UiText.Get("SupplyPreviewFits")));
            Assert.That(bundle.Take(member, true, Vector3.zero), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(member.Drop(0, 2), Is.EqualTo(new[] { first, second }));
        }

        [TestCase("gear.backpack")]
        [TestCase("gear.medical")]
        [TestCase("gear.energy")]
        [TestCase("fuel")]
        public void SupportPickupPreviewUsesRegisteredGearDefinition(string id)
        {
            var item = EquipmentContent.Find(id);
            var pile = new SupplyCrate(Vector3.zero, new[] { new ItemInstance(item) }, 1);
            string effect = id switch
            {
                "gear.backpack" => UiText.Get("EncyclopediaBackpackGear", item.Magnitude),
                "gear.medical" => UiText.Get("EncyclopediaMedicalKit", item.Magnitude, item.Duration, item.Cooldown),
                "fuel" => UiText.Get("EncyclopediaFuel"),
                _ => UiText.Get("EncyclopediaEnergyPack", item.BonusCapacity, item.Magnitude)
            };
            Assert.That(SupplyMarkers.DescribeSupportPickup(pile, Create()), Does.Contain(effect)
                .And.Contain(UiText.Get("SupplyPreviewCounts", 1, 0, item.StackLimit)));
        }

        [Test]
        public void EnergyPackUsesOneActiveInstanceAndPromotesTheRemainingPackOnTransfer()
        {
            var owner = Create();
            var recipient = Create();
            var definition = EquipmentContent.Find("gear.energy");
            var active = new ItemInstance(definition);
            var spare = new ItemInstance(definition);
            Assert.That(definition.Level, Is.EqualTo(2));
            Assert.That(owner.TryStore(active), Is.True);
            Assert.That(owner.TryStore(spare), Is.True);
            Assert.That(owner.ActivePassiveItem(ItemEffect.EnergyPack), Is.SameAs(active));
            Assert.That(owner.PassiveCapacity(ItemEffect.EnergyPack), Is.EqualTo(100));
            Assert.That(owner.Passive(ItemEffect.EnergyPack), Is.EqualTo(1.5f));

            Assert.That(owner.TransferTo(recipient, 0, 1), Is.True);
            Assert.That(owner.ActivePassiveItem(ItemEffect.EnergyPack), Is.SameAs(spare));
            Assert.That(recipient.ActivePassiveItem(ItemEffect.EnergyPack), Is.SameAs(active));
            Assert.That(recipient.PassiveCapacity(ItemEffect.EnergyPack), Is.EqualTo(100));
            Assert.That(recipient.Passive(ItemEffect.EnergyPack), Is.EqualTo(1.5f));
        }

        private static UnitInventory Create() => new("rifleman", new CombatArmor { defense = 40, shield = 40 });
    }
}
