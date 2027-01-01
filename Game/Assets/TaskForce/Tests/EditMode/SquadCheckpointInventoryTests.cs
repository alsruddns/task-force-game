using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class SquadCheckpointInventoryTests
    {
        [Test]
        public void SandboxGeneratorPlacementRequiresTheExpectedKitAndConsumesItOnlyOnSuccess()
        {
            var definition = EquipmentContent.Find("generator");
            Assert.That((definition.Magnitude, definition.Duration, definition.StackLimit), Is.EqualTo((400f, 3f, 1)));
            var inventory = UnitInventory.CreateSandboxPack();
            var kit = new ItemInstance(definition);
            Assert.That(inventory.TryStore(kit), Is.True);
            Assert.That(inventory.TryPlaceSandboxInstallation(0, new ItemInstance(definition),
                _ => throw new System.InvalidOperationException("Unreserved kit")), Is.False);
            Assert.That(inventory.TryPlaceSandboxInstallation(0, kit, _ => false), Is.False);
            Assert.That(inventory.At(0), Is.SameAs(kit));
            Assert.That(inventory.TryPlaceSandboxInstallation(0, kit, _ => true), Is.True);
            Assert.That(inventory.Count(definition.Id), Is.Zero);
        }

        [Test]
        public void ApprovedEquipmentCatalogSeparatesMetadataFromRuntimeAndQa()
        {
            var entries = ApprovedEquipmentCatalog.Entries;
            Assert.That(entries.Select(entry => entry.Id).Distinct().Count(), Is.EqualTo(39));
            Assert.That(entries.Where(entry => entry.DesignValues.HasValue).Select(entry => entry.Id),
                Is.EquivalentTo(entries.Where(entry => !entry.IsPart && entry.Status != EquipmentCatalogStatus.Future)
                    .Select(entry => entry.Id)));
            Assert.That(ApprovedEquipmentCatalog.TryGet("primary.rook", out var rook), Is.True);
            Assert.That(rook.DesignValues.Value.Move, Is.EqualTo(.05f));
            Assert.That(ApprovedEquipmentCatalog.TryGet("primary.sentinel", out var sentinel), Is.True);
            Assert.That(sentinel.DesignValues.Value.ApprovedCriticalPoints, Is.EqualTo(15));
            var display = entries.Where(entry => entry.Status == EquipmentCatalogStatus.FarmDisplay).ToArray();
            Assert.That(display, Has.Length.EqualTo(14));
            Assert.That(display.Where(entry => entry.DesignValues.Value.Move != 0).Select(entry => entry.Id),
                Is.EquivalentTo(new[] { "primary.rook", "primary.tempest" }));
            Assert.That(display.Where(entry => entry.DesignValues.Value.ApprovedCriticalPoints == 10).Select(entry => entry.Id),
                Is.EquivalentTo(new[] { "primary.aegis", "primary.swift" }));
            Assert.That(entries.Count(entry => !entry.IsPart && entry.Status != EquipmentCatalogStatus.Future), Is.EqualTo(19));
            Assert.That(entries.Count(entry => !entry.IsPart && entry.Status == EquipmentCatalogStatus.Future), Is.EqualTo(8));
            Assert.That(entries.Count(entry => entry.IsPart && entry.Status != EquipmentCatalogStatus.Future), Is.EqualTo(10));
            Assert.That(entries.Count(entry => entry.IsPart && entry.Status == EquipmentCatalogStatus.Future), Is.EqualTo(2));
            Assert.That(entries.Where(entry => entry.Status == EquipmentCatalogStatus.QaPart).Select(entry => entry.Id),
                Is.EquivalentTo(new[] { "optic.basic", "optic.scope", "magazine.extended" }));
            foreach (var entry in entries)
            {
                Assert.That(entry.Tier, Is.InRange(1, 3), entry.Id);
                Assert.That(entry.English, Is.Not.Empty, entry.Id);
                Assert.That(entry.Korean, Is.Not.Empty, entry.Id);
                var runtime = InventoryCatalog.FindPickup(entry.Id);
                if (entry.Status == EquipmentCatalogStatus.Future) Assert.That(runtime, Is.Null, entry.Id);
                if (entry.Status == EquipmentCatalogStatus.FarmDisplay)
                {
                    Assert.That(runtime.CatalogStats, Is.EqualTo(entry.DesignValues), entry.Id);
                    if (runtime.CatalogStats.Value.CriticalUnitPending)
                        Assert.That(UiText.DisplayEquipmentTooltip(runtime),
                            Does.Contain(UiText.Get("InventoryAutomaticDesignCritical", runtime.CatalogStats.Value.CriticalPoints)));
                }
                if (entry.Status is EquipmentCatalogStatus.QaPart or EquipmentCatalogStatus.PlayablePart)
                {
                    Assert.That(runtime.Kind, Is.EqualTo(ItemKind.Part), entry.Id);
                    Assert.That(runtime.Level, Is.EqualTo(entry.Tier), entry.Id);
                }
                if (!entry.IsPart && runtime != null)
                {
                    Assert.That(runtime.Id, Is.EqualTo(entry.Id));
                    Assert.That(runtime.Level, Is.EqualTo(entry.Tier));
                    foreach (var role in new[] { "rifleman", "medic", "scout", "radio-operator", "sniper",
                        "engineer", "riot-control", "javelin", "machine-gunner" })
                        Assert.That(runtime.Compatible(role), Is.EqualTo(entry.RoleIds.Contains(role)), role);
                }
            }
        }

        [Test]
        public void PlannedEquipmentResolvesOnlyAsRoleRestrictedQaInventory()
        {
            var registered = ApprovedEquipmentCatalog.Entries
                .Where(entry => !entry.IsPart && InventoryCatalog.FindQaPreview(entry.Id) != null).ToArray();
            Assert.That(registered.Length, Is.EqualTo(14));
            foreach (var entry in registered)
            {
                var preview = InventoryCatalog.FindQaPreview(entry.Id);
                if (entry.Status == EquipmentCatalogStatus.FarmDisplay)
                {
                    Assert.That(InventoryCatalog.FindPickup(entry.Id), Is.SameAs(preview));
                    var expected = entry.Category switch
                    {
                        EquipmentCatalogCategory.Sniper => PrimaryClass.Precision,
                        EquipmentCatalogCategory.Shotgun => PrimaryClass.CloseRange,
                        EquipmentCatalogCategory.Machine => PrimaryClass.Support,
                        _ => PrimaryClass.Rifle
                    };
                    Assert.That(preview.Category, Is.EqualTo(expected));
                }
                else Assert.That(InventoryCatalog.FindPickup(entry.Id), Is.Null);
                Assert.That(preview.Level, Is.EqualTo(entry.Tier));
                Assert.That(preview.Kind, Is.EqualTo(ItemKind.CatalogPreview));
                Assert.That(preview.StackLimit, Is.EqualTo(1));
                Assert.That(preview.Weapon.HasValue, Is.False);
                var compatible = new UnitInventory(entry.RoleIds[0], new CombatArmor());
                Assert.That(compatible.TryStore(new ItemInstance(preview)), Is.True, entry.Id);
                Assert.That(compatible.TryEquip(new ItemInstance(preview), out _), Is.False, entry.Id);
                string incompatible = entry.RoleIds.Contains("sniper") ? "rifleman" : "sniper";
                Assert.That(new UnitInventory(incompatible, new CombatArmor()).TryStore(new ItemInstance(preview)),
                    Is.False, entry.Id);
            }
            Assert.That(InventoryCatalog.FindPickup("primary.rifle-light").Compatible("medic"), Is.True);
            Assert.That(InventoryCatalog.FindQaPreview("primary.rifle-light"), Is.Null);
            Assert.That(InventoryCatalog.FindQaPreview("primary.dusk"), Is.Null);
        }

        [TestCase("primary.vesper", "rifleman")]
        [TestCase("primary.rook", "rifleman")]
        [TestCase("primary.aegis", "rifleman")]
        [TestCase("primary.swift", "rifleman")]
        [TestCase("primary.falcon", "sniper")]
        [TestCase("primary.specter", "sniper")]
        [TestCase("primary.horizon", "sniper")]
        [TestCase("primary.sentinel", "sniper")]
        [TestCase("primary.morrow", "engineer")]
        [TestCase("primary.bastion", "riot-control")]
        [TestCase("primary.reaver", "javelin")]
        [TestCase("primary.rampart", "engineer")]
        [TestCase("primary.tempest", "machine-gunner")]
        [TestCase("primary.cyclone", "machine-gunner")]
        public void DisplayMountRestoresDistinctIdentityAndRejectsOtherRoles(string id, string role)
        {
            var owner = new UnitInventory(role, new CombatArmor());
            var mounted = new ItemInstance(Find(id));
            var saved = owner.CaptureInventory(0);
            saved.displayEquipment = new[] { mounted.CaptureItem(0) };
            var restored = UnitInventory.FromCheckpoint(saved, role, false, false, Find, new HashSet<Guid>(), 0);
            Assert.That(restored, Is.Not.Null);
            Assert.That(restored.ItemForInventoryUi(UnitInventory.PrimarySlot).InstanceId, Is.EqualTo(mounted.InstanceId));
            Assert.That(restored.At(UnitInventory.PrimarySlot).Definition, Is.SameAs(InventoryCatalog.StartingPrimary(role)));
            Assert.That(restored.Count(id), Is.EqualTo(1));
            if (id is "primary.horizon" or "primary.sentinel")
                Assert.That(UiText.DisplayEquipmentTooltip(mounted.Definition), Does.Contain("+15%p"));
            if (id is "primary.reaver" or "primary.rampart" or "primary.cyclone")
                Assert.That(UiText.DisplayEquipmentTooltip(mounted.Definition), Does.Contain("+10%p"));

            string otherRole = role == "sniper" ? "rifleman" : "sniper";
            var other = new UnitInventory(otherRole, new CombatArmor());
            Assert.That(restored.TransferTo(other, UnitInventory.PrimarySlot, 1), Is.False);
            Assert.That(restored.DisplayEquipment.InstanceId, Is.EqualTo(mounted.InstanceId));
            var incompatible = other.CaptureInventory(0);
            incompatible.displayEquipment = saved.displayEquipment;
            Assert.That(UnitInventory.FromCheckpoint(incompatible, otherRole, false, false, Find, new HashSet<Guid>(), 0), Is.Null);

            saved.slots[0].items = saved.displayEquipment;
            Assert.That(UnitInventory.FromCheckpoint(saved, role, false, false, Find, new HashSet<Guid>(), 0), Is.Null);
        }

        [TestCase("rifleman", "primary.rifle")]
        [TestCase("medic", "primary.rifle-light")]
        [TestCase("scout", "primary.rifle-light")]
        [TestCase("radio-operator", "primary.rifle")]
        [TestCase("sniper", "primary.precision")]
        [TestCase("engineer", "primary.close")]
        [TestCase("riot-control", "primary.close")]
        [TestCase("javelin", "primary.close")]
        [TestCase("machine-gunner", "primary.support")]
        public void StartingLoadoutKeepsStableCompatibleItemIds(string role, string id)
        {
            var item = new UnitInventory(role, new CombatArmor()).At(UnitInventory.PrimarySlot);
            Assert.That(item.Definition, Is.SameAs(InventoryCatalog.FindPickup(id)));
            Assert.That(item.Definition.Compatible(role), Is.True);
            if (ApprovedEquipmentCatalog.TryGet(id, out var entry))
                Assert.That(entry.RoleIds.Contains(role), Is.True);
        }

        [TestCase("armor.light", 1, 30, .05f, 30, .1f)]
        [TestCase("armor.reinforced", 2, 60, .1f, 60, -.05f)]
        [TestCase("armor.special", 2, 45, .05f, 100, 0)]
        [TestCase("armor.special-suit", 3, 40, .2f, 100, .15f)]
        [TestCase("armor.heavy", 3, 90, .2f, 50, -.1f)]
        [TestCase("armor.shock-guard", 3, 40, .1f, 50, 0)]
        public void ArmorCatalogPreservesApprovedPassiveMetadata(string id, int level, int defense, float critical,
            float shield, float speed)
        {
            var definition = InventoryCatalog.FindPickup(id);
            Assert.That(definition.Id, Is.EqualTo(id));
            Assert.That(definition.Level, Is.EqualTo(level));
            Assert.That(definition.Armor, Is.EqualTo((defense, critical, shield, speed, 0f)));
            Assert.That(definition.HasTemporaryShield, Is.EqualTo(id == "armor.special"));
            Assert.That(InventoryCatalog.FarmEquipment.Any(item => item.Id == "armor.heavy" || item.Id == "armor.shock-guard"), Is.False);
        }

        [TestCase("armor.basic", 1)]
        [TestCase("armor.light", 1)]
        [TestCase("armor.reinforced", 2)]
        [TestCase("armor.special", 2)]
        [TestCase("armor.special-suit", 3)]
        [TestCase("armor.heavy", 3)]
        [TestCase(InventoryCatalog.ShockGuardId, 3)]
        public void ApprovedArmorRetainsDefinitionAndInstanceThroughEquipmentTransfer(string id, int tier)
        {
            var settings = AssetDatabase.LoadAssetAtPath<RtsPrototypeSettings>("Assets/TaskForce/Data/Map01Settings.asset");
            var starter = settings.combat.coreStartingArmor;
            var basic = InventoryCatalog.StartingArmor(starter);
            Assert.That(basic.Armor, Is.EqualTo((40, 0f, 40f, 0f, 0f)));
            ItemDefinition Resolve(string key) => key == basic.Id ? basic : InventoryCatalog.FindPickup(key);

            var definition = Resolve(id);
            var candidate = FarmPolicy.ApprovedArmors.Single(row => row.Id == id);
            Assert.That((candidate.Tier, candidate.IsArmor), Is.EqualTo((tier, true)));
            Assert.That(definition.Kind, Is.EqualTo(ItemKind.Armor));
            Assert.That(FarmPolicy.ApprovedArmors, Has.Length.EqualTo(7));

            var source = new UnitInventory("rifleman", starter);
            var target = new UnitInventory("medic", starter);
            var armor = new ItemInstance(definition);
            Assert.That(source.TryEquip(armor, out var replaced), Is.True);
            Assert.That(replaced.Definition.Id, Is.EqualTo(basic.Id));
            Assert.That(source.Unequip(UnitInventory.ArmorSlot), Is.SameAs(armor));
            Assert.That(source.TryEquip(armor, out replaced), Is.True);
            Assert.That(replaced, Is.Null);
            Assert.That(source.TransferTo(target, UnitInventory.ArmorSlot, 1), Is.False);
            Assert.That(source.At(UnitInventory.ArmorSlot), Is.SameAs(armor));
            Assert.That(target.Unequip(UnitInventory.ArmorSlot), Is.Not.Null);
            Assert.That(source.TransferTo(target, UnitInventory.ArmorSlot, 1), Is.True);
            Assert.That(source.At(UnitInventory.ArmorSlot), Is.Null);

            var saved = JsonUtility.FromJson<InventoryCheckpoint>(JsonUtility.ToJson(target.CaptureInventory(10)));
            var restored = UnitInventory.FromCheckpoint(saved, "medic", false, false, Resolve, new HashSet<Guid>(), 100);
            var equipped = restored.At(UnitInventory.ArmorSlot);
            Assert.That(equipped.InstanceId, Is.EqualTo(armor.InstanceId));
            Assert.That(equipped.Definition, Is.SameAs(definition));
        }

        [TestCase("rest-site", "RestSite", 200, 2, 1, 10, 3)]
        [TestCase("field-infirmary", "FieldInfirmary", 300, 3, 1, 20, 2)]
        [TestCase("campfire", "Campfire", 150, 2, 2, 100, 1.5f)]
        public void RecoveryInstallationsUseApprovedDefinitions(string id, string type,
            int hp, int seconds, int stack, int radius, float rate)
        {
            var definition = EquipmentContent.Find(id);
            var kind = Enum.Parse<InstallationKind>(type);
            Assert.That(definition.Installation, Is.EqualTo(kind));
            Assert.That(definition.Magnitude, Is.EqualTo(hp));
            Assert.That(definition.Duration, Is.EqualTo(seconds));
            Assert.That(definition.StackLimit, Is.EqualTo(stack));
            Assert.That(FacilityRecoverySettings.Read(null, kind), Is.EqualTo(((float)radius, rate)));
            var inventory = new UnitInventory("rifleman", new CombatArmor());
            for (int count = 0; count <= stack; count++)
                Assert.That(inventory.TryStore(new ItemInstance(definition)), Is.True);
            Assert.That(inventory.Quantity(0), Is.EqualTo(stack));
            Assert.That(inventory.Quantity(1), Is.EqualTo(1));
        }

        [Test]
        public void SupplyStorageUsesEightSlotsAndDefinitionStackLimits()
        {
            var source = new UnitInventory("rifleman", new CombatArmor());
            var storage = UnitInventory.CreateStorage();
            Assert.That(storage.Capacity, Is.EqualTo(8));
            var energy = EquipmentContent.Find("energy");
            for (int available = 0; available < storage.Capacity; available++)
            {
                for (int item = 0; item < energy.StackLimit; item++)
                {
                    Assert.That(source.TryStore(new ItemInstance(energy)), Is.True);
                    Assert.That(source.CanTransferStorageItem(storage, 0), Is.True);
                    Assert.That(source.At(0), Is.Not.Null);
                    Assert.That(source.TransferStorageItem(storage, 0), Is.True);
                }
                Assert.That(storage.Quantity(available), Is.EqualTo(energy.StackLimit));
            }
            var extra = new ItemInstance(energy);
            Assert.That(source.TryStore(extra), Is.True);
            Assert.That(source.CanTransferStorageItem(storage, 0), Is.False);
            Assert.That(source.TransferStorageItem(storage, 0), Is.False);
            Assert.That(source.At(0), Is.SameAs(extra));
            var original = storage.At(0);
            var rows = storage.CaptureInventory(0).slots;
            var restored = UnitInventory.RestoreStorage(rows, Find, new HashSet<Guid>(), 100);
            Assert.That(restored.At(0).InstanceId, Is.EqualTo(original.InstanceId));
            Assert.That(restored.CanTransferStorageItem(source, 0), Is.True);
            Assert.That(restored.TransferStorageItem(source, 0), Is.True);
            Assert.That(source.ItemsAt(0).Select(item => item.InstanceId), Does.Contain(original.InstanceId));
            rows[1].items[0].id = rows[0].items[0].id;
            Assert.That(UnitInventory.RestoreStorage(rows, Find, new HashSet<Guid>(), 100), Is.Null);
        }

        [Test]
        public void SupplyStorageRestoresLegacyFlareStackWithoutRelaxingLiveLimits()
        {
            var legacyFlare = ItemDefinition.Active("flare", "ItemFlare", ItemEffect.Flare, 0, stack: 5);
            var storage = UnitInventory.CreateStorage();
            for (int i = 0; i < 5; i++)
                Assert.That(storage.TryStore(new ItemInstance(legacyFlare)), Is.True);

            var rows = storage.CaptureInventory(20).slots;
            var expectedIds = rows[0].items.Select(item => item.id).ToArray();
            var restored = UnitInventory.RestoreStorage(rows, Find, new HashSet<Guid>(), 100);
            Assert.That(restored, Is.Not.Null);
            Assert.That(restored.ItemsAt(0).Select(item => item.InstanceId.ToString("N")), Is.EqualTo(expectedIds));
            Assert.That(restored.ItemsAt(0).All(item => item.Owner == restored), Is.True);

            var currentFlare = Find("flare");
            Assert.That(restored.GeneralStackLimit(currentFlare), Is.EqualTo(3));
            var extra = new ItemInstance(currentFlare);
            Assert.That(restored.TryStore(extra), Is.True);
            Assert.That(restored.At(1), Is.SameAs(extra));

            rows[0].items = rows[0].items.Append(extra.CaptureItem(100)).ToArray();
            Assert.That(UnitInventory.RestoreStorage(rows, Find, new HashSet<Guid>(), 100), Is.Null);
            rows[0].items = rows[0].items.Take(5).ToArray();
            rows[1].items = new[] { rows[0].items[0] };
            Assert.That(UnitInventory.RestoreStorage(rows, Find, new HashSet<Guid>(), 100), Is.Null);
        }

        [Test]
        public void SupplyStorageRoundTripsOptionalCooldownWithSyntheticConsumable()
        {
            var definition = ItemDefinition.Active("fixture-energy", "ItemEnergy", ItemEffect.Energy, 5, stack: 2, cooldown: 60);
            var item = new ItemInstance(definition) { ReuseReadyAt = 60 };
            var source = new UnitInventory("rifleman", new CombatArmor());
            var storage = UnitInventory.CreateStorage();
            Assert.That(source.TryStore(item), Is.True);
            Assert.That(source.TransferStorageItem(storage, 0), Is.True);
            var saved = storage.CaptureInventory(20).slots;
            var restored = UnitInventory.RestoreStorage(saved, _ => definition, new HashSet<Guid>(), 100);
            Assert.That(restored.TransferStorageItem(source, 0), Is.True);
            Assert.That(source.At(0).InstanceId, Is.EqualTo(item.InstanceId));
            Assert.That(source.At(0).ReuseReadyAt, Is.EqualTo(140));
        }

        [Test]
        public void SupportGearKeepsDistinctItemsAndRejectsInvalidReuseTimers()
        {
            var gear = EquipmentContent.Find("gear.medical");
            Assert.That(gear.Level, Is.EqualTo(2));
            Assert.That(gear.Reusable, Is.True);
            Assert.That(gear.UseTime, Is.Zero);
            Assert.That((gear.Magnitude, gear.Duration, gear.Cooldown), Is.EqualTo((3f, 60f, 180f)));
            var source = new UnitInventory("rifleman", new CombatArmor());
            var recipient = new UnitInventory("rifleman", new CombatArmor());
            var used = new ItemInstance(gear) { ReuseReadyAt = 180 };
            var spare = new ItemInstance(gear);
            Assert.That(source.TryStore(used), Is.True);
            Assert.That(recipient.TryStore(spare), Is.True);
            Assert.That(source.TransferTo(recipient, 0, 1), Is.True);
            var saved = recipient.CaptureInventory(20);
            var restored = UnitInventory.FromCheckpoint(saved, "rifleman", false, false, Find, new HashSet<Guid>(), 100);
            Assert.That(restored, Is.Not.Null);
            Assert.That(restored.At(0).InstanceId, Is.EqualTo(spare.InstanceId));
            Assert.That(restored.At(0).ReuseReadyAt, Is.Zero);
            Assert.That(restored.At(1).InstanceId, Is.EqualTo(used.InstanceId));
            Assert.That(restored.At(1).ReuseReadyAt, Is.EqualTo(260));
            // Existing saves may contain an unfinished .5-second use from before instant activation.
            saved.pendingSlot = 0;
            saved.useRemaining = .25;
            var legacy = UnitInventory.FromCheckpoint(saved, "rifleman", false, false, Find, new HashSet<Guid>(), 100);
            Assert.That(legacy.IsUsing, Is.True);
            Assert.That(legacy.CaptureInventory(100).useRemaining, Is.EqualTo(.25));
            Assert.That(legacy.At(0).InstanceId, Is.EqualTo(spare.InstanceId));
            Assert.That(legacy.At(0).ReuseReadyAt, Is.Zero);

            saved.slots[1].items[0].reuseRemaining = 181;
            Assert.That(UnitInventory.FromCheckpoint(saved, "rifleman", false, false, Find,
                new HashSet<Guid>(), 100), Is.Null);
        }

        [Test]
        public void InstantPointItemDefinitionsKeepOtherSavedUseTimers()
        {
            var marker = InventoryCatalog.FindPickup("flare");
            var tool = InventoryCatalog.FindPickup("flare-tool");
            var energy = InventoryCatalog.FindPickup("energy");
            Assert.That(marker.UseTime, Is.Zero);
            Assert.That(tool.UseTime, Is.Zero);
            Assert.That(energy.UseTime, Is.EqualTo(.5f));

            var inventory = new UnitInventory("rifleman", new CombatArmor());
            var item = new ItemInstance(marker);
            Assert.That(inventory.TryStore(item), Is.True);
            Assert.That(inventory.TryStore(new ItemInstance(energy)), Is.True);
            var saved = inventory.CaptureInventory(20);
            saved.pendingSlot = 1;
            saved.useRemaining = .25;
            var restored = UnitInventory.FromCheckpoint(saved, "rifleman", false, false, Find, new HashSet<Guid>(), 100);
            Assert.That(restored.At(0).InstanceId, Is.EqualTo(item.InstanceId));
            var restoredTimer = restored.CaptureInventory(100);
            Assert.That(restoredTimer.pendingSlot, Is.EqualTo(1));
            Assert.That(restoredTimer.useRemaining, Is.EqualTo(.25));
            Assert.That(restored.CancelUse(), Is.True);
            Assert.That(restored.Count("energy"), Is.EqualTo(1));
            Assert.That(restored.Count("flare"), Is.EqualTo(1));
        }

        [Test]
        public void FuelCargoKeepsTwoPerNewStackAndRestoresExistingIds()
        {
            var definition = InventoryCatalog.FindPickup("fuel");
            Assert.That(definition.Effect, Is.EqualTo(ItemEffect.Fuel));
            Assert.That(definition.StackLimit, Is.EqualTo(2));
            Assert.That(definition.Installation, Is.Null);
            Assert.That(definition.NeedsPoint, Is.False);
            Assert.That(definition.Reusable, Is.False);

            var source = new UnitInventory("rifleman", new CombatArmor());
            var recipient = new UnitInventory("rifleman", new CombatArmor());
            var items = Enumerable.Range(0, 3).Select(_ => new ItemInstance(definition)).ToArray();
            foreach (var item in items)
            {
                var pile = new SupplyCrate(Vector3.zero, new[] { item }, 1, SupplySource.Farm);
                Assert.That(pile.Take(source, true, Vector3.zero), Is.EqualTo(SupplyActionResult.Collected));
                Assert.That(pile.ItemCount, Is.Zero);
            }
            Assert.That(source.ItemsAt(0), Is.EqualTo(items.Take(2)));
            Assert.That(source.At(1), Is.SameAs(items[2]));
            Assert.That(source.MoveGeneral(1, 0, 1), Is.False);
            Assert.That(source.TransferTo(recipient, 0, 2), Is.True);
            var dropped = recipient.Drop(0, 1);
            var ground = new SupplyCrate(Vector3.zero, dropped, 1, SupplySource.Dropped);
            var savedGround = JsonUtility.FromJson<SupplyCheckpoint>(JsonUtility.ToJson(ground.CaptureSupply(20, 1)));
            Assert.That(savedGround.Valid, Is.True);
            var groundItem = ItemInstance.FromCheckpoint(savedGround.items.Single(), Find, new HashSet<Guid>(), 100, 0);
            var restoredGround = SupplyCrate.RestorePreview(savedGround, new[] { groundItem });
            Assert.That(restoredGround.EntityId, Is.EqualTo(ground.EntityId));
            Assert.That(groundItem.InstanceId, Is.EqualTo(dropped[0].InstanceId));
            Assert.That(restoredGround.Take(source, true, Vector3.zero), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(source.Count("fuel"), Is.EqualTo(2));
            Assert.That(recipient.Count("fuel"), Is.EqualTo(1));

            var saved = source.CaptureInventory(20);
            var restored = UnitInventory.FromCheckpoint(saved, "rifleman", false, false, Find, new HashSet<Guid>(), 100);
            Assert.That(restored.Count("fuel"), Is.EqualTo(2));
            for (int slot = 0; slot < UnitInventory.GeneralSlots; slot++)
                Assert.That(restored.ItemsAt(slot).Select(item => item.InstanceId),
                    Is.EqualTo(source.ItemsAt(slot).Select(item => item.InstanceId)));

            var olderStack = Enumerable.Range(0, 5).Select(_ => new ItemInstance(definition).CaptureItem(20)).ToArray();
            saved.slots[0].items = olderStack;
            saved.slots[1].items = Array.Empty<ItemCheckpoint>();
            var older = UnitInventory.FromCheckpoint(saved, "rifleman", false, false, Find, new HashSet<Guid>(), 100);
            Assert.That(older.ItemsAt(0).Select(item => item.InstanceId.ToString("N")), Is.EqualTo(olderStack.Select(item => item.id)));
            Assert.That(older.TryStore(new ItemInstance(definition)), Is.True);
            Assert.That(older.Quantity(0), Is.EqualTo(5));
            Assert.That(older.Quantity(1), Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FieldLightStacksRetainEachIdentityAndStateInLegacyAndCurrentRows(bool distinctState)
        {
            var light = EquipmentContent.Find("placed-light");
            Assert.That(light.StackLimit, Is.EqualTo(2));
            Assert.That(light.CheckpointStackLimit, Is.EqualTo(2));
            var source = new UnitInventory("rifleman", new CombatArmor());
            var first = new ItemInstance(light) { InstallationMaximum = 200, InstallationHealth = 193, InstallationEnergy = 45 };
            var other = new ItemInstance(light)
            {
                InstallationMaximum = 200, InstallationHealth = distinctState ? 197 : 193,
                InstallationEnergy = distinctState ? 210 : 45
            };

            Assert.That(source.TryStore(first), Is.True);
            var oldRow = source.CaptureInventory(10);
            Assert.That(oldRow.slots[0].items.Length, Is.EqualTo(1));
            var legacy = Restore(oldRow);
            Assert.That(State(legacy.At(0)), Is.EqualTo(State(first)));

            Assert.That(legacy.TryStore(other), Is.True);
            Assert.That(legacy.Quantity(0), Is.EqualTo(2));
            var third = new ItemInstance(light);
            Assert.That(legacy.TryStore(third), Is.True);
            Assert.That(legacy.Quantity(1), Is.EqualTo(1));
            Assert.That(legacy.MoveGeneral(1, 0, 1), Is.False);
            Assert.That(legacy.At(1), Is.SameAs(third));

            var current = legacy.CaptureInventory(30);
            var restored = Restore(current);
            Assert.That(restored.ItemsAt(0).Select(State), Is.EqualTo(new[] { State(first), State(other) }));
            Assert.That(restored.Quantity(1), Is.EqualTo(1));
            current.slots[0].items = current.slots[0].items.Append(third.CaptureItem(30)).ToArray();
            current.slots[1].items = Array.Empty<ItemCheckpoint>();
            Assert.That(UnitInventory.FromCheckpoint(current, "rifleman", false, false, Find, new HashSet<Guid>(), 100), Is.Null);

            static UnitInventory Restore(InventoryCheckpoint saved)
            {
                var result = UnitInventory.FromCheckpoint(saved, "rifleman", false, false, Find, new HashSet<Guid>(), 100);
                Assert.That(result, Is.Not.Null);
                return result;
            }

            static (Guid, double?, double?, double?) State(ItemInstance item) =>
                (item.InstanceId, item.InstallationMaximum, item.InstallationHealth, item.InstallationEnergy);
        }

        [Test]
        public void SupportBackpacksRetainExistingNonstackingOverloadThreshold()
        {
            var backpack = EquipmentContent.Find("gear.backpack");
            Assert.That(backpack.Level, Is.EqualTo(1));
            var inventory = new UnitInventory("rifleman", new CombatArmor());
            int baseline = inventory.ReserveLimit;
            Assert.That(inventory.TryStore(new ItemInstance(backpack)), Is.True);
            Assert.That(inventory.TryStore(new ItemInstance(backpack)), Is.True);
            Assert.That(inventory.ReserveLimit, Is.EqualTo(baseline + 5));
            Assert.That(inventory.Drop(0, 1), Is.Not.Null);
            Assert.That(inventory.ReserveLimit, Is.EqualTo(baseline + 5));
        }

        [Test]
        public void SeparateSupplyAssetReusesTreatmentDefinitionAndRestoresById()
        {
            var asset = ScriptableObject.CreateInstance<RtsPrototypeSettings>();
            try
            {
                asset.supplies.treatment = new TreatmentDefinition { id = "test-treatment", healthRestored = 47 };
                var definition = ItemDefinition.ForSupply(asset.supplies.treatment);
                var instance = new ItemInstance(definition);
                var inventory = new UnitInventory("rifleman", new CombatArmor());
                Assert.That(inventory.TryStore(instance), Is.True);

                var same = ItemDefinition.ForSupply(asset.supplies.treatment);
                Assert.That(definition.SameDefinition(same), Is.True);
                var checkpoint = inventory.CaptureInventory(10);
                var restored = UnitInventory.FromCheckpoint(checkpoint, "rifleman", false, false,
                    id => id == same.Id ? same : Find(id), new HashSet<Guid>(), 20);
                Assert.That(restored, Is.Not.Null);
                Assert.That(restored.At(0).InstanceId, Is.EqualTo(instance.InstanceId));
                Assert.That(restored.At(0).Definition.TreatmentHealing, Is.EqualTo(47));

                asset.supplies.treatment.healthRestored = 55;
                Assert.That(definition.TreatmentHealing, Is.EqualTo(47));
                Assert.That(definition.SameDefinition(ItemDefinition.ForSupply(asset.supplies.treatment)), Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(asset); }
        }


        [Test]
        public void ApprovedPartMetadataKeepsLegacyAndFutureEntriesSeparateFromProduction()
        {
            Assert.That(ApprovedEquipmentCatalog.TryGet("grip.basic", out var grip), Is.True);
            Assert.That(grip.PartDesign.Value.FrequencyPercent, Is.EqualTo(10));
            Assert.That(ApprovedEquipmentCatalog.TryGet("optic.advanced", out var optic), Is.True);
            Assert.That(optic.PartDesign.Value.CriticalPoints, Is.EqualTo(10));
            Assert.That(ApprovedEquipmentCatalog.Entries.Count(entry => entry.PartDesign.HasValue), Is.EqualTo(6));
            Assert.That(InventoryCatalog.FindPickup(grip.Id), Is.Not.Null);
            Assert.That(InventoryCatalog.FindPickup(optic.Id), Is.Not.Null);
            Assert.That(InventoryCatalog.FindQaPreview(grip.Id), Is.Null);
            Assert.That(InventoryCatalog.FindQaPreview(optic.Id), Is.Null);

            foreach (var id in new[] { "modifier.ammo-energy", "modifier.ammo-flame" })
            {
                Assert.That(ApprovedEquipmentCatalog.TryGet(id, out var entry), Is.True);
                Assert.That(entry.Status, Is.EqualTo(EquipmentCatalogStatus.Future));
                Assert.That(entry.PartSlot, Is.EqualTo(EquipmentCatalogCategory.AmmoCommon));
                Assert.That(InventoryCatalog.FindPickup(id), Is.Null);
                Assert.That(InventoryCatalog.FindQaPreview(id), Is.Null);
            }
            Assert.That(EquipmentContent.ApprovedParts.Select(part => part.Id),
                Is.EquivalentTo(new[] { "optic.basic", "optic.scope", "optic.advanced", "magazine.extended", "frame.light",
                    EquipmentContent.BasicGripId, EquipmentContent.AdvancedGripId,
                    EquipmentContent.QuickReloadPartId, EquipmentContent.CommonAmmoPartId, EquipmentContent.ShotgunAmmoPartId }));
        }

        [TestCase(EquipmentContent.QuickReloadPartId)]
        [TestCase(EquipmentContent.CommonAmmoPartId)]
        [TestCase(EquipmentContent.ShotgunAmmoPartId)]
        public void UtilityPartResolvesLegacyQaPreviewIdWithoutChangingInstanceIdentity(string id)
        {
            Assert.That(ApprovedEquipmentCatalog.TryGet(id, out var entry), Is.True);
            var legacy = new ItemInstance(ItemDefinition.Preview(entry));
            Assert.That(legacy.Definition.Kind, Is.EqualTo(ItemKind.CatalogPreview));
            var restored = ItemInstance.FromCheckpoint(legacy.CaptureItem(0), Find, new HashSet<Guid>(), 0, 0);
            Assert.That(restored, Is.Not.Null);
            Assert.That(restored.InstanceId, Is.EqualTo(legacy.InstanceId));
            Assert.That(restored.Definition.Kind, Is.EqualTo(ItemKind.Part));
        }

        [TestCase("primary.rifle", true)]
        [TestCase("primary.precision", true)]
        [TestCase("primary.support", true)]
        [TestCase("primary.close", false)]
        [TestCase("primary.vesper", true)]
        [TestCase("primary.morrow", false)]
        public void UtilityPartCompatibilityAndMountedIdentityFollowApprovedInventoryGroups(string hostId, bool common)
        {
            var definition = Find(hostId);
            var host = new ItemInstance(definition);
            var quick = new ItemInstance(Find(EquipmentContent.QuickReloadPartId));
            var commonAmmo = Find(EquipmentContent.CommonAmmoPartId);
            var shotgunAmmo = Find(EquipmentContent.ShotgunAmmoPartId);
            Assert.That(definition.SupportsInventoryPart(quick.Definition), Is.True);
            Assert.That(definition.SupportsInventoryPart(commonAmmo), Is.EqualTo(common));
            Assert.That(definition.SupportsInventoryPart(shotgunAmmo), Is.EqualTo(!common));
            Assert.That(shotgunAmmo.Part.Value.Class, Is.EqualTo(commonAmmo.Part.Value.Class));
            var ammo = new ItemInstance(common ? commonAmmo : shotgunAmmo);
            host.ExchangePart(PartClass.Reload, quick);
            host.ExchangePart(PartClass.AmmoModifier, ammo);
            var row = host.CaptureItem(0);
            var restored = ItemInstance.FromCheckpoint(row, Find, new HashSet<Guid>(), 0, 0);
            Assert.That(restored, Is.Not.Null);
            Assert.That(restored.Attached(PartClass.Reload).InstanceId, Is.EqualTo(quick.InstanceId));
            Assert.That(restored.Attached(PartClass.AmmoModifier).InstanceId, Is.EqualTo(ammo.InstanceId));
            Assert.That(UiText.DisplayPartEffect(quick.Definition), Does.Contain("-0.5"));
            Assert.That(UiText.DisplayPartEffect(ammo.Definition), Does.Contain("+20%"));

            var incompatible = new ItemInstance(common ? shotgunAmmo : commonAmmo).CaptureNestedItem(0);
            row.parts = new[] { incompatible };
            Assert.That(ItemInstance.FromCheckpoint(row, Find, new HashSet<Guid>(), 0, 0), Is.Null);
            row.parts = new[] { ammo.CaptureNestedItem(0), incompatible };
            Assert.That(ItemInstance.FromCheckpoint(row, Find, new HashSet<Guid>(), 0, 0), Is.Null);
        }

        [TestCase("optic.basic", "optic.scope", "Optic")]
        [TestCase(EquipmentContent.BasicGripId, EquipmentContent.AdvancedGripId, "Grip")]
        public void SavedPartsRejectTwoItemsInTheSameAttachmentSlot(string firstId, string secondId, string group)
        {
            var inventory = new UnitInventory("rifleman", new CombatArmor());
            var host = inventory.At(UnitInventory.PrimarySlot).CaptureItem(0);
            var first = new ItemInstance(Find(firstId)).CaptureNestedItem(0);
            var second = new ItemInstance(Find(secondId)).CaptureNestedItem(0);
            host.parts = new[] { first, second };
            Assert.That(ItemInstance.FromCheckpoint(host, Find, new HashSet<Guid>(), 0, 0), Is.Null);
            host.parts = new[] { first };
            var restored = ItemInstance.FromCheckpoint(host, Find, new HashSet<Guid>(), 0, 0);
            Assert.That(restored, Is.Not.Null);
            Assert.That(restored.Attached(Enum.Parse<PartClass>(group)).InstanceId.ToString("N"), Is.EqualTo(first.id));
        }

        [TestCase("optic.basic", 1)]
        [TestCase("optic.scope", 2)]
        [TestCase("optic.advanced", 3)]
        [TestCase("magazine.extended", 2)]
        [TestCase("frame.light", 3)]
        [TestCase(EquipmentContent.BasicGripId, 1)]
        [TestCase(EquipmentContent.AdvancedGripId, 2)]
        [TestCase(EquipmentContent.QuickReloadPartId, 1)]
        [TestCase(EquipmentContent.CommonAmmoPartId, 2)]
        public void ApprovedPartRetainsSingleInventorySlotAndIdentityOnTransferAndRestore(string id, int tier)
        {
            var definition = EquipmentContent.ApprovedParts.Single(item => item.Id == id);
            Assert.That(definition.Level, Is.EqualTo(tier));
            Assert.That(definition.StackLimit, Is.EqualTo(1));
            var source = new UnitInventory("rifleman", new CombatArmor());
            var target = new UnitInventory("rifleman", new CombatArmor());
            var first = new ItemInstance(definition);
            var second = new ItemInstance(definition);
            Assert.That(source.TryStore(first), Is.True);
            Assert.That(source.TryStore(second), Is.True);
            Assert.That(source.At(1), Is.SameAs(second));
            Assert.That(source.TransferTo(target, 0, 1), Is.True);
            Assert.That(source.Count(id), Is.EqualTo(1));
            var restored = UnitInventory.FromCheckpoint(target.CaptureInventory(12), "rifleman", false, false,
                Find, new HashSet<Guid>(), 20);
            Assert.That(restored, Is.Not.Null);
            Assert.That(restored.At(0).Definition, Is.SameAs(definition));
            Assert.That(restored.At(0).InstanceId, Is.EqualTo(first.InstanceId));
        }

        [Test]
        public void BoxAndMountedPartPreserveIdentityWithoutStarterRegrant()
        {
            var inventory = new UnitInventory("rifleman", new CombatArmor());
            var box = new ItemInstance(ItemDefinition.MagazineBox);
            Assert.That(inventory.TryStore(box), Is.True);
            var primary = inventory.At(UnitInventory.PrimarySlot);
            var part = new ItemInstance(InventoryCatalog.FindPickup("magazine.extended"));
            primary.ExchangePart(PartClass.Magazine, part);
            primary.FillMagazine();
            primary.SpendRound();
            var state = inventory.CaptureInventory(12);
            var restored = UnitInventory.FromCheckpoint(state, "rifleman", false, false, Find, new HashSet<Guid>(), 100);
            Assert.That(restored, Is.Not.Null);
            Assert.That(restored.ReserveCount, Is.EqualTo(8));
            Assert.That(restored.At(0).BoxCount, Is.EqualTo(box.BoxCount));
            Assert.That(restored.At(0).BoxContents[0].InstanceId, Is.EqualTo(box.BoxContents[0].InstanceId));
            Assert.That(restored.At(UnitInventory.PrimarySlot).Attached(PartClass.Magazine).InstanceId, Is.EqualTo(part.InstanceId));
            Assert.That(restored.At(UnitInventory.PrimarySlot).LoadedRounds, Is.EqualTo(primary.LoadedRounds));
            state.slots[UnitInventory.ReserveSlot].items[0].id = state.slots[0].items[0].contents[0].id;
            Assert.That(UnitInventory.FromCheckpoint(state, "rifleman", false, false, Find, new HashSet<Guid>(), 100), Is.Null);
            state.slots[UnitInventory.ReserveSlot].items[0].id = "broken";
            Assert.That(UnitInventory.FromCheckpoint(state, "rifleman", false, false, Find, new HashSet<Guid>(), 100), Is.Null);
        }

        [TestCase("treatment", 3, 200, 0)]
        [TestCase("infection-cure", 3, 0, 0)]
        [TestCase("energy", 3, 150, 0)]
        [TestCase("stamina", 2, 50, 0)]
        [TestCase("health-up", 2, 150, 90)]
        [TestCase("mobility-up", 2, .2f, 90)]
        [TestCase("flare", 3, 300, 120)]
        public void SupportItemsEnforcePerSlotLimitsAndKeepFiveItemCheckpoints(string id, int limit, float amount, float duration)
        {
            var definition = id switch
            {
                "treatment" => ItemDefinition.ForSupply(new TreatmentDefinition { id = id, healthRestored = 200 }),
                "infection-cure" => ItemDefinition.ForSupply(new InfectionCureDefinition { id = id }),
                _ => Find(id)
            };
            Assert.That(definition.StackLimit, Is.EqualTo(limit));
            Assert.That(definition.CheckpointStackLimit, Is.EqualTo(5));
            Assert.That(definition.UseTime, Is.EqualTo(id == "flare" ? 0f : .5f));
            Assert.That(id == "treatment" ? definition.TreatmentHealing : definition.Magnitude, Is.EqualTo(amount));
            Assert.That(definition.Duration, Is.EqualTo(duration));

            var inventory = new UnitInventory("rifleman", new CombatArmor());
            for (int i = 0; i < 5; i++) Assert.That(inventory.TryStore(new ItemInstance(definition)), Is.True);
            Assert.That(inventory.Quantity(0), Is.EqualTo(limit));
            var checkpoint = inventory.CaptureInventory(0);
            var items = checkpoint.slots[0].items.Concat(checkpoint.slots[1].items).Concat(checkpoint.slots[2].items).ToArray();
            checkpoint.slots[0].items = items;
            checkpoint.slots[1].items = Array.Empty<ItemCheckpoint>();
            checkpoint.slots[2].items = Array.Empty<ItemCheckpoint>();
            var restored = UnitInventory.FromCheckpoint(checkpoint, "rifleman", false, false,
                key => key == id ? definition : Find(key), new HashSet<Guid>(), 1);
            Assert.That(restored, Is.Not.Null);
            Assert.That(restored.Quantity(0), Is.EqualTo(5));
            Assert.That(restored.ItemsAt(0).Select(item => item.InstanceId.ToString("N")), Is.EqualTo(items.Select(item => item.id)));
            Assert.That(restored.MoveGeneral(0, 1, 1), Is.True);
            Assert.That(restored.MoveGeneral(1, 0, 1), Is.False);
            Assert.That(restored.TryStore(new ItemInstance(definition)), Is.True);
            Assert.That(restored.Quantity(1), Is.EqualTo(2));
            Assert.That(restored.Count(id), Is.EqualTo(6));
            var beforeSort = restored.CaptureInventory(2).slots.Take(UnitInventory.GeneralSlots)
                .SelectMany(slot => slot.items).Select(item => item.id).ToArray();
            Assert.That(restored.SortGeneral(), Is.True);
            var afterSort = restored.CaptureInventory(2).slots.Take(UnitInventory.GeneralSlots).ToArray();
            Assert.That(afterSort.All(slot => slot.items.Length <= limit), Is.True);
            Assert.That(afterSort.SelectMany(slot => slot.items).Select(item => item.id), Is.EquivalentTo(beforeSort));
        }

        [Test]
        public void SortingPreservesLegacyStacksWhenNewLimitsCannotFit()
        {
            var inventory = new UnitInventory("rifleman", new CombatArmor());
            var checkpoint = inventory.CaptureInventory(0);
            var definition = Find("health-up");
            for (int slot = 0; slot < UnitInventory.GeneralSlots; slot++)
                checkpoint.slots[slot].items = Enumerable.Range(0, 5)
                    .Select(_ => new ItemInstance(definition).CaptureItem(0)).ToArray();
            var restored = UnitInventory.FromCheckpoint(checkpoint, "rifleman", false, false, Find, new HashSet<Guid>(), 1);
            Assert.That(restored, Is.Not.Null);
            Assert.That(restored.SortGeneral(), Is.False);
            Assert.That(restored.Count(definition.Id), Is.EqualTo(25));
            Assert.That(restored.TryStore(new ItemInstance(definition)), Is.False);
            Assert.That(restored.CaptureInventory(2).slots.Take(UnitInventory.GeneralSlots)
                .SelectMany(slot => slot.items).Select(item => item.id),
                Is.EqualTo(checkpoint.slots.Take(UnitInventory.GeneralSlots).SelectMany(slot => slot.items).Select(item => item.id)));
        }

        private static ItemDefinition Find(string id) => id == "armor.basic"
            ? InventoryCatalog.StartingArmor(new CombatArmor()) : InventoryCatalog.FindPickup(id);
    }
}
