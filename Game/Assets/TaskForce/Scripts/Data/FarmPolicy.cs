using System;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    internal struct FarmTierPolicy
    {
        internal const int DefaultLevelTwoAt = 900, DefaultLevelThreeAt = 1800;
        internal const int DefaultLevelTwoChance = 30, DefaultLateLevelTwoChance = 50, DefaultLevelThreeChance = 30;
        internal static FarmTierPolicy Default => new()
        {
            levelTwoAt = DefaultLevelTwoAt, levelThreeAt = DefaultLevelThreeAt, levelTwoChance = DefaultLevelTwoChance,
            lateLevelTwoChance = DefaultLateLevelTwoChance, levelThreeChance = DefaultLevelThreeChance
        };

        public int levelTwoAt, levelThreeAt, levelTwoChance, lateLevelTwoChance, levelThreeChance;

        internal bool Valid => levelTwoAt > 0 && levelThreeAt > levelTwoAt &&
            (uint)levelTwoChance <= 100 && (uint)lateLevelTwoChance <= 100 && (uint)levelThreeChance <= 100 &&
            lateLevelTwoChance + levelThreeChance <= 100;

        internal bool TryRestore(out FarmTierPolicy restored)
        {
            restored = Equals(default(FarmTierPolicy)) ? Default : this;
            return restored.Valid;
        }

        internal int MaximumTierAt(double seconds) => seconds < levelTwoAt ? 1 : seconds < levelThreeAt ? 2 : 3;

        internal int TierAt(double seconds, int roll)
        {
            if ((uint)roll >= 100) throw new ArgumentOutOfRangeException(nameof(roll));
            if (seconds < levelTwoAt) return 1;
            if (seconds < levelThreeAt) return roll < 100 - levelTwoChance ? 1 : 2;
            return roll < 100 - lateLevelTwoChance - levelThreeChance ? 1 : roll < 100 - levelThreeChance ? 2 : 3;
        }
    }

    [Serializable]
    public struct FarmCatalogWeights
    {
        [Range(0, 100)] public int automatic, shotgun, machine, sniper, semiAuto;
        [Range(0, 100)] public int flame, energy, grenade, mortar;

        internal static FarmCatalogWeights Default => new()
        {
            automatic = 35, shotgun = 15, machine = 8, sniper = 8, semiAuto = 8,
            flame = 6, energy = 6, grenade = 8, mortar = 6
        };

        internal bool Valid => (uint)automatic <= 100 && (uint)shotgun <= 100 &&
            (uint)machine <= 100 && (uint)sniper <= 100 && (uint)semiAuto <= 100 &&
            (uint)flame <= 100 && (uint)energy <= 100 && (uint)grenade <= 100 && (uint)mortar <= 100 &&
            automatic + shotgun + machine + sniper + semiAuto + flame + energy + grenade + mortar == 100;

        internal EquipmentCatalogCategory Roll(int ticket)
        {
            if ((uint)ticket >= 100) throw new ArgumentOutOfRangeException(nameof(ticket));
            if ((ticket -= automatic) < 0) return EquipmentCatalogCategory.Automatic;
            if ((ticket -= shotgun) < 0) return EquipmentCatalogCategory.Shotgun;
            if ((ticket -= machine) < 0) return EquipmentCatalogCategory.Machine;
            if ((ticket -= sniper) < 0) return EquipmentCatalogCategory.Sniper;
            if ((ticket -= semiAuto) < 0) return EquipmentCatalogCategory.SemiAuto;
            if ((ticket -= flame) < 0) return EquipmentCatalogCategory.Flamethrower;
            if ((ticket -= energy) < 0) return EquipmentCatalogCategory.EnergyWeapon;
            return ticket < grenade ? EquipmentCatalogCategory.GrenadeLauncher : EquipmentCatalogCategory.Mortar;
        }
    }

    [Serializable]
    public sealed class FarmPolicy
    {
        [Serializable]
        public sealed class Entry
        {
            public string id;
            [Min(1)] public int weight, quantity;

            internal Entry(string id, int weight, int quantity = 1)
            {
                this.id = id;
                this.weight = weight;
                this.quantity = quantity;
            }
        }

        [Serializable]
        public sealed class Group
        {
            public string id;
            [Range(0, 100)] public int earlyChance, lateChance;
            public Entry[] entries;

            internal Group(string id, int earlyChance, int lateChance, params Entry[] entries)
            {
                this.id = id;
                this.earlyChance = earlyChance;
                this.lateChance = lateChance;
                this.entries = entries;
            }
        }

        [Min(1)] public int intervalSeconds = 210, startingRolls = 100, repeatRolls = 75, minimumPerRegion = 5, groupAttempts = 10;
        [Min(1)] public int levelTwoAt = FarmTierPolicy.DefaultLevelTwoAt, levelThreeAt = FarmTierPolicy.DefaultLevelThreeAt;
        [Range(0, 100)] public int levelTwoChance = FarmTierPolicy.DefaultLevelTwoChance;
        [Range(0, 100)] public int lateLevelTwoChance = FarmTierPolicy.DefaultLateLevelTwoChance;
        [Range(0, 100)] public int levelThreeChance = FarmTierPolicy.DefaultLevelThreeChance;

        internal FarmTierPolicy TierPolicy => new()
        {
            levelTwoAt = levelTwoAt, levelThreeAt = levelThreeAt, levelTwoChance = levelTwoChance,
            lateLevelTwoChance = lateLevelTwoChance, levelThreeChance = levelThreeChance
        };
        public FarmCatalogWeights isolatedCatalogWeights = FarmCatalogWeights.Default;

        [Min(0)] public int levelThreeLimit = 2, generatorLimit = 2;

        internal const int DefaultRadioReserveQuantity = 8, DefaultRadioRecoveryQuantity = 2;
        [Range(1, 100)] public int radioReserveQuantity = DefaultRadioReserveQuantity;
        [Range(1, 100)] public int radioTreatmentQuantity = DefaultRadioRecoveryQuantity;
        [Range(1, 100)] public int radioInfectionCureQuantity = DefaultRadioRecoveryQuantity;

        internal static readonly Entry[] ApprovedBasicSupplies =
        {
            new("ammo.common", 25, 2), new("ammo.box", 20), new("treatment", 20, 2),
            new("infection-cure", 15, 2), new("energy", 5, 2), new("health-up", 5),
            new("mobility-up", 5), new("stamina", 5, 2)
        };

        public Entry[] basicSupplies = ApprovedBasicSupplies
            .Select(entry => new Entry(entry.id, entry.weight, entry.quantity)).ToArray();

        private static bool ValidBasicSupplies(Entry[] table) =>
            ValidTable(table) && table.Select(entry => entry.id)
                .SequenceEqual(ApprovedBasicSupplies.Select(entry => entry.id)) &&
            table.All(entry => entry.quantity <= 100);

        internal static bool ValidBasicSupplyWeights(int[] weights) =>
            weights.Length == ApprovedBasicSupplies.Length &&
            weights.All(weight => weight is >= 1 and <= 100) && weights.Sum() == 100;

        internal static readonly Entry[] LegacySpecialSupplies =
        {
            new(EquipmentContent.GrenadeId, 30, 2), new("flare", 25, 2), new(EquipmentContent.MineId, 20, 2),
            new("flare-tool", 15), new("fuel", 10)
        };

        internal static readonly Entry[] ApprovedSpecialSupplies =
        {
            new(EquipmentContent.GrenadeId, 20, 2), new("flare", 25, 2), new(EquipmentContent.MineId, 15, 2),
            new("flare-tool", 15), new("fuel", 10),
            new(EquipmentContent.SmokeGrenadeId, 15, EquipmentContent.Find(EquipmentContent.SmokeGrenadeId).SupplyBundle)
        };

        internal static readonly LootCandidate[] ApprovedArmors =
        {
            new("armor.basic", LootGroup.Equipment, tier: 1, isArmor: true),
            new("armor.light", LootGroup.Equipment, tier: 1, isArmor: true),
            new("armor.reinforced", LootGroup.Equipment, tier: 2, isArmor: true),
            new("armor.special", LootGroup.Equipment, tier: 2, isArmor: true),
            new("armor.special-suit", LootGroup.Equipment, tier: 3, isArmor: true),
            new("armor.heavy", LootGroup.Equipment, tier: 3, isArmor: true),
            new(InventoryCatalog.ShockGuardId, LootGroup.Equipment, tier: 3, isArmor: true)
        };

        internal static readonly LootCandidate[] ApprovedInstallationLoot =
        {
            new("barricade", LootGroup.Installation, weight: 25, quantity: 2),
            new("placed-light", LootGroup.Installation, weight: 20),
            new("generator", LootGroup.Installation, isGenerator: true, weight: 10),
            new("campfire", LootGroup.Installation, weight: 10),
            new("rest-site", LootGroup.Installation, weight: 10),
            new("field-infirmary", LootGroup.Installation, weight: 10),
            new("supply-storage", LootGroup.Installation, weight: 10),
            new(EquipmentContent.OccupiedStationId, LootGroup.Installation, weight: 5)
        };

        internal static readonly LootCandidate[] InstallationRerolls = ApprovedInstallationLoot
            .Where(candidate => !candidate.IsGenerator && candidate.Id != EquipmentContent.OccupiedStationId).ToArray();
        internal static readonly int InstallationRerollWeight = InstallationRerolls.Sum(candidate => candidate.Weight);

        public Entry[] consumables =
        {
            new("ammo.common", 22, 2), new("ammo.box", 15), new("aid", 15, 2), new("cure", 10, 2),
            new("flare", 4, 2), new("flare-tool", 2), new("grenade", 6, 2), new("mine", 4, 2),
            new("fuel", 2), new("energy", 8, 2), new("health-up", 3), new("mobility-up", 3),
            new("guard-up", 3), new("stamina", 3, 2)
        };
        public Group[] extraGroups =
        {
            new("parts", 70, 100, new Entry("optic", 30), new Entry("grip", 25), new Entry("muzzle", 20),
                new Entry("magazine-part", 15), new Entry("stock-frame", 10)),
            new("gear", 40, 80, new Entry("primary", 55), new Entry("armor", 30), new Entry("passive-gear", 15)),
            new("deployables", 60, 80, new Entry("barricade", 45, 2), new Entry("mounted", 20),
                new Entry("placed-light", 25), new Entry("generator", 10))
        };

        internal bool ValidFor(int regions)
        {
            if (regions < 1 || minimumPerRegion < 1 || intervalSeconds <= 0 ||
                startingRolls < (long)regions * minimumPerRegion || repeatRolls < (long)regions * minimumPerRegion ||
                !TierPolicy.Valid || !isolatedCatalogWeights.Valid || levelThreeLimit < 0 || generatorLimit < 0 ||
                groupAttempts < 1 || !ValidBasicSupplies(basicSupplies) || !ValidTable(consumables) || extraGroups == null || extraGroups.Length != 3) return false;
            var ids = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            foreach (var group in extraGroups)
                if (group == null || string.IsNullOrWhiteSpace(group.id) || !ids.Add(group.id) ||
                    group.earlyChance < 0 || group.lateChance > 100 || group.earlyChance > group.lateChance ||
                    !ValidTable(group.entries)) return false;
            return true;
        }

        private static bool ValidTable(Entry[] table)
        {
            if (table == null) return false;
            var ids = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            long sum = 0;
            foreach (var entry in table)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.id) || !ids.Add(entry.id) ||
                    entry.weight < 1 || entry.quantity < 1) return false;
                sum += entry.weight;
            }
            return sum == 100;
        }
    }
}
