using System;
using System.Collections.Generic;
using System.Linq;

namespace TaskForce.Rts
{
    internal enum LootGroup { Basic, Special, Equipment, Parts, OtherEquipment, Installation }

    internal readonly struct LootCandidate
    {
        internal readonly string Id;
        internal readonly LootGroup Group;
        internal readonly int Tier, Weight, Quantity;
        internal readonly bool IsGenerator, IsArmor;

        internal LootCandidate(string id, LootGroup group, int tier = 0, bool isGenerator = false, int weight = 1, int quantity = 1,
            bool isArmor = false)
        {
            Id = id;
            Group = group;
            Tier = tier;
            IsGenerator = isGenerator;
            IsArmor = isArmor;
            Weight = weight;
            Quantity = quantity;
        }

        internal LootCandidate WithQuantity(int quantity) => new(Id, Group, Tier, IsGenerator, Weight, quantity, IsArmor);
    }

    internal readonly struct LootSlot
    {
        internal readonly LootGroup Group;
        internal readonly long Seconds;
        internal readonly int Region, Tier;
        internal readonly bool? ArmorPool;

        internal LootSlot(LootGroup group, long seconds, int region, int tier, bool? armorPool)
        {
            Group = group;
            Seconds = seconds;
            Region = region;
            Tier = tier;
            ArmorPool = armorPool;
        }
    }

    [Serializable]
    internal struct LootGroupTally
    {
        public int succeeded, unsupported, noPosition, noCandidate, capped, fallback;
        internal long PlacementAttempts => (long)succeeded + unsupported + noPosition;
        internal long Scheduled => PlacementAttempts + noCandidate + capped;
        internal bool Valid => succeeded >= 0 && unsupported >= 0 && noPosition >= 0 &&
            noCandidate >= 0 && capped >= 0 && fallback >= 0 && fallback <= PlacementAttempts;
    }

    [Serializable]
    internal sealed class ScheduledLootCheckpoint
    {
        [Serializable]
        internal struct ItemSuccess
        {
            public string id;
            public int count;
        }

        public int version, cycles, regions, minimumPerRegion, fixedGenerators, randomGenerators;
        public bool splitEquipment, occupiedSeatQa;
        public RandomCheckpoint choice;
        [System.Runtime.Serialization.OptionalField] public FarmTierPolicy tierPolicy;
        [System.Runtime.Serialization.OptionalField] public SupplyBundleQuantities.Entry[] bundleQuantities;
        public ItemSuccess[] tierThree, successful, deliveredTierThree;
        public LootGroupTally[] groups;

        // JsonUtility writes a null inline object as an empty serialized record.
        internal bool IsEmptySerializationPlaceholder =>
            version == 0 && cycles == 0 && regions == 0 && minimumPerRegion == 0 &&
            fixedGenerators == 0 && randomGenerators == 0 && !splitEquipment && !occupiedSeatQa &&
            choice.seed == 0 && choice.draws == 0 && tierPolicy.Equals(default(FarmTierPolicy)) &&
            (bundleQuantities == null || bundleQuantities.Length == 0) &&
            (tierThree == null || tierThree.Length == 0) && (successful == null || successful.Length == 0) &&
            (deliveredTierThree == null || deliveredTierThree.Length == 0) && (groups == null || groups.Length == 0);
    }

    // The fixed-bundle contract is independent of the legacy live FarmSession.
    // Its caller owns position selection and acknowledges successful world placement.
    internal sealed class ScheduledLootSession
    {
        internal const int IntervalSeconds = 210;
        internal FarmTierPolicy TierPolicy { get; }
        internal const int TierThreePerId = 2, GeneratorLimit = 2;
        private const int Version = 2, GroupCount = 6;
        private readonly int regions, minimumPerRegion, fixedGenerators;
        private readonly bool splitEquipment;
        private readonly LootCandidate[][] candidates;
        private readonly SupplyBundleQuantities bundleQuantities;
        private readonly LootGroupTally[] groups = new LootGroupTally[GroupCount];
        private readonly Dictionary<string, int> tierThree = new(StringComparer.Ordinal);
        private readonly Dictionary<string, int> deliveredTierThree = new(StringComparer.Ordinal);
        private readonly Dictionary<string, int> successful = new(StringComparer.Ordinal);
        private CheckpointRandom random;
        private int randomGenerators;
        private bool advancing, delivering, faulted;
        internal int Cycles { get; private set; }
        internal long NextSeconds => (long)Cycles * IntervalSeconds;
        internal int GeneratorCount => fixedGenerators + randomGenerators;
        internal LootGroupTally Tally(LootGroup group) => groups[(int)group];
        internal int BundleQuantity(string id) => bundleQuantities.Get(id);
        internal int SuccessfulItems(string id) => successful.TryGetValue(id, out int count) ? count : 0;
        internal int SuccessfulTierThree(string id) => tierThree.TryGetValue(id, out int count) ? count : 0;
        internal int DeliveredTierThree(string id) => deliveredTierThree.GetValueOrDefault(id);
        internal int CombinedTierThree(string id) => SuccessfulTierThree(id) + DeliveredTierThree(id);

        internal bool TryDeliverTierThree(string id, Func<bool> deliver)
        {
            if (advancing || delivering || faulted || CombinedTierThree(id) >= TierThreePerId) return false;
            delivering = true;
            try
            {
                if (!deliver()) return false;
                deliveredTierThree[id] = deliveredTierThree.GetValueOrDefault(id) + 1;
                return true;
            }
            finally { delivering = false; }
        }

        internal ScheduledLootSession(IEnumerable<LootCandidate> catalog, int regions, int minimumPerRegion,
            int seed, int fixedGenerators = 0, bool splitEquipment = false, FarmTierPolicy? tierPolicy = null)
        {
            if (regions <= 0 || minimumPerRegion <= 0 || (long)regions * minimumPerRegion > SlotCount(LootGroup.Basic, 0))
                throw new ArgumentOutOfRangeException(nameof(minimumPerRegion));
            if (fixedGenerators is < 0 or > GeneratorLimit) throw new ArgumentOutOfRangeException(nameof(fixedGenerators));

            TierPolicy = tierPolicy ?? FarmTierPolicy.Default;
            if (!TierPolicy.Valid) throw new ArgumentException("Invalid loot tier policy.", nameof(tierPolicy));
            this.regions = regions;
            this.minimumPerRegion = minimumPerRegion;
            this.fixedGenerators = fixedGenerators;
            this.splitEquipment = splitEquipment;
            random = new CheckpointRandom(seed);

            var entries = catalog.OrderBy(entry => entry.Id, StringComparer.Ordinal).ToArray();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in entries)
            {
                if (string.IsNullOrWhiteSpace(entry.Id) || !ids.Add(entry.Id) || (uint)entry.Group >= GroupCount ||
                    (HasTiers(entry.Group) ? entry.Tier is < 1 or > 3 : entry.Tier != 0) ||
                    entry.Weight is < 1 or > 100 || entry.Quantity is < 1 or > 100 ||
                    (HasTiers(entry.Group) && entry.Weight != 1) ||
                    (entry.IsArmor && (entry.Group != LootGroup.Equipment || !splitEquipment)) ||
                    (entry.IsGenerator && (entry.Group != LootGroup.Installation || entry.Quantity != 1)))
                    throw new ArgumentException("Invalid or duplicate scheduled loot candidate.", nameof(catalog));
            }
            bundleQuantities = new SupplyBundleQuantities(entries.Select(entry => (entry.Id, entry.Quantity)));
            candidates = new LootCandidate[GroupCount * 4][];
            for (int index = 0; index < candidates.Length; index++)
                candidates[index] = entries.Where(entry => CandidateIndex(entry.Group, entry.Tier) == index).ToArray();
        }

        internal static bool HasTiers(LootGroup group) =>
            group is LootGroup.Equipment or LootGroup.Parts or LootGroup.OtherEquipment;

        internal static int SlotCount(LootGroup group, long seconds, FarmTierPolicy? tierPolicy = null) => group switch
        {
            LootGroup.Basic => 70,
            LootGroup.Special => 20,
            LootGroup.Equipment => seconds >= (tierPolicy ?? FarmTierPolicy.Default).levelThreeAt ? 15 : 10,
            LootGroup.Parts => seconds >= (tierPolicy ?? FarmTierPolicy.Default).levelThreeAt ? 10 : 5,
            LootGroup.OtherEquipment or LootGroup.Installation => 5,
            _ => throw new ArgumentOutOfRangeException(nameof(group))
        };

        internal static int TierAt(long seconds, int roll) => FarmTierPolicy.Default.TierAt(seconds, roll);

        internal bool Advance(double elapsed, Func<LootSlot, LootCandidate, FarmPlacement> place)
        {
            if (advancing || delivering || faulted) throw new InvalidOperationException("Loot cannot advance during placement or after a placement error.");
            if (!double.IsFinite(elapsed) || elapsed < 0 || elapsed > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(elapsed));
            if (place == null) throw new ArgumentNullException(nameof(place));
            if (elapsed < NextSeconds) return false;
            advancing = true;
            try
            {
                do
                {
                    long seconds = NextSeconds;
                    for (int category = 0; category < GroupCount; category++)
                    {
                        var group = (LootGroup)category;
                        int count = SlotCount(group, seconds, TierPolicy);
                        for (int slot = 0; slot < count; slot++)
                        {
                            int region = group == LootGroup.Basic && slot < regions * minimumPerRegion
                                ? slot / minimumPerRegion : -1;
                            int tier = HasTiers(group) ? TierPolicy.TierAt(seconds, random.Next(100)) : 0;
                            bool? armorPool = splitEquipment && group == LootGroup.Equipment ? random.Next(100) < 40 : null;
                            Generate(new LootSlot(group, seconds, region, tier, armorPool), place);
                        }
                    }
                    Cycles++;
                } while (elapsed >= NextSeconds);
                return true;
            }
            catch
            {
                // A callback may have already changed the world. Resume the world and loot together from a prior checkpoint.
                faulted = true;
                throw;
            }
            finally { advancing = false; }
        }

        private void Generate(LootSlot slot, Func<LootSlot, LootCandidate, FarmPlacement> place)
        {
            ref var tally = ref groups[(int)slot.Group];
            bool hasCappedCandidate = false;
            int minimumTier = HasTiers(slot.Group) ? 1 : 0;
            for (int tier = slot.Tier; tier >= minimumTier; tier--)
            {
                var table = candidates[CandidateIndex(slot.Group, tier)];
                int available = 0;
                foreach (var entry in table)
                {
                    if (!MatchesPool(slot, entry)) continue;
                    if (Capped(entry)) hasCappedCandidate = true;
                    else available += entry.Weight;
                }
                if (available == 0) continue;

                int index = random.Next(available);
                foreach (var entry in table)
                {
                    if (!MatchesPool(slot, entry) || Capped(entry)) continue;
                    index -= entry.Weight;
                    if (index >= 0) continue;
                    if (tier < slot.Tier) tally.fallback++;
                    switch (place(slot, entry))
                    {
                        case FarmPlacement.Spawned:
                            tally.succeeded++;
                            successful[entry.Id] = SuccessfulItems(entry.Id) + entry.Quantity;
                            if (entry.Tier == 3) tierThree[entry.Id] = successful[entry.Id];
                            if (entry.IsGenerator) randomGenerators++;
                            break;
                        case FarmPlacement.NoPosition: tally.noPosition++; break;
                        default: tally.unsupported++; break;
                    }
                    return;
                }
            }

            if (hasCappedCandidate) tally.capped++;
            else tally.noCandidate++;
        }

        private static bool MatchesPool(LootSlot slot, LootCandidate entry) =>
            !slot.ArmorPool.HasValue || slot.ArmorPool.Value == entry.IsArmor;

        private static int CandidateIndex(LootGroup group, int tier) => (int)group * 4 + tier;

        private bool Capped(LootCandidate entry) =>
            (entry.IsGenerator && GeneratorCount >= GeneratorLimit) ||
            (entry.Tier == 3 && entry.Quantity > TierThreePerId - CombinedTierThree(entry.Id));

        internal ScheduledLootCheckpoint Capture()
        {
            if (advancing || delivering || faulted) throw new InvalidOperationException("Capture loot only after a complete bundle.");
            return new ScheduledLootCheckpoint
            {
                version = Version, cycles = Cycles, regions = regions, minimumPerRegion = minimumPerRegion,
                fixedGenerators = fixedGenerators, randomGenerators = randomGenerators, choice = random.Snapshot,
                splitEquipment = splitEquipment, tierPolicy = TierPolicy, bundleQuantities = bundleQuantities.Capture(),
                tierThree = tierThree.OrderBy(entry => entry.Key, StringComparer.Ordinal)
                    .Select(entry => new ScheduledLootCheckpoint.ItemSuccess { id = entry.Key, count = entry.Value }).ToArray(),
                successful = successful.OrderBy(entry => entry.Key, StringComparer.Ordinal)
                    .Select(entry => new ScheduledLootCheckpoint.ItemSuccess { id = entry.Key, count = entry.Value }).ToArray(),
                deliveredTierThree = deliveredTierThree.OrderBy(entry => entry.Key, StringComparer.Ordinal)
                    .Select(entry => new ScheduledLootCheckpoint.ItemSuccess { id = entry.Key, count = entry.Value }).ToArray(),
                groups = (LootGroupTally[])groups.Clone()
            };
        }

        internal static ScheduledLootSession Restore(ScheduledLootCheckpoint saved, IEnumerable<LootCandidate> catalog,
            Func<string, bool> deliverableTierThree = null)
        {
            if (saved == null || !saved.tierPolicy.TryRestore(out var tiers) || saved.version != Version || saved.cycles < 0 || saved.tierThree == null || saved.successful == null ||
                saved.regions <= 0 || saved.minimumPerRegion <= 0 ||
                (long)saved.regions * saved.minimumPerRegion > SlotCount(LootGroup.Basic, 0) ||
                saved.groups?.Length != GroupCount || saved.fixedGenerators is < 0 or > GeneratorLimit ||
                saved.randomGenerators < 0 || saved.randomGenerators > GeneratorLimit - saved.fixedGenerators ||
                !saved.choice.Valid) return null;

            int earlyBundles = (tiers.levelThreeAt - 1) / IntervalSeconds + 1;
            int early = Math.Min(saved.cycles, earlyBundles);
            int late = saved.cycles - early;
            long tieredSuccesses = 0;
            for (int i = 0; i < GroupCount; i++)
            {
                var group = (LootGroup)i;
                var tally = saved.groups[i];
                long scheduled = (long)early * SlotCount(group, 0) + (long)late * SlotCount(group, tiers.levelThreeAt, tiers);
                if (!tally.Valid || tally.Scheduled != scheduled || (!HasTiers(group) && tally.fallback != 0)) return null;
                if (HasTiers(group)) tieredSuccesses += tally.succeeded;
            }
            if (saved.randomGenerators > saved.groups[(int)LootGroup.Installation].succeeded) return null;

            var entries = catalog.ToArray();
            var quantities = new SupplyBundleQuantities(entries.Select(entry => (entry.Id, entry.Quantity)))
                .Restore(saved.bundleQuantities);
            if (quantities == null) return null;
            entries = entries.Select(entry => entry.WithQuantity(quantities.Get(entry.Id))).ToArray();
            if (entries.Any(entry => entry.IsGenerator && entry.Quantity != 1)) return null;
            var result = new ScheduledLootSession(entries, saved.regions, saved.minimumPerRegion, saved.choice.seed,
                saved.fixedGenerators, saved.splitEquipment, tiers);
            long recordedTierThree = 0;
            foreach (var row in saved.tierThree)
            {
                if (string.IsNullOrWhiteSpace(row.id) || row.count is < 1 or > TierThreePerId ||
                    !result.tierThree.TryAdd(row.id, row.count)) return null;
                recordedTierThree += row.count;
            }
            if (recordedTierThree > tieredSuccesses || (late == 0 && recordedTierThree != 0)) return null;
            var byId = entries.ToDictionary(entry => entry.Id, StringComparer.Ordinal);
            var recordedBundles = new long[GroupCount];
            int generatorSuccesses = 0, tierThreeIds = 0;
            foreach (var row in saved.successful)
            {
                if (string.IsNullOrEmpty(row.id) || !byId.TryGetValue(row.id, out var entry) || row.count <= 0 ||
                    row.count % entry.Quantity != 0 || !result.successful.TryAdd(row.id, row.count)) return null;
                if (entry.Tier == 3)
                {
                    if (result.SuccessfulTierThree(row.id) != row.count) return null;
                    tierThreeIds++;
                }
                if (entry.IsGenerator)
                {
                    if (row.count > GeneratorLimit - generatorSuccesses) return null;
                    generatorSuccesses += row.count;
                }
                recordedBundles[(int)entry.Group] += row.count / entry.Quantity;
            }
            if (tierThreeIds != result.tierThree.Count || generatorSuccesses != saved.randomGenerators ||
                Enumerable.Range(0, GroupCount).Any(index => recordedBundles[index] != saved.groups[index].succeeded))
                return null;

            foreach (var row in saved.deliveredTierThree ?? Array.Empty<ScheduledLootCheckpoint.ItemSuccess>())
                if (string.IsNullOrWhiteSpace(row.id) || deliverableTierThree?.Invoke(row.id) != true ||
                    row.count < 1 || row.count > TierThreePerId - result.SuccessfulTierThree(row.id) ||
                    !result.deliveredTierThree.TryAdd(row.id, row.count)) return null;

            result.Cycles = saved.cycles;
            result.randomGenerators = saved.randomGenerators;
            result.random = CheckpointRandom.FromCheckpoint(saved.choice);
            Array.Copy(saved.groups, result.groups, GroupCount);
            return result;
        }
    }
}
