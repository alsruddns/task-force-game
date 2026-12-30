using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class GameStatModifierRegistryTests
    {
        [TestCase(GameDamageType.Physical)]
        [TestCase(GameDamageType.Explosive)]
        [TestCase(GameDamageType.Fire)]
        [TestCase(GameDamageType.Energy)]
        [TestCase(GameDamageType.Infection)]
        [TestCase(GameDamageType.Bleeding)]
        [TestCase(GameDamageType.Environmental)]
        public void RepresentativeTypeSelectsAModifierRegardlessOfDefinitionSource(object representative)
        {
            var type = (GameDamageType)representative;
            var registry = new GameStatModifierRegistry(
                new GameStatModifierRule("synthetic-category", GameStatModifierOwner.Trait, "quick-hands", type, 1.25, 2));
            var traits = new TraitRun(CommonTrait.QuickHands, CommonTrait.None);

            Assert.That(registry.Resolve(new(type, GameDamageSource.Item), traits: traits), Is.EqualTo((1.25, 2d)));
            Assert.That(registry.Resolve(new(type, GameDamageSource.Skill), traits: traits), Is.EqualTo((1.25, 2d)));
            Assert.That(registry.Resolve(new(type, GameDamageSource.Skill)), Is.EqualTo((1d, 0d)));
            Assert.That(registry.Resolve(new(null, GameDamageSource.Skill), traits: traits), Is.EqualTo((1d, 0d)));
            Assert.That(registry.Resolve(new(GameDamageType.None, GameDamageSource.Skill), traits: traits), Is.EqualTo((1d, 0d)));
            Assert.That(GameStatModifierRegistry.Approved.Resolve(new(type), traits: traits), Is.EqualTo((1d, 0d)));
            Assert.That(new GameDamageClassification(null).Type, Is.Not.EqualTo(GameDamageClassification.NonDamaging.Type));
        }

        [Test]
        public void SourceApplicationShapeAndPolicyRemainIndependent()
        {
            const GameDamageType type = GameDamageType.Energy;
            var registry = new GameStatModifierRegistry(
                new("synthetic-general", GameStatModifierOwner.Trait, "quick-hands", type, 1.25, 2),
                new("synthetic-filtered", GameStatModifierOwner.Trait, "quick-hands", type, .5, 3,
                    GameDamageSource.Item, GameDamageApplication.Sustained, GameDamageShape.Area, GameDamagePolicy.DirectHealth));
            var traits = new TraitRun(CommonTrait.QuickHands, CommonTrait.None);

            Assert.That(Read(new(type, GameDamageSource.Item, GameDamageApplication.Sustained,
                GameDamageShape.Area, GameDamagePolicy.DirectHealth)), Is.EqualTo((.625, 5d)));
            Assert.That(Read(new(type, GameDamageSource.Skill, GameDamageApplication.Sustained,
                GameDamageShape.Area, GameDamagePolicy.DirectHealth)), Is.EqualTo((1.25, 2d)));
            Assert.That(Read(new(type, GameDamageSource.Item, GameDamageApplication.Instant,
                GameDamageShape.Area, GameDamagePolicy.DirectHealth)), Is.EqualTo((1.25, 2d)));
            Assert.That(Read(new(type, GameDamageSource.Item, GameDamageApplication.Sustained,
                GameDamageShape.Single, GameDamagePolicy.DirectHealth)), Is.EqualTo((1.25, 2d)));
            Assert.That(Read(new(type, GameDamageSource.Item, GameDamageApplication.Sustained,
                GameDamageShape.Area, GameDamagePolicy.Standard)), Is.EqualTo((1.25, 2d)));
            Assert.That(Read(new(GameDamageType.Fire, GameDamageSource.Item, GameDamageApplication.Sustained,
                GameDamageShape.Area, GameDamagePolicy.DirectHealth)), Is.EqualTo((1d, 0d)));

            (double, double) Read(GameDamageClassification definition) => registry.Resolve(definition, traits: traits);
        }

        [Test]
        public void OwnershipAndCheckpointIdentityResolveEachRegisteredModifierOnce()
        {
            var supply = ItemDefinition.Passive("fixture-passive", "fixture", 1, ItemEffect.None, 0);
            var armor = ItemDefinition.Protective("fixture-equipment", "fixture", 1, 0, 0, 0, 0);
            var registry = new GameStatModifierRegistry(
                new("synthetic-carried", GameStatModifierOwner.CarriedItem, supply.Id, GameDamageType.Fire, 1.25),
                new("synthetic-equipped", GameStatModifierOwner.EquippedItem, armor.Id, GameDamageType.Fire, .5),
                new("synthetic-trait", GameStatModifierOwner.Trait, "quick-hands", GameDamageType.Fire, additive: 2));
            var definition = new GameDamageClassification(GameDamageType.Fire);
            var owner = new UnitInventory("rifleman", new CombatArmor());
            var recipient = new UnitInventory("rifleman", new CombatArmor());
            var traits = new TraitRun(CommonTrait.QuickHands, CommonTrait.None);
            var carried = new ItemInstance(supply);
            Assert.That(owner.TryStore(carried), Is.True);
            Assert.That(owner.TryStore(new ItemInstance(supply)), Is.True);
            Assert.That(registry.Resolve(definition, owner, traits), Is.EqualTo((1.25, 2d)));
            Assert.That(owner.TryEquip(new ItemInstance(armor), out _), Is.True);
            Assert.That(registry.Resolve(definition, owner, traits), Is.EqualTo((.625, 2d)));

            string json = JsonUtility.ToJson(owner.CaptureInventory(10));
            Assert.That(json, Does.Not.Contain("synthetic-carried").And.Not.Contain("Multiplier"));
            var restored = UnitInventory.FromCheckpoint(JsonUtility.FromJson<InventoryCheckpoint>(json),
                "rifleman", false, false, ResolveItem, new HashSet<Guid>(), 20);
            var restoredTraits = TraitRun.FromCheckpoint(traits.CaptureTraits(10), "rifleman", 20);
            Assert.That(restored.At(0).InstanceId, Is.EqualTo(carried.InstanceId));
            Assert.That(registry.Resolve(definition, restored, restoredTraits), Is.EqualTo((.625, 2d)));
            Assert.That(restored.Unequip(UnitInventory.ArmorSlot), Is.Not.Null);
            Assert.That(registry.Resolve(definition, restored, restoredTraits), Is.EqualTo((1.25, 2d)));
            Assert.That(restored.TransferTo(recipient, 0, 1), Is.True);
            Assert.That(registry.Resolve(definition, restored), Is.EqualTo((1.25, 0d)));
            Assert.That(restored.TransferTo(recipient, 1, 1), Is.True);
            Assert.That(registry.Resolve(definition, restored), Is.EqualTo((1d, 0d)));
            Assert.That(registry.Resolve(definition, recipient), Is.EqualTo((1.25, 0d)));
            Assert.That(registry.Resolve(definition, recipient, new TraitRun(CommonTrait.None, CommonTrait.None)),
                Is.EqualTo((1.25, 0d)));

            ItemDefinition ResolveItem(string id) => id == supply.Id ? supply : id == armor.Id ? armor :
                id == "armor.basic" ? InventoryCatalog.StartingArmor(new CombatArmor()) : InventoryCatalog.FindPickup(id);
        }

        [Test]
        public void RegistrationRejectsDuplicateIdsUnapprovedTypesAndUnknownTraits()
        {
            var rule = new GameStatModifierRule("synthetic", GameStatModifierOwner.Trait, "quick-hands", GameDamageType.Fire);
            Assert.Throws<ArgumentException>(() => new GameStatModifierRegistry(rule, rule));
            Assert.Throws<ArgumentException>(() => new GameStatModifierRegistry(
                new GameStatModifierRule("synthetic", GameStatModifierOwner.Trait, "quick-hands", GameDamageType.None)));
            Assert.Throws<ArgumentException>(() => new GameStatModifierRegistry(
                new GameStatModifierRule("synthetic", GameStatModifierOwner.Trait, "unknown", GameDamageType.Fire)));
        }
    }
}
