using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    public struct TerrainContaminationRules
    {
        [Serializable]
        public struct Tier
        {
            public double minimum, healthLossPerSecond;
            public float movementSlow;

            internal Tier(double minimum, double healthLossPerSecond, float movementSlow)
            {
                this.minimum = minimum;
                this.healthLossPerSecond = healthLossPerSecond;
                this.movementSlow = movementSlow;
            }
        }

        public float cellSize;
        public double maximum, decayInterval, decayAmount;
        public double[] defeatAmounts;
        public Tier[] tiers;

        internal static TerrainContaminationRules Default => new()
        {
            cellSize = 10, maximum = 100, decayInterval = 5, decayAmount = 1,
            defeatAmounts = new[] { .5, 1, 2, 5 },
            tiers = new Tier[] { new(0, 0, 0), new(31, 0, .05f), new(51, 1, .10f), new(61, 2, .15f),
                new(71, 3, .20f), new(81, 4, .25f), new(91, 5, .30f) }
        };

        internal bool Valid =>
            float.IsFinite(cellSize) && cellSize >= 1 &&
            double.IsFinite(maximum) && maximum > 0 &&
            double.IsFinite(decayInterval) && decayInterval >= .01 &&
            double.IsFinite(decayAmount) && decayAmount > 0 && decayAmount <= maximum &&
            ValidDefeatAmounts() && ValidTiers();

        private bool ValidDefeatAmounts()
        {
            if (defeatAmounts is not { Length: 4 }) return false;
            foreach (double amount in defeatAmounts)
                if (!double.IsFinite(amount) || amount < 0 || amount > maximum) return false;
            return true;
        }

        private bool ValidTiers()
        {
            if (tiers is not { Length: 7 } || tiers[0].minimum != 0) return false;
            double previous = -1;
            foreach (var tier in tiers)
            {
                if (!double.IsFinite(tier.minimum) || tier.minimum <= previous || tier.minimum > maximum ||
                    !double.IsFinite(tier.healthLossPerSecond) || tier.healthLossPerSecond < 0 ||
                    !float.IsFinite(tier.movementSlow) || tier.movementSlow < 0 || tier.movementSlow >= 1) return false;
                previous = tier.minimum;
            }
            return true;
        }

        internal TerrainContaminationRules Copy()
        {
            var copy = this;
            copy.defeatAmounts = (double[])defeatAmounts.Clone();
            copy.tiers = (Tier[])tiers.Clone();
            return copy;
        }
    }

    [Serializable]
    internal struct TerrainContaminationCell
    {
        public int x, z, floor;
        public double value;
    }

    [Serializable]
    internal struct TerrainContaminationCheckpoint
    {
        public int version;
        public double decayPhase;
        public TerrainContaminationRules rules;
        public TerrainContaminationCell[] cells;
    }

    internal sealed class TerrainContamination
    {
        private readonly Dictionary<(int X, int Z, int Floor), double> cells = new();
        private readonly List<(Rect Area, int Floor, float Strength, int Tier)> displayCells = new();
        private bool displayCellsDirty = true;
        private readonly TerrainContaminationRules rules;
        private readonly Rect bounds;
        private readonly int maximumFloor;
        private double decayPhase;

        internal TerrainContamination(TerrainContaminationRules rules, Map01Layout map)
        {
            this.rules = (rules.Valid ? rules : TerrainContaminationRules.Default).Copy();
            bounds = map.Bounds;
            maximumFloor = map.regions?.Select(region => region.floors).DefaultIfEmpty(1).Max() ?? 1;
        }

        internal bool HasCells => cells.Count != 0;

        internal void RecordClaimedDefeat(Vector3 position, int floor, int grade)
        {
            if (grade < 1 || grade > rules.defeatAmounts.Length || floor < 1 || floor > maximumFloor ||
                !bounds.Contains(MapRoute.Flat(position))) return;
            double amount = rules.defeatAmounts[grade - 1];
            if (amount <= 0) return;
            var key = Key(position, floor);
            double previous = cells.GetValueOrDefault(key);
            double next = Math.Min(rules.maximum, previous + amount);
            if (next == previous) return;
            cells[key] = next;
            displayCellsDirty = true;
        }

        internal (double Value, int Tier, double HealthLossPerSecond, float MovementSlow) At(Vector3 position, int floor)
        {
            if (!HasCells || !bounds.Contains(MapRoute.Flat(position)) ||
                !cells.TryGetValue(Key(position, floor), out double value)) return default;
            int index = TierAt(value);
            var tier = rules.tiers[index];
            return (value, index, tier.healthLossPerSecond, tier.movementSlow);
        }

        private int TierAt(double value)
        {
            int index = rules.tiers.Length - 1;
            while (value < rules.tiers[index].minimum) index--;
            return index;
        }

        internal bool Advance(double seconds, Action<double> applyExposure)
        {
            if (!double.IsFinite(seconds) || seconds <= 0) return false;
            bool decayed = false;
            while (seconds > 0 && HasCells)
            {
                double untilDecay = rules.decayInterval - decayPhase;
                double segment = Math.Min(seconds, untilDecay);
                applyExposure(segment);
                seconds -= segment;
                decayPhase += segment;
                if (segment < untilDecay && decayPhase < rules.decayInterval) break;

                decayPhase = 0;
                decayed = displayCellsDirty = true;
                // Snapshot the occupied keys because zero-valued cells are removed on this tick.
                foreach (var key in cells.Keys.ToArray())
                {
                    double next = cells[key] - rules.decayAmount;
                    if (next > 0) cells[key] = next;
                    else cells.Remove(key);
                }
            }
            if (!HasCells && seconds > 0) decayPhase = (decayPhase + seconds) % rules.decayInterval;
            return decayed;
        }

        internal IReadOnlyList<(Rect Area, int Floor, float Strength, int Tier)> ReadDisplayCells()
        {
            // These values depend only on the occupied grid and decay, not the current viewpoint.
            if (!displayCellsDirty) return displayCells;
            displayCells.Clear();
            foreach (var pair in cells)
            {
                var area = Rect.MinMaxRect(Mathf.Max(pair.Key.X * rules.cellSize, bounds.xMin),
                    Mathf.Max(pair.Key.Z * rules.cellSize, bounds.yMin),
                    Mathf.Min((pair.Key.X + 1) * rules.cellSize, bounds.xMax),
                    Mathf.Min((pair.Key.Z + 1) * rules.cellSize, bounds.yMax));
                displayCells.Add((area, pair.Key.Floor, (float)(pair.Value / rules.maximum), TierAt(pair.Value)));
            }
            displayCellsDirty = false;
            return displayCells;
        }

        internal TerrainContaminationCheckpoint Capture() => new()
        {
            version = 1, decayPhase = decayPhase, rules = rules.Copy(),
            cells = cells.Count == 0 ? null : cells.Select(pair => new TerrainContaminationCell
            {
                x = pair.Key.X, z = pair.Key.Z, floor = pair.Key.Floor, value = pair.Value
            }).ToArray()
        };

        internal static bool TryRestore(TerrainContaminationCheckpoint saved, Map01Layout map, double elapsed,
            out TerrainContamination restored)
        {
            restored = null;
            if (saved.version == 0)
            {
                if (saved.decayPhase != 0 || saved.cells is { Length: > 0 }) return false;
                restored = new TerrainContamination(map.terrainContamination, map);
                restored.decayPhase = elapsed % restored.rules.decayInterval;
                return true;
            }
            if (saved.version != 1 || !saved.rules.Valid || !double.IsFinite(saved.decayPhase) ||
                saved.decayPhase < 0 || saved.decayPhase >= saved.rules.decayInterval) return false;

            var state = new TerrainContamination(saved.rules, map) { decayPhase = saved.decayPhase };
            foreach (var cell in saved.cells ?? Array.Empty<TerrainContaminationCell>())
            {
                double x = (double)cell.x * saved.rules.cellSize;
                double z = (double)cell.z * saved.rules.cellSize;
                if (cell.floor < 1 || cell.floor > state.maximumFloor ||
                    x >= state.bounds.xMax || x + saved.rules.cellSize <= state.bounds.xMin ||
                    z >= state.bounds.yMax || z + saved.rules.cellSize <= state.bounds.yMin ||
                    !double.IsFinite(cell.value) || cell.value <= 0 || cell.value > saved.rules.maximum ||
                    !state.cells.TryAdd((cell.x, cell.z, cell.floor), cell.value)) return false;
            }
            restored = state;
            return true;
        }

        private (int X, int Z, int Floor) Key(Vector3 position, int floor) =>
            ((int)Math.Floor((double)position.x / rules.cellSize), (int)Math.Floor((double)position.z / rules.cellSize), floor);
    }

    public sealed partial class Encounter
    {
        private TerrainContamination terrainContamination;

        internal void RecordTerrainDefeat(Vector3 position, int grade) =>
            terrainContamination?.RecordClaimedDefeat(position, CheckpointFloor(position), grade);

        internal (double Value, int Tier, double HealthLossPerSecond, float MovementSlow) TerrainContaminationAt(Vector3 position) =>
            terrainContamination?.HasCells == true ? terrainContamination.At(position, CheckpointFloor(position)) : default;

        internal IReadOnlyList<(Rect Area, int Floor, float Strength, int Tier)> ReadTerrainDisplayCells() =>
            terrainContamination?.ReadDisplayCells() ?? Array.Empty<(Rect, int, float, int)>();

        internal bool TryVisibleTerrainSurface(Vector2 position, int floor, out Vector3 surface)
        {
            surface = default;
            return !MatchEnded && squadVision != null && supportFloors != null &&
                supportFloors.TryDisplayedTerrainSurface(position, out surface, out int displayedFloor) &&
                floor == displayedFloor && CanExploreMapPoint(surface);
        }

        internal bool TryReadVisibleTerrainContamination(Vector3 point,
            out (double Value, int Tier, double HealthLossPerSecond, float MovementSlow) sample)
        {
            sample = default;
            if (terrainContamination == null || !TryVisibleTerrainSurface(MapRoute.Flat(point), CheckpointFloor(point),
                out var surface) || Mathf.Abs(surface.y - point.y) > .25f) return false;
            sample = TerrainContaminationAt(surface);
            return true;
        }

        internal void AdvanceTerrainContamination(double seconds)
        {
            if (terrainContamination?.Advance(seconds, ApplyTerrainContamination) == true)
                ApplyTerrainContamination(0);
        }

        private void ApplyTerrainContamination(double seconds)
        {
            foreach (var actor in squadCombatants)
            {
                if (actor == null || !actor.CanReceiveMatchEffects) continue;
                var exposure = TerrainContaminationAt(actor.transform.position);
                actor.ApplyTerrainContamination(exposure.MovementSlow, exposure.HealthLossPerSecond * seconds);
            }
        }
    }

    public sealed partial class Combatant
    {
        private float terrainContaminationSlow;

        internal void ApplyTerrainContamination(float slow, double healthLoss)
        {
            if (terrainContaminationSlow != slow)
            {
                terrainContaminationSlow = slow;
                navigation.SetWalkSpeed(WalkSpeed);
            }
            if (healthLoss > 0)
                ReceiveDirectHealthDamage(healthLoss, classification: new(GameDamageType.Environmental, GameDamageSource.Environment));
        }
    }
}
