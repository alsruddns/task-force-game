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
        private CheckpointRandom random;
        private int next;
        private bool approvedBasicSupply, approvedInstallations;
        internal int Cycles { get; private set; }
        internal int LevelThreeCount { get; private set; }
        internal int GeneratorCount { get; private set; }
        internal int GuaranteedRolls { get; private set; }
        internal int Spawned { get; private set; }
        internal int SpawnedConsumables { get; private set; }
        internal int MissingDefinitions { get; private set; }
        internal int Unplaced { get; private set; }
        internal int InstallationPlaced { get; private set; }
        internal int InstallationSkippedReserved { get; private set; }

        internal FarmSession(FarmPolicy policy, int regions, int seed, int fixedGenerators = 0,
            bool approvedBasicSupply = false, bool approvedInstallations = false)
        {
            if (!policy.ValidFor(regions)) throw new ArgumentException("Invalid farming policy.", nameof(policy));
            this.policy = policy;
            this.regions = regions;
            this.approvedBasicSupply = approvedBasicSupply;
            this.approvedInstallations = approvedInstallations;
            if (fixedGenerators < 0 || fixedGenerators > policy.generatorLimit)
                throw new ArgumentOutOfRangeException(nameof(fixedGenerators));
            GeneratorCount = fixedGenerators;
            random = new CheckpointRandom(seed);
        }

        internal FarmCheckpoint Capture(CheckpointRandom positions) => new()
        {
            cycles = Cycles, next = next, levelThree = LevelThreeCount, generators = GeneratorCount,
            guaranteed = GuaranteedRolls, spawned = Spawned, consumables = SpawnedConsumables,
            missing = MissingDefinitions, unplaced = Unplaced, basicSupplyVersion = approvedBasicSupply ? 1 : 0,
            installationVersion = approvedInstallations ? 1 : 0, installationPlaced = InstallationPlaced,
            installationSkippedReserved = InstallationSkippedReserved, choice = random.Snapshot, position = positions.Snapshot
        };

        internal FarmSession RestorePreview(FarmCheckpoint saved)
        {
            if (saved?.Valid != true || saved.basicSupplyVersion is < 0 or > 1 ||
                saved.next != (long)saved.cycles * policy.intervalSeconds ||
                saved.guaranteed != (saved.basicSupplyVersion == 1
                    ? (long)saved.cycles * ScheduledLootSession.SlotCount(LootGroup.Basic, 0)
                    : saved.cycles == 0 ? 0 : policy.startingRolls + (long)(saved.cycles - 1) * policy.repeatRolls) ||
                saved.installationVersion is < 0 or > 1 || saved.installationPlaced < 0 || saved.installationSkippedReserved < 0 ||
                (long)saved.installationPlaced + saved.installationSkippedReserved >
                    (saved.installationVersion == 1 ? (long)saved.cycles * ScheduledLootSession.SlotCount(LootGroup.Installation, 0) : 0) ||
                saved.installationPlaced > saved.spawned - saved.consumables ||
                saved.generators > policy.generatorLimit || saved.levelThree > policy.levelThreeLimit) return null;
            var restored = (FarmSession)MemberwiseClone();
            restored.random = CheckpointRandom.FromCheckpoint(saved.choice);
            restored.next = saved.next;
            restored.Cycles = saved.cycles;
            restored.approvedBasicSupply = saved.basicSupplyVersion == 1;
            restored.approvedInstallations = saved.installationVersion == 1;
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

        internal bool Advance(double elapsed, Func<Roll, int, Random, Candidate?> resolve,
            Func<Roll, Candidate, FarmPlacement> place, Func<int, int> placeSupport = null)
        {
            if (elapsed < next) return false;
            do
            {
                int seconds = next;
                int guaranteed = approvedBasicSupply ? ScheduledLootSession.SlotCount(LootGroup.Basic, seconds) :
                    Cycles == 0 ? policy.startingRolls : policy.repeatRolls;
                var supplies = approvedBasicSupply ? FarmPolicy.ApprovedBasicSupplies : policy.consumables;
                Cycles++;
                next += policy.intervalSeconds;
                int level = seconds >= policy.levelThreeAt ? 3 : seconds >= policy.levelTwoAt ? 2 : 1;
                GuaranteedRolls += guaranteed;
                int regional = regions * policy.minimumPerRegion;
                for (int i = 0; i < guaranteed; i++)
                    Generate(new Roll("consumables", Pick(supplies),
                        i < regional ? i / policy.minimumPerRegion : -1, seconds, level), resolve, place);
                foreach (var group in policy.extraGroups)
                {
                    if (approvedInstallations && group.id == "deployables") continue;
                    int chance = level == 3 ? group.lateChance : group.earlyChance;
                    for (int i = 0; i < policy.groupAttempts; i++)
                        if (random.Next(100) < chance)
                            Generate(new Roll(group.id, Pick(group.entries), -1, seconds, level), resolve, place);
                }
                if (approvedInstallations) GenerateInstallations(seconds, level, resolve, place);
                else if (placeSupport != null) Spawned += placeSupport(seconds);
            } while (elapsed >= next);
            return true;
        }

        private void GenerateInstallations(int seconds, int level, Func<Roll, int, Random, Candidate?> resolve,
            Func<Roll, Candidate, FarmPlacement> place)
        {
            var choices = new CheckpointRandom(unchecked((random.Snapshot.seed ^ 0x38a31) + seconds));
            for (int draw = 0; draw < ScheduledLootSession.SlotCount(LootGroup.Installation, seconds); draw++)
            {
                var candidate = PickInstallation(FarmPolicy.ApprovedInstallationLoot, choices.Next(100));
                if (candidate.Id == EquipmentContent.OccupiedStationId)
                {
                    InstallationSkippedReserved++;
                    continue;
                }
                if (candidate.IsGenerator && GeneratorCount >= policy.generatorLimit)
                    candidate = PickInstallation(FarmPolicy.InstallationRerolls, choices.Next(FarmPolicy.InstallationRerollWeight));

                var entry = new FarmPolicy.Entry(candidate.Id, candidate.Weight, candidate.Quantity);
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
                    if (roll.Group == "installation") InstallationPlaced++;
                    if (generator) GeneratorCount += roll.Quantity;
                    if (selected.Level == 3) LevelThreeCount += roll.Quantity;
                    break;
                case FarmPlacement.NoPosition: Unplaced++; break;
                default: MissingDefinitions++; break;
            }
        }
    }
}
