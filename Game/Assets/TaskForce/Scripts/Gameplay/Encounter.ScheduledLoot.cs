using System.Collections.Generic;
using System.Linq;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        private const string ReservedInstallation = EquipmentContent.OccupiedStationId;
        private static readonly LootCandidate[] ApprovedBasicAndInstallationLoot =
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
            // Preserve the approved weight; only the dedicated occupancy fixture materializes this candidate.
            new(ReservedInstallation, LootGroup.Installation, weight: 5)
        };

        private static readonly LootCandidate[] InstallationLoot =
            ApprovedBasicAndInstallationLoot.Where(candidate => candidate.Group == LootGroup.Installation).ToArray();

        internal static ItemDefinition ProductionSupportForTicket(int ticket)
        {
            if ((uint)ticket >= 100) return null;
            foreach (var candidate in InstallationLoot)
            {
                ticket -= candidate.Weight;
                if (ticket < 0)
                    return EquipmentContent.IsProductionSupportInstallation(candidate.Id) ? EquipmentContent.Find(candidate.Id) : null;
            }
            return null;
        }

        private static readonly LootCandidate[] QaGearCatalog =
        {
            new("gear.backpack", LootGroup.OtherEquipment, tier: 1),
            new("gear.energy", LootGroup.OtherEquipment, tier: 2),
            new("gear.communications", LootGroup.OtherEquipment, tier: 2),
            new("gear.medical", LootGroup.OtherEquipment, tier: 2),
            new("armor.basic", LootGroup.Equipment, tier: 1, isArmor: true),
            new("armor.light", LootGroup.Equipment, tier: 1, isArmor: true),
            new("armor.reinforced", LootGroup.Equipment, tier: 2, isArmor: true),
            new("armor.special", LootGroup.Equipment, tier: 2, isArmor: true),
            new("armor.special-suit", LootGroup.Equipment, tier: 3, isArmor: true),
            new("armor.heavy", LootGroup.Equipment, tier: 3, isArmor: true)
        };

        internal ScheduledLootSession ScheduledLoot { get; private set; }
        private LootCandidate[] scheduledCatalog;
        private bool scheduledGearQa, scheduledSeatQa;
        private readonly Dictionary<string, ItemDefinition> scheduledDefinitions = new(System.StringComparer.Ordinal);

        private void PrepareScheduledLoot(FarmPolicy policy, bool gearQa)
        {
            scheduledGearQa = gearQa;
            scheduledCatalog = gearQa ? ApprovedBasicAndInstallationLoot.Concat(QaGearCatalog)
                .Concat(ApprovedEquipmentCatalog.Entries.Where(entry => entry.Status == EquipmentCatalogStatus.QaPart)
                    .Select(entry => new LootCandidate(entry.Id, LootGroup.Parts, tier: entry.Tier))).ToArray() : ApprovedBasicAndInstallationLoot;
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
                policy.minimumPerRegion, matchSeed, fixedGenerators, splitEquipment: gearQa);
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
            var restored = ScheduledLootSession.Restore(saved, scheduledCatalog);
            if (restored == null) return null;
            foreach (var row in saved.successful)
                if (!scheduledDefinitions.ContainsKey(row.id)) return null;
            return restored;
        }

        private bool ValidScheduledGroundBundle(SupplyCheckpoint row)
        {
            string id = row.items[0].definition;
            if (!scheduledDefinitions.ContainsKey(id)) return false;
            foreach (var entry in scheduledCatalog)
                if (entry.Id == id)
                    return entry.Quantity == row.items.Length &&
                        row.storage == (entry.IsArmor ? SupplyStorage.Equipment : SupplyStorage.Loose);
            return false;
        }
    }
}
