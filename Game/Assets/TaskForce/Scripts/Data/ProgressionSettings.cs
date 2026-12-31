using System;
using UnityEngine;

namespace TaskForce.Rts
{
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
