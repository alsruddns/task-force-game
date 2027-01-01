using System.Collections.Generic;
using System.Linq;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        private const string ReservedInstallation = EquipmentContent.OccupiedStationId;
        private static LootCandidate[] ReadBasicAndInstallationLoot() => FarmPolicy.ApprovedBasicSupplies
            .Select(entry => new LootCandidate(entry.id, LootGroup.Basic, weight: entry.weight, quantity: entry.quantity))
            .Concat(FarmPolicy.ApprovedInstallationLoot).ToArray();

        internal static ItemDefinition ProductionSupportForTicket(int ticket)
        {
            if ((uint)ticket >= 100) return null;
            foreach (var candidate in FarmPolicy.ApprovedInstallationLoot)
            {
                ticket -= candidate.Weight;
                if (ticket < 0)
                    return EquipmentContent.IsProductionSupportInstallation(candidate.Id) ? EquipmentContent.Find(candidate.Id) : null;
            }
            return null;
        }

        internal ScheduledLootSession ScheduledLoot { get; private set; }
        private LootCandidate[] scheduledCatalog;
        private bool scheduledGearQa, scheduledSeatQa;
        private readonly Dictionary<string, ItemDefinition> scheduledDefinitions = new(System.StringComparer.Ordinal);

        private void PrepareScheduledLoot(FarmPolicy policy, bool gearQa)
        {
            scheduledGearQa = gearQa;
            var basic = ReadBasicAndInstallationLoot();
            scheduledCatalog = gearQa ? basic
                .Concat(EquipmentContent.ApprovedOtherGear.Select(item => new LootCandidate(item.Id, LootGroup.OtherEquipment, tier: item.Level)))
                .Concat(FarmPolicy.ApprovedArmors.Where(item => item.Id != InventoryCatalog.ShockGuardId))
                .Concat(ApprovedEquipmentCatalog.Entries.Where(entry => entry.Status == EquipmentCatalogStatus.QaPart)
                    .Select(entry => new LootCandidate(entry.Id, LootGroup.Parts, tier: entry.Tier))).ToArray() : basic;
            var resolve = CheckpointItemLookup();
            foreach (var candidate in scheduledCatalog)
            {
                if (candidate.Id == ReservedInstallation && !scheduledSeatQa) continue;
                var definition = resolve(candidate.Id);
                if (definition != null && definition.Id == candidate.Id &&
                    (candidate.Tier == 0 || candidate.Tier == definition.Level) &&
                    (candidate.Group != LootGroup.Installation || definition.Installation.HasValue) &&
                    (candidate.Group != LootGroup.Parts || definition.Kind == ItemKind.Part) &&
                    (candidate.Group != LootGroup.OtherEquipment || definition.Kind == ItemKind.Passive ||
                        (definition.Id == "gear.medical" && definition.Reusable)) &&
                    (!candidate.IsArmor || definition.Kind == ItemKind.Armor))
                    scheduledDefinitions.Add(candidate.Id, definition);
            }
            ScheduledLoot = new ScheduledLootSession(scheduledCatalog, farmLayout.regions.Length,
                policy.minimumPerRegion, matchSeed, fixedGenerators, splitEquipment: gearQa, tierPolicy: policy.TierPolicy);
        }

        private FarmPlacement PlaceScheduledLoot(LootSlot slot, LootCandidate candidate)
        {
            return scheduledDefinitions.TryGetValue(candidate.Id, out var definition)
                ? PlaceFarmBundle(slot.Region, definition, candidate.Quantity, SupplySource.ScheduledFarmQa)
                : FarmPlacement.Unsupported;
        }

        private ScheduledLootCheckpoint CaptureScheduledLoot()
        {
            var state = ScheduledLoot?.Capture();
            if (state != null) state.occupiedSeatQa = scheduledSeatQa;
            return state;
        }

        private ScheduledLootSession RestoreScheduledLoot(MapMatchCheckpoint checkpoint, FarmPolicy policy)
        {
            var saved = checkpoint.entities.scheduledLoot;
            if (saved.occupiedSeatQa != scheduledSeatQa || saved.splitEquipment != scheduledGearQa || saved.choice.seed != checkpoint.matchSeed || saved.regions != farmLayout.regions.Length ||
                saved.minimumPerRegion != policy.minimumPerRegion || saved.cycles < 1 ||
                (saved.cycles - 1L) * ScheduledLootSession.IntervalSeconds > checkpoint.farmElapsed + .001 ||
                checkpoint.entities.farm.cycles != 0 || saved.fixedGenerators != checkpoint.entities.farm.generators)
                return null;
            var restored = ScheduledLootSession.Restore(saved, scheduledCatalog,
                IsolatedRoleRoster ? DevelopmentSupplySchedule.IsTierThreeGearRequest : null);
            if (restored == null) return null;
            foreach (var row in saved.successful)
                if (!scheduledDefinitions.ContainsKey(row.id)) return null;
            return restored;
        }

        private bool ValidScheduledGroundBundle(SupplyCheckpoint row, ScheduledLootSession session)
        {
            string id = row.items[0].definition;
            if (!scheduledDefinitions.ContainsKey(id)) return false;
            foreach (var entry in scheduledCatalog)
                if (entry.Id == id)
                    return entry.IsArmor
                        ? row.items.Length == session.BundleQuantity(id) && row.storage == SupplyStorage.Equipment
                        : row.storage == SupplyStorage.Loose && row.MatchesGeneratedBundleSize(session.BundleQuantity(id));
            return false;
        }
    }
}
