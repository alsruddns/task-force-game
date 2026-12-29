using System;

namespace TaskForce.Rts
{
    [Serializable]
    internal struct FarmLootCounts
    {
        public long piles, units, skipped, noPosition;
        internal long Attempts => piles + skipped + noPosition;
        internal bool Valid => piles is >= 0 and <= int.MaxValue && units >= piles &&
            units <= (long)int.MaxValue * int.MaxValue && skipped is >= 0 and <= int.MaxValue &&
            noPosition is >= 0 and <= int.MaxValue;

        internal void Record(FarmPlacement result, int quantity)
        {
            switch (result)
            {
                case FarmPlacement.Spawned: piles++; units += quantity; break;
                case FarmPlacement.NoPosition: noPosition++; break;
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

        internal FarmLootLedger Snapshot() => new()
        {
            firstRecordedCycle = firstRecordedCycle, fixedKnown = fixedKnown, fixedSupplies = fixedSupplies,
            legacy = legacy, scheduled = (FarmLootCounts[])scheduled.Clone()
        };
    }
}
