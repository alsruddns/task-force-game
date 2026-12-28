using System;
using System.Collections.Generic;

namespace TaskForce.Rts
{
    internal enum ItemKind { Treatment, InfectionCure, Other, Magazine, Primary, Armor, MagazineBox }
    internal enum PrimaryClass { None, Rifle, Precision, Support, CloseRange }

    internal sealed class ItemDefinition
    {
        internal string Id { get; }
        internal string LabelKey { get; }
        internal ItemKind Kind { get; }
        internal int Level { get; }
        internal int StackLimit { get; }
        internal PrimaryClass Category { get; }
        internal (int Defense, float CriticalDefense, float Shield, float MoveStat, float FixedAreaReduction) Armor { get; }
        internal bool ActiveEffectPending { get; }
        private readonly string[] roles;
        private readonly GeneralItemDefinition supply;
        private readonly int restore;

        private ItemDefinition(string id, string labelKey, ItemKind kind, int level = 1, int stack = 1,
            PrimaryClass category = PrimaryClass.None, string[] roles = null,
            (int, float, float, float, float) armor = default, bool pending = false, GeneralItemDefinition supply = null)
        {
            Id = id;
            LabelKey = labelKey;
            Kind = kind;
            Level = level;
            StackLimit = stack;
            Category = category;
            this.roles = roles == null ? Array.Empty<string>() : (string[])roles.Clone();
            Armor = armor;
            ActiveEffectPending = pending;
            this.supply = supply;
            restore = (supply as TreatmentDefinition)?.healthRestored ?? 0;
        }

        internal bool Compatible(string role) => roles.Length == 0 || Array.IndexOf(roles, role) >= 0;
        internal bool IsSupply => Kind is ItemKind.Treatment or ItemKind.InfectionCure or ItemKind.Other;
        internal bool SameDefinition(ItemDefinition other) => ReferenceEquals(this, other) ||
            IsSupply && other.IsSupply && Id == other.Id && Kind == other.Kind && restore == other.restore;
        internal SupplyActionResult CanUse(Combatant actor) => supply?.UnavailableFor(actor) ?? SupplyActionResult.NoTreatment;
        internal SupplyActionResult Use(Combatant actor) => supply?.ApplyTo(actor) ?? SupplyActionResult.NoTreatment;

        internal static ItemDefinition ForSupply(GeneralItemDefinition source) => source switch
        {
            TreatmentDefinition t when t.IsValid => new(t.id, "ItemTreatment", ItemKind.Treatment, stack: 5,
                supply: new TreatmentDefinition { id = t.id, healthRestored = t.healthRestored }),
            InfectionCureDefinition c when c.IsValid => new(c.id, "ItemCure", ItemKind.InfectionCure, stack: 5,
                supply: new InfectionCureDefinition { id = c.id }),
            GeneralItemDefinition other when other.IsValid => new(other.id, "InventoryOther", ItemKind.Other),
            _ => null
        };

        internal static ItemDefinition Protective(string id, string key, int level,
            int defense, float criticalDefense, float shield, float move, float fixedAreaReduction = 0, bool pending = false) =>
            new(id, key, ItemKind.Armor, level, armor: (defense, criticalDefense, shield, move, fixedAreaReduction), pending: pending);

        internal static ItemDefinition Primary(string id, string key, PrimaryClass category, params string[] roles) =>
            new(id, key, ItemKind.Primary, category: category, roles: roles);

        internal static ItemDefinition Magazine { get; } = new("ammo.common", "ItemMagazine", ItemKind.Magazine, stack: int.MaxValue);
        internal static ItemDefinition MagazineBox { get; } = new("ammo.box", "ItemMagazineBox", ItemKind.MagazineBox);
    }

    internal static class InventoryCatalog
    {
        private static readonly ItemDefinition Rifle = ItemDefinition.Primary("primary.rifle", "ItemRifle", PrimaryClass.Rifle,
            "rifleman", "medic", "scout", "radio-operator");
        private static readonly ItemDefinition Precision = ItemDefinition.Primary("primary.precision", "ItemPrecision", PrimaryClass.Precision,
            "sniper");
        private static readonly ItemDefinition Support = ItemDefinition.Primary("primary.support", "ItemSupport", PrimaryClass.Support,
            "machine-gunner");
        private static readonly ItemDefinition CloseRange = ItemDefinition.Primary("primary.close", "ItemCloseRange", PrimaryClass.CloseRange,
            "engineer", "riot-control", "javelin");

        internal static readonly ItemDefinition Light = ItemDefinition.Protective("armor.light", "ItemArmorLight", 1, 30, .05f, 30, .1f);
        internal static readonly ItemDefinition Reinforced = ItemDefinition.Protective("armor.reinforced", "ItemArmorReinforced", 2, 60, .1f, 60, -.05f);
        internal static readonly ItemDefinition Special = ItemDefinition.Protective("armor.special", "ItemArmorSpecial", 2, 45, .05f, 100, 0, pending: true);
        internal static readonly ItemDefinition SpecialSuit = ItemDefinition.Protective("armor.special-suit", "ItemArmorSpecialSuit", 3, 90, .2f, 100, .15f);

        private static readonly ItemDefinition[] Equipment = { Rifle, Precision, Support, CloseRange, Light, Reinforced, Special, SpecialSuit };

        internal static IEnumerable<ItemDefinition> FarmEquipment => Array.AsReadOnly(Equipment);

        internal static ItemDefinition FindPickup(string id) => id switch
        {
            "ammo.common" => ItemDefinition.Magazine,
            "ammo.box" => ItemDefinition.MagazineBox,
            _ => Array.Find(Equipment, item => item.Id == id)
        };

        internal static ItemDefinition StartingPrimary(string role) =>
            Array.Find(Equipment, item => item.Kind == ItemKind.Primary && item.Compatible(role));

        internal static ItemDefinition StartingArmor(CombatArmor data) =>
            ItemDefinition.Protective("armor.basic", "ItemArmorBasic", 1, data?.defense ?? 0,
                data?.criticalDefense ?? 0, data?.shield ?? 0, 0, data?.fixedAreaReduction ?? 0);
    }

    internal sealed class ItemInstance
    {
        internal Guid InstanceId { get; } = Guid.NewGuid();
        internal ItemDefinition Definition { get; }
        internal int LoadedMagazines { get; }
        internal UnitInventory Owner { get; set; }
        internal ItemInstance Container { get; private set; }
        private readonly List<ItemInstance> contents;
        internal int BoxCount => contents?.Count ?? 0;
        internal IReadOnlyList<ItemInstance> BoxContents => contents == null ? Array.Empty<ItemInstance>() : contents.AsReadOnly();

        internal void PutMagazine(ItemInstance magazine)
        {
            if (contents == null || BoxCount >= UnitInventory.BoxCapacity || magazine.Definition.Kind != ItemKind.Magazine ||
                magazine.Owner != null || magazine.Container != null) throw new InvalidOperationException("Invalid magazine deposit.");
            magazine.Container = this;
            contents.Add(magazine);
        }

        internal ItemInstance[] EmptyBox()
        {
            var magazines = contents.ToArray();
            contents.Clear();
            foreach (var magazine in magazines) magazine.Container = null;
            return magazines;
        }

        internal ItemInstance(ItemDefinition definition, int loadedMagazines = 0)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            if (loadedMagazines < 0 || loadedMagazines > (definition.Kind == ItemKind.Primary ? 1 : 0))
                throw new ArgumentOutOfRangeException(nameof(loadedMagazines));
            LoadedMagazines = loadedMagazines;
            if (definition.Kind != ItemKind.MagazineBox) return;
            contents = new List<ItemInstance>(UnitInventory.BoxCapacity);
            for (int i = 0; i < UnitInventory.StartingBoxQuantity; i++)
                PutMagazine(new ItemInstance(ItemDefinition.Magazine));
        }
    }
}
