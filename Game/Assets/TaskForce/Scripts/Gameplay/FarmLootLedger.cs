using System;

namespace TaskForce.Rts
{
    [Serializable]
    internal struct FarmLootCounts
    {
        public long piles, units, skipped, noPosition;
        // Older saves omitted this subset. Their skipped totals remain valid.
        public long noCandidate;
        internal long Attempts => piles + skipped + noPosition;
        internal bool IsEmpty => piles == 0 && units == 0 && skipped == 0 && noPosition == 0 && noCandidate == 0;
        internal bool Valid => piles is >= 0 and <= int.MaxValue && units >= piles &&
            units <= (long)int.MaxValue * int.MaxValue && skipped is >= 0 and <= int.MaxValue &&
            noPosition is >= 0 and <= int.MaxValue && noCandidate >= 0 && noCandidate <= skipped;

        internal void Record(FarmPlacement result, int quantity)
        {
            switch (result)
            {
                case FarmPlacement.Spawned: piles++; units += quantity; break;
                case FarmPlacement.NoPosition: noPosition++; break;
                case FarmPlacement.NoCandidate: skipped++; noCandidate++; break;
                default: skipped++; break;
            }
        }
    }

    [Serializable]
    internal sealed class FarmLootLedger
    {
        internal const int GroupCount = 6;
        public int firstRecordedCycle;
        public bool fixedKnown;
        public FarmLootCounts fixedSupplies, legacy;
        public FarmLootCounts[] scheduled = new FarmLootCounts[GroupCount];

        internal bool IsEmptySerializationPlaceholder =>
            firstRecordedCycle == 0 && !fixedKnown && fixedSupplies.IsEmpty && legacy.IsEmpty &&
            (scheduled == null || scheduled.Length == 0 ||
                (scheduled.Length == GroupCount && Array.TrueForAll(scheduled, counts => counts.IsEmpty)));

        internal FarmLootLedger Snapshot() => new()
        {
            firstRecordedCycle = firstRecordedCycle, fixedKnown = fixedKnown, fixedSupplies = fixedSupplies,
            legacy = legacy, scheduled = (FarmLootCounts[])scheduled.Clone()
        };
    }
}
