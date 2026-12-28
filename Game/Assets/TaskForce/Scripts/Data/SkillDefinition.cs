using System;
using UnityEngine;

namespace TaskForce.Rts
{
    internal enum SkillDelivery { Instant, VisualTravel, Delayed, Sustained }
    internal enum SkillTargetKind { Self, Point, Ally }
    internal enum SkillResult { None, Queued, Moving, Preparing, Active, Applied, Cancelled, Unsupported, Locked, Blocked, Energy, Cooldown, InvalidTarget, NoPath, NoBenefit }

    internal readonly struct SkillRankData
    {
        internal readonly int Energy, Charges, Healing;
        internal readonly double Cooldown, Preparation, Delay, Duration, Tick;
        internal readonly float Range, VisualSpeed, MovementBonus, IntervalReduction;

        internal SkillRankData(int energy, double cooldown, int charges = 1, float range = 0, double preparation = 0,
            double delay = 0, double duration = 0, double tick = 0, float visualSpeed = 0,
            int healing = 0, float movementBonus = 0, float intervalReduction = 0)
        {
            Energy = energy;
            Cooldown = cooldown;
            Charges = charges;
            Range = range;
            Preparation = preparation;
            Delay = delay;
            Duration = duration;
            Tick = tick;
            VisualSpeed = visualSpeed;
            Healing = healing;
            MovementBonus = movementBonus;
            IntervalReduction = intervalReduction;
        }
    }

    internal readonly struct SkillTarget
    {
        internal readonly Vector3 Point;
        internal readonly Combatant Ally;
        internal SkillTarget(Vector3 point, Combatant ally = null) { Point = point; Ally = ally; }

        internal bool Resolve(SkillTargetKind kind, Combatant caster, out Vector3 point)
        {
            point = kind == SkillTargetKind.Self ? caster.transform.position : Point;
            if (kind == SkillTargetKind.Self && !ReferenceEquals(Ally, null) && Ally != caster) return false;
            if (kind == SkillTargetKind.Ally)
            {
                if (Ally == null || !Ally.Alive || Ally.Enemy || Ally.GetComponent<SquadUnit>().HasExtracted) return false;
                point = Ally.transform.position;
            }
            return float.IsFinite(point.x) && float.IsFinite(point.y) && float.IsFinite(point.z);
        }
    }

    internal sealed class SkillDefinition
    {
        internal readonly string Id, LabelKey;
        internal readonly GrowthSkill Investment;
        internal readonly int RequiredRank;
        internal readonly SkillDelivery Delivery;
        internal readonly SkillTargetKind Target;
        internal readonly Func<Combatant, SkillTarget, SkillRankData, bool> HasBenefit;
        internal readonly Action<Combatant, SkillTarget, SkillRankData> Apply;
        internal readonly bool Passive;
        private readonly SkillRankData[] ranks;

        internal SkillDefinition(string id, GrowthSkill investment, int requiredRank, SkillDelivery delivery,
            SkillTargetKind target, SkillRankData[] ranks, Action<Combatant, SkillTarget, SkillRankData> apply,
            Func<Combatant, SkillTarget, SkillRankData, bool> hasBenefit = null, bool passive = false, string labelKey = null)
        {
            if (string.IsNullOrEmpty(id) || requiredRank is < 1 or > 4 || ranks.Length is < 1 or > 4)
                throw new ArgumentException("Invalid skill definition.");
            foreach (var rank in ranks)
            {
                if (rank.Energy < 0 || rank.Charges < 1 || !Valid(rank.Cooldown) || !Valid(rank.Preparation) ||
                    !Valid(rank.Range) || !Valid(rank.Delay) || !Valid(rank.Duration) || !Valid(rank.Tick) ||
                    !Valid(rank.VisualSpeed) || rank.Healing < 0 || !Valid(rank.MovementBonus) ||
                    !Valid(rank.IntervalReduction) || (rank.Charges > 1 && rank.Cooldown == 0) ||
                    (delivery == SkillDelivery.VisualTravel && rank.VisualSpeed == 0) ||
                    (delivery == SkillDelivery.Sustained && (rank.Tick <= 0 || rank.Duration < rank.Tick)))
                    throw new ArgumentException("Invalid skill rank timing or cost.");
            }
            Id = id;
            LabelKey = labelKey;
            Investment = investment;
            RequiredRank = requiredRank;
            Delivery = delivery;
            Target = target;
            this.ranks = (SkillRankData[])ranks.Clone();
            Apply = passive ? null : apply ?? throw new ArgumentNullException(nameof(apply));
            HasBenefit = hasBenefit;
            Passive = passive;
        }

        internal bool TryRank(UnitProgression progress, out SkillRankData data)
        {
            data = default;
            int rank = progress?.SkillRank(Investment) ?? 0;
            if (rank < RequiredRank || (Investment == GrowthSkill.R && progress.Level < GrowthInvestment.RequiredLevel(GrowthSkill.R, rank - 1))) return false;
            data = ranks[Math.Min(rank - 1, ranks.Length - 1)];
            return true;
        }

        private static bool Valid(double number) => double.IsFinite(number) && number >= 0;
    }

    internal static class SkillCatalog
    {
        internal static readonly SkillDefinition SelfAid = new("self-aid", GrowthSkill.Training, 1,
            SkillDelivery.Instant, SkillTargetKind.Self, new[] { new SkillRankData(20, 30, healing: 25) },
            (actor, _, rank) => actor.ApplySkillTreatment(actor, InjuryTreatment.SelfAid, rank.Healing),
            (actor, _, _) => actor.NeedsSkillTreatment(InjuryTreatment.SelfAid), labelKey: "SkillSelfAid");

        internal static SkillDefinition Resolve(string role, GrowthSkill slot, bool auxiliary)
        {
            role ??= MatchCoreRules.DefaultRoleId;
            if (!auxiliary) return ClassSkills.Resolve(role, slot);
            if (slot != GrowthSkill.Q) return null;
            return (role ?? MatchCoreRules.DefaultRoleId) switch
            {
                "rifleman" or "medic" or "scout" or "sniper" or "engineer" or "radio-operator" or
                "machine-gunner" or "javelin" or "riot-control" => SelfAid,
                _ => null
            };
        }
    }
}
