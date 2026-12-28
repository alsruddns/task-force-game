using System;

namespace TaskForce.Rts
{
    internal enum FarmPlacement { Spawned, Unsupported, NoPosition }

    internal sealed class FarmSession
    {
        internal readonly struct Roll
        {
            internal readonly string Group, Category;
            internal readonly int Quantity, Region, Seconds, Level;

            internal Roll(string group, FarmPolicy.Entry entry, int region, int seconds, int level)
            {
                Group = group;
                Category = entry.id;
                Quantity = entry.quantity;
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

        private readonly FarmPolicy policy;
        private readonly int regions;
        private readonly Random random;
        private int next;
        internal int Cycles { get; private set; }
        internal int LevelThreeCount { get; private set; }
        internal int GeneratorCount { get; private set; }
        internal int GuaranteedRolls { get; private set; }
        internal int Spawned { get; private set; }
        internal int SpawnedConsumables { get; private set; }
        internal int MissingDefinitions { get; private set; }
        internal int Unplaced { get; private set; }

        internal FarmSession(FarmPolicy policy, int regions, int seed, int fixedGenerators = 0)
        {
            if (!policy.ValidFor(regions)) throw new ArgumentException("Invalid farming policy.", nameof(policy));
            this.policy = policy;
            this.regions = regions;
            if (fixedGenerators < 0 || fixedGenerators > policy.generatorLimit)
                throw new ArgumentOutOfRangeException(nameof(fixedGenerators));
            GeneratorCount = fixedGenerators;
            random = new Random(seed);
        }

        internal bool Advance(double elapsed, Func<Roll, int, Random, Candidate?> resolve,
            Func<Roll, Candidate, FarmPlacement> place)
        {
            if (elapsed < next) return false;
            do
            {
                int seconds = next;
                int guaranteed = Cycles == 0 ? policy.startingRolls : policy.repeatRolls;
                Cycles++;
                next += policy.intervalSeconds;
                int level = seconds >= policy.levelThreeAt ? 3 : seconds >= policy.levelTwoAt ? 2 : 1;
                GuaranteedRolls += guaranteed;
                int regional = regions * policy.minimumPerRegion;
                for (int i = 0; i < guaranteed; i++)
                    Generate(new Roll("consumables", Pick(policy.consumables),
                        i < regional ? i / policy.minimumPerRegion : -1, seconds, level), resolve, place);
                foreach (var group in policy.extraGroups)
                {
                    int chance = level == 3 ? group.lateChance : group.earlyChance;
                    for (int i = 0; i < policy.groupAttempts; i++)
                        if (random.Next(100) < chance)
                            Generate(new Roll(group.id, Pick(group.entries), -1, seconds, level), resolve, place);
                }
            } while (elapsed >= next);
            return true;
        }

        private FarmPolicy.Entry Pick(FarmPolicy.Entry[] entries)
        {
            int choice = random.Next(100);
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
            if (generator && roll.Quantity > policy.generatorLimit - GeneratorCount) return;
            int maxLevel = roll.Quantity > policy.levelThreeLimit - LevelThreeCount ? Math.Min(2, roll.Level) : roll.Level;
            var candidate = resolve(roll, maxLevel, random);
            if (!candidate.HasValue) { MissingDefinitions++; return; }
            var selected = candidate.Value;
            if (selected.Level < 1 || selected.Level > maxLevel) return;
            switch (place(roll, selected))
            {
                case FarmPlacement.Spawned:
                    Spawned++;
                    if (roll.Group == "consumables") SpawnedConsumables++;
                    if (generator) GeneratorCount += roll.Quantity;
                    if (selected.Level == 3) LevelThreeCount += roll.Quantity;
                    break;
                case FarmPlacement.NoPosition: Unplaced++; break;
                default: MissingDefinitions++; break;
            }
        }
    }
}
