using System;
using System.Collections.Generic;
using System.Linq;

namespace TaskForce.Rts
{
    internal enum ItemKind { Treatment, InfectionCure, Other, Magazine, Primary, Armor, MagazineBox, Active, Passive, Part, CatalogPreview, InventoryOnly }
    internal enum PrimaryClass { None, Rifle, Precision, Support, CloseRange }

    internal sealed class ItemDefinition
    {
        internal string Id { get; }
        internal string LabelKey { get; }
        internal ItemKind Kind { get; }
        internal GameDamageClassification DamageClassification { get; }
        internal bool IsDisplayEquipment => Kind == ItemKind.CatalogPreview && Category != PrimaryClass.None;
        internal bool CanMountInDisplaySlot => IsDisplayEquipment || catalogMountRoles.Count > 0;
        internal bool CanMountCatalogFor(string role) =>
            IsDisplayEquipment ? Compatible(role) : catalogMountRoles.Contains(role);
        internal EquipmentDesignValues? CatalogStats { get; }
        internal EquipmentReviewValues? CatalogReview => Kind == ItemKind.InventoryOnly &&
            ApprovedEquipmentCatalog.TryGet(Id, out var entry) ? entry.ReviewValues : null;
        internal int Level { get; }
        internal int StackLimit { get; }
        internal int CheckpointStackLimit { get; }
        internal bool HasRevisedStackLimit => CheckpointStackLimit > StackLimit;
        internal float UseTime { get; }
        internal bool InstantInMatch => !NeedsPoint && !Reusable &&
            Kind is ItemKind.Active or ItemKind.Treatment or ItemKind.InfectionCure;
        internal float Cooldown { get; }
        internal int BonusCapacity { get; }
        internal bool Reusable => Cooldown > 0;
        internal PrimaryClass Category { get; }
        internal (int Defense, float CriticalDefense, float Shield, float MoveStat, float FixedAreaReduction) Armor { get; }
        internal bool HasTemporaryShield { get; }
        internal bool HasShockGuardEffect => Id == InventoryCatalog.ShockGuardId;
        internal WeaponStats? Weapon { get; }
        internal PartStats? Part { get; }
        internal int DisplayActionFrequencyPercent =>
            Kind == ItemKind.Part && ApprovedEquipmentCatalog.TryGet(Id, out var entry)
                ? entry.PartDesign?.FrequencyPercent ?? 0 : 0;
        internal ItemEffect Effect { get; }
        internal float Magnitude { get; }
        internal float AreaMovementSlow { get; }
        internal float PointRange { get; }
        internal int SupplyBundle { get; }
        internal float Duration { get; }
        internal bool NeedsPoint => Effect is ItemEffect.Flare or ItemEffect.FlareTool or ItemEffect.SmokeArea || Installation.HasValue;
        internal InstallationKind? Installation => Effect switch
        {
            ItemEffect.Barricade => InstallationKind.Barricade,
            ItemEffect.PlacedLight => InstallationKind.Light,
            ItemEffect.Generator => InstallationKind.Generator,
            ItemEffect.Campfire => InstallationKind.Campfire,
            ItemEffect.RestSite => InstallationKind.RestSite,
            ItemEffect.FieldInfirmary => InstallationKind.FieldInfirmary,
            ItemEffect.OccupiedStation => InstallationKind.OccupiedStation,
            ItemEffect.SupplyStorage => InstallationKind.SupplyStorage,
            _ => null
        };
        private readonly string[] roles;
        private readonly IReadOnlyList<string> catalogMountRoles;
        private readonly GeneralItemDefinition supply;
        internal int TreatmentHealing => (supply as TreatmentDefinition)?.healthRestored ?? 0;

        private ItemDefinition(string id, string labelKey, ItemKind kind, int level = 1, int stack = 1,
            PrimaryClass category = PrimaryClass.None, string[] roles = null,
            (int, float, float, float, float) armor = default, bool temporaryShield = false, GeneralItemDefinition supply = null,
            WeaponStats? weapon = null, PartStats? part = null, ItemEffect effect = ItemEffect.None, float magnitude = 0, float duration = 0, int previousStack = 0, float useTime = 1, float cooldown = 0, int bonusCapacity = 0,
            GameDamageClassification? damageClassification = null, EquipmentDesignValues? catalogStats = null,
            float areaMovementSlow = 0, float pointRange = 0, int supplyBundle = 0,
            IReadOnlyList<string> catalogMountRoles = null)
        {
            Id = id;
            LabelKey = labelKey;
            Kind = kind;
            CatalogStats = catalogStats;
            DamageClassification = damageClassification ?? (kind switch
            {
                ItemKind.Primary => GameDamageClassification.BasicPhysical,
                ItemKind.CatalogPreview => default,
                ItemKind.Treatment or ItemKind.InfectionCure or ItemKind.Armor => new(GameDamageType.None, GameDamageSource.Item),
                ItemKind.Active when effect is ItemEffect.Energy or ItemEffect.HealthUp or ItemEffect.Mobility or
                    ItemEffect.Stamina or ItemEffect.Medical => new(GameDamageType.None, GameDamageSource.Item),
                ItemKind.Passive when effect is ItemEffect.Backpack or ItemEffect.EnergyPack or ItemEffect.NightVision =>
                    new(GameDamageType.None, GameDamageSource.Item),
                _ => GameDamageClassification.NonDamaging
            });
            Level = level;
            StackLimit = stack;
            CheckpointStackLimit = Math.Max(stack, previousStack);
            UseTime = useTime;
            Cooldown = cooldown;
            BonusCapacity = bonusCapacity;
            Category = category;
            this.roles = roles == null ? Array.Empty<string>() : (string[])roles.Clone();
            this.catalogMountRoles = catalogMountRoles ?? Array.Empty<string>();
            Armor = armor;
            HasTemporaryShield = temporaryShield;
            Weapon = weapon;
            Part = part;
            Effect = effect;
            Magnitude = magnitude;
            Duration = duration;
            AreaMovementSlow = areaMovementSlow;
            PointRange = pointRange;
            SupplyBundle = supplyBundle;
            this.supply = supply;
        }

        internal static readonly ItemDefinition RecoveredPlacementW =
            new("gear.recovered-placement-w", "SkillDemolitionPlacementW", ItemKind.InventoryOnly);
        internal static readonly ItemDefinition RecoveredPlacementE =
            new("gear.recovered-placement-e", "SkillDemolitionPlacementE", ItemKind.InventoryOnly);

        internal static ItemDefinition ForTrainingStarter(EquipmentCatalogEntry entry) =>
            new(entry.Id, "DevelopmentStartingItemRecord", ItemKind.InventoryOnly, level: entry.Tier);

        internal static ItemDefinition ForTrainingSupplyRecord(EquipmentCatalogEntry entry) =>
            new(entry.Id, entry.English, ItemKind.InventoryOnly, level: entry.Tier,
                catalogMountRoles: entry.IsPart ? null : entry.LuckyDrawRoleIds);

        internal bool Compatible(string role) => roles.Length == 0 || Array.IndexOf(roles, role) >= 0;

        internal bool SupportsInventoryPart(ItemDefinition part)
        {
            if (part?.Part is not PartStats stats) return false;
            if (stats.Class == PartClass.Frame && CanMountInDisplaySlot)
                return part.Id == EquipmentContent.LightFrameId;
            if (Weapon == null && !IsDisplayEquipment) return false;
            return stats.Class switch
            {
                PartClass.Reload => true,
                PartClass.AmmoModifier => part.Id switch
                {
                    EquipmentContent.CommonAmmoPartId => Category is PrimaryClass.Rifle or PrimaryClass.Precision or PrimaryClass.Support,
                    EquipmentContent.ShotgunAmmoPartId => Category == PrimaryClass.CloseRange,
                    _ => false
                },
                _ => Weapon?.Supports(stats.Class) == true
            };
        }
        internal bool IsSupply => Kind is ItemKind.Treatment or ItemKind.InfectionCure or ItemKind.Other;
        internal bool SameDefinition(ItemDefinition other) => ReferenceEquals(this, other) ||
            IsSupply && other.IsSupply && Id == other.Id && Kind == other.Kind && TreatmentHealing == other.TreatmentHealing;
        internal SupplyActionResult CanUse(Combatant actor) => supply?.UnavailableFor(actor) ?? SupplyActionResult.NoTreatment;
        internal SupplyActionResult Use(Combatant actor, Combatant source = null) =>
            supply?.ApplyTo(actor, source) ?? SupplyActionResult.NoTreatment;

        internal static ItemDefinition ForSupply(GeneralItemDefinition source) => source switch
        {
            TreatmentDefinition t when t.IsValid => new(t.id, "ItemTreatment", ItemKind.Treatment, stack: t.id == "treatment" ? 3 : 5,
                previousStack: 5, useTime: t.id == "treatment" ? .5f : 1,
                supply: new TreatmentDefinition { id = t.id, healthRestored = t.healthRestored }),
            InfectionCureDefinition c when c.IsValid => new(c.id, "ItemCure", ItemKind.InfectionCure, stack: c.id == "infection-cure" ? 3 : 5,
                previousStack: 5, useTime: c.id == "infection-cure" ? .5f : 1,
                supply: new InfectionCureDefinition { id = c.id }),
            GeneralItemDefinition other when other.IsValid => new(other.id, "InventoryOther", ItemKind.Other),
            _ => null
        };

        internal static ItemDefinition Protective(string id, string key, int level,
            int defense, float criticalDefense, float shield, float move, float fixedAreaReduction = 0,
            bool temporaryShield = false, float cooldown = 0) =>
            new(id, key, ItemKind.Armor, level, armor: (defense, criticalDefense, shield, move, fixedAreaReduction),
                temporaryShield: temporaryShield, cooldown: cooldown);

        internal static ItemDefinition Primary(string id, string key, PrimaryClass category, params string[] roles) =>
            new(id, key, ItemKind.Primary, category: category, roles: roles);

        internal static ItemDefinition WeaponItem(string id, string key, PrimaryClass category, WeaponStats data, params string[] roles) =>
            new(id, key, ItemKind.Primary, category: category, roles: roles, weapon: data);

        internal static ItemDefinition Preview(EquipmentCatalogEntry entry)
        {
            bool farmDisplay = entry.Status == EquipmentCatalogStatus.FarmDisplay;
            PrimaryClass category = !farmDisplay ? PrimaryClass.None : entry.Category switch
            {
                EquipmentCatalogCategory.Automatic => PrimaryClass.Rifle,
                EquipmentCatalogCategory.Sniper => PrimaryClass.Precision,
                EquipmentCatalogCategory.Shotgun => PrimaryClass.CloseRange,
                EquipmentCatalogCategory.Machine => PrimaryClass.Support,
                _ => PrimaryClass.None
            };
            return new ItemDefinition(entry.Id, farmDisplay ? entry.English : "InventoryCatalogPreview", ItemKind.CatalogPreview,
                level: entry.Tier, category: category, roles: entry.RoleIds.ToArray(),
                damageClassification: category == PrimaryClass.None ? null :
                    new GameDamageClassification(GameDamageType.Physical, GameDamageSource.Item),
                catalogStats: farmDisplay ? entry.DesignValues : null);
        }

        internal static ItemDefinition Attachment(string id, string key, int level, PartStats stats) =>
            new(id, key, ItemKind.Part, level, part: stats);

        internal static ItemDefinition Active(string id, string key, ItemEffect effect, float magnitude, float duration = 0,
            int stack = 5, int level = 1, int previousStack = 0, float cooldown = 0, float useTime = .5f,
            float areaMovementSlow = 0, float pointRange = 0, int supplyBundle = 0) =>
            new(id, key, ItemKind.Active, level: level, stack: stack, effect: effect, magnitude: magnitude, duration: duration,
                previousStack: previousStack, useTime: useTime, cooldown: cooldown, areaMovementSlow: areaMovementSlow,
                pointRange: pointRange, supplyBundle: supplyBundle);

        internal static ItemDefinition InventoryOnly(string id, string key, int stack, GameDamageType damageType) =>
            new(id, key, ItemKind.InventoryOnly, stack: stack, useTime: 0,
                damageClassification: new GameDamageClassification(damageType, GameDamageSource.Item));

        internal static ItemDefinition Passive(string id, string key, int level, ItemEffect effect, float magnitude, int bonusCapacity = 0) =>
            new(id, key, ItemKind.Passive, level, effect: effect, magnitude: magnitude, bonusCapacity: bonusCapacity);

        internal static ItemDefinition Magazine { get; } = new("ammo.common", "ItemMagazine", ItemKind.Magazine, stack: int.MaxValue);
        internal static ItemDefinition MagazineBox { get; } = new("ammo.box", "ItemMagazineBox", ItemKind.MagazineBox);
    }

    internal static class InventoryCatalog
    {
        private static readonly ItemDefinition Rifle = ItemDefinition.WeaponItem("primary.rifle", "ItemRifle", PrimaryClass.Rifle,
            new WeaponStats(90, 100, 250, 40, .4f, 1.5), "rifleman", "medic", "scout", "radio-operator");
        private static readonly ItemDefinition LightRifle = ItemDefinition.WeaponItem("primary.rifle-light", "ItemRifleLight", PrimaryClass.Rifle,
            new WeaponStats(75, 90, 200, 40, .35f, 1.3), "rifleman", "medic", "scout", "radio-operator");
        private static readonly ItemDefinition Precision = ItemDefinition.WeaponItem("primary.precision", "ItemPrecision", PrimaryClass.Precision,
            new WeaponStats(180, 220, 600, 10, 1.2f, 2), "sniper");
        private static readonly ItemDefinition Support = ItemDefinition.WeaponItem("primary.support", "ItemSupport", PrimaryClass.Support,
            new WeaponStats(80, 95, 250, 100, .25f, 3), "machine-gunner");
        private static readonly ItemDefinition CloseRange = ItemDefinition.WeaponItem("primary.close", "ItemCloseRange", PrimaryClass.CloseRange,
            new WeaponStats(140, 170, 120, 8, .8f, 2), "engineer", "riot-control", "javelin");

        internal static readonly ItemDefinition Light = ItemDefinition.Protective("armor.light", "ItemArmorLight", 1, 30, .05f, 30, .1f);
        internal static readonly ItemDefinition Reinforced = ItemDefinition.Protective("armor.reinforced", "ItemArmorReinforced", 2, 60, .1f, 60, -.05f);
        internal const double TemporaryShieldAmount = 300, TemporaryShieldDuration = 3, TemporaryShieldCooldown = 60;
        internal static readonly ItemDefinition Special = ItemDefinition.Protective("armor.special", "ItemArmorSpecial", 2, 45, .05f, 100, 0, temporaryShield: true);
        internal static readonly ItemDefinition SpecialSuit = ItemDefinition.Protective("armor.special-suit", "ItemArmorSpecialSuit", 3, 40, .2f, 100, .15f);

        internal static readonly ItemDefinition HeavyArmor = ItemDefinition.Protective("armor.heavy", "ItemArmorHeavy", 3, 90, .2f, 50, -.1f);

        internal const string ShockGuardId = "armor.shock-guard";
        internal const float ShockGuardRadius = 5, ShockGuardDuration = 2, ShockGuardCooldown = 180;
        internal static readonly ItemDefinition ShockGuard = ItemDefinition.Protective(
            ShockGuardId, "ItemArmorShockGuard", 3, 40, .1f, 50, 0, cooldown: ShockGuardCooldown);

        private static readonly ItemDefinition[] Equipment = { Rifle, LightRifle, Precision, Support, CloseRange, Light, Reinforced, Special, SpecialSuit };

        private static readonly IReadOnlyDictionary<string, ItemDefinition> QaPreviews = ApprovedEquipmentCatalog.Entries
            .Where(entry => entry.Status is EquipmentCatalogStatus.QaPartPreview or EquipmentCatalogStatus.FarmDisplay ||
                (entry.Status == EquipmentCatalogStatus.Pending && entry.DesignValues.HasValue &&
                    Array.TrueForAll(Equipment, existing => existing.Id != entry.Id)))
            .ToDictionary(entry => entry.Id, ItemDefinition.Preview, StringComparer.Ordinal);

        internal static ItemDefinition FindQaPreview(string id) =>
            id != null && QaPreviews.TryGetValue(id, out var definition) ? definition : null;

        internal static readonly IReadOnlyList<ItemDefinition> FarmDisplayEquipment = Array.AsReadOnly(ApprovedEquipmentCatalog.Entries
            .Where(entry => entry.Status == EquipmentCatalogStatus.FarmDisplay).Select(entry => QaPreviews[entry.Id]).ToArray());

        internal static IEnumerable<ItemDefinition> FarmEquipment => Array.AsReadOnly(Equipment);

        internal static ItemDefinition FindPickup(string id) => id switch
        {
            "ammo.common" => ItemDefinition.Magazine,
            "ammo.box" => ItemDefinition.MagazineBox,
            "gear.recovered-placement-w" => ItemDefinition.RecoveredPlacementW,
            "gear.recovered-placement-e" => ItemDefinition.RecoveredPlacementE,
            "armor.heavy" => HeavyArmor,
            ShockGuardId => ShockGuard,
            _ => Array.Find(Equipment, item => item.Id == id) ?? EquipmentContent.Find(id) ??
                FarmDisplayEquipment.FirstOrDefault(item => item.Id == id)
        };

        internal static ItemDefinition StartingPrimary(string role) => role switch
        {
            "medic" or "scout" => LightRifle,
            _ => Array.Find(Equipment, item => item.Kind == ItemKind.Primary && item.Compatible(role))
        };

        internal const string StartingArmorId = "armor.basic";

        internal static ItemDefinition StartingArmor(CombatArmor data) =>
            ItemDefinition.Protective(StartingArmorId, "ItemArmorBasic", 1, data?.defense ?? 0,
                data?.criticalDefense ?? 0, data?.shield ?? 0, 0, data?.fixedAreaReduction ?? 0);
    }

    internal sealed partial class ItemInstance
    {
        internal Guid InstanceId { get; }
        internal ItemDefinition Definition { get; }
        internal int LoadedMagazines { get; private set; }
        internal int MagazineCapacity => (Definition.Weapon?.Capacity ?? 0) +
            (Attached(PartClass.Magazine)?.Definition.Part?.Capacity ?? 0) + (Owner?.MagazineCapacityBonus ?? 0);
        internal int LoadedRounds { get; private set; }
        internal const double GameMalfunctionRecoverySeconds = 1.5;
        private double malfunctionEndsAt;
        internal bool GameMalfunction { get; private set; }

        internal bool BeginGameMalfunction(double now)
        {
            if (GameMalfunction) return false;
            GameMalfunction = true;
            malfunctionEndsAt = now + GameMalfunctionRecoverySeconds;
            return true;
        }

        internal double GameMalfunctionRemaining(double now) =>
            GameMalfunction ? System.Math.Max(0, malfunctionEndsAt - now) : 0;

        internal bool FinishGameMalfunction(double now)
        {
            if (!GameMalfunction || now < malfunctionEndsAt) return false;
            ClearGameMalfunction();
            return true;
        }

        internal void ClearGameMalfunction()
        {
            GameMalfunction = false;
            malfunctionEndsAt = 0;
        }

        internal void RestoreGameMalfunction(double now, double remaining)
        {
            GameMalfunction = true;
            malfunctionEndsAt = now + remaining;
        }

        internal void SpendRound() => LoadedRounds = Math.Max(0, LoadedRounds - 1);

        internal void FillMagazine()
        {
            LoadedMagazines = 1;
            LoadedRounds = MagazineCapacity;
        }
        internal int Charges { get; set; }
        internal double? InstallationMaximum { get; set; }
        internal double? InstallationHealth { get; set; }
        internal double? InstallationEnergy { get; set; }
        internal double ShieldReadyAt { get; set; }
        internal double ReuseReadyAt { get; set; }
        internal double ShieldExpiresAt { get; set; }
        internal double ShieldRemaining { get; set; }
        internal const int PartSlotCount = (int)PartClass.AmmoModifier + 1;
        private readonly ItemInstance[] parts = new ItemInstance[PartSlotCount];

        internal IEnumerable<string> EncyclopediaItemIds()
        {
            yield return Definition.Id;
            foreach (var part in parts)
                if (part != null) yield return part.Definition.Id;
            if (contents != null)
                foreach (var item in contents) yield return item.Definition.Id;
        }

        internal ItemInstance Attached(PartClass part) => parts[(int)part];
        internal ItemInstance ExchangePart(PartClass part, ItemInstance item)
        {
            int index = (int)part;
            var previous = parts[index];
            if (previous != null) previous.Container = null;
            parts[index] = item;
            if (item != null) item.Container = this;
            if (part == PartClass.Magazine) LoadedRounds = Math.Min(LoadedRounds, MagazineCapacity);
            return previous;
        }

        internal (int Range, float Critical, int Capacity, float Move) PartBonuses
        {
            get
            {
                (int range, float critical, int capacity, float move) result = default;
                foreach (var item in parts)
                {
                    if (item?.Definition.Part is not PartStats stats) continue;
                    result.range += stats.Range;
                    result.critical += stats.Critical;
                    result.capacity += stats.Capacity;
                    result.move += stats.Move;
                }
                return result;
            }
        }
        private UnitInventory owner;
        internal UnitInventory Owner
        {
            get => owner;
            set
            {
                owner = value;
                if (owner != null && Definition.Kind == ItemKind.Primary)
                    LoadedRounds = Math.Min(LoadedRounds, MagazineCapacity);
            }
        }
        internal ItemInstance Container { get; private set; }
        private readonly List<ItemInstance> contents;
        private bool boxAcquired;

        internal void RecordFirstBoxAcquisition(bool recover)
        {
            if (Definition.Kind != ItemKind.MagazineBox || boxAcquired) return;
            boxAcquired = true;
            if (!recover) return;
            int bonus = Math.Min(2, UnitInventory.BoxCapacity - BoxCount);
            for (int i = 0; i < bonus; i++) PutMagazine(new ItemInstance(ItemDefinition.Magazine));
        }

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

        internal ItemInstance(ItemDefinition definition, int loadedMagazines = 0, Guid? restoredId = null)
        {
            InstanceId = restoredId ?? Guid.NewGuid();
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            if (loadedMagazines < 0 || loadedMagazines > (definition.Kind == ItemKind.Primary ? 1 : 0))
                throw new ArgumentOutOfRangeException(nameof(loadedMagazines));
            if (loadedMagazines == 1) FillMagazine();
            Charges = definition.Effect == ItemEffect.FlareTool ? EquipmentContent.LightToolCharges : 0;
            if (definition.Kind != ItemKind.MagazineBox) return;
            contents = new List<ItemInstance>(UnitInventory.BoxCapacity);
            if (restoredId.HasValue) return;
            for (int i = 0; i < UnitInventory.StartingBoxQuantity; i++)
                PutMagazine(new ItemInstance(ItemDefinition.Magazine));
        }
    }
}
