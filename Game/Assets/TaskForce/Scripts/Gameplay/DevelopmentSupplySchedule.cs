using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    internal enum DevelopmentGearGroup { Armor, Parts, CatalogRecords }

    [Serializable]
    internal struct LogisticsGearWeights
    {
        public int catalog, armor, parts;
        internal bool Valid => catalog >= 0 && armor >= 0 && parts >= 0 &&
            (long)catalog + armor + parts is > 0 and <= int.MaxValue;

        internal DevelopmentGearGroup Roll(System.Random random)
        {
            int ticket = random.Next(catalog + armor + parts);
            return ticket < catalog ? DevelopmentGearGroup.CatalogRecords :
                ticket < catalog + armor ? DevelopmentGearGroup.Armor : DevelopmentGearGroup.Parts;
        }
    }

    internal sealed class DevelopmentSupplySchedule
    {
        private const int SeedSalt = 0x51a601;
        private const int LegacyGearCatalog = 0, SupportGearCatalog = 1;
        // Keep the original basic tickets so disallowed results are skipped without rerolling.
        private static IEnumerable<LootCandidate> ReadCommonCatalog() => FarmPolicy.ApprovedBasicSupplies
            .Select(row => new LootCandidate(row.id, LootGroup.Basic, weight: row.weight, quantity: row.quantity))
            .Concat(FarmPolicy.ApprovedSpecialSupplies
                .Select(row => new LootCandidate(row.id, LootGroup.Special, weight: row.weight, quantity: row.quantity)))
            .Concat(FarmPolicy.ApprovedArmors.Where(row => IsTrainingArmor(row.Id)))
            .Concat(FarmPolicy.ApprovedInstallationLoot);

        private static IEnumerable<ItemDefinition> LegacyGear() => EquipmentContent.ApprovedOtherGear
            .Where(item => item.Id is "gear.backpack" or "gear.energy" or "gear.medical");

        private static IEnumerable<LootCandidate> ReadCatalog(int gearCatalog)
        {
            var gear = gearCatalog == LegacyGearCatalog
                ? LegacyGear()
                : EquipmentContent.OtherGearPool(FarmOtherGearVersion.NightVision).Where(UnitCommand.DevelopmentFixedItem);
            return ReadCommonCatalog().Concat(gear.Select(item => new LootCandidate(item.Id, LootGroup.OtherEquipment, tier: item.Level)));
        }

        private readonly int gearCatalog;

        private readonly ScheduledLootSession rolls;
        private readonly Map01Layout map;
        private readonly Vector3[] stations;
        private readonly HashSet<(LootGroup Group, Vector3 Point)> used = new();
        private readonly Func<string, ItemDefinition> resolve;
        private readonly float pickupDistance;
        private long placementCycle = -1;
        internal int Cycles => rolls.Cycles;
        internal FarmTierPolicy TierPolicy => rolls.TierPolicy;
        internal long NextSeconds => rolls.NextSeconds;
        internal int GeneratedTierThree(string id) => rolls.CombinedTierThree(id);
        internal bool TryDeliverTierThree(string id, Func<bool> deliver) => rolls.TryDeliverTierThree(id, deliver);

        internal static bool IsLooseRequestPart(ItemDefinition item) => item?.Kind == ItemKind.Part &&
            EquipmentContent.ApprovedParts.Any(part => part.Id == item.Id);

        private static bool IsTrainingArmor(string id) => id is "armor.light" or "armor.reinforced" or "armor.special-suit" or "armor.heavy";

        internal static bool Allows(ItemDefinition item) =>
            UnitCommand.DevelopmentFixedItem(item) || IsTrainingArmor(item?.Id);

        internal static bool AllowsGearRequest(string id, double elapsed, FarmTierPolicy? tiers = null, bool expandedCatalog = false)
        {
            int tier = RequestTier(id, expandedCatalog);
            return tier > 0 && tier <= (tiers ?? FarmTierPolicy.Default).MaximumTierAt(elapsed);
        }

        private static readonly IReadOnlyDictionary<string, ItemDefinition> CatalogSupplyRecords = ApprovedEquipmentCatalog.Entries
            .Where(entry => entry.IsIsolatedWorldCatalogItem)
            .ToDictionary(entry => entry.Id, ItemDefinition.ForTrainingSupplyRecord, StringComparer.Ordinal);

        internal const string CatalogSupplyRecordSavePrefix = "logistics-record/";

        internal static ItemDefinition ResolveSavedCatalogRecord(string id) =>
            id != null && id.StartsWith(CatalogSupplyRecordSavePrefix, StringComparison.Ordinal)
                ? CatalogSupplyRecord(id.Substring(CatalogSupplyRecordSavePrefix.Length)) : null;

        internal static ItemDefinition CatalogSupplyRecord(string id) =>
            id != null && CatalogSupplyRecords.TryGetValue(id, out var record) ? record : null;

        internal static bool IsCatalogSupplyRecord(ItemDefinition item) =>
            item?.Kind == ItemKind.InventoryOnly && item.SameDefinition(CatalogSupplyRecord(item.Id));

        internal static ItemDefinition PickCatalogRecord(EquipmentCatalogCategory category, int requestedTier,
            System.Random random, Func<string, bool> capped)
        {
            for (int tier = requestedTier; tier >= 1; tier--)
            {
                var eligible = ApprovedEquipmentCatalog.Entries.Where(entry => entry.IsIsolatedWorldCatalogItem &&
                    entry.Category == category && entry.Tier == tier && (tier != 3 || capped?.Invoke(entry.Id) != true)).ToArray();
                if (eligible.Length != 0) return CatalogSupplyRecord(eligible[random.Next(eligible.Length)].Id);
            }
            return null;
        }

        internal static bool IsLegacyCatalogRecord(string id) =>
            ApprovedEquipmentCatalog.TryGet(id, out var entry) && entry.Status == EquipmentCatalogStatus.FarmDisplay;

        internal static int RequestTier(string id, bool expandedCatalog = false)
        {
            if ((expandedCatalog || IsLegacyCatalogRecord(id)) && CatalogSupplyRecord(id) is { } record) return record.Level;
            foreach (var part in EquipmentContent.ApprovedParts)
                if (part.Id == id) return part.Level;
            foreach (var candidate in FarmPolicy.ApprovedArmors)
                if (candidate.Id == id && IsTrainingArmor(id)) return candidate.Tier;
            return 0;
        }

        internal static bool IsTierThreeGearRequest(string id) => IsTierThreeGearRequest(id, expandedCatalog: false);

        internal static bool IsTierThreeGearRequest(string id, bool expandedCatalog) => RequestTier(id, expandedCatalog) == 3;

        // Old QA16 saves can contain these items from the former R delivery pool.
        internal static bool IsLegacyGearRequestItem(string id, double elapsed, FarmTierPolicy? tiers = null) =>
            (id is "gear.backpack" or "gear.energy") &&
            LegacyGear().Any(candidate => candidate.Id == id &&
                candidate.Level <= (tiers ?? FarmTierPolicy.Default).MaximumTierAt(elapsed));

        internal static bool IsGearRequestGroup(DevelopmentGearGroup group) =>
            group is DevelopmentGearGroup.Armor or DevelopmentGearGroup.Parts or DevelopmentGearGroup.CatalogRecords;

        internal static string RollGearRequest(DevelopmentGearGroup group, double elapsed, System.Random random,
            Func<string, bool> capped = null, FarmTierPolicy? tiers = null, FarmCatalogWeights? catalogWeights = null) =>
            RollGearRequest(group, elapsed, random, capped, tiers, catalogWeights, out _, out _);

        internal static string RollGearRequest(DevelopmentGearGroup group, double elapsed, System.Random random,
            Func<string, bool> capped, FarmTierPolicy? tiers, FarmCatalogWeights? catalogWeights,
            out FarmEquipmentBucket bucket, out int rolledTier)
        {
            rolledTier = 0;
            bucket = FarmEquipmentBucket.Unknown;
            if (!IsGearRequestGroup(group) || !CheckpointNumber.Time(elapsed) || elapsed > int.MaxValue) return null;
            rolledTier = (tiers ?? FarmTierPolicy.Default).TierAt(elapsed, random.Next(100));

            string id;
            if (group == DevelopmentGearGroup.Parts)
            {
                bucket = FarmEquipmentBucket.Parts;
                id = FarmSession.PickApprovedLoosePart(rolledTier, random,
                    item => item.Level != 3 || capped?.Invoke(item.Id) != true)?.Id;
            }
            else if (group == DevelopmentGearGroup.Armor)
            {
                bucket = FarmEquipmentBucket.Armor;
                id = FarmSession.PickApprovedArmor(rolledTier, random, FarmEquipmentVersion.CloseAndSupportDisplay, capped).Id;
            }
            else if (catalogWeights is { } weights)
            {
                var category = weights.Roll(random.Next(100));
                bucket = FarmEquipmentLootRow.BucketFor(category);
                id = PickCatalogRecord(category, rolledTier, random, capped)?.Id;
            }
            else
            {
                var category = EquipmentContent.RollPrimaryClass(random.Next(100));
                bucket = FarmEquipmentLootRow.BucketFor(category);
                id = FarmSession.PickDisplayEquipmentForTier(category, rolledTier, random, capped)?.Id;
            }
            return AllowsGearRequest(id, elapsed, tiers, catalogWeights.HasValue) ? id : null;
        }

        private static int Seed(DevelopmentEnvironment environment) => environment.Capture().Seed ^ SeedSalt;

        private DevelopmentSupplySchedule(ScheduledLootSession rolls, Map01Layout map, Vector3[] stations,
            Func<string, ItemDefinition> resolve, float pickupDistance, int gearCatalog)
        {
            this.gearCatalog = gearCatalog;
            this.rolls = rolls;
            this.map = map;
            this.stations = stations;
            this.resolve = resolve;
            this.pickupDistance = pickupDistance;
        }

        internal static DevelopmentSupplySchedule Start(Map01Layout map, Vector3[] stations, DevelopmentEnvironment environment,
            Func<string, ItemDefinition> resolve, float pickupDistance)
        {
            var rolls = new ScheduledLootSession(ReadCatalog(SupportGearCatalog), map.regions.Length, map.farming.minimumPerRegion,
                Seed(environment), splitEquipment: true, tierPolicy: map.farming.TierPolicy);
            // Fixed supplies already populate at time zero. The first scheduled delivery is at 210 seconds.
            rolls.Advance(0, (_, _) => FarmPlacement.Unsupported);
            return new DevelopmentSupplySchedule(rolls, map, stations, resolve, pickupDistance, SupportGearCatalog);
        }

        internal void Advance(double elapsed, List<SupplyCrate> ground)
        {
            if (elapsed < NextSeconds) return;
            rolls.Advance(elapsed, Place);

            FarmPlacement Place(LootSlot slot, LootCandidate candidate)
            {
                var definition = resolve(candidate.Id);
                if (!Allows(definition)) return FarmPlacement.Unsupported;
                if (placementCycle != slot.Seconds)
                {
                    placementCycle = slot.Seconds;
                    used.Clear();
                }

                foreach (var point in stations)
                {
                    if (slot.Region >= 0 && !InRegion(point, slot.Region)) continue;
                    if (!used.Add((slot.Group, point))) continue;
                    ground.Add(SupplyCrate.CreateBundle(point, definition, candidate.Quantity, pickupDistance, SupplySource.ScheduledFarmQa));
                    return FarmPlacement.Spawned;
                }
                return FarmPlacement.NoPosition;
            }
        }

        private bool InRegion(Vector3 point, int region)
        {
            Vector2 center = map.regions[region].center;
            var offset = MapRoute.Flat(point) - center;
            return Mathf.Abs(offset.x) <= map.farmingRegionRadius && Mathf.Abs(offset.y) <= map.farmingRegionRadius;
        }

        internal DevelopmentSupplyScheduleCheckpoint Capture() => new()
        {
            Rolls = rolls.Capture(), Stations = (Vector3[])stations.Clone(), GearCatalog = gearCatalog
        };

        internal bool ValidGroundBundle(SupplyCheckpoint saved, ItemDefinition definition, int alreadyCounted)
        {
            if (!IsStation(saved.position) || !Allows(definition)) return false;
            // An armor exchange can leave the previously equipped item in the same crate.
            if (definition.Kind == ItemKind.Armor)
                return saved.storage == SupplyStorage.Equipment && saved.items.Length == 1;
            if (saved.storage != SupplyStorage.Loose ||
                saved.items.Length > rolls.SuccessfulItems(definition.Id) - alreadyCounted) return false;

            int quantity = rolls.BundleQuantity(definition.Id);
            return quantity > 0 && saved.MatchesGeneratedBundleSize(quantity);
        }

        private bool IsStation(Vector3 point) => Array.IndexOf(stations, point) >= 0;

        internal static DevelopmentSupplySchedule Restore(DevelopmentSupplyScheduleCheckpoint saved, Map01Layout map,
            DevelopmentEnvironment environment, Func<string, ItemDefinition> resolve, Func<Vector3, bool> validPoint,
            float pickupDistance)
        {
            var state = saved?.Rolls;
            var stations = saved?.Stations;
            if (state == null || saved.GearCatalog is not (LegacyGearCatalog or SupportGearCatalog) ||
                !state.tierPolicy.TryRestore(out var tiers) || stations == null || stations.Distinct().Count() != stations.Length ||
                stations.Any(point => !validPoint(point)) || state.choice.seed != Seed(environment) ||
                state.regions != map.regions.Length || state.minimumPerRegion != map.farming.minimumPerRegion ||
                !state.splitEquipment || state.occupiedSeatQa || state.fixedGenerators != 0 ||
                state.cycles != 1 + (long)(environment.Elapsed / ScheduledLootSession.IntervalSeconds))
                return null;
            var rolls = ScheduledLootSession.Restore(state, ReadCatalog(saved.GearCatalog), id =>
                environment.Elapsed >= tiers.levelThreeAt && RequestTier(id) == 3);
            if (rolls == null || state.successful.Any(row => !Allows(resolve(row.id)))) return null;
            return new DevelopmentSupplySchedule(rolls, map, (Vector3[])stations.Clone(), resolve, pickupDistance, saved.GearCatalog);
        }
    }

    [Serializable]
    internal sealed class DevelopmentSupplyScheduleCheckpoint
    {
        internal ScheduledLootCheckpoint Rolls;
        internal Vector3[] Stations;
        [System.Runtime.Serialization.OptionalField] internal int GearCatalog;
    }
}
