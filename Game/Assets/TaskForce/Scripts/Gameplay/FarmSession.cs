using System;
using System.Collections.Generic;
using System.Linq;

namespace TaskForce.Rts
{
    internal enum FarmPlacement { Spawned, Unsupported, NoPosition, NoCandidate, Capped }
    internal enum FarmEquipmentVersion { Legacy, Approved, ShockGuard, AutomaticDisplay, PrecisionDisplay, CloseAndSupportDisplay, IsolatedCatalogRecords }
    internal enum FarmInstallationVersion { Legacy, ReservedStation, OccupiedStation }
    internal enum FarmSpecialSupplyVersion { Legacy, ReservedFuel, Fuel, InventoryOnlyItems, SmokeSupply }
    internal enum FarmOtherGearVersion { Legacy, Approved, Enhancement, NightVision }
    internal enum FarmPartsVersion { Legacy, Reservations, FrameOnly, Approved, AdvancedOptic, ApprovedGrips, DisplayUtilityParts, ShotgunAmmoPart }

    internal sealed class FarmSession
    {
        internal readonly struct Roll
        {
            internal readonly string Group, Category;
            internal readonly int Quantity, Region, Seconds, Level;

            internal Roll(string group, FarmPolicy.Entry entry, int region, int seconds, int level, int? quantity = null)
            {
                Group = group;
                Category = entry.id;
                Quantity = quantity ?? entry.quantity;
                Region = region;
                Seconds = seconds;
                Level = level;
            }
        }

        internal readonly struct Candidate
        {
            internal readonly ItemDefinition Definition;
            internal readonly int Level;

            internal Candidate(ItemDefinition definition, int level)
            {
                Definition = definition;
                Level = level;
            }
        }

        internal const string ApprovedArmorGroup = "approved-armor";
        private const string DisplayEquipmentGroup = "approved-display-equipment";
        private const string ApprovedPartsGroup = "approved-parts";
        private const int ApprovedArmorWeight = 40;

        private readonly FarmPolicy policy;
        private SupplyBundleQuantities bundleQuantities;
        private int intervalSeconds;
        internal FarmPolicy.Entry[] BasicSupplies { get; private set; }
        private readonly int regions;
        private CheckpointRandom random;
        private int next;
        private bool approvedBasicSupply;
        private FarmInstallationVersion installationVersion;
        private bool HasApprovedInstallations => installationVersion != FarmInstallationVersion.Legacy;
        private FarmOtherGearVersion otherGearVersion;
        private bool HasApprovedOtherGear => otherGearVersion != FarmOtherGearVersion.Legacy;
        private FarmSpecialSupplyVersion specialSupplyVersion;
        private FarmEquipmentVersion equipmentVersion;
        internal FarmCatalogWeights? CatalogWeights { get; private set; }
        private bool HasApprovedEquipment => equipmentVersion != FarmEquipmentVersion.Legacy;
        private FarmPartsVersion partsVersion;
        private FarmLootLedger lootLedger;
        private Dictionary<string, int> deliveredGearTierThree = new(StringComparer.Ordinal);
        private Dictionary<string, int> armorTierThree = new(StringComparer.Ordinal);

        internal int DeliveredGearTierThree(string id) => deliveredGearTierThree.GetValueOrDefault(id);

        internal int CombinedGearTierThree(string id) => DeliveredGearTierThree(id) +
            armorTierThree.GetValueOrDefault(id) + displayTierThree.GetValueOrDefault(id) + (id switch
            {
                EquipmentContent.LightFrameId => lightFramesPlaced,
                EquipmentContent.AdvancedOpticId => advancedOpticsPlaced,
                _ => 0
            });

        internal bool TryDeliverGearTierThree(string id, Func<bool> publish)
        {
            if (!DevelopmentSupplySchedule.IsTierThreeGearRequest(id, CatalogWeights.HasValue) ||
                CombinedGearTierThree(id) >= ScheduledLootSession.TierThreePerId || !publish()) return false;
            deliveredGearTierThree[id] = DeliveredGearTierThree(id) + 1;
            return true;
        }
        private Dictionary<string, int> displayTierThree = new(StringComparer.Ordinal);
        private Dictionary<string, int> otherEquipmentTierThree = new(StringComparer.Ordinal);
        internal FarmTierPolicy TierPolicy { get; private set; }
        internal int Cycles { get; private set; }
        internal int LevelThreeCount { get; private set; }
        internal int GeneratorCount { get; private set; }
        internal int GuaranteedRolls { get; private set; }
        internal int Spawned { get; private set; }
        internal int SpawnedConsumables { get; private set; }
        internal int MissingDefinitions { get; private set; }
        internal int Unplaced { get; private set; }
        internal int OtherEquipmentPlaced { get; private set; }
        internal int InstallationPlaced { get; private set; }
        internal int InstallationSkippedReserved { get; private set; }

        internal int SpecialPlaced { get; private set; }
        internal int SpecialSkippedUnavailable { get; private set; }
        internal int SpecialSkippedFuel { get; private set; }
        internal int SpecialUnplaced { get; private set; }

        internal int ArmorPlaced { get; private set; }
        internal int EquipmentReserved { get; private set; }
        internal int ArmorUnplaced { get; private set; }
        internal int DisplayEquipmentPlaced { get; private set; }
        internal int DisplayEquipmentUnplaced { get; private set; }

        internal bool UsesPartsReservationLedger => partsVersion != FarmPartsVersion.Legacy;
        private int lightFramesPlaced;
        private int advancedOpticsPlaced;
        private int otherPartsPlaced;
        private int partsUnplaced;
        internal int PartsTierOneReserved { get; private set; }
        internal int PartsTierTwoReserved { get; private set; }
        internal int PartsTierThreeReserved { get; private set; }
        internal int PartsReserved => PartsTierOneReserved + PartsTierTwoReserved + PartsTierThreeReserved;

        internal event Action<int, bool> RoundBoundary;

        internal string DiagnosticRoundTag(int seconds)
        {
            if (!(approvedBasicSupply && HasApprovedInstallations && HasApprovedOtherGear && specialSupplyVersion != FarmSpecialSupplyVersion.Legacy &&
                HasApprovedEquipment && UsesPartsReservationLedger)) return "legacy_or_partial";
            if (seconds < TierPolicy.levelThreeAt) return "approved_115";
            return seconds - intervalSeconds < TierPolicy.levelThreeAt
                ? "approved_125_first" : "approved_125";
        }

        internal (long Attempts, long Piles, long Units, int FirstRecordedCycle) ReadScheduledLootTotals()
        {
            if (lootLedger == null) return (-1, -1, -1, -1);
            long attempts = 0, piles = 0, units = 0;
            foreach (var counts in lootLedger.scheduled)
            {
                attempts += counts.Attempts;
                piles += counts.piles;
                units += counts.units;
            }
            return (attempts, piles, units, lootLedger.firstRecordedCycle);
        }

        internal int SlotCount(LootGroup group, int seconds) => ScheduledLootSession.SlotCount(group, seconds, TierPolicy);

        internal FarmLootLedger LootLedgerSnapshot() => lootLedger?.Snapshot();
        internal int NextLootRoundSeconds => next;
        internal int LastLootRoundSeconds => Math.Max(0, next - intervalSeconds);

        internal void BeginLootLedger(bool fixedKnown, int fixedPiles, long fixedUnits) => lootLedger = new FarmLootLedger
        {
            firstRecordedCycle = Cycles, fixedKnown = fixedKnown, equipmentDetailsKnown = CatalogWeights.HasValue,
            fixedSupplies = new FarmLootCounts { piles = fixedPiles, units = fixedUnits }
        };

        internal void RecordEquipmentLoot(SupplySource source, FarmEquipmentBucket bucket, int tier, FarmPlacement result) =>
            lootLedger?.RecordEquipment(source, bucket, tier, result);

        internal void RecordLegacySupport(FarmPlacement result) => RecordLoot(null, result, 1);

        private void RecordLoot(LootGroup? group, FarmPlacement result, int quantity = 0)
        {
            if (lootLedger == null) return;
            if (group is LootGroup scheduled) lootLedger.scheduled[(int)scheduled].Record(result, quantity);
            else lootLedger.legacy.Record(result, quantity);
        }

        private LootGroup? ScheduledGroup(Roll roll) => roll.Group switch
        {
            "consumables" when approvedBasicSupply => LootGroup.Basic,
            "installation" => LootGroup.Installation,
            "special-supplies" => LootGroup.Special,
            "other-equipment" => LootGroup.OtherEquipment,
            ApprovedArmorGroup or DisplayEquipmentGroup => LootGroup.Equipment,
            ApprovedPartsGroup => LootGroup.Parts,
            _ => null
        };

        internal FarmSession(FarmPolicy policy, int regions, int seed, int fixedGenerators = 0,
            bool approvedBasicSupply = false, FarmInstallationVersion installationVersion = FarmInstallationVersion.Legacy,
            FarmOtherGearVersion otherGearVersion = FarmOtherGearVersion.Legacy,
            FarmSpecialSupplyVersion specialSupplyVersion = FarmSpecialSupplyVersion.Legacy,
            FarmEquipmentVersion equipmentVersion = FarmEquipmentVersion.Legacy,
            FarmPartsVersion partsVersion = FarmPartsVersion.Legacy)
        {
            if (!policy.ValidFor(regions)) throw new ArgumentException("Invalid farming policy.", nameof(policy));
            this.policy = policy;
            intervalSeconds = policy.intervalSeconds;
            bundleQuantities = DefaultBundleQuantities(specialSupplyVersion, policy.basicSupplies);
            BasicSupplies = BuildBasicSupplies(policy.basicSupplies.Select(entry => entry.weight).ToArray());
            TierPolicy = policy.TierPolicy;
            this.regions = regions;
            this.approvedBasicSupply = approvedBasicSupply;
            this.installationVersion = installationVersion;
            this.otherGearVersion = otherGearVersion;
            this.specialSupplyVersion = specialSupplyVersion;
            this.equipmentVersion = equipmentVersion;
            CatalogWeights = equipmentVersion == FarmEquipmentVersion.IsolatedCatalogRecords ? policy.isolatedCatalogWeights : null;
            this.partsVersion = partsVersion;
            if (fixedGenerators < 0 || fixedGenerators > policy.generatorLimit)
                throw new ArgumentOutOfRangeException(nameof(fixedGenerators));
            GeneratorCount = fixedGenerators;
            random = new CheckpointRandom(seed);
        }

        internal FarmCheckpoint Capture(CheckpointRandom positions) => new()
        {
            tierPolicy = TierPolicy, catalogWeights = CatalogWeights.GetValueOrDefault(),
            bundleQuantities = bundleQuantities.Capture(),
            basicSupplyWeights = BasicSupplies.Select(entry => entry.weight).ToArray(),
            cycles = Cycles, next = next, levelThree = LevelThreeCount, generators = GeneratorCount,
            guaranteed = GuaranteedRolls, spawned = Spawned, consumables = SpawnedConsumables,
            missing = MissingDefinitions, unplaced = Unplaced, basicSupplyVersion = approvedBasicSupply ? 1 : 0,
            installationVersion = (int)this.installationVersion, installationPlaced = InstallationPlaced,
            installationSkippedReserved = InstallationSkippedReserved, otherEquipmentVersion = (int)otherGearVersion,
            otherEquipmentPlaced = OtherEquipmentPlaced, otherEquipmentTierThree = otherEquipmentTierThree
                .OrderBy(entry => entry.Key, StringComparer.Ordinal)
                .Select(entry => new ScheduledLootCheckpoint.ItemSuccess { id = entry.Key, count = entry.Value }).ToArray(),
            specialSupplyVersion = (int)this.specialSupplyVersion, specialPlaced = SpecialPlaced,
            specialSkippedUnavailable = SpecialSkippedUnavailable, specialSkippedFuel = SpecialSkippedFuel,
            specialUnplaced = SpecialUnplaced,
            deliveredGearTierThree = deliveredGearTierThree.OrderBy(entry => entry.Key, StringComparer.Ordinal)
                .Select(entry => new ScheduledLootCheckpoint.ItemSuccess { id = entry.Key, count = entry.Value }).ToArray(),
            equipmentVersion = (int)equipmentVersion, armorPlaced = ArmorPlaced,
            equipmentReserved = EquipmentReserved, armorUnplaced = ArmorUnplaced,
            armorTierThree = armorTierThree.OrderBy(entry => entry.Key, StringComparer.Ordinal)
                .Select(entry => new ScheduledLootCheckpoint.ItemSuccess { id = entry.Key, count = entry.Value }).ToArray(),
            displayEquipmentPlaced = DisplayEquipmentPlaced, displayEquipmentUnplaced = DisplayEquipmentUnplaced,
            displayEquipmentTierThree = displayTierThree.OrderBy(entry => entry.Key, StringComparer.Ordinal)
                .Select(entry => new ScheduledLootCheckpoint.ItemSuccess { id = entry.Key, count = entry.Value }).ToArray(),
            partsReservationVersion = (int)partsVersion, partsTierOneReserved = PartsTierOneReserved,
            partsTierTwoReserved = PartsTierTwoReserved, partsTierThreeReserved = PartsTierThreeReserved,
            lightFramesPlaced = lightFramesPlaced, advancedOpticsPlaced = advancedOpticsPlaced,
            partsUnplaced = partsUnplaced, otherPartsPlaced = otherPartsPlaced,
            lootLedger = LootLedgerSnapshot(), choice = random.Snapshot, position = positions.Snapshot
        };

        internal FarmSession RestorePreview(FarmCheckpoint saved)
        {
            if (saved?.Valid != true || !saved.tierPolicy.TryRestore(out var tiers)) return null;
            var restored = (FarmSession)MemberwiseClone();
            restored.TierPolicy = tiers;
            // Completed rounds already encode their original interval, including in older saves.
            if (saved.cycles > 0) restored.intervalSeconds = saved.next / saved.cycles;
            if (restored.intervalSeconds <= 0 || saved.next != (long)saved.cycles * restored.intervalSeconds)
                return null;
            bool expandedCatalog = saved.equipmentVersion == (int)FarmEquipmentVersion.IsolatedCatalogRecords;
            if (expandedCatalog ? CatalogWeights == null || !saved.catalogWeights.Valid :
                !saved.catalogWeights.Equals(default(FarmCatalogWeights))) return null;
            restored.CatalogWeights = expandedCatalog ? saved.catalogWeights : null;
            var basicWeights = saved.basicSupplyWeights;
            if (basicWeights is { Length: > 0 } && !FarmPolicy.ValidBasicSupplyWeights(basicWeights)) return null;
            // Checkpoints made before weights were configurable used the approved defaults.
            restored.bundleQuantities = DefaultBundleQuantities((FarmSpecialSupplyVersion)saved.specialSupplyVersion,
                FarmPolicy.ApprovedBasicSupplies).Restore(saved.bundleQuantities);
            if (restored.bundleQuantities == null || restored.bundleQuantities.Get("generator") != 1) return null;
            restored.BasicSupplies = restored.BuildBasicSupplies(basicWeights);
            var ledger = saved.lootLedger;
            // JsonUtility gives saves written before the ledger a default, empty nested object.
            if (ledger?.IsEmptySerializationPlaceholder == true) ledger = null;
            bool trackDetails = lootLedger?.equipmentDetailsKnown == true;
            if (ledger?.equipmentDetailsKnown == true && !trackDetails) return null;
            if (!restored.ValidLootLedger(saved, ledger) || !restored.ValidEquipmentCounts(saved) ||
                !restored.ValidPartsReservations(saved) || saved.specialSupplyVersion is < 0 or > (int)FarmSpecialSupplyVersion.SmokeSupply ||
                saved.specialPlaced < 0 || saved.specialSkippedUnavailable < 0 || saved.specialSkippedFuel < 0 ||
                (saved.specialSupplyVersion >= (int)FarmSpecialSupplyVersion.Fuel && saved.specialSkippedFuel != 0) ||
                saved.specialUnplaced < 0 || saved.specialUnplaced > saved.unplaced ||
                (long)saved.specialPlaced + saved.specialSkippedUnavailable + saved.specialSkippedFuel + saved.specialUnplaced !=
                    (saved.specialSupplyVersion > 0 ? (long)saved.cycles * SlotCount(LootGroup.Special, 0) : 0) ||
                saved.basicSupplyVersion is < 0 or > 1 ||
                saved.guaranteed != (saved.basicSupplyVersion == 1
                    ? (long)saved.cycles * SlotCount(LootGroup.Basic, 0)
                    : saved.cycles == 0 ? 0 : policy.startingRolls + (long)(saved.cycles - 1) * policy.repeatRolls) ||
                saved.installationVersion is < 0 or > (int)FarmInstallationVersion.OccupiedStation ||
                saved.installationPlaced < 0 || saved.installationSkippedReserved < 0 ||
                (saved.installationVersion == (int)FarmInstallationVersion.OccupiedStation && saved.installationSkippedReserved != 0) ||
                (long)saved.installationPlaced + saved.installationSkippedReserved >
                    (saved.installationVersion > 0 ? (long)saved.cycles * SlotCount(LootGroup.Installation, 0) : 0) ||
                saved.installationPlaced > saved.spawned - saved.consumables ||
                saved.otherEquipmentVersion is < 0 or > (int)FarmOtherGearVersion.NightVision || saved.otherEquipmentPlaced < 0 ||
                saved.otherEquipmentPlaced > (saved.otherEquipmentVersion > 0
                    ? (long)saved.cycles * SlotCount(LootGroup.OtherEquipment, 0) : 0) ||
                (long)saved.installationPlaced + saved.otherEquipmentPlaced + saved.specialPlaced + saved.armorPlaced + saved.displayEquipmentPlaced + saved.lightFramesPlaced + saved.otherPartsPlaced > saved.spawned - saved.consumables ||
                saved.generators > policy.generatorLimit || saved.levelThree > policy.levelThreeLimit) return null;

            var otherTierThree = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var entry in saved.otherEquipmentTierThree ?? Array.Empty<ScheduledLootCheckpoint.ItemSuccess>())
                if (entry.count is < 1 or > ScheduledLootSession.TierThreePerId ||
                    saved.otherEquipmentVersion < (int)FarmOtherGearVersion.Enhancement ||
                    entry.id != EquipmentContent.EnhancementModuleId ||
                    !otherTierThree.TryAdd(entry.id, entry.count)) return null;
            if (otherTierThree.Values.Sum(value => (long)value) > saved.otherEquipmentPlaced) return null;
            var armorCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var entry in saved.armorTierThree ?? Array.Empty<ScheduledLootCheckpoint.ItemSuccess>())
                if (entry.count is < 1 or > ScheduledLootSession.TierThreePerId ||
                    !FarmPolicy.ApprovedArmors.Any(item => item.Id == entry.id && item.Tier == 3 &&
                        InArmorPool(item, (FarmEquipmentVersion)saved.equipmentVersion)) ||
                    !armorCounts.TryAdd(entry.id, entry.count)) return null;
            if (armorCounts.Values.Sum(value => (long)value) > saved.armorPlaced) return null;
            var displayCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var entry in saved.displayEquipmentTierThree ?? Array.Empty<ScheduledLootCheckpoint.ItemSuccess>())
                if (entry.count is < 1 or > ScheduledLootSession.TierThreePerId ||
                    !(expandedCatalog ? DevelopmentSupplySchedule.CatalogSupplyRecord(entry.id)?.Level == 3 :
                        InventoryCatalog.FarmDisplayEquipment.Any(item => item.Id == entry.id && item.Level == 3 &&
                            InDisplayPool(item.Category, (FarmEquipmentVersion)saved.equipmentVersion))) ||
                    !displayCounts.TryAdd(entry.id, entry.count)) return null;
            if (displayCounts.Values.Sum(value => (long)value) > saved.displayEquipmentPlaced) return null;

            restored.lootLedger = ledger?.Snapshot() ??
                (lootLedger == null ? null : new FarmLootLedger { firstRecordedCycle = saved.cycles });
            if (trackDetails && !restored.lootLedger.equipmentDetailsKnown)
            {
                restored.lootLedger.equipmentDetailsKnown = true;
                restored.lootLedger.equipmentHistoryPartial = true;
                restored.lootLedger.equipmentDetails = Array.Empty<FarmEquipmentLootRow>();
            }
            restored.random = CheckpointRandom.FromCheckpoint(saved.choice);
            restored.next = saved.next;
            restored.Cycles = saved.cycles;
            restored.approvedBasicSupply = saved.basicSupplyVersion == 1;
            restored.installationVersion = (FarmInstallationVersion)saved.installationVersion;
            restored.otherGearVersion = (FarmOtherGearVersion)saved.otherEquipmentVersion;
            restored.OtherEquipmentPlaced = saved.otherEquipmentPlaced;
            restored.specialSupplyVersion = (FarmSpecialSupplyVersion)saved.specialSupplyVersion;
            restored.SpecialPlaced = saved.specialPlaced;
            restored.SpecialSkippedUnavailable = saved.specialSkippedUnavailable;
            restored.SpecialSkippedFuel = saved.specialSkippedFuel;
            restored.SpecialUnplaced = saved.specialUnplaced;
            restored.otherEquipmentTierThree = otherTierThree;
            restored.equipmentVersion = (FarmEquipmentVersion)saved.equipmentVersion;
            restored.ArmorPlaced = saved.armorPlaced;
            restored.EquipmentReserved = saved.equipmentReserved;
            restored.ArmorUnplaced = saved.armorUnplaced;
            restored.armorTierThree = armorCounts;
            restored.DisplayEquipmentPlaced = saved.displayEquipmentPlaced;
            restored.DisplayEquipmentUnplaced = saved.displayEquipmentUnplaced;
            restored.displayTierThree = displayCounts;
            restored.partsVersion = (FarmPartsVersion)saved.partsReservationVersion;
            restored.otherPartsPlaced = saved.otherPartsPlaced;
            restored.lightFramesPlaced = saved.lightFramesPlaced;
            restored.advancedOpticsPlaced = saved.advancedOpticsPlaced;
            restored.deliveredGearTierThree = new(StringComparer.Ordinal);
            foreach (var entry in saved.deliveredGearTierThree ?? Array.Empty<ScheduledLootCheckpoint.ItemSuccess>())
                if (string.IsNullOrEmpty(entry.id) || !DevelopmentSupplySchedule.IsTierThreeGearRequest(entry.id, expandedCatalog) ||
                    entry.count < 1 || entry.count > ScheduledLootSession.TierThreePerId - restored.CombinedGearTierThree(entry.id) ||
                    !restored.deliveredGearTierThree.TryAdd(entry.id, entry.count)) return null;
            restored.partsUnplaced = saved.partsUnplaced;
            restored.PartsTierOneReserved = saved.partsTierOneReserved;
            restored.PartsTierTwoReserved = saved.partsTierTwoReserved;
            restored.PartsTierThreeReserved = saved.partsTierThreeReserved;
            restored.InstallationPlaced = saved.installationPlaced;
            restored.InstallationSkippedReserved = saved.installationSkippedReserved;
            restored.LevelThreeCount = saved.levelThree;
            restored.GeneratorCount = saved.generators;
            restored.GuaranteedRolls = saved.guaranteed;
            restored.Spawned = saved.spawned;
            restored.SpawnedConsumables = saved.consumables;
            restored.MissingDefinitions = saved.missing;
            restored.Unplaced = saved.unplaced;
            return restored;
        }

        private bool ValidLootLedger(FarmCheckpoint saved, FarmLootLedger ledger)
        {
            if (ledger == null) return true;
            if (!ledger.ValidEquipmentDetails || ledger.firstRecordedCycle < 0 || ledger.firstRecordedCycle > saved.cycles ||
                ledger.scheduled?.Length != FarmLootLedger.GroupCount || !ledger.fixedSupplies.Valid || !ledger.legacy.Valid ||
                ledger.fixedSupplies.skipped != 0 || ledger.fixedSupplies.noPosition != 0 ||
                (!ledger.fixedKnown && ledger.fixedSupplies.piles != 0))
                return false;

            bool[] active = { saved.basicSupplyVersion == 1, saved.specialSupplyVersion > 0, saved.equipmentVersion > 0,
                saved.partsReservationVersion > 0, saved.otherEquipmentVersion > 0, saved.installationVersion > 0 };
            long placed = ledger.legacy.piles;
            for (int i = 0; i < ledger.scheduled.Length; i++)
            {
                var counts = ledger.scheduled[i];
                var group = (LootGroup)i;
                long expected = active[i] ? PlannedTieredAttempts(group, saved.cycles) -
                    PlannedTieredAttempts(group, ledger.firstRecordedCycle) : 0;
                if (!counts.Valid || counts.Attempts != expected) return false;
                placed += counts.piles;
            }
            return placed <= saved.spawned && (ledger.firstRecordedCycle != 0 || placed == saved.spawned);
        }

        private bool ValidEquipmentCounts(FarmCheckpoint saved)
        {
            if (saved.equipmentVersion is < 0 or > (int)FarmEquipmentVersion.IsolatedCatalogRecords || saved.armorPlaced < 0 ||
                saved.equipmentReserved < 0 || saved.armorUnplaced < 0 || saved.displayEquipmentPlaced < 0 ||
                saved.displayEquipmentUnplaced < 0 || (long)saved.armorUnplaced + saved.displayEquipmentUnplaced > saved.unplaced ||
                (saved.equipmentVersion < (int)FarmEquipmentVersion.AutomaticDisplay &&
                    (saved.displayEquipmentPlaced != 0 || saved.displayEquipmentUnplaced != 0))) return false;

            return (long)saved.armorPlaced + saved.equipmentReserved + saved.armorUnplaced +
                saved.displayEquipmentPlaced + saved.displayEquipmentUnplaced ==
                (saved.equipmentVersion > 0 ? PlannedTieredAttempts(LootGroup.Equipment, saved.cycles) : 0);
        }

        private bool ValidPartsReservations(FarmCheckpoint saved)
        {
            if (saved.partsReservationVersion is < 0 or > (int)FarmPartsVersion.ShotgunAmmoPart ||
                saved.advancedOpticsPlaced is < 0 or > ScheduledLootSession.TierThreePerId ||
                saved.advancedOpticsPlaced > saved.otherPartsPlaced ||
                (saved.partsReservationVersion < (int)FarmPartsVersion.AdvancedOptic && saved.advancedOpticsPlaced != 0) ||
                saved.otherPartsPlaced < 0 ||
                (saved.partsReservationVersion < (int)FarmPartsVersion.Approved && saved.otherPartsPlaced != 0) ||
                saved.lightFramesPlaced is < 0 or > ScheduledLootSession.TierThreePerId ||
                saved.partsUnplaced < 0 || saved.partsUnplaced > saved.unplaced ||
                (saved.partsReservationVersion < 2 && (saved.lightFramesPlaced != 0 || saved.partsUnplaced != 0)) ||
                saved.partsTierOneReserved < 0 || saved.partsTierTwoReserved < 0 || saved.partsTierThreeReserved < 0)
                return false;

            if ((long)saved.partsTierOneReserved + saved.partsTierTwoReserved + saved.partsTierThreeReserved +
                saved.lightFramesPlaced + saved.partsUnplaced + saved.otherPartsPlaced !=
                (saved.partsReservationVersion > 0 ? PlannedTieredAttempts(LootGroup.Parts, saved.cycles) : 0))
                return false;

            int earlyCycles = (TierPolicy.levelTwoAt - 1) / intervalSeconds + 1;
            int preTierThreeCycles = (TierPolicy.levelThreeAt - 1) / intervalSeconds + 1;
            bool approved = saved.partsReservationVersion >= (int)FarmPartsVersion.Approved;
            return (approved || saved.partsTierOneReserved >= (long)Math.Min(saved.cycles, earlyCycles) *
                    (saved.partsReservationVersion > 0 ? SlotCount(LootGroup.Parts, 0) : 0)) &&
                (long)saved.partsTierThreeReserved + saved.lightFramesPlaced + saved.advancedOpticsPlaced +
                    (approved ? 0 : saved.partsUnplaced) <=
                    PlannedTieredAttempts(LootGroup.Parts, saved.cycles) -
                    PlannedTieredAttempts(LootGroup.Parts, Math.Min(saved.cycles, preTierThreeCycles));
        }

        private long PlannedTieredAttempts(LootGroup group, int cycles)
        {
            int earlyCycles = (TierPolicy.levelThreeAt - 1) / intervalSeconds + 1;
            int early = Math.Min(cycles, earlyCycles);
            return (long)early * SlotCount(group, 0) +
                (long)(cycles - early) * SlotCount(group, TierPolicy.levelThreeAt);
        }

        private static string GroupQuantityId(string group, string id) => "group/" + group.Length + ":" + group + id;

        internal bool Advance(double elapsed, Func<Roll, int, Random, Candidate?> resolve,
            Func<Roll, Candidate, FarmPlacement> place, Func<int, int> placeSupport = null)
        {
            if (elapsed < next) return false;
            do
            {
                int seconds = next;
                RoundBoundary?.Invoke(seconds, false);
                int guaranteed = approvedBasicSupply ? SlotCount(LootGroup.Basic, seconds) :
                    Cycles == 0 ? policy.startingRolls : policy.repeatRolls;
                var supplies = approvedBasicSupply ? BasicSupplies : policy.consumables;
                Cycles++;
                next += intervalSeconds;
                int level = seconds >= TierPolicy.levelThreeAt ? 3 : seconds >= TierPolicy.levelTwoAt ? 2 : 1;
                GuaranteedRolls += guaranteed;
                int regional = regions * policy.minimumPerRegion;
                for (int i = 0; i < guaranteed; i++)
                {
                    var entry = Pick(supplies);
                    int quantity = bundleQuantities.Get(approvedBasicSupply ? entry.id : "legacy/" + entry.id);
                    Generate(new Roll("consumables", entry,
                        i < regional ? i / policy.minimumPerRegion : -1, seconds, level, quantity), resolve, place);
                }
                foreach (var group in policy.extraGroups)
                {
                    if (HasApprovedInstallations && group.id == "deployables") continue;
                    int chance = level == 3 ? group.lateChance : group.earlyChance;
                    for (int i = 0; i < policy.groupAttempts; i++)
                    {
                        if (random.Next(100) >= chance) continue;
                        var entry = Pick(group.entries);
                        if ((HasApprovedOtherGear && entry.id == "passive-gear") ||
                            (HasApprovedEquipment && (entry.id is "primary" or "armor"))) continue;
                        var quantity = bundleQuantities.Get(GroupQuantityId(group.id, entry.id));
                        Generate(new Roll(group.id, entry, -1, seconds, level, quantity), resolve, place);
                    }
                }
                if (HasApprovedInstallations) GenerateInstallations(seconds, level, resolve, place);
                else if (placeSupport != null) Spawned += placeSupport(seconds);
                if (HasApprovedOtherGear) GenerateOtherEquipment(seconds, place);
                if (specialSupplyVersion != FarmSpecialSupplyVersion.Legacy) GenerateSpecialSupplies(seconds, place);
                if (HasApprovedEquipment) GenerateApprovedEquipment(seconds, resolve, place);
                if (UsesPartsReservationLedger) GenerateApprovedParts(seconds, place);
                RoundBoundary?.Invoke(seconds, true);
            } while (elapsed >= next);
            return true;
        }

        private void GenerateInstallations(int seconds, int level, Func<Roll, int, Random, Candidate?> resolve,
            Func<Roll, Candidate, FarmPlacement> place)
        {
            var choices = new CheckpointRandom(unchecked((random.Snapshot.seed ^ 0x38a31) + seconds));
            for (int draw = 0; draw < SlotCount(LootGroup.Installation, seconds); draw++)
            {
                var candidate = PickInstallation(FarmPolicy.ApprovedInstallationLoot, choices.Next(100));
                if (candidate.Id == EquipmentContent.OccupiedStationId && installationVersion == FarmInstallationVersion.ReservedStation)
                {
                    InstallationSkippedReserved++;
                    RecordLoot(LootGroup.Installation, FarmPlacement.Unsupported);
                    continue;
                }
                if (candidate.IsGenerator && GeneratorCount >= policy.generatorLimit)
                    candidate = PickInstallation(FarmPolicy.InstallationRerolls, choices.Next(FarmPolicy.InstallationRerollWeight));

                var entry = new FarmPolicy.Entry(candidate.Id, candidate.Weight, bundleQuantities.Get(candidate.Id));
                Generate(new Roll("installation", entry, -1, seconds, level), resolve, place);
            }
        }

        internal static LootCandidate PickInstallation(LootCandidate[] candidates, int ticket)
        {
            foreach (var candidate in candidates)
            {
                ticket -= candidate.Weight;
                if (ticket < 0) return candidate;
            }
            throw new InvalidOperationException("Incomplete installation weights.");
        }

        private void GenerateOtherEquipment(int seconds, Func<Roll, Candidate, FarmPlacement> place)
        {
            var choices = new CheckpointRandom(unchecked((random.Snapshot.seed ^ 0x38f31) + seconds));
            for (int draw = 0; draw < SlotCount(LootGroup.OtherEquipment, seconds); draw++)
            {
                int tier = TierPolicy.TierAt(seconds, choices.Next(100));
                var item = EquipmentContent.PickApprovedOtherGear(tier, choices,
                    id => otherEquipmentTierThree.GetValueOrDefault(id) >= ScheduledLootSession.TierThreePerId,
                    otherGearVersion);
                if (item == null)
                {
                    MissingDefinitions++;
                    RecordLoot(LootGroup.OtherEquipment, FarmPlacement.NoCandidate);
                    continue;
                }
                var roll = new Roll("other-equipment", new FarmPolicy.Entry(item.Id, 1), -1, seconds, tier);
                PlaceResolved(roll, new Candidate(item, item.Level), place);
            }
        }

        private FarmPolicy.Entry[] BuildBasicSupplies(int[] weights) =>
            FarmPolicy.ApprovedBasicSupplies.Select((entry, index) => new FarmPolicy.Entry(entry.id,
                weights is { Length: > 0 } ? weights[index] : entry.weight, bundleQuantities.Get(entry.id))).ToArray();

        private SupplyBundleQuantities DefaultBundleQuantities(FarmSpecialSupplyVersion version, FarmPolicy.Entry[] basicSupplies) =>
            new(basicSupplies.Concat(SpecialSupplyPool(version)).Select(entry => (entry.id, entry.quantity))
                .Concat(FarmPolicy.ApprovedInstallationLoot.Select(entry => (entry.Id, entry.Quantity)))
                .Concat(policy.consumables.Select(entry => ("legacy/" + entry.id, entry.quantity)))
                .Concat(policy.extraGroups.SelectMany(group => group.entries.Select(entry =>
                    (GroupQuantityId(group.id, entry.id), entry.quantity)))));

        private static FarmPolicy.Entry[] SpecialSupplyPool(FarmSpecialSupplyVersion version) =>
            version == FarmSpecialSupplyVersion.SmokeSupply ? FarmPolicy.ApprovedSpecialSupplies : FarmPolicy.LegacySpecialSupplies;

        private void GenerateSpecialSupplies(int seconds, Func<Roll, Candidate, FarmPlacement> place)
        {
            var choices = new CheckpointRandom(unchecked((random.Snapshot.seed ^ 0x38131) + seconds));
            for (int draw = 0; draw < SlotCount(LootGroup.Special, seconds); draw++)
            {
                var entry = Pick(SpecialSupplyPool(specialSupplyVersion), choices);
                if (entry.id == "fuel" && specialSupplyVersion == FarmSpecialSupplyVersion.ReservedFuel)
                {
                    SpecialSkippedFuel++;
                    RecordLoot(LootGroup.Special, FarmPlacement.Unsupported);
                    continue;
                }
                bool reserved = specialSupplyVersion < FarmSpecialSupplyVersion.InventoryOnlyItems &&
                    entry.id is EquipmentContent.GrenadeId or EquipmentContent.MineId;
                var item = reserved ? null : EquipmentContent.Find(entry.id);
                if (item == null)
                {
                    SpecialSkippedUnavailable++;
                    RecordLoot(LootGroup.Special, FarmPlacement.Unsupported);
                    continue;
                }
                var roll = new Roll("special-supplies", entry, -1, seconds, item.Level, bundleQuantities.Get(entry.id));
                PlaceResolved(roll, new Candidate(item, item.Level), place);
            }
        }

        private void GenerateApprovedParts(int seconds, Func<Roll, Candidate, FarmPlacement> place)
        {
            var choices = new CheckpointRandom(unchecked((random.Snapshot.seed ^ 0x38c31) + seconds));
            var candidates = new CheckpointRandom(unchecked((random.Snapshot.seed ^ 0x38c32) + seconds));
            for (int draw = 0; draw < SlotCount(LootGroup.Parts, seconds); draw++)
            {
                int tier = TierPolicy.TierAt(seconds, choices.Next(100));
                var item = PickApprovedPart(tier, candidates);
                if (item != null)
                {
                    var roll = new Roll(ApprovedPartsGroup, new FarmPolicy.Entry(item.Id, 1), -1, seconds, tier);
                    PlaceResolved(roll, new Candidate(item, item.Level), place);
                    continue;
                }

                RecordLoot(LootGroup.Parts, FarmPlacement.NoCandidate);
                RecordPartsReservation(tier);
            }
        }

        private ItemDefinition PickApprovedPart(int tier, Random choices)
        {
            bool frameEligible = CombinedGearTierThree(EquipmentContent.LightFrameId) < ScheduledLootSession.TierThreePerId;
            if (partsVersion == FarmPartsVersion.Reservations) return null;
            if (partsVersion == FarmPartsVersion.FrameOnly)
                return tier == 3 && frameEligible ? EquipmentContent.Find(EquipmentContent.LightFrameId) : null;

            return PickApprovedLoosePart(tier, choices, item => InApprovedPartPool(item) &&
                (item.Level != 3 || CombinedGearTierThree(item.Id) < ScheduledLootSession.TierThreePerId));
        }

        internal static ItemDefinition PickApprovedLoosePart(int tier, Random choices, Func<ItemDefinition, bool> eligiblePart)
        {
            for (int level = tier; level >= 1; level--)
            {
                var eligible = EquipmentContent.ApprovedParts.Where(item => item.Level == level && eligiblePart(item)).ToArray();
                if (eligible.Length > 0) return eligible[choices.Next(eligible.Length)];
            }
            return null;
        }

        private bool InApprovedPartPool(ItemDefinition item) => item.Id switch
        {
            EquipmentContent.AdvancedOpticId => partsVersion >= FarmPartsVersion.AdvancedOptic,
            EquipmentContent.BasicGripId or EquipmentContent.AdvancedGripId => partsVersion >= FarmPartsVersion.ApprovedGrips,
            EquipmentContent.QuickReloadPartId or EquipmentContent.CommonAmmoPartId => partsVersion >= FarmPartsVersion.DisplayUtilityParts,
            EquipmentContent.ShotgunAmmoPartId => partsVersion >= FarmPartsVersion.ShotgunAmmoPart,
            _ => true
        };

        private void RecordPartsReservation(int tier)
        {
            switch (tier)
            {
                case 1: PartsTierOneReserved++; break;
                case 2: PartsTierTwoReserved++; break;
                case 3: PartsTierThreeReserved++; break;
            }
        }

        private void GenerateApprovedEquipment(int seconds, Func<Roll, int, Random, Candidate?> resolve,
            Func<Roll, Candidate, FarmPlacement> place)
        {
            var choices = new CheckpointRandom(unchecked((random.Snapshot.seed ^ 0x38b31) + seconds));
            // Catalog-only picks use a separate stream so armor keeps its established ticket sequence.
            var displayChoices = equipmentVersion >= FarmEquipmentVersion.AutomaticDisplay
                ? new CheckpointRandom(unchecked((random.Snapshot.seed ^ 0x38b33) + seconds)) : null;
            // New precision candidates never consume a draw from the existing automatic selection stream.
            var precisionChoices = equipmentVersion >= FarmEquipmentVersion.PrecisionDisplay
                ? new CheckpointRandom(unchecked((random.Snapshot.seed ^ 0x38b34) + seconds)) : null;
            var closeAndSupportChoices = equipmentVersion >= FarmEquipmentVersion.CloseAndSupportDisplay
                ? new CheckpointRandom(unchecked((random.Snapshot.seed ^ 0x38b35) + seconds)) : null;
            for (int draw = 0; draw < SlotCount(LootGroup.Equipment, seconds); draw++)
            {
                if (choices.Next(100) >= ApprovedArmorWeight)
                {
                    FarmEquipmentBucket bucket = FarmEquipmentBucket.Unknown;
                    int tier = 0;
                    var display = displayChoices == null ? null :
                        PickDisplayEquipment(seconds, displayChoices, precisionChoices, closeAndSupportChoices, out bucket, out tier);
                    if (display == null)
                    {
                        EquipmentReserved++;
                        RecordLoot(LootGroup.Equipment, FarmPlacement.NoCandidate);
                        RecordEquipmentLoot(SupplySource.Farm, bucket, tier, FarmPlacement.NoCandidate);
                    }
                    else
                    {
                        var displayRoll = new Roll(DisplayEquipmentGroup, new FarmPolicy.Entry(display.Id, 1), -1,
                            seconds, display.Level);
                        PlaceResolved(displayRoll, new Candidate(display, display.Level), place);
                    }
                    continue;
                }

                var item = PickApprovedArmor(TierPolicy.TierAt(seconds, choices.Next(100)), choices,
                    equipmentVersion, id => CombinedGearTierThree(id) >= ScheduledLootSession.TierThreePerId);
                var roll = new Roll(ApprovedArmorGroup, new FarmPolicy.Entry(item.Id, 1), -1, seconds, item.Tier);
                var resolved = resolve(roll, item.Tier, choices);
                if (!resolved.HasValue || resolved.Value.Definition.Kind != ItemKind.Armor ||
                    resolved.Value.Definition.Id != item.Id || resolved.Value.Level != item.Tier)
                {
                    EquipmentReserved++;
                    RecordLoot(LootGroup.Equipment, FarmPlacement.Unsupported);
                    RecordEquipmentLoot(SupplySource.Farm, FarmEquipmentBucket.Armor, item.Tier, FarmPlacement.Unsupported);
                    continue;
                }
                PlaceResolved(roll, resolved.Value, place);
            }
        }

        private ItemDefinition PickDisplayEquipment(int seconds, Random choices, Random precisionChoices,
            Random closeAndSupportChoices, out FarmEquipmentBucket bucket, out int requestedTier)
        {
            int categoryTicket = choices.Next(100);
            requestedTier = TierPolicy.TierAt(seconds, choices.Next(100));
            if (CatalogWeights is { } weights)
            {
                var catalogCategory = weights.Roll(categoryTicket);
                bucket = FarmEquipmentLootRow.BucketFor(catalogCategory);
                return DevelopmentSupplySchedule.PickCatalogRecord(catalogCategory, requestedTier, choices,
                    id => CombinedGearTierThree(id) >= ScheduledLootSession.TierThreePerId);
            }

            var category = EquipmentContent.RollPrimaryClass(categoryTicket);
            bucket = FarmEquipmentLootRow.BucketFor(category);
            if (!InDisplayPool(category, equipmentVersion)) return null;

            var itemChoices = category switch
            {
                PrimaryClass.Precision => precisionChoices,
                PrimaryClass.CloseRange or PrimaryClass.Support => closeAndSupportChoices,
                _ => choices
            };
            return PickDisplayEquipmentForTier(category, requestedTier, itemChoices,
                id => CombinedGearTierThree(id) >= ScheduledLootSession.TierThreePerId);
        }

        internal static ItemDefinition PickDisplayEquipmentForTier(PrimaryClass category, int requestedTier,
            Random choices, Func<string, bool> capped)
        {
            for (int tier = requestedTier; tier >= 1; tier--)
            {
                var eligible = InventoryCatalog.FarmDisplayEquipment.Where(item => item.Category == category && item.Level == tier &&
                    (tier != 3 || capped?.Invoke(item.Id) != true)).ToArray();
                if (eligible.Length != 0) return eligible[choices.Next(eligible.Length)];
            }
            return null;
        }

        private static bool InDisplayPool(PrimaryClass category, FarmEquipmentVersion version) => category switch
        {
            PrimaryClass.Rifle => version >= FarmEquipmentVersion.AutomaticDisplay,
            PrimaryClass.Precision => version >= FarmEquipmentVersion.PrecisionDisplay,
            PrimaryClass.CloseRange or PrimaryClass.Support => version >= FarmEquipmentVersion.CloseAndSupportDisplay,
            _ => false
        };

        internal static LootCandidate PickApprovedArmor(int requestedTier, Random choices,
            FarmEquipmentVersion version, Func<string, bool> capped = null)
        {
            for (int tier = requestedTier; tier >= 1; tier--)
            {
                var eligible = FarmPolicy.ApprovedArmors.Where(item => item.Tier == tier && InArmorPool(item, version) &&
                    (item.Tier != 3 || capped?.Invoke(item.Id) != true)).ToArray();
                if (eligible.Length != 0) return eligible[choices.Next(eligible.Length)];
            }
            throw new InvalidOperationException("No eligible tier-one armor in the approved catalog.");
        }

        private FarmPolicy.Entry Pick(FarmPolicy.Entry[] entries) => Pick(entries, random);

        private static bool InArmorPool(LootCandidate item, FarmEquipmentVersion version) =>
            item.Id != InventoryCatalog.ShockGuardId || version >= FarmEquipmentVersion.ShockGuard;

        internal static FarmPolicy.Entry Pick(FarmPolicy.Entry[] entries, Random choices)
        {
            int choice = choices.Next(100);
            foreach (var entry in entries)
            {
                if (choice < entry.weight) return entry;
                choice -= entry.weight;
            }
            throw new InvalidOperationException("Incomplete farming weights.");
        }

        private void Generate(Roll roll, Func<Roll, int, Random, Candidate?> resolve,
            Func<Roll, Candidate, FarmPlacement> place)
        {
            bool generator = roll.Category == "generator";
            if (generator && roll.Quantity > policy.generatorLimit - GeneratorCount)
            {
                RecordLoot(ScheduledGroup(roll), FarmPlacement.Unsupported);
                return;
            }
            int maxLevel = roll.Quantity > policy.levelThreeLimit - LevelThreeCount ? Math.Min(2, roll.Level) : roll.Level;
            var candidate = resolve(roll, maxLevel, random);
            // Retain the legacy choice draw. The approved schedule owns placement of its IDs.
            if (partsVersion >= FarmPartsVersion.FrameOnly && roll.Category == "stock-frame") return;
            if (partsVersion >= FarmPartsVersion.Approved && candidate.HasValue &&
                EquipmentContent.ApprovedParts.Any(part => part.Id == candidate.Value.Definition.Id && InApprovedPartPool(part)))
                return;
            if (!candidate.HasValue)
            {
                MissingDefinitions++;
                RecordLoot(ScheduledGroup(roll), FarmPlacement.Unsupported);
                return;
            }
            var selected = candidate.Value;
            if (selected.Level < 1 || selected.Level > maxLevel)
            {
                RecordLoot(ScheduledGroup(roll), FarmPlacement.Unsupported);
                return;
            }
            PlaceResolved(roll, selected, place);
        }

        private void PlaceResolved(Roll roll, Candidate selected, Func<Roll, Candidate, FarmPlacement> place)
        {
            var result = place(roll, selected);
            if (roll.Group is ApprovedArmorGroup or DisplayEquipmentGroup)
                RecordEquipmentLoot(SupplySource.Farm, FarmEquipmentLootRow.BucketFor(selected.Definition), selected.Level, result);
            if (lootLedger != null)
                RecordLoot(ScheduledGroup(roll), result, SupplyCrate.BundleUnits(selected.Definition, roll.Quantity));
            switch (result)
            {
                case FarmPlacement.Spawned:
                    Spawned++;
                    if (roll.Group == "consumables") SpawnedConsumables++;
                    if (roll.Group == "installation") InstallationPlaced++;
                    if (roll.Group == "special-supplies") SpecialPlaced++;
                    if (roll.Category == "generator") GeneratorCount += roll.Quantity;
                    if (roll.Group == "other-equipment")
                    {
                        OtherEquipmentPlaced++;
                        if (selected.Level == 3)
                            otherEquipmentTierThree[roll.Category] = otherEquipmentTierThree.GetValueOrDefault(roll.Category) + 1;
                    }
                    else if (roll.Group == ApprovedArmorGroup)
                    {
                        ArmorPlaced++;
                        if (selected.Level == 3)
                            armorTierThree[roll.Category] = armorTierThree.GetValueOrDefault(roll.Category) + 1;
                    }
                    else if (roll.Group == DisplayEquipmentGroup)
                    {
                        DisplayEquipmentPlaced++;
                        if (selected.Level == 3)
                            displayTierThree[roll.Category] = displayTierThree.GetValueOrDefault(roll.Category) + 1;
                    }
                    else if (roll.Group == ApprovedPartsGroup)
                    {
                        if (selected.Definition.Id == EquipmentContent.LightFrameId) lightFramesPlaced++;
                        else
                        {
                            otherPartsPlaced++;
                            if (selected.Definition.Id == EquipmentContent.AdvancedOpticId) advancedOpticsPlaced++;
                        }
                    }
                    else if (selected.Level == 3) LevelThreeCount += roll.Quantity;
                    break;
                case FarmPlacement.NoPosition:
                    Unplaced++;
                    if (roll.Group == "special-supplies") SpecialUnplaced++;
                    if (roll.Group == ApprovedArmorGroup) ArmorUnplaced++;
                    if (roll.Group == DisplayEquipmentGroup) DisplayEquipmentUnplaced++;
                    if (roll.Group == ApprovedPartsGroup) partsUnplaced++;
                    break;
                default:
                    MissingDefinitions++;
                    if (roll.Group == "special-supplies") SpecialSkippedUnavailable++;
                    if (roll.Group is ApprovedArmorGroup or DisplayEquipmentGroup) EquipmentReserved++;
                    if (roll.Group == ApprovedPartsGroup) RecordPartsReservation(roll.Level);
                    break;
            }
        }
    }
}
