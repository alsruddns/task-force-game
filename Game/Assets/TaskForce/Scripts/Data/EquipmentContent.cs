using System;
using System.Collections.Generic;
using System.Linq;

namespace TaskForce.Rts
{
    internal enum ItemEffect { None, Energy, HealthUp, Mobility, Guard, Stamina, Flare, FlareTool, Fuel, Backpack, Medical, EnergyPack, Communications, VitalModule, Barricade, PlacedLight, Generator, Campfire, NightVision, SupplyStorage, RestSite, FieldInfirmary, OccupiedStation, EnhancementModule, SmokeArea }
    internal enum PartClass { Optic, Grip, Magazine, Frame, Reload, AmmoModifier }

    [Flags]
    internal enum PartCompatibility
    {
        None = 0, Optic = 1, Grip = 2, Magazine = 4, Frame = 8,
        All = Optic | Grip | Magazine | Frame
    }

    internal readonly struct WeaponStats
    {
        internal readonly int Minimum, Maximum, Range, Capacity;
        internal readonly float Interval;
        internal readonly double ReloadSeconds;
        private readonly PartCompatibility allowedParts;

        internal bool Supports(PartClass part) => (allowedParts & (PartCompatibility)(1 << (int)part)) != 0;

        internal WeaponStats(int minimum, int maximum, int range, int capacity, float interval, double reloadSeconds,
            PartCompatibility parts = PartCompatibility.All)
        {
            Minimum = minimum;
            Maximum = maximum;
            Range = range;
            Capacity = capacity;
            Interval = interval;
            ReloadSeconds = reloadSeconds;
            allowedParts = parts;
        }
    }

    internal readonly struct PartStats
    {
        internal readonly PartClass Class;
        internal readonly int Range, Capacity;
        internal readonly float Critical, Move;

        internal PartStats(PartClass @class, int range = 0, float critical = 0, int capacity = 0, float move = 0)
        {
            Class = @class;
            Range = range;
            Critical = critical;
            Capacity = capacity;
            Move = move;
        }
    }

    internal static class EquipmentContent
    {
        internal const string LightFrameId = "frame.light";
        internal const int LightToolCharges = 3;
        internal const string SmokeGrenadeId = "smoke-grenade";
        // Both world loot and consumable support read this definition through the special-supply table.
        private static readonly ItemDefinition SmokeGrenade = ItemDefinition.Active(SmokeGrenadeId, "ItemSmokeGrenade",
            ItemEffect.SmokeArea, 15, 60, stack: 3, level: 0, useTime: 0, areaMovementSlow: .30f,
            pointRange: 300, supplyBundle: 2);
        internal const double CampfireLifetime = 180;
        internal const int CampfireHealth = 150;
        internal const int MedicalKitDuration = 60;

        internal const string NightVisionId = "gear.night-vision";
        internal const double NightVisionCritical = .10;
        internal const float NightVisionSight = 100;
        internal const string GrenadeId = "grenade", MineId = "mine";
        private static readonly ItemDefinition[] Supplies =
        {
            ItemDefinition.Active("energy", "ItemEnergy", ItemEffect.Energy, 150, stack: 3, previousStack: 5),
            ItemDefinition.Active("health-up", "ItemHealthUp", ItemEffect.HealthUp, 150, 90, stack: 2, previousStack: 5),
            ItemDefinition.Active("mobility-up", "ItemMobilityUp", ItemEffect.Mobility, .2f, 90, stack: 2, previousStack: 5),
            ItemDefinition.Active("guard-up", "ItemGuardUp", ItemEffect.Guard, 20, 30, level: 0),
            ItemDefinition.Active("stamina", "ItemStamina", ItemEffect.Stamina, 50, stack: 2, previousStack: 5),
            ItemDefinition.Active("flare", "ItemFlare", ItemEffect.Flare, 300, 120, stack: 3, previousStack: 5, useTime: 0),
            ItemDefinition.Active("flare-tool", "ItemFlareTool", ItemEffect.FlareTool, 200, 60, stack: 1, useTime: 0, areaMovementSlow: .30f),
            ItemDefinition.Active("fuel", "ItemFuel", ItemEffect.Fuel, 0, stack: 2, previousStack: 5),
            ItemDefinition.InventoryOnly(GrenadeId, "ItemGrenade", 3, GameDamageType.Explosive),
            ItemDefinition.InventoryOnly(MineId, "ItemMine", 3, GameDamageType.Explosive),
            ItemDefinition.Active("barricade", "InstallationBarricade", ItemEffect.Barricade, 500, 2),
            ItemDefinition.Active("placed-light", "InstallationLight", ItemEffect.PlacedLight, 200, 2, stack: 2),
            ItemDefinition.Active("generator", "InstallationGenerator", ItemEffect.Generator, 400, 3, stack: 1),
            ItemDefinition.Active("campfire", "InstallationCampfire", ItemEffect.Campfire, CampfireHealth, 2, stack: 2, level: 0),
            ItemDefinition.Active("rest-site", "InstallationRestSite", ItemEffect.RestSite, 200, 2, stack: 1, level: 0),
            ItemDefinition.Active("field-infirmary", "InstallationFieldInfirmary", ItemEffect.FieldInfirmary, 300, 3, stack: 1, level: 0),
            ItemDefinition.Active("supply-storage", "InstallationSupplyStorage", ItemEffect.SupplyStorage, 400, 3, stack: 1, level: 0)
        };

        internal const string AdvancedOpticId = "optic.advanced";
        internal const string BasicGripId = "grip.basic";
        internal const string AdvancedGripId = "grip.advanced";
        internal const string QuickReloadPartId = "reload.quick";
        internal const string CommonAmmoPartId = "modifier.ammo-common";
        internal const string ShotgunAmmoPartId = "modifier.ammo-shotgun";

        private static readonly ItemDefinition[] Parts =
        {
            ItemDefinition.Attachment("optic.basic", "PartSight", 1, new PartStats(PartClass.Optic, range: 100)),
            ItemDefinition.Attachment("optic.scope", "PartScope", 2, new PartStats(PartClass.Optic, critical: .10f)),
            ItemDefinition.Attachment(AdvancedOpticId, "PartAdvanced", 3, new PartStats(PartClass.Optic, range: 200, critical: .10f)),
            ItemDefinition.Attachment(BasicGripId, "PartGrip", 1, new PartStats(PartClass.Grip, critical: .05f)),
            ItemDefinition.Attachment(AdvancedGripId, "PartAdvancedGrip", 2, new PartStats(PartClass.Grip)),
            ItemDefinition.Attachment("magazine.extended", "PartMagazine", 2, new PartStats(PartClass.Magazine, capacity: 20)),
            ItemDefinition.Attachment(LightFrameId, "PartFrame", 3, new PartStats(PartClass.Frame, move: .1f)),
            ItemDefinition.Attachment(QuickReloadPartId, "PartQuickReload", 1, new PartStats(PartClass.Reload)),
            ItemDefinition.Attachment(CommonAmmoPartId, "PartCommonAmmo", 2, new PartStats(PartClass.AmmoModifier)),
            ItemDefinition.Attachment(ShotgunAmmoPartId, "PartShotgunAmmo", 2, new PartStats(PartClass.AmmoModifier))
        };

        private static readonly ItemDefinition[] CarriedGear =
        {
            ItemDefinition.Passive("gear.backpack", "ItemBackpack", 1, ItemEffect.Backpack, 5),
            ItemDefinition.Active("gear.medical", "ItemMedical", ItemEffect.Medical, 3, MedicalKitDuration, stack: 1, level: 2, cooldown: 180, useTime: 0),
            ItemDefinition.Passive("gear.energy", "ItemEnergyPack", 2, ItemEffect.EnergyPack, 1.5f, bonusCapacity: 100),
            ItemDefinition.Passive("gear.communications", "ItemComms", 2, ItemEffect.Communications, .10f),
            ItemDefinition.Passive("gear.vitals", "ItemVitalModule", 3, ItemEffect.VitalModule, 50),
            ItemDefinition.Passive(NightVisionId, "ItemNightVision", 2, ItemEffect.NightVision, NightVisionSight)
        };

        internal static readonly IReadOnlyList<ItemDefinition> ApprovedParts = Array.AsReadOnly(Parts
            .Where(item => item.Id is "optic.basic" or "optic.scope" or "magazine.extended" or LightFrameId or AdvancedOpticId
                or BasicGripId or AdvancedGripId or QuickReloadPartId or CommonAmmoPartId or ShotgunAmmoPartId).ToArray());

        internal static readonly IReadOnlyList<ItemDefinition> ApprovedOtherGear = Array.AsReadOnly(CarriedGear
            .Where(item => item.Id is "gear.backpack" or "gear.energy" or "gear.medical" or "gear.communications")
            .ToArray());

        internal const string EnhancementModuleId = "gear.enhancement";
        private static readonly ItemDefinition EnhancementModule =
            ItemDefinition.Passive(EnhancementModuleId, "ItemEnhancementModule", 3, ItemEffect.EnhancementModule, 20);
        private static readonly IReadOnlyList<ItemDefinition> OtherGearWithEnhancement =
            Array.AsReadOnly(ApprovedOtherGear.Append(EnhancementModule).ToArray());

        private static readonly IReadOnlyList<ItemDefinition> OtherGearWithNightVision =
            Array.AsReadOnly(OtherGearWithEnhancement.Append(CarriedGear.Single(item => item.Id == NightVisionId)).ToArray());

        internal static IReadOnlyList<ItemDefinition> OtherGearPool(FarmOtherGearVersion version) => version switch
        {
            FarmOtherGearVersion.NightVision => OtherGearWithNightVision,
            FarmOtherGearVersion.Enhancement => OtherGearWithEnhancement,
            _ => ApprovedOtherGear
        };

        internal static ItemDefinition PickApprovedOtherGear(int requestedLevel, Random choices, Func<string, bool> capped,
            FarmOtherGearVersion version = FarmOtherGearVersion.Approved)
        {
            var pool = OtherGearPool(version);
            for (int level = requestedLevel; level >= 1; level--)
            {
                var eligible = pool.Where(item => item.Level == level && (level != 3 || !capped(item.Id))).ToArray();
                if (eligible.Length > 0) return eligible[choices.Next(eligible.Length)];
            }
            return null;
        }

        private static readonly ItemDefinition[][] CarriedGearByLevel = Enumerable.Range(0, 4)
            .Select(level => CarriedGear.Where(item => item.Level == level && item.Id != NightVisionId).ToArray()).ToArray();

        internal static ItemDefinition ProductionCarriedGear(int requestedLevel, int maximumLevel, double tierSample)
        {
            for (int level = Math.Min(requestedLevel, maximumLevel); level >= 1; level--)
            {
                var candidates = CarriedGearByLevel[level];
                if (candidates.Length > 0) return candidates[(int)(tierSample * candidates.Length)];
            }
            return null;
        }

        internal const string OccupiedStationId = "mounted";
        private static readonly ItemDefinition OccupiedStation = ItemDefinition.Active(OccupiedStationId,
            "InstallationOccupiedStation", ItemEffect.OccupiedStation, 300, 2.5f, stack: 1, level: 0);

        internal static bool IsProductionSupportInstallation(string id) =>
            id is "campfire" or "rest-site" or "field-infirmary" or "supply-storage";

        internal static IEnumerable<ItemDefinition> Definitions =>
            Supplies.Concat(Parts).Concat(CarriedGear).Append(EnhancementModule).Append(OccupiedStation).Append(SmokeGrenade);

        internal static ItemDefinition Find(string id) =>
            Array.Find(Supplies, item => item.Id == id) ?? Array.Find(Parts, item => item.Id == id) ??
            Array.Find(CarriedGear, item => item.Id == id) ?? (id == EnhancementModuleId ? EnhancementModule :
                id == OccupiedStationId ? OccupiedStation : id == SmokeGrenadeId ? SmokeGrenade : null);

        internal static IEnumerable<ItemDefinition> Candidates(string category) => category switch
        {
            "optic" => Parts.Where(item => item.Part.Value.Class == PartClass.Optic),
            // Legacy category rolls keep their original pool and draw order.
            "grip" => Parts.Where(item => item.Id == BasicGripId),
            "magazine-part" => Parts.Where(item => item.Part.Value.Class == PartClass.Magazine),
            "stock-frame" => Parts.Where(item => item.Part.Value.Class == PartClass.Frame),
            _ => Array.Empty<ItemDefinition>()
        };

        internal static PrimaryClass RollPrimaryClass(int ticket) =>
            ticket < 40 ? PrimaryClass.Rifle : ticket < 70 ? PrimaryClass.CloseRange :
            ticket < 85 ? PrimaryClass.Support : PrimaryClass.Precision;
    }
}
