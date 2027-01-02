using System;
using UnityEngine;

namespace TaskForce.Rts
{
    internal static class CombatTypeId
    {
        internal const string Small = "small", Medium = "medium", Large = "large", Colossal = "colossal";
        internal const string Standard = "standard", LightArmor = "light-armor", HeavyArmor = "heavy-armor",
            ThickHide = "thick-hide", HardenedHide = "hardened-hide", Shielded = "shielded";
    }

    [Serializable]
    public sealed class DamageAffinity
    {
        public string typeId;
        [Min(0)] public float multiplier = 1;

        internal static void Validate(DamageAffinity[] entries)
        {
            if (entries == null) return;
            var ids = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in entries)
                if (entry == null || string.IsNullOrWhiteSpace(entry.typeId) || !ids.Add(entry.typeId) ||
                    !float.IsFinite(entry.multiplier) || entry.multiplier < 0)
                    throw new InvalidOperationException("Invalid or duplicate damage affinity.");
        }

        internal static double Lookup(DamageAffinity[] entries, string typeId)
        {
            if (entries != null && !string.IsNullOrEmpty(typeId))
                foreach (var entry in entries)
                    if (entry.typeId == typeId) return entry.multiplier;
            return 1;
        }
    }

    [Serializable]
    public sealed class CombatArmor
    {
        [Min(0)] public int defense;
        [Range(0, 1)] public float criticalDefense;
        [Min(0)] public float shield;
        [Range(0, 1)] public float fixedAreaReduction;

        internal void Validate()
        {
            if (defense < 0 || !float.IsFinite(shield) || shield < 0 ||
                !(criticalDefense >= 0 && criticalDefense <= 1) ||
                !(fixedAreaReduction >= 0 && fixedAreaReduction <= 1))
                throw new InvalidOperationException("Invalid combat armor.");
        }
    }

    internal readonly struct AttackProfile
    {
        internal readonly double Minimum, Maximum, Accuracy, CriticalChance, CriticalMultiplier;

        internal AttackProfile(double minimum, double maximum, double accuracy = 1,
            double criticalChance = 0, double criticalMultiplier = 2)
        {
            Minimum = minimum;
            Maximum = maximum;
            Accuracy = accuracy;
            CriticalChance = criticalChance;
            CriticalMultiplier = criticalMultiplier;
        }
    }

    internal enum DamageKind { Attack, FixedArea, DirectHealth }

    internal readonly struct DamageResult
    {
        internal readonly bool Hit, Critical;
        internal readonly double Amount, ShieldLoss, HealthLoss;
        internal readonly DamageKind Kind;

        internal DamageResult(bool hit, bool critical, double amount, double shieldLoss, double healthLoss,
            DamageKind kind = DamageKind.Attack)
        {
            Hit = hit;
            Critical = critical;
            Amount = amount;
            ShieldLoss = shieldLoss;
            HealthLoss = healthLoss;
            Kind = kind;
        }
    }

    internal static class CombatDamage
    {
        internal static DamageResult Attack(AttackProfile attack, double hitRoll, double damageRoll, double criticalRoll,
            double affinity, double defense, double criticalDefense, double shield, double health)
        {
            if (!Succeeds(hitRoll, attack.Accuracy)) return default;
            double amount = attack.Minimum + (attack.Maximum - attack.Minimum) * Math.Clamp(damageRoll, 0, 1);
            amount *= affinity;
            bool critical = Succeeds(criticalRoll, attack.CriticalChance);
            amount = critical ? amount * attack.CriticalMultiplier * (1 - Math.Clamp(criticalDefense, 0, 1))
                : amount - defense;
            return Route(DamageKind.Attack, Math.Max(1, amount), shield, health, critical);
        }

        internal static DamageResult Route(DamageKind kind, double amount, double shield, double health,
            bool critical = false, double fixedAreaReduction = 0)
        {
            if (!(amount > 0) || !double.IsFinite(amount)) return default;
            if (kind == DamageKind.FixedArea) amount *= 1 - Math.Clamp(fixedAreaReduction, 0, 1);
            double absorbed = kind == DamageKind.DirectHealth ? 0 : Math.Min(amount, shield);
            double overflow = kind == DamageKind.Attack && shield > 0 ? 0 : amount - absorbed;
            return new DamageResult(true, critical, amount, absorbed, Math.Min(health, overflow), kind);
        }

        private static bool Succeeds(double roll, double chance) => chance >= 1 || chance > 0 && roll < chance;
    }

    internal struct CombatShield
    {
        internal const double Delay = 2;
        private const double Rate = 1;
        private double resumeAt;
        internal double Current { get; private set; }
        internal double Maximum { get; private set; }

        internal double CaptureDelay(double now) => CheckpointNumber.Remaining(resumeAt, now);
        internal static CombatShield FromCheckpoint(SquadMemberCheckpoint saved, double now) =>
            FromCheckpoint(saved.maximumShield, saved.shield, saved.shieldDelay, now);
        internal static CombatShield FromCheckpoint(double maximum, double current, double delay, double now) => new()
        {
            Maximum = maximum, Current = current, resumeAt = delay > 0 ? now + delay : double.NegativeInfinity
        };

        internal void Reset(double maximum)
        {
            Maximum = Current = maximum;
            resumeAt = double.NegativeInfinity;
        }

        internal void SetMaximum(double maximum, double now)
        {
            bool wasEquipped = Maximum > 0;
            Maximum = maximum;
            Current = Math.Min(Current, maximum);
            if (!wasEquipped && maximum > 0) resumeAt = now + Delay;
        }

        internal void Reduce(double amount, double now)
        {
            if (amount <= 0) return;
            Current = Math.Max(0, Current - amount);
            if (Current == 0) resumeAt = now + Delay;
        }

        internal void Recover(double now, double elapsed)
        {
            double seconds = Math.Max(0, now - Math.Max(now - elapsed, resumeAt));
            Current = Math.Min(Maximum, Current + seconds * Rate);
        }
    }
}
