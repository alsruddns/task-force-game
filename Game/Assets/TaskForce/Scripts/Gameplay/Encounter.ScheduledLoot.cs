using System.Collections.Generic;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        private const string ReservedInstallation = "mounted";
        private static readonly LootCandidate[] QaLootCatalog =
        {
            new("ammo.common", LootGroup.Basic, weight: 25, quantity: 2),
            new("ammo.box", LootGroup.Basic, weight: 20),
            new("treatment", LootGroup.Basic, weight: 20, quantity: 2),
            new("infection-cure", LootGroup.Basic, weight: 15, quantity: 2),
            new("energy", LootGroup.Basic, weight: 5, quantity: 2),
            new("health-up", LootGroup.Basic, weight: 5),
            new("mobility-up", LootGroup.Basic, weight: 5),
            new("stamina", LootGroup.Basic, weight: 5, quantity: 2),

            new("barricade", LootGroup.Installation, weight: 25, quantity: 2),
            new("placed-light", LootGroup.Installation, weight: 20),
            new("generator", LootGroup.Installation, isGenerator: true, weight: 10),
            new("campfire", LootGroup.Installation, weight: 10),
            new("rest-site", LootGroup.Installation, weight: 10),
            new("field-infirmary", LootGroup.Installation, weight: 10),
            new("supply-storage", LootGroup.Installation, weight: 10),
            // Preserve the approved probability as a skipped slot until the definition is approved.
            new(ReservedInstallation, LootGroup.Installation, weight: 5)
        };

        internal ScheduledLootSession ScheduledLoot { get; private set; }
        private readonly Dictionary<string, ItemDefinition> scheduledDefinitions = new(System.StringComparer.Ordinal);

        private void PrepareScheduledLoot(FarmPolicy policy)
        {
            var resolve = CheckpointItemLookup();
            foreach (var candidate in QaLootCatalog)
            {
                if (candidate.Id == ReservedInstallation) continue;
                var definition = resolve(candidate.Id);
                if (definition != null && definition.Id == candidate.Id &&
                    (candidate.Group != LootGroup.Installation || definition.Installation.HasValue))
                    scheduledDefinitions.Add(candidate.Id, definition);
            }
            ScheduledLoot = new ScheduledLootSession(QaLootCatalog, farmLayout.regions.Length,
                policy.minimumPerRegion, matchSeed, fixedGenerators);
        }

        private FarmPlacement PlaceScheduledLoot(LootSlot slot, LootCandidate candidate)
        {
            return scheduledDefinitions.TryGetValue(candidate.Id, out var definition)
                ? PlaceFarmBundle(slot.Region, definition, candidate.Quantity, SupplySource.ScheduledFarmQa)
                : FarmPlacement.Unsupported;
        }

        private ScheduledLootSession RestoreScheduledLoot(MapMatchCheckpoint checkpoint, FarmPolicy policy)
        {
            var saved = checkpoint.entities.scheduledLoot;
            if (saved.choice.seed != checkpoint.matchSeed || saved.regions != farmLayout.regions.Length ||
                saved.minimumPerRegion != policy.minimumPerRegion || saved.cycles < 1 ||
                (saved.cycles - 1L) * ScheduledLootSession.IntervalSeconds > checkpoint.farmElapsed + .001 ||
                checkpoint.entities.farm.cycles != 0 || saved.fixedGenerators != checkpoint.entities.farm.generators)
                return null;
            var restored = ScheduledLootSession.Restore(saved, QaLootCatalog);
            if (restored == null) return null;
            foreach (var row in saved.successful)
                if (!scheduledDefinitions.ContainsKey(row.id)) return null;
            return restored;
        }

        private static bool ValidScheduledGroundBundle(SupplyCheckpoint row)
        {
            if (row.storage != SupplyStorage.Loose || row.items[0].definition == ReservedInstallation) return false;
            foreach (var entry in QaLootCatalog)
                if (entry.Id == row.items[0].definition) return entry.Quantity == row.items.Length;
            return false;
        }
    }
}
