using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    public struct MatchAttributeGrowth
    {
        private const int Version = 1;
        private const int MaximumCapacityPerRank = int.MaxValue / (2 * GrowthInvestment.Limit);

        [SerializeField, HideInInspector] private int version;
        [Min(0)] public int healthCapacityPerRank, energyCapacityPerRank;
        [Min(0)] public float healthRecoveryPerRank, energyRecoveryPerRank, movementStatPerRank;

        internal const int DefaultCapacityPerRank = 25;
        internal static MatchAttributeGrowth Default => new()
        {
            version = Version,
            healthCapacityPerRank = DefaultCapacityPerRank, energyCapacityPerRank = DefaultCapacityPerRank,
            healthRecoveryPerRank = .25f, energyRecoveryPerRank = .25f, movementStatPerRank = .05f
        };

        internal bool CanRestore => Valid || (version == 0 && healthCapacityPerRank == 0 && energyCapacityPerRank == 0 &&
            healthRecoveryPerRank == 0 && energyRecoveryPerRank == 0 && movementStatPerRank == 0);

        internal bool Valid => version == Version &&
            healthCapacityPerRank is >= 0 and <= MaximumCapacityPerRank &&
            energyCapacityPerRank is >= 0 and <= MaximumCapacityPerRank &&
            NonnegativeFiniteBonus(healthRecoveryPerRank) && NonnegativeFiniteBonus(energyRecoveryPerRank) &&
            NonnegativeFiniteBonus(movementStatPerRank * Map01Layout.MetersPerSecondPerStat);

        internal MatchAttributeGrowth Restore() => Valid ? this : Default;

        private static bool NonnegativeFiniteBonus(float value) =>
            value >= 0 && float.IsFinite(value * (2 * GrowthInvestment.Limit));

        internal int CapacityPerRank(GrowthAttribute attribute) =>
            attribute == GrowthAttribute.Health ? healthCapacityPerRank : energyCapacityPerRank;

        internal double RecoveryPerRank(GrowthAttribute attribute) =>
            attribute == GrowthAttribute.Health ? healthRecoveryPerRank : energyRecoveryPerRank;
    }

    [Serializable]
    public struct MatchGrowthPolicy
    {
        internal const int MaximumLevel = 20;
        private static readonly int[] DefaultXp =
        {
            100, 150, 200, 250, 300, 350, 450, 550, 650, 800,
            950, 1100, 1300, 1550, 1850, 2200, 2700, 3300, 4000
        };
        private static readonly int[] DefaultUltimateLevels = { 6, 11, 16, 20 };

        [Min(0)] public int initialAp, initialSp;
        [Tooltip("Entry 0 advances level 1 to 2. Provide one entry for each level through 20.")]
        public ProgressionSettings.LevelStep[] steps;
        [Tooltip("Minimum level for each R rank, in ascending order.")]
        public int[] ultimateLevels;
        [System.Runtime.Serialization.OptionalField] public MatchAttributeGrowth attributeGrowth;

        internal static MatchGrowthPolicy Default => new()
        {
            initialAp = 1, initialSp = 1,
            steps = Array.ConvertAll(DefaultXp, xp => new ProgressionSettings.LevelStep
            {
                requiredXp = xp, attributePoints = 1, skillPoints = 1
            }),
            ultimateLevels = (int[])DefaultUltimateLevels.Clone(), attributeGrowth = MatchAttributeGrowth.Default
        };

        internal bool Valid
        {
            get
            {
                if (initialAp < 0 || initialSp < 0 || steps?.Length != MaximumLevel - 1 ||
                    ultimateLevels?.Length != GrowthInvestment.Limit || !attributeGrowth.CanRestore) return false;
                foreach (var step in steps)
                    if (step.requiredXp <= 0 || step.attributePoints < 0 || step.skillPoints < 0) return false;
                int previous = 1;
                foreach (int level in ultimateLevels)
                {
                    if (level < previous || level > MaximumLevel) return false;
                    previous = level;
                }
                return true;
            }
        }

        internal bool CanRestore => Valid || (initialAp == 0 && initialSp == 0 &&
            (steps == null || steps.Length == 0) && (ultimateLevels == null || ultimateLevels.Length == 0) &&
            !attributeGrowth.Valid && attributeGrowth.CanRestore);

        internal static MatchGrowthPolicy Read(Map01Layout map) =>
            map != null && map.matchGrowth.Valid ? map.matchGrowth.Copy() : Default;

        internal MatchGrowthPolicy Restore() => Valid ? Copy() : Default;

        internal MatchGrowthPolicy Copy() => new()
        {
            initialAp = initialAp, initialSp = initialSp,
            steps = (ProgressionSettings.LevelStep[])steps.Clone(), ultimateLevels = (int[])ultimateLevels.Clone(),
            attributeGrowth = attributeGrowth.Restore()
        };

        internal int RequiredLevel(GrowthSkill skill, int currentRank) => RequiredLevel(ultimateLevels, skill, currentRank);

        internal static int DefaultRequiredLevel(GrowthSkill skill, int currentRank) =>
            RequiredLevel(DefaultUltimateLevels, skill, currentRank);

        internal static int RequiredLevel(int[] levels, GrowthSkill skill, int currentRank) =>
            skill == GrowthSkill.R && (uint)currentRank < GrowthInvestment.Limit ? levels[currentRank] : 1;
    }

    [Serializable]
    public struct MatchExperienceSharingPolicy
    {
        internal const float DefaultRadius = 300f;
        private const int BracketCount = 8;
        private static readonly int[] DefaultPercentages = { 100, 95, 90, 85, 80, 75, 70, 65 };

        [Min(0.01f)] public float radius;
        [Tooltip("XP percentage by number of eligible members below the level cap. The last entry covers eight or more.")]
        public int[] percentages;

        internal static MatchExperienceSharingPolicy Default =>
            new() { radius = DefaultRadius, percentages = (int[])DefaultPercentages.Clone() };

        internal static MatchExperienceSharingPolicy Read(Map01Layout map) =>
            map != null && map.matchExperienceSharing.Valid ? map.matchExperienceSharing : Default;

        internal bool Valid
        {
            get
            {
                if (!float.IsFinite(radius * radius) || radius <= 0 || percentages?.Length != BracketCount)
                    return false;
                foreach (int percentage in percentages)
                    if (percentage is < 1 or > 100) return false;
                return true;
            }
        }

        internal bool CanRestore => Valid || (radius == 0 && (percentages == null || percentages.Length == 0));
        internal MatchExperienceSharingPolicy Restore() => Valid ? this : Default;

        internal MatchExperienceSharingPolicy Copy() =>
            new() { radius = radius, percentages = (int[])percentages.Clone() };

        internal decimal Multiplier(int growing) =>
            percentages[Math.Clamp(growing - 1, 0, BracketCount - 1)] / 100m;
    }

    [Serializable]
    public sealed class ProgressionSettings
    {
        [Serializable]
        public struct LevelStep
        {
            [Min(1)] public int requiredXp;
            [Min(0)] public int skillPoints;
            [Min(0)] public int attributePoints;
        }

        // Entry 0 advances level 1 to 2. The final entry repeats in the prototype.
        [Min(0.01f)] public float sharingRadius;
        internal bool finiteMatch;
        public LevelStep[] steps = Array.Empty<LevelStep>();

        internal LevelStep[] ValidateAndCopy()
        {
            if (steps == null || steps.Length == 0)
                throw new ArgumentException("At least one progression step is required.");

            foreach (var step in steps)
                if (step.requiredXp <= 0 || step.skillPoints < 0 || step.attributePoints < 0)
                    throw new ArgumentException("Progression requires positive XP costs and nonnegative point awards.");

            return (LevelStep[])steps.Clone();
        }
    }
}
