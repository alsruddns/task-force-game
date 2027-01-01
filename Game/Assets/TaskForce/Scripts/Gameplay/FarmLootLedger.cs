using System;
using System.Collections.Generic;
using System.Linq;

namespace TaskForce.Rts
{
    [Serializable]
    internal struct FarmLootCounts
    {
        public long piles, units, skipped, noPosition;
        // Older saves omitted this subset. Their skipped totals remain valid.
        public long noCandidate, capped;
        internal long Attempts => piles + skipped + noPosition;
        internal bool IsEmpty => piles == 0 && units == 0 && skipped == 0 && noPosition == 0 && noCandidate == 0 && capped == 0;
        internal bool Valid => piles is >= 0 and <= int.MaxValue && units >= piles &&
            units <= (long)int.MaxValue * int.MaxValue && skipped is >= 0 and <= int.MaxValue &&
            noPosition is >= 0 and <= int.MaxValue && noCandidate >= 0 && noCandidate <= skipped && capped >= 0 && capped <= skipped - noCandidate;

        internal void Record(FarmPlacement result, int quantity)
        {
            switch (result)
            {
                case FarmPlacement.Spawned: piles++; units += quantity; break;
                case FarmPlacement.NoPosition: noPosition++; break;
                case FarmPlacement.NoCandidate: skipped++; noCandidate++; break;
                case FarmPlacement.Capped: skipped++; capped++; break;
                default: skipped++; break;
            }
        }
    }

    internal enum FarmEquipmentBucket
    {
        Unknown, Armor, Parts, Automatic, Shotgun, Machine, Sniper, SemiAuto, Flamethrower, EnergyWeapon,
        GrenadeLauncher, Mortar
    }

    [Serializable]
    internal struct FarmEquipmentLootRow
    {
        public SupplySource source;
        public FarmEquipmentBucket bucket;
        public int tier;
        public FarmLootCounts counts;

        internal static FarmEquipmentBucket BucketFor(EquipmentCatalogCategory category) => category switch
        {
            EquipmentCatalogCategory.Automatic => FarmEquipmentBucket.Automatic,
            EquipmentCatalogCategory.Shotgun => FarmEquipmentBucket.Shotgun,
            EquipmentCatalogCategory.Machine => FarmEquipmentBucket.Machine,
            EquipmentCatalogCategory.Sniper => FarmEquipmentBucket.Sniper,
            EquipmentCatalogCategory.SemiAuto => FarmEquipmentBucket.SemiAuto,
            EquipmentCatalogCategory.Flamethrower => FarmEquipmentBucket.Flamethrower,
            EquipmentCatalogCategory.EnergyWeapon => FarmEquipmentBucket.EnergyWeapon,
            EquipmentCatalogCategory.GrenadeLauncher => FarmEquipmentBucket.GrenadeLauncher,
            EquipmentCatalogCategory.Mortar => FarmEquipmentBucket.Mortar,
            _ => FarmEquipmentBucket.Unknown
        };

        internal static FarmEquipmentBucket BucketFor(PrimaryClass category) => category switch
        {
            PrimaryClass.Rifle => FarmEquipmentBucket.Automatic,
            PrimaryClass.CloseRange => FarmEquipmentBucket.Shotgun,
            PrimaryClass.Support => FarmEquipmentBucket.Machine,
            PrimaryClass.Precision => FarmEquipmentBucket.Sniper,
            _ => FarmEquipmentBucket.Unknown
        };

        internal static FarmEquipmentBucket BucketFor(ItemDefinition item) => item.Kind switch
        {
            ItemKind.Armor => FarmEquipmentBucket.Armor,
            ItemKind.Part => FarmEquipmentBucket.Parts,
            _ => ApprovedEquipmentCatalog.TryGet(item.Id, out var entry) ? BucketFor(entry.Category) : FarmEquipmentBucket.Unknown
        };
    }

    [Serializable]
    internal sealed class FarmLootLedger
    {
        internal const int GroupCount = 6;
        public int firstRecordedCycle;
        public bool fixedKnown;
        public FarmLootCounts fixedSupplies, legacy;
        public FarmLootCounts[] scheduled = new FarmLootCounts[GroupCount];

        public bool equipmentDetailsKnown, equipmentHistoryPartial;
        public FarmEquipmentLootRow[] equipmentDetails = Array.Empty<FarmEquipmentLootRow>();

        internal bool ValidEquipmentDetails
        {
            get
            {
                if (!equipmentDetailsKnown) return !equipmentHistoryPartial && equipmentDetails is null or { Length: 0 };
                if (equipmentDetails == null || equipmentDetails.Length > 3 * 12 * 4) return false;
                var keys = new HashSet<(SupplySource, FarmEquipmentBucket, int)>();
                return equipmentDetails.All(row =>
                    row.source is SupplySource.Farm or SupplySource.LogisticsGear or SupplySource.LuckyDrawQa &&
                    Enum.IsDefined(typeof(FarmEquipmentBucket), row.bucket) && row.tier is >= 0 and <= 3 &&
                    row.counts.Valid && row.counts.Attempts > 0 &&
                    (row.counts.piles == 0 || (row.tier > 0 && row.bucket != FarmEquipmentBucket.Unknown)) &&
                    row.counts.units == row.counts.piles && keys.Add((row.source, row.bucket, row.tier)));
            }
        }

        internal void RecordEquipment(SupplySource source, FarmEquipmentBucket bucket, int tier, FarmPlacement result)
        {
            if (!equipmentDetailsKnown) return;
            int index = Array.FindIndex(equipmentDetails, row => row.source == source && row.bucket == bucket && row.tier == tier);
            if (index < 0)
            {
                index = equipmentDetails.Length;
                Array.Resize(ref equipmentDetails, index + 1);
                equipmentDetails[index] = new FarmEquipmentLootRow { source = source, bucket = bucket, tier = tier };
            }
            equipmentDetails[index].counts.Record(result, 1);
        }

        internal bool IsEmptySerializationPlaceholder =>
            firstRecordedCycle == 0 && !fixedKnown && fixedSupplies.IsEmpty && legacy.IsEmpty &&
            !equipmentDetailsKnown && ValidEquipmentDetails &&
            (scheduled == null || scheduled.Length == 0 ||
                (scheduled.Length == GroupCount && Array.TrueForAll(scheduled, counts => counts.IsEmpty)));

        internal FarmLootLedger Snapshot() => new()
        {
            firstRecordedCycle = firstRecordedCycle, fixedKnown = fixedKnown, fixedSupplies = fixedSupplies,
            legacy = legacy, scheduled = (FarmLootCounts[])scheduled.Clone(),
            equipmentDetailsKnown = equipmentDetailsKnown, equipmentHistoryPartial = equipmentHistoryPartial,
            equipmentDetails = equipmentDetails?.ToArray()
        };
    }
}
