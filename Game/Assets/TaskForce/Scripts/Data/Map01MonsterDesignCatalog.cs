using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using static TaskForce.Rts.CombatTypeId;
using static TaskForce.Rts.MonsterHabitat;

namespace TaskForce.Rts
{
    internal readonly struct MonsterManaProfile
    {
        internal readonly int Maximum, Cost, Cooldown;
        internal int Initial => Math.Min(50, Maximum);
        internal readonly int RecoveryPerSecond;

        private MonsterManaProfile(int maximum, int cost, int cooldown, int recoveryPerSecond = 1)
        {
            Maximum = maximum;
            Cost = cost;
            Cooldown = cooldown;
            RecoveryPerSecond = maximum > 0 ? recoveryPerSecond : 0;
        }

        internal MonsterManaProfile WithResources(int maximum, int recoveryPerSecond) =>
            new(maximum, Cost, Cooldown, recoveryPerSecond);

        internal MonsterManaProfile WithAbility(int cost, int cooldown) =>
            new(Maximum, cost, cooldown, RecoveryPerSecond);

        internal static bool IsPracticeProfile(string id) => id is
            Map01MonsterDesignCatalog.HunterId or Map01MonsterDesignCatalog.TitanId or Map01MonsterDesignCatalog.CreeperId;

        internal static MonsterManaProfile For(string id) => id switch
        {
            Map01MonsterDesignCatalog.HunterId => new(150, 60, Map01MonsterDesignCatalog.HunterMobilityCooldown),
            Map01MonsterDesignCatalog.ReaperId => new(150, 60, 60),
            Map01MonsterDesignCatalog.TitanId => new(250, 80, Map01MonsterDesignCatalog.TitanSlowCooldown),
            "hive-mother" or Map01MonsterDesignCatalog.ColossusId or Map01MonsterDesignCatalog.AlphaPredatorId => new(250, 60, 60),
            "leviathan" or "mentalis" => new(250, 90, 90),
            _ => default
        };
    }

    internal struct MonsterMana
    {
        internal readonly MonsterManaProfile Profile;
        internal double Current { get; private set; }
        internal bool CanSpend => Profile.Cost > 0 && Current >= Profile.Cost;

        internal MonsterMana(MonsterManaProfile profile)
        {
            Profile = profile;
            Current = profile.Initial;
        }

        internal void Recover(double gameSeconds)
        {
            if (double.IsFinite(gameSeconds) && gameSeconds > 0 && Profile.Maximum > 0)
                Current = Math.Min(Profile.Maximum, Current + gameSeconds * Profile.RecoveryPerSecond);
        }

        internal bool TryReduce(double amount)
        {
            if (Current <= 0 || amount <= 0 || !double.IsFinite(amount)) return false;
            Current = Math.Max(0, Current - amount);
            return true;
        }

        internal bool TrySpend()
        {
            if (!CanSpend) return false;
            Current -= Profile.Cost;
            return true;
        }

        internal static bool ValidSnapshot(MonsterManaProfile profile, bool recorded, double current) =>
            recorded ? profile.Maximum > 0 && double.IsFinite(current) && current >= 0 &&
                current <= profile.Maximum : current == 0;

        internal bool Restore(bool recorded, double current)
        {
            if (!ValidSnapshot(Profile, recorded, current)) return false;
            Current = recorded ? current : Profile.Initial;
            return true;
        }
    }

    // Approved design data. The live catalog selects which existing definitions to use.
    internal static class Map01MonsterDesignCatalog
    {
        internal const string ReaperId = "reaper", ColossusId = "colossus", HunterId = "hunter";
        internal const string TitanId = "titan", CreeperId = "creeper", AlphaPredatorId = "alpha-predator";
        internal const string StormWyvernId = "storm-wyvern", AbyssWormId = "abyss-worm";
        internal const float AbyssWormEffectRadius = 5;
        internal const double AbyssWormUndergroundExplosiveFactor = .5;
        internal const float StormWyvernAuraRadius = 100;
        internal const int StormWyvernHealthPerSecond = 30;
        internal const float TitanSlowRadius = 100, TitanSlowPenalty = .3f;
        internal const double TitanSlowDuration = 10;
        internal const int TitanSlowCooldown = 80;
        internal const float HunterMobilityBonus = .2f;
        internal const double HunterMobilityDuration = 10;
        internal const int HunterMobilityCooldown = 60;

        internal static (float Range, double Cooldown)? LeapMovement(string id) => id switch
        {
            ReaperId or ColossusId => (15, MonsterManaProfile.For(id).Cooldown),
            _ => null
        };

        private static readonly float[] GradeIntervals = { 1.2f, 1.3f, 1.5f, 2f };
        private static readonly ReadOnlyDictionary<string, Map01MonsterDesign> ById = Index(new Map01MonsterDesign[]
        {
            new("infected-sprinter", 1, 300, 30, 40, 3.1f, 5, 0, 1f, size: Small),
            new("infected-standard", 1, 400, 50, 60, 2.8f, 5, 0, 1f, size: Small, armor: Standard),
            new("infected-hulking", 1, 550, 70, 80, 2.8f, 10, 0, 1.3f, size: Medium),
            new("infected-dog", 1, 250, 40, 50, 3.2f, 0, 0, 0.8f, size: Small, armor: Standard),
            new("infected-boar", 1, 350, 60, 70, 3f, 10, 0, 0.8f, size: Medium),
            new("infected-crow", 1, 200, 30, 40, 4f, 0, null, 0.6f, Air, Small),
            new("infected-water-deer", 1, 280, 40, 50, 3.2f, 0, 0, 0.9f, size: Small),
            new("infected-rat-cluster", 1, 150, 20, 30, 3.2f, 0, 0, 0.7f, size: Small),
            new(InfectedTreeId, 1, 600, 100, 120, 0f, 10, 0, 2f, size: Medium, stationary: true),

            new("infected-enhanced", 2, 500, 70, 90, 2.9f, 15, 10, healthLossMoveBonus: .3f, healthLossMoveDuration: 10),
            new("mutant-hound", 2, 350, 45, 65, 3.3f, 5, 5, concealmentRevealRadius: 50),
            new("infected-armored", 2, 1200, 60, 80, 2.9f, 30, 15, size: Medium, armor: HeavyArmor, healthLossReduction: .20),
            new("infected-toxic", 2, 400, 55, 75, 2.9f, 10, 10),
            new("mutant-bat", 2, 400, 50, 60, 3f, 5, 0, habitat: Air, size: Medium, concealmentRevealRadius: 50),
            new("infected-soldier-burst", 2, 500, 55, 70, 2.9f, 10, 10, size: Small, defeatEffect: new(5, 200)),
            new("contaminated-mutant", 2, 550, 45, 60, 2.9f, 10, 10, size: Medium, defeatEffect: new(20, 20, 60)),
            new("infected-soldier-ranged", 2, 500, 20, 30, 2.9f, 10, 10, 0.8f, size: Small),

            new("experiment-giant", 3, 5500, 110, 140, 2.8f, 35, 20, 1.5f, size: Large, armor: ThickHide),
            new(HunterId, 3, 3500, 80, 110, 3f, 20, 15, 1f),
            new("carrier", 3, 4500, 90, 120, 2.5f, 25, 20, 1.5f, nearbyAura: new(50, .1f, .20f)),
            new("flying-experiment", 3, 3500, 90, 120, 3.2f, 15, 15, 1.2f, Air, Large, illuminationSuppressionRadius: 100),
            new("brute", 3, 6000, 120, 150, 2f, 45, 20, 1.8f, size: Large, armor: HardenedHide,
                healthLossReduction: .30, healthLossReductionThreshold: .50),
            new(ReaperId, 3, 3500, 100, 130, 3.8f, 20, 15, 1.2f),
            new(CreeperId, 3, 3000, 90, 120, 2.7f, 20, 15, 1.3f, idleConcealmentDelay: 3),

            new(TitanId, 4, 30000, 200, 250, 3f, 70, 35, size: Colossal, armor: HeavyArmor),
            new(AlphaPredatorId, 4, 18000, 220, 260, 3f, 40, 25),
            new("hive-mother", 4, 35000, 200, 230, 3.1f, 50, 30, summonCount: 100, summonInterval: 60),
            new(StormWyvernId, 4, 20000, 220, 260, 3.1f, 35, 25, habitat: Air),
            new(ColossusId, 4, 60000, 250, 300, 3f, 80, 30, size: Colossal),
            new("leviathan", 4, 45000, 230, 280, 3f, 45, 25),
            new("mentalis", 4, 15000, 200, 240, 3f, 35, 20),
            new(AbyssWormId, 4, 30000, 200, 250, 3.2f, 50, 30, 3f, Underground, Colossal, bodyLengthMeters: 25f)
        });

        internal const string SilenceId = "silence", InfectedTreeId = "infected-tree";
        // Special event metadata is deliberately absent from the regular design lookup and spawn pools.
        internal static readonly Map01MonsterDesign Silence = new(SilenceId, 4, 20000, 200, 250, 3.1f, 50, 0,
            interval: 1.5f, size: Colossal, displayName: "Silence");

        internal static IEnumerable<Map01MonsterDesign> Definitions =>
            ById.Values;

        internal static Map01MonsterDesign Find(string id) =>
            id != null && ById.TryGetValue(id, out var entry) ? entry : null;

        internal static float? ResolveInterval(Map01MonsterDesign entry)
        {
            if (entry.AttackIntervalOverride.HasValue) return entry.AttackIntervalOverride;
            if (!entry.AttackMin.HasValue || entry.Grade < 1 || entry.Grade > GradeIntervals.Length) return null;
            return GradeIntervals[entry.Grade - 1];
        }

        internal static ReadOnlyDictionary<string, Map01MonsterDesign> Index(
            IEnumerable<Map01MonsterDesign> entries)
        {
            var entriesById = new Dictionary<string, Map01MonsterDesign>(StringComparer.Ordinal);
            foreach (var entry in entries)
            {
                if (!MonsterCatalog.ValidId(entry.Id) || entry.Grade < 1 || entry.Health <= 0 ||
                    entry.Habitat is not (Ground or Air or Underground) ||
                    (entry.MovementStat is float speed && (!float.IsFinite(speed) || speed < 0)) ||
                    (entry.Stationary ? entry.MovementStat != 0f || entry.Habitat != Ground : entry.MovementStat == 0f) ||
                    entry.AttackMin.HasValue != entry.AttackMax.HasValue ||
                    entry.AttackMin is <= 0 || entry.AttackMax < entry.AttackMin ||
                    (entry.BodyLengthMeters is float length && (!float.IsFinite(length) || length <= 0f)) ||
                    entry.Defense is < 0 || entry.CriticalDefensePercent is < 0 or > 100 ||
                    (entry.AttackIntervalOverride is float interval && (!float.IsFinite(interval) || interval <= 0)) ||
                    !entriesById.TryAdd(entry.Id, entry))
                    throw new InvalidOperationException($"Invalid or duplicate Map01 monster design '{entry.Id}'.");
            }

            return new(entriesById);
        }
    }

    internal readonly struct MonsterAura
    {
        internal readonly float Radius, MovementBonus, EffectStrengthBonus;

        internal MonsterAura(float radius, float movementBonus, float effectStrengthBonus)
        {
            Radius = radius;
            MovementBonus = movementBonus;
            EffectStrengthBonus = effectStrengthBonus;
        }
    }

    internal readonly struct MonsterDefeatEffect
    {
        internal readonly float Radius;
        internal readonly int HealthLoss;
        internal readonly double Duration;

        internal MonsterDefeatEffect(float radius, int healthLoss, double duration = 0)
        {
            Radius = radius;
            HealthLoss = healthLoss;
            Duration = duration;
        }
    }

    internal sealed class Map01MonsterDesign
    {
        internal string Id { get; }
        internal string DisplayName { get; }
        internal int? Experience { get; }
        internal int Grade { get; }
        internal int Health { get; }
        internal bool ProvisionalHealth { get; }
        internal int? AttackMin { get; }
        internal int? AttackMax { get; }
        internal float? MovementStat { get; }
        internal int? Defense { get; }
        internal int? CriticalDefensePercent { get; }
        internal float? AttackIntervalOverride { get; }
        internal float? AttackInterval => Map01MonsterDesignCatalog.ResolveInterval(this);
        internal MonsterHabitat Habitat { get; }
        internal string SizeTypeId { get; }
        internal string DefenseTypeId { get; }
        internal bool Stationary { get; }
        internal float? BodyLengthMeters { get; }
        internal float HealthLossMoveBonus { get; }
        internal double HealthLossMoveDuration { get; }
        internal double HealthLossReduction { get; }
        internal double HealthLossReductionThreshold { get; }
        internal MonsterAura NearbyAura { get; }
        internal MonsterDefeatEffect DefeatEffect { get; }
        internal double IdleConcealmentDelay { get; }
        internal float IlluminationSuppressionRadius { get; }
        internal float ConcealmentRevealRadius { get; }
        internal int SummonCount { get; }
        internal double SummonInterval { get; }
        // Concept key only. It does not resolve or load a Unity art asset.
        internal string VisualConceptId => "cosmic-horror/" + Id;

        internal Map01MonsterDesign(string id, int grade, int health, int? attackMin, int? attackMax,
            float? movementStat, int? defense, int? criticalDefensePercent, float? interval = null,
            MonsterHabitat habitat = Ground, string size = null, string armor = null, bool stationary = false,
            bool provisionalHealth = false, float? bodyLengthMeters = null, string displayName = null, int? experience = null,
            float healthLossMoveBonus = 0, double healthLossMoveDuration = 0, double healthLossReduction = 0,
            double healthLossReductionThreshold = 1, MonsterAura nearbyAura = default, MonsterDefeatEffect defeatEffect = default,
            double idleConcealmentDelay = 0, float illuminationSuppressionRadius = 0,
            int summonCount = 0, double summonInterval = 0, float concealmentRevealRadius = 0)
        {
            Id = id;
            DisplayName = displayName;
            Experience = experience;
            BodyLengthMeters = bodyLengthMeters;
            HealthLossMoveBonus = healthLossMoveBonus;
            HealthLossMoveDuration = healthLossMoveDuration;
            HealthLossReduction = healthLossReduction;
            HealthLossReductionThreshold = healthLossReductionThreshold;
            NearbyAura = nearbyAura;
            DefeatEffect = defeatEffect;
            IdleConcealmentDelay = idleConcealmentDelay;
            IlluminationSuppressionRadius = illuminationSuppressionRadius;
            ConcealmentRevealRadius = concealmentRevealRadius;
            SummonCount = summonCount;
            SummonInterval = summonInterval;
            Grade = grade;
            Health = health;
            AttackMin = attackMin;
            AttackMax = attackMax;
            MovementStat = movementStat;
            Defense = defense;
            CriticalDefensePercent = criticalDefensePercent;
            AttackIntervalOverride = interval;
            Habitat = habitat;
            SizeTypeId = size;
            DefenseTypeId = armor;
            Stationary = stationary;
            ProvisionalHealth = provisionalHealth;
        }
    }
}
