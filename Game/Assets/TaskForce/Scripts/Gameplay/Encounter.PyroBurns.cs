using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    internal sealed class PyroBurnStatusCheckpoint
    {
        public string target, owner;
        public int stacks, perStack;
        public double duration, remaining, nextTick, typedHpBonus, gradeHpBonus;

        internal bool Valid => Guid.TryParseExact(target, "N", out var id) && id != Guid.Empty &&
            !string.IsNullOrEmpty(owner) && stacks > 0 && perStack > 0 &&
            CheckpointNumber.Time(duration) && duration >= 1 &&
            CheckpointNumber.Time(typedHpBonus) && CheckpointNumber.Time(gradeHpBonus) &&
            CheckpointNumber.Time(remaining) && remaining > 0 && remaining <= duration + .000001 &&
            CheckpointNumber.Time(nextTick) && nextTick <= 1.000001;
    }

    internal sealed class PyroBurnStatus
    {
        private readonly Encounter encounter;
        private readonly Combatant target;
        private readonly Guid targetId;
        private readonly string owner;
        private int stacks;
        private readonly int perStack;
        private readonly double typedHpBonus, gradeHpBonus;
        private double duration, expiresAt, nextTick;

        internal PyroBurnStatus(Encounter encounter, Combatant target, PyroBurnStatusCheckpoint saved, double now)
        {
            this.encounter = encounter;
            this.target = target;
            targetId = target.WorldEntityId;
            owner = saved.owner;
            stacks = saved.stacks;
            perStack = saved.perStack;
            typedHpBonus = saved.typedHpBonus;
            gradeHpBonus = saved.gradeHpBonus;
            duration = saved.duration;
            expiresAt = now + saved.remaining;
            nextTick = now + saved.nextTick;
        }

        private bool TargetAlive => target != null && target.Alive && target.WorldEntityId == targetId;
        private double BasePerSecond => (double)stacks * perStack;
        private double PerSecond => Encounter.SkillHealthAmount(BasePerSecond, typedHpBonus, gradeHpBonus);
        internal bool IsActive(double now) => TargetAlive && now < expiresAt;

        // A capped reapplication refreshes the timer without replacing the original stacks or tick cadence.
        internal void Refresh(double seconds, double now, int stacksToAdd)
        {
            stacks = Math.Min(SkillCatalog.PyroBurnMaximumStacks, stacks + stacksToAdd);
            duration = seconds;
            expiresAt = now + seconds;
        }

        internal void Advance(double now)
        {
            double last = Math.Min(expiresAt, now);
            while (TargetAlive && nextTick <= last)
            {
                nextTick++;
                encounter.ApplyCreatureSkillHealthResult(target, owner, ClassSkills.PyroBurnTrainingId,
                    Encounter.PyroFireStatus, BasePerSecond, typedHpBonus, gradeHpBonus, periodic: true);
            }
        }

        internal (int Stacks, double PerSecond, double Remaining) Read(double now) =>
            IsActive(now) ? (stacks, PerSecond, expiresAt - now) : default;

        internal PyroBurnStatusCheckpoint Capture(double now) => new()
        {
            target = targetId.ToString("N"), owner = owner, stacks = stacks, perStack = perStack, duration = duration,
            typedHpBonus = typedHpBonus, gradeHpBonus = gradeHpBonus,
            remaining = CheckpointNumber.Remaining(expiresAt, now), nextTick = CheckpointNumber.Remaining(nextTick, now)
        };
    }

    public sealed partial class Encounter
    {
        internal static readonly GameDamageClassification PyroFireStatus =
            new(GameDamageType.Fire, GameDamageSource.Skill, shape: GameDamageShape.Area);

        private readonly Dictionary<Guid, PyroBurnStatus> pyroBurns = new();
        private readonly List<Guid> expiredPyroBurns = new();

        internal void ApplyPyroBurn(Combatant creature, SquadUnit owner, SkillRankData burn, double typedHpBonus, double now,
            double gradeHpBonus, int? stacksToAdd = null)
        {
            int added = stacksToAdd ?? SkillCatalog.PyroBurnMaximumStacks;
            Guid id = creature.WorldEntityId;
            if (pyroBurns.TryGetValue(id, out var active))
            {
                active.Advance(now);
                if (active.IsActive(now))
                {
                    active.Refresh(burn.Duration, now, added);
                    return;
                }
            }
            if (!creature.Alive) return;
            pyroBurns[id] = new PyroBurnStatus(this, creature, new PyroBurnStatusCheckpoint
            {
                owner = owner.UnitId, stacks = added, perStack = burn.AreaHealthLoss,
                duration = burn.Duration, remaining = burn.Duration, nextTick = 1, typedHpBonus = typedHpBonus, gradeHpBonus = gradeHpBonus
            }, now);
        }

        internal void AdvancePyroBurns(double now)
        {
            expiredPyroBurns.Clear();
            foreach (var pair in pyroBurns)
            {
                pair.Value.Advance(now);
                if (!pair.Value.IsActive(now)) expiredPyroBurns.Add(pair.Key);
            }
            foreach (Guid id in expiredPyroBurns) pyroBurns.Remove(id);
        }

        internal (int Stacks, double PerSecond, double Remaining) ReadPyroBurn(Combatant creature, double now) =>
            pyroBurns.TryGetValue(creature.WorldEntityId, out var state) ? state.Read(now) : default;

        internal string PresentedPyroBurn(Combatant creature, double now)
        {
            if (creature == null || !creature.Enemy || creature.CreatureConcealed || !spottedEnemies.Contains(creature))
                return null;
            var burn = ReadPyroBurn(creature, now);
            return burn.Stacks > 0 ? UiText.Get("DisplayPyroBurn", burn.Stacks, burn.PerSecond, burn.Remaining) : null;
        }

        private PyroBurnStatusCheckpoint[] CapturePyroBurns(double now) => pyroBurns.Count == 0 ? null :
            pyroBurns.Values.Where(status => status.IsActive(now)).Select(status => status.Capture(now)).ToArray();

        private void RestorePyroBurns(PyroBurnStatusCheckpoint[] saved, IReadOnlyDictionary<string, Combatant> monsters,
            double now)
        {
            pyroBurns.Clear();
            if (saved == null) return;
            foreach (var row in saved)
            {
                Guid id = Guid.ParseExact(row.target, "N");
                var target = monsters.TryGetValue(row.target, out var monster) ? monster : fixedTreeActors[id];
                pyroBurns.Add(id, new PyroBurnStatus(this, target, row, now));
            }
        }
    }
}
