using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    public sealed class RoamingSettings
    {
        [Serializable]
        public struct RegionWeight
        {
            public string id;
            public int percent;
        }

        public int initialCount = 300, intervalSeconds = 120, periodicCount = 100, lastAt = 3000;
        public int slotsPerFrame = 8, attemptsPerSlot = 8;
        public float regionWidth = Map01Layout.SectorSize, minimumSquadDistance = 30;
        public int levelTwoUnlockSeconds = 900, levelTwoPercent;
        [Tooltip("Weights choose how many spawn requests go to each region. All regions share each grade's uniform creature pool.")]
        public RegionWeight[] weights = Array.Empty<RegionWeight>();

        internal RoamingSettings Copy()
        {
            var copy = (RoamingSettings)MemberwiseClone();
            copy.weights = (RegionWeight[])weights.Clone();
            return copy;
        }

        internal bool Matches(RoamingSettings other) => other != null && other.weights != null &&
            (initialCount, intervalSeconds, periodicCount, lastAt, slotsPerFrame, attemptsPerSlot, regionWidth,
                minimumSquadDistance, levelTwoUnlockSeconds, levelTwoPercent) ==
            (other.initialCount, other.intervalSeconds, other.periodicCount, other.lastAt, other.slotsPerFrame,
                other.attemptsPerSlot, other.regionWidth, other.minimumSquadDistance,
                other.levelTwoUnlockSeconds, other.levelTwoPercent) &&
            weights.SequenceEqual(other.weights);
    }

    internal enum RoamingBlock { None, Terrain, Collision, Unreachable, NearSquad, Visible, OutsideRegion }

    [Serializable]
    internal struct RoamingState
    {
        internal const int CurrentVersion = 1;
        public int version, seed, processed, spawned, defeated;
        public double elapsed;
        public bool stopped, mixedGroundPool;
        public int[] blocked;
        public bool hasSettings;
        public RoamingSettings settings;
    }

    internal sealed class RoamingRun
    {
        internal readonly struct Request
        {
            internal readonly string Region;
            internal readonly int SiteSeed;
            internal readonly MonsterDefinition Monster;
            internal Request(string region, int siteSeed, MonsterDefinition monster)
            {
                Region = region;
                SiteSeed = siteSeed;
                Monster = monster;
            }
        }

        private readonly int initial, interval, increase, lastAt, budget, levelTwoUnlockSeconds;
        private readonly bool mixedGroundEnabled;
        private readonly RoamingSettings.RegionWeight[] regionSpawnWeights;
        private readonly RoamingSettings matchSettings;
        private readonly MonsterDefinition[] levelOneGround, levelTwoGround, legacyLevelOneGround;
        private RoamingState state;

        internal RoamingRun(RoamingSettings settings, int seed, MonsterCatalog catalog)
        {
            if (settings == null || settings.initialCount <= 0 || settings.intervalSeconds <= 0 ||
                settings.periodicCount <= 0 || settings.lastAt < settings.intervalSeconds ||
                settings.slotsPerFrame <= 0 || settings.attemptsPerSlot <= 0 ||
                settings.levelTwoUnlockSeconds < 0 || settings.levelTwoPercent is not (0 or 50) ||
                (settings.levelTwoPercent == 50 && settings.periodicCount % 2 != 0) ||
                !float.IsFinite(settings.regionWidth) || settings.regionWidth <= 0 ||
                !float.IsFinite(settings.minimumSquadDistance) || settings.minimumSquadDistance < 0 ||
                (long)(settings.lastAt / settings.intervalSeconds) * settings.periodicCount + settings.initialCount > int.MaxValue)
                throw new ArgumentException("Invalid roaming schedule or grade split.");
            if (settings.weights == null || settings.weights.Length == 0 ||
                settings.weights.Any(row => string.IsNullOrWhiteSpace(row.id) || row.percent is < 0 or > 100 ||
                    (row.id == "forward-base" && row.percent != 0)) ||
                settings.weights.Select(row => row.id).Distinct(StringComparer.Ordinal).Count() != settings.weights.Length ||
                settings.weights.Sum(row => row.percent) != 100)
                throw new ArgumentException("Roaming region weights must be unique and total 100.");

            initial = settings.initialCount;
            interval = settings.intervalSeconds;
            increase = settings.periodicCount;
            lastAt = settings.lastAt;
            budget = settings.slotsPerFrame;
            matchSettings = settings.Copy();
            regionSpawnWeights = matchSettings.weights;
            levelTwoUnlockSeconds = settings.levelTwoUnlockSeconds;
            mixedGroundEnabled = settings.levelTwoPercent == 50;
            var ground = catalog.Definitions.Where(monster => monster.CanSpawn && monster.Habitat == MonsterHabitat.Ground)
                .OrderBy(monster => monster.Id, StringComparer.Ordinal).ToArray();
            levelOneGround = ground.Where(monster => monster.Grade == 1).ToArray();
            levelTwoGround = ground.Where(monster => monster.Grade == 2).ToArray();
            legacyLevelOneGround = levelOneGround.Where(monster => !monster.ExcludedFromLegacyPools).ToArray();
            if (legacyLevelOneGround.Length == 0 || (mixedGroundEnabled && levelTwoGround.Length == 0))
                throw new ArgumentException("Roaming requires eligible ground definitions.");

            state = new RoamingState
            {
                version = RoamingState.CurrentVersion, seed = seed, mixedGroundPool = mixedGroundEnabled,
                blocked = new int[(int)RoamingBlock.OutsideRegion + 1]
            };
        }

        private int DueAt(double time) => initial + (int)(time / interval) * increase;
        internal int Planned => DueAt(state.elapsed);
        internal int Created => state.spawned;
        internal int Defeated => state.defeated;
        internal int Active => Created - Defeated;
        internal int Skipped => state.processed - Created;
        internal bool Stopped => state.stopped;
        internal double Elapsed => state.elapsed;
        internal int Blocked(RoamingBlock reason) => state.blocked[(int)reason];

        internal RoamingRun PreviewCopy()
        {
            var copy = (RoamingRun)MemberwiseClone();
            copy.state = Snapshot;
            return copy;
        }

        internal RoamingState Snapshot
        {
            get
            {
                var copy = state;
                copy.blocked = (int[])state.blocked.Clone();
                copy.hasSettings = true;
                copy.settings = SettingsSnapshot();
                return copy;
            }
        }

        internal RoamingSettings SettingsSnapshot() => matchSettings.Copy();

        internal bool TryRestore(RoamingState saved)
        {
            if (saved.version != RoamingState.CurrentVersion || (saved.hasSettings && !matchSettings.Matches(saved.settings)) ||
                (saved.mixedGroundPool && !mixedGroundEnabled) ||
                !double.IsFinite(saved.elapsed) ||
                saved.elapsed < 0 || saved.elapsed > lastAt || saved.processed < 0 ||
                saved.processed > DueAt(saved.elapsed) || saved.spawned < 0 || saved.spawned > saved.processed ||
                saved.defeated < 0 || saved.defeated > saved.spawned ||
                saved.blocked == null || saved.blocked.Length != state.blocked.Length ||
                saved.blocked[0] != 0 || saved.blocked.Any(count => count < 0) ||
                saved.blocked.Sum(count => (long)count) != saved.processed - saved.spawned) return false;
            state = saved;
            state.settings = null;
            state.blocked = (int[])saved.blocked.Clone();
            return true;
        }

        internal void Advance(double delta, Func<Request, RoamingBlock> spawn)
        {
            if (Stopped || !double.IsFinite(delta) || delta <= 0) return;
            state.elapsed = Math.Min(lastAt, state.elapsed + delta);
            int due = Planned;
            for (int step = 0; step < budget && state.processed < due; step++, state.processed++)
            {
                var rng = new System.Random(unchecked(state.seed ^ (state.processed * 0x2ad68a9)));
                string region = RegionForRoll(rng.Next(100));
                // The selected region does not filter or reweight the same-grade creature pool.
                var pool = PoolForSlot(state.processed);
                var monster = pool[rng.Next(pool.Length)];
                var outcome = spawn(new Request(region, rng.Next(), monster));
                if (outcome == RoamingBlock.None) state.spawned++;
                else state.blocked[(int)outcome]++;
            }
        }

        private MonsterDefinition[] PoolForSlot(int slot)
        {
            if (!state.mixedGroundPool) return legacyLevelOneGround;
            int periodicSlot = slot - initial;
            if (periodicSlot < 0) return levelOneGround;
            // Use the slot's scheduled batch, even when frame limits delay its placement.
            long batchAt = (periodicSlot / increase + 1L) * interval;
            return batchAt >= levelTwoUnlockSeconds && periodicSlot % 2 == 1 ? levelTwoGround : levelOneGround;
        }

        internal string RegionForRoll(int roll)
        {
            foreach (var entry in regionSpawnWeights)
            {
                if (roll >= 0 && roll < entry.percent) return entry.id;
                roll -= entry.percent;
            }
            throw new ArgumentOutOfRangeException(nameof(roll));
        }

        internal void RecordDefeat()
        {
            if (Active > 0) state.defeated++;
        }

        internal void Stop() => state.stopped = true;
    }
}
